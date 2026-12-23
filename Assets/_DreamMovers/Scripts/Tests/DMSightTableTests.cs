#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using NUnit.Framework;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace DreamMovers.Tests
{
    /// <summary>
    /// What the butler's numbers add up to: how long until it is sure, for every distance, side, light, cover and pose that
    /// matters, against the range the design wants. Fails when somebody changes a number so far that the feel changes.
    /// On an empty floor of its own, high over the map.
    /// </summary>
    public class DMSightTableTests
    {
        static readonly Vector3 Arena = new Vector3(0f, 60f, 0f);
        const float Never = float.PositiveInfinity;

        readonly List<GameObject> built = new List<GameObject>();
        readonly List<string> failures = new List<string>();
        readonly StringBuilder table = new StringBuilder();
        DMAwarenessSettings awareness;
        DMSightSense sight;
        DMDoll doll;

        static NetworkManager Net => NetworkManager.Singleton;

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
            Scene played = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene($"After {played.name} {System.Guid.NewGuid():N}"));
            yield return SceneManager.UnloadSceneAsync(played);
        }

        GameObject Box(Vector3 center, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = Arena + center;
            go.transform.localScale = size;
            built.Add(go);
            Physics.SyncTransforms();
            return go;
        }

        float SecondsToSpot(DMDoll who)
        {
            var mind = new DMPerception(awareness);
            for (float t = 0.05f; t < 30f; t += 0.05f)
            {
                if (mind.Look(sight, Vector3.forward, 1f, 0.05f) != null)
                {
                    return t;
                }
                if (t > 1f && mind.Suspicion <= 0f)
                {
                    return Never;
                }
            }
            return Never;
        }

        void Row(string name, float distance, float aside, bool crouched, float least, float most)
        {
            doll.OwnerSetCrouched(crouched);
            doll.OwnerTeleport(Arena + Quaternion.Euler(0f, aside, 0f) * Vector3.forward * distance + Vector3.up * 0.02f, 180f);
            doll.GetComponent<DMDollExposure>().ForgetLight();
            Physics.SyncTransforms();
            float seconds = SecondsToSpot(doll);
            bool fits = seconds >= least && seconds <= most;
            table.AppendLine($"| {name} | {distance:0.0} m | {aside:0} | {(float.IsInfinity(seconds) ? "never" : seconds.ToString("0.00"))} | {least:0.0} ~ {(float.IsInfinity(most) ? "never" : most.ToString("0.0"))} | {(fits ? "ok" : "FAIL")} |");
            if (!fits)
            {
                failures.Add($"{name} at {distance} m, {aside} deg: {seconds:0.00} s, wanted {least} to {most}");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TimesToBeSpottedFitTheDesign()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Assets/_DreamMovers/Scenes/ProcGen.unity", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(Net.StartHost(), "host started");
            float until = Time.realtimeSinceStartup + 40f;
            while (DMGameState.Instance == null || DMGameState.Instance.RoundState != DMRoundState.Playing || DMDoll.Local == null)
            {
                Assert.Less(Time.realtimeSinceStartup, until, "timed out: the dream starts");
                yield return null;
            }
            foreach (DMMonster monster in DMMonster.All)
            {
                monster.ThinkPaused = true;
            }
            doll = DMDoll.Local;
            awareness = AssetDatabase.LoadAssetAtPath<DMAwarenessSettings>("Assets/_DreamMovers/Data/Monsters/DMAwareness_Butler.asset");
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f));
            GameObject roof = Box(new Vector3(0f, 5f, 0f), new Vector3(40f, 0.3f, 40f));
            roof.SetActive(false);
            var watcher = new GameObject("Watcher");
            built.Add(watcher);
            watcher.transform.position = Arena;
            sight = watcher.AddComponent<DMSightSense>();
            sight.Settings = AssetDatabase.LoadAssetAtPath<DMSightSettings>("Assets/_DreamMovers/Data/Monsters/DMSight_Butler.asset");
            Physics.SyncTransforms();
            DMBrightness.Refresh();

            // Everything in one frame, so the doll stands still in all of these.
            Row("sun, standing", 1f, 0f, false, 0.2f, 1f);
            Row("sun, standing", 3f, 0f, false, 1.2f, 2.6f);
            Row("sun, standing", 6f, 0f, false, 2.5f, 5f);
            Row("sun, standing", 10f, 0f, false, 5f, 12f);
            Row("sun, standing", 13f, 0f, false, Never, Never);
            Row("sun, standing", 1f, 80f, false, 0.4f, 1.8f);
            Row("sun, standing", 3f, 45f, false, 1.6f, 4f);
            Row("sun, standing", 6f, 60f, false, Never, Never);
            Row("sun, standing", 1f, 180f, false, Never, Never);
            Row("sun, crouched", 1f, 0f, true, 0.4f, 1.5f);
            Row("sun, crouched", 3f, 0f, true, 2f, 4.5f);
            Row("sun, crouched", 6f, 0f, true, 4f, 9f);
            GameObject wall = Box(new Vector3(0f, 1.2f, 3.4f), new Vector3(3f, 2.4f, 0.1f));
            Row("behind a wall", 4f, 0f, false, Never, Never);
            Object.DestroyImmediate(wall);
            GameObject low = Box(new Vector3(0f, 0.35f, 3.4f), new Vector3(3f, 0.7f, 0.1f));
            Row("legs behind a low wall", 4f, 0f, false, 2f, 7f);
            Row("crouched behind it", 4f, 0f, true, 5f, Never);
            Object.DestroyImmediate(low);
            GameObject desk = Box(new Vector3(0f, 0.83f, 3f), new Vector3(1.5f, 0.06f, 1f));
            Row("crouched under a desktop", 3f, 0f, true, Never, Never);
            Object.DestroyImmediate(desk);
            roof.SetActive(true);
            Physics.SyncTransforms();
            Row("dark, standing", 1f, 0f, false, 0.6f, 2.5f);
            Row("dark, standing", 3f, 0f, false, 3f, 8f);
            Row("dark, crouched", 3f, 0f, true, 5f, 13f);
            Row("dark, crouched", 6f, 0f, true, 10f, Never);
            Debug.Log("[SightTable]\n| what | distance | aside | seconds | wanted | |\n|---|---|---|---|---|---|\n" + table);

            // The cost: four dolls in plain view and eight monsters, all looking (each look is one of ten a second).
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_DreamMovers/Gameplay/DollPlayer.prefab");
            for (int i = 1; i < 4; i++)
            {
                GameObject other = Object.Instantiate(prefab, Arena + new Vector3(i - 2f, 0.05f, 4f), Quaternion.identity);
                other.GetComponent<NetworkObject>().Spawn(true);
            }
            doll.OwnerSetCrouched(false);
            doll.OwnerTeleport(Arena + new Vector3(1.8f, 0.05f, 4f), 0f);
            yield return null;
            var minds = new List<DMPerception>();
            for (int i = 0; i < 8; i++)
            {
                minds.Add(new DMPerception(awareness));
            }
            const int Rounds = 50;
            var clock = new Stopwatch();
            long rays = DMSightSense.RaysCast;
            for (int round = 0; round < Rounds; round++)
            {
                yield return null;
                clock.Start();
                foreach (DMPerception mind in minds)
                {
                    mind.Look(sight, Vector3.forward, 1f, 0.2f);
                }
                clock.Stop();
            }
            float perLook = (float)clock.Elapsed.TotalMilliseconds / Rounds;
            float raysPerLook = (DMSightSense.RaysCast - rays) / (float)Rounds;
            Debug.Log($"[SightCost] 8 monsters x 4 dolls, all looking in the same frame: {perLook:0.000} ms, {raysPerLook:0} rays; spread over a second at 10 looks each: {perLook * 10f:0.0} ms per second");
            Assert.LessOrEqual(raysPerLook, 8 * 4 * 8, "at most eight rays for each doll and look");
            Assert.Less(perLook, 4f, "even all at once it fits in a frame");

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
#endif
