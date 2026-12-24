using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>
    /// The doll's pocket in the generated dream, worked with the player's own keys: what fits, one slot in the hand at a time,
    /// out of reach of knocks while inside, out again to be delivered, and everything on the floor when its doll is caught.
    /// </summary>
    public class DMPocketTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        string settingsPath;

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static Transform Hall => DMGameMode.Instance.Generator.transform;
        static DMDoll Doll => DMDoll.Local;

        [SetUp]
        public void UseTestSettings()
        {
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"dm_settings_pocket_{System.Guid.NewGuid():N}.json");
            DMSettings.PathOverride = settingsPath;
            DMSettings.Reload();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (Net != null)
            {
                Net.Shutdown();
                Object.Destroy(Net.gameObject);
            }
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "time runs again after the room closes");
            Assert.Less(Vector3.Angle(Physics.gravity, Vector3.down), 0.01f, "gravity is level again after the room closes");
            Scene empty = SceneManager.CreateScene("DMPocketTest Empty");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            DMSettings.PathOverride = null;
            DMSettings.Reload();
            if (System.IO.File.Exists(settingsPath))
            {
                System.IO.File.Delete(settingsPath);
            }
        }

        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            PLGGenerator generator = DMGameMode.Instance.Generator;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(generator, false);
            AskForMonsters();
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => State != null && State.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
        }

        /// <summary>Weapons lie in a dream that asks for monsters.</summary>
        static void AskForMonsters()
        {
            var tasks = (DMObjectiveSet)Field(typeof(DMGameMode), "objectiveSet").GetValue(DMGameMode.Instance);
            Field(typeof(DMObjective), "weight").SetValue(tasks.Defeat, 1);
            Field(typeof(DMObjective), "always").SetValue(tasks.Defeat, true);
        }

        static FieldInfo Field(System.Type type, string name) =>
            type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? (type.BaseType != null ? Field(type.BaseType, name) : null);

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
            item.Body.rotation = Quaternion.identity;
            item.transform.SetPositionAndRotation(position, Quaternion.identity);
            Physics.SyncTransforms();
        }

        static Vector3 InHall(float x, float y, float z) => Hall.TransformPoint(new Vector3(x, y, z));

        static DMValuable Antique(System.Func<DMValuable, bool> which) => DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall)).First(which);

        static DMPocket Pocket => Doll.Pocket;
        static DMHotbar Bar => Object.FindFirstObjectByType<DMHotbar>();

        static IEnumerator Press(DMDollInput input)
        {
            Doll.ScriptedInput = input;
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            yield return null;
            yield return null;
        }

        /// <summary>In front of the eyes, for the next frame.</summary>
        static void Show(DMValuable item) => Place(item, Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1.3f);

        static IEnumerator Stand()
        {
            Doll.OwnerTeleport(InHall(0f, 0.05f, 0f), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.3f);
        }

        static DMValuable[] Small(int count) => DMValuable.All.Where(v => !(v is IDMHandTool) && Pocket.Settings.Fits(v)).OrderBy(v => v.CurrentValue).Take(count).ToArray();

        [UnityTest, Timeout(180000)]
        public IEnumerator SmallThingsGoIntoThePocketAndOutAgain()
        {
            yield return StartDream();
            yield return Stand();
            Assert.AreEqual(4, Pocket.Count);
            Assert.AreEqual(DMPocket.None, Pocket.Chosen);
            DMValuable[] small = Small(5);
            Assert.AreEqual(5, small.Length, "enough small antiques in the dream");
            Assert.IsFalse(Pocket.Settings.Fits(Antique(v => v.MassKg > 5f)), "large things are carried");

            // Looked at, the key puts it away: out of sight, touching nothing.
            DMValuable cup = small[0];
            Show(cup);
            yield return Press(new DMDollInput { Interact = true });
            Assert.AreSame(cup, Pocket.Item(0));
            Assert.IsTrue(cup.IsPocketed && cup.Body.isKinematic);
            Assert.IsFalse(cup.GetComponentsInChildren<Collider>().Any(c => c.enabled), "nothing can knock it");
            Assert.IsFalse(cup.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "not in the hand yet");
            Assert.IsNull(Doll.Grab.HeldValuable);

            // Its key: in the hand to be seen, still in the pocket. Again: away.
            yield return Press(new DMDollInput { Pocket = 1 });
            yield return null;
            Assert.AreEqual(0, Pocket.Chosen);
            Assert.AreSame(cup, Pocket.InHand);
            Assert.IsTrue(cup.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "seen in the hand");
            Assert.AreEqual("1", Bar.Pocket(0).Key);
            StringAssert.Contains(cup.DisplayName, Bar.Line);
            yield return Press(new DMDollInput { Pocket = 1 });
            Assert.AreEqual(DMPocket.None, Pocket.Chosen);
            Assert.IsFalse(cup.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "away again");

            // From the thread, too. Four fill it; the fifth stays where it is.
            Show(small[1]);
            yield return Press(new DMDollInput { GrabPressed = true });
            Assert.AreSame(small[1], Doll.Grab.HeldValuable);
            yield return Press(new DMDollInput { Interact = true });
            Assert.AreSame(small[1], Pocket.Item(1));
            Assert.IsNull(Doll.Grab.HeldValuable);
            for (int i = 2; i < 5; i++)
            {
                Show(small[i]);
                yield return Press(new DMDollInput { Interact = true });
            }
            Assert.AreSame(small[3], Pocket.Item(3));
            Assert.IsFalse(small[4].IsPocketed, "no slot left");

            // The wheel goes around.
            yield return Press(new DMDollInput { HoldDistance = -1f });
            Assert.AreEqual(0, Pocket.Chosen);
            yield return Press(new DMDollInput { HoldDistance = 1f });
            Assert.AreEqual(3, Pocket.Chosen);
            yield return Press(new DMDollInput { HoldDistance = -1f });
            Assert.AreEqual(0, Pocket.Chosen);

            // The grab button takes it out onto the thread, unharmed.
            yield return new WaitForSeconds(0.2f);
            yield return Press(new DMDollInput { GrabPressed = true });
            Assert.AreSame(cup, Doll.Grab.HeldValuable);
            Assert.IsFalse(cup.IsPocketed);
            Assert.IsNull(Pocket.Item(0));
            Assert.IsTrue(cup.GetComponentsInChildren<Collider>().Any(c => c.enabled));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, cup.Cracks);
            Assert.Less(Vector3.Distance(cup.transform.position, Doll.EyePosition), 2f);
            Doll.Grab.ServerDropHeld();

            // The other key lays it on the floor, which does not crack it.
            yield return Press(new DMDollInput { Pocket = 2 });
            yield return new WaitForSeconds(0.1f);
            yield return Press(new DMDollInput { Drop = true });
            Assert.IsNull(Pocket.Item(1));
            Assert.IsFalse(small[1].IsPocketed);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0, small[1].Cracks);
            float height = Hall.InverseTransformPoint(small[1].transform.position).y;
            Assert.That(height, Is.InRange(-0.05f, 0.6f), "on the floor");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ToolsTakeASlotAndEverythingFallsWhenCaught()
        {
            yield return StartDream();
            yield return Stand();
            DMGameMode.Instance.IgnoreAllDown = true;
            DMWeapon[] weapons = DMValuable.All.OfType<DMWeapon>().ToArray();
            DMWeapon needle = weapons.First(w => w is DMMeleeWeapon);
            DMWeapon slingshot = weapons.First(w => w is DMRangedWeapon);

            Show(needle);
            yield return Press(new DMDollInput { GrabPressed = true });
            Assert.AreSame(needle, Doll.Grab.HeldTool);
            Assert.AreSame(needle, Pocket.Item(0));
            Assert.AreEqual(0, Pocket.Chosen);

            // A second tool: the first goes away, not down.
            Assert.IsTrue(DMFightCheck.Take(Doll, slingshot));
            yield return null;
            yield return null;
            Assert.AreSame(slingshot, Doll.Grab.HeldTool);
            Assert.IsTrue(needle.IsPocketed);
            Assert.AreEqual(1, Pocket.Chosen);
            Assert.AreEqual(State.ShotsLeft.ToString(), Bar.Pocket(1).Count, "the buttons on its slot");
            yield return new WaitForSeconds(0.35f);

            // Something small beside it, without letting go of the tool.
            DMValuable cup = Small(1)[0];
            Show(cup);
            yield return Press(new DMDollInput { Interact = true });
            Assert.AreSame(cup, Pocket.Item(2));
            Assert.AreSame(slingshot, Doll.Grab.HeldTool);

            // Back and forth by key.
            yield return Press(new DMDollInput { Pocket = 1 });
            yield return null;
            Assert.AreSame(needle, Doll.Grab.HeldTool);
            Assert.IsTrue(slingshot.IsPocketed && !needle.IsPocketed);
            Assert.IsTrue(needle.GetComponentsInChildren<Renderer>().Any(r => r.enabled));
            Assert.IsFalse(slingshot.GetComponentsInChildren<Renderer>().Any(r => r.enabled));
            yield return Press(new DMDollInput { Pocket = 1 });
            Assert.IsNull(Doll.Grab.HeldValuable, "empty hands");
            Assert.IsTrue(needle.IsPocketed);

            // In a wardrobe the hands are empty; what is in the pocket stays there.
            yield return new WaitForSeconds(0.35f);
            yield return Press(new DMDollInput { Pocket = 1 });
            Doll.EnterHiding(Object.FindFirstObjectByType<DMHidingSpot>(), Doll.transform.position, 0f);
            yield return null;
            Assert.IsTrue(needle.IsPocketed);
            Pocket.ServerChoose(1);
            Assert.IsTrue(slingshot.IsPocketed, "nothing is taken out in there");
            Doll.LeaveHiding(InHall(0f, 0.05f, 0f));
            yield return new WaitForSeconds(0.3f);

            // Caught: all of it lies around, whole.
            yield return Press(new DMDollInput { Pocket = 2 });
            Vector3 at = Doll.transform.position;
            Doll.Down();
            yield return new WaitForSeconds(0.8f);
            foreach (DMValuable item in new DMValuable[] { needle, slingshot, cup })
            {
                Assert.IsTrue(item != null && item.IsSpawned && !item.IsPocketed && item.NumHolders == 0, "out of the pocket");
                Assert.IsTrue(item.GetComponentsInChildren<Collider>().Any(c => c.enabled), item.DisplayName);
                Assert.IsFalse(item.Body.isKinematic, item.DisplayName);
                Assert.Less(Vector3.Distance(item.transform.position, at), 2.5f, item.DisplayName);
            }
            Assert.AreEqual(0, cup.Cracks);
        }
    }
}
