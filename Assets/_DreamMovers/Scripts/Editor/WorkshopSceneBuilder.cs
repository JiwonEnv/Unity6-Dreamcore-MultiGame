using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds Assets/_DreamMovers/Scenes/Workshop.unity, the place between dreams: the workshop blockout
    /// (<see cref="WorkshopBlockoutBuilder"/>) with something to use at each spot. Menu: Dream Movers/Build Workshop Scene.
    /// Batch: -executeMethod DreamMovers.Editor.WorkshopSceneBuilder.Build
    /// </summary>
    public static class WorkshopSceneBuilder
    {
        public const string ScenePath = ProjectFolders.Root + "/Scenes/Workshop.unity";

        // Spots in the blockout (its ground floor is at 0.5).
        const float Floor = 0.5f;

        [MenuItem("Dream Movers/Build Workshop Scene")]
        public static void Build()
        {
            GameplayPrefabBuilder.Build();
            Scene scene = WorkshopBlockoutBuilder.Assemble();
            GameObject trader = Find("Trader_2.4");
            GameObject carriage = Find("DreamCarriage (2.2 × 4.5 × 3.2)");
            // The other size figures were for checking the blockout.
            Transform figures = trader.transform.parent;
            trader.transform.SetParent(figures.parent, true);
            Object.DestroyImmediate(figures.gameObject);

            // Room sizes are for the blockout; here the signs name what can be used.
            foreach (TextMesh label in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Label · ")))
            {
                Object.DestroyImmediate(label.gameObject);
            }
            var signs = new GameObject("Signs (임시 안내판)");
            WorkshopBlockoutBuilder.Label(signs, "의뢰 게시판", new Vector3(2.8f, Floor + 2.9f, 0.7f), 0.4f);
            WorkshopBlockoutBuilder.Label(signs, "작업장", new Vector3(-5.2f, Floor + 2.4f, 9.5f), 0.4f);
            WorkshopBlockoutBuilder.Label(signs, "회수품 창고", new Vector3(-5.2f, Floor + 2.6f, 1.2f), 0.4f);

            var stations = new GameObject("Stations");
            Station(stations, "Merchant (거래 창문)", DMStationKind.Merchant, new Vector3(-7f, Floor, -2.5f), new Vector3(-6f, Floor, -2.5f));
            Station(stations, "QuestBoard (의뢰 게시판)", DMStationKind.QuestBoard, new Vector3(2.8f, Floor, 0.8f), new Vector3(2.8f, Floor, -0.2f));
            Station(stations, "Ledger (장부와 납부함)", DMStationKind.Ledger, new Vector3(4.1f, Floor, -4.5f), new Vector3(4.1f, Floor, -3.4f));
            Station(stations, "Workbench (작업장 수리)", DMStationKind.Facility, new Vector3(-5.2f, Floor, 10f), new Vector3(-5.2f, Floor, 8.9f), GameDataBuilder.Workbench());
            Station(stations, "Dispatch (출동 장치 수리)", DMStationKind.Facility, new Vector3(9.6f, Floor, -2.5f), new Vector3(8.2f, Floor, -2.5f), GameDataBuilder.Dispatch());

            // On the annex's west wall, beside the workbench that opens the better things on it.
            GameObject shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelf.name = "EquipmentShelf (장비 선반)";
            shelf.transform.position = new Vector3(-6.7f, Floor + 0.9f, 7.9f);
            shelf.transform.localScale = new Vector3(0.4f, 1.8f, 2f);
            shelf.GetComponent<Renderer>().sharedMaterial = GameObject.Find("Shelf_Storage").GetComponent<Renderer>().sharedMaterial;
            Station(stations, "Equipment (장비 선반)", DMStationKind.Equipment, new Vector3(-6.5f, Floor, 7.9f), new Vector3(-5.6f, Floor, 7.9f));
            WorkshopBlockoutBuilder.Label(signs, "장비 선반", new Vector3(-6.4f, Floor + 2.2f, 7.9f), 0.3f);

            PeopleBoard(shelf.GetComponent<Renderer>().sharedMaterial);

            // Between the store room's shelves; everything brought home piles up here.
            var storage = new GameObject("Storage (회수품 더미)");
            storage.transform.position = new Vector3(-5.2f, Floor, 3.9f);
            storage.AddComponent<DMStorageDisplay>();

            var presence = new GameObject("MerchantPresence").AddComponent<DMShowWithMerchant>();
            var serialized = new SerializedObject(presence);
            SerializedProperty shown = serialized.FindProperty("objects");
            shown.arraySize = 2;
            shown.GetArrayElementAtIndex(0).objectReferenceValue = trader;
            shown.GetArrayElementAtIndex(1).objectReferenceValue = carriage;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            WorkshopUIBuilder.AddTo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            OutGameUIBuilder.OrderBuildScenes();
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        static GameObject Find(string name) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == name).gameObject;

        /// <summary>The people in the room, left of the quest board. This one object is all of it: delete it to do without.</summary>
        static void PeopleBoard(Material wood)
        {
            GameObject board = Spot("PeopleBoard (인원 명단, 지우면 빠짐)", new Vector3(0.3f, Floor, 0.8f), new Vector3(0.3f, Floor, -0.2f));
            GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.name = "Board";
            plank.transform.SetParent(board.transform, false);
            plank.transform.position = new Vector3(0.3f, Floor + 1.15f, 0.82f);
            plank.transform.localScale = new Vector3(1f, 1.3f, 0.1f);
            plank.GetComponent<Renderer>().sharedMaterial = wood;
            WorkshopBlockoutBuilder.Label(board, "인원 명단", Vector3.zero, 0.3f);
            // The board faces the hall, so its children are placed in the world.
            board.GetComponentInChildren<TextMesh>().transform.SetPositionAndRotation(new Vector3(0.3f, Floor + 2.1f, 0.7f), Quaternion.identity);
            WorkshopUIBuilder.AddPeopleTo(board);
        }

        static void Station(GameObject parent, string name, DMStationKind kind, Vector3 position, Vector3 front, DMFacilityData facility = null)
        {
            GameObject station = Spot(name, position, front);
            station.transform.SetParent(parent.transform, true);
            var settings = new SerializedObject(station.AddComponent<DMWorkshopStation>());
            settings.FindProperty("kind").enumValueIndex = (int)kind;
            settings.FindProperty("facility").objectReferenceValue = facility;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Something to use, and where a doll stands to use it.</summary>
        static GameObject Spot(string name, Vector3 position, Vector3 front)
        {
            var station = new GameObject(name);
            station.transform.SetPositionAndRotation(position, Quaternion.LookRotation(front - position));
            var stand = new GameObject("Front").transform;
            stand.SetParent(station.transform, false);
            stand.position = front;
            var interactable = new SerializedObject(station.AddComponent<DMInteractable>());
            interactable.FindProperty("front").objectReferenceValue = stand;
            interactable.ApplyModifiedPropertiesWithoutUndo();
            return station;
        }
    }
}
