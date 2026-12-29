using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds Assets/_DreamMovers/Scenes/MainMenu.unity, the scene the game starts in: the out-game UI (title, main
    /// menu, room create and join, settings) over a small graybox stage with the player's doll on the right. Menu: Dream Movers/Build Main Menu Scene.
    /// Batch: -executeMethod DreamMovers.Editor.MainMenuSceneBuilder.Build
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        public const string ScenePath = ProjectFolders.Root + "/Scenes/MainMenu.unity";

        [MenuItem("Dream Movers/Build Main Menu Scene")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.13f, 0.1f, 0.14f);

            var sun = new GameObject("Sun", typeof(Light));
            Light light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.25f;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            AddStage();
            OutGameUIBuilder.AddTo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            OutGameUIBuilder.OrderBuildScenes();
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        /// <summary>
        /// A rug, a floor and a wall. Where on the screen the doll stands is up to the screen (DMMenuFraming): the words are on the left,
        /// and the lamp is over the doll, so the left stays dark behind them.
        /// </summary>
        static void AddStage()
        {
            Material graybox = ProcGenSceneBuilder.GrayboxMaterial();
            var root = new GameObject("MenuStage");
            Renderer floor = Part(root, "Floor", PrimitiveType.Cube, new Vector3(0f, -0.1f, 4f), new Vector3(16f, 0.2f, 8f), graybox);
            Renderer wall = Part(root, "Wall", PrimitiveType.Cube, new Vector3(0f, 3f, 6f), new Vector3(16f, 6.4f, 0.2f), graybox);
            Renderer rug = Part(root, "Rug", PrimitiveType.Cylinder, new Vector3(1.05f, 0.01f, 3.6f), new Vector3(1.8f, 0.01f, 1.8f), graybox);

            var spot = new GameObject("Spot").transform;
            spot.SetParent(root.transform, false);
            spot.localPosition = new Vector3(1.05f, 0.02f, 3.6f);

            var lamp = new GameObject("Lamp", typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(1.6f, 2.6f, 2.2f);
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.intensity = 3f;
            lamp.color = new Color(1f, 0.88f, 0.72f);
            lamp.shadows = LightShadows.Soft;

            Camera.main.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            Camera.main.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            Camera.main.fieldOfView = 34f;
            Camera.main.gameObject.AddComponent<DMMenuCamera>();
            var framing = new SerializedObject(Camera.main.gameObject.AddComponent<DMMenuFraming>());
            framing.FindProperty("feet").objectReferenceValue = spot;
            framing.ApplyModifiedPropertiesWithoutUndo();

            var serialized = new SerializedObject(root.AddComponent<DMMenuStage>());
            serialized.FindProperty("spot").objectReferenceValue = spot;
            serialized.FindProperty("floor").objectReferenceValue = floor;
            serialized.FindProperty("wall").objectReferenceValue = wall;
            serialized.FindProperty("rug").objectReferenceValue = rug;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Renderer Part(GameObject parent, string name, PrimitiveType shape, Vector3 center, Vector3 size, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            var look = part.GetComponent<MeshRenderer>();
            look.sharedMaterial = material;
            return look;
        }

        /// <summary>Every scene, in order (batch: -executeMethod DreamMovers.Editor.MainMenuSceneBuilder.BuildAll).</summary>
        [MenuItem("Dream Movers/Build All Scenes")]
        public static void BuildAll()
        {
            ProcGenSceneBuilder.Build();
            WaitingRoomSceneBuilder.Build();
            Build();
        }
    }
}
