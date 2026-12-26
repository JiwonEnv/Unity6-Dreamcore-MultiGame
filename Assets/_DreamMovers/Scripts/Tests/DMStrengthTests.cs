#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>How hard the dreams are: chosen on the board, kept in the save, felt by the monsters, paid for.</summary>
    public class DMStrengthTests
    {
        static DMWorkshop Workshop => DMWorkshop.Instance;

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_strength_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            DMCosmeticExchange.Luck = 0f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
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

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ChosenOnTheBoardAndFeltInTheDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && Workshop.IsOpen, 40f, "the workshop");
            DMDreamStrengthSet set = Workshop.Rules.strengths;
            Assert.AreSame(set.usual, Workshop.Strength, "nothing chosen yet");

            // The button on the board changes it, round and round.
            var board = new DMQuestBoardPage(Workshop);
            for (int i = 0; i < set.strengths.Count; i++)
            {
                DMDreamStrength before = Workshop.Strength;
                Assert.IsTrue(board.CanPressOption);
                board.PressOption();
                StringAssert.Contains(Workshop.Strength.displayName, board.Option);
                Assert.AreNotSame(before, Workshop.Strength);
            }
            Assert.AreSame(set.usual, Workshop.Strength, "once around");
            DMDreamStrength fierce = set.strengths.Last();
            Workshop.DebugBook.Save.strength = fierce.name;
            Workshop.DebugCommit();
            Assert.IsTrue(Workshop.StartOver());
            Assert.AreSame(fierce, Workshop.Strength, "a fresh run keeps the choice");
            DMQuestData quest = Workshop.Rules.questBoard.Quests.First(q => q.name == "DMQuest_StainedManor");
            Workshop.DebugBook.Save.offers[0] = new DMSavedOffer { quest = quest.name, seed = 535117761 };
            Workshop.DebugCommit();
            int pay = quest.RewardIn(null, fierce);
            Assert.Greater(pay, quest.reward);
            Assert.IsTrue(Cards(board)[0].Notes.Any(note => note.Contains(Workshop.Rules.Money(pay))), "the board tells what it pays then");
            Assert.AreEqual(fierce.name, DMWorkshopSaveFile.Load().strength, "saved");

            Assert.IsTrue(Workshop.Depart(0));
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream");
            Assert.AreEqual(fierce.speed, DMStrength.Speed);
            Assert.AreEqual(fierce.notice, DMStrength.Notice);
            DMMonster monster = DMMonster.All.First();
            monster.ThinkPaused = true;
            typeof(DMMonster).GetMethod("MoveTo", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(monster, new object[] { monster.transform.position, 2f, false });
            Assert.AreEqual(2f * fierce.speed, monster.GetComponent<NavMeshAgent>().speed, 0.001f);

            // Nobody can change it now, and the won dream pays what the board said.
            Workshop.NextStrength();
            Assert.AreSame(fierce, Workshop.Strength);
            DMGameState.Instance.EndRound(DMRoundState.Success);
            Workshop.FinishRound(true);
            Assert.AreEqual(pay, Workshop.LastRound.Reward);
        }

        static List<DMStationCard> Cards(DMQuestBoardPage board)
        {
            var cards = new List<DMStationCard>();
            board.GetCards(cards);
            return cards;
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
    }
}
#endif
