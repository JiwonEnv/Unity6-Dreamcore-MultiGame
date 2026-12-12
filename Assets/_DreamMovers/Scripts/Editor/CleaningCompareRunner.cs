using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>Captures and measures the comparison scenes in a graphical editor.</summary>
    [InitializeOnLoad]
    public static class CleaningCompareRunner
    {
        const string Output = "TestEvidence/cleaning_2026-12-12/compare";
        static int mode, phase, frames;
        static double previous, total;
        static readonly StringBuilder results = new StringBuilder("| 방식 | 얼룩 수 | 평균 ms |\n| --- | ---: | ---: |\n");

        static CleaningCompareRunner()
        {
            if (!SessionState.GetBool("DMCleanCompare.Active", false)) return;
            mode = SessionState.GetInt("DMCleanCompare.Mode", 0);
            results.Append(SessionState.GetString("DMCleanCompare.Rows", ""));
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (EditorApplication.isPlaying) EditorApplication.update += Update;
        }

        public static void Run()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dmcleancompare") < 0) return;
            if (Application.isBatchMode) throw new InvalidOperationException("A graphical editor is required.");
            Directory.CreateDirectory(Output);
            SessionState.SetBool("DMCleanCompare.Active", true);
            SessionState.SetInt("DMCleanCompare.Mode", 0);
            SessionState.SetString("DMCleanCompare.Rows", "");
            EditorApplication.playModeStateChanged += OnPlayMode;
            OpenScene();
        }

        static void OpenScene()
        {
            EditorSceneManager.OpenScene("Assets/_Sandbox/CleaningTest/CleaningCompare_" + (mode == 0 ? "Quad" : "Decal") + ".unity");
            phase = 0;
            frames = 0;
            EditorApplication.isPlaying = true;
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode) EditorApplication.update += Update;
            if (state != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetInt("DMCleanCompare.Mode", ++mode);
            if (mode < 2) OpenScene();
            else
            {
                File.WriteAllText(Path.Combine(Output, "results.md"), results.ToString(), new UTF8Encoding(false));
                SessionState.SetBool("DMCleanCompare.Active", false);
                EditorApplication.Exit(0);
            }
        }

        static void Update()
        {
            DMStainField field = DMStainField.Instance;
            if (field == null || !field.IsSpawned || !field.IsServer) return;
            if (phase == 0)
            {
                if (++frames < 120) return;
                Camera camera = Camera.main;
                var controller = camera.GetComponent<DMViewCamera>();
                if (controller != null) controller.enabled = false;
                foreach (string name in new[] { "Overview", "Corners", "Angle" })
                {
                    Transform point = GameObject.Find("Cam" + name).transform;
                    camera.transform.SetPositionAndRotation(point.position, point.rotation);
                    var target = new RenderTexture(1280, 720, 24);
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(Output, (mode == 0 ? "quad_" : "decal_") + name.ToLowerInvariant() + ".png"), image.EncodeToPNG());
                    camera.targetTexture = null;
                    RenderTexture.active = null;
                    UnityEngine.Object.Destroy(image);
                    UnityEngine.Object.Destroy(target);
                }
                phase = 1;
            }
            if (phase == 1 || phase == 3)
            {
                int wanted = phase == 1 ? 10 : 200;
                while (field.Count < wanted)
                {
                    int i = field.Count;
                    if (field.ServerAdd(new Vector3((i % 20 - 10) * 0.4f, 0.02f, (i / 20 - 5) * 0.4f), Vector3.up, 0.3f, i % field.Settings.stainTypes.Count, DMStainOrigin.Placed) < 0)
                        throw new InvalidOperationException("Cannot create comparison stains");
                }
                phase++;
                frames = -30;
                total = 0;
                previous = EditorApplication.timeSinceStartup;
                return;
            }
            double now = EditorApplication.timeSinceStartup;
            if (++frames > 0) total += (now - previous) * 1000.0;
            previous = now;
            if (frames < 120) return;
            int count = phase == 2 ? 10 : 200;
            double average = total / 120.0;
            string label = mode == 0 ? "quad" : "decal";
            Debug.Log($"[DMCleanCompare] mode={label} stains={count} avgMs={average:0.###}");
            string row = $"| {label} | {count} | {average:0.###} |\n";
            results.Append(row);
            SessionState.SetString("DMCleanCompare.Rows", SessionState.GetString("DMCleanCompare.Rows", "") + row);
            if (phase == 2) phase = 3;
            else
            {
                EditorApplication.update -= Update;
                EditorApplication.isPlaying = false;
            }
        }
    }
}