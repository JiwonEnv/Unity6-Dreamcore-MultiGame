using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>Balls of yarn under the front window and a basket in the far corner. This one object is all of it: delete it to do without.</summary>
    static class WorkshopToys
    {
        // The blockout's ground floor.
        const float Floor = 0.5f;

        public static void Add(Material wood)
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
    }
}
