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
        /// What only some themes have (GDD 6.3): shelves no monster sees over in the clock study, show cases
        /// with narrow ways between them in the glass gallery (a crouching doll is behind them, a standing one is not), a table and a chair for
        /// somebody big in the tea parlor (monsters walk under the table, too). Plan space (cm), Z = 0 is the floor.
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
            ("GlassGallery", "RoomSmall", new Vector3(-125f, 200f, 45f), new Vector3(50f, 160f, 90f)),
            ("GlassGallery", "RoomSmall", new Vector3(125f, 200f, 45f), new Vector3(50f, 160f, 90f)),
            ("GlassGallery", "RoomSmall", new Vector3(-170f, -120f, 45f), new Vector3(140f, 50f, 90f)),
            ("GlassGallery", "RoomSmall", new Vector3(110f, -60f, 45f), new Vector3(50f, 120f, 90f)),
            ("GlassGallery", "RoomLarge", new Vector3(-230f, 180f, 45f), new Vector3(50f, 160f, 90f)),
            ("GlassGallery", "RoomLarge", new Vector3(150f, 180f, 45f), new Vector3(50f, 180f, 90f)),
            ("GlassGallery", "RoomLarge", new Vector3(-80f, -190f, 45f), new Vector3(50f, 160f, 90f)),
            ("GlassGallery", "RoomLarge", new Vector3(220f, -150f, 45f), new Vector3(50f, 180f, 90f)),
            ("GlassGallery", "RoomLarge", new Vector3(-400f, 50f, 45f), new Vector3(120f, 50f, 90f)),
            ("TeacupParlor", "RoomSmall", new Vector3(0f, 200f, 215f), new Vector3(220f, 120f, 10f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-102f, 148f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-102f, 252f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomSmall", new Vector3(102f, 148f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomSmall", new Vector3(102f, 252f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomSmall", new Vector3(0f, 95f, 104f), new Vector3(90f, 90f, 8f)),
            ("TeacupParlor", "RoomSmall", new Vector3(0f, 53f, 163f), new Vector3(90f, 6f, 110f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-40f, 55f, 50f), new Vector3(10f, 10f, 100f)),
            ("TeacupParlor", "RoomSmall", new Vector3(-40f, 135f, 50f), new Vector3(10f, 10f, 100f)),
            ("TeacupParlor", "RoomSmall", new Vector3(40f, 55f, 50f), new Vector3(10f, 10f, 100f)),
            ("TeacupParlor", "RoomSmall", new Vector3(40f, 135f, 50f), new Vector3(10f, 10f, 100f)),
            ("TeacupParlor", "RoomLarge", new Vector3(210f, -50f, 215f), new Vector3(220f, 120f, 10f)),
            ("TeacupParlor", "RoomLarge", new Vector3(108f, -102f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomLarge", new Vector3(108f, 2f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomLarge", new Vector3(312f, -102f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomLarge", new Vector3(312f, 2f, 105f), new Vector3(16f, 16f, 210f)),
            ("TeacupParlor", "RoomLarge", new Vector3(210f, 55f, 104f), new Vector3(90f, 90f, 8f)),
            ("TeacupParlor", "RoomLarge", new Vector3(210f, 97f, 163f), new Vector3(90f, 6f, 110f)),
            ("TeacupParlor", "RoomLarge", new Vector3(170f, 15f, 50f), new Vector3(10f, 10f, 100f)),
            ("TeacupParlor", "RoomLarge", new Vector3(170f, 95f, 50f), new Vector3(10f, 10f, 100f)),
            ("TeacupParlor", "RoomLarge", new Vector3(250f, 15f, 50f), new Vector3(10f, 10f, 100f)),
            ("TeacupParlor", "RoomLarge", new Vector3(250f, 95f, 50f), new Vector3(10f, 10f, 100f)),
        };

        // The attic bedroom's floor lies higher, with a stair along one wall: its big antiques have to come down (GDD 6.2). In cm.
        const float LoftHeight = 150f;
        const float LoftFrom = 50f;
        const float StepHeight = 15f;
        const float StepDepth = 30f;

        static readonly Color ShowCase = new Color(0.62f, 0.78f, 0.86f);

        static readonly string[] ThemeNames = { "TeacupParlor", "GlassGallery", "ClockStudy", "Chapel" };

        /// <summary>One solid step: there is no room under it where a monster could not follow.</summary>
        static void AddLoft(SerializedProperty module)
        {
            Vector2 half = module.FindPropertyRelative("Size").vector2Value * 0.5f - Vector2.one * 10f;
            SerializedProperty props = module.FindPropertyRelative("Props");
            void Box(float fromX, float toX, float fromY, float toY, float height)
            {
                SerializedProperty box = props.GetArrayElementAtIndex(props.arraySize++);
                box.FindPropertyRelative("Center").vector3Value = new Vector3((fromX + toX) * 0.5f, (fromY + toY) * 0.5f, height * 0.5f);
                box.FindPropertyRelative("Size").vector3Value = new Vector3(toX - fromX, toY - fromY, height);
            }

            Box(LoftFrom, half.x, -half.y, half.y, LoftHeight);
            float from = LoftFrom;
            for (float top = LoftHeight - StepHeight; top > 0f; top -= StepHeight)
            {
                Box(from - StepDepth, from, half.y - 200f, half.y, top);
                from -= StepDepth;
            }
            SerializedProperty spots = module.FindPropertyRelative("SpawnPoints");
            for (int i = 0; i < spots.arraySize; ++i)
            {
                SerializedProperty at = spots.GetArrayElementAtIndex(i).FindPropertyRelative("Location");
                if (at.vector3Value.x > LoftFrom)
                {
                    at.vector3Value += Vector3.forward * LoftHeight;
                }
            }
        }

        [MenuItem("Dream Movers/Build ProcGen Scene")]
        public static void Build()
        {
            GameplayPrefabBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            DreamSceneKit.AddLight();
            var generatorObject = new GameObject("LevelGenerator");
            var generator = generatorObject.AddComponent<PLGGenerator>();
            // Off until the network role is known: the server's game mode turns it on, clients build the server's seed.
            generator.enabled = false;
            generatorObject.AddComponent<DMLevelSync>();
            var ground = generatorObject.AddComponent<DMGroundFromGenerator>();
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
                        if (role == PLGRole.End)
                        {
                            AddLoft(module);
                        }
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
                prop.FindPropertyRelative("Tint").colorValue = theme == "GlassGallery" ? ShowCase : Color.clear;
                prop.FindPropertyRelative("Box.Center").vector3Value = center;
                prop.FindPropertyRelative("Box.Size").vector3Value = size;
            }
            serialized.FindProperty("grayboxMaterial").objectReferenceValue = GrayboxMaterial();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // No preview is built here: play builds its own layout. Use Preview New Seed on the generator to look at layouts.

            // The start module lies around the generator; its only door is ahead (+Z), so the entrance is the same as anywhere.
            DreamSceneKit.AddRest(ground);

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
