#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>A quest that leads to a place built by hand instead of the generated house: there, all of it done, and home again.</summary>
    public class DMHandMapTests
    {
        const string MapPath = "Assets/_DreamMovers/Data/Maps/DMDreamMap_HandMadeTest.asset";
        const string QuestName = "DMQuest_QuietManor";
        const int Seed = 4711;

        static DMGameState State => DMGameState.Instance;
        static bool InWorkshop => DMWorkshop.Instance != null && DMWorkshop.Instance.IsOpen && DMWaitingRoom.Instance != null && DMWaitingRoom.Instance.CanStart && DMDoll.Local != null;

        string settingsPath;
        /// <summary>The game's own quest, while the test has given it another map.</summary>
        DMQuestData quest;

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_handmap_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            DMCosmeticExchange.Luck = 0f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (quest != null)
            {
                quest.map = null;
                quest = null;
            }
            yield return LeaveRoom();
            foreach (string file in new[] { settingsPath, DMWorkshopSaveFile.FilePath, DMSafeFile.PreviousOf(DMWorkshopSaveFile.FilePath) })
            {
                File.Delete(file);
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AQuestLeadsToItsOwnMap()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/Workshop.unity", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return Until(() => InWorkshop, 30f, "the workshop opens");
            var map = AssetDatabase.LoadAssetAtPath<DMDreamMap>(MapPath);
            quest = DMWorkshop.Instance.Rules.questBoard.Quests.First(q => q.name == QuestName);
            Assert.AreEqual(DMRoomFlow.UsualDreamScene, quest.DreamScene, "no map of its own: the manor");
            quest.map = map;

            Assert.IsTrue(DMWorkshop.Instance.DebugDepart(QuestName, Seed), "off");
            Assert.IsTrue(DMRoomFlow.GoingToDream && !DMRoomFlow.GoingToWorkshop, "the loading screen knows it is a dream");
            yield return Until(() => DMGameMode.Instance != null && State.RoundState == DMRoundState.Playing && DMDoll.Local != null, 40f, "the dream starts");
            Assert.AreEqual(map.scene, SceneManager.GetActiveScene().name);
            Assert.IsNull(DMGameMode.Instance.Generator);
            DMGameMode.Instance.IgnoreAllDown = true;

            EverythingIsInIt();
            yield return MonstersWalk();
            yield return FinishTheList();
            yield return Until(() => InWorkshop, 40f, "home again");
            Assert.AreEqual(1, DMWorkshop.Instance.LastRound.Round, "one round played");
            Assert.Greater(DMWorkshop.Instance.Items.Count, 0, "with what was carried out");
        }

        static void EverythingIsInIt()
        {
            DMDreamGround ground = DMDreamGround.Current;
            Assert.IsInstanceOf<DMGroundByHand>(ground);
            Assert.AreEqual(Seed, ground.Seed);
            DMGameMode mode = DMGameMode.Instance;
            Assert.AreEqual(mode.ExpectedAntiques, DMValuable.All.Count(v => !(v is DMCottonBall) && v.ShowsPrice), "every antique found a place");
            Assert.AreEqual(ground.SpotsFor(DMSpotKind.HideSmall).Count + ground.SpotsFor(DMSpotKind.HideLarge).Count, Object.FindObjectsByType<DMHidingSpot>(FindObjectsSortMode.None).Length, "wardrobes");
            Assert.AreEqual(2, DMMonster.All.Count, "both monsters");
            Assert.AreEqual(1, DMTakeHome.All.Count(tool => tool.Item.name == "DMEquipment_OldMop"), "the old mop of every dream");
            Assert.IsTrue(DMSafeZone.Contains(DMDoll.Local.transform.position), "the entrance is safe");
            Assert.AreEqual("ClockStudy", ground.RoomAt(new Vector3(10f, 0f, 16f)));
            Assert.IsNull(ground.RoomAt(new Vector3(0f, 0f, 35f)), "the yard has no name");
            Assert.IsNotNull(DMPlaces.NameAt(new Vector3(-10f, 0f, 16f)), "its name comes from the same list");
            Assert.IsInstanceOf<DMMapFromPicture>(DMMapGround.Current, "the map machine has something to show");
            Assert.IsNotNull(DMMapGround.Current.PictureOf(0));
        }

        /// <summary>Every place for a thing can be walked to from the monsters' own, and the horse has places to go to in it.</summary>
        static IEnumerator MonstersWalk()
        {
            DMDreamGround ground = DMDreamGround.Current;
            var path = new NavMeshPath();
            NavMesh.SamplePosition(ground.SpotsFor(DMSpotKind.Guard)[0].Pose.position, out NavMeshHit from, 1f, NavMesh.AllAreas);
            foreach (DMSpot spot in ground.SpotsFor(DMSpotKind.Item))
            {
                Assert.IsTrue(NavMesh.SamplePosition(spot.Pose.position, out NavMeshHit to, 1f, NavMesh.AllAreas), $"floor at {spot.Pose.position}");
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"a way to {spot.Pose.position}");
            }
            Dictionary<DMMonster, Vector3> began = DMMonster.All.ToDictionary(m => m, m => m.transform.position);
            yield return Until(() => began.All(m => Vector3.Distance(m.Key.transform.position, m.Value) > 4f), 30f, "both go about");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
        }

        static IEnumerator FinishTheList()
        {
            DMStainField stains = DMStainField.Instance;
            for (int i = 0; stains != null && i < stains.Count; i++)
            {
                stains.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
            }
            Vector3 box = DMExtractionZone.Instance.transform.position;
            for (int i = 0; i < 10 && !State.EscapeOpen; i++)
            {
                DMValuable item = DMValuable.All.FirstOrDefault(v => State.Wants(v) && v.CanExtract && !v.IsExtracted);
                if (item != null)
                {
                    item.Body.linearVelocity = Vector3.zero;
                    item.Body.position = box;
                    item.transform.position = box;
                    Physics.SyncTransforms();
                }
                yield return new WaitForSeconds(1.5f);
            }
            Assert.IsTrue(State.EscapeOpen, "the list is done");
            DMDoll.Local.OwnerTeleport(DMEscapePoint.Instance.transform.position - Vector3.up * 0.9f, 0f);
            yield return Until(() => State.RoundState == DMRoundState.Success, 10f, "out");
        }
    }
}
#endif
