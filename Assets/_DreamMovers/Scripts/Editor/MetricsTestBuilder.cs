using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Metrics test scene (a "metrics zoo"): the waiting room scene (network, dolls, HUD, out-game UI as they are) with
    /// its room swapped for rows of corridors, doorways, low gaps, stairs, ramps, ledges and corner turns at several
    /// sizes, plus hand-placed carry items, so the widths for 1~4 players and co-op carrying can be chosen by walking.
    /// Meters, Y up. Each row runs west to east and every piece is labelled with its size.
    /// Menu: Dream Movers/Build Metrics Test. Batch: -executeMethod DreamMovers.Editor.MetricsTestBuilder.Build
    /// </summary>
    public static class MetricsTestBuilder
    {
        public const string ScenePath = "Assets/_Sandbox/MetricsTest.unity";
        const string AssetFolder = "Assets/_Sandbox/MetricsTest";
        const float WallHeight = 3f;
        const float WallThickness = 0.2f;
        const float Gap = 1.2f;

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Font labelFont;
        static readonly Color WallColor = new Color(0.85f, 0.82f, 0.78f);
        static readonly Color StepColor = new Color(0.7f, 0.55f, 0.42f);
        static readonly Color MarkColor = new Color(0.9f, 0.8f, 0.45f);

        [MenuItem("Dream Movers/Build Metrics Test")]
        public static void Build()
        {
            materials.Clear();
            Scene scene = EditorSceneManager.OpenScene(WaitingRoomSceneBuilder.ScenePath, OpenSceneMode.Single);
            foreach (GameObject top in scene.GetRootGameObjects())
            {
                if (top.name == "Room" && top.transform.Find("Wall_North") != null)
                {
                    Object.DestroyImmediate(top);
                }
            }
            labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var root = new GameObject("MetricsTest");
            Box(root, "Ground (80 × 70)", Span(-10f, -0.2f, -14f, 70f, 0f, 56f), "Ground", new Color(0.6f, 0.62f, 0.58f));
            Label(root, "← 시작 · 운반 물건", new Vector3(4f, 2.2f, -6f), 0.8f);

            BuildCorridors(root, 0f);
            BuildDoorways(root, 14f);
            BuildLowGaps(root, 20f);
            BuildStairs(root, 26f);
            BuildRamps(root, 36f);
            BuildLedges(root, 46f);
            BuildTurns(root, 50f);
            BuildCarryItems(root);

            GameObject starts = GameObject.Find("PlayerStarts");
            for (int i = 0; i < starts.transform.childCount; i++)
            {
                starts.transform.GetChild(i).SetPositionAndRotation(new Vector3(-2f + i * 1.2f, 0.05f, -9f), Quaternion.identity);
            }
            GameObject wardrobe = GameObject.Find("OutfitWardrobe");
            if (wardrobe != null)
            {
                wardrobe.transform.SetPositionAndRotation(new Vector3(-8f, 0f, -11f), Quaternion.Euler(0f, 90f, 0f));
            }
            GameObject camera = GameObject.Find("Main Camera");
            if (camera != null)
            {
                camera.transform.SetPositionAndRotation(new Vector3(20f, 25f, -25f), Quaternion.Euler(40f, 0f, 0f));
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        // ---------------------------------------------------------------- rows

        /// <summary>Straight 10 m corridors, open at both ends, walked south to north.</summary>
        static void BuildCorridors(GameObject root, float z)
        {
            var row = Group(root, "1 Corridors (복도 폭)");
            float[] widths = { 0.8f, 1.0f, 1.2f, 1.5f, 2.0f, 2.6f, 3.0f, 4.0f };
            float x = 0f;
            foreach (float w in widths)
            {
                Box(row, $"Wall_W_{w}", Span(x, 0f, z, x + WallThickness, WallHeight, z + 10f), "Wall", WallColor);
                float inner = x + WallThickness;
                Box(row, $"Wall_E_{w}", Span(inner + w, 0f, z, inner + w + WallThickness, WallHeight, z + 10f), "Wall", WallColor);
                Label(row, $"복도 {w:0.0#}", new Vector3(inner + w * 0.5f, WallHeight + 0.5f, z));
                x = inner + w + WallThickness + Gap;
            }
            Label(row, "1 복도 폭 (길이 10)", new Vector3(-4f, 2f, z + 5f), 0.8f);
        }

        /// <summary>One wall with doorways 2.5 m tall at several widths.</summary>
        static void BuildDoorways(GameObject root, float z)
        {
            var row = Group(root, "2 Doorways (문 폭, 높이 2.5)");
            float[] widths = { 0.7f, 0.9f, 1.2f, 1.5f, 2.0f, 2.6f, 3.0f };
            OpeningWall(row, "Door", z, widths, w => (w, 2.5f), w => $"문 {w:0.0#}");
            Label(row, "2 문 폭 (높이 2.5)", new Vector3(-4f, 2f, z), 0.8f);
        }

        /// <summary>One wall with 2 m wide gaps at several heights: crouch (0.6) and stand (1.1).</summary>
        static void BuildLowGaps(GameObject root, float z)
        {
            var row = Group(root, "3 Low gaps (낮은 틈, 폭 2)");
            float[] heights = { 0.6f, 0.7f, 0.8f, 1.0f, 1.2f, 1.5f, 2.0f };
            OpeningWall(row, "Gap", z, heights, h => (2f, h), h => $"높이 {h:0.0#}");
            Label(row, "3 낮은 틈 (웅크리기 0.6, 키 1.1)", new Vector3(-4f, 2f, z), 0.8f);
        }

        /// <summary>Flights 1.5 m wide rising 2 m with 0.3 m treads, then a landing.</summary>
        static void BuildStairs(GameObject root, float z)
        {
            var row = Group(root, "4 Stairs (계단 턱, 폭 1.5, 디딤 0.3)");
            float[] risers = { 0.15f, 0.2f, 0.25f, 0.3f, 0.35f };
            const float width = 1.5f;
            const float tread = 0.3f;
            const float rise = 2f;
            float x = 0f;
            foreach (float r in risers)
            {
                int steps = Mathf.CeilToInt(rise / r);
                for (int i = 0; i < steps; i++)
                {
                    float top = Mathf.Min(rise, r * (i + 1));
                    Box(row, $"Step_{r}_{i}", Span(x, 0f, z + i * tread, x + width, top, z + (i + 1) * tread), "Step", StepColor);
                }
                float landing = z + steps * tread;
                Box(row, $"Landing_{r}", Span(x, 0f, landing, x + width, rise, landing + 1.5f), "Step", StepColor);
                Label(row, $"턱 {r:0.0#}", new Vector3(x + width * 0.5f, rise + 1f, z));
                x += width + Gap * 2f;
            }
            Label(row, "4 계단 턱 (오를 수 있는 턱 0.3)", new Vector3(-4f, 2f, z + 2f), 0.8f);
        }

        /// <summary>Ramps 2 m wide up to a 1.5 m platform. Walkable slope limit is 45.</summary>
        static void BuildRamps(GameObject root, float z)
        {
            var row = Group(root, "5 Ramps (경사로, 폭 2, 높이 1.5)");
            float[] angles = { 10f, 15f, 20f, 30f, 40f, 45f, 50f };
            const float width = 2f;
            const float height = 1.5f;
            float x = 0f;
            foreach (float a in angles)
            {
                float run = height / Mathf.Tan(a * Mathf.Deg2Rad);
                float length = Mathf.Sqrt(run * run + height * height);
                GameObject ramp = Box(row, $"Ramp_{a}", Vector3.zero, "Step", StepColor);
                ramp.transform.localPosition = new Vector3(x + width * 0.5f, height * 0.5f - 0.1f, z + run * 0.5f);
                ramp.transform.localScale = new Vector3(width, 0.2f, length);
                ramp.transform.localRotation = Quaternion.Euler(-a, 0f, 0f);
                Box(row, $"Top_{a}", Span(x, 0f, z + run, x + width, height, z + run + 1.5f), "Step", StepColor);
                Label(row, $"{a:0}°", new Vector3(x + width * 0.5f, height + 1f, z));
                x += width + Gap;
            }
            Label(row, "5 경사로 (걸을 수 있는 경사 45°)", new Vector3(-4f, 2f, z + 2f), 0.8f);
        }

        /// <summary>1 x 1 m blocks to jump onto (jump is about 0.74 m).</summary>
        static void BuildLedges(GameObject root, float z)
        {
            var row = Group(root, "6 Ledges (뛰어오를 턱)");
            float[] heights = { 0.3f, 0.5f, 0.6f, 0.7f, 0.8f, 1.0f };
            float x = 0f;
            foreach (float h in heights)
            {
                Box(row, $"Ledge_{h}", Span(x, 0f, z, x + 1.5f, h, z + 1.5f), "Step", StepColor);
                Label(row, $"{h:0.0#}", new Vector3(x + 0.75f, h + 0.8f, z + 0.75f));
                x += 1.5f + Gap * 2f;
            }
            Label(row, "6 뛰어오를 턱 (점프 약 0.74)", new Vector3(-4f, 2f, z + 0.75f), 0.8f);
        }

        /// <summary>L-shaped corridors (5 m north, then 5 m east) to try turning with a long item.</summary>
        static void BuildTurns(GameObject root, float z)
        {
            var row = Group(root, "7 Turns (꺾인 복도)");
            float[] widths = { 1.5f, 2.0f, 2.6f, 3.0f };
            const float leg = 5f;
            float x = 0f;
            foreach (float w in widths)
            {
                float t = WallThickness;
                // Outer wall: west side of the north leg and the north side of the east leg.
                Box(row, $"Outer_W_{w}", Span(x, 0f, z, x + t, WallHeight, z + leg + w + t), "Wall", WallColor);
                Box(row, $"Outer_N_{w}", Span(x, 0f, z + leg + w, x + t + w + leg, WallHeight, z + leg + w + t), "Wall", WallColor);
                // Inner wall: east side of the north leg and the south side of the east leg.
                Box(row, $"Inner_E_{w}", Span(x + t + w, 0f, z, x + 2f * t + w, WallHeight, z + leg), "Wall", WallColor);
                Box(row, $"Inner_S_{w}", Span(x + t + w, 0f, z + leg - t, x + t + w + leg, WallHeight, z + leg), "Wall", WallColor);
                Label(row, $"꺾임 {w:0.0#}", new Vector3(x + t + w * 0.5f, WallHeight + 0.5f, z));
                x += w + leg + 2f * t + Gap * 2f;
            }
            Label(row, "7 꺾인 복도 (긴 물건 돌리기)", new Vector3(-4f, 2f, z + 3f), 0.8f);
        }

        /// <summary>
        /// Hand-placed carry items made from the valuable prefab, at the south start area. They are made hard to break
        /// (high crack speed, many cracks) because they are here for size, not value. One player lifts up to 20 kg.
        /// </summary>
        static void BuildCarryItems(GameObject root)
        {
            var group = Group(root, "Carry items (운반 물건, 한 명 20 kg)");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.ValuablePath);
            if (prefab == null)
            {
                Debug.LogWarning($"[DreamMovers] no valuable prefab at {GameplayPrefabBuilder.ValuablePath}; carry items skipped");
                return;
            }
            var items = new (string name, Vector3 size, float kg, Color tint, Vector3 position)[]
            {
                ("옷장 1.3 × 2.0 × 0.6 · 35 kg (2명)", new Vector3(1.3f, 2f, 0.6f), 35f, new Color(0.55f, 0.4f, 0.32f), new Vector3(3f, 0f, -5f)),
                ("소파 2.2 × 0.9 × 0.9 · 30 kg (2명)", new Vector3(2.2f, 0.9f, 0.9f), 30f, new Color(0.7f, 0.45f, 0.5f), new Vector3(7f, 0f, -5f)),
                ("긴 장대 3 × 0.3 × 0.3 · 12 kg", new Vector3(3f, 0.3f, 0.3f), 12f, new Color(0.8f, 0.7f, 0.4f), new Vector3(11.5f, 0f, -5f)),
                ("상자 1 × 1 × 1 · 15 kg", new Vector3(1f, 1f, 1f), 15f, new Color(0.65f, 0.6f, 0.5f), new Vector3(15f, 0f, -5f)),
                ("피아노 1.6 × 1.3 × 0.7 · 70 kg (4명)", new Vector3(1.6f, 1.3f, 0.7f), 70f, new Color(0.25f, 0.2f, 0.25f), new Vector3(18.5f, 0f, -5f)),
            };
            foreach (var item in items)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                go.name = $"Carry · {item.name}";
                go.transform.localPosition = item.position + Vector3.up * (item.size.y * 0.5f + 0.05f);
                var valuable = go.GetComponent<DMValuable>();
                var serialized = new SerializedObject(valuable);
                serialized.FindProperty("displayName").stringValue = item.name;
                serialized.FindProperty("baseValue").intValue = 0;
                serialized.FindProperty("massKg").floatValue = item.kg;
                serialized.FindProperty("size").vector3Value = item.size;
                serialized.FindProperty("tint").colorValue = item.tint;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                // For measuring doors, not for breaking.
                var breakable = new SerializedObject(go.GetComponent<DMBreakable>());
                breakable.FindProperty("crackSpeedOverride").floatValue = 100f;
                breakable.ApplyModifiedPropertiesWithoutUndo();
                Label(group, item.name, item.position + Vector3.up * (item.size.y + 0.6f), 0.35f);
            }
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>A wall along X at <paramref name="z"/> with one opening per value, each opening labelled.</summary>
        static void OpeningWall(GameObject row, string prefix, float z, float[] values, System.Func<float, (float w, float h)> size, System.Func<float, string> label)
        {
            float x = 0f;
            foreach (float v in values)
            {
                (float w, float h) = size(v);
                Box(row, $"{prefix}_Pier_{v}", Span(x, 0f, z, x + Gap, WallHeight, z + WallThickness), "Wall", WallColor);
                Box(row, $"{prefix}_Lintel_{v}", Span(x + Gap, h, z, x + Gap + w, WallHeight, z + WallThickness), "Wall", WallColor);
                Label(row, label(v), new Vector3(x + Gap + w * 0.5f, WallHeight + 0.5f, z));
                x += Gap + w;
            }
            Box(row, $"{prefix}_Pier_End", Span(x, 0f, z, x + Gap, WallHeight, z + WallThickness), "Wall", WallColor);
        }

        static Bounds Span(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)));
            return b;
        }

        static GameObject Group(GameObject parent, string name)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent.transform, false);
            return group;
        }

        static GameObject Box(GameObject parent, string name, Bounds bounds, string material, Color color)
        {
            GameObject box = Box(parent, name, Vector3.zero, material, color);
            box.transform.localPosition = bounds.center;
            box.transform.localScale = bounds.size;
            return box;
        }

        static GameObject Box(GameObject parent, string name, Vector3 center, string material, Color color)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = center;
            box.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(material, color);
            box.isStatic = true;
            return box;
        }

        static Material MaterialFor(string name, Color color)
        {
            if (materials.TryGetValue(name, out Material cached))
            {
                return cached;
            }
            string folder = AssetFolder + "/Materials";
            EnsureFolder(folder);
            string path = $"{folder}/M_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            materials[name] = material;
            return material;
        }

        static void Label(GameObject parent, string text, Vector3 position, float size = 0.5f)
        {
            var label = new GameObject($"Label · {text}");
            label.transform.SetParent(parent.transform, false);
            label.transform.localPosition = position;
            var mesh = label.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = labelFont;
            mesh.fontSize = 64;
            mesh.characterSize = size * 0.1f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = new Color(0.35f, 0.1f, 0.25f);
            label.GetComponent<MeshRenderer>().sharedMaterial = labelFont.material;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // ---------------------------------------------------------------- captures for review (batch only)

        /// <summary>Renders review shots. Batch: -executeMethod DreamMovers.Editor.MetricsTestBuilder.Capture -captureDir &lt;folder&gt;</summary>
        public static void Capture()
        {
            string dir = "TestEvidence/MetricsTest";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir")
                {
                    dir = args[i + 1];
                }
            }
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Shot(dir, "01_overview", new Vector3(24f, 38f, -22f), new Vector3(24f, 0f, 26f), 55f);
            Shot(dir, "02_corridors_doll_eye", new Vector3(10f, 0.9f, -3f), new Vector3(16f, 0.9f, 10f), 70f);
            Shot(dir, "03_carry_items", new Vector3(11f, 2.5f, -12f), new Vector3(11f, 0.5f, -4f), 60f);
            Shot(dir, "04_stairs_ramps", new Vector3(10f, 6f, 20f), new Vector3(10f, 0.5f, 36f), 65f);
        }

        static void Shot(string dir, string name, Vector3 from, Vector3 to, float fov)
        {
            var go = new GameObject("CaptureCamera");
            var camera = go.AddComponent<Camera>();
            go.transform.position = from;
            go.transform.LookAt(to);
            camera.fieldOfView = fov;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.83f, 0.92f);
            var target = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(go);
        }
    }
}
