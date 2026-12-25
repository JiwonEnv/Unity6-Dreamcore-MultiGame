using System.Collections;
using System.Collections.Generic;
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
    /// The monsters' senses on the generated map (UE5 test seed): the butler's candle cone, range and the desk with its
    /// tablecloth (a crouched doll fully under it stays hidden from every distance, one sticking out is seen), then a
    /// live spot: the butler chases and rings, the horse hears the bell. A test desk is built in the start room from
    /// the same numbers as the kit's desk (top at 80 cm, cloth down to 65 cm, 150 x 80 cm).
    /// </summary>
    public class DMMonsterTests
    {
        const int Seed = 535117761;
        const string ScenePath = "Assets/_DreamMovers/Scenes/ProcGen.unity";

        readonly List<string> failures = new List<string>();
        readonly List<GameObject> built = new List<GameObject>();

        static NetworkManager Net => NetworkManager.Singleton;
        static DMGameState State => DMGameState.Instance;
        static PLGGenerator Generator => DMGameMode.Instance.Generator;
        static DMButler Butler => DMMonster.All.OfType<DMButler>().FirstOrDefault();
        static DMBellHorse Horse => DMMonster.All.OfType<DMBellHorse>().FirstOrDefault();

        void Check(bool passed, string name, string detail = "")
        {
            Debug.Log($"[DMTest] {(passed ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : ": " + detail)}");
            if (!passed)
            {
                failures.Add($"{name}: {detail}");
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (GameObject go in built)
            {
                Object.Destroy(go);
            }
            if (Net != null)
            {
                Net.Shutdown();
                Object.Destroy(Net.gameObject);
            }
            yield return null;
            Scene empty = SceneManager.CreateScene($"DMMonster Empty {System.Guid.NewGuid():N}");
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

        /// <summary>Plan point of the start module (cm, X toward its door) to world.</summary>
        static Vector3 Plan(float x, float y, float z = 0f) => Generator.transform.TransformPoint(PLGSpace.ToUnity(new Vector3(x, y, z)));

        static float PlanYaw(float degrees) => Generator.transform.eulerAngles.y + degrees;

        /// <summary>A static box (no rigidbody: counts as cover) from plan center and size in cm.</summary>
        void Box(string name, Vector3 planCenter, Vector3 planSize)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = Plan(planCenter.x, planCenter.y, planCenter.z);
            go.transform.rotation = Generator.transform.rotation;
            go.transform.localScale = PLGSpace.ToUnity(planSize) * 1f;
            Vector3 s = go.transform.localScale;
            go.transform.localScale = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            built.Add(go);
        }

        /// <summary>The kit's desk (PLGLayout.MakeSampleModules) at plan (x, y): 80 cm along X, 150 cm along Y.</summary>
        void Desk(float x, float y, float sizeX, float sizeY)
        {
            const float clearance = 80f, top = 5f, leg = 8f, clothBottom = 65f, cloth = 3f;
            Box("TestDeskTop", new Vector3(x, y, clearance + top * 0.5f), new Vector3(sizeX, sizeY, top));
            float clothZ = (clothBottom + clearance) * 0.5f;
            float clothHeight = clearance - clothBottom;
            foreach (float side in new[] { -1f, 1f })
            {
                Box("TestDeskClothY", new Vector3(x, y + side * (sizeY - cloth) * 0.5f, clothZ), new Vector3(sizeX, cloth, clothHeight));
                Box("TestDeskClothX", new Vector3(x + side * (sizeX - cloth) * 0.5f, y, clothZ), new Vector3(cloth, sizeY - 2f * cloth, clothHeight));
            }
            foreach (Vector2 corner in new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(1f, 1f) })
            {
                Box("TestDeskLeg", new Vector3(x + corner.x * (sizeX - leg) * 0.5f, y + corner.y * (sizeY - leg) * 0.5f, clearance * 0.5f), new Vector3(leg, leg, clearance));
            }
            Physics.SyncTransforms();
        }

        static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ButlerSeesWhatTheSpecSays()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            // The start room is this test's arena for monsters; DMRulesTests covers it being a safe zone.
            Object.FindAnyObjectByType<DMSafeZone>().gameObject.SetActive(false);
            yield return null;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Generator, false);
            Assert.IsTrue(Net.StartHost(), "host started");
            float waited = 0f;
            while ((State == null || State.RoundState != DMRoundState.Playing || DMDoll.Local == null) && waited < 40f)
            {
                yield return null;
                waited += Time.deltaTime;
            }
            Assert.AreEqual(DMRoundState.Playing, State.RoundState, "round plays");
            Assert.IsNotNull(Butler, "butler");
            Assert.IsNotNull(Horse, "horse");
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            Horse.ServerPark();
            DMDoll doll = DMDoll.Local;

            // ---- Desk with a tablecloth: the short (80 cm) side toward the butler, the worst angle ----
            // Crouch in the open first: a standing doll would not fit under the top.
            doll.OwnerTeleport(Plan(300f, -200f, 5f), PlanYaw(0f));
            doll.ScriptedInput = new DMDollInput { Crouch = true };
            yield return Wait(0.6f);
            Desk(300f, 0f, 80f, 150f);
            doll.OwnerTeleport(Plan(300f, 0f, 5f), PlanYaw(0f));
            yield return Wait(0.4f);
            Check(doll.IsCrouched, "doll_crouched_under_desk");
            foreach (float meters in new[] { 1.5f, 2.5f, 3.5f, 4.5f, 6f, 7.5f })
            {
                Butler.ServerPlace(Plan(300f - meters * 100f, 0f), PlanYaw(0f));
                Check(!Butler.CanSee(doll, out _, out string why), $"under_desk_hidden_at_{meters:0.0}m", why);
            }
            // Sticking out of the cloth past the edge toward the butler: seen.
            doll.OwnerTeleport(Plan(300f - 50f, 0f, 5f), PlanYaw(0f));
            yield return Wait(0.3f);
            Butler.ServerPlace(Plan(300f - 450f, 0f), PlanYaw(0f));
            Check(Butler.CanSee(doll, out _, out string edgeWhy), "half_out_of_desk_seen_at_4m", edgeWhy);
            doll.ScriptedInput = new DMDollInput();
            foreach (GameObject go in built)
            {
                Object.Destroy(go);
            }
            built.Clear();
            yield return Wait(0.4f);

            // ---- Open floor: range and cone ----
            doll.OwnerTeleport(Plan(300f, -300f, 5f), PlanYaw(180f));
            yield return Wait(0.4f);
            Butler.ServerPlace(Plan(-300f, -300f), PlanYaw(0f));
            Check(Butler.CanSee(doll, out _, out string openWhy), "seen_in_the_open_at_6m", openWhy);
            Butler.ServerPlace(Plan(-300f, -300f), PlanYaw(180f));
            Check(!Butler.CanSee(doll), "not_seen_behind_its_back");
            Butler.ServerPlace(Plan(-300f, -300f), PlanYaw(90f));
            Check(!Butler.CanSee(doll), "not_seen_off_to_the_side");

            // ---- Around the light: side vision (slow), right next to it (any way it faces), at its feet ----
            Butler.ServerPlace(Plan(-100f, -300f), PlanYaw(45f));
            float sideRate = Butler.SightRateOf(doll);
            Butler.CanSee(doll, out _, out string sideWhy);
            Butler.ServerPlace(Plan(-100f, -300f), PlanYaw(0f));
            float straightRate = Butler.SightRateOf(doll);
            Check(sideRate > 0f && sideRate < straightRate * 0.8f, "noticed_slowly_at_the_side_of_its_eye", $"rate {sideRate:0.00} of {straightRate:0.00}, 45 deg aside at 4 m: {sideWhy}");
            Butler.ServerPlace(Plan(-100f, -300f), PlanYaw(90f));
            Check(!Butler.CanSee(doll), "not_seen_square_to_the_side_at_4m");
            Butler.ServerPlace(Plan(200f, -300f), PlanYaw(180f));
            Butler.CanSee(doll, out _, out string backWhy);
            Check(!Butler.CanSee(doll), "not_sensed_right_behind_it", backWhy);
            Butler.ServerPlace(Plan(200f, -300f), PlanYaw(90f));
            Butler.CanSee(doll, out _, out string besideWhy);
            Check(Butler.SightRateOf(doll) >= 1f, "sensed_right_beside_it", besideWhy);
            Butler.ServerPlace(Plan(170f, -300f), PlanYaw(0f));
            Check(Butler.CanSee(doll, out _, out string feetWhy) , "seen_at_its_feet_in_front", feetWhy);
            float standingScale = doll.SpotScale;
            doll.ScriptedInput = new DMDollInput { Crouch = true };
            yield return Wait(0.4f);
            Butler.ServerPlace(Plan(200f, -300f), PlanYaw(90f));
            Check(doll.IsCrouched && Butler.CanSee(doll) && doll.SpotScale < standingScale, "crouched_right_beside_it_is_noticed_slower", $"crouched {doll.IsCrouched}, scale {doll.SpotScale:0.00} of {standingScale:0.00}");
            doll.ScriptedInput = new DMDollInput();
            yield return Wait(0.4f);

            // ---- Live: suspicious, then sure: within a few seconds at 4.5 m, not at once ----
            Butler.ServerPlace(Plan(-150f, -300f), PlanYaw(0f));
            Vector3 horsePost = Horse.Post;
            bool horseInEarshot = Vector3.Distance(horsePost, Butler.transform.position) <= 40f;
            Butler.ThinkPaused = false;
            Horse.ThinkPaused = false;
            float started = Time.time;
            bool stopped = false;
            while (Butler.State != DMMonsterState.Chase && Time.time - started < 9f)
            {
                stopped |= Butler.State == DMMonsterState.Suspicious;
                yield return null;
            }
            float spotTime = Time.time - started;
            Check(stopped, "suspicious_first");
            Check(Butler.State == DMMonsterState.Chase && spotTime > 0.7f && spotTime < 8f, "spotted_and_chased", $"{Butler.State} after {spotTime:0.00} s");
            Check(Horse.State != DMMonsterState.Charge, "the_bell_goes_up_first", $"{Horse.State}");
            yield return Wait(0.6f);
            Check(!horseInEarshot || Horse.State == DMMonsterState.Charge, "bell_calls_the_horse", $"horse {Horse.State}, {Vector3.Distance(horsePost, Butler.transform.position):0.0} m away");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>Host, round on, every monster paused and the horse at its post.</summary>
        IEnumerator StartRoundWithMonstersPaused()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            // The start room is this test's arena for monsters; DMRulesTests covers it being a safe zone.
            Object.FindAnyObjectByType<DMSafeZone>().gameObject.SetActive(false);
            yield return null;
            typeof(PLGGenerator).GetField("seed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Generator, Seed);
            typeof(PLGGenerator).GetField("newSeedEachRun", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Generator, false);
            Assert.IsTrue(Net.StartHost(), "host started");
            float waited = 0f;
            while ((State == null || State.RoundState != DMRoundState.Playing || DMDoll.Local == null) && waited < 40f)
            {
                yield return null;
                waited += Time.deltaTime;
            }
            Assert.AreEqual(DMRoundState.Playing, State.RoundState, "round plays");
            DMGameMode.Instance.IgnoreAllDown = true;
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            Horse.ServerPark();
        }

        /// <summary>A point straight ahead of the horse with open floor in between (some direction around it).</summary>
        static bool OpenPointNearHorse(float meters, out Vector3 point, out Vector3 direction)
        {
            Vector3 ear = Horse.transform.position + Vector3.up * (Horse.Height * 0.8f);
            for (int i = 0; i < 16; i++)
            {
                direction = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                point = Horse.transform.position + direction * meters;
                if (!DMPhysics.StaticLinecast(ear, point + Vector3.up * 0.1f, Horse.transform)
                    && UnityEngine.AI.NavMesh.SamplePosition(point, out UnityEngine.AI.NavMeshHit hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    point = hit.position;
                    return true;
                }
            }
            point = default;
            direction = default;
            return false;
        }

        /// <summary>
        /// The monsters' fairness work: the horse's hearing (faint sounds only turn its head, two in a row or a loud
        /// one send it after a short rearing warning, walls muffle), the butler's multi-spot search and its opening of
        /// a wardrobe it saw a doll climb into, and the grab's short reach (a doll that steps away in time is not caught).
        /// </summary>
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator MonstersHearSearchAndGrabFairly()
        {
            yield return StartRoundWithMonstersPaused();
            DMDoll doll = DMDoll.Local;
            // The doll out of the horse's way, in the start room.
            doll.OwnerTeleport(Plan(300f, -300f, 5f), PlanYaw(0f));
            yield return Wait(0.3f);

            // ---- Horse: faint, faint twice, loud ----
            Assert.IsTrue(OpenPointNearHorse(5f, out Vector3 near, out Vector3 dir), "open floor near the horse");
            Horse.ThinkPaused = false;
            DMNoise.Report(near, 6f, null);
            yield return null;
            Check(Horse.State == DMMonsterState.Alert, "faint_noise_only_turns_its_head", $"{Horse.State}");
            yield return Wait(0.5f);
            Check(Horse.Velocity.magnitude < 0.2f, "alert_stays_put", $"speed {Horse.Velocity.magnitude:0.00}");
            DMNoise.Report(near, 6f, null);
            yield return null;
            Check(Horse.State == DMMonsterState.Charge, "second_faint_noise_sends_it", $"{Horse.State}");
            Horse.ServerPark();
            yield return Wait(0.2f);

            DMNoise.Report(near, 10f, null);
            yield return null;
            Check(Horse.State == DMMonsterState.Charge && Horse.IsRearing, "loud_noise_sends_it_after_rearing", $"{Horse.State} rearing {Horse.IsRearing}");
            yield return Wait(0.35f);
            Check(Horse.IsRearing && Horse.Velocity.magnitude < 0.3f, "rears_before_running", $"rearing {Horse.IsRearing}, speed {Horse.Velocity.magnitude:0.00}");
            yield return Wait(0.8f);
            Check(!Horse.IsRearing && Horse.Velocity.magnitude > 1f, "then_runs", $"rearing {Horse.IsRearing}, speed {Horse.Velocity.magnitude:0.00}");
            Horse.ServerPark();
            yield return Wait(0.2f);

            // ---- Horse: a doll pacing 2.5-3.5 m away; crouched it is silent, walking it is heard (even this close) ----
            Assert.IsTrue(OpenPointNearHorse(3.5f, out _, out Vector3 paceDir), "open floor 3.5 m from the horse");
            foreach (bool crouch in new[] { true, false })
            {
                Horse.ThinkPaused = true;
                Horse.ServerPark();
                doll.OwnerSetCrouched(crouch);
                doll.OwnerTeleport(Horse.transform.position + paceDir * 2.5f, Quaternion.LookRotation(paceDir).eulerAngles.y);
                yield return Wait(0.3f);
                Horse.ThinkPaused = false;
                bool charged = false;
                bool alerted = false;
                for (float t = 0f; t < 1.5f && !charged; t += Time.deltaTime)
                {
                    // Back and forth along the open line, so it stays within earshot.
                    bool away = Mathf.FloorToInt(t / 0.3f) % 2 == 0;
                    doll.ScriptedInput = new DMDollInput { Move = away ? Vector2.up : Vector2.down, Crouch = crouch };
                    alerted |= Horse.State == DMMonsterState.Alert;
                    charged |= Horse.State == DMMonsterState.Charge;
                    yield return null;
                }
                doll.ScriptedInput = new DMDollInput { Crouch = crouch };
                if (crouch)
                {
                    Check(!alerted && !charged, "crouched_pacing_is_silent", $"{Horse.State}, {Vector3.Distance(doll.transform.position, Horse.transform.position):0.0} m");
                }
                else
                {
                    Check(charged, "walking_close_by_is_heard", $"{Horse.State} alerted {alerted}, {Vector3.Distance(doll.transform.position, Horse.transform.position):0.0} m, speed {doll.ServerSpeed:0.0}");
                }
            }
            doll.ScriptedInput = new DMDollInput();
            doll.OwnerSetCrouched(false);
            Horse.ThinkPaused = true;
            Horse.ServerPark();
            doll.OwnerTeleport(Plan(300f, -300f, 5f), PlanYaw(0f));
            yield return Wait(0.3f);
            Horse.ThinkPaused = false;

            // ---- Horse: a wall in between muffles a sound it would hear in the open ----
            Vector3 wallAt = Horse.transform.position + dir * 2.5f;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "TestWall";
            wall.transform.SetPositionAndRotation(wallAt + Vector3.up * 1.5f, Quaternion.LookRotation(dir));
            wall.transform.localScale = new Vector3(6f, 3f, 0.3f);
            built.Add(wall);
            Physics.SyncTransforms();
            DMNoise.Report(near, 6f, null);
            DMNoise.Report(near, 7f, null);
            yield return null;
            Check(Horse.State == DMMonsterState.Idle, "wall_muffles_noise", $"{Horse.State} (5 m away behind a wall, reach 6-7 m)");
            Object.Destroy(wall);
            built.Remove(wall);
            Physics.SyncTransforms();
            yield return null;

            // ---- Horse: a sound from inside its own source (a wardrobe door creak) is not muffled by that source ----
            Assert.IsTrue(OpenPointNearHorse(6f, out Vector3 boxAt, out _), "open floor 6 m from the horse");
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "TestNoisyBox";
            box.transform.position = boxAt + Vector3.up * 0.5f;
            box.transform.localScale = new Vector3(1.2f, 1f, 0.6f);
            built.Add(box);
            Physics.SyncTransforms();
            DMNoise.Report(boxAt, 9f, box);
            yield return null;
            Check(Horse.State == DMMonsterState.Charge, "door_noise_from_inside_its_source_is_heard", $"{Horse.State} (9 m reach, 6 m away, from inside the box)");
            Object.Destroy(box);
            built.Remove(box);
            Horse.ThinkPaused = true;
            Horse.ServerPark();
            yield return Wait(0.2f);

            // ---- Butler: searches more than one spot, the way the doll was heading first ----
            Vector3 lost = Plan(0f, 0f);
            Butler.ServerPlace(Plan(-200f, 0f), PlanYaw(0f));
            Butler.ThinkPaused = false;
            Butler.ServerSearchFrom(lost, Generator.transform.TransformDirection(PLGSpace.ToUnity(new Vector3(0f, 100f, 0f))).normalized * 2f);
            yield return null;
            Check(Butler.State == DMMonsterState.Search && Butler.SearchSpotCount >= 2, "search_covers_several_spots", $"{Butler.State}, {Butler.SearchSpotCount} spots");
            Butler.ThinkPaused = true;

            // ---- Butler: opens a wardrobe it saw a doll climb into ----
            DMHidingSpot spot = DMHidingSpot.All.OrderBy(s => Vector3.Distance(s.transform.position, doll.transform.position)).FirstOrDefault();
            Assert.IsNotNull(spot, "a wardrobe");
            Assert.IsTrue(spot.TryEnter(doll), "doll climbs in");
            yield return Wait(0.3f);

            // ---- Butler: glances left and right on patrol, the candle with its head (the doll is out of sight) ----
            Butler.ServerPlace(Plan(-200f, 0f), PlanYaw(0f));
            Butler.ServerResumePatrol();
            Butler.ThinkPaused = false;
            float leftMost = 0f;
            float rightMost = 0f;
            float lightOff = 0f;
            for (float t = 0f; t < 9f && Butler.State == DMMonsterState.Patrol; t += Time.deltaTime)
            {
                leftMost = Mathf.Min(leftMost, Butler.LookYaw);
                rightMost = Mathf.Max(rightMost, Butler.LookYaw);
                Vector3 lightFlat = Vector3.ProjectOnPlane(Butler.Candlelight.transform.forward, Vector3.up);
                lightOff = Mathf.Max(lightOff, Vector3.Angle(lightFlat, Butler.LookDirection));
                yield return null;
            }
            Check(leftMost < -40f && rightMost > 40f && lightOff < 5f, "glances_both_ways_on_patrol", $"{Butler.State}, head {leftMost:0}..{rightMost:0} deg, light off the head by up to {lightOff:0} deg");
            Butler.ThinkPaused = true;
            Vector3 front = spot.transform.TransformPoint(new Vector3(0f, 0f, spot.Size.z * 0.5f + 2.5f));
            Butler.ServerPlace(front, spot.transform.eulerAngles.y + 180f);
            Butler.ThinkPaused = false;
            Butler.ServerInspect(spot, doll);
            float started = Time.time;
            while (doll.IsHiding && Time.time - started < 10f)
            {
                yield return null;
            }
            Check(!doll.IsHiding && Butler.State == DMMonsterState.Chase, "butler_opens_the_wardrobe_it_saw", $"hiding {doll.IsHiding}, {Butler.State} after {Time.time - started:0.0} s");
            Butler.ThinkPaused = true;
            yield return Wait(0.3f);

            // ---- The grab: a doll that steps away during the reach gets away; one that stays is caught ----
            doll.OwnerTeleport(Plan(0f, 0f, 5f), PlanYaw(0f));
            Butler.ServerPlace(Plan(80f, 0f, 0f), PlanYaw(180f));
            yield return Wait(0.3f);
            Butler.ThinkPaused = false;
            started = Time.time;
            while (!Butler.IsReaching && Time.time - started < 2f)
            {
                yield return null;
            }
            Check(Butler.IsReaching && DMDoll.Local != null, "reaches_before_grabbing", $"reaching {Butler.IsReaching}");
            doll.OwnerTeleport(Plan(0f, 400f, 5f), PlanYaw(0f));
            Butler.ThinkPaused = true;
            yield return Wait(0.5f);
            Butler.ThinkPaused = false;
            yield return Wait(0.1f);
            Butler.ThinkPaused = true;
            Check(DMDoll.Local != null, "stepping_away_in_time_escapes");
            doll.OwnerTeleport(Plan(0f, 0f, 5f), PlanYaw(0f));
            // Back next to the doll (it had started after the one that got away).
            Butler.ServerPlace(Plan(80f, 0f, 0f), PlanYaw(180f));
            yield return Wait(0.3f);
            Butler.ThinkPaused = false;
            started = Time.time;
            while (DMDoll.Local != null && Time.time - started < 3f)
            {
                yield return null;
            }
            float caughtAfter = Time.time - started;
            Check(DMDoll.Local == null && caughtAfter >= 0.25f, "staying_put_is_caught_after_the_reach", $"caught after {caughtAfter:0.00} s");
            // Not left planted by the reach: it walks on.
            started = Time.time;
            while (Butler.Velocity.magnitude < 0.2f && Time.time - started < 3f)
            {
                yield return null;
            }
            Check(Butler.Velocity.magnitude >= 0.2f && !Butler.IsReaching, "moves_on_after_a_catch", $"speed {Butler.Velocity.magnitude:0.00}, reaching {Butler.IsReaching}");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
