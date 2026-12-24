#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>What each piece of equipment does, with the game's own assets, in the generated dream (UE5 test seed).</summary>
    public class DMEquipmentTests
    {
        const int Seed = 535117761;

        string settingsPath;
        float heardRadius;
        GameObject heardSource;

        /// <summary>The game's own rules, while a test has changed them.</summary>
        DMWorkshopRules costly;

        static NetworkManager Net => NetworkManager.Singleton;
        static DMDoll Doll => DMDoll.Local;
        static Transform Hall => DMGameMode.Instance.Generator.transform;
        static DMWorkshop Workshop => DMWorkshop.Instance;
        static Vector3 InHall(float x, float y, float z) => Hall.TransformPoint(new Vector3(x, y, z));

        [SetUp]
        public void SetUp()
        {
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"dm_settings_equipment_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
            // Nothing lies in a dream or the carriage by chance.
            DMCosmeticExchange.Luck = 0f;
            DMNoise.Heard += OnNoise;
        }

        void OnNoise(Vector3 at, float radius, GameObject source, DMNoiseKind kind)
        {
            heardRadius = radius;
            heardSource = source;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DMNoise.Heard -= OnNoise;
            if (costly != null)
            {
                costly.losesEquipmentOnFailure = false;
                costly = null;
            }
            if (Net != null)
            {
                Net.Shutdown();
                Object.Destroy(Net.gameObject);
            }
            yield return null;
            Scene empty = SceneManager.CreateScene($"DMEquipmentTest Empty {System.Guid.NewGuid():N}");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            foreach (string file in new[] { settingsPath, DMWorkshopSaveFile.FilePath })
            {
                System.IO.File.Delete(file);
            }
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

        static void Place(DMValuable item, Vector3 position)
        {
            item.Body.linearVelocity = Vector3.zero;
            item.Body.angularVelocity = Vector3.zero;
            item.Body.position = position;
            item.Body.rotation = Hall.rotation;
            item.transform.SetPositionAndRotation(position, Hall.rotation);
            Physics.SyncTransforms();
        }

        /// <summary>In the first slot, whatever was there before.</summary>
        static DMEquipmentData Give(string key)
        {
            List<DMEquipmentData> items = Workshop.Rules.equipment.items;
            int index = items.FindIndex(i => i.name == "DMEquipment_" + key);
            DMLoadout now = DMLoadouts.Instance.Of(0);
            for (int slot = 0; slot < DMLoadout.Slots; slot++)
            {
                if (now[slot] >= 0)
                {
                    DMLoadouts.Instance.ServerToggle(0, now[slot]);
                }
            }
            if (Workshop.CountOf(items[index]) == 0)
            {
                Workshop.DebugBook.Save.equipment.Add(new DMSavedEquipment { key = items[index].name, count = 1 });
                Workshop.DebugCommit();
            }
            DMLoadouts.Instance.ServerToggle(0, index);
            Assert.AreSame(items[index], Doll.Equipment.Item(0), key);
            return items[index];
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EveryItemDoesItsWork()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => DMGameState.Instance != null && DMGameState.Instance.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            DMGameMode.Instance.IgnoreAllDown = true;
            // The dream was played directly: open the books by hand, with something on the shelf.
            Workshop.EnterWorkshop();
            Doll.OwnerTeleport(InHall(0f, 0.05f, -1f), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.3f);
            DMDollEquipment gear = Doll.Equipment;

            // Socks: worn, half as far.
            Give("Socks");
            Assert.AreEqual(0.5f, gear.FootstepScale, 0.001f);
            Assert.IsFalse(gear.ServerUse(0), "nothing to press");
            Doll.ScriptedInput = new DMDollInput { Move = Vector2.up };
            heardSource = null;
            yield return Until(() => heardSource == Doll.gameObject, 3f, "a footstep");
            Assert.AreEqual(2f, heardRadius, 0.001f, "4 m walking, 2 m in socks");
            Doll.ScriptedInput = null;
            Doll.OwnerTeleport(InHall(0f, 0.05f, -1f), Hall.eulerAngles.y);
            yield return new WaitForSeconds(0.3f);

            // Lamp: on and off with its key, and easier to notice while on.
            Give("Flashlight");
            Assert.AreEqual(1f, gear.SpotScale);
            Doll.ScriptedInput = new DMDollInput { UseSlot = 1 };
            yield return null;
            Doll.ScriptedInput = null;
            yield return null;
            var lamp = Doll.GetComponent<DMDollLamp>();
            Assert.IsTrue(lamp.IsOn && lamp.IsShining);
            Assert.Greater(gear.SpotScale, 1f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Object.FindFirstObjectByType<DMHotbar>().Equipment(0).ClassListContains("slot--on"));
            Assert.IsTrue(gear.ServerUse(0));
            yield return null;
            Assert.IsFalse(lamp.IsShining);

            // Wrapping: three hard hits, the fourth cracks it.
            DMValuable cup = DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall)).First(v => v.MassKg < 1f && !v.IsSturdy);
            var breakable = cup.GetComponent<DMBreakable>();
            Give("Padding");
            Doll.OwnerSetPitch(80f);
            yield return null;
            Assert.IsFalse(gear.ServerUse(0), "nothing there to wrap");
            Assert.IsFalse(DMLoadouts.Instance.Of(0).IsUsed(0), "so it is not used up");
            Doll.OwnerSetPitch(0f);
            DMValuable asked = DMValuable.All.First(v => v.IsSturdy && v.MassKg < 15f);
            Place(asked, Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1.2f);
            Assert.IsTrue(Doll.Grab.ServerGrab(asked, asked.transform.position));
            Assert.IsFalse(gear.ServerUse(0), "what the dream asks for needs no wrapping");
            Assert.IsFalse(DMLoadouts.Instance.Of(0).IsUsed(0), "and that does not use it up");
            Doll.Grab.ServerDropHeld();
            Place(asked, InHall(3f, 0.5f, -2f));
            Place(cup, Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1.2f);
            Assert.IsTrue(Doll.Grab.ServerGrab(cup, cup.transform.position));
            Assert.IsTrue(gear.ServerUse(0));
            Assert.AreEqual(3, cup.Padding);
            Assert.IsFalse(gear.ServerUse(0), "only once");
            Doll.Grab.ServerDropHeld();
            for (int left = 2; left >= -1; left--)
            {
                Place(cup, InHall(1.5f, 1.2f, 1f));
                cup.Body.linearVelocity = Vector3.down * breakable.CrackSpeed * 1.5f;
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(Mathf.Max(0, left), cup.Padding, "one hit, one layer");
                Assert.AreEqual(left < 0 ? 1 : 0, cup.Cracks);
            }

            // Strap: what took two people goes up with one.
            DMValuable heavy = DMValuable.All.Where(v => v.CanExtract && v.MassKg > 20f).OrderBy(v => v.MassKg).First();
            Give("Strap");
            Place(cup, InHall(-1.5f, 0.3f, 1f));
            Place(heavy, InHall(0f, heavy.Size.y * 0.5f + 0.02f, 1f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(2, heavy.PeopleNeeded(Doll.Grab.MaxLiftKg));
            Vector3 point = heavy.GetComponentInChildren<Collider>().ClosestPoint(Doll.EyePosition);
            Assert.IsTrue(Doll.Grab.ServerGrab(heavy, point));
            Assert.IsTrue(gear.ServerUse(0));
            Assert.AreEqual(1, heavy.PeopleNeeded(Doll.Grab.MaxLiftKg));
            float floor = heavy.transform.position.y;
            Doll.OwnerSetPitch(-25f);
            yield return new WaitForSeconds(2f);
            Assert.Greater(heavy.transform.position.y - floor, 0.3f, "lifted alone");
            Doll.OwnerSetPitch(0f);
            Doll.Grab.ServerDropHeld();
            Place(heavy, InHall(3f, heavy.Size.y * 0.5f + 0.02f, -2f));

            // Cart: stands in front, cushions what lies in it, rolls along on the thread and is heard.
            Place(cup, InHall(-2.5f, 0.3f, 1f));
            Give("Cart");
            Assert.IsTrue(gear.ServerUse(0), "room for a cart in the hall");
            DMCart cart = DMValuable.All.OfType<DMCart>().Single();
            Assert.IsFalse(gear.ServerUse(0), "one cart per dream");
            yield return new WaitForSeconds(0.5f);
            float bare = breakable.CrackSpeed + 0.1f;
            Assert.IsTrue(breakable.WouldCrack(bare));
            Place(cup, cart.transform.position + Vector3.up * 0.25f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, cart.LoadCount);
            Assert.IsFalse(breakable.WouldCrack(bare), "cushioned");
            Vector3 from = cart.transform.position;
            Assert.IsTrue(Doll.Grab.ServerGrab(cart, cart.GetComponentsInChildren<Collider>().First(c => c.name == "Back").ClosestPoint(Doll.EyePosition)));
            Doll.Grab.ServerSetHoldDistance(3f);
            heardSource = null;
            yield return Until(() => heardSource == cart.gameObject, 3f, "it rattles");
            yield return new WaitForSeconds(1f);
            Vector3 moved = cart.transform.position - from;
            Assert.Greater(new Vector2(moved.x, moved.z).magnitude, 0.8f, "it rolls");
            Assert.Less(Mathf.Abs(moved.y), 0.1f, "on the floor");
            Assert.Less(Vector3.Distance(cup.transform.position, cart.transform.position), 0.8f, "with its load");
            Doll.Grab.ServerDropHeld();
            Place(cup, InHall(-2.5f, 0.3f, 1f));
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(breakable.WouldCrack(bare), "bare again outside");
            cart.NetworkObject.Despawn(true);

            // Decoy: thrown, plays for its time and is gone.
            Doll.OwnerTeleport(InHall(0f, 0.05f, -1f), Hall.eulerAngles.y);
            yield return new WaitForSeconds(0.2f);
            Give("Decoy");
            Assert.IsTrue(gear.ServerUse(0));
            var decoy = Object.FindFirstObjectByType<DMDecoy>();
            yield return Until(() => heardSource == decoy.gameObject, 2f, "it plays");
            Assert.Greater(heardRadius, 10f);
            yield return Until(() => decoy == null, 12f, "it stops");

            // A weapon from the shelf: straight into the hand, one per dream.
            foreach (string weapon in new[] { "KnittingNeedle", "Slingshot" })
            {
                Give(weapon);
                Assert.IsTrue(gear.ServerUse(0), weapon);
                Assert.IsInstanceOf<DMWeapon>(Doll.Grab.HeldTool);
                Assert.IsFalse(gear.ServerUse(0), "one per dream");
                var taken = (DMWeapon)Doll.Grab.HeldTool;
                Doll.Grab.ServerDropHeld();
                yield return null;
                taken.NetworkObject.Despawn(true);
                yield return null;
            }

            // An old mop: stands there to be grabbed.
            int mops = DMValuable.All.Count(v => v is DMMop);
            Give("OldMop");
            Assert.IsTrue(gear.ServerUse(0));
            Assert.AreEqual(mops + 1, DMValuable.All.Count(v => v is DMMop));
            yield return new WaitForSeconds(0.3f);
            DMValuable mop = DMValuable.All.Last(v => v is DMMop);
            Assert.IsTrue(Doll.Grab.ServerGrab(mop, mop.GetComponentInChildren<Collider>().ClosestPoint(Doll.EyePosition)));
            Doll.Grab.ServerDropHeld();
            mop.NetworkObject.Despawn(true);
            yield return null;

            // Needle: a caught friend stands up where they lie (here a second ball, sewn up by hand for the only player).
            // Away from the bed, which would sew the ball up by itself.
            Doll.OwnerTeleport(InHall(0f, 0.05f, 1.5f), Hall.eulerAngles.y);
            yield return new WaitForSeconds(0.2f);
            Give("Needle");
            Assert.IsFalse(gear.ServerUse(0), "nobody to sew up");
            Vector3 at = Doll.transform.position;
            Doll.Down();
            yield return Until(() => DMCottonBall.Balls.Count == 1 && Doll == null, 3f, "caught");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(DMCottonBall.Balls[0].ServerReviveAt(at));
            yield return Until(() => Doll != null && DMCottonBall.Balls.Count == 0, 3f, "up again");
            Assert.Less(Vector3.Distance(Doll.transform.position, at), 0.5f, "right there");

            // Settling after a success: the wrapping and the decoy are gone, the cart is back and fresh.
            Give("Cart");
            DMLoadouts.Instance.ServerMarkUsed(0, 0);
            Workshop.FinishRound(true);
            Assert.AreEqual(0, Workshop.CountOf(Workshop.Rules.equipment.items.Single(i => i.name == "DMEquipment_Decoy")));
            Assert.AreEqual(0, Workshop.CountOf(Workshop.Rules.equipment.items.Single(i => i.name == "DMEquipment_Padding")));
            Assert.AreEqual(1, Workshop.CountOf(Workshop.Rules.equipment.items.Single(i => i.name == "DMEquipment_Cart")));
            Assert.IsFalse(DMLoadouts.Instance.Of(0).AnyUsed);

            // With the rule that a failure costs the equipment: someone leaves in the middle of the dream with the cart, then
            // it fails, and it is lost with them. What is marked to be kept is not.
            costly = Workshop.Rules;
            costly.losesEquipmentOnFailure = true;
            DMEquipmentData socks = Give("Socks");
            const ulong Leaver = 77;
            int cartIndex = Workshop.Rules.equipment.items.FindIndex(i => i.name == "DMEquipment_Cart");
            NetworkList<DMPlayerEntry> players = DMGameState.Instance.Players;
            players.Add(new DMPlayerEntry { ClientId = Leaver });
            DMLoadouts.Instance.ServerToggle(Leaver, cartIndex);
            Assert.IsTrue(DMLoadouts.Instance.Carries(Leaver, cartIndex));
            players.RemoveAt(players.Count - 1);
            Assert.AreEqual(0, DMLoadouts.Instance.TakenOf(cartIndex));
            Workshop.FinishRound(false);
            Assert.AreEqual(1, Workshop.CountOf(socks));
            Assert.AreEqual(0, Workshop.CountOf(Workshop.Rules.equipment.items[cartIndex]));
        }

        [Test]
        public void EveryItemOnTheShelfHasAnEffect()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DMEquipmentCatalog>("Assets/_DreamMovers/Data/Workshop/DMEquipmentCatalog_Default.asset");
            foreach (DMEquipmentData item in catalog.items)
            {
                Assert.IsNotNull(item.effect, item.name);
            }
        }
    }
}
#endif
