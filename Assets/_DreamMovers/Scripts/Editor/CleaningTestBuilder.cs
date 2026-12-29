using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DreamMovers.Editor
{
    /// <summary>Builds the cleaning sandbox. Batch: -executeMethod DreamMovers.Editor.CleaningTestBuilder.Build.</summary>
    public static class CleaningTestBuilder
    {
        const string Data = "Assets/_DreamMovers/Data/Cleaning";
        const string Sandbox = "Assets/_Sandbox/CleaningTest";
        const string Gameplay = GameplayPrefabBuilder.Folder;
        const string FieldPath = Gameplay + "/StainField.prefab";
        const string MopPath = Gameplay + "/Mop.prefab";
        const string BucketPath = Gameplay + "/Bucket.prefab";
        const string MarkerPath = Gameplay + "/StainMarker.prefab";
        const string PointPath = Gameplay + "/StainSpawnPoint.prefab";

        [MenuItem("Dream Movers/Sandbox/Build Cleaning Test (청소 테스트)")]
        public static void Build()
        {
            Folder(Data);
            Folder(Sandbox);
            if (AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(GameplayPrefabBuilder.PrefabListPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.DollPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.GameStatePath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.ValuablePath) == null)
            {
                GameplayPrefabBuilder.Build();
            }
            Material quad = MaterialAsset(DMStainQuadView.MaterialPath, "Universal Render Pipeline/Unlit", true);
            Material decal = MaterialAsset(DMStainDecalView.MaterialPath, "Shader Graphs/Decal", false);
            DMStainType fluff = TypeAsset("DMStainType_BlackFluff.asset", "검은 솜뭉치", new Color(0.08f, 0.07f, 0.09f, 0.85f));
            DMStainType nightmare = TypeAsset("DMStainType_NightmareMark.asset", "악몽 자국", new Color(0.24f, 0.08f, 0.22f, 0.85f));
            Texture2D circle = CircleTexture(Data + "/T_StainCircle.png", Color.white);
            if (quad.GetTexture("_BaseMap") == null)
            {
                quad.SetTexture("_BaseMap", circle);
                EditorUtility.SetDirty(quad);
            }
            EnsureTypeDecal(fluff, decal, "BlackFluff");
            EnsureTypeDecal(nightmare, decal, "NightmareMark");
            DMCleaningSettings normal = Settings("DMCleaningSettings_Default.asset", DMStainDrawMode.Quad, quad, decal, fluff, nightmare);
            DMCleaningSettings quadSettings = Settings("DMCleaningSettings_Quad.asset", DMStainDrawMode.Quad, quad, decal, fluff, nightmare);
            DMCleaningSettings decalSettings = Settings("DMCleaningSettings_Decal.asset", DMStainDrawMode.Decal, quad, decal, fluff, nightmare);
            Prefabs(normal, fluff);
            EnsureDecalFeature();
            // Pass paths, not objects: each NewScene(Single) unloads unreferenced assets and would leave dead references.
            string normalPath = AssetDatabase.GetAssetPath(normal);
            string fluffPath = AssetDatabase.GetAssetPath(fluff);
            string nightmarePath = AssetDatabase.GetAssetPath(nightmare);
            string quadSettingsPath = AssetDatabase.GetAssetPath(quadSettings);
            string decalSettingsPath = AssetDatabase.GetAssetPath(decalSettings);
            SceneAsset(Sandbox + "/CleaningTest.unity", normalPath, fluffPath, nightmarePath, 0);
            string playground = Sandbox + "/CleaningPlayground.unity";
            if (!File.Exists(playground)) SceneAsset(playground, normalPath, fluffPath, nightmarePath, 1);
            SceneAsset(Sandbox + "/CleaningCompare_Quad.unity", quadSettingsPath, fluffPath, nightmarePath, 2);
            SceneAsset(Sandbox + "/CleaningCompare_Decal.unity", decalSettingsPath, fluffPath, nightmarePath, 2);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (string path in new[] { Sandbox + "/CleaningTest.unity", playground, Sandbox + "/CleaningCompare_Quad.unity", Sandbox + "/CleaningCompare_Decal.unity" })
            {
                if (!scenes.Exists(s => s.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            OutGameUIBuilder.OrderBuildScenes();
            AssetDatabase.SaveAssets();
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Material MaterialAsset(string path, string shaderName, bool transparent)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = shaderName == "Shader Graphs/Decal"
                ? AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Decal.shadergraph")
                : Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Missing shader: " + shaderName);
            material = new Material(shader);
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Texture2D CircleTexture(string path, Color color)
        {
            bool create = !File.Exists(path);
            if (!create)
            {
                var existing = new Texture2D(2, 2);
                if (existing.LoadImage(File.ReadAllBytes(path)) && existing.width == 128 && existing.height == 128)
                {
                    create = true;
                    for (int y = 0; y < 128 && create; y++)
                    {
                        for (int x = 0; x < 128; x++)
                        {
                            float radius = new Vector2((x + 0.5f) / 64f - 1f, (y + 0.5f) / 64f - 1f).magnitude;
                            Color32 expected = new Color(color.r, color.g, color.b, color.a * (1f - Mathf.SmoothStep(0.75f, 1f, radius)));
                            Color32 actual = existing.GetPixel(x, y);
                            if (Mathf.Abs(actual.r - expected.r) > 1 || Mathf.Abs(actual.g - expected.g) > 1 ||
                                Mathf.Abs(actual.b - expected.b) > 1 || Mathf.Abs(actual.a - expected.a) > 1)
                            {
                                create = false;
                                break;
                            }
                        }
                    }
                }
                Object.DestroyImmediate(existing);
            }
            if (create)
            {
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float radius = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                        Color pixel = color;
                        pixel.a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, radius));
                        texture.SetPixel(x, y, pixel);
                    }
                }
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void EnsureTypeDecal(DMStainType type, Material source, string suffix)
        {
            Texture2D circle = CircleTexture(Data + "/T_Stain" + suffix + ".png", type.color);
            if (type.decalMaterial != null) return;
            string path = Data + "/M_StainDecal_" + suffix + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                material.SetTexture("Base_Map", circle);
                AssetDatabase.CreateAsset(material, path);
            }
            type.decalMaterial = material;
            EditorUtility.SetDirty(type);
        }

        static DMStainType TypeAsset(string file, string label, Color color)
        {
            string path = Data + "/" + file;
            var type = AssetDatabase.LoadAssetAtPath<DMStainType>(path);
            if (type != null) return type;
            type = ScriptableObject.CreateInstance<DMStainType>();
            type.displayName = label;
            type.color = color;
            AssetDatabase.CreateAsset(type, path);
            return type;
        }

        static DMCleaningSettings Settings(string file, DMStainDrawMode mode, Material quad, Material decal, DMStainType first, DMStainType second)
        {
            string path = Data + "/" + file;
            var settings = AssetDatabase.LoadAssetAtPath<DMCleaningSettings>(path);
            if (settings != null) return settings;
            settings = ScriptableObject.CreateInstance<DMCleaningSettings>();
            settings.drawMode = mode;
            settings.quadMaterial = quad;
            settings.decalMaterial = decal;
            settings.stainTypes.Add(first);
            settings.stainTypes.Add(second);
            AssetDatabase.CreateAsset(settings, path);
            return settings;
        }

        static GameObject SavePrefab(string path, GameObject root)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            var network = prefab.GetComponent<NetworkObject>();
            if (network != null)
            {
                typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(network, null);
                EditorUtility.SetDirty(prefab);
                AssetDatabase.SaveAssetIfDirty(prefab);
            }
            return prefab;
        }

        static void Prefabs(DMCleaningSettings settings, DMStainType type)
        {
            var field = new GameObject("StainField", typeof(NetworkObject), typeof(DMStainField));
            FieldSettings(field.GetComponent<DMStainField>(), settings);
            GameObject fieldPrefab = SavePrefab(FieldPath, field);
            var mop = new GameObject("Mop", typeof(Rigidbody), typeof(NetworkObject), typeof(NetworkTransform), typeof(NetworkRigidbody), typeof(DMMop));
            var sync = mop.GetComponent<NetworkTransform>();
            sync.SyncScaleX = sync.SyncScaleY = sync.SyncScaleZ = false;
            GameObject mopPrefab = SavePrefab(MopPath, mop);
            var bucket = new GameObject("Bucket", typeof(BoxCollider), typeof(DMCleanStation));
            var area = bucket.GetComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = new Vector3(0f, 0.3f, 0f);
            area.size = new Vector3(0.8f, 0.6f, 0.8f);
            Box(bucket.transform, "BucketVisual", new Vector3(0f, 0.2f, 0f), new Vector3(0.8f, 0.4f, 0.8f), false);
            SavePrefab(BucketPath, bucket);
            var marker = new GameObject("StainMarker", typeof(DMStainMarker));
            marker.GetComponent<DMStainMarker>().stainType = type;
            SavePrefab(MarkerPath, marker);
            SavePrefab(PointPath, new GameObject("StainSpawnPoint", typeof(DMStainSpawnPoint)));
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(GameplayPrefabBuilder.PrefabListPath);
            foreach (GameObject prefab in new[] { fieldPrefab, mopPrefab })
            {
                bool found = false;
                foreach (NetworkPrefab entry in list.PrefabList) if (entry.Prefab == prefab) found = true;
                if (!found) list.Add(new NetworkPrefab { Prefab = prefab });
            }
            EditorUtility.SetDirty(list);
        }

        /// <summary>Adds the decal renderer feature only when it is missing.</summary>
        public static void EnsureDecalFeature()
        {
            foreach (string path in new[] { "Assets/_DreamMovers/Settings/PC_Renderer.asset", "Assets/_DreamMovers/Settings/PC_Low_Renderer.asset", "Assets/_DreamMovers/Settings/Mobile_Renderer.asset" })
            {
                var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (data == null) throw new InvalidOperationException("Missing renderer: " + path);
                if (data.rendererFeatures.Exists(feature => feature is DecalRendererFeature)) continue;
                var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                feature.name = "DecalRendererFeature";
                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);
                var serialized = new SerializedObject(data);
                var map = serialized.FindProperty("m_RendererFeatureMap");
                map.arraySize = data.rendererFeatures.Count;
                for (int i = 0; i < data.rendererFeatures.Count; i++)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out string guid, out long id);
                    map.GetArrayElementAtIndex(i).longValue = id;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                data.SetDirty();
                feature.SetActive(true);
                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(data);
            }
        }

        static void FieldSettings(DMStainField field, DMCleaningSettings settings)
        {
            var so = new SerializedObject(field);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Instance(string path, Transform parent, Vector3 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }

        static void SceneAsset(string path, string settingsPath, string firstPath, string secondPath, int kind)
        {
            // NewScene(Single) unloads assets nothing references, so load the settings and types after it.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var settings = AssetDatabase.LoadAssetAtPath<DMCleaningSettings>(settingsPath);
            var first = AssetDatabase.LoadAssetAtPath<DMStainType>(firstPath);
            var second = AssetDatabase.LoadAssetAtPath<DMStainType>(secondPath);
            if (settings == null || first == null || second == null)
            {
                throw new InvalidOperationException($"Cleaning assets missing for {path}");
            }
            var sun = new GameObject("Sun", typeof(Light));
            sun.GetComponent<Light>().type = LightType.Directional;
            sun.GetComponent<Light>().intensity = 1.5f;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var room = new GameObject("Room");
            Box(room.transform, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(10f, 0.2f, 10f));
            Box(room.transform, "Wall_North", new Vector3(0f, 1.5f, 5f), new Vector3(10f, 3f, 0.2f));
            Box(room.transform, "Wall_West", new Vector3(-5f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f));
            Box(room.transform, "Wall_East", new Vector3(5f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f));
            Box(room.transform, "Wall_South", new Vector3(0f, 1.5f, -5f), new Vector3(10f, 3f, 0.2f));
            WaitingRoomSceneBuilder.AddNetwork();
            new GameObject("CleaningSoloStart", typeof(DMCleaningSoloStart));
            var starts = new Transform[4];
            var startRoot = new GameObject("PlayerStarts");
            for (int i = 0; i < starts.Length; i++)
            {
                starts[i] = new GameObject("PlayerStart_" + i).transform;
                starts[i].SetParent(startRoot.transform, false);
                starts[i].position = new Vector3(-1.8f + i * 1.2f, 0.05f, -3.8f);
            }
            var mode = new GameObject("GameMode", typeof(DMGameMode)).GetComponent<DMGameMode>();
            var so = new SerializedObject(mode);
            so.FindProperty("gameStatePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NetworkObject>(GameplayPrefabBuilder.GameStatePath);
            so.FindProperty("dollPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NetworkObject>(GameplayPrefabBuilder.DollPath);
            so.FindProperty("settings").objectReferenceValue = GameDataBuilder.CleaningTestRound();
            var objectives = so.FindProperty("objectiveSet");
            objectives.FindPropertyRelative("carry").FindPropertyRelative("weight").intValue = 0;
            var clean = objectives.FindPropertyRelative("clean");
            clean.FindPropertyRelative("weight").intValue = 1;
            clean.FindPropertyRelative("percent").vector2IntValue = new Vector2Int(80, 80);
            var startList = so.FindProperty("playerStarts");
            startList.arraySize = starts.Length;
            for (int i = 0; i < starts.Length; i++) startList.GetArrayElementAtIndex(i).objectReferenceValue = starts[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            var field = Instance(FieldPath, null, Vector3.zero);
            FieldSettings(field.GetComponent<DMStainField>(), settings);
            if (kind == 2)
            {
                // Both comparison scenes must place the same random stains.
                var seeded = new SerializedObject(field.GetComponent<DMStainField>());
                seeded.FindProperty("randomSeed").intValue = 20261212;
                seeded.ApplyModifiedPropertiesWithoutUndo();
            }
            if (kind == 0)
            {
                for (int i = 0; i < 12; i++) Instance(PointPath, field.transform, new Vector3(-3f + i % 4 * 2f, 1f, -1.5f + i / 4 * 2f));
                Marker(new Vector3(-1f, 0.01f, 0f), Vector3.up, first);
                Marker(new Vector3(1f, 1f, 4.89f), Vector3.back, second);
                Instance(MopPath, null, new Vector3(-3f, 0.8f, -2.5f));
                Instance(MopPath, null, new Vector3(-2f, 0.8f, -2.5f));
                Instance(BucketPath, null, new Vector3(3f, 0f, -2.5f));
                new GameObject("ExtractionZone", typeof(DMExtractionZone)).transform.position = new Vector3(0f, 1f, -4f);
                for (int i = 0; i < 3; i++) Instance(GameplayPrefabBuilder.ValuablePath, null, new Vector3(-2f + i * 2f, 0.6f, 3f));
            }
            if (kind == 2)
            {
                Material compareMaterial = MaterialAsset(Data + "/M_CleaningCompareRoom.mat", "Universal Render Pipeline/Lit", false);
                if (compareMaterial.color == Color.white)
                {
                    compareMaterial.color = new Color(0.55f, 0.55f, 0.55f);
                    EditorUtility.SetDirty(compareMaterial);
                }
                Box(room.transform, "Step", new Vector3(-2f, 0.25f, 1f), new Vector3(2f, 0.5f, 1f));
                var ramp = Box(room.transform, "Ramp", new Vector3(2f, 0.35f, 1f), new Vector3(2f, 0.2f, 2.5f));
                ramp.transform.rotation = Quaternion.Euler(-15f, 0f, 0f);
                Box(room.transform, "Pillar", new Vector3(0f, 1f, 2.5f), new Vector3(0.8f, 2f, 0.8f));
                foreach (MeshRenderer surface in room.GetComponentsInChildren<MeshRenderer>()) surface.sharedMaterial = compareMaterial;
                Marker(new Vector3(0f, 0.01f, -0.5f), Vector3.up, first);
                Marker(new Vector3(-3f, 0.01f, 4.85f), Vector3.up, second);
                Marker(new Vector3(-2f, 0.51f, 1f), Vector3.up, first);
                Marker(new Vector3(2f, 0.45f, 1f), ramp.transform.up, second);
                Marker(new Vector3(0f, 1f, 2.09f), Vector3.back, first);
                CameraPoint("CamOverview", new Vector3(8f, 9f, -10f), Vector3.zero);
                CameraPoint("CamCorners", new Vector3(-3.5f, 2.8f, -0.8f), new Vector3(-2.5f, 0.2f, 3f));
                CameraPoint("CamAngle", new Vector3(4f, 2.5f, -2f), new Vector3(1f, 0.3f, 1f));
            }
            new GameObject("UI", typeof(DMHud));
            OutGameUIBuilder.AddTo();
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(DMViewCamera));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 1.7f, -4f);
            EditorSceneManager.SaveScene(scene, path);
            // A scene object's network ID comes from its scene GlobalObjectId, filled in NetworkObject.OnValidate.
            // Batch mode never calls it, so every instance would keep the prefab's ID and collide at spawn.
            // Fill it once the scene has a path, then save again (same cause as GameplayPrefabBuilder.Save).
            MethodInfo validate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (NetworkObject networkObject in Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                validate?.Invoke(networkObject, null);
                EditorUtility.SetDirty(networkObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
        }

        static void Marker(Vector3 position, Vector3 normal, DMStainType type)
        {
            var marker = Instance(MarkerPath, null, position);
            marker.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
            marker.GetComponent<DMStainMarker>().stainType = type;
        }

        static void CameraPoint(string name, Vector3 position, Vector3 target)
        {
            var point = new GameObject(name).transform;
            point.position = position;
            point.LookAt(target);
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, bool collider = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = ProcGenSceneBuilder.GrayboxMaterial();
            if (!collider) Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }
    }
}
