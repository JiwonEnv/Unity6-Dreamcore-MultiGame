#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>Special requests: drawing one, what each watches in one real dream, and what a kept one pays.</summary>
    public class DMFavorTests
    {
        static DMWorkshop Workshop => DMWorkshop.Instance;
        static DMFavorSet Set => DMGameState.Instance.Settings.favors;
        static DMFavors Favors => DMFavors.Instance;

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            Assert.AreEqual(DMOrdinaryDreams.None, DMFavorSet.Forced, "the other tests run without requests");
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_favor_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            DMCosmeticExchange.Luck = 0f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DMFavorSet.Forced = DMOrdinaryDreams.None;
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
                Object.Destroy(NetworkManager.Singleton.gameObject);
                yield return null;
                Scene played = SceneManager.GetActiveScene();
                SceneManager.SetActiveScene(SceneManager.CreateScene($"After {played.name}"));
                yield return SceneManager.UnloadSceneAsync(played);
            }
            File.Delete(settingsPath);
            File.Delete(DMWorkshopSaveFile.FilePath);
            DMCosmeticExchange.Luck = 1f;
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, until, $"timed out: {what}");
                yield return null;
            }
        }

        [Test]
        public void DrawnBySeedAsOftenAsItSays()
        {
            DMFavorSet.Forced = null;
            var set = ScriptableObject.CreateInstance<DMFavorSet>();
            var one = ScriptableObject.CreateInstance<DMFavor>();
            var never = ScriptableObject.CreateInstance<DMFavor>();
            never.weight = 0f;
            set.favors = new List<DMFavor> { never, one };
            set.chance = 0.25f;
            const int Dreams = 4000;
            var drawn = Enumerable.Range(1, Dreams).Select(set.Draw).ToList();
            Assert.AreEqual(0.25f, drawn.Count(f => f == one) / (float)Dreams, 0.04f);
            Assert.IsFalse(drawn.Contains(never));
            CollectionAssert.AreEqual(drawn, Enumerable.Range(1, Dreams).Select(set.Draw).ToList(), "the same seed, the same request");
            set.chance = 0f;
            Assert.IsNull(set.Draw(7), "switched off");
            Assert.AreSame(one, set.Numbered(set.NumberOf(one)), "there and back over the network");
            Assert.IsNull(set.Numbered(set.NumberOf(null)));
        }

        static DMFavor Of(DMFavorRule rule) => Set.favors.First(f => f.rule == rule);

        static IEnumerator Ask(DMFavorRule rule)
        {
            Favors.Begin(Of(rule));
            yield return null;
            yield return null;
            Assert.AreEqual(DMFavorState.Open, Favors.State, rule.ToString());
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EveryRequestInOneDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && Workshop.IsOpen, 40f, "the workshop");
            DMQuestData quest = Workshop.Rules.questBoard.Quests.First(q => q.name == "DMQuest_StainedManor");
            DMQuestData first = Workshop.Rules.questBoard.Quests.First(q => q.name == "DMQuest_QuietManor");
            Assert.IsNull(DMFavors.Of(quest, 1), "none is forced");
            DMFavorSet.Forced = null;
            Assert.IsTrue(Enumerable.Range(1, 50).All(seed => DMFavors.Of(first, seed) == null), "the first quest never has any");
            Assert.IsTrue(Enumerable.Range(1, 50).Any(seed => DMFavors.Of(quest, seed) != null));

            // On the board, and in the dream it leads to.
            DMFavor extra = Of(DMFavorRule.ExtraAntiques);
            DMFavorSet.Forced = extra.name;
            Workshop.DebugBook.Save.offers[0] = new DMSavedOffer { quest = quest.name, seed = 535117761 };
            Workshop.DebugCommit();
            yield return null;
            var cards = new List<DMStationCard>();
            new DMQuestBoardPage(Workshop).GetCards(cards);
            Assert.IsTrue(cards[0].Notes.Any(note => note.Contains(extra.Title)), "told before leaving");
            Assert.IsTrue(Workshop.Depart(0));
            DMGameState state = null;
            yield return Until(() => (state = DMGameState.Instance).RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream");
            Assert.AreSame(extra, Favors.Current);
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            // What a task wants is no extra; two others are.
            DMValuable wanted = DMValuable.All.FirstOrDefault(v => v.ShowsPrice && state.Wants(v) && !v.IsScared);
            if (wanted != null)
            {
                state.Bank(wanted);
                Assert.AreEqual(0, Favors.Count, "a task's own");
            }
            List<DMValuable> others = DMValuable.All.Where(v => v.ShowsPrice && !v.IsScared && !state.Wants(v)).Take(extra.amount).ToList();
            Assert.AreEqual(extra.amount, others.Count, "enough to bring");
            foreach (DMValuable item in others)
            {
                Assert.AreEqual(DMFavorState.Open, Favors.State);
                state.Bank(item);
            }
            Assert.AreEqual(DMFavorState.Kept, Favors.State);

            yield return Ask(DMFavorRule.NothingBroken);
            state.AddBroken(100);
            yield return null;
            Assert.AreEqual(DMFavorState.Missed, Favors.State);

            yield return Ask(DMFavorRule.NobodyChased);
            typeof(DMButler).GetMethod("BeginChase", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(DMMonster.All.OfType<DMButler>().First(), new object[] { DMDoll.Local, DMCaughtWhy.Unknown });
            yield return null;
            Assert.AreEqual(DMFavorState.Missed, Favors.State);

            yield return Ask(DMFavorRule.NobodyCaught);
            // Won with it unspoiled: kept at the end, and paid once on top of the reward.
            state.EndRound(DMRoundState.Success);
            Assert.AreEqual(DMFavorState.Kept, Favors.State);
            int before = Workshop.Money;
            Workshop.FinishRound(true);
            Assert.AreEqual(quest.reward, Workshop.LastRound.Reward);
            Assert.AreEqual(Of(DMFavorRule.NobodyCaught).RewardOn(quest.reward), Workshop.LastRound.FavorReward);
            Assert.Greater(Workshop.LastRound.FavorReward, 0);
            Assert.AreEqual(before + quest.reward + Workshop.LastRound.FavorReward, Workshop.LastRound.Money);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CaughtOrLostPaysNothing()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && Workshop.IsOpen, 40f, "the workshop");
            DMFavorSet.Forced = Of(DMFavorRule.NobodyCaught).name;
            Assert.IsTrue(Workshop.Depart(0));
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream");
            Assert.AreEqual(DMFavorState.Open, Favors.State);
            DMGameMode.Instance.IgnoreAllDown = true;
            DMDoll.Local.Down(new DMCaughtCause { Monster = "x", Why = DMCaughtWhy.TooClose });
            yield return Until(() => Favors.State == DMFavorState.Missed, 5f, "missed");
            DMGameState.Instance.EndRound(DMRoundState.Failed);
            Workshop.FinishRound(false);
            Assert.AreEqual(0, Workshop.LastRound.FavorReward);
        }
    }
}
#endif
