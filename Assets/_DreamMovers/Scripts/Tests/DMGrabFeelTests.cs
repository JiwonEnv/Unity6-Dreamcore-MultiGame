using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProcLevelGen;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static DreamMovers.Tests.DMTestKit;

namespace DreamMovers.Tests
{
    /// <summary>
    /// What lifting feels like: the thread shows how near it is to snapping, snaps when the item stays behind, and the view
    /// dips for a moment on a heavy lift, unless the player asked for less motion. And what hiding feels like.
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
            Assert.Less(Vector3.Distance(Thread.GetPosition(Thread.positionCount - 1), heavy.transform.position), 1.5f, "all the way to it");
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
            Assert.AreEqual(0f, Grab.Strain);
            yield return Until(() => Doll.transform.Find("Grab Thread End") != null, 1f, "it parts in the middle");
            LineRenderer farEnd = Doll.transform.Find("Grab Thread End").GetComponent<LineRenderer>();
            yield return Until(() => !Thread.enabled && !farEnd.enabled, 1f, "both ends fly back and are gone");
            heavy.Body.isKinematic = false;

            // "화면 움직임 줄이기": the view stays where it is.
            DMSettings.Current.reduceMotion = true;
            yield return Stand();
            yield return Lift(heavy, deepest => dip = deepest);
            Assert.Less(dip, 0.001f, "no dip with less motion");
        }

        /// <summary>How far the thread swings to the sides at most within this time (m), and the brightest its blue got.</summary>
        static IEnumerator WatchTheThread(float seconds, System.Action<float, float> seen)
        {
            float widest = 0f, brightest = 0f;
            var look = new MaterialPropertyBlock();
            for (float until = Time.time + seconds; Time.time < until;)
            {
                yield return null;
                Vector3 from = Thread.GetPosition(0);
                Vector3 side = Vector3.Cross(Thread.GetPosition(Thread.positionCount - 1) - from, Vector3.up).normalized;
                for (int i = 0; i < Thread.positionCount; i++)
                {
                    widest = Mathf.Max(widest, Mathf.Abs(Vector3.Dot(Thread.GetPosition(i) - from, side)));
                }
                Thread.GetPropertyBlock(look);
                brightest = Mathf.Max(brightest, look.GetColor("_BaseColor").b);
            }
            seen(widest, brightest);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheThreadSwingsWhenTheItemBumpsAndFlashesWhenItCracks()
        {
            yield return StartDream();
            yield return Stand();
            DMValuable item = Antique(v => v.MassKg < 6f && !v.IsSturdy && v.MaxCracks > 1 && v.GetComponent<DMImpactSensor>() != null);
            DMBreakable breakable = item.GetComponent<DMBreakable>();
            DMImpactSensor sensor = item.GetComponent<DMImpactSensor>();
            yield return Lift(item, _ => { });
            yield return new WaitForSeconds(1f);
            int cracks = breakable.Cracks;

            float wide = 0f, bright = 0f;
            IEnumerator Knock(float share)
            {
                if (share > 0f)
                {
                    sensor.ServerKnock(breakable.CrackSpeed * share, item.transform.position);
                }
                yield return WatchTheThread(0.3f, (w, b) => (wide, bright) = (w, b));
                yield return new WaitForSeconds(0.4f);
            }
            yield return Knock(0f);
            float calm = wide, plain = bright;
            yield return Knock(0.2f);
            Assert.Less(wide, calm + 0.005f, "a touch is nothing");
            yield return Knock(0.6f);
            float bump = wide;
            Assert.Greater(bump, calm + 0.01f, "a bump swings it");
            Assert.AreEqual(cracks, breakable.Cracks);
            yield return Knock(0.95f);
            Assert.Greater(wide, bump + 0.01f, "nearly cracked: wider");
            Assert.AreEqual(plain, bright, 0.05f, "but no flash");
            yield return Knock(1.05f);
            Assert.AreEqual(cracks + 1, breakable.Cracks);
            Assert.Greater(bright, plain + 0.15f, "a crack flashes");
            Assert.AreSame(item, Grab.HeldValuable, "and it is still held");

            // "화면 움직임 줄이기": only the colour.
            DMSettings.Current.reduceMotion = true;
            yield return Knock(0.95f);
            Assert.Less(wide, 0.002f, "no swinging");
        }

        /// <summary>How far the view is from the doll's eyes, and which way it looks from where the doll does (degrees).</summary>
        static float ViewBehind => Vector3.Distance(DMViewCamera.Instance.transform.position, Doll.EyePosition);
        static float ViewTurn => Quaternion.Angle(DMViewCamera.Instance.transform.rotation, Doll.ViewRotation);

        /// <summary>In or out; how far behind the doll the view was in the first frame, and how steeply it looked at most.</summary>
        static IEnumerator GoThroughDoors(System.Action<float, float> seen)
        {
            int before = Doll.TimesThroughDoors;
            Doll.ServerInteract();
            yield return Until(() => Doll.TimesThroughDoors != before, 2f, "through the doors");
            yield return null;
            float first = ViewBehind;
            float steepest = 0f;
            for (float until = Time.time + 0.7f; Time.time < until;)
            {
                steepest = Mathf.Max(steepest, Mathf.Abs(Mathf.DeltaAngle(0f, DMViewCamera.Instance.transform.eulerAngles.x)));
                yield return null;
            }
            seen(first, steepest);
            Assert.Less(ViewBehind, 0.02f, "it is there in the end");
            Assert.Less(ViewTurn, 0.5f, "and looks where the doll does");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheViewGoesThroughTheWardrobeDoors()
        {
            yield return StartDream();
            yield return Stand();
            DMHidingSpot spot = DMHidingSpot.All[0];
            Vector3 front = spot.transform.TransformPoint(new Vector3(0f, 0.05f, spot.Size.z * 0.5f + 0.6f));
            Doll.OwnerTeleport(front, spot.transform.eulerAngles.y + 180f);
            yield return new WaitForSeconds(0.3f);
            Assert.Less(ViewBehind, 0.1f, "put somewhere else it is there at once");

            float first = 0f, steepest = 0f;
            yield return GoThroughDoors((f, s) => (first, steepest) = (f, s));
            Assert.IsTrue(Doll.IsHiding);
            Assert.Greater(first, 0.4f, "the view still stands outside");
            Assert.Less(steepest, 5f, "it turns around, not over");
            yield return GoThroughDoors((f, s) => (first, steepest) = (f, s));
            Assert.IsFalse(Doll.IsHiding);
            Assert.Greater(first, 0.4f, "and comes out the same way");

            // "화면 움직임 줄이기": straight there.
            DMSettings.Current.reduceMotion = true;
            Doll.OwnerTeleport(front, spot.transform.eulerAngles.y + 180f);
            yield return new WaitForSeconds(0.3f);
            yield return GoThroughDoors((f, s) => (first, steepest) = (f, s));
            Assert.Less(first, 0.02f, "no way in between");

            // A monster that looks into it is heard, but calls no other monster.
            bool heard = false;
            int noises = 0;
            void Hear(DMSound sound, Vector3 at) => heard |= sound == DMSounds.List.Find(DMSoundCue.WardrobeDoor);
            void Count(Vector3 at, float radius, GameObject source, DMNoiseKind kind) => noises += kind == DMNoiseKind.Door ? 1 : 0;
            DMSounds.Heard += Hear;
            DMNoise.Heard += Count;
            spot.ServerLookInside();
            yield return Until(() => heard, 1f, "the doors are heard");
            DMSounds.Heard -= Hear;
            DMNoise.Heard -= Count;
            Assert.AreEqual(0, noises);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator HeavyThingsSlowTheDollAndFriendsShareThem()
        {
            yield return StartDream();
            yield return Stand();
            DMValuable small = Antique(v => v.MassKg < 1f);
            DMValuable large = Antique(v => v.MassKg > Grab.MaxLiftKg);
            Assert.AreEqual(1f, Grab.WalkScale, "empty hands");
            yield return Lift(small, _ => { });
            Assert.AreEqual(1f, Grab.WalkScale, 0.001f, "nothing to speak of");
            Grab.ServerDropHeld();
            yield return Lift(large, _ => { });
            float alone = Grab.WalkScale;
            Assert.Less(alone, 0.8f, "dragged alone");
            Assert.Greater(alone, 0.6f, "never stuck");
            large.AddHolder();
            yield return null;
            Assert.Greater(Grab.WalkScale, alone + 0.03f, "a friend carries half");
            large.RemoveHolder();
            Grab.ServerDropHeld();
            Assert.AreEqual(1f, Grab.WalkScale);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheLongerItIsHeldTheFurtherItFlies()
        {
            yield return StartDream();
            yield return Stand();
            DMThrowSettings way = Doll.Throw.Settings;
            Assert.Greater(way.SpeedFor(1f, 1f), way.SpeedFor(1f, 0f) * 2f, "wound up");
            Assert.Greater(way.SpeedFor(1f, 1f), way.SpeedFor(30f, 1f) * 2f, "heavy things do not fly");

            DMValuable item = Antique(v => v.MassKg < 1f);
            Assert.IsFalse(Doll.Throw.ServerThrow(Vector3.forward, 1f), "nothing to throw");
            float tapped = 0f, full = 0f;
            yield return Throw(item, 0f, speed => tapped = speed);
            Assert.IsNull(Grab.HeldValuable, "gone");
            yield return Throw(item, way.windUpSeconds + 0.2f, speed => full = speed);
            Assert.Greater(full, way.fastest * 0.8f);
            Assert.Less(tapped, full * 0.6f);

            // Let go of the thread first: it only falls.
            yield return Stand();
            yield return Lift(item, _ => { });
            Doll.ScriptedInput = new DMDollInput { ThrowPressed = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Doll.Throw.Power, 0.3f);
            Assert.IsNotNull(Doll.Throw.HudData, "the ring is there");
            Doll.ScriptedInput = new DMDollInput { GrabReleased = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput { ThrowReleased = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            Assert.IsNull(Doll.Throw.HudData);
            Assert.IsNull(Grab.HeldValuable);
            Vector3 flat = Vector3.ProjectOnPlane(item.Body.linearVelocity, Vector3.up);
            Assert.Less(flat.magnitude, 2f, "not thrown");
        }

        /// <summary>Takes it, holds the button this long and lets go; how fast it left.</summary>
        static IEnumerator Throw(DMValuable item, float seconds, System.Action<float> speed)
        {
            yield return Stand();
            yield return Lift(item, _ => { });
            Doll.ScriptedInput = new DMDollInput { ThrowPressed = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            yield return new WaitForSeconds(seconds);
            Doll.ScriptedInput = new DMDollInput { ThrowReleased = true };
            yield return null;
            Doll.ScriptedInput = new DMDollInput();
            speed(item.Body.linearVelocity.magnitude);
        }
    }
}
