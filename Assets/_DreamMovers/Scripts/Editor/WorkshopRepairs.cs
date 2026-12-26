using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// What every repair changes to look at in the workshop, in blocks: the lightning's mess goes, tools and lamps come.
    /// One group for every step (<see cref="DMShowWithLevel"/>); real models go under the same groups later.
    /// </summary>
    static class WorkshopRepairs
    {
        // The blockout's ground floor, the workbench's top and the portal's face.
        const float Floor = 0.5f;
        const float Bench = Floor + 0.9f;
        const float Portal = 9.4f;

        static readonly Color Wood = new Color(0.62f, 0.45f, 0.32f);
        static readonly Color Brass = new Color(0.75f, 0.6f, 0.3f);
        static readonly Color Glow = new Color(1f, 0.86f, 0.5f);

        /// <param name="rubble">The blockout's own heap in front of the hole.</param>
        public static void Add(GameObject rubble)
        {
            var root = new GameObject("Repairs (수리하면 바뀌는 것)");
            Workbench(root, rubble);
            Dispatch(root);
        }

        static void Workbench(GameObject root, GameObject rubble)
        {
            DMFacilityData bench = GameDataBuilder.Workbench();
            GameObject broken = Step(root, "작업장 0단계 (번개 파손)", bench, 0, 0);
            rubble.isStatic = false;
            rubble.transform.SetParent(broken.transform, true);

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
            // Only half shut: enough that nobody falls out.
            Plank(first, 0, 0.2f, 1.5f);
            Plank(first, 1, 0.62f, -2f);

            GameObject second = Step(root, "작업장 2단계부터 (막은 벽과 옷감장)", bench, 2);
            Plank(second, 2, 1.04f, 1f);
            Plank(second, 3, 1.46f, -1.5f);
            Plank(second, 4, 1.86f, 0.5f);
            Part(second, PrimitiveType.Cube, "ClothCabinet", new Vector3(-1.45f, Floor + 0.7f, 10.45f), new Vector3(0.6f, 1.4f, 0.7f), "Wood", Wood, solid: true);
            for (int i = 0; i < 3; i++)
            {
                Part(second, PrimitiveType.Cylinder, $"ClothRoll_{i}", new Vector3(-1.45f, Floor + 1.49f, 10.25f + i * 0.2f), new Vector3(0.18f, 0.28f, 0.18f), $"Thread{i * 2}", threads[i * 2], new Vector3(0f, 0f, 90f));
            }
        }

        /// <summary>One board across the hole in the annex's east wall.</summary>
        static void Plank(GameObject step, int number, float up, float tilt) =>
            Part(step, PrimitiveType.Cube, $"Plank_{number}", new Vector3(-1.12f, Floor + up, 9.1f), new Vector3(0.05f, 0.38f, 2.5f), "Wood", Wood, new Vector3(tilt, 0f, 0f), true);

        static void Dispatch(GameObject root)
        {
            DMFacilityData dispatch = GameDataBuilder.Dispatch();
            GameObject broken = Step(root, "출동 장치 0단계 (번개 파손)", dispatch, 0, 0);
            Part(broken, PrimitiveType.Cube, "LoosePanel", new Vector3(9.2f, Floor + 0.52f, -0.85f), new Vector3(0.05f, 1.1f, 0.7f), "Brass", Brass, new Vector3(0f, 0f, 18f));
            Part(broken, PrimitiveType.Cylinder, "FallenPipe", new Vector3(8.9f, Floor + 0.07f, -4.35f), new Vector3(0.13f, 0.5f, 0.13f), "Iron", new Color(0.2f, 0.2f, 0.26f), new Vector3(90f, 35f, 0f));
            Part(broken, PrimitiveType.Cylinder, "HangingPipe", new Vector3(9.32f, Floor + 2.35f, -3.95f), new Vector3(0.1f, 0.45f, 0.1f), "Iron", new Color(0.2f, 0.2f, 0.26f), new Vector3(28f, 0f, 12f));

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

        /// <summary>A group on the floor that is there from this level on, or only up to another.</summary>
        static GameObject Step(GameObject root, string name, DMFacilityData facility, int from, int? until = null)
        {
            var step = new GameObject(name);
            step.transform.SetParent(root.transform, false);
            step.transform.position = Vector3.up * Floor;
            var settings = new SerializedObject(step.AddComponent<DMShowWithLevel>());
            settings.FindProperty("facility").objectReferenceValue = facility;
            settings.FindProperty("from").intValue = from;
            settings.FindProperty("ends").boolValue = until.HasValue;
            settings.FindProperty("until").intValue = until ?? 0;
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
