using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds Assets/_DreamMovers/Scenes/WaitingRoom.unity, where every room starts and comes back to between dreams:
    /// a graybox room, four player starts, the room's network (switched on by <see cref="DMNetworkBootstrap"/>),
    /// the waiting room logic, the HUD and the out-game UI. What the room offers (a shop or else) is not decided yet.
    /// Menu: Dream Movers/Build Waiting Room Scene. Batch: -executeMethod DreamMovers.Editor.WaitingRoomSceneBuilder.Build
    /// </summary>
    public static class WaitingRoomSceneBuilder
    {
        public const string ScenePath = ProjectFolders.Root + "/Scenes/WaitingRoom.unity";

        const float Width = 12f;
        const float Depth = 10f;
        const float Height = 3.2f;

        [MenuItem("Dream Movers/Build Waiting Room Scene")]
        public static void Build()
        {
            GameplayPrefabBuilder.Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Sun", typeof(Light));
            Light light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;

            Material graybox = ProcGenSceneBuilder.GrayboxMaterial();
            var room = new GameObject("Room");
            Box(room, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(Width, 0.2f, Depth), graybox);
            Box(room, "Wall_North", new Vector3(0f, Height * 0.5f, Depth * 0.5f), new Vector3(Width, Height, 0.2f), graybox);
            Box(room, "Wall_South", new Vector3(0f, Height * 0.5f, -Depth * 0.5f), new Vector3(Width, Height, 0.2f), graybox);
            Box(room, "Wall_East", new Vector3(Width * 0.5f, Height * 0.5f, 0f), new Vector3(0.2f, Height, Depth), graybox);
            Box(room, "Wall_West", new Vector3(-Width * 0.5f, Height * 0.5f, 0f), new Vector3(0.2f, Height, Depth), graybox);
            // The way into the dream, on the north wall (a frame only for now).
            Box(room, "DreamDoor_Left", new Vector3(-0.8f, 1.1f, Depth * 0.5f - 0.2f), new Vector3(0.2f, 2.2f, 0.2f), graybox);
            Box(room, "DreamDoor_Right", new Vector3(0.8f, 1.1f, Depth * 0.5f - 0.2f), new Vector3(0.2f, 2.2f, 0.2f), graybox);
            Box(room, "DreamDoor_Top", new Vector3(0f, 2.3f, Depth * 0.5f - 0.2f), new Vector3(1.8f, 0.2f, 0.2f), graybox);

            var starts = new GameObject("PlayerStarts");
            var startPoints = new Transform[4];
            for (int i = 0; i < startPoints.Length; ++i)
            {
                var start = new GameObject($"PlayerStart_{i}");
                start.transform.SetParent(starts.transform, false);
                start.transform.SetPositionAndRotation(new Vector3(-2.25f + i * 1.5f, 0.05f, -2.5f), Quaternion.identity);
                startPoints[i] = start.transform;
            }

            AddNetwork();

            var logic = new GameObject("WaitingRoom");
            var waitingRoom = logic.AddComponent<DMWaitingRoom>();
            var settings = new SerializedObject(waitingRoom);
            settings.FindProperty("gameStatePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NetworkObject>(GameplayPrefabBuilder.GameStatePath);
            settings.FindProperty("dollPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NetworkObject>(GameplayPrefabBuilder.DollPath);
            SerializedProperty startList = settings.FindProperty("playerStarts");
            startList.arraySize = startPoints.Length;
            for (int i = 0; i < startPoints.Length; ++i)
            {
                startList.GetArrayElementAtIndex(i).objectReferenceValue = startPoints[i];
            }
            settings.ApplyModifiedPropertiesWithoutUndo();

            var ui = new GameObject("UI");
            ui.AddComponent<DMHud>();
            OutGameUIBuilder.AddTo();

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, -4.5f), Quaternion.identity);
            cameraObject.AddComponent<DMViewCamera>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            OutGameUIBuilder.OrderBuildScenes();
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        /// <summary>
        /// The room's network, kept switched off in the scene: <see cref="DMNetworkBootstrap"/> turns it on when this
        /// scene opens a room, or drops it when a running room moves here. Shared by every room scene.
        /// </summary>
        public static void AddNetwork()
        {
            var holder = new GameObject("Network");
            var bootstrap = holder.AddComponent<DMNetworkBootstrap>();
            var networkObject = new GameObject("NetworkManager");
            networkObject.transform.SetParent(holder.transform, false);
            networkObject.SetActive(false);
            var network = networkObject.AddComponent<NetworkManager>();
            var transport = networkObject.AddComponent<UnityTransport>();
            network.NetworkConfig = new NetworkConfig { NetworkTransport = transport, ConnectionApproval = false, EnableSceneManagement = true };
            network.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(GameplayPrefabBuilder.PrefabListPath));
            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("network").objectReferenceValue = networkObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Box(GameObject parent, string name, Vector3 center, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = center;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            box.isStatic = true;
        }
    }
}
