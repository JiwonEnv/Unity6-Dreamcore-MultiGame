using System.Collections;
using System.Collections.Generic;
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

        void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
        {
            if (scene.path != ScenePath) return;
            var field = Object.FindFirstObjectByType<DMStainField>();
            settings = field.Settings;
            originalMode = settings.drawMode;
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
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            float until = Time.realtimeSinceStartup + 40f;
            while ((DMStainField.Instance == null || !DMStainField.Instance.IsSpawned || DMGameState.Instance == null || DMGameState.Instance.RoundState != DMRoundState.Playing) && Time.realtimeSinceStartup < until) yield return null;
            var field = DMStainField.Instance;
            Check(field != null && field.IsSpawned && field.Count > 0, "stains_registered", field == null ? "field missing" : $"{field.Count} stains");
            if (field != null && field.IsSpawned && field.Count > 0 && DMGameState.Instance != null)
            {
                var state = DMGameState.Instance;
                bool found = state.TryGetObjective(DMObjectiveKind.Clean, out DMObjectiveProgress objective);
                Check(found && state.Objectives.Count == 1 && objective.Target == Mathf.CeilToInt(field.Count * 0.8f), "clean_objective_listed", $"target {objective.Target}, stains {field.Count}");
                int before = field.Count;
                int cap = field.Settings.maxStains;
                while (field.Count < cap && field.ServerAdd(Vector3.zero, Vector3.up, 0.2f, 0, DMStainOrigin.Placed) >= 0) { }
                Check(field.Count == cap && field.ServerAdd(Vector3.zero, Vector3.up, 0.2f, 0, DMStainOrigin.Placed) < 0, "stain_cap_holds", $"{before} to {field.Count}, cap {cap}");
                for (int i = 0; i < field.Count; i++) field.ServerScrub(i, float.MaxValue, DMCleaningToolKind.Mop);
                yield return new WaitForSeconds(0.5f);
                Check(field.CleanedCount == field.Count, "all_cleaned", "server ServerScrub called directly");
            }
            Check(errors.Count == 0, "no_errors_logged", string.Join(" | ", errors));
            Assert.IsEmpty(failures, "see [DMTest] lines");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.logMessageReceived -= OnLog;
            if (settings != null) settings.drawMode = originalMode;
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