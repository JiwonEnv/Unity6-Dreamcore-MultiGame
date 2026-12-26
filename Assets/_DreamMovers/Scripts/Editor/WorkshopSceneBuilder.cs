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
            AddSigns();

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

            PeopleBoard(shelf.GetComponent<Renderer>().sharedMaterial);
            Mirror(shelf.GetComponent<Renderer>().sharedMaterial);
            Notebook(shelf.GetComponent<Renderer>().sharedMaterial);
            Toys(shelf.GetComponent<Renderer>().sharedMaterial);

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

        /// <summary>What is where: over every door the way to it, and at the place itself.</summary>
        static void AddSigns()
        {
            var signs = new GameObject("Signs (임시 안내판)");
            void Sign(string text, float x, float up, float z, Vector3 look, float height = 0.26f) =>
                GrayboxKit.Sign(signs, text, new Vector3(x, Floor + up, z), look, height);
            const float overDoor = 2.8f;
            // Seen from the hall.
            Sign("의뢰 게시판", 2.8f, 2.2f, 0.9f, Vector3.forward);
            Sign("장부", 4.1f, 2.7f, -4.9f, Vector3.back);
            Sign("출동 장치", 4.9f, 3.28f, -2.5f, Vector3.right);
            Sign("창고 · 장비 선반", -2.9f, overDoor, -2.5f, Vector3.left);
            // On from there: store rooms, then the workshop behind them.
            Sign("골동품상 창문", -6.9f, overDoor, -2.5f, Vector3.left);
            Sign("회수품 창고 · 장비 선반", -4.5f, overDoor, 0.9f, Vector3.forward, 0.2f);
            Sign("작업장 · 장비 선반", -4.5f, overDoor, 5.9f, Vector3.forward, 0.22f);
            Sign("작업장", -5.2f, 1.7f, 10.9f, Vector3.forward);
            Sign("장비 선반", -6.9f, 2.2f, 7.9f, Vector3.left, 0.22f);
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
            GrayboxKit.Sign(board, "인원 명단", new Vector3(0.3f, Floor + 2.15f, 0.9f), Vector3.forward, 0.18f);
            WorkshopUIBuilder.AddPeopleTo(board);
        }

        /// <summary>The collection of cosmetics, a standing mirror beside the front door. This one object is all of it: delete it to do without.</summary>
        static void Mirror(Material wood)
        {
            GameObject mirror = Spot("CollectionMirror (장식품 도감, 지우면 빠짐)", new Vector3(-1.7f, Floor, -4.75f), new Vector3(-1.7f, Floor, -3.6f));
            GameObject Part(string name, Vector3 at, Vector3 size)
            {
                GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                part.transform.SetParent(mirror.transform, false);
                part.transform.SetPositionAndRotation(at, Quaternion.identity);
                part.transform.localScale = size;
                part.GetComponent<Renderer>().sharedMaterial = wood;
                return part;
            }
            Part("Frame", new Vector3(-1.7f, Floor + 1.05f, -4.8f), new Vector3(1.1f, 2.1f, 0.1f));
            GameObject glass = Part("Glass", new Vector3(-1.7f, Floor + 1.05f, -4.74f), new Vector3(0.9f, 1.9f, 0.02f));
            glass.GetComponent<Renderer>().sharedMaterial = GrayboxKit.MaterialFor("Glass", new Color(0.62f, 0.76f, 0.88f));
            GrayboxKit.Sign(mirror, "장식품 도감", new Vector3(-1.7f, Floor + 2.4f, -4.9f), Vector3.back, 0.18f);
            WorkshopUIBuilder.AddCollectionTo(mirror);
        }

        /// <summary>The monster notebook, open on a stand against the hall's west wall. This one object is all of it: delete it to do without.</summary>
        static void Notebook(Material wood)
        {
            var at = new Vector3(-2.6f, Floor, 0.05f);
            GameObject stand = Spot("MonsterBook (몬스터 수첩, 지우면 빠짐)", at, at + Vector3.right * 1.1f);
            void Part(string name, Vector3 offset, Vector3 size, Material material, Quaternion turn)
            {
                GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                part.transform.SetParent(stand.transform, false);
                part.transform.SetPositionAndRotation(at + offset, turn);
                part.transform.localScale = size;
                part.GetComponent<Renderer>().sharedMaterial = material;
            }
            // The top leans towards the reader, who stands on its east side.
            Quaternion lean = Quaternion.Euler(0f, 0f, -24f);
            Material paper = GrayboxKit.MaterialFor("Paper", new Color(0.93f, 0.88f, 0.76f));
            Material cover = GrayboxKit.MaterialFor("BookCover", new Color(0.36f, 0.16f, 0.24f));
            Part("Foot", Vector3.up * 0.04f, new Vector3(0.44f, 0.08f, 0.5f), wood, Quaternion.identity);
            Part("Post", Vector3.up * 0.46f, new Vector3(0.12f, 0.8f, 0.12f), wood, Quaternion.identity);
            Part("Desk", Vector3.up * 0.9f, new Vector3(0.46f, 0.04f, 0.72f), wood, lean);
            Part("Cover", Vector3.up * 0.9f + lean * Vector3.up * 0.03f, new Vector3(0.38f, 0.02f, 0.62f), cover, lean);
            Part("PageLeft", Vector3.up * 0.9f + lean * new Vector3(0f, 0.055f, -0.145f), new Vector3(0.34f, 0.03f, 0.27f), paper, lean);
            Part("PageRight", Vector3.up * 0.9f + lean * new Vector3(0f, 0.055f, 0.145f), new Vector3(0.34f, 0.03f, 0.27f), paper, lean);
            GrayboxKit.Sign(stand, "몬스터 수첩", new Vector3(-2.9f, Floor + 1.75f, at.z), Vector3.left, 0.18f);
            WorkshopUIBuilder.AddMonsterBookTo(stand);
        }

        /// <summary>Balls of yarn under the front window and a basket in the far corner. This one object is all of it: delete it to do without.</summary>
        static void Toys(Material wood)
        {
            const float ballSize = 0.24f;
            var toys = new GameObject("Toys (실뭉치와 바구니, 지우면 빠짐)");
            GameObject Part(GameObject parent, string name, Vector3 at, Vector3 size, Material material, float turn = 0f)
            {
                GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                part.transform.SetParent(parent.transform, false);
                part.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
                part.transform.localScale = size;
                part.GetComponent<Renderer>().sharedMaterial = material;
                return part;
            }

            // A low tray that keeps them from rolling off.
            var tray = new GameObject("Tray");
            tray.transform.SetParent(toys.transform, false);
            tray.transform.position = new Vector3(2.4f, Floor, -4.68f);
            Part(tray, "Bottom", new Vector3(0f, 0.2f, 0f), new Vector3(1.3f, 0.4f, 0.34f), wood);
            Part(tray, "Front", new Vector3(0f, 0.43f, 0.15f), new Vector3(1.3f, 0.06f, 0.04f), wood);
            Part(tray, "Back", new Vector3(0f, 0.43f, -0.15f), new Vector3(1.3f, 0.06f, 0.04f), wood);
            var spots = new Transform[4];
            for (int i = 0; i < spots.Length; i++)
            {
                Part(tray, $"Rail_{i}", new Vector3(-0.63f + i * 0.31f, 0.43f, 0f), new Vector3(0.03f, 0.06f, 0.3f), wood);
                spots[i] = new GameObject($"Spot_{i}").transform;
                spots[i].SetParent(tray.transform, false);
                spots[i].localPosition = new Vector3(-0.475f + i * 0.31f, 0.4f + ballSize * 0.5f, 0f);
            }
            var shelf = new SerializedObject(tray.AddComponent<DMToyShelf>());
            shelf.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.ToyPath).GetComponent<DMToy>();
            SerializedProperty places = shelf.FindProperty("spots");
            places.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++)
            {
                places.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            }
            shelf.ApplyModifiedPropertiesWithoutUndo();

            // Eight staves around a floor; what counts is the space between them.
            const float radius = 0.34f;
            const float high = 0.6f;
            var basket = new GameObject("Basket");
            basket.transform.SetParent(toys.transform, false);
            basket.transform.position = new Vector3(4.45f, Floor, 0.42f);
            Material wicker = GrayboxKit.MaterialFor("Wicker", new Color(0.78f, 0.6f, 0.38f));
            Part(basket, "Bottom", new Vector3(0f, 0.03f, 0f), new Vector3(radius * 1.4f, 0.06f, radius * 1.4f), wicker);
            for (int i = 0; i < 8; i++)
            {
                float turn = i * 45f;
                Part(basket, $"Stave_{i}", Quaternion.Euler(0f, turn, 0f) * Vector3.forward * radius + Vector3.up * high * 0.5f, new Vector3(radius * 0.88f, high, 0.04f), wicker, turn);
            }
            var inside = new GameObject("Inside");
            inside.transform.SetParent(basket.transform, false);
            inside.transform.localPosition = Vector3.up * high * 0.4f;
            var space = inside.AddComponent<BoxCollider>();
            space.isTrigger = true;
            space.size = new Vector3(radius * 1.4f, high * 0.6f, radius * 1.4f);
            inside.AddComponent<DMToyBasket>();

            // As wide as the longest thing it says.
            GameObject sign = GrayboxKit.Sign(toys, "가장 멀리 10.0 m\n친구 이름", new Vector3(4.9f, Floor + 1.45f, 0.1f), Vector3.right, 0.14f);
            var said = new SerializedObject(sign.GetComponentInChildren<TextMesh>().gameObject.AddComponent<DMTossSign>());
            said.FindProperty("settings").objectReferenceValue = GameDataBuilder.Toys();
            said.ApplyModifiedPropertiesWithoutUndo();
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
