using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// What every level of a facility adds to look at in the workshop, in blocks. It starts small and bare; tools, lamps and
    /// wheels come with the levels.
    /// One group for every step (<see cref="DMShowWithLevel"/>); real models go under the same groups later.
    /// </summary>
    static class WorkshopGrowth
    {
        // The blockout's ground floor, the workbench's top and the portal's face.
        const float Floor = 0.5f;
        const float Bench = Floor + 0.9f;
        const float Portal = 9.4f;

        static readonly Color Wood = new Color(0.62f, 0.45f, 0.32f);
        static readonly Color Brass = new Color(0.75f, 0.6f, 0.3f);
        static readonly Color Glow = new Color(1f, 0.86f, 0.5f);

        public static void Add()
        {
            var root = new GameObject("Growth (갖추면 생기는 것)");
            Workbench(root);
            Dispatch(root);
        }

        static void Workbench(GameObject root)
        {
            DMFacilityData bench = GameDataBuilder.Workbench();
            GameObject first = Step(root, "작업장 1단계부터 (바느질 도구)", bench, 1);
            var threads = new[] { new Color(0.86f, 0.3f, 0.32f), new Color(0.95f, 0.78f, 0.35f), new Color(0.4f, 0.58f, 0.86f), new Color(0.46f, 0.72f, 0.48f), new Color(0.72f, 0.52f, 0.82f) };
            for (int i = 0; i < threads.Length; i++)
            {
                Part(first, PrimitiveType.Cylinder, $"Spool_{i}", new Vector3(-6.6f + i * 0.2f, Bench + 0.1f, 10.55f), new Vector3(0.13f, 0.1f, 0.13f), $"Thread{i}", threads[i]);
            }
            Part(first, PrimitiveType.Cube, "SewingMachine_Base", new Vector3(-4.35f, Bench + 0.05f, 10.25f), new Vector3(0.62f, 0.1f, 0.3f), "Iron", new Color(0.2f, 0.2f, 0.26f));
            Part(first, PrimitiveType.Cube, "SewingMachine_Post", new Vector3(-4.12f, Bench + 0.25f, 10.25f), new Vector3(0.14f, 0.32f, 0.18f), "Iron", new Color(0.2f, 0.2f, 0.26f));
            Part(first, PrimitiveType.Cube, "SewingMachine_Arm", new Vector3(-4.34f, Bench + 0.38f, 10.25f), new Vector3(0.56f, 0.12f, 0.16f), "Iron", new Color(0.2f, 0.2f, 0.26f));
            Part(first, PrimitiveType.Cylinder, "SewingMachine_Wheel", new Vector3(-4.02f, Bench + 0.36f, 10.25f), new Vector3(0.22f, 0.02f, 0.22f), "Brass", Brass, new Vector3(0f, 0f, 90f));

            GameObject second = Step(root, "작업장 2단계부터 (옷감장)", bench, 2);
            Part(second, PrimitiveType.Cube, "ClothCabinet", new Vector3(-1.45f, Floor + 0.7f, 10.45f), new Vector3(0.6f, 1.4f, 0.7f), "Wood", Wood, solid: true);
            for (int i = 0; i < 3; i++)
            {
                Part(second, PrimitiveType.Cylinder, $"ClothRoll_{i}", new Vector3(-1.45f, Floor + 1.49f, 10.25f + i * 0.2f), new Vector3(0.18f, 0.28f, 0.18f), $"Thread{i * 2}", threads[i * 2], new Vector3(0f, 0f, 90f));
            }
        }

        static void Dispatch(GameObject root)
        {
            DMFacilityData dispatch = GameDataBuilder.Dispatch();
            GameObject first = Step(root, "출동 장치 1단계부터 (문틀과 등)", dispatch, 1);
            foreach (float z in new[] { -3.92f, -1.08f })
            {
                Part(first, PrimitiveType.Cube, "Post", new Vector3(Portal - 0.05f, Floor + 1.42f, z), new Vector3(0.24f, 2.84f, 0.2f), "Brass", Brass, solid: true);
            }
            Part(first, PrimitiveType.Cube, "Lintel", new Vector3(Portal - 0.05f, Floor + 2.92f, -2.5f), new Vector3(0.24f, 0.2f, 3.04f), "Brass", Brass);
            for (int i = 0; i < 3; i++)
            {
                Part(first, PrimitiveType.Sphere, $"Lamp_{i}", new Vector3(Portal - 0.05f, Floor + 3.12f, -3.5f + i), Vector3.one * 0.2f, "Lamp", Glow);
            }

            GameObject second = Step(root, "출동 장치 2단계부터 (도는 톱니와 안테나)", dispatch, 2);
            Gear(second, "BigGear", new Vector3(Portal - 0.1f, Floor + 1.95f, -4.42f), 0.38f, 24f);
            Gear(second, "SmallGear", new Vector3(Portal - 0.1f, Floor + 1.38f, -4.5f), 0.2f, -45.6f);
            Part(second, PrimitiveType.Cylinder, "Antenna", new Vector3(10.1f, Floor + 2.95f, -1.6f), new Vector3(0.06f, 0.55f, 0.06f), "Iron", new Color(0.2f, 0.2f, 0.26f));
            Part(second, PrimitiveType.Sphere, "AntennaLamp", new Vector3(10.1f, Floor + 3.55f, -1.6f), Vector3.one * 0.22f, "Portal", new Color(0.8f, 0.55f, 0.95f));
        }

        /// <summary>A wheel on the portal's face, seen from the hall.</summary>
        static void Gear(GameObject step, string name, Vector3 at, float radius, float degreesPerSecond)
        {
            var gear = new GameObject(name);
            gear.transform.SetParent(step.transform, true);
            gear.transform.position = at;
            Part(gear, PrimitiveType.Cylinder, "Wheel", at, new Vector3(radius * 1.7f, 0.04f, radius * 1.7f), "Brass", Brass, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 4; i++)
            {
                Part(gear, PrimitiveType.Cube, $"Teeth_{i}", at, new Vector3(0.07f, radius * 0.36f, radius * 2.1f), "Brass", Brass, new Vector3(i * 45f, 0f, 0f));
            }
            var turning = new SerializedObject(gear.AddComponent<DMTurning>());
            turning.FindProperty("degreesPerSecond").vector3Value = new Vector3(degreesPerSecond, 0f, 0f);
            turning.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A group on the floor that is there from this level on.</summary>
        static GameObject Step(GameObject root, string name, DMFacilityData facility, int from)
        {
            var step = new GameObject(name);
            step.transform.SetParent(root.transform, false);
            step.transform.position = Vector3.up * Floor;
            var settings = new SerializedObject(step.AddComponent<DMShowWithLevel>());
            settings.FindProperty("facility").objectReferenceValue = facility;
            settings.FindProperty("from").intValue = from;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return step;
        }

        static void Part(GameObject parent, PrimitiveType type, string name, Vector3 at, Vector3 size, string material, Color color, Vector3 turn = default, bool solid = false)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent.transform, true);
            part.transform.SetPositionAndRotation(at, Quaternion.Euler(turn));
            part.transform.localScale = size;
            if (!solid)
            {
                Object.DestroyImmediate(part.GetComponent<Collider>());
            }
            GrayboxKit.Paint(part, material, color);
        }
    }
}
