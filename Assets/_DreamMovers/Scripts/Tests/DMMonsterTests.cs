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

            // ---- Live: spotted within about the spot time, chase and bell, the horse hears it ----
            Butler.ServerPlace(Plan(-150f, -300f), PlanYaw(0f));
            Vector3 horsePost = Horse.Post;
            bool horseInEarshot = Vector3.Distance(horsePost, Butler.transform.position) <= 40f;
            Butler.ThinkPaused = false;
            Horse.ThinkPaused = false;
            float started = Time.time;
            while (Butler.State != DMMonsterState.Chase && Time.time - started < 3f)
            {
                yield return null;
            }
            float spotTime = Time.time - started;
            Check(Butler.State == DMMonsterState.Chase && spotTime < 1.2f, "spotted_and_chased", $"{Butler.State} after {spotTime:0.00} s (spot 0.6 s, faster up close)");
            yield return null;
            Check(!horseInEarshot || Horse.State == DMMonsterState.Charge, "bell_calls_the_horse", $"horse {Horse.State}, {Vector3.Distance(horsePost, Butler.transform.position):0.0} m away");
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
