using ProcLevelGen;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds the procedural test scene Assets/_DreamMovers/Scenes/ProcGen.unity, ported from Tools/ue/build_proc_level.py
    /// (tag ue5-final). Only the generator is placed: it assembles the 3 + 2 + 3 module kit from a new seed every run.
    /// The start module always sits at the origin (10 x 10 m, door toward +Z), so the player starts and the extraction
    /// zone are placed there. The scene also holds the network manager, the server's game mode (it fills the map with
    /// antiques, wardrobes and monsters), the HUD and the out-game UI (pause menu, loading screen; the menus too when played directly). No oil pastel look yet.
    /// Builds the gameplay prefabs first (Dream Movers > Build Gameplay Prefabs).
    /// Menu: Dream Movers/Build ProcGen Scene. Batch: -executeMethod DreamMovers.Editor.ProcGenSceneBuilder.Build
    /// </summary>
    public static class ProcGenSceneBuilder
    {
        public const string ScenePath = ProjectFolders.Root + "/Scenes/ProcGen.unity";
        const string MaterialFolder = ProjectFolders.Root + "/Art/MaterialLibrary/Graybox";
        const string MaterialPath = MaterialFolder + "/M_Graybox.mat";

        // Dream Movers names for the sample kit (the generator stays game-agnostic).
        static readonly (PLGRole Role, string Name)[] ModuleNames =
        {
            (PLGRole.Start, "EntranceHall"),
            (PLGRole.Hub, "CarouselHall"),
            (PLGRole.End, "AtticBedroom"),
        };
        /// <summary>
        /// What only some themes have (GDD 6.3): shelves no monster sees over in the clock study, a table and a chair for
        /// somebody big in the tea parlor. Plan space (cm), Z = 0 is the floor.
        /// </summary>
        static readonly (string Theme, string Module, Vector3 Center, Vector3 Size)[] ThemeProps =
        {
            ("ClockStudy", "RoomSmall", new Vector3(-150f, 60f, 110f), new Vector3(160f, 40f, 220f)),
            ("ClockStudy", "RoomSmall", new Vector3(150f, 60f, 110f), new Vector3(160f, 40f, 220f)),
            ("ClockStudy", "RoomSmall", new Vector3(-150f, -160f, 110f), new Vector3(40f, 140f, 220f)),
            ("ClockStudy", "RoomSmall", new Vector3(110f, -190f, 110f), new Vector3(40f, 140f, 220f)),
            ("ClockStudy", "RoomLarge", new Vector3(-220f, 220f, 110f), new Vector3(40f, 200f, 220f)),
            ("ClockStudy", "RoomLarge", new Vector3(170f, 250f, 110f), new Vector3(40f, 200f, 220f)),
            ("ClockStudy", "RoomLarge", new Vector3(-150f, -250f, 110f), new Vector3(40f, 200f, 220f)),
            ("ClockStudy", "RoomLarge", new Vector3(235f, -130f, 110f), new Vector3(200f, 40f, 220f)),
            ("TeacupParlor", "RoomSmall", new Vector3(0f, 190f, 134f), new Vector3(180f, 100f, 8f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-84f, 146f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-84f, 234f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomSmall", new Vector3(84f, 146f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomSmall", new Vector3(84f, 234f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomSmall", new Vector3(0f, 90f, 83f), new Vector3(60f, 60f, 6f)),
            ("TeacupParlor", "RoomSmall", new Vector3(0f, 63f, 131f), new Vector3(60f, 6f, 90f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-26f, 64f, 40f), new Vector3(8f, 8f, 80f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-26f, 116f, 40f), new Vector3(8f, 8f, 80f)),
            ("TeacupParlor", "RoomSmall", new Vector3(26f, 64f, 40f), new Vector3(8f, 8f, 80f)),
            ("TeacupParlor", "RoomSmall", new Vector3(26f, 116f, 40f), new Vector3(8f, 8f, 80f)),
            ("TeacupParlor", "RoomLarge", new Vector3(210f, -40f, 134f), new Vector3(180f, 100f, 8f)),
            ("TeacupParlor", "RoomLarge", new Vector3(126f, -84f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomLarge", new Vector3(126f, 4f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomLarge", new Vector3(294f, -84f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomLarge", new Vector3(294f, 4f, 65f), new Vector3(12f, 12f, 130f)),
            ("TeacupParlor", "RoomLarge", new Vector3(210f, 60f, 83f), new Vector3(60f, 60f, 6f)),
            ("TeacupParlor", "RoomLarge", new Vector3(210f, 87f, 131f), new Vector3(60f, 6f, 90f)),
            ("TeacupParlor", "RoomLarge", new Vector3(184f, 34f, 40f), new Vector3(8f, 8f, 80f)),
            ("TeacupParlor", "RoomLarge", new Vector3(184f, 86f, 40f), new Vector3(8f, 8f, 80f)),
            ("TeacupParlor", "RoomLarge", new Vector3(236f, 34f, 40f), new Vector3(8f, 8f, 80f)),
            ("TeacupParlor", "RoomLarge", new Vector3(236f, 86f, 40f), new Vector3(8f, 8f, 80f)),
        };

        static readonly string[] ThemeNames = { "TeacupParlor", "GlassGallery", "ClockStudy", "Chapel" };

        [MenuItem("Dream Movers/Build ProcGen Scene")]
        public static void Build()
        {
            GameplayPrefabBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Sun", typeof(Light));
            var light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;

            var generatorObject = new GameObject("LevelGenerator");
            var generator = generatorObject.AddComponent<PLGGenerator>();
            // Off until the network role is known: the server's game mode turns it on, clients build the server's seed.
            generator.enabled = false;
            generatorObject.AddComponent<DMLevelSync>();
            var serialized = new SerializedObject(generator);
            SerializedProperty modules = serialized.FindProperty("modules");
            for (int i = 0; i < modules.arraySize; ++i)
            {
                SerializedProperty module = modules.GetArrayElementAtIndex(i);
                var role = (PLGRole)module.FindPropertyRelative("Role").enumValueIndex;
                foreach ((PLGRole Role, string Name) entry in ModuleNames)
                {
                    if (entry.Role == role)
                    {
                        module.FindPropertyRelative("Name").stringValue = entry.Name;
                    }
                }
            }
            SerializedProperty themes = serialized.FindProperty("themes");
            for (int i = 0; i < themes.arraySize && i < ThemeNames.Length; ++i)
            {
                themes.GetArrayElementAtIndex(i).FindPropertyRelative("Name").stringValue = ThemeNames[i];
            }
            foreach ((string theme, string module, Vector3 center, Vector3 size) in ThemeProps)
            {
                SerializedProperty props = themes.GetArrayElementAtIndex(System.Array.IndexOf(ThemeNames, theme)).FindPropertyRelative("Props");
                SerializedProperty prop = props.GetArrayElementAtIndex(props.arraySize++);
                prop.FindPropertyRelative("Module").stringValue = module;
                prop.FindPropertyRelative("Box.Center").vector3Value = center;
                prop.FindPropertyRelative("Box.Size").vector3Value = size;
            }
            serialized.FindProperty("grayboxMaterial").objectReferenceValue = GrayboxMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // No preview is built here: play builds its own layout. Use Preview New Seed on the generator to look at layouts.

            // Inside the start module (plan X, Y in [-500, 500] cm); its only door is on plan +X (Unity +Z).
            var starts = new GameObject("PlayerStarts");
            float[] ys = { -180f, -60f, 60f, 180f };
            var startPoints = new Transform[ys.Length];
            for (int i = 0; i < ys.Length; ++i)
            {
                var start = new GameObject($"PlayerStart_{i}");
                start.transform.SetParent(starts.transform, false);
                start.transform.position = PLGSpace.ToUnity(new Vector3(150f, ys[i], 5f));
                startPoints[i] = start.transform;
            }

            // The music box bed, behind the starts (UE map: -250, 0, 100 cm, a 3 x 3 x 2 m box).
            var zone = new GameObject("ExtractionZone");
            zone.transform.position = PLGSpace.ToUnity(new Vector3(-250f, 0f, 100f));
            zone.AddComponent<DMExtractionZone>();

            // The way out once the tasks are done: the same spot here, but its own object, so either can move or change.
            var escape = new GameObject("EscapePoint");
            escape.transform.position = zone.transform.position;
            var escapeSettings = new SerializedObject(escape.AddComponent<DMEscapePoint>());
            escapeSettings.FindProperty("settings").objectReferenceValue = GameDataBuilder.Escape();
            escapeSettings.ApplyModifiedPropertiesWithoutUndo();

            // The entrance hall is safe (GDD 6.2). Under the generator, whose navmesh only reads its own children.
            var safe = new GameObject("SafeZone", typeof(NavMeshModifierVolume), typeof(DMSafeZone));
            safe.transform.SetParent(generatorObject.transform, false);
            var safeVolume = safe.GetComponent<NavMeshModifierVolume>();
            safeVolume.center = new Vector3(0f, 1.5f, 0f);
            safeVolume.size = new Vector3(10f, 4f, 10f);
            safeVolume.area = NavMesh.GetAreaFromName(DMSafeZone.AreaName);

            // Used only when this scene is played directly (editor, tests); a room coming from the waiting room keeps its own.
            WaitingRoomSceneBuilder.AddNetwork();

            var modeObject = new GameObject("GameMode");
            var mode = modeObject.AddComponent<DMGameMode>();
            var modeSettings = new SerializedObject(mode);
            void Prefab(string field, string path) => modeSettings.FindProperty(field).objectReferenceValue = AssetDatabase.LoadAssetAtPath<NetworkObject>(path);
            Prefab("gameStatePrefab", GameplayPrefabBuilder.GameStatePath);
            Prefab("dollPrefab", GameplayPrefabBuilder.DollPath);
            Prefab("valuablePrefab", GameplayPrefabBuilder.ValuablePath);
            Prefab("cottonBallPrefab", GameplayPrefabBuilder.CottonBallPath);
            Prefab("hidingSpotPrefab", GameplayPrefabBuilder.HidingSpotPath);
            Prefab("butlerPrefab", GameplayPrefabBuilder.ButlerPath);
            Prefab("bellHorsePrefab", GameplayPrefabBuilder.BellHorsePath);
            Prefab("stainFieldPrefab", GameplayPrefabBuilder.StainFieldPath);
            SerializedProperty tools = modeSettings.FindProperty("cleaningTools");
            tools.arraySize = 2;
            Prefab("cleaningTools.Array.data[0]", GameplayPrefabBuilder.MopPath);
            Prefab("cleaningTools.Array.data[1]", GameplayPrefabBuilder.SpawnedBucketPath);
            modeSettings.FindProperty("weapons").arraySize = 2;
            Prefab("weapons.Array.data[0]", GameplayPrefabBuilder.KnittingNeedlePath);
            Prefab("weapons.Array.data[1]", GameplayPrefabBuilder.SlingshotPath);
            modeSettings.FindProperty("purifiers").arraySize = 1;
            Prefab("purifiers.Array.data[0]", GameplayPrefabBuilder.LullabyBoxPath);
            modeSettings.FindProperty("objectiveSet.clean.weight").intValue = 1;
            modeSettings.FindProperty("generator").objectReferenceValue = generator;
            modeSettings.FindProperty("settings").objectReferenceValue = GameDataBuilder.Round();
            modeSettings.FindProperty("valuableSet").objectReferenceValue = GameDataBuilder.ChapterOne();
            SerializedProperty startList = modeSettings.FindProperty("playerStarts");
            startList.arraySize = startPoints.Length;
            for (int i = 0; i < startPoints.Length; ++i)
            {
                startList.GetArrayElementAtIndex(i).objectReferenceValue = startPoints[i];
            }
            modeSettings.ApplyModifiedPropertiesWithoutUndo();

            var ui = new GameObject("UI");
            ui.AddComponent<DMHud>();
            HudUIBuilder.AddTo();
            // Pause menu, loading screen and pop-ups in play (and the menus when this scene is played directly).
            OutGameUIBuilder.AddTo();

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(PLGSpace.ToUnity(new Vector3(-350f, 0f, 170f)), Quaternion.identity);
            cameraObject.AddComponent<DMViewCamera>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            OutGameUIBuilder.OrderBuildScenes();
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        public static Material GrayboxMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
            {
                return material;
            }
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                ProjectFolders.Create();
            }
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Graybox" };
            material.SetFloat("_Smoothness", 0.1f);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
