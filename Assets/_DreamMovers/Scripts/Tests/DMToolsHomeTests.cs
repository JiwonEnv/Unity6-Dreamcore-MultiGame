#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>What comes home from a dream: what is at the way out when it went well, and nothing else. In the generated dream (UE5 test seed).</summary>
    public class DMToolsHomeTests
    {
        const int Seed = 535117761;

        string settingsPath;

        static DMDoll Doll => DMDoll.Local;
        static DMWorkshop Workshop => DMWorkshop.Instance;
        static Transform Hall => DMGameMode.Instance.Generator.transform;
        static Vector3 WayOut => DMEscapePoint.Instance.transform.position;
        static Vector3 FarAway => Hall.TransformPoint(new Vector3(0f, 0.6f, 4f));

        [SetUp]
        public void SetUp()
        {
            settingsPath = Path.Combine(Application.temporaryCachePath, $"dm_settings_tools_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            DMCosmeticExchange.Luck = 0f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveRoom();
            foreach (string file in new[] { settingsPath, DMWorkshopSaveFile.FilePath, DMSafeFile.PreviousOf(DMWorkshopSaveFile.FilePath) })
            {
                File.Delete(file);
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
        }

        static int IndexOf(string key) => Workshop.Rules.equipment.items.FindIndex(i => i.name == "DMEquipment_" + key);
        static DMEquipmentData Item(string key) => Workshop.Rules.equipment.items[IndexOf(key)];
        static int Count(string key) => Workshop.CountOf(Item(key));
        static bool CameHome(string key) => (Workshop.LastRound.ToolsHome & (1u << IndexOf(key))) != 0;
        static bool WasLost(string key) => (Workshop.LastRound.ToolsLost & (1u << IndexOf(key))) != 0;

        /// <summary>From an otherwise empty shelf into the first slot.</summary>
        static void TakeAlong(string key)
        {
            DMLoadout now = DMLoadouts.Instance.Of(0);
            for (int slot = 0; slot < DMLoadout.Slots; slot++)
            {
                if (now[slot] >= 0)
                {
                    DMLoadouts.Instance.ServerToggle(0, now[slot]);
                }
            }
            Workshop.DebugBook.Save.equipment.Clear();
            Workshop.DebugBook.Give(Item(key));
            Workshop.DebugCommit();
            DMLoadouts.Instance.ServerToggle(0, IndexOf(key));
            Assert.AreSame(Item(key), Doll.Equipment.Item(0), key);
        }

        static void Stand(Vector3 at) => Doll.OwnerTeleport(new Vector3(at.x, Hall.position.y + 0.05f, at.z), Hall.eulerAngles.y);

        static void Put(DMValuable tool, Vector3 at)
        {
            tool.Body.linearVelocity = Vector3.zero;
            tool.Body.position = at;
            tool.transform.position = at;
            Physics.SyncTransforms();
        }

        /// <summary>Whatever the last part of the test left standing.</summary>
        static IEnumerator Clear(DMTakeHome tool)
        {
            if (Doll.Grab.HeldValuable != null)
            {
                Doll.Grab.ServerDropHeld();
                yield return null;
            }
            tool.Tool.NetworkObject.Despawn(true);
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator OnlyWhatIsAtTheWayOutComesHome()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(NetworkManager.Singleton.StartHost(), "host started");
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMGameMode.Instance.IgnoreAllDown = true;
            Workshop.EnterWorkshop();
            Assert.AreEqual((1, 1, 1), (Count("OldMop"), Count("OldNeedle"), Count("OldSlingshot")), "one free set for the team");

            // One old mop lies somewhere, where one can walk to it.
            DMTakeHome found = DMTakeHome.All.Single(tool => tool.Item == Item("OldMop"));
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(NavMesh.SamplePosition(found.transform.position, out NavMeshHit near, 1.2f, NavMesh.AllAreas), "on the floor");
            NavMesh.SamplePosition(Hall.position, out NavMeshHit from, 3f, NavMesh.AllAreas);
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(from.position, near.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "one can get there");
            Assert.IsFalse(DMEscapePoint.Instance.Contains(found.transform.position));

            // In the hand at the way out. Bought or old: the same rule.
            foreach (string key in new[] { "OldSlingshot", "KnittingNeedle", "LullabyBox" })
            {
                TakeAlong(key);
                Stand(WayOut);
                yield return new WaitForSeconds(0.3f);
                Assert.IsTrue(Doll.Equipment.ServerUse(0), key);
                DMTakeHome tool = DMTakeHome.All.Single(t => t.Item == Item(key));
                Assert.AreSame(tool.Tool, Doll.Grab.HeldValuable);
                Workshop.FinishRound(true);
                Assert.AreEqual(1, Count(key), key + " is back");
                Assert.IsTrue(CameHome(key) && !WasLost(key), key);
                Assert.IsFalse(WasLost("OldMop"), "what was only found there is no loss");
                Assert.IsTrue(DMLoadouts.Instance.Carries(0, IndexOf(key)) && !DMLoadouts.Instance.Of(0).AnyUsed, "ready for the next dream");
                yield return Clear(tool);
            }

            // In a pocket; then with a doll that stands elsewhere.
            TakeAlong("OldSlingshot");
            yield return null;
            Assert.IsTrue(Doll.Equipment.ServerUse(0));
            DMTakeHome shot = DMTakeHome.All.Single(t => t.Item == Item("OldSlingshot"));
            int pocket = Doll.Pocket.SlotOf(shot.Tool);
            Assert.AreNotEqual(DMPocket.None, pocket);
            Doll.Pocket.ServerChoose(DMPocket.None);
            yield return new WaitForSeconds(0.2f);
            Assert.IsNull(Doll.Grab.HeldValuable, "put away");
            Workshop.FinishRound(true);
            Assert.AreEqual(1, Count("OldSlingshot"), "out of the pocket");
            Stand(FarAway);
            yield return new WaitForSeconds(0.3f);
            DMLoadouts.Instance.ServerMarkUsed(0, 0);
            Workshop.FinishRound(true);
            Assert.AreEqual(0, Count("OldSlingshot"), "whoever carries it is not at the way out");
            Assert.IsTrue(WasLost("OldSlingshot") && !CameHome("OldSlingshot"));
            yield return Clear(shot);

            // On the floor there, and on the floor elsewhere.
            TakeAlong("OldMop");
            yield return new WaitForSeconds(0.2f);
            Put(found.Tool, FarAway + Hall.right * 2f);
            Assert.IsTrue(Doll.Equipment.ServerUse(0));
            DMTakeHome mop = DMTakeHome.All.Single(t => t != found && t.Item == Item("OldMop"));
            Put(mop.Tool, WayOut);
            Workshop.FinishRound(true);
            Assert.AreEqual(1, Count("OldMop"), "lying at the way out");
            Put(mop.Tool, FarAway);
            DMLoadouts.Instance.ServerMarkUsed(0, 0);
            Workshop.FinishRound(true);
            Assert.AreEqual(0, Count("OldMop"), "left lying elsewhere");
            Assert.IsTrue(WasLost("OldMop"));
            yield return Clear(mop);

            // The one that lay in the dream comes home, too.
            Put(found.Tool, WayOut);
            Workshop.FinishRound(true);
            Assert.AreEqual(1, Count("OldMop"));

            // Never taken out: in the bag of whoever stands there, or of one who does not. Worn or not, all the same.
            Put(found.Tool, FarAway);
            foreach (string key in new[] { "Slingshot", "Socks", "Flashlight", "Padding", "Strap" })
            {
                TakeAlong(key);
                Stand(WayOut);
                yield return new WaitForSeconds(0.2f);
                Workshop.FinishRound(true);
                Assert.IsTrue(Count(key) == 1 && CameHome(key) && !WasLost(key), key);
                Stand(FarAway);
                yield return new WaitForSeconds(0.2f);
                Workshop.FinishRound(true);
                Assert.IsTrue(Count(key) == 0 && !CameHome(key) && WasLost(key), key + " elsewhere");
            }

            // The cart, where it stands.
            TakeAlong("Cart");
            Stand(Hall.TransformPoint(new Vector3(0f, 0f, -1f)));
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Doll.Equipment.ServerUse(0), "room for the cart");
            DMTakeHome cart = DMTakeHome.All.Single(t => t.Item == Item("Cart"));
            Put(cart.Tool, WayOut);
            Workshop.FinishRound(true);
            Assert.AreEqual(1, Count("Cart"));
            Put(cart.Tool, FarAway);
            DMLoadouts.Instance.ServerMarkUsed(0, 0);
            Workshop.FinishRound(true);
            Assert.IsTrue(Count("Cart") == 0 && WasLost("Cart"));
            yield return Clear(cart);

            // The strap goes where the thing goes that it is tied to: left behind, or handed over.
            foreach (bool delivered in new[] { false, true })
            {
                DMValuable heavy = DMValuable.All.First(v => v.CanExtract && !v.IsStrapped && v.PeopleNeeded(Doll.Grab.MaxLiftKg) == 2);
                TakeAlong("Strap");
                heavy.ServerStrap(1);
                DMTakeHome.Tie(heavy, Item("Strap"));
                DMLoadouts.Instance.ServerMarkUsed(0, 0);
                if (delivered)
                {
                    heavy.Extract();
                }
                Workshop.FinishRound(true);
                Assert.AreEqual(delivered ? 1 : 0, Count("Strap"), delivered ? "handed over" : "left behind");
            }

            // Whoever leaves in the middle of the dream is not at the way out either.
            Stand(WayOut);
            yield return new WaitForSeconds(0.2f);
            const ulong Leaver = 77;
            TakeAlong("Socks");
            DMLoadouts.Instance.ServerToggle(0, IndexOf("Socks"));
            NetworkList<DMPlayerEntry> players = DMGameState.Instance.Players;
            players.Add(new DMPlayerEntry { ClientId = Leaver });
            DMLoadouts.Instance.ServerToggle(Leaver, IndexOf("Socks"));
            Assert.IsTrue(DMLoadouts.Instance.Carries(Leaver, IndexOf("Socks")));
            players.RemoveAt(players.Count - 1);
            Workshop.FinishRound(true);
            Assert.AreEqual(0, Count("Socks"));

            // After a failure everything that was taken along is lost, even
            // at the way out, and what stayed on the shelf is not.
            TakeAlong("Slingshot");
            Workshop.DebugBook.Give(Item("KnittingNeedle"));
            Workshop.DebugCommit();
            Workshop.FinishRound(true);
            Assert.AreEqual(1, Count("Slingshot"));
            Put(found.Tool, WayOut);
            Workshop.FinishRound(false);
            Assert.AreEqual((0, 1, 0), (Count("Slingshot"), Count("KnittingNeedle"), Count("OldMop")));
            Assert.IsTrue(WasLost("Slingshot") && Workshop.LastRound.ToolsHome == 0);
        }
    }
}
#endif
