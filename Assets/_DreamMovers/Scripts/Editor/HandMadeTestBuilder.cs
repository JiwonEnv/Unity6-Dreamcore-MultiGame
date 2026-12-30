using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static DreamMovers.Editor.GrayboxKit;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds a small place by hand, half yard and half rooms without a roof, to try that a dream needs no generator: 40 x 50 m with
    /// a terrace and a ramp. On no quest board; automatic runs go there with -dmdream=HandMadeTest. Needs graphics (the map is a
    /// picture of it). Menu: Dream Movers/Build Hand-Made Test Dream. Batch: -executeMethod DreamMovers.Editor.HandMadeTestBuilder.Build
    /// </summary>
    public static class HandMadeTestBuilder
    {
        const string Name = "HandMadeTest";
        const string Folder = ProjectFolders.Root + "/Scenes/" + Name;
        public const string ScenePath = Folder + "/" + Name + ".unity";
        const string MapPath = ProjectFolders.Root + "/Data/Maps/DMDreamMap_" + Name + ".asset";

        const float WallHeight = 3f;
        const float Terrace = 1f;

        [MenuItem("Dream Movers/Build Hand-Made Test Dream")]
        public static void Build()
        {
            EnsureFolder(Folder);
            Scene scene = DreamSceneKit.NewByHand(out DMGroundByHand ground);
            Begin(Folder);
            BuildPlace(Group(ground.gameObject, "Place"));
            AddRooms(ground);
            AddSpots(ground);
            var map = new GameObject("Map (지도)").AddComponent<DMMapFromPicture>();
            map.transform.position = new Vector3(0f, 0f, 20f);
            map.SetUp(new Vector2(42f, 52f), new[] { new DMMapFromPicture.Floor() }, 6f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            DreamSceneKit.BakeNavMesh(ground);
            DMMapBaker.Bake(map, false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            var asset = AssetDatabase.LoadAssetAtPath<DMDreamMap>(MapPath);
            if (asset == null)
            {
                EnsureFolder(System.IO.Path.GetDirectoryName(MapPath).Replace('\\', '/'));
                asset = ScriptableObject.CreateInstance<DMDreamMap>();
                asset.scene = Name;
                AssetDatabase.CreateAsset(asset, MapPath);
            }
            AssetDatabase.SaveAssets();
            OutGameUIBuilder.OrderBuildScenes();
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        static void BuildPlace(GameObject place)
        {
            var grass = new Color(0.45f, 0.6f, 0.42f);
            var stone = new Color(0.62f, 0.6f, 0.66f);
            Box(place, "Floor", Span(-20f, -0.5f, -5f, 20f, 0f, 45f), "Grass", grass);
            // Around everything, and around the entrance.
            WallAlongX(place, "South", -5f, -20f, 20f, 0f, WallHeight);
            WallAlongX(place, "North", 45f, -20f, 20f, 0f, WallHeight);
            WallAlongZ(place, "West", -20f, -5f, 45f, 0f, WallHeight);
            WallAlongZ(place, "East", 20f, -5f, 45f, 0f, WallHeight);
            WallAlongZ(place, "EntranceWest", -5f, -5f, 5f, 0f, WallHeight);
            WallAlongZ(place, "EntranceEast", 5f, -5f, 5f, 0f, WallHeight);
            WallAlongX(place, "EntranceFront", 5f, -5f, 5f, 0f, WallHeight, new[] { new Opening(-1.5f, 1.5f, 0f, 2.6f) });
            // Two rooms without a roof, then the yard.
            WallAlongZ(place, "Between", 0f, 11f, 22f, 0f, WallHeight, new[] { new Opening(17f, 19f, 0f, 2.6f) });
            WallAlongX(place, "Yard", 22f, -20f, 20f, 0f, WallHeight, new[] { new Opening(-13f, -10f, 0f, 2.6f), new Opening(9f, 12f, 0f, 2.6f) });
            // A terrace, up a ramp.
            Box(place, "Terrace", Span(8f, 0f, 35f, 20f, Terrace, 45f), "Stone", stone);
            const float run = 5f;
            GameObject ramp = Box(place, "Ramp", new Vector3(8f - run * 0.5f, Terrace * 0.5f - 0.1f, 40f), "Stone", stone);
            ramp.transform.localScale = new Vector3(Mathf.Sqrt(run * run + Terrace * Terrace), 0.2f, 4f);
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(Terrace, run) * Mathf.Rad2Deg);
            // Something to lose a monster behind.
            foreach (Vector3 at in new[] { new Vector3(-12f, 0f, 30f), new Vector3(-5f, 0f, 37f), new Vector3(2f, 0f, 28f), new Vector3(-14f, 0f, 40f), new Vector3(-10f, 0f, 14f), new Vector3(10f, 0f, 14f) })
            {
                Box(place, "Pillar", Span(at.x - 0.8f, 0f, at.z - 0.8f, at.x + 0.8f, WallHeight, at.z + 0.8f), "Wood", Wood);
            }
        }

        static void AddRooms(DMGroundByHand ground)
        {
            DreamSceneKit.AddRoom(ground, "EntranceHall", new Vector3(0f, 0f, 0f), new Vector3(10f, 4f, 10f));
            DreamSceneKit.AddRoom(ground, "TeacupParlor", new Vector3(-10f, 0f, 16.5f), new Vector3(20f, 4f, 11f));
            DreamSceneKit.AddRoom(ground, "ClockStudy", new Vector3(10f, 0f, 16.5f), new Vector3(20f, 4f, 11f));
        }

        static void AddSpots(DMGroundByHand ground)
        {
            var things = new[]
            {
                // The two sides of the entrance.
                new Vector3(-17f, 0f, -2f), new Vector3(-10f, 0f, 1f), new Vector3(-14f, 0f, 6f), new Vector3(17f, 0f, -2f), new Vector3(10f, 0f, 1f), new Vector3(14f, 0f, 6f),
                // The rooms.
                new Vector3(-17f, 0f, 13f), new Vector3(-13f, 0f, 19f), new Vector3(-7f, 0f, 12f), new Vector3(-3f, 0f, 14f), new Vector3(-6f, 0f, 19f), new Vector3(-17f, 0f, 18f), new Vector3(-2f, 0f, 20f),
                new Vector3(17f, 0f, 13f), new Vector3(13f, 0f, 19f), new Vector3(7f, 0f, 12f), new Vector3(3f, 0f, 14f), new Vector3(6f, 0f, 19f), new Vector3(17f, 0f, 18f), new Vector3(2f, 0f, 20.5f),
                // The yard and the terrace.
                new Vector3(-17f, 0f, 25f), new Vector3(-8f, 0f, 26f), new Vector3(-17f, 0f, 33f), new Vector3(-8f, 0f, 33f), new Vector3(-17f, 0f, 42f), new Vector3(-9f, 0f, 42f), new Vector3(-1f, 0f, 42f),
                new Vector3(0f, 0f, 33f), new Vector3(6f, 0f, 26f), new Vector3(8f, 0f, 32f), new Vector3(17f, 0f, 25f), new Vector3(17f, 0f, 32f),
                new Vector3(11f, Terrace, 38f), new Vector3(17f, Terrace, 38f), new Vector3(14f, Terrace, 42f), new Vector3(18f, Terrace, 43f)
            };
            foreach (Vector3 at in things)
            {
                DreamSceneKit.AddSpot(ground, DMSpotKind.Item, at);
            }
            // With their back to a wall; the front is ahead.
            DreamSceneKit.AddSpot(ground, DMSpotKind.HideSmall, new Vector3(-19.4f, 0f, 16f), 90f);
            DreamSceneKit.AddSpot(ground, DMSpotKind.HideSmall, new Vector3(19.4f, 0f, 16f), -90f);
            DreamSceneKit.AddSpot(ground, DMSpotKind.HideSmall, new Vector3(-19.4f, 0f, 37f), 90f);
            DreamSceneKit.AddSpot(ground, DMSpotKind.HideSmall, new Vector3(5f, 0f, 44.4f), 180f);
            DreamSceneKit.AddSpot(ground, DMSpotKind.HideLarge, new Vector3(-5f, 0f, 22.5f), 0f);
            DreamSceneKit.AddSpot(ground, DMSpotKind.HideLarge, new Vector3(15f, 0f, 21.4f), 180f);
            DreamSceneKit.AddSpot(ground, DMSpotKind.Guard, new Vector3(-4f, 0f, 29f), 180f);
            foreach (Vector3 at in new[] { new Vector3(13f, Terrace, 40f), new Vector3(-10f, 0f, 38f), new Vector3(-11.5f, 0f, 26f), new Vector3(-8f, 0f, 16f), new Vector3(8f, 0f, 16f), new Vector3(10.5f, 0f, 26f) })
            {
                DreamSceneKit.AddSpot(ground, DMSpotKind.Patrol, at);
            }
        }
    }
}
