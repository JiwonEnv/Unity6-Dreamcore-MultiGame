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
            AddDressingRoom(graybox);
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
        /// The dressing room the wardrobe opens: a small closed room far under the waiting room (beside the character
        /// stage, out of everyone's sight) with a rug where the player's character stands, a mirror, a clothes rack, a
        /// curtain, its own light and its own camera (off until the outfit screen is up).
        /// </summary>
        static void AddDressingRoom(Material graybox)
        {
            var root = new GameObject("DressingRoom");
            root.transform.position = new Vector3(30f, -40f, 0f);
            var room = new GameObject("Room");
            room.transform.SetParent(root.transform, false);
            const float halfX = 2.6f;
            const float backZ = 2.6f;
            const float frontZ = -3f;
            const float roomHeight = 3f;
            float depth = backZ - frontZ;
            float centerZ = (backZ + frontZ) * 0.5f;
            // Floor, ceiling and walls overlap at the edges, so no light gets in through the seams.
            Box(room, "Floor", new Vector3(0f, -0.1f, centerZ), new Vector3(halfX * 2f + 0.8f, 0.2f, depth + 0.8f), graybox);
            Box(room, "Ceiling", new Vector3(0f, roomHeight + 0.1f, centerZ), new Vector3(halfX * 2f + 0.8f, 0.2f, depth + 0.8f), graybox);
            Box(room, "Wall_Left", new Vector3(-halfX - 0.1f, roomHeight * 0.5f, centerZ), new Vector3(0.2f, roomHeight + 0.4f, depth + 0.4f), graybox);
            Box(room, "Wall_Right", new Vector3(halfX + 0.1f, roomHeight * 0.5f, centerZ), new Vector3(0.2f, roomHeight + 0.4f, depth + 0.4f), graybox);
            Box(room, "Wall_Front", new Vector3(0f, roomHeight * 0.5f, frontZ - 0.1f), new Vector3(halfX * 2f + 0.4f, roomHeight + 0.4f, 0.2f), graybox);
            Box(room, "Curtain_Back", new Vector3(0f, roomHeight * 0.5f, backZ + 0.05f), new Vector3(halfX * 2f + 0.4f, roomHeight + 0.4f, 0.1f), graybox);

            // A clothes rack with the three color sets on the left (the outfit panel covers the right side of the
            // screen), a tall standing mirror on the right, a round rug in the middle.
            Box(room, "Rack_Base_L", new Vector3(-2.35f, 0.85f, 1.7f), new Vector3(0.06f, 1.7f, 0.06f), graybox);
            Box(room, "Rack_Base_R", new Vector3(-1.35f, 0.85f, 1.7f), new Vector3(0.06f, 1.7f, 0.06f), graybox);
            Box(room, "Rack_Bar", new Vector3(-1.85f, 1.65f, 1.7f), new Vector3(1.1f, 0.05f, 0.05f), graybox);
            for (int i = 0; i < 3; ++i)
            {
                // One hanging piece per color set (tinted at runtime to the character's sets; hooks in brass).
                Box(room, $"Hook_{i}", new Vector3(-2.15f + i * 0.3f, 1.58f, 1.7f), new Vector3(0.04f, 0.12f, 0.04f), graybox);
                Box(room, $"Cloth_{i}", new Vector3(-2.15f + i * 0.3f, 1.25f, 1.7f), new Vector3(0.24f, 0.55f, 0.06f), graybox);
            }
            Box(room, "Mirror_Frame", new Vector3(1.75f, 1.05f, 1.6f), new Vector3(0.9f, 1.9f, 0.08f), graybox);
            Box(room, "Mirror_Glass", new Vector3(1.75f, 1.05f, 1.555f), new Vector3(0.75f, 1.72f, 0.02f), graybox);
            GameObject rug = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rug.name = "Rug";
            rug.transform.SetParent(room.transform, false);
            rug.transform.localPosition = new Vector3(0f, 0.01f, 0.6f);
            rug.transform.localScale = new Vector3(1.6f, 0.01f, 1.6f);
            rug.GetComponent<MeshRenderer>().sharedMaterial = graybox;
            Object.DestroyImmediate(rug.GetComponent<Collider>());

            var spot = new GameObject("Spot").transform;
            spot.SetParent(root.transform, false);
            spot.localPosition = new Vector3(0f, 0.02f, 0.6f);

            var lampObject = new GameObject("Lamp", typeof(Light));
            lampObject.transform.SetParent(root.transform, false);
            lampObject.transform.localPosition = new Vector3(0.4f, 2.7f, -0.6f);
            Light lamp = lampObject.GetComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 7f;
            lamp.intensity = 2.6f;
            lamp.color = new Color(1f, 0.88f, 0.72f);
            lamp.shadows = LightShadows.Soft;

            var cameraObject = new GameObject("DressingCamera", typeof(Camera));
            cameraObject.transform.SetParent(root.transform, false);
            // A little to the right of the figure, so it stands left of centre and the outfit panel fits on the right.
            cameraObject.transform.localPosition = new Vector3(0.8f, 1.0f, -2.7f);
            cameraObject.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            Camera view = cameraObject.GetComponent<Camera>();
            view.fieldOfView = 42f;
            view.nearClipPlane = 0.1f;
            view.depth = 10f;
            view.enabled = false;

            var component = root.AddComponent<DMDressingRoom>();
            var serialized = new SerializedObject(component);
            serialized.FindProperty("spot").objectReferenceValue = spot;
            serialized.FindProperty("roomCamera").objectReferenceValue = view;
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
            // Overlapping at the edges, so no light gets in through the seams.
            Box(walls, "Floor", new Vector3(centerX, -0.1f, 0f), new Vector3(sizeX + 0.8f, 0.2f, halfZ * 2f + 0.8f), graybox);
            Box(walls, "Ceiling", new Vector3(centerX, roomHeight + 0.1f, 0f), new Vector3(sizeX + 0.8f, 0.2f, halfZ * 2f + 0.8f), graybox);
            Box(walls, "Wall_Back", new Vector3(maxX + 0.1f, roomHeight * 0.5f, 0f), new Vector3(0.2f, roomHeight + 0.4f, halfZ * 2f + 0.4f), graybox);
            Box(walls, "Wall_Front", new Vector3(minX - 0.1f, roomHeight * 0.5f, 0f), new Vector3(0.2f, roomHeight + 0.4f, halfZ * 2f + 0.4f), graybox);
            Box(walls, "Wall_Left", new Vector3(centerX, roomHeight * 0.5f, halfZ + 0.1f), new Vector3(sizeX + 0.4f, roomHeight + 0.4f, 0.2f), graybox);
            Box(walls, "Wall_Right", new Vector3(centerX, roomHeight * 0.5f, -halfZ - 0.1f), new Vector3(sizeX + 0.4f, roomHeight + 0.4f, 0.2f), graybox);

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
