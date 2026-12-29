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
using UnityEngine.UIElements;
using static DreamMovers.Tests.DMTestKit;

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

        /// <summary>The bow around the crosshair points at who notices this player, also behind its back, and only if wanted.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheRingPointsAtWhoNoticesMe()
        {
            yield return StartDream();
            DMButler butler = Butler;
            DMNoticeRing ring = DMPrompts.Instance.Root.Q<DMNoticeRing>();
            ulong me = Doll.OwnerClientId;
            Doll.OwnerTeleport(Plan(300f, 0f) + Vector3.up * 0.05f, Yaw(0f));
            butler.ServerPlace(Plan(-200f, 0f), Yaw(0f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0f, butler.NoticeOf(me));
            Assert.AreEqual(0, ring.Count, "nobody notices anything");
            Assert.IsNull(ring.Turn);
            butler.ThinkPaused = false;
            yield return Until(() => butler.NoticeOf(me) > 0.15f, 12f, "it notices the doll");
            butler.ThinkPaused = true;
            yield return null;
            yield return null;
            Assert.AreEqual(0f, butler.NoticeOf(me + 1), "nobody else");
            Assert.AreEqual(0f, Horse.NoticeOf(me), "the blind one never");
            Assert.AreEqual(1, ring.Count);
            Assert.Greater(Mathf.Abs(ring.Turn.Value), 140f, "behind the back");
            bool wanted = DMSettings.Current.noticeRing;
            DMSettings.Current.noticeRing = false;
            yield return null;
            yield return null;
            DMSettings.Current.noticeRing = wanted;
            Assert.AreEqual(0, ring.Count, "switched off");
        }

        /// <summary>Something it knows lies elsewhere: it comes to look, about nobody in particular, and then knows the new place.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheButlerMindsWhatWasMoved()
        {
            yield return StartDream();
            DMButler butler = Butler;
            Assert.IsNotNull(((DMButlerProfile)butler.Profile).traces, "without it things may lie anywhere");
            // The doll is rooms away. One look at the house as it is.
            Doll.OwnerTeleport(DMGameMode.Instance.Generator.GetSpawnSlots("Item").OrderByDescending(s => s.Pose.position.sqrMagnitude).First().Pose.position + Vector3.up * 0.05f, 0f);
            butler.ServerPlace(Plan(-300f, 0f), Yaw(0f));
            butler.ThinkPaused = false;
            yield return null;
            yield return null;
            butler.ThinkPaused = true;
            DMValuable thing = DMValuable.All.Where(v => v.CanExtract && !v.IsPocketed && v.Quirk == null
                && Vector3.Distance(v.transform.position, Plan(100f, 0f)) > 4f).OrderBy(v => v.MassKg).First();
            thing.ServerPlace(Plan(100f, 0f) + Vector3.up * 0.3f, Quaternion.identity);
            yield return new WaitForSeconds(1.2f);
            butler.ServerPlace(Plan(-300f, 0f), Yaw(0f));
            butler.ThinkPaused = false;
            yield return Until(() => butler.State == DMMonsterState.Suspicious, 8f, "it sees that something is not in its place");
            Assert.IsNull(butler.Attention, "it does not know who it was");
            Assert.AreEqual(0f, butler.NoticeOf(Doll.OwnerClientId));
            float nearest = float.MaxValue;
            yield return Until(() =>
            {
                nearest = Mathf.Min(nearest, Vector3.Distance(butler.transform.position, thing.transform.position));
                return butler.State == DMMonsterState.Patrol;
            }, 18f, "it goes back to its rounds");
            Assert.Less(nearest, 2.5f, "it went there to look");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheHorseLooksAroundWhereItHeardSomething()
        {
            yield return StartDream();
            DMBellHorse horse = Horse;
            Assert.IsNotNull(horse.Profile.search, "without it the horse only stands there");
            Doll.OwnerTeleport(Plan(300f, 300f) + Vector3.up * 0.05f, Yaw(180f));
            horse.ServerPlace(Plan(-300f, 0f), Yaw(0f));
            yield return new WaitForSeconds(0.3f);
            horse.ThinkPaused = false;
            DMNoise.Report(Plan(0f, 0f), 20f, null);
            yield return Until(() => horse.State == DMMonsterState.Search, 8f, "it ran there");
            Vector3 ranTo = horse.transform.position;
            float farthest = 0f;
            yield return Until(() =>
            {
                farthest = Mathf.Max(farthest, horse.State == DMMonsterState.Search ? Vector3.Distance(horse.transform.position, ranTo) : 0f);
                return horse.State != DMMonsterState.Charge && horse.State != DMMonsterState.Search;
            }, 20f, "it gives up");
            Assert.Greater(farthest, 1f, "it did not only stand there");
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
            // That much every frame: counted, or a fast machine comes all the way around.
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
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

        /// <summary>Alone: up again by oneself, left alone by monsters for a moment, and only as often as the settings say.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator SomeoneAloneGetsUpOnce()
        {
            yield return StartDream();
            DMGameMode mode = DMGameMode.Instance;
            DMRoundSettings settings = DMGameState.Instance.Settings;
            mode.IgnoreAllDown = false;
            Assert.AreEqual(settings.soloGetUps, mode.SoloGetUp.Left);
            mode.SoloGetUp.Left = 1;
            Vector3 at = Plan(300f, 300f) + Vector3.up * 0.05f;
            Doll.OwnerTeleport(at, Yaw(180f));
            yield return new WaitForSeconds(0.2f);
            Doll.Down();
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(DMRoundState.Playing, DMGameState.Instance.RoundState, "not over yet");
            Assert.That(mode.SoloGetUp.SecondsLeft, Is.InRange(settings.soloGetUpSeconds - 1.5f, settings.soloGetUpSeconds));
            StringAssert.Contains("스스로 다시 일어난다", DMPrompts.Instance.WordsAt("headline-more"));
            yield return Until(() => Doll != null, settings.soloGetUpSeconds + 1f, "up again");
            Assert.Less(Doll.Motion.Size, 0.6f, "friends see it pop up from the floor");
            yield return null;
            float Sunk() => Doll.EyePosition.y - DMViewCamera.Instance.transform.position.y;
            Assert.Greater(Sunk(), 0.25f, "and it sees itself get up");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(1f, Doll.Motion.Size, 0.001f);
            Assert.Less(Sunk(), 0.05f);
            Assert.Less(Vector3.Distance(Doll.transform.position, at), 1.5f, "where the ball lay");
            Assert.IsTrue(Doll.IsSpared);
            Assert.AreEqual(0, mode.SoloGetUp.Left);

            // The butler stands right before it and sees nobody, until the time is up.
            Butler.ServerPlace(Doll.transform.position + Doll.transform.forward * 1.2f, Doll.Yaw + 180f);
            Butler.ThinkPaused = false;
            yield return new WaitForSeconds(settings.soloSpareSeconds - 2.5f);
            Assert.IsNotNull(Doll, "left alone");
            Assert.AreNotEqual(DMMonsterState.Chase, Butler.State);
            Butler.ThinkPaused = true;
            yield return Until(() => !Doll.IsSpared, 3f, "the moment is over");
            Doll.Down();
            yield return Until(() => DMGameState.Instance.RoundState == DMRoundState.Failed, 3f, "the second time it is over");
        }

        /// <summary>Along the row of friends, home, and home by itself when the friend is gone.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheCaughtPlayerLooksOutOfAFriendsEyes()
        {
            yield return StartDream();
            const ulong Friend = 901;
            DMGameState.Instance.Players.Add(new DMPlayerEntry { ClientId = Friend, Name = "친구" });
            GameObject prefab = Net.NetworkConfig.Prefabs.Prefabs.First(p => p.Prefab.GetComponent<DMDoll>() != null).Prefab;
            NetworkObject friend = Object.Instantiate(prefab, Plan(300f, -300f) + Vector3.up * 0.05f, Quaternion.Euler(0f, Yaw(90f), 0f)).GetComponent<NetworkObject>();
            friend.SpawnWithOwnership(Friend, true);
            var other = friend.GetComponent<DMDoll>();
            DMViewCamera view = DMViewCamera.Instance;
            yield return null;
            Assert.IsFalse(DMSpectateBar.Instance.IsShown, "not while up");

            Doll.Down();
            yield return Until(() => view.FollowedBall != null, 3f, "at the own ball first");
            yield return null;
            Assert.IsTrue(DMSpectateBar.Instance.IsShown);
            Renderer body = other.GetComponentsInChildren<MeshRenderer>().First(r => r.name == "Torso");
            view.Spectator.Turn(1);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(other, view.Spectator.Watched);
            Assert.IsNull(view.FollowedBall);
            Assert.Less(Vector3.Distance(other.EyePosition, view.transform.position), 0.05f, "from the friend's eyes");
            Assert.AreEqual(0f, Mathf.DeltaAngle(other.Yaw, view.transform.eulerAngles.y), 1f);
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, body.shadowCastingMode, "its body is not in the way");
            Assert.AreEqual("친구의 화면", DMSpectateBar.Instance.Root.Q<Label>("spectate-title").text);

            view.Spectator.Turn(1);
            Assert.IsNull(view.Spectator.Watched, "past the last one is home");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, body.shadowCastingMode);
            view.Spectator.Turn(-1);
            Assert.AreEqual(other, view.Spectator.Watched, "and back the other way");
            view.Spectator.GoHome();
            yield return null;
            Assert.IsNotNull(view.FollowedBall);

            view.Spectator.Turn(1);
            friend.Despawn(true);
            yield return null;
            yield return null;
            Assert.IsNull(view.Spectator.Watched, "nobody left to watch");
            Assert.IsNotNull(view.FollowedBall);
            yield return null;
            Assert.IsFalse(DMSpectateBar.Instance.IsShown);
        }

        /// <summary>The wheel: eight slots, picked with the mouse, seen on the body, over by itself or when the doll walks off.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator EmotesArePickedOnTheWheel()
        {
            var pick = new DMWheelPick();
            Assert.AreEqual(-1, pick.Slot(8), "the middle is nothing");
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                pick.Reset();
                pick.Push(new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 60f);
                Assert.AreEqual(i, pick.Slot(8));
            }
            yield return StartDream();
            DMEmoteSet set = Doll.Emote.Set;
            Assert.AreEqual(8, set.emotes.Count);
            Transform body = Doll.transform.Find("Body");
            for (int i = 0; i < set.emotes.Count; i++)
            {
                DMEmote emote = set.At(i);
                Assert.IsNotNull(emote);
                Assert.AreEqual(0f, emote.PoseAt(0f).lift, 1e-3f, "it starts from standing");
                Assert.IsTrue(Doll.Emote.Play(i));
                float most = 0f;
                for (float until = Time.time + Mathf.Min(emote.seconds, 1.5f) * 0.9f; Time.time < until;)
                {
                    most = Mathf.Max(most, Quaternion.Angle(Quaternion.identity, body.localRotation), Quaternion.Angle(Quaternion.identity, body.Find("Head").localRotation), body.localPosition.y * 100f);
                    yield return null;
                }
                Assert.Greater(most, 3f, emote.displayName + " is seen");
            }
            // The last one ends by itself.
            yield return Until(() => Doll.Emote.Current == null, 3f, "over");
            yield return new WaitForSeconds(0.4f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, body.localRotation), 0.5f, "straight again");

            // By the wheel: the third slot from the top, and the view stays while it is open.
            DMWheel wheel = DMWheel.Instance;
            wheel.Scripted = Vector2.zero;
            yield return null;
            yield return null;
            Assert.IsTrue(DMWheel.IsOpen);
            wheel.Scripted = null;
            yield return null;
            Assert.IsFalse(DMWheel.IsOpen);
            Assert.IsNull(Doll.Emote.Current, "let go in the middle: nothing");
            wheel.Scripted = new Vector2(80f, 0f);
            yield return null;
            yield return null;
            wheel.Scripted = null;
            yield return null;
            Assert.AreEqual(set.At(2), Doll.Emote.Current);
            yield return Until(() => Doll.Emote.Current == null, 3f, "over");

            // One that goes on until the doll walks.
            int looping = set.emotes.FindIndex(e => e.loops);
            Doll.Emote.Play(looping);
            yield return new WaitForSeconds(set.At(looping).seconds + 0.5f);
            Assert.AreEqual(set.At(looping), Doll.Emote.Current);
            Doll.ScriptedInput = new DMDollInput { Move = Vector2.up };
            yield return null;
            yield return null;
            Assert.IsNull(Doll.Emote.Current, "walking off ends it");
            Doll.ScriptedInput = new DMDollInput();
        }

        /// <summary>The own emote is seen from behind: the camera steps back, stays out of walls, goes around with the mouse and comes home.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator TheOwnEmoteIsSeenFromBehind()
        {
            yield return StartDream();
            DMViewCamera view = DMViewCamera.Instance;
            DMEmoteSet set = Doll.Emote.Set;
            int looping = set.emotes.FindIndex(e => e.loops);
            var torso = Doll.transform.Find("Body/Torso").GetComponent<Renderer>();
            Doll.ScriptedInput = new DMDollInput();
            view.ScriptedLook = Vector2.zero;
            yield return null;
            Assert.IsTrue(view.InOwnEyes);
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, torso.shadowCastingMode);
            float yaw = Doll.Yaw;

            Doll.Emote.Play(looping);
            yield return new WaitForSeconds(set.view.outSeconds + 0.3f);
            Assert.IsFalse(view.InOwnEyes);
            // All the way round: wherever the walls are, it stays on the doll's side of them.
            float furthest = 0f;
            for (int i = 0; i < 24; i++)
            {
                view.ScriptedLook = new Vector2(15f, 0f);
                yield return null;
                view.ScriptedLook = Vector2.zero;
                yield return null;
                Vector3 at = view.transform.position;
                float away = Vector3.Distance(Doll.EyePosition, at);
                furthest = Mathf.Max(furthest, away);
                Assert.IsFalse(DMPhysics.StaticLinecast(Doll.EyePosition, at, Doll.transform), "a wall between");
                Assert.IsFalse(Physics.CheckSphere(at, view.Camera.nearClipPlane, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "inside of something");
                Assert.AreEqual(away >= set.view.showBodyFrom, torso.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On, $"the body, {away:0.00} m away");
            }
            Assert.AreEqual(set.view.distance, furthest, 0.05f, "somewhere there is room");
            Assert.AreEqual(yaw, Doll.Yaw, 0.01f, "looking around does not turn the doll");

            Doll.ScriptedInput = new DMDollInput { Move = Vector2.up };
            yield return new WaitForSeconds(set.view.backSeconds + 0.2f);
            Assert.IsTrue(view.InOwnEyes);
            Assert.Less(Vector3.Distance(Doll.EyePosition, view.transform.position), 0.12f);
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, torso.shadowCastingMode);
            Doll.ScriptedInput = new DMDollInput();
            view.ScriptedLook = null;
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

            motion.Move(0f, 1f, default, 0.02f);
            Assert.Less(motion.HeadPitch, -Doll.Settings.talkTip * 0.8f, "a loud word tips the head at once");
        }
    }
}
#endif
