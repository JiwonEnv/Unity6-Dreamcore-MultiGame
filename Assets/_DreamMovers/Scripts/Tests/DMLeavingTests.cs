#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>
    /// Whenever a room ends, the menu comes back with nothing left of it, and the next room opens as the first one did.
    /// A new place or state a room can be in: add its moment here.
    /// </summary>
    public class DMLeavingTests
    {
        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_leaving_{Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            File.Delete(settingsPath);
            File.Delete(DMWorkshopSaveFile.FilePath);
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WhileTheWaitingRoomLoads()
        {
            yield return OpenMenu();
            DMSession.HostSolo(true);
            yield return null;
            Assert.IsTrue(DMSession.IsLoadingScene);
            yield return LeaveAndPlayAgain();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WhileTheWorkshopLoads()
        {
            yield return OpenMenu();
            yield return EnterWaitingRoom();
            Assert.IsTrue(DMRoomFlow.EnterWorkshop());
            yield return null;
            yield return LeaveAndPlayAgain();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WhileTheDreamLoads()
        {
            yield return OpenMenu();
            yield return EnterWorkshop();
            Assert.IsTrue(DMWorkshop.Instance.Depart(0));
            yield return null;
            yield return LeaveAndPlayAgain();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WhileTheDreamIsBuilt()
        {
            yield return OpenMenu();
            yield return EnterWorkshop();
            Assert.IsTrue(DMWorkshop.Instance.Depart(0));
            yield return Until(() => DMGameMode.Instance != null && !DMRoomFlow.IsChangingScene, 40f, "the dream comes up");
            Assert.AreNotEqual(DMRoundState.Playing, DMGameState.Instance.RoundState, "not ready yet");
            yield return LeaveAndPlayAgain();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WhilePausedInTheDream()
        {
            yield return OpenMenu();
            yield return EnterDream();
            DMOutGameUI.Instance.OpenPause();
            yield return null;
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "alone, the pause stops time");
            yield return LeaveAndPlayAgain();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator WhileTheResultShows()
        {
            yield return OpenMenu();
            yield return EnterDream();
            FinishRound();
            yield return Until(() => DMResultView.IsShowing, 10f, "the result");
            yield return LeaveAndPlayAgain();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator OnTheWayBackFromTheDream()
        {
            yield return OpenMenu();
            yield return EnterDream();
            FinishRound();
            Assert.IsTrue(DMRoomFlow.LeaveDream());
            yield return null;
            yield return LeaveAndPlayAgain();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TwiceAtOnce()
        {
            yield return OpenMenu();
            yield return EnterWaitingRoom();
            DMSession.Leave();
            yield return LeaveAndPlayAgain();
        }

        /// <summary>The player presses "play" before the menu has come back: that room opens, and only that one.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator PlayBeforeTheMenuIsBack()
        {
            yield return OpenMenu();
            yield return EnterWaitingRoom();
            DMSession.Leave();
            yield return null;
            yield return EnterWaitingRoom();
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None).Length);
        }

        static IEnumerator LeaveAndPlayAgain()
        {
            DMSession.Leave();
            yield return Until(InMenu, 30f, "back in the menu");
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Assert.IsTrue(InMenu(), "and it stays");
            Assert.AreEqual(1, SceneManager.sceneCount);
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None).Length, "no network left");
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, "nothing of the room left");
            Assert.IsNull(DMGameState.Instance);
            Assert.IsNull(DMDoll.Local);
            Assert.IsFalse(DMRoomFlow.IsChangingScene);
            Assert.AreEqual(1f, Time.timeScale, "time runs");
            Assert.IsFalse(DMResultView.IsShowing);
            Assert.AreEqual(DMOutGameScreen.Menu, DMOutGameUI.Instance.Current);
            yield return EnterWorkshop();
        }

        static void FinishRound()
        {
            DMGameState.Instance.EndRound(DMRoundState.Success);
            DMWorkshop.Instance.FinishRound(true);
        }

        static bool InMenu() => !DMSession.InRoom && SceneManager.GetActiveScene().name == DMSession.MenuScene;

        static IEnumerator OpenMenu()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/MainMenu.unity", LoadSceneMode.Single);
            yield return null;
        }

        static IEnumerator EnterWaitingRoom()
        {
            DMSession.HostSolo(true);
            yield return Until(() => DMRoomFlow.InWaitingRoom && DMSession.IsListening && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 40f, "the waiting room");
        }

        static IEnumerator EnterWorkshop()
        {
            yield return EnterWaitingRoom();
            Assert.IsTrue(DMRoomFlow.EnterWorkshop());
            yield return Until(() => DMRoomFlow.InWorkshop && DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null, 40f, "the workshop");
        }

        static IEnumerator EnterDream()
        {
            yield return EnterWorkshop();
            Assert.IsTrue(DMWorkshop.Instance.Depart(0));
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && DMDoll.Local != null, 60f, "the dream");
        }
    }
}
#endif
