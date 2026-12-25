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
    /// What lifting feels like: the thread shows how near it is to snapping, snaps when the item stays behind, and the view
    /// dips for a moment on a heavy lift, unless the player asked for less motion.
    /// </summary>
    public class DMGrabFeelTests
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
            settingsPath = System.IO.Path.Combine(Application.temporaryCachePath, $"dm_settings_feel_{System.Guid.NewGuid():N}.json");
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
            Scene empty = SceneManager.CreateScene("DMGrabFeelTest Empty");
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

        static DMGrab Grab => Doll.Grab;
        static LineRenderer Thread => Doll.transform.Find("Grab Thread").GetComponent<LineRenderer>();
        static float ViewDepth => Doll.EyePosition.y - DMViewCamera.Instance.transform.position.y;

        static IEnumerator Stand()
        {
            Doll.OwnerTeleport(InHall(0f, 0.05f, 0f), Hall.eulerAngles.y);
            Doll.OwnerSetPitch(0f);
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>Takes hold of an item in front of the eyes; how deep the view dipped meanwhile.</summary>
        static IEnumerator Lift(DMValuable item, System.Action<float> dipped)
        {
            Vector3 at = Doll.EyePosition + Doll.ViewRotation * Vector3.forward * 1.6f;
            Place(item, at);
            Assert.IsTrue(Grab.ServerGrab(item, item.GetComponentInChildren<Collider>().ClosestPoint(Doll.EyePosition)), "grabbed");
            float deepest = 0f;
            for (float until = Time.time + 0.4f; Time.time < until;)
            {
                yield return null;
                deepest = Mathf.Max(deepest, ViewDepth);
            }
            dipped(deepest);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheThreadShowsItsStrainAndSnaps()
        {
            yield return StartDream();
            yield return Stand();
            DMValuable heavy = Antique(v => v.MassKg > Grab.MaxLiftKg * 0.4f && v.MassKg <= Grab.MaxLiftKg);

            float dip = 0f;
            yield return Lift(heavy, deepest => dip = deepest);
            Assert.AreSame(heavy, Grab.HeldValuable);
            Assert.Greater(dip, 0.008f, "the view gives a little under the weight");
            Assert.Less(dip, 0.06f, "a little");
            Assert.IsTrue(Thread.enabled, "the thread is seen");
            Assert.Less(Grab.Strain, 0.35f, "held without effort");
            float easy = Thread.widthMultiplier;

            // The item is stuck and the doll walks off: thinner thread first, then it snaps.
            heavy.Body.isKinematic = true;
            Vector3 back = -(Hall.rotation * Vector3.forward);
            Doll.OwnerTeleport(Doll.transform.position + back * 1.7f, Hall.eulerAngles.y);
            yield return new WaitForSeconds(0.5f);
            Assert.AreSame(heavy, Grab.HeldValuable, "not yet");
            Assert.Greater(Grab.Strain, 0.45f, "strained");
            Assert.Less(Thread.widthMultiplier, easy, "drawn thin");
            Doll.OwnerTeleport(Doll.transform.position + back * 1.5f, Hall.eulerAngles.y);
            yield return Until(() => Grab.HeldValuable == null, 3f, "the thread snaps");
            yield return null;
            Assert.IsFalse(Thread.enabled);
            Assert.AreEqual(0f, Grab.Strain);
            heavy.Body.isKinematic = false;

            // "화면 움직임 줄이기": the view stays where it is.
            DMSettings.Current.reduceMotion = true;
            yield return Stand();
            yield return Lift(heavy, deepest => dip = deepest);
            Assert.Less(dip, 0.001f, "no dip with less motion");
        }
    }
}
