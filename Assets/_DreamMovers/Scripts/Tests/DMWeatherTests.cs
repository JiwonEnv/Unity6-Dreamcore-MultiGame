#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>The weather of a dream: drawing it by itself, then every kind in one real dream, and that nothing of it stays behind.</summary>
    public class DMWeatherTests
    {
        static DMWorkshop Workshop => DMWorkshop.Instance;
        static DMDreamWeatherSet Set => DMGameState.Instance.Settings.weathers;

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            Assert.AreEqual(DMOrdinaryDreams.None, DMDreamWeatherSet.Forced, "the other tests run without weather");
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_weather_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            DMCosmeticExchange.Luck = 0f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DMDreamWeatherSet.Forced = DMOrdinaryDreams.None;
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
            DMDreamWeatherSet.Forced = null;
            var set = ScriptableObject.CreateInstance<DMDreamWeatherSet>();
            var often = ScriptableObject.CreateInstance<DMDreamWeather>();
            var rare = ScriptableObject.CreateInstance<DMDreamWeather>();
            var never = ScriptableObject.CreateInstance<DMDreamWeather>();
            often.weight = 3f;
            never.weight = 0f;
            set.weathers = new List<DMDreamWeather> { often, never, rare };
            set.chance = 0.5f;
            const int Dreams = 4000;
            var drawn = new List<DMDreamWeather>();
            for (int seed = 1; seed <= Dreams; seed++)
            {
                drawn.Add(set.Draw(seed));
                Assert.AreSame(drawn[seed - 1], set.Draw(seed), "the same seed, the same weather");
            }
            Assert.AreEqual(0.5f, drawn.Count(w => w == null) / (float)Dreams, 0.05f, "half of them ordinary");
            Assert.AreEqual(0.375f, drawn.Count(w => w == often) / (float)Dreams, 0.05f);
            Assert.AreEqual(0.125f, drawn.Count(w => w == rare) / (float)Dreams, 0.05f);
            Assert.IsFalse(drawn.Contains(never));
            set.chance = 0f;
            Assert.IsNull(set.Draw(7), "switched off");
            foreach (DMDreamWeather weather in new[] { often, never, null })
            {
                Assert.AreSame(weather, set.Numbered(set.NumberOf(weather)), "there and back over the network");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EveryWeatherInOneDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && Workshop.IsOpen, 40f, "the workshop");
            Vector3 gravity = Physics.gravity;
            DMQuestData quest = Workshop.Rules.questBoard.Quests.First(q => q.name == "DMQuest_StainedManor");
            Assert.IsNull(DMWeather.Of(quest, 1), "none is forced");
            DMDreamWeatherSet.Forced = null;
            DMQuestData first = Workshop.Rules.questBoard.Quests.First(q => q.name == "DMQuest_QuietManor");
            Assert.IsTrue(Enumerable.Range(1, 50).All(seed => DMWeather.Of(first, seed) == null), "the first quest never has any");
            Assert.IsTrue(Enumerable.Range(1, 50).Any(seed => DMWeather.Of(quest, seed) != null));

            // Off into a dream of glass: on the board, in the dream, on the antiques.
            DMDreamWeatherSet.Forced = "DMWeather_Glass";
            DMDreamWeather glass = Set.weathers.First(w => w.name == DMDreamWeatherSet.Forced);
            Workshop.DebugBook.Save.offers[0] = new DMSavedOffer { quest = quest.name, seed = 535117761 };
            Workshop.DebugCommit();
            yield return null;
            var cards = new List<DMStationCard>();
            new DMQuestBoardPage(Workshop).GetCards(cards);
            Assert.IsTrue(cards[0].Notes.Any(note => note.StartsWith(glass.Line)), "told before leaving");
            Assert.IsTrue(Workshop.Depart(0));
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream");
            Assert.AreSame(glass, DMWeather.Now);
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMValuable vase = DMValuable.All.First(v => quest.valuables.CopyItems().Any(d => d.displayName == v.DisplayName));
            DMValuableData data = quest.valuables.CopyItems().First(d => d.displayName == vase.DisplayName);
            Assert.AreEqual(data.value * glass.value, vase.CurrentValue, 6f, "worth more");

            // The others one after another in the same dream.
            bool fogBefore = RenderSettings.fog;
            Color ambient = RenderSettings.ambientEquatorColor;
            Material sky = RenderSettings.skybox;
            foreach (DMDreamWeather weather in Set.weathers)
            {
                DMGameState.Instance.SetWeather(weather);
                yield return null;
                yield return null;
                Assert.AreEqual(gravity.y * weather.gravity, Physics.gravity.y, 0.001f, weather.name);
                Assert.Less(Vector3.Angle(Physics.gravity, Vector3.down), 0.01f, "never tilted");
                Assert.AreEqual(weather.fog || fogBefore, RenderSettings.fog, weather.name);
                Assert.AreEqual(weather.plainSky ? null : sky, RenderSettings.skybox, weather.name);
                Assert.AreEqual((ambient * (weather.light * weather.ambient)).g, RenderSettings.ambientEquatorColor.g, 0.001f, weather.name);
                float heardAt = 0f;
                void Hear(Vector3 at, float radius, GameObject source, DMNoiseKind kind) => heardAt = radius;
                DMNoise.Heard += Hear;
                DMNoise.Report(Vector3.up * 50f, 10f, null);
                DMNoise.Heard -= Hear;
                Assert.AreEqual(10f * weather.noise, heardAt, 0.001f, weather.name);
            }
            CheckSight();

            // Won: the quest pays what the board said, and in the workshop nothing is left of it.
            DMDreamWeather echo = Set.weathers.First(w => w.extraReward > 0);
            DMDreamWeatherSet.Forced = echo.name;
            DMGameState.Instance.EndRound(DMRoundState.Success);
            Workshop.FinishRound(true);
            Assert.AreEqual(quest.RewardIn(echo), Workshop.LastRound.Reward);
            Assert.Greater(quest.RewardIn(echo), quest.reward);
            Assert.IsTrue(DMRoomFlow.LeaveDream());
            yield return Until(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart, 40f, "back");
            yield return null;
            yield return null;
            Assert.IsNull(DMWeather.Now);
            Assert.AreEqual(gravity, Physics.gravity);
            Assert.IsNotNull(RenderSettings.skybox);
            Assert.IsFalse(RenderSettings.fog);
        }

        /// <summary>In fog the butler does not see as far as without.</summary>
        static void CheckSight()
        {
            DMDoll doll = DMDoll.Local;
            var eyes = new GameObject("Eyes").AddComponent<DMSightSense>();
            eyes.Settings = DMMonster.All.OfType<DMButler>().First().GetComponent<DMSightSense>().Settings;
            Vector3 high = new Vector3(0f, 80f, 0f);
            doll.OwnerTeleport(high, 0f);
            Physics.SyncTransforms();
            DMDreamWeather fog = Set.weathers.First(w => w.sight < 1f);
            eyes.transform.position = high + Vector3.back * (eyes.Settings.range * (fog.sight + 1f) * 0.5f);
            DMGameState.Instance.SetWeather(null);
            Assert.Greater(eyes.RateOf(doll, Vector3.forward, out _), 0f, "clear: seen");
            DMGameState.Instance.SetWeather(fog);
            Assert.AreEqual(0f, eyes.RateOf(doll, Vector3.forward, out _), "fog: not");
            Object.Destroy(eyes.gameObject);
        }
    }
}
#endif
