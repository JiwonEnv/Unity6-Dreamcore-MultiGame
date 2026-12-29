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
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>Leaving together: players mark the quest they would like, and the host's choice counts down before it goes.</summary>
    public class DMQuestWishTests
    {
        const ulong Friend = 901;

        static DMWorkshop Workshop => DMWorkshop.Instance;
        static DMQuestWishes Wishes => DMQuestWishes.Instance;

        string settingsPath;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_wish_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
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
        public IEnumerator CountsDownBeforeLeaving()
        {
            yield return OpenWorkshop();
            DMDeparture departure = DMDeparture.Instance;
            DMGameState.Instance.Players.Add(new DMPlayerEntry { ClientId = Friend, Name = "친구이름" });
            var board = new DMQuestBoardPage(Workshop);
            string pick = Cards(board)[0].Button;
            board.Press(0);
            Assert.IsTrue(DMQuestChoice.Instance.Is(Workshop.Offers[0]) && !departure.IsCounting, "chosen, and nobody leaves yet");
            Assert.IsTrue(Cards(board)[0].IsChosen && !Cards(board)[1].IsChosen);
            Assert.AreNotEqual(pick, Cards(board)[0].Button, "the button takes it back");
            Assert.AreEqual(pick, Cards(board)[1].Button);
            DMInteractable gate = Object.FindAnyObjectByType<DMDreamGate>().Interactable;
            gate.Use();
            Assert.IsTrue(departure.IsLeavingFor(Workshop.Offers[0]) && DMRoomFlow.InWorkshop, "not at once");
            Assert.AreEqual(Workshop.Rules.departSeconds, departure.SecondsLeft, 0.5f);
            gate.Use();
            Assert.IsFalse(departure.IsCounting, "taken back at the gate");
            Assert.IsTrue(DMQuestChoice.Instance.Is(Workshop.Offers[0]), "still the chosen one");
            gate.Use();
            board.Press(0);
            yield return Until(() => !departure.IsCounting, 2f, "nothing is chosen any more: they stay");
            Assert.IsNull(DMQuestChoice.Instance.Quest);

            // The quest is gone meanwhile.
            Assert.IsTrue(departure.Begin(0));
            Workshop.DebugBook.Save.offers[0].seed++;
            Workshop.DebugCommit();
            yield return Until(() => !departure.IsCounting, 2f, "stays");
            Assert.IsNull(DMQuestChoice.Instance.Quest, "gone with the quest");
            Assert.IsTrue(DMRoomFlow.InWorkshop && !DMRoomFlow.IsChangingScene);

            float began = Time.realtimeSinceStartup;
            Assert.IsTrue(departure.Begin(0));
            yield return Until(() => DMRoomFlow.IsChangingScene, Workshop.Rules.departSeconds + 5f, "leaves");
            Assert.Greater(Time.realtimeSinceStartup - began, Workshop.Rules.departSeconds - 1f);
            Assert.IsFalse(departure.IsCounting);
            yield return Arrive();
        }

        /// <summary>A test must not end on the way: the next one would wait for it.</summary>
        static IEnumerator Arrive() => Until(() => !DMRoomFlow.IsChangingScene, 60f, "the dream");

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator AloneLeavesAtOnce()
        {
            yield return OpenWorkshop();
            var gate = Object.FindAnyObjectByType<DMDreamGate>();
            string nowhere = gate.Prompt;
            gate.Interactable.Use();
            Assert.IsFalse(DMRoomFlow.IsChangingScene, "nothing chosen yet");
            var board = new DMQuestBoardPage(Workshop);
            // The cards were never drawn: nothing to press yet.
            board.Press(0);
            Assert.IsNull(DMQuestChoice.Instance.Quest);
            Cards(board);
            board.Press(0);
            Assert.IsFalse(DMRoomFlow.IsChangingScene, "the board only chooses");
            Assert.AreNotEqual(nowhere, gate.Prompt);
            StringAssert.Contains(DMQuestChoice.Instance.Quest.displayName, gate.Prompt);
            yield return null;
            Assert.AreEqual(DMQuestChoice.Instance.Quest.displayName, gate.GetComponentInChildren<TextMesh>().text, "the gate says where it leads");
            gate.Interactable.Use();
            Assert.IsTrue(DMRoomFlow.IsChangingScene);
            yield return Arrive();
        }

        /// <summary>The room closes while the dream is loading: no network is left in the menu, and the next room opens where rooms open.</summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator LeavingOnTheWayLeavesNothingBehind()
        {
            yield return OpenWorkshop();
            Assert.IsTrue(Workshop.Depart(0));
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            DMSession.Leave();
            yield return Until(() => !DMSession.IsClosing && NetworkManager.Singleton == null, 20f, "closed");
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(DMRoomFlow.IsChangingScene);
            Assert.IsNull(DMGameState.Instance, "no room without a network");
            LogAssert.ignoreFailingMessages = true;
            DMSession.HostSolo();
            yield return Until(() => DMRoomFlow.InWaitingRoom && DMDoll.Local != null, 40f, "the next room");
        }

        static IEnumerator OpenWorkshop()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            NetworkManager.Singleton.StartHost();
            yield return Until(() => DMRoomFlow.InWorkshop && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null && Workshop.IsOpen, 40f, "the workshop");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator OneWishEachForEveryoneToRead()
        {
            yield return OpenWorkshop();
            Assert.GreaterOrEqual(Workshop.Offers.Count, 2);
            var board = new DMQuestBoardPage(Workshop);
            Assert.IsTrue(Cards(board).All(card => card.Second == null), "alone: nobody to tell");

            DMGameState.Instance.Players.Add(new DMPlayerEntry { ClientId = Friend, Name = "친구이름" });
            int refreshed = 0;
            void Count() => refreshed++;
            board.Follow(Count);
            Wishes.ServerToggle(Friend, Workshop.Offers[0]);
            Assert.IsTrue(Cards(board)[0].Notes.Any(note => note.Contains("친구이름")), "the host reads it");
            Wishes.ServerToggle(Friend, Workshop.Offers[1]);
            Assert.AreEqual(1, Wishes.Count, "one each");
            Assert.IsFalse(Cards(board)[0].Notes.Any(note => note.Contains("친구이름")));
            Assert.IsTrue(Cards(board)[1].Notes.Any(note => note.Contains("친구이름")));
            board.PressSecond(1);
            yield return Until(() => Wishes.Count == 2, 5f, "the own wish");
            board.PressSecond(1);
            yield return Until(() => Wishes.Count == 1, 5f, "taken back");
            Assert.Greater(refreshed, 0, "the open screen is told");
            board.StopFollowing(Count);

            Wishes.ServerToggle(Friend, new DMQuestOffer { Key = "DMQuest_QuietManor", Seed = -12345 });
            Assert.AreEqual(1, Wishes.Count, "only what hangs there");
            Workshop.DebugBook.Save.offers[1].seed++;
            Workshop.DebugCommit();
            Assert.AreEqual(0, Wishes.Count, "gone with the quest");
            Wishes.ServerToggle(Friend, Workshop.Offers[0]);
            DMGameState.Instance.Players.RemoveAt(1);
            Assert.AreEqual(0, Wishes.Count, "gone with the player");
        }

        static List<DMStationCard> Cards(DMQuestBoardPage board)
        {
            var cards = new List<DMStationCard>();
            board.GetCards(cards);
            return cards;
        }
    }
}
#endif
