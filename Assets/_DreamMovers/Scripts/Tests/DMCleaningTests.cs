using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamMovers.Tests
{
    /// <summary>Play mode checks for the cleaning sandbox in both visual modes.</summary>
    public class DMCleaningTests
    {
        const string ScenePath = "Assets/_Sandbox/CleaningTest/CleaningTest.unity";
        readonly List<string> failures = new List<string>();
        readonly List<string> errors = new List<string>();
        DMStainDrawMode mode;
        DMCleaningSettings settings;
        DMStainDrawMode originalMode;
        DMMop noiseMop;
        int mopNoises;
        DMSoilSettings soilNumbers;
        int? originalRinse;
        bool originalDirt, originalNoise, originalFootprints;

        void OnNoise(Vector3 position, float radius, GameObject source, DMNoiseKind kind)
        {
            if (noiseMop != null && source == noiseMop.gameObject) mopNoises++;
        }

        static void PlaceMop(DMMop mop, Vector3 head)
        {
            Vector3 position = mop.transform.position + head - mop.HeadPosition;
            mop.Body.linearVelocity = Vector3.zero;
            mop.Body.angularVelocity = Vector3.zero;
            mop.Body.position = position;
            mop.transform.position = position;
            Physics.SyncTransforms();
        }

        static IEnumerator Scrub(DMMop mop, Vector3 center, float seconds)
        {
            float until = Time.time + seconds;
            bool side = false;
            while (Time.time < until)
            {
                PlaceMop(mop, center + Vector3.right * (side ? 0.15f : -0.15f));
                side = !side;
                yield return new WaitForFixedUpdate();
            }
        }

        static int CountOrigin(DMStainField field, DMStainOrigin origin)
        {
            int count = 0;
            for (int i = 0; i < field.Count; i++) if (field[i].Origin == origin) count++;
            return count;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
        {
            if (scene.path != ScenePath) return;
            var field = Object.FindFirstObjectByType<DMStainField>();
            settings = field.Settings;
            originalMode = settings.drawMode;
            originalRinse = null;
            originalDirt = settings.dirtEnabled;
            originalNoise = settings.noiseEnabled;
            originalFootprints = settings.footprintsEnabled;
            settings.drawMode = mode;
        }

        void OnLog(string message, string stack, LogType type)
        {
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && !message.Contains("Host type is not matching any asset type")) errors.Add(message);
        }

        void Check(bool passed, string name, string detail)
        {
            Debug.Log($"[DMTest] {(passed ? "PASS" : "FAIL")} {name}: {detail}");
            if (!passed) failures.Add(name + ": " + detail);
        }

        [UnityTest]
        public IEnumerator Quad() { yield return Run(DMStainDrawMode.Quad); }

        [UnityTest]
        public IEnumerator Decal() { yield return Run(DMStainDrawMode.Decal); }

        IEnumerator Run(DMStainDrawMode drawMode)
        {
            mode = drawMode;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
            SceneManager.sceneLoaded += OnSceneLoaded;
            DMNoise.Heard += OnNoise;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            float until = Time.realtimeSinceStartup + 40f;
            while ((DMStainField.Instance == null || !DMStainField.Instance.IsSpawned || DMGameState.Instance == null || DMGameState.Instance.RoundState != DMRoundState.Playing || DMDoll.Local == null) && Time.realtimeSinceStartup < until) yield return null;
            var field = DMStainField.Instance;
            Check(field != null && field.IsSpawned && field.Count > 0, "stains_registered", field == null ? "field missing" : $"{field.Count} stains");
            if (field != null && field.IsSpawned && field.Count > 0 && DMGameState.Instance != null)
            {
                var state = DMGameState.Instance;
                bool found = state.TryGetObjective(DMObjectiveKind.Clean, out DMObjectiveProgress objective);
                Check(found && state.Objectives.Count == 1 && objective.Target == Mathf.CeilToInt(field.Count * 0.8f), "clean_objective_listed", $"target {objective.Target}, stains {field.Count}");
                DMDoll doll = DMDoll.Local;
                DMMop mop = Object.FindFirstObjectByType<DMMop>();
                DMCleanStation bucket = Object.FindFirstObjectByType<DMCleanStation>();
                Check(doll != null && mop != null && bucket != null, "cleaning_fixture", "host doll, mop and bucket available");
                if (doll != null && mop != null && bucket != null)
                {
                    // Only from the scrubbing on: this small a mop would be full from being put in its place.
                    settings.dirtEnabled = false;
                    settings.noiseEnabled = true;
                    settings.footprintsEnabled = true;
                    DMSoils soils = mop.GetComponent<DMSoils>();
                    soilNumbers = soils.Settings;
                    originalRinse = soilNumbers.stainsPerRinse;
                    soilNumbers.stainsPerRinse = 1;
                    Vector3 floor = new Vector3(0f, 0.02f, 1f);
                    int stain = field.ServerAdd(floor, Vector3.up, 1f, 0, DMStainOrigin.Placed);
                    doll.OwnerTeleport(new Vector3(0f, 0.05f, -0.5f), 0f);
                    PlaceMop(mop, floor + Vector3.up * 0.08f);
                    RigidbodyConstraints originalConstraints = mop.Body.constraints;
                    mop.Body.constraints = RigidbodyConstraints.FreezeAll;
                    yield return new WaitForSeconds(0.2f);
                    Vector3 to = mop.transform.position - doll.EyePosition;
                    doll.OwnerTeleport(doll.transform.position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                    doll.OwnerSetPitch(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
                    yield return null;
                    doll.ScriptedInput = new DMDollInput { GrabPressed = true };
                    yield return null;
                    doll.ScriptedInput = new DMDollInput();
                    yield return new WaitForSeconds(0.3f);
                    bool held = doll.Grab.HeldValuable == mop;
                    // At the floor it mops: looking ahead it would only be carried.
                    doll.OwnerSetPitch(35f);
                    PlaceMop(mop, floor + Vector3.up * 0.08f);
                    yield return new WaitForSeconds(0.3f);
                    byte remaining = stain >= 0 ? field[stain].Remaining : (byte)0;
                    yield return new WaitForSeconds(0.5f);
                    Check(held && stain >= 0 && field[stain].Remaining == remaining && !mop.IsScrubbing, "still_mop_does_not_clean", $"held {held}, remaining {remaining}");
                    settings.dirtEnabled = true;
                    noiseMop = mop;
                    mopNoises = 0;
                    yield return Scrub(mop, floor + Vector3.up * 0.08f, 1f);
                    // Nearly full: the next bit is too much.
                    soils.ServerSoil(1f);
                    Check(held && stain >= 0 && field[stain].Remaining < remaining, "scrub_reduces_stain", $"held {held}, remaining {remaining} to {(stain >= 0 ? field[stain].Remaining : 0)}");
                    Check(held && mopNoises > 0, "scrub_makes_noise", $"mop noise events {mopNoises}");
                    int countBefore = field.Count;
                    int smears = CountOrigin(field, DMStainOrigin.Smear);
                    yield return Scrub(mop, floor + Vector3.up * 0.08f, Mathf.Max(1.2f, settings.smearInterval + 0.2f));
                    Check(held && soils.IsDirty && field.Count > countBefore && CountOrigin(field, DMStainOrigin.Smear) > smears, "dirty_mop_smears", $"dirty {soils.IsDirty}, stains {countBefore} to {field.Count}, smears {CountOrigin(field, DMStainOrigin.Smear) - smears}");
                    doll.Grab.ServerDropHeld();
                    Collider area = bucket.GetComponent<Collider>();
                    PlaceMop(mop, area.bounds.center);
                    yield return new WaitForSeconds(bucket.Gives.seconds + 0.3f);
                    Check(area.bounds.Contains(mop.HeadPosition) && !soils.IsDirty && soils.Dirt01 == 0f, "rinse_cleans_mop", $"head inside {area.bounds.Contains(mop.HeadPosition)}, dirt {soils.Dirt01:0.00}");
                    int footprints = CountOrigin(field, DMStainOrigin.Footprint);
                    Vector3 footprintFloor = new Vector3(2f, 0.02f, 1f);
                    int footprintStain = field.ServerAdd(footprintFloor, Vector3.up, 1f, 0, DMStainOrigin.Placed);
                    doll.OwnerTeleport(footprintFloor + Vector3.up * 0.03f, 0f);
                    yield return new WaitForSeconds(0.2f);
                    doll.ScriptedInput = new DMDollInput { Move = Vector2.up };
                    yield return new WaitForSeconds(1.2f);
                    doll.ScriptedInput = new DMDollInput();
                    Check(footprintStain >= 0 && CountOrigin(field, DMStainOrigin.Footprint) > footprints, "footprints_spread", $"footprints {footprints} to {CountOrigin(field, DMStainOrigin.Footprint)}");
                    DMExtractionZone zone = DMExtractionZone.Instance;
                    int banked = state.CollectedValue;
                    PlaceMop(mop, zone.transform.position);
                    yield return new WaitForSeconds(0.8f);
                    Check(mop != null && mop.IsSpawned && zone.Contains(mop.transform.position) && state.CollectedValue == banked && banked == 0, "mop_not_banked", $"spawned {mop != null && mop.IsSpawned}, collected {state.CollectedValue}");
                    mop.Body.constraints = originalConstraints;
                }
                int before = field.Count;
                int cap = field.Settings.maxStains;
                while (field.Count < cap && field.ServerAdd(Vector3.zero, Vector3.up, 0.2f, 0, DMStainOrigin.Placed) >= 0) { }
                Check(field.Count == cap && field.ServerAdd(Vector3.zero, Vector3.up, 0.2f, 0, DMStainOrigin.Placed) < 0, "stain_cap_holds", $"{before} to {field.Count}, cap {cap}");
                var views = field.GetComponentsInChildren<Transform>(true).Where(t => t.name == (mode == DMStainDrawMode.Quad ? "Stain Quad" : "Stain Decal")).ToArray();
                int visualIndex = field.Count - 1;
                bool visibleBefore = views.Length == field.Count && views[visualIndex].gameObject.activeSelf;
                field.ServerScrub(visualIndex, field.Settings.stainAmount * field.Settings.stainTypes[0].toughness * 0.99f, DMCleaningToolKind.Mop);
                yield return null;
                float seen = field.StrengthOf(visualIndex);
                Check(field[visualIndex].Remaining == 1 && seen >= field.Settings.faintest && seen < 0.5f, "nearly_clean_stain_still_seen", $"remaining {field[visualIndex].Remaining}, seen {seen:0.00}");
                for (int i = 0; i < field.Count; i++) field.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
                yield return new WaitForSeconds(0.8f);
                Check(visibleBefore && field[visualIndex].Remaining == 0 && !views[visualIndex].gameObject.activeSelf, "cleaned_stain_hidden", $"view active before {visibleBefore}, after {(views.Length > visualIndex && views[visualIndex].gameObject.activeSelf)}");
                Check(field.CleanedCount == field.Count && state.RoundState == DMRoundState.Success, "all_cleaned_wins", $"server ServerScrub called directly; cleaned {field.CleanedCount}/{field.Count}, round {state.RoundState}");
            }
            Check(errors.Count == 0, "no_errors_logged", string.Join(" | ", errors));
            Assert.IsEmpty(failures, "see [DMTest] lines");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.logMessageReceived -= OnLog;
            DMNoise.Heard -= OnNoise;
            if (settings != null)
            {
                settings.drawMode = originalMode;
                if (originalRinse.HasValue) soilNumbers.stainsPerRinse = originalRinse.Value;
                settings.dirtEnabled = originalDirt;
                settings.noiseEnabled = originalNoise;
                settings.footprintsEnabled = originalFootprints;
            }
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
                Object.Destroy(NetworkManager.Singleton.gameObject);
            }
            yield return null;
            Scene empty = SceneManager.CreateScene("Cleaning Test Empty");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            LogAssert.ignoreFailingMessages = false;
        }
    }
}
