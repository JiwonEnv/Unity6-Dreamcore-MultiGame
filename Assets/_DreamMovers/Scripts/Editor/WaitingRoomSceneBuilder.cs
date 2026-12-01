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

            AddWardrobe(graybox);
            AddCharacterStage(graybox);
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

        /// <summary>
        /// The wardrobe on the west wall, facing into the room: walk up to it and press the interact key to change
        /// clothes. (The character itself is picked only on entering the room.)
        /// </summary>
        static void AddWardrobe(Material graybox)
        {
            var wardrobe = new GameObject("OutfitWardrobe");
            wardrobe.transform.SetPositionAndRotation(new Vector3(-Width * 0.5f + 0.45f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            // Local axes: +Z faces into the room, X runs along the wall.
            Box(wardrobe, "Body", new Vector3(0f, 1f, 0f), new Vector3(1.3f, 2f, 0.6f), graybox);
            Box(wardrobe, "Door_L", new Vector3(-0.32f, 1f, 0.31f), new Vector3(0.6f, 1.85f, 0.03f), graybox);
            Box(wardrobe, "Door_R", new Vector3(0.32f, 1f, 0.31f), new Vector3(0.6f, 1.85f, 0.03f), graybox);
            Box(wardrobe, "Knob_L", new Vector3(-0.06f, 1f, 0.35f), new Vector3(0.05f, 0.12f, 0.05f), graybox);
            Box(wardrobe, "Knob_R", new Vector3(0.06f, 1f, 0.35f), new Vector3(0.05f, 0.12f, 0.05f), graybox);
            var front = new GameObject("Front").transform;
            front.SetParent(wardrobe.transform, false);
            front.localPosition = new Vector3(0f, 0f, 0.9f);
            var component = wardrobe.AddComponent<DMOutfitWardrobe>();
            var serialized = new SerializedObject(component);
            serialized.FindProperty("front").objectReferenceValue = front;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The character select stage: four podiums, one per character, in a closed room of its own far under the
        /// waiting room (nobody walking around can see it), with its own light and the camera the select screen
        /// shows it through (off until then).
        /// </summary>
        static void AddCharacterStage(Material graybox)
        {
            const float podiumHeight = 0.3f;
            const float podiumX = 4.6f;
            var stage = new GameObject("CharacterStage");
            stage.transform.position = new Vector3(0f, -40f, 0f);

            // The closed room around it (floor, walls, ceiling), so no outside light or view gets in.
            var walls = new GameObject("StageRoom");
            walls.transform.SetParent(stage.transform, false);
            const float minX = -2.6f;
            const float maxX = 5.8f;
            const float halfZ = 3.6f;
            const float roomHeight = 3.4f;
            float centerX = (minX + maxX) * 0.5f;
            float sizeX = maxX - minX;
            Box(walls, "Floor", new Vector3(centerX, -0.1f, 0f), new Vector3(sizeX, 0.2f, halfZ * 2f), graybox);
            Box(walls, "Ceiling", new Vector3(centerX, roomHeight + 0.1f, 0f), new Vector3(sizeX, 0.2f, halfZ * 2f), graybox);
            Box(walls, "Wall_Back", new Vector3(maxX + 0.1f, roomHeight * 0.5f, 0f), new Vector3(0.2f, roomHeight, halfZ * 2f), graybox);
            Box(walls, "Wall_Front", new Vector3(minX - 0.1f, roomHeight * 0.5f, 0f), new Vector3(0.2f, roomHeight, halfZ * 2f), graybox);
            Box(walls, "Wall_Left", new Vector3(centerX, roomHeight * 0.5f, halfZ + 0.1f), new Vector3(sizeX, roomHeight, 0.2f), graybox);
            Box(walls, "Wall_Right", new Vector3(centerX, roomHeight * 0.5f, -halfZ - 0.1f), new Vector3(sizeX, roomHeight, 0.2f), graybox);

            var podiums = new Transform[DMCharacters.Count];
            for (int i = 0; i < podiums.Length; ++i)
            {
                var podium = new GameObject($"Podium_{DMCharacters.All[i].Id}");
                podium.transform.SetParent(stage.transform, false);
                // Left to right as the stage camera sees them.
                podium.transform.localPosition = new Vector3(podiumX, 0f, 1.875f - i * 1.25f);
                GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                top.name = "Base";
                top.transform.SetParent(podium.transform, false);
                top.transform.localPosition = new Vector3(0f, podiumHeight * 0.5f, 0f);
                top.transform.localScale = new Vector3(0.9f, podiumHeight * 0.5f, 0.9f);
                top.GetComponent<MeshRenderer>().sharedMaterial = graybox;
                top.isStatic = true;
                podiums[i] = podium.transform;
            }

            var lampObject = new GameObject("StageLight", typeof(Light));
            lampObject.transform.SetParent(stage.transform, false);
            lampObject.transform.localPosition = new Vector3(podiumX - 2f, 2.9f, 0f);
            Light lamp = lampObject.GetComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 3f;
            lamp.color = new Color(1f, 0.92f, 0.8f);
            lamp.shadows = LightShadows.Soft;

            var cameraObject = new GameObject("StageCamera", typeof(Camera));
            cameraObject.transform.SetParent(stage.transform, false);
            cameraObject.transform.localPosition = new Vector3(-1.2f, 1.55f, 0f);
            cameraObject.transform.localRotation = Quaternion.Euler(4f, 90f, 0f);
            Camera view = cameraObject.GetComponent<Camera>();
            view.fieldOfView = 40f;
            view.nearClipPlane = 0.1f;
            // Drawn after the player's view, so it covers it while the select screen is up.
            view.depth = 10f;
            view.enabled = false;

            var component = stage.AddComponent<DMCharacterStage>();
            var serialized = new SerializedObject(component);
            SerializedProperty list = serialized.FindProperty("podiums");
            list.arraySize = podiums.Length;
            for (int i = 0; i < podiums.Length; ++i)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = podiums[i];
            }
            serialized.FindProperty("stageCamera").objectReferenceValue = view;
            serialized.FindProperty("podiumHeight").floatValue = podiumHeight;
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
