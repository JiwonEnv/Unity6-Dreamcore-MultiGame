using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The quilt over the boards of the request hall, seen on coming in: a patch for every dream that went well, and the
    /// workshop's first sentence above it. This one object is all of it: delete it to do without.
    /// </summary>
    static class WorkshopQuilt
    {
        // The blockout's ground floor, and the hall's face of the wall behind the boards.
        const float Floor = 0.5f;
        const float Wall = 0.9f;
        const float Middle = 2.45f;
        const float Width = 4.2f;
        const string Sentence = "밤이 무서운 이에게, 하늘을 수놓던 손이 작은 인형들을 보냈다.";

        public static void Add(DMPatchworkSettings settings, Material wood)
        {
            float height = Width * settings.rows / settings.columns;
            float middle = Floor + 2.88f;
            var all = new GameObject("Patchwork (자수 벽, 지우면 빠짐)");
            all.transform.position = new Vector3(Middle, middle, Wall);

            var with = new GameObject("With");
            with.transform.SetParent(all.transform, false);
            GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = "Rod";
            Object.DestroyImmediate(rod.GetComponent<Collider>());
            rod.transform.SetParent(with.transform, false);
            rod.transform.SetLocalPositionAndRotation(new Vector3(0f, height * 0.5f + 0.02f, -0.05f), Quaternion.Euler(0f, 0f, 90f));
            rod.transform.localScale = new Vector3(0.05f, Width * 0.5f + 0.12f, 0.05f);
            rod.GetComponent<Renderer>().sharedMaterial = wood;
            GrayboxKit.Sign(with, Sentence, new Vector3(Middle, middle + height * 0.5f + 0.13f, Wall), Vector3.forward, 0.12f);

            GameObject cloth = GameObject.CreatePrimitive(PrimitiveType.Quad);
            cloth.name = "Cloth";
            Object.DestroyImmediate(cloth.GetComponent<Collider>());
            cloth.transform.SetParent(all.transform, false);
            cloth.transform.localPosition = Vector3.back * 0.03f;
            cloth.transform.localScale = new Vector3(Width, height, 1f);
            cloth.GetComponent<Renderer>().sharedMaterial = GrayboxKit.MaterialFor("Quilt", Color.white);
            cloth.isStatic = false;
            var wall = new SerializedObject(cloth.AddComponent<DMPatchworkWall>());
            SerializedProperty parts = wall.FindProperty("with");
            parts.arraySize = 1;
            parts.GetArrayElementAtIndex(0).objectReferenceValue = with;
            wall.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
