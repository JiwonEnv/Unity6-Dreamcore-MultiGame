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
    /// What every dream's scene has, whatever its ground is: light, the entrance with the music box, the round, the screens. Menu:
    /// Dream Movers/New Dream Map Scene makes a new one with an empty floor, to build a place on by hand.
    /// </summary>
    public static class DreamSceneKit
    {
        /// <summary>The entrance: a square around the ground's own spot (m).</summary>
        public const float EntranceSize = 10f;

        [MenuItem("Dream Movers/New Dream Map Scene (새 꿈 맵)")]
        static void NewScene()
        {
            string path = EditorUtility.SaveFilePanelInProject("새 꿈 맵", "NewDream", "unity", "씬 이름이 꿈의 맵(DMDreamMap)에 적는 이름이 돼요.", ProjectFolders.Root + "/Scenes");
            if (string.IsNullOrEmpty(path) || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            Scene scene = NewByHand(out DMGroundByHand ground);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(ground.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.5f, 15f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            floor.GetComponent<Renderer>().sharedMaterial = ProcGenSceneBuilder.GrayboxMaterial();
            EditorSceneManager.SaveScene(scene, path);
        }

        /// <summary>A new scene with everything but the place itself. Not saved yet.</summary>
        public static Scene NewByHand(out DMGroundByHand ground)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddLight();
            ground = new GameObject("Ground (꿈의 바닥)").AddComponent<DMGroundByHand>();
            var surface = ground.GetComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            AddRest(ground);
            return scene;
        }

        public static void AddLight()
        {
            var sun = new GameObject("Sun", typeof(Light));
            var light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
        }

        /// <summary>The entrance around the ground's own spot, the round, the network and the screens.</summary>
        public static void AddRest(DMDreamGround ground)
        {
            Transform[] starts = AddEntrance(ground);
            // Used only when this scene is played directly (editor, tests); a room coming from the waiting room keeps its own.
            WaitingRoomSceneBuilder.AddNetwork();
            AddRound(ground, starts);

            var ui = new GameObject("UI");
            ui.AddComponent<DMHud>();
            HudUIBuilder.AddTo();
            // Pause menu, loading screen and pop-ups in play (and the menus when this scene is played directly).
            OutGameUIBuilder.AddTo();

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.7f, -3.5f), Quaternion.identity);
            cameraObject.AddComponent<DMViewCamera>();
        }

        /// <summary>Its way in is ahead (+Z). Returns where the players start.</summary>
        static Transform[] AddEntrance(DMDreamGround ground)
        {
            // Everyone looks at the door, wherever they stand.
            var door = new Vector3(0f, 0.05f, EntranceSize * 0.5f);
            var starts = new GameObject("PlayerStarts");
            float[] sides = { -1.8f, -0.6f, 0.6f, 1.8f };
            var startPoints = new Transform[sides.Length];
            for (int i = 0; i < sides.Length; ++i)
            {
                var start = new GameObject($"PlayerStart_{i}");
                start.transform.SetParent(starts.transform, false);
                start.transform.position = new Vector3(sides[i], 0.05f, 1.5f);
                start.transform.rotation = Quaternion.LookRotation(door - start.transform.position);
                startPoints[i] = start.transform;
            }

            // The music box bed, behind the starts (UE map: -250, 0, 100 cm, a 3 x 3 x 2 m box).
            var zone = new GameObject("ExtractionZone");
            zone.transform.position = new Vector3(0f, 1f, -2.5f);
            zone.AddComponent<DMExtractionZone>();

            // The way out once the tasks are done: the same spot here, but its own object, so either can move or change.
            var escape = new GameObject("EscapePoint");
            escape.transform.position = zone.transform.position;
            var escapeSettings = new SerializedObject(escape.AddComponent<DMEscapePoint>());
            escapeSettings.FindProperty("settings").objectReferenceValue = GameDataBuilder.Escape();
            escapeSettings.ApplyModifiedPropertiesWithoutUndo();

            // The entrance is safe (GDD 6.2). Under the ground, whose navmesh only reads its own children.
            var safe = new GameObject("SafeZone", typeof(NavMeshModifierVolume), typeof(DMSafeZone));
            safe.transform.SetParent(ground.transform, false);
            var safeVolume = safe.GetComponent<NavMeshModifierVolume>();
            safeVolume.center = new Vector3(0f, 1.5f, 0f);
            safeVolume.size = new Vector3(EntranceSize, 4f, EntranceSize);
            safeVolume.area = NavMesh.GetAreaFromName(DMSafeZone.AreaName);
            return startPoints;
        }

        static void AddRound(DMDreamGround ground, Transform[] startPoints)
        {
            var mode = new GameObject("GameMode").AddComponent<DMGameMode>();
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
            modeSettings.FindProperty("objectiveSet.clean.weight").intValue = 1;
            modeSettings.FindProperty("ground").objectReferenceValue = ground;
            modeSettings.FindProperty("settings").objectReferenceValue = GameDataBuilder.Round();
            modeSettings.FindProperty("valuableSet").objectReferenceValue = GameDataBuilder.ChapterOne();
            SerializedProperty startList = modeSettings.FindProperty("playerStarts");
            startList.arraySize = startPoints.Length;
            for (int i = 0; i < startPoints.Length; ++i)
            {
                startList.GetArrayElementAtIndex(i).objectReferenceValue = startPoints[i];
            }
            modeSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Under the ground, on the floor.</summary>
        public static void AddSpot(DMGroundByHand ground, DMSpotKind kind, Vector3 at, float yaw = 0f)
        {
            var spot = new GameObject($"Spot_{kind}").AddComponent<DMSpotMarker>();
            spot.SetUp(kind);
            spot.transform.SetParent(ground.transform, false);
            spot.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        }

        public static void AddRoom(DMGroundByHand ground, string key, Vector3 floorMiddle, Vector3 size)
        {
            var area = new GameObject($"Room_{key}").AddComponent<DMRoomArea>();
            area.SetUp(key, size);
            area.transform.SetParent(ground.transform, false);
            area.transform.localPosition = floorMiddle;
        }

        /// <summary>Bakes where monsters can walk and keeps it beside the scene, which must be saved already.</summary>
        public static void BakeNavMesh(DMGroundByHand ground)
        {
            string scene = ground.gameObject.scene.path;
            string path = $"{System.IO.Path.GetDirectoryName(scene).Replace('\\', '/')}/{System.IO.Path.GetFileNameWithoutExtension(scene)}_NavMesh.asset";
            var surface = ground.GetComponent<NavMeshSurface>();
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            EditorUtility.SetDirty(surface);
        }
    }
}
