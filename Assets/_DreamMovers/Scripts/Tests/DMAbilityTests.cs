#if UNITY_EDITOR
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
    /// <summary>What the monsters can do, step by step: the warning, the thing itself, the moment they are open, and the rest.</summary>
    public class DMAbilityTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        static NetworkManager Net => NetworkManager.Singleton;
        static DMDoll Doll => DMDoll.Local;
        static DMButler Butler => DMMonster.All.OfType<DMButler>().First();
        static DMBellHorse Horse => DMMonster.All.OfType<DMBellHorse>().First();

        int rings;

        [SetUp]
        public void SetUp()
        {
            rings = 0;
            DMNoise.Heard += Count;
        }

        void Count(Vector3 at, float radius, GameObject source, DMNoiseKind kind)
        {
            if (kind == DMNoiseKind.Bell)
            {
                rings++;
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DMNoise.Heard -= Count;
            if (Net != null)
            {
                Net.Shutdown();
                Object.Destroy(Net.gameObject);
            }
            yield return null;
            Scene empty = SceneManager.CreateScene($"DMAbility Empty {System.Guid.NewGuid():N}");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; --i)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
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

        static IEnumerator StartDream()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            // The start room is the arena here.
            Object.FindAnyObjectByType<DMSafeZone>().gameObject.SetActive(false);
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
        }

        static Vector3 Plan(float x, float y) => DMGameMode.Instance.Generator.transform.TransformPoint(PLGSpace.ToUnity(new Vector3(x, y, 0f)));

        static float Yaw(float degrees) => DMGameMode.Instance.Generator.transform.eulerAngles.y + degrees;

        [UnityTest, Timeout(180000)]
        public IEnumerator TheBellCanBeStoppedAndTheGrabLeavesAnOpening()
        {
            yield return StartDream();
            DMButler butler = Butler;
            DMBellAbility bell = butler.GetComponent<DMBellAbility>();
            Doll.OwnerTeleport(Plan(300f, 0f) + Vector3.up * 0.05f, Yaw(180f));
            butler.ServerPlace(Plan(-200f, 0f), Yaw(0f));
            yield return new WaitForSeconds(0.3f);

            // Hit while the bell is still going up: it does not ring, and not right afterwards either.
            butler.ThinkPaused = false;
            yield return Until(() => butler.State == DMMonsterState.Chase, 12f, "it sees the doll");
            yield return Until(() => bell.Phase == DMAbilityPhase.Windup, 1f, "the bell goes up");
            Assert.AreEqual(0, rings, "a warning first");
            Assert.IsTrue(butler.Health.ServerHit(new DMDefeatHit(1, 0.5f, Doll.transform.position)));
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, rings, "the blow stopped it");
            Assert.IsFalse(bell.IsBusy);

            // Left alone it rings, once every few seconds.
            yield return Until(() =>
            {
                // Out of its reach all the time.
                if (Vector3.Distance(Doll.transform.position, butler.transform.position) < 2.5f)
                {
                    butler.ServerPlace(Plan(-200f, 0f), Yaw(0f));
                }
                return rings == 1;
            }, 15f, "it rings after all");
            Assert.That(bell.Phase, Is.EqualTo(DMAbilityPhase.Active).Or.EqualTo(DMAbilityPhase.Recovery));
            butler.ThinkPaused = true;

            // A grab that misses leaves it standing for a moment.
            Doll.OwnerTeleport(Plan(0f, 0f) + Vector3.up * 0.05f, Yaw(0f));
            butler.ServerPlace(Plan(80f, 0f), Yaw(180f));
            yield return new WaitForSeconds(0.3f);
            butler.ThinkPaused = false;
            yield return Until(() => butler.IsReaching, 2f, "it reaches");
            Doll.OwnerTeleport(Plan(300f, 300f) + Vector3.up * 0.05f, Yaw(0f));
            yield return Until(() => butler.Catch.Phase == DMAbilityPhase.Recovery, 1f, "it missed");
            Assert.IsNotNull(Doll);
            Doll.OwnerTeleport(Plan(0f, 0f) + Vector3.up * 0.05f, Yaw(0f));
            Vector3 stood = butler.transform.position;
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(butler.IsReaching, "not again at once");
            Assert.Less(Vector3.Distance(stood, butler.transform.position), 0.05f, "it stands");
            yield return Until(() => Doll == null, 4f, "then it catches who stayed");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheHorseIsWindedAfterItsRun()
        {
            yield return StartDream();
            DMBellHorse horse = Horse;
            DMChargeAbility charge = horse.GetComponent<DMChargeAbility>();
            Doll.OwnerTeleport(Plan(300f, 300f) + Vector3.up * 0.05f, Yaw(180f));
            horse.ServerPlace(Plan(-300f, 0f), Yaw(0f));
            yield return new WaitForSeconds(0.3f);
            horse.ThinkPaused = false;
            Vector3 goal = Plan(200f, 0f);
            DMNoise.Report(goal, 20f, null);
            yield return null;
            Assert.IsTrue(horse.IsRearing);
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(horse.PoseRoot.localPosition.y, 0.1f, "it rears where everyone can see it");
            yield return Until(() => charge.Phase == DMAbilityPhase.Active, 1f, "it runs");
            yield return Until(() => charge.Phase == DMAbilityPhase.Recovery, 4f, "it gets there");
            yield return null;
            Assert.AreEqual(DMMonsterState.Search, horse.State);

            // Out of breath: right in front of it nobody is caught, and a new sound has to wait.
            Doll.OwnerTeleport(horse.transform.position + horse.transform.right * 0.95f + Vector3.up * 0.05f, Yaw(0f));
            DMNoise.Report(Plan(-300f, 0f), 20f, null);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(DMAbilityPhase.Recovery, charge.Phase);
            Assert.IsFalse(horse.IsReaching);
            Assert.IsNotNull(Doll);
            Doll.OwnerTeleport(Plan(300f, 300f) + Vector3.up * 0.05f, Yaw(180f));
            yield return Until(() => horse.IsRearing, 1.5f, "then it goes for the sound it heard meanwhile");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheHorseTurnsItsNeckAndItsLegsWalk()
        {
            yield return StartDream();
            DMBellHorse horse = Horse;
            DMMonsterGait gait = horse.GetComponent<DMMonsterGait>();
            int steps = 0;
            gait.Stepped += () => steps++;
            Doll.OwnerTeleport(Plan(300f, 300f) + Vector3.up * 0.05f, Yaw(180f));
            horse.ServerPlace(Plan(-300f, 0f), Yaw(0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, steps, "being put somewhere is not walking");
            Assert.AreEqual(4, horse.Legs.Count);

            // A faint sound off to one side: the head is there before the body.
            horse.ThinkPaused = false;
            float before = horse.transform.eulerAngles.y;
            Vector3 aside = horse.transform.position + horse.transform.right * 2.8f;
            DMNoise.Report(aside, 5f, null);
            yield return Until(() => horse.State == DMMonsterState.Alert, 1f, "it heard that");
            float furthest = 0f;
            yield return Until(() =>
            {
                furthest = Mathf.Max(furthest, horse.NeckYaw);
                return Mathf.DeltaAngle(before, horse.transform.eulerAngles.y) > 80f;
            }, 2f, "the body comes round");
            Assert.Greater(furthest, 10f, "the neck went first");
            yield return Until(() => Mathf.Abs(horse.NeckYaw) < 5f, 1f, "and is straight again once the body faces it");

            // It runs: feet come down, and the legs next to each other go opposite ways.
            DMNoise.Report(Plan(200f, 0f), 20f, null);
            float widest = 0f;
            yield return Until(() =>
            {
                float left = Mathf.DeltaAngle(0f, horse.Legs[0].Hip.localEulerAngles.x);
                float right = Mathf.DeltaAngle(0f, horse.Legs[1].Hip.localEulerAngles.x);
                widest = Mathf.Max(widest, left - right);
                return horse.State == DMMonsterState.Search;
            }, 5f, "it gets there");
            Assert.That(steps, Is.InRange(2, 5), "5 m at 1.4 m a step");
            Assert.Greater(widest, 30f);

            // Standing there it only moves its neck.
            yield return new WaitForSeconds(1f);
            int stood = steps;
            float yaw = horse.transform.eulerAngles.y;
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(stood, steps);
            Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, horse.transform.eulerAngles.y), 1f);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheChaseIsHeardInTheMusic()
        {
            yield return StartDream();
            DMMusic music = DMSounds.Player.GetComponent<DMMusic>();
            yield return Until(() => music.Tension <= 0f, 7f, "nobody is after anyone");
            Doll.OwnerTeleport(Plan(200f, 0f) + Vector3.up * 0.05f, Yaw(180f));
            Butler.ServerPlace(Plan(-200f, 0f), Yaw(0f));
            Butler.ThinkPaused = false;
            yield return Until(() => Butler.State == DMMonsterState.Chase, 12f, "it sees the doll");
            Butler.ThinkPaused = true;
            yield return Until(() => music.Tension > 0.9f, 2f, "near and after someone");

            Doll.OwnerTeleport(Butler.transform.position + Vector3.right * 100f, 0f);
            float before = music.Tension;
            yield return new WaitForSeconds(0.5f);
            Assert.That(music.Tension, Is.InRange(0.5f, before - 0.05f), "it dies away, not at once");
            yield return Until(() => music.Tension <= 0f, 7f, "far away: over");

            // Caught: it stops at once.
            Doll.OwnerTeleport(Butler.transform.position + Vector3.right * 3f, 0f);
            yield return Until(() => music.Tension > 0.9f, 2f, "near again");
            Doll.Down();
            yield return Until(() => music.Tension <= 0f, 1.2f, "caught");
        }

        /// <summary>Someone who is caught reads who it was and what gave them away, and looks around while they wait.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheCaughtPlayerLearnsWhy()
        {
            yield return StartDream();
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMCaughtWhy why in System.Enum.GetValues(typeof(DMCaughtWhy)))
            {
                if (why != DMCaughtWhy.Unknown)
                {
                    Assert.IsNotEmpty(DMCaughtWords.What(why), why.ToString());
                    Assert.IsNotEmpty(DMCaughtWords.Tip(why), why.ToString());
                }
            }

            // It runs toward the butler, beside the music box: caught on top of it, it would be up again at once.
            Butler.ServerPlace(Plan(-300f, 300f), Yaw(0f));
            Doll.OwnerTeleport(Plan(300f, 300f) + Vector3.up * 0.05f, Yaw(180f));
            Doll.ScriptedInput = new DMDollInput { Move = Vector2.up, Sprint = true };
            yield return new WaitForSeconds(0.25f);
            Butler.ThinkPaused = false;
            yield return Until(() => DMCottonBall.Balls.Count > 0, 12f, "caught");
            DMCottonBall ball = DMCottonBall.Balls[0];
            Assert.AreEqual(DMCaughtWhy.SeenRunning, ball.Cause.Why);
            Assert.AreEqual(Butler.DisplayName, ball.Cause.Monster.ToString());
            Butler.ThinkPaused = true;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(DMCaughtWords.Line(ball.Cause), DMPrompts.Instance.WordsAt("headline-why"));
            Assert.AreEqual(DMCaughtWords.Tip(ball.Cause.Why), DMPrompts.Instance.WordsAt("headline-tip"));

            // The view starts the way the doll was facing; the mouse turns it, and it stops short of upside down.
            DMViewCamera view = DMViewCamera.Instance;
            Assert.AreEqual(0f, Mathf.DeltaAngle(ball.FacingYaw, view.transform.eulerAngles.y), 1f);
            view.ScriptedLook = new Vector2(5f, 0f);
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(ball.FacingYaw, view.transform.eulerAngles.y)), 4f);
            view.ScriptedLook = new Vector2(0f, -30f);
            yield return new WaitForSeconds(0.3f);
            view.ScriptedLook = null;
            Assert.AreEqual(80f, view.transform.eulerAngles.x, 1f);

            // Back up, and then the horse, for a sound.
            Assert.IsTrue(ball.ServerReviveAt(Plan(300f, 300f) + Vector3.up * 0.05f));
            yield return Until(() => Doll != null && DMCottonBall.Balls.Count == 0, 3f, "up again");
            yield return new WaitForSeconds(0.3f);
            Assert.IsNull(DMPrompts.Instance.WordsAt("headline-why"));
            Butler.ServerPlace(Plan(-300f, -300f), Yaw(180f));
            Horse.ServerPlace(Plan(-200f, 300f), Yaw(0f));
            Horse.ThinkPaused = false;
            DMNoise.Report(Doll.transform.position, 20f, null, DMNoiseKind.Break);
            yield return Until(() => DMCottonBall.Balls.Count > 0, 6f, "caught by the horse");
            Assert.AreEqual(DMCaughtWhy.HeardBreak, DMCottonBall.Balls[0].Cause.Why);
        }

        /// <summary>What friends see: the head follows the view and the voice, and the body rocks only while walking.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheDollMovesForItsFriends()
        {
            yield return StartDream();
            DMDollMotion motion = Doll.Motion;
            Doll.OwnerTeleport(Plan(300f, 0f) + Vector3.up * 0.05f, Yaw(180f));
            Doll.OwnerSetPitch(20f);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(20f, motion.HeadPitch, 1f, "looks where its player looks");
            Assert.AreEqual(0f, motion.Rock, 0.3f, "standing still");
            Doll.OwnerSetPitch(-80f);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(-Doll.Settings.headUp, motion.HeadPitch, 1f, "but not further than a neck goes");
            Doll.OwnerSetPitch(0f);
            yield return new WaitForSeconds(0.6f);

            Doll.ScriptedInput = new DMDollInput { Move = Vector2.up };
            float left = 0f;
            float right = 0f;
            for (float until = Time.time + 1f; Time.time < until;)
            {
                left = Mathf.Max(left, motion.Rock);
                right = Mathf.Min(right, motion.Rock);
                yield return null;
            }
            Doll.ScriptedInput = new DMDollInput();
            Assert.Greater(left, 3f);
            Assert.Less(right, -3f);

            motion.Move(0f, 1f, 0.02f);
            Assert.Less(motion.HeadPitch, -Doll.Settings.talkTip * 0.8f, "a loud word tips the head at once");
        }
    }
}
#endif
