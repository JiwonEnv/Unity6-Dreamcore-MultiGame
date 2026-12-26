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
    /// <summary>Pointing something out: what it is called, that the mark goes along or stays, and that it ends.</summary>
    public class DMPointTests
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
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"dm_settings_point_{System.Guid.NewGuid():N}.json");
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
            Scene empty = SceneManager.CreateScene("DMPointTest Empty");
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
            Assert.IsTrue(Net.StartHost(), "host started");
            yield return Until(() => State != null && State.RoundState == DMRoundState.Playing && Doll != null, 40f, "the dream starts");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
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
            item.Body.rotation = Quaternion.identity;
            item.transform.SetPositionAndRotation(position, Quaternion.identity);
            Physics.SyncTransforms();
        }

        static Vector3 InHall(float x, float y, float z) => Hall.TransformPoint(new Vector3(x, y, z));

        static DMValuable Antique(System.Func<DMValuable, bool> which) => DMValuable.All.Where(v => v.CanExtract && !(v is DMCottonBall)).First(which);

        static DMPointed Pointed => Doll.Pointer.Pointed;

        static IEnumerator Point()
        {
            yield return new WaitForSeconds(Doll.Pointer.Settings.cooldown + 0.1f);
            Doll.ScriptedInput = new DMDollInput { Point = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PointingNamesWhatIsThereAndFollowsIt()
        {
            yield return StartDream();
            Doll.OwnerTeleport(InHall(0f, 0.05f, 0f), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.5f);
            var marks = Object.FindAnyObjectByType<DMPointMarks>();
            Assert.IsNull(Pointed, "nothing at first");

            // An antique: by its name, and the mark goes along with it.
            DMValuable item = Antique(v => v.MassKg < 10f);
            item.Body.isKinematic = true;
            Place(item, Doll.EyePosition + Hall.forward * 1.5f);
            yield return Point();
            Assert.IsNotNull(Pointed);
            Assert.AreEqual(item.Title, Pointed.Name);
            Assert.IsFalse(Pointed.IsDanger);
            Assert.AreEqual(1, marks.ShownCount);
            Vector3 before = Pointed.Position;
            Place(item, item.transform.position + Vector3.up * 0.5f);
            Assert.AreEqual(0.5f, Pointed.Position.y - before.y, 0.05f, "carried along");

            // Again at once: not yet.
            DMPointed first = Pointed;
            Doll.ScriptedInput = new DMDollInput { Point = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput { Point = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            Assert.AreSame(first, Pointed, "not that fast");

            // A monster: a warning, and it stays where it was seen.
            Place(item, InHall(0f, 0.5f, -2f));
            DMMonster monster = DMMonster.All.First(m => m is DMButler);
            monster.ServerPlace(InHall(0f, 0f, 2.5f), Hall.eulerAngles.y);
            Physics.SyncTransforms();
            yield return Point();
            Assert.AreEqual(monster.DisplayName, Pointed.Name);
            Assert.IsTrue(Pointed.IsDanger);
            Vector3 seen = Pointed.Position;
            monster.ServerPlace(InHall(0f, 0f, -2f), Hall.eulerAngles.y);
            yield return null;
            Assert.AreEqual(seen, Pointed.Position, "it does not show the monster through walls");

            // It ends by itself.
            yield return Until(() => Pointed == null, Doll.Pointer.Settings.seconds + 1f, "the mark goes");
            yield return null;
            Assert.AreEqual(0, marks.ShownCount);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SwitchedOffNothingIsPointedAt()
        {
            yield return StartDream();
            bool was = Doll.Pointer.Settings.enabled;
            Doll.Pointer.Settings.enabled = false;
            yield return Point();
            Assert.IsNull(Pointed);
            Doll.Pointer.Settings.enabled = was;
            Doll.OwnerSetPitch(60f);
            yield return Point();
            Assert.IsNotNull(Pointed);
            Assert.AreEqual("여기", Pointed.Name, "a place has no name");
        }
    }
}
