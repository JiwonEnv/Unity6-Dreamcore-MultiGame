using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Test scene for the dream workshop (공방) at play scale: a copy of the waiting room scene (network, dolls, HUD and
    /// out-game UI as they are) with the graybox room swapped for a blockout of the workshop on its floating island,
    /// so the size can be checked by walking it as a 1.1 m doll. Meters, Y up, +Z = north, the front door faces south.
    /// Menu: Dream Movers/Build Workshop Blockout (Test). Batch: -executeMethod DreamMovers.Editor.WorkshopBlockoutBuilder.Build
    /// </summary>
    public static class WorkshopStorybookBuilder
    {
        public const string ScenePath = "Assets/_Sandbox/WorkshopStorybook.unity";
        const string AssetFolder = "Assets/_Sandbox/WorkshopStorybook";

        // v5: on the module grid (1 m grid, 2 m walls, every storey 4.0 = wall 3.8 + slab 0.2).
        // Ground floor +0.5, 2F +4.5, 3F owner floor +8.5, attic +12.5 under a steep gable (ridge 19).
        const float F1 = 0.5f;
        const float F2 = 4.5f;
        const float F3 = 8.5f;
        const float F4 = 12.5f;
        const float Ridge = 19f;
        // C plan: every storey 4.0 = wall 3.6 + floor layer 0.4 (joists, beams, boards). From 2F up the timber floors
        // jut 0.5 out over the stone ground floor on the south, west and north (jetty), held by joist ends and brackets.
        const float Slab = 0.4f;
        const float Jetty = 0.5f;
        const float UX0 = X0 - Jetty, UZ0 = Z0 - Jetty, UZ1 = Z1 + Jetty;
        const float WallThickness = 0.2f;
        const float DoorTop = F1 + 2.5f;

        // Main house 12 x 11 on wall centre lines. Front row z -5..1 (6 deep) carries the loot line at z -2.5,
        // back row z 1..6 (5 deep) holds the stair room (east, 8 x 5) and a store room (west, 4 x 5). Inner wall x -3.
        const float X0 = -7f, X1 = 5f, Z0 = -5f, Z1 = 6f;
        const float Mid = 1f;
        const float WestWall = -3f;
        const float LineZ = -2.5f;
        static readonly Vector3 TowerCenter = new Vector3(7.5f, 0f, LineZ);
        const float TowerRadius = 3.5f;
        const float TowerTop = F4;   // storybook: the tower wall stops at the attic floor, a 9 m spool sits on top

        // Module openings: a module of width w starting at a, with an opening of width o centred in it.
        static Opening Module(float a, float w, float o, float bottom, float top) => new Opening(a + (w - o) * 0.5f, a + (w + o) * 0.5f, bottom, top);
        static Opening CarryDoor(float a, float floor) => Module(a, 3f, 2.6f, floor, floor + 2.5f);
        static Opening DollDoor(float a, float floor) => Module(a, 3f, 2f, floor, floor + 2.5f);
        static Opening OwnerDoor(float a, float floor) => Module(a, 2f, 1.5f, floor, floor + 2.5f);
        static Opening Window(float a, float floor) => Module(a, 2f, 1.2f, floor + 0.9f, floor + 2.4f);
        static Opening OrielOpening(float a, float floor) => Module(a, 2f, 1.6f, floor + 0.5f, floor + 2.6f);   // oriel / bay: window seat 0.5
        static Opening FrenchWindow(float a, float floor) => Module(a, 2f, 1.2f, floor, floor + 2.5f);          // full-height, for a Juliet balcony

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Font labelFont;

        [MenuItem("Dream Movers/Build Workshop Storybook Blockout (Test)")]
        public static void Build()
        {
            materials.Clear();
            Scene scene = EditorSceneManager.OpenScene(WaitingRoomSceneBuilder.ScenePath, OpenSceneMode.Single);
            // The waiting room's own 12 x 10 graybox room (a root "Room" with walls) goes; everything else stays.
            foreach (GameObject top in scene.GetRootGameObjects())
            {
                if (top.name == "Room" && top.transform.Find("Wall_North") != null)
                {
                    Object.DestroyImmediate(top);
                }
            }
            labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var root = new GameObject("WorkshopStorybook");
            BuildIsland(root);
            BuildGroundFloor(root);
            BuildAnnex(root);
            BuildJettySupports(root);
            BuildFacadeFeatures(root);
            BuildStorybook(root);
            BuildSecondFloor(root);
            BuildThirdFloor(root);
            BuildAttic(root);
            BuildStairs(root);
            BuildTower(root);
            BuildRoof(root);
            BuildOutside(root);
            BuildScaleFigures(root);
            BuildLights(root);

            // Players start in the request hall, just inside the front door.
            GameObject starts = GameObject.Find("PlayerStarts");
            for (int i = 0; i < starts.transform.childCount; i++)
            {
                starts.transform.GetChild(i).SetPositionAndRotation(new Vector3(-0.5f + i * 1.2f, F1 + 0.05f, -4.2f), Quaternion.identity);
            }
            GameObject wardrobe = GameObject.Find("OutfitWardrobe");
            if (wardrobe != null)
            {
                wardrobe.transform.SetPositionAndRotation(new Vector3(X0 + 0.5f, F2, LineZ), Quaternion.Euler(0f, 90f, 0f));
            }
            GameObject camera = GameObject.Find("Main Camera");
            if (camera != null)
            {
                camera.transform.SetPositionAndRotation(new Vector3(1.5f, 1.6f, -12f), Quaternion.identity);
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        // ---------------------------------------------------------------- island

        static void BuildIsland(GameObject root)
        {
            var island = Group(root, "Island (윗면 44 × 36, 아래 깊이 22)");
            GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            top.name = "Top";
            top.transform.SetParent(island.transform, false);
            top.transform.localPosition = new Vector3(1f, -0.5f, 0f);
            top.transform.localScale = new Vector3(44f, 0.5f, 36f);
            Object.DestroyImmediate(top.GetComponent<Collider>());
            top.AddComponent<MeshCollider>();
            Paint(top, "Grass", new Color(0.62f, 0.68f, 0.52f));
            top.isStatic = true;

            var cone = new GameObject("Underside");
            cone.transform.SetParent(island.transform, false);
            cone.AddComponent<MeshFilter>().sharedMesh = ConeMesh(new Vector3(1f, -1f, 0f), 22f, 18f, -22f);
            cone.AddComponent<MeshRenderer>();
            Paint(cone, "Rock", new Color(0.45f, 0.38f, 0.42f));
            cone.isStatic = true;
        }

        static Mesh ConeMesh(Vector3 center, float rx, float rz, float tipY)
        {
            string path = AssetFolder + "/Island_Underside.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                EnsureFolder(AssetFolder);
                mesh = new Mesh { name = "Island_Underside" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            const int segments = 40;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var tip = new Vector3(center.x, tipY, center.z);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments;
                float a1 = (i + 1) * Mathf.PI * 2f / segments;
                var p0 = new Vector3(center.x + Mathf.Cos(a0) * rx, center.y, center.z + Mathf.Sin(a0) * rz);
                var p1 = new Vector3(center.x + Mathf.Cos(a1) * rx, center.y, center.z + Mathf.Sin(a1) * rz);
                int start = vertices.Count;
                vertices.Add(p0);
                vertices.Add(tip);
                vertices.Add(p1);
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ---------------------------------------------------------------- ground floor

        static readonly Color WallColor = new Color(0.85f, 0.82f, 0.78f);
        static readonly Color Wood = new Color(0.62f, 0.45f, 0.32f);
        static readonly Color MarkColor = new Color(0.9f, 0.8f, 0.45f);

        /// <summary>
        /// The loot line runs straight west along z -2.2: tower arch 3.0 -> request hall -> 2.6 m passage -> storage ->
        /// trade window 2.4 x 2.2 (sill 0.3). Items can go on from storage to the store room and the damaged workshop annex.
        /// </summary>
        static void BuildGroundFloor(GameObject root)
        {
            var floor = Group(root, "1F (+0.5, 층고 4.0)");
            Color stone = new Color(0.78f, 0.72f, 0.64f);
            Box(floor, "Plinth_Floor", Span(X0 - 0.1f, 0f, Z0 - 0.1f, X1 + 0.1f, F1, Z1 + 0.1f), "Plinth", stone);
            float top = F2 - Slab;

            WallAlongX(floor, "Wall_South", Z0, X0 - 0.1f, X1 + 0.1f, F1, top, new[] { CarryDoor(0f, F1), OrielOpening(-6f, F1), Window(3f, F1) });
            WallAlongX(floor, "Wall_North", Z1, X0 - 0.1f, X1 + 0.1f, F1, top, new[] { CarryDoor(-6f, F1) });   // store room -> annex
            WallAlongZ(floor, "Wall_West", X0, Z0, Z1, F1, top, new[] { Module(-4f, 3f, 2.4f, F1 + 0.3f, F1 + 2.5f) }); // trade window
            WallAlongZ(floor, "Wall_East", X1, Z0, Z1, F1, top, new[] { Module(-5f, 5f, 3f, F1, F1 + 3f) });            // tower arch
            WallAlongZ(floor, "Wall_Storage_Hall", WestWall, Z0, Mid, F1, top, new[] { CarryDoor(-4f, F1) });
            WallAlongZ(floor, "Wall_Store_Stair", WestWall, Mid, Z1, F1, top);
            WallAlongX(floor, "Wall_Front_Back", Mid, X0, X1, F1, top, new[] { CarryDoor(-6f, F1), DollDoor(-3f, F1) });

            Box(floor, "RequestBoard (높이 0.5 ~ 1.8)", Span(1.2f, F1 + 0.5f, Mid - 0.25f, 4.4f, F1 + 1.8f, Mid - 0.1f), "Wood", Wood);
            Box(floor, "Counter (1.4 × 0.7, 높이 1.0)", Span(3.4f, F1, -4.9f, 4.8f, F1 + 1f, -4.2f), "Wood", Wood);
            Box(floor, "GatherSpot (4 × 4 바닥 표시)", Span(0.5f, F1, -3.6f, 4.5f, F1 + 0.01f, 0.4f), "Mark", MarkColor, false);
            Box(floor, "TradeWaitSpot (3 × 3 바닥 표시)", Span(X0 + 0.1f, F1, LineZ - 1.5f, X0 + 3.1f, F1 + 0.01f, LineZ + 1.5f), "Mark", MarkColor, false);
            Box(floor, "LootLine (운반 길 바닥 표시, 폭 2.6)", Span(X0, F1, LineZ - 1.3f, X1, F1 + 0.005f, LineZ + 1.3f), "Line", new Color(0.85f, 0.7f, 0.6f), false);
            Box(floor, "LootPlinth (2.4 × 0.9)", Span(-5.6f, F1, -4.9f, -3.2f, F1 + 0.3f, -4f), "Wood", Wood);
            Box(floor, "Shelf_Storage", Span(-6.9f, F1, 0f, -5.4f, F1 + 2.2f, 0.9f), "Wood", Wood);
            Box(floor, "Shelf_Store_1", Span(-6.9f, F1, 1.6f, -6.3f, F1 + 2.2f, 5.9f), "Wood", Wood);
            Box(floor, "Shelf_Store_2", Span(-4.1f, F1, 3.5f, -3.1f, F1 + 2.2f, 5.9f), "Wood", Wood);

            Label(floor, "의뢰 접수 홀 8 × 6", new Vector3(1f, 3.6f, -4.6f));
            Label(floor, "보관실 · 진열 4 × 6", new Vector3(-5f, 3.6f, -4.6f));
            Label(floor, "창고 4 × 5", new Vector3(-5f, 3.6f, 3.5f));
            Label(floor, "계단실 8 × 5", new Vector3(1f, 3.9f, 5.6f));
            Label(floor, "거래 창문 2.4 × 2.2 (창턱 0.3)", new Vector3(X0 - 0.6f, 3.6f, LineZ), 0.5f);
        }

        /// <summary>The workshop, a lean-to on the back (north) wall, half wrecked by the lightning.</summary>
        static void BuildAnnex(GameObject root)
        {
            var annex = Group(root, "Annex 작업장 (뒤 별채, 번개 파손)");
            const float ax0 = -7f, ax1 = -1f, az0 = Z1, az1 = 11f;
            const float h = F2 - Slab - F1;
            Box(annex, "Floor", Span(ax0, 0f, az0, ax1, F1, az1), "Plinth", new Color(0.78f, 0.72f, 0.64f));
            WallAlongZ(annex, "Wall_West", ax0, az0, az1, F1, F1 + h);
            WallAlongZ(annex, "Wall_East", ax1, az0, az1, F1, F1 + h, new[] { new Opening(8f, 10.2f, F1, F1 + 2f) }); // the broken hole
            WallAlongX(annex, "Wall_North", az1, ax0, ax1, F1, F1 + h - 1f);
            GameObject lean = Box(annex, "LeanToRoof", Vector3.zero, "Roof", new Color(0.55f, 0.4f, 0.52f), false);
            lean.transform.localPosition = new Vector3((ax0 + ax1) * 0.5f, F1 + h + 0.1f, (az0 + az1) * 0.5f);
            lean.transform.localScale = new Vector3(ax1 - ax0 + 0.6f, 0.2f, az1 - az0 + 0.6f);
            lean.transform.localRotation = Quaternion.Euler(-11f, 0f, 0f);
            Box(annex, "Workbench", Span(-6.8f, F1, 9.6f, -3.6f, F1 + 0.9f, 10.8f), "Wood", Wood);
            Box(annex, "Rubble (번개 파손)", Span(-3.1f, F1, 7.5f, -1.1f, F1 + 1.2f, 10.8f), "Rock", new Color(0.45f, 0.38f, 0.42f));
            Label(annex, "작업장 (별채) 6 × 5", new Vector3(-4f, F1 + 3f, 8.5f));
        }

        // ---------------------------------------------------------------- upper floors

        /// <summary>A floor slab with the stair well left open (x -0.4..5 of the back row).</summary>
        static void FloorSlab(GameObject group, float y, bool jetty = true)
        {
            Color slab = new Color(0.8f, 0.76f, 0.7f);
            float ox0 = jetty ? UX0 : X0, oz0 = jetty ? UZ0 : Z0, oz1 = jetty ? UZ1 : Z1;
            // The floor layer reaches the outer face of the outer walls (centre line + 0.1), so no notch shows between storeys.
            Box(group, "FloorLayer_Front", Span(ox0 - 0.1f, y - Slab, oz0 - 0.1f, X1 + 0.1f, y, Mid), "Slab", slab);
            Box(group, "FloorLayer_Back_West", Span(ox0 - 0.1f, y - Slab, Mid, -0.4f, y, oz1 + 0.1f), "Slab", slab);
            Box(group, "FloorLayer_Edge_East", Span(X1 - 0.1f, y - Slab, Mid, X1 + 0.1f, y, oz1 + 0.1f), "Slab", slab);
            Box(group, "FloorLayer_Edge_North", Span(-0.4f, y - Slab, Z1 - 0.1f, X1 - 0.1f, y, oz1 + 0.1f), "Slab", slab);
            // Floor band (층 띠): 0.4 high, 0.1 proud of the wall face, all round.
            Box(group, "Band_South", Span(ox0 - 0.2f, y - Slab, oz0 - 0.2f, X1 + 0.2f, y, oz0 - 0.1f), "Wood", Wood, false);
            Box(group, "Band_North", Span(ox0 - 0.2f, y - Slab, oz1 + 0.1f, X1 + 0.2f, y, oz1 + 0.2f), "Wood", Wood, false);
            Box(group, "Band_West", Span(ox0 - 0.2f, y - Slab, oz0 - 0.2f, ox0 - 0.1f, y, oz1 + 0.2f), "Wood", Wood, false);
            Box(group, "Band_East", Span(X1 + 0.1f, y - Slab, oz0 - 0.2f, X1 + 0.2f, y, oz1 + 0.2f), "Wood", Wood, false);
        }

        /// <summary>Under the 2F jetty: joist ends every 1 m and a bracket (까치발) every 2 m on the south, west and north.</summary>
        static void BuildJettySupports(GameObject root)
        {
            var group = Group(root, "Jetty 제티 (내밈 0.5 · 장선 끝 · 까치발)");
            float under = F2 - Slab;
            void Strut(string name, Vector3 a, Vector3 b)
            {
                GameObject strut = Box(group, name, Vector3.zero, "Wood", Wood, false);
                strut.transform.localPosition = (a + b) * 0.5f;
                strut.transform.localRotation = Quaternion.LookRotation(b - a);
                strut.transform.localScale = new Vector3(0.15f, 0.15f, (b - a).magnitude);
            }
            for (float x = UX0 + 0.5f; x < X1; x += 1f)
            {
                Box(group, $"Joist_S_{x}", Span(x - 0.1f, under - 0.2f, UZ0 - 0.1f, x + 0.1f, under, Z0), "Wood", Wood, false);
                if (x > -1f)
                {
                    Box(group, $"Joist_N_{x}", Span(x - 0.1f, under - 0.2f, Z1, x + 0.1f, under, UZ1 + 0.1f), "Wood", Wood, false);
                }
            }
            for (float z = UZ0 + 0.5f; z < UZ1; z += 1f)
            {
                Box(group, $"Joist_W_{z}", Span(UX0 - 0.1f, under - 0.2f, z - 0.1f, X0, under, z + 0.1f), "Wood", Wood, false);
            }
            for (float x = X0 + 1f; x < X1; x += 2f)
            {
                Strut($"Bracket_S_{x}", new Vector3(x, under - 1.2f, Z0 - 0.1f), new Vector3(x, under - 0.2f, UZ0 + 0.05f));
                if (x > -1f)
                {
                    Strut($"Bracket_N_{x}", new Vector3(x, under - 1.2f, Z1 + 0.1f), new Vector3(x, under - 0.2f, UZ1 - 0.05f));
                }
            }
            for (float z = Z0 + 1f; z < Z1; z += 2f)
            {
                if (Mathf.Abs(z - LineZ) < 1.5f)
                {
                    continue; // keep the trade window clear
                }
                Strut($"Bracket_W_{z}", new Vector3(X0 - 0.1f, under - 1.2f, z), new Vector3(UX0 + 0.05f, under - 0.2f, z));
            }
        }

        /// <summary>Outer walls and the two inner walls of one upper floor, with the stair door and the given inner doors.</summary>
        static void FloorWalls(GameObject group, float y0, float y1, Opening[] eastDoors, Opening[] innerZDoors, Opening[] midDoors, Opening[] south, Opening[] west)
        {
            WallAlongX(group, "Wall_South", UZ0, UX0 - 0.1f, X1 + 0.1f, y0, y1, south);
            WallAlongX(group, "Wall_North", UZ1, UX0 - 0.1f, X1 + 0.1f, y0, y1, new[] { Window(-5f, y0), Window(1f, y0) });
            WallAlongZ(group, "Wall_West", UX0, UZ0, UZ1, y0, y1, west);
            WallAlongZ(group, "Wall_East", X1, UZ0, UZ1, y0, y1, eastDoors);
            WallAlongZ(group, "Wall_Inner_Front", WestWall, UZ0, Mid, y0, y1, innerZDoors);
            WallAlongZ(group, "Wall_Inner_Back", WestWall, Mid, UZ1, y0, y1);
            var mid = new List<Opening>(midDoors) { DollDoor(-3f, y0) }; // stair door 2.0
            WallAlongX(group, "Wall_Front_Back", Mid, UX0, X1, y0, y1, mid.ToArray());
        }

        static void BuildSecondFloor(GameObject root)
        {
            var floor = Group(root, "2F (+4.5)");
            FloorSlab(floor, F2);
            FloorWalls(floor, F2, F3 - Slab,
                new[] { DollDoor(-4f, F2) },     // lounge -> tower 2F
                new[] { DollDoor(-4f, F2) },     // lounge -> dressing room
                new[] { DollDoor(-6f, F2) },     // dressing room -> archive
                new[] { DollDoor(-6f, F2), OrielOpening(-1f, F2), FrenchWindow(3f, F2) },  // gallery door, oriel, Juliet balcony
                new[] { Window(-4f, F2), Window(2f, F2) });
            Box(floor, "Lockers", Span(-2.8f, F2, -5.3f, -2.3f, F2 + 1.8f, -3.8f), "Wood", Wood);
            Box(floor, "Sofa", Span(1.5f, F2, -1.2f, 4f, F2 + 0.8f, -0.3f), "Wood", Wood);
            Box(floor, "Archive_Shelves", Span(-6.9f, F2, 1.6f, -6.3f, F2 + 2.2f, 5.9f), "Wood", Wood);
            Label(floor, "인형 휴게실 8 × 6.5", new Vector3(1f, F2 + 2.9f, -2.5f));
            Label(floor, "옷 방 (옷장) 4.5 × 6.5", new Vector3(-5f, F2 + 2.9f, -2.5f));
            Label(floor, "의뢰 기록실 4.5 × 5.5", new Vector3(-5f, F2 + 2.9f, 3.5f));
        }

        static void BuildThirdFloor(GameObject root)
        {
            var floor = Group(root, "3F 주인 층 (+8.5)");
            FloorSlab(floor, F3);
            // Owner rooms are open in the blockout so they can be walked (the game will lock them).
            FloorWalls(floor, F3, F4 - Slab,
                new[] { OwnerDoor(-3f, F3) },    // workroom -> tower 3F
                new[] { OwnerDoor(-3f, F3) },    // workroom -> bedroom
                new[] { OwnerDoor(-6f, F3) },    // bedroom -> study
                new[] { Window(-6f, F3), Window(-1f, F3), OwnerDoor(2f, F3) },        // balcony door from the owner's workroom
                new[] { Window(-4f, F3), OrielOpening(2f, F3) });                     // oriel on the study
            Box(floor, "Owner_Desk", Span(3.8f, F3, -0.8f, 4.8f, F3 + 0.9f, 0.7f), "Wood", Wood);
            Box(floor, "Owner_Workbench", Span(-1.9f, F3, -4.9f, 0.5f, F3 + 0.9f, -4.1f), "Wood", Wood);
            Box(floor, "Owner_Bed", Span(-6.9f, F3, -4.9f, -5f, F3 + 0.6f, -2.8f), "Wood", Wood);
            Label(floor, "주인 작업실 8 × 6.5 (게임에선 잠김)", new Vector3(1f, F3 + 2.9f, -2.5f));
            Label(floor, "주인 침실 4.5 × 6.5 (게임에선 잠김)", new Vector3(-5f, F3 + 2.9f, -2.5f));
            Label(floor, "주인 서재 4.5 × 5.5 (게임에선 잠김)", new Vector3(-5f, F3 + 2.9f, 3.5f));
        }

        /// <summary>The attic under the steep gable: knee walls 1.5 high on the long sides, end walls 3 high.</summary>
        static void BuildAttic(GameObject root)
        {
            var attic = Group(root, "Attic 다락 (+12.5)");
            FloorSlab(attic, F4);
            WallAlongZ(attic, "Knee_West", UX0 + 1f, UZ0, UZ1, F4, F4 + 1.5f);
            WallAlongZ(attic, "Knee_East", X1 - 1f, UZ0, UZ1, F4, F4 + 1.5f);
            WallAlongX(attic, "End_South", UZ0, UX0 + 1f, X1 - 1f, F4, F4 + 3f);
            WallAlongX(attic, "End_North", UZ1, UX0 + 1f, X1 - 1f, F4, F4 + 3f);
            Box(attic, "Old_Trunks", Span(-5.6f, F4, -4.6f, -3.6f, F4 + 0.8f, -3.4f), "Wood", Wood);
            Label(attic, "다락 창고 (천장 최고 6.5)", new Vector3(-1f, F4 + 3.2f, -2f));
        }

        // ---------------------------------------------------------------- facade features (each built in a local frame: +z = outward)

        static GameObject Frame(GameObject parent, string name, Vector3 origin, Vector3 outward)
        {
            GameObject frame = Group(parent, name);
            frame.transform.localPosition = origin;
            frame.transform.localRotation = Quaternion.LookRotation(outward);
            return frame;
        }

        static void StrutBox(GameObject parent, string name, Vector3 a, Vector3 b, float thickness = 0.15f)
        {
            GameObject strut = Box(parent, name, Vector3.zero, "Wood", Wood, false);
            strut.transform.localPosition = (a + b) * 0.5f;
            strut.transform.localRotation = Quaternion.LookRotation(b - a);
            strut.transform.localScale = new Vector3(thickness, thickness, (b - a).magnitude);
        }

        /// <summary>Oriel window: a 2.0 x 0.8 timber box on the wall with a 0.5 seat, held by brackets, no ground contact.</summary>
        static void Oriel(GameObject parent, string name, Vector3 origin, Vector3 outward)
        {
            var o = Frame(parent, name, origin, outward);
            const float w = 2f, d = 0.8f, seat = 0.5f, top = 2.8f;
            Box(o, "Seat", Span(-w / 2, seat - 0.15f, 0f, w / 2, seat, d), "Wood", Wood);
            Box(o, "Side_L", Span(-w / 2, seat, 0f, -w / 2 + 0.1f, top, d), "Wall", WallColor);
            Box(o, "Side_R", Span(w / 2 - 0.1f, seat, 0f, w / 2, top, d), "Wall", WallColor);
            Box(o, "Front_Low", Span(-w / 2, seat, d - 0.1f, w / 2, seat + 0.4f, d), "Wall", WallColor);
            Box(o, "Front_Top", Span(-w / 2, top - 0.4f, d - 0.1f, w / 2, top, d), "Wall", WallColor);
            Box(o, "Roof", Span(-w / 2 - 0.1f, top, -0.05f, w / 2 + 0.1f, top + 0.2f, d + 0.15f), "Roof", new Color(0.55f, 0.4f, 0.52f), false);
            StrutBox(o, "Bracket_L", new Vector3(-0.6f, seat - 1.2f, 0.05f), new Vector3(-0.6f, seat - 0.15f, d - 0.1f));
            StrutBox(o, "Bracket_R", new Vector3(0.6f, seat - 1.2f, 0.05f), new Vector3(0.6f, seat - 0.15f, d - 0.1f));
        }

        /// <summary>Bay window: like an oriel but standing on the ground (stone base up to the seat).</summary>
        static void Bay(GameObject parent, string name, Vector3 groundOrigin, Vector3 outward, float floorY)
        {
            var b = Frame(parent, name, groundOrigin, outward);
            const float w = 1.8f, d = 0.8f;
            float seat = floorY + 0.5f, top = floorY + 2.9f;
            Box(b, "Base (돌)", Span(-w / 2, 0f, 0f, w / 2, seat, d), "Plinth", new Color(0.78f, 0.72f, 0.64f));
            Box(b, "Side_L", Span(-w / 2, seat, 0f, -w / 2 + 0.1f, top, d), "Wall", WallColor);
            Box(b, "Side_R", Span(w / 2 - 0.1f, seat, 0f, w / 2, top, d), "Wall", WallColor);
            Box(b, "Front_Top", Span(-w / 2, top - 0.4f, d - 0.1f, w / 2, top, d), "Wall", WallColor);
            Box(b, "Roof", Span(-w / 2 - 0.1f, top, -0.05f, w / 2 + 0.1f, top + 0.2f, d + 0.15f), "Roof", new Color(0.55f, 0.4f, 0.52f), false);
        }

        /// <summary>Balcony: a walkable 1.2 deep floor with a 1.0 railing and brackets.</summary>
        static void Balcony(GameObject parent, string name, Vector3 origin, Vector3 outward, float w)
        {
            var b = Frame(parent, name, origin, outward);
            const float d = 1.2f;
            Box(b, "Floor", Span(-w / 2, -0.2f, 0f, w / 2, 0f, d), "Wood", Wood);
            Box(b, "Rail_Front", Span(-w / 2, 0f, d - 0.08f, w / 2, 1f, d), "Wood", Wood);
            Box(b, "Rail_L", Span(-w / 2, 0f, 0f, -w / 2 + 0.08f, 1f, d), "Wood", Wood);
            Box(b, "Rail_R", Span(w / 2 - 0.08f, 0f, 0f, w / 2, 1f, d), "Wood", Wood);
            foreach (float x in new[] { -w / 2 + 0.3f, 0f, w / 2 - 0.3f })
            {
                StrutBox(b, $"Bracket_{x}", new Vector3(x, -1.3f, 0.05f), new Vector3(x, -0.2f, d - 0.1f));
            }
        }

        /// <summary>Juliet balcony: a 0.3 deep ledge and railing in front of a full-height window.</summary>
        static void Juliet(GameObject parent, string name, Vector3 origin, Vector3 outward)
        {
            var j = Frame(parent, name, origin, outward);
            const float w = 1.6f;
            Box(j, "Ledge", Span(-w / 2, -0.12f, 0f, w / 2, 0f, 0.3f), "Wood", Wood);
            Box(j, "Rail", Span(-w / 2, 0f, 0.24f, w / 2, 1f, 0.3f), "Wood", Wood);
            StrutBox(j, "Bracket_L", new Vector3(-0.6f, -0.6f, 0.05f), new Vector3(-0.6f, -0.12f, 0.25f), 0.1f);
            StrutBox(j, "Bracket_R", new Vector3(0.6f, -0.6f, 0.05f), new Vector3(0.6f, -0.12f, 0.25f), 0.1f);
        }

        static void BuildFacadeFeatures(GameObject root)
        {
            var group = Group(root, "Facade 외관 요소 (오리엘 · 베이 · 발코니 · 쥘리엣)");
            var south = new Vector3(0f, 0f, -1f);
            var west = new Vector3(-1f, 0f, 0f);
            float upperSouth = UZ0 - 0.1f, upperWest = UX0 - 0.1f;
            Bay(group, "BayWindow_1F_보관실", new Vector3(-5f, 0f, Z0 - 0.1f), south, F1);
            Oriel(group, "Oriel_2F_휴게실", new Vector3(0f, F2, upperSouth), south);
            Juliet(group, "Juliet_2F_휴게실", new Vector3(4f, F2, upperSouth), south);
            Balcony(group, "Balcony_3F_주인작업실", new Vector3(3f, F3, upperSouth), south, 3f);
            Oriel(group, "Oriel_3F_서재", new Vector3(upperWest, F3, 3f), west);
            Label(group, "베이 창", new Vector3(-5f, F1 + 3.4f, Z0 - 1.4f), 0.5f);
            Label(group, "오리엘 창", new Vector3(0f, F2 + 3.4f, UZ0 - 1.4f), 0.5f);
            Label(group, "쥘리엣 발코니", new Vector3(4f, F2 + 3f, UZ0 - 1.2f), 0.5f);
            Label(group, "발코니", new Vector3(3f, F3 + 1.6f, UZ0 - 1.8f), 0.5f);
            Label(group, "오리엘 창", new Vector3(UX0 - 1.4f, F3 + 3.4f, 3f), 0.5f);
            Label(group, "제티 · 까치발", new Vector3(-2.5f, F2 - 1.2f, UZ0 - 1.2f), 0.5f);
        }

        // ---------------------------------------------------------------- storybook additions (GPT art-direction sheet, sized to our modules)

        const float DeckDepth = 2.5f;          // south deck z -7.5 .. -5 (covers the 0.5 jetty + a 2 m walk)
        const float DeckWest = 2f;             // west deck x -9 .. -7
        static readonly Color Thread = new Color(0.62f, 0.5f, 0.85f);
        static readonly Color Brass = new Color(0.8f, 0.65f, 0.3f);
        static readonly Color Awning = new Color(0.86f, 0.62f, 0.78f);

        static void Rail(GameObject parent, string name, float x0, float z0, float x1, float z1, float y)
        {
            Box(parent, name, Span(Mathf.Min(x0, x1) - 0.05f, y, Mathf.Min(z0, z1) - 0.05f, Mathf.Max(x0, x1) + 0.05f, y + 1f, Mathf.Max(z0, z1) + 0.05f), "Wood", Wood);
        }

        static void BuildStorybook(GameObject root)
        {
            var g = Group(root, "Storybook 스토리북 요소 (데크 · 바깥 계단 · 갤러리 · 차양 · 깃발)");
            float dz = Z0 - DeckDepth, dx = X0 - DeckWest;

            // 1F wraparound deck at floor level (+0.5): south and west, rails with gaps for the ramp and the trade window.
            Box(g, "Deck_South (2.5 깊이)", Span(X0, 0f, dz, X1, F1, Z0), "Wood", Wood);
            Box(g, "Deck_West (2 폭)", Span(dx, 0f, dz, X0, F1, Z1), "Wood", Wood);
            Rail(g, "Rail_South_W", dx, dz, 0f, dz, F1);
            Rail(g, "Rail_South_E", 3f, dz, X1, dz, F1);
            Rail(g, "Rail_East_End", X1, dz, X1, Z0, F1);
            Rail(g, "Rail_West_S", dx, dz, dx, -4f, F1);
            Rail(g, "Rail_West_N", dx, -1f, dx, Z1, F1);
            Rail(g, "Rail_North_End", dx, Z1, X0, Z1, F1);
            Label(g, "둘레 데크 (남 2.5 · 서 2, 높이 0.5)", new Vector3(3.8f, F1 + 1.6f, dz + 0.5f), 0.45f);

            // Outside stair: straight flight, 2 wide, from the ground up to a 2F gallery (23 steps of 0.196 x 0.3).
            const int steps = 23;
            const float tread = 0.3f;
            float sx1 = X0 - 1.5f, sx0 = sx1 - steps * tread;   // -8.5 .. -15.4
            float sz0 = dz, sz1 = dz + 2f;
            var stair = Group(g, "OutsideStair (폭 2, 23칸)");
            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * F2 / steps;
                Box(stair, $"Step_{i}", Span(sx0 + i * tread, h - 0.2f, sz0, sx0 + (i + 1) * tread, h, sz1), "Wood", Wood);
            }
            Box(stair, "Landing", Span(sx1, F2 - 0.2f, sz0, UX0, F2, sz1), "Wood", Wood);
            foreach (float z in new[] { sz0, sz1 })
            {
                GameObject r = Box(stair, $"Rail_{z}", Vector3.zero, "Wood", Wood, false);
                Vector3 a = new Vector3(sx0, 1f, z), b = new Vector3(sx1, F2 + 1f, z);
                r.transform.localPosition = (a + b) * 0.5f;
                r.transform.localRotation = Quaternion.LookRotation(b - a);
                r.transform.localScale = new Vector3(0.1f, 0.1f, (b - a).magnitude);
            }
            Box(stair, "Post_Under", Span(sx1 - 0.1f, 0f, sz0, sx1 + 0.1f, F2 - 0.2f, sz0 + 0.2f), "Wood", Wood);
            Box(stair, "Post_Under_2", Span(sx1 - 0.1f, 0f, sz1 - 0.2f, sx1 + 0.1f, F2 - 0.2f, sz1), "Wood", Wood);
            Label(g, "바깥 계단 (폭 2, 23칸)", new Vector3((sx0 + sx1) * 0.5f, 3.2f, sz0 - 0.4f), 0.5f);

            // 2F gallery: open walkway on posts along the south, reached from the outside stair and the dressing-room door.
            const float gx1 = -2f;
            Box(g, "Gallery_2F (2 깊이)", Span(UX0, F2 - 0.2f, sz0, gx1, F2, UZ0 - 0.1f), "Wood", Wood);
            Rail(g, "Gallery_Rail_S", sx1, sz0, gx1, sz0, F2);
            Rail(g, "Gallery_Rail_E", gx1, sz0, gx1, UZ0 - 0.1f, F2);
            Rail(g, "Landing_Rail_N", sx1, sz1, UX0, sz1, F2);
            foreach (float x in new[] { UX0 + 0.1f, -3.6f, gx1 - 0.1f })
            {
                Box(g, $"Gallery_Post_{x}", Span(x - 0.1f, F1, sz0 + 0.05f, x + 0.1f, F2 - 0.2f, sz0 + 0.25f), "Wood", Wood);
            }
            Label(g, "2층 갤러리 (옷 방 문 2.0)", new Vector3(-4.8f, F2 + 1.8f, sz0 - 0.3f), 0.45f);

            // Awnings (차양) over the front door and the trade window.
            GameObject front = Box(g, "Awning_FrontDoor (3.4 × 1.6)", Vector3.zero, "Awning", Awning, false);
            front.transform.localPosition = new Vector3(1.5f, F1 + 3.05f, Z0 - 0.75f);
            front.transform.localScale = new Vector3(3.4f, 0.1f, 1.6f);
            front.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            GameObject trade = Box(g, "Awning_TradeWindow (3.4 × 1.6)", Vector3.zero, "Awning", Awning, false);
            trade.transform.localPosition = new Vector3(X0 - 0.75f, F1 + 3.05f, LineZ);
            trade.transform.localScale = new Vector3(1.6f, 0.1f, 3.4f);
            trade.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            Label(g, "차양", new Vector3(1.5f, F1 + 3.7f, Z0 - 1.8f), 0.45f);

            // Lanterns by the door and on the gallery, a hanging banner sign at the deck's front-west corner.
            foreach (var p in new[] { new Vector3(-0.3f, F1 + 2.1f, Z0 - 0.2f), new Vector3(3.3f, F1 + 2.1f, Z0 - 0.2f), new Vector3(sx1, F2 + 1.4f, sz0), new Vector3(gx1, F2 + 1.4f, sz0) })
            {
                Box(g, "Lantern", Span(p.x - 0.15f, p.y, p.z - 0.15f, p.x + 0.15f, p.y + 0.4f, p.z + 0.15f), "Brass", Brass, false);
            }
            Box(g, "Banner_Pole (높이 5)", Span(dx - 0.1f, 0f, dz - 1.1f, dx + 0.1f, 5f, dz - 0.9f), "Wood", Wood, false);
            Box(g, "Banner_Arm", Span(dx - 0.1f, 4.8f, dz - 1.05f, dx + 1.3f, 4.95f, dz - 0.95f), "Wood", Wood, false);
            Box(g, "Banner (1 × 2.2)", Span(dx + 0.2f, 2.5f, dz - 1.02f, dx + 1.2f, 4.7f, dz - 0.98f), "Awning", Thread, false);
            Label(g, "깃발 간판", new Vector3(dx + 0.7f, 5.5f, dz - 1f), 0.45f);
        }

        /// <summary>Spool top on the tower: 7.8 flanges, a 5.6 thread drum, 9 m in all, with giant scissors leaning on it.</summary>
        static void BuildSpoolTop(GameObject roof)
        {
            var spool = Group(roof, "SpoolTower 실패 탑 (Ø7, 높이 9: +12.5 ~ 21.5)");
            Color woodLight = new Color(0.8f, 0.62f, 0.42f);
            Disc(spool, "Flange_Bottom", TowerTop + 0.3f, 0.3f, 7.8f, woodLight);
            Disc(spool, "Thread", TowerTop + 4.5f, 3.9f, 5.6f, Thread);
            Disc(spool, "Flange_Top", TowerTop + 8.7f, 0.3f, 7.8f, woodLight);
            Disc(spool, "Knob", TowerTop + 9.5f, 0.5f, 2f, woodLight);
            Label(spool, "실패 탑 (Ø7, 9 m)", new Vector3(TowerCenter.x, TowerTop + 10.8f, TowerCenter.z - 4f), 0.5f);

            var scissors = Group(roof, "Scissors 가위 장식 (길이 8)");
            scissors.transform.localPosition = new Vector3(TowerCenter.x - 4.2f, TowerTop + 6f, TowerCenter.z - 3f);
            scissors.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            foreach (float a in new[] { -20f, 20f })
            {
                var blade = Group(scissors, $"Blade_{a}");
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                Box(blade, "Blade", Span(-0.18f, 0f, -0.06f, 0.18f, 5f, 0.06f), "Brass", Brass, false);
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Handle";
                ring.transform.SetParent(blade.transform, false);
                ring.transform.localPosition = new Vector3(0f, -2.2f, 0f);
                ring.transform.localScale = new Vector3(1.3f, 0.06f, 1.3f);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Object.DestroyImmediate(ring.GetComponent<Collider>());
                Paint(ring, "Brass", Brass);
            }
            Label(roof, "가위 장식", new Vector3(TowerCenter.x - 5.5f, TowerTop + 12f, TowerCenter.z - 3.5f), 0.5f);
        }

        static void Disc(GameObject parent, string name, float centerY, float halfHeight, float diameter, Color color)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = name;
            c.transform.SetParent(parent.transform, false);
            c.transform.localPosition = new Vector3(TowerCenter.x, centerY, TowerCenter.z);
            c.transform.localScale = new Vector3(diameter, halfHeight, diameter);
            Object.DestroyImmediate(c.GetComponent<Collider>());
            Paint(c, name == "Thread" ? "Thread" : "Wood", color);
            c.isStatic = true;
        }

        // ---------------------------------------------------------------- stairs

        /// <summary>
        /// The same U stair on every floor, for players only (loot stays on the ground floor): 2.0 m flights, 10 steps
        /// of 0.2 x 0.3 each, 20 a storey. Flight A runs east along the south half from a 2.6 m pad at the stair door, the
        /// landing is at the east end, flight B runs back west along the north half and arrives on the next floor.
        /// Steps are thin so the flights above leave head room.
        /// </summary>
        static void BuildStairs(GameObject root)
        {
            var stairs = Group(root, "Stairs (폭 2.0)");
            UStair(stairs, "1F-2F", F1, F2 - F1);
            UStair(stairs, "2F-3F", F2, F3 - F2);
            UStair(stairs, "3F-Attic", F3, F4 - F3);
        }

        static void UStair(GameObject parent, string name, float y0, float height)
        {
            var group = Group(parent, $"{name} (턱 {height / 20f:0.00})");
            Color step = new Color(0.7f, 0.55f, 0.42f);
            const int n = 10;
            const float tread = 0.3f;
            const float xStart = -0.4f;           // a 2.5 m pad (x -2.9..-0.4) lies inside the stair door
            const float aZ0 = 1.1f, aZ1 = 3.1f;   // flight A, 2.0 wide
            const float bZ0 = 3.3f, bZ1 = 5.3f;   // flight B, 2.0 wide
            float rise = height / (2 * n);
            float landing = y0 + rise * n;
            for (int i = 0; i < n; i++)
            {
                float x = xStart + i * tread;
                float t = y0 + rise * (i + 1);
                Box(group, $"A_{i}", Span(x, Mathf.Max(y0, t - 0.3f), aZ0, x + tread, t, aZ1), "Wood", step);
            }
            float xEnd = xStart + n * tread;
            Box(group, "Landing (2.3 × 4.8)", Span(xEnd, landing - 0.3f, aZ0, X1 - 0.1f, landing, Z1 - 0.1f), "Wood", step);
            Box(group, "MiddleWall", Span(xStart, y0, aZ1, xEnd, landing + 1f, bZ0), "Wall", WallColor);
            for (int j = 0; j < n; j++)
            {
                float x = xEnd - (j + 1) * tread;
                float t = landing + rise * (j + 1);
                Box(group, $"B_{j}", Span(x, t - 0.3f, bZ0, x + tread, t, bZ1), "Wood", step);
            }
        }

        // ---------------------------------------------------------------- tower

        static void BuildTower(GameObject root)
        {
            var tower = Group(root, "Tower (지름 7, 1층 = 출동실)");
            GameObject floor = Cylinder(tower, "Floor", new Vector3(TowerCenter.x, F1 * 0.5f, TowerCenter.z), F1 * 0.5f, "Plinth", new Color(0.78f, 0.72f, 0.64f), true);

            // Wall ring in 24 pieces; the pieces inside the house are left out (the arches in the house wall lead in).
            const int pieces = 24;
            float chord = 2f * TowerRadius * Mathf.Sin(Mathf.PI / pieces) + 0.05f;
            Color plaster = new Color(0.86f, 0.68f, 0.7f);
            for (int i = 0; i < pieces; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / pieces;
                var p = new Vector3(TowerCenter.x + Mathf.Cos(a) * TowerRadius, 0f, TowerCenter.z + Mathf.Sin(a) * TowerRadius);
                if (p.x < X1 + 0.1f)
                {
                    continue;
                }
                GameObject piece = Box(tower, $"Wall_{i}", Vector3.zero, "Tower", plaster);
                piece.transform.localPosition = new Vector3(p.x, (F1 + TowerTop) * 0.5f, p.z);
                piece.transform.localScale = new Vector3(chord, TowerTop - F1, 0.3f);
                piece.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }

            Color brass = new Color(0.75f, 0.6f, 0.3f);
            float back = TowerCenter.x + TowerRadius - 0.4f;
            Box(tower, "DispatchMachine (1 × 3, 높이 2.4)", Span(back - 1f, F1, LineZ - 1.5f, back, F1 + 2.4f, LineZ + 1.5f), "Brass", brass);
            Box(tower, "Portal (2.6 × 2.6)", Span(back - 1.2f, F1 + 0.1f, LineZ - 1.3f, back - 1f, F1 + 2.7f, LineZ + 1.3f), "Portal", new Color(0.8f, 0.55f, 0.95f));
            Box(tower, "UnloadSpot (3 × 3 바닥 표시)", Span(back - 4.3f, F1, LineZ - 1.5f, back - 1.3f, F1 + 0.01f, LineZ + 1.5f), "Mark", MarkColor, false);
            Label(tower, "출동실 (탑 1층, 지름 7)", new Vector3(TowerCenter.x, 4f, LineZ));

            var upper = Group(root, "Tower upper (탑 2 · 3층)");
            Cylinder(upper, "Floor_2F", new Vector3(TowerCenter.x, F2 - 0.1f, TowerCenter.z), 0.1f, "Slab", new Color(0.8f, 0.76f, 0.7f), true);
            Cylinder(upper, "Floor_3F", new Vector3(TowerCenter.x, F3 - 0.1f, TowerCenter.z), 0.1f, "Slab", new Color(0.8f, 0.76f, 0.7f), true);
            Cylinder(upper, "Floor_4F", new Vector3(TowerCenter.x, F4 - 0.1f, TowerCenter.z), 0.1f, "Slab", new Color(0.8f, 0.76f, 0.7f), false);
            Label(upper, "탑 2층 (휴게실에서, 용도 미정)", new Vector3(TowerCenter.x + 0.5f, F2 + 2.5f, LineZ), 0.45f);
            Label(upper, "탑 3층 (주인 작업실에서, 용도 미정)", new Vector3(TowerCenter.x + 0.5f, F3 + 2.5f, LineZ), 0.45f);
        }

        static GameObject Cylinder(GameObject parent, string name, Vector3 center, float halfHeight, string material, Color color, bool collider)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = name;
            c.transform.SetParent(parent.transform, false);
            c.transform.localPosition = center;
            c.transform.localScale = new Vector3(TowerRadius * 2f, halfHeight, TowerRadius * 2f);
            Object.DestroyImmediate(c.GetComponent<Collider>());
            if (collider)
            {
                c.AddComponent<MeshCollider>();
            }
            Paint(c, material, color);
            c.isStatic = true;
            return c;
        }

        // ---------------------------------------------------------------- roof (no colliders; hide it to look inside)

        static void BuildRoof(GameObject root)
        {
            var roof = Group(root, "Roof (끄면 안이 보임)");
            Color tile = new Color(0.55f, 0.4f, 0.52f);
            // Gable facing the front: the ridge runs north-south over x -1.
            float half = (X1 - UX0) * 0.5f + 0.6f;
            float cx = (UX0 + X1) * 0.5f;
            float rise = Ridge - F4;
            float slope = Mathf.Sqrt(half * half + rise * rise);
            float angle = Mathf.Atan2(rise, half) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject plane = Box(roof, side < 0 ? "Roof_West" : "Roof_East", Vector3.zero, "Roof", tile, false);
                plane.transform.localPosition = new Vector3(cx + side * half * 0.5f, F4 + rise * 0.5f, (UZ0 + UZ1) * 0.5f);
                plane.transform.localScale = new Vector3(slope, 0.2f, UZ1 - UZ0 + 1f);
                plane.transform.localRotation = Quaternion.Euler(0f, 0f, -side * angle);
            }
            // Gable ends as stepped boxes (front and back).
            for (int k = 0; k < 6; k++)
            {
                float y = F4 + k * rise / 6f;
                float w = (X1 - UX0) * (1f - k / 6f);
                foreach (float z in new[] { UZ0, UZ1 })
                {
                    Box(roof, $"Gable_{z}_{k}", Span(cx - w * 0.5f, y, z - 0.1f, cx + w * 0.5f, y + rise / 6f, z + 0.1f), "Wall", WallColor, false);
                }
            }
            Box(roof, "Dormer_Front", Span(cx - 1.2f, F4 + 1.5f, UZ0 - 0.8f, cx + 1.2f, F4 + 3.6f, UZ0 + 0.3f), "Wall", WallColor, false);
            Color tileD = new Color(0.55f, 0.4f, 0.52f);
            foreach (float z in new[] { -2.5f, 3f })
            {
                Box(roof, $"Dormer_West_{z}", Span(UX0 + 0.8f, F4 + 1.2f, z - 1f, UX0 + 3.5f, F4 + 3.4f, z + 1f), "Wall", WallColor, false);
                Box(roof, $"Dormer_West_{z}_Roof", Span(UX0 + 0.6f, F4 + 3.4f, z - 1.2f, UX0 + 3.6f, F4 + 3.6f, z + 1.2f), "Roof", tileD, false);
            }
            Box(roof, "Dormer_East_3", Span(X1 - 3.5f, F4 + 1.2f, 2f, X1 - 0.8f, F4 + 3.4f, 4f), "Wall", WallColor, false);
            Box(roof, "Dormer_East_3_Roof", Span(X1 - 3.6f, F4 + 3.4f, 1.8f, X1 - 0.6f, F4 + 3.6f, 4.2f), "Roof", tileD, false);
            Label(roof, "도머 (지붕창)", new Vector3(UX0 - 0.5f, F4 + 4.3f, -2.5f), 0.5f);
            Box(roof, "Chimney", Span(-5.8f, F4, 3f, -4.8f, Ridge + 1.5f, 4f), "Rock", new Color(0.6f, 0.5f, 0.45f), false);

            Box(roof, "Chimney_2", Span(2.5f, F4, -1f, 3.5f, Ridge + 0.5f, 0f), "Rock", new Color(0.6f, 0.5f, 0.45f), false);
            BuildSpoolTop(roof);
        }

        // ---------------------------------------------------------------- outside

        static void BuildOutside(GameObject root)
        {
            var outside = Group(root, "Outside (선착장 · 꿈 마차)");
            Color stone = new Color(0.78f, 0.72f, 0.64f);
            GameObject ramp = Box(outside, "FrontRamp (폭 3, 길이 3)", Vector3.zero, "Plinth", stone);
            float run = 3f;
            float len = Mathf.Sqrt(run * run + F1 * F1);
            ramp.transform.localPosition = new Vector3(1.5f, F1 * 0.5f - 0.1f, Z0 - DeckDepth - run * 0.5f);
            ramp.transform.localScale = new Vector3(3f, 0.2f, len);
            ramp.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(F1, run) * Mathf.Rad2Deg, 0f, 0f);
            Box(outside, "TradeShelf (깊이 0.5)", Span(X0 - 0.5f, F1 + 0.25f, LineZ - 1.2f, X0, F1 + 0.3f, LineZ + 1.2f), "Wood", Wood, false);
            Box(outside, "Dock (2.4 × 7, 섬 밖으로)", Span(-28f, -0.2f, LineZ - 1.2f, -20.5f, 0f, LineZ + 1.2f), "Wood", Wood);
            Box(outside, "DreamCarriage (2.2 × 4.5 × 3.2)", Span(-30.4f, 0.4f, LineZ - 2.25f, -28.2f, 3.6f, LineZ + 2.25f), "Carriage", new Color(0.78f, 0.7f, 0.85f));
            Box(outside, "PracticeYard (6 × 6 바닥 표시)", Span(8f, 0f, 3f, 14f, 0.02f, 9f), "Mark", MarkColor, false);
            Label(outside, "연습 마당 6 × 6", new Vector3(11f, 2f, 6f));
            Label(outside, "선착장 · 꿈 마차", new Vector3(-25f, 4.5f, LineZ));

            GameObject fog = GameObject.CreatePrimitive(PrimitiveType.Plane);
            fog.name = "FogSea (-30)";
            fog.transform.SetParent(outside.transform, false);
            fog.transform.localPosition = new Vector3(0f, -30f, 0f);
            fog.transform.localScale = new Vector3(60f, 1f, 60f);
            Object.DestroyImmediate(fog.GetComponent<Collider>());
            Paint(fog, "Fog", new Color(0.88f, 0.84f, 0.92f));
        }

        // ---------------------------------------------------------------- lights (the sun does not reach inside)

        static void BuildLights(GameObject root)
        {
            var lights = Group(root, "InteriorLights");
            var points = new List<(string name, Vector3 position, float range)>
            {
                ("Dispatch", new Vector3(TowerCenter.x, 4f, LineZ), 8f),
                ("Annex", new Vector3(-4f, 3.5f, 8.5f), 7f),
                ("Tower2F", new Vector3(TowerCenter.x, F2 + 2.8f, LineZ), 6f),
                ("Tower3F", new Vector3(TowerCenter.x, F3 + 2.8f, LineZ), 6f),
                ("Attic", new Vector3(-1f, F4 + 3.5f, 0.5f), 10f),
            };
            foreach (var (level, y) in new[] { ("1F", F1 + 3.3f), ("2F", F2 + 2.9f), ("3F", F3 + 2.9f) })
            {
                points.Add(($"{level}_Front_East", new Vector3(1f, y, -2f), 8f));
                points.Add(($"{level}_Front_West", new Vector3(-5f, y, -2f), 7f));
                points.Add(($"{level}_Back_West", new Vector3(-5f, y, 3.5f), 7f));
                points.Add(($"{level}_Stair", new Vector3(1f, y, 3.5f), 7f));
            }
            foreach (var p in points)
            {
                var go = new GameObject($"Light_{p.name}", typeof(Light));
                go.transform.SetParent(lights.transform, false);
                go.transform.localPosition = p.position;
                Light light = go.GetComponent<Light>();
                light.type = LightType.Point;
                light.range = p.range;
                light.intensity = 6f;
                light.color = new Color(1f, 0.9f, 0.78f);
                light.shadows = LightShadows.None;
            }
        }

        // ---------------------------------------------------------------- scale figures (no colliders)

        static void BuildScaleFigures(GameObject root)
        {
            var figures = Group(root, "ScaleFigures (인형 1.1 · 주인 1.6 · 거래인 2.4 · 옷장)");
            Figure(figures, "Doll_1.1", new Vector3(-1f, F1, -4.4f), 1.1f, 0.28f, new Color(0.95f, 0.6f, 0.7f));
            Figure(figures, "Owner_1.6", new Vector3(1f, F3, -2.5f), 1.6f, 0.25f, new Color(0.65f, 0.55f, 0.85f));
            Figure(figures, "Trader_2.4", new Vector3(X0 - 1.2f, 0f, LineZ), 2.4f, 0.3f, new Color(0.55f, 0.45f, 0.7f));
            Figure(figures, "Owner_Front_1.6", new Vector3(-1.5f, 0f, Z0 - 3.5f), 1.6f, 0.25f, new Color(0.65f, 0.55f, 0.85f));
            Box(figures, "Loot_Wardrobe (1.3 × 0.6 × 2.0)", Span(TowerCenter.x - 0.3f, F1, LineZ - 0.65f, TowerCenter.x + 0.3f, F1 + 2f, LineZ + 0.65f), "Loot", new Color(0.5f, 0.35f, 0.25f), false);
        }

        static void Figure(GameObject parent, string name, Vector3 feet, float height, float radius, Color color)
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = name;
            capsule.transform.SetParent(parent.transform, false);
            capsule.transform.localPosition = feet + Vector3.up * height * 0.5f;
            capsule.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            Object.DestroyImmediate(capsule.GetComponent<Collider>());
            Paint(capsule, name, color);
        }

        // ---------------------------------------------------------------- helpers

        struct Opening
        {
            public float From, To, Bottom, Top;
            public Opening(float from, float to, float bottom, float top) { From = from; To = to; Bottom = bottom; Top = top; }
        }

        /// <summary>A wall running along X at a fixed z, split around its openings (spans on X).</summary>
        static void WallAlongX(GameObject parent, string name, float z, float x0, float x1, float y0, float y1, Opening[] openings = null)
        {
            Wall(parent, name, x0, x1, y0, y1, openings, (a, b, c, d) => Span(a, c, z - WallThickness * 0.5f, b, d, z + WallThickness * 0.5f));
        }

        /// <summary>A wall running along Z at a fixed x, split around its openings (spans on Z).</summary>
        static void WallAlongZ(GameObject parent, string name, float x, float z0, float z1, float y0, float y1, Opening[] openings = null)
        {
            Wall(parent, name, z0, z1, y0, y1, openings, (a, b, c, d) => Span(x - WallThickness * 0.5f, c, a, x + WallThickness * 0.5f, d, b));
        }

        static void Wall(GameObject parent, string name, float from, float to, float y0, float y1, Opening[] openings, System.Func<float, float, float, float, Bounds> make)
        {
            var cuts = new List<Opening>(openings ?? new Opening[0]);
            cuts.Sort((a, b) => a.From.CompareTo(b.From));
            float cursor = from;
            int n = 0;
            foreach (Opening o in cuts)
            {
                if (o.From > cursor)
                {
                    Box(parent, $"{name}_{n++}", make(cursor, o.From, y0, y1), "Wall", new Color(0.85f, 0.82f, 0.78f));
                }
                if (o.Bottom > y0)
                {
                    Box(parent, $"{name}_{n++}_Below", make(o.From, o.To, y0, o.Bottom), "Wall", new Color(0.85f, 0.82f, 0.78f));
                }
                if (o.Top < y1)
                {
                    Box(parent, $"{name}_{n++}_Above", make(o.From, o.To, o.Top, y1), "Wall", new Color(0.85f, 0.82f, 0.78f));
                }
                cursor = o.To;
            }
            if (to > cursor)
            {
                Box(parent, $"{name}_{n}", make(cursor, to, y0, y1), "Wall", new Color(0.85f, 0.82f, 0.78f));
            }
        }

        static Bounds Span(float x0, float y0, float z0, float x1, float y1, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)));
            return b;
        }

        static GameObject Group(GameObject parent, string name)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent.transform, false);
            return group;
        }

        static GameObject Box(GameObject parent, string name, Bounds bounds, string material, Color color, bool collider = true)
        {
            GameObject box = Box(parent, name, Vector3.zero, material, color, collider);
            box.transform.localPosition = bounds.center;
            box.transform.localScale = bounds.size;
            return box;
        }

        static GameObject Box(GameObject parent, string name, Vector3 center, string material, Color color, bool collider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent.transform, false);
            box.transform.localPosition = center;
            if (!collider)
            {
                Object.DestroyImmediate(box.GetComponent<Collider>());
            }
            Paint(box, material, color);
            box.isStatic = true;
            return box;
        }

        static void Paint(GameObject target, string name, Color color)
        {
            target.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(name, color);
        }

        static Material MaterialFor(string name, Color color)
        {
            string key = name.Split(' ')[0].Replace('.', '_');
            if (materials.TryGetValue(key, out Material cached))
            {
                return cached;
            }
            string folder = AssetFolder + "/Materials";
            EnsureFolder(folder);
            string path = $"{folder}/M_{key}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            materials[key] = material;
            return material;
        }

        static void Label(GameObject parent, string text, Vector3 position, float size = 0.6f)
        {
            var label = new GameObject($"Label · {text}");
            label.transform.SetParent(parent.transform, false);
            label.transform.localPosition = position;
            var mesh = label.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = labelFont;
            mesh.fontSize = 64;
            mesh.characterSize = size * 0.1f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = new Color(0.35f, 0.1f, 0.25f);
            label.GetComponent<MeshRenderer>().sharedMaterial = labelFont.material;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // ---------------------------------------------------------------- captures for review (batch only)

        /// <summary>Renders review shots of the built scene. Batch: -executeMethod DreamMovers.Editor.WorkshopBlockoutBuilder.Capture -captureDir &lt;folder&gt;</summary>
        public static void Capture()
        {
            string dir = "TestEvidence/WorkshopStorybook";
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-captureDir")
                {
                    dir = args[i + 1];
                }
            }
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject roof = GameObject.Find("Roof (끄면 안이 보임)");
            GameObject f2 = GameObject.Find("2F (+4.5)");
            GameObject f3 = GameObject.Find("3F 주인 층 (+8.5)");
            GameObject attic = GameObject.Find("Attic 다락 (+12.5)");
            GameObject stairs = GameObject.Find("Stairs (폭 2.0)");
            GameObject towerUp = GameObject.Find("Tower upper (탑 2 · 3층)");

            Shot(dir, "00_front_left", new Vector3(-28f, 14f, -40f), new Vector3(0f, 10f, 0f), 45f);
            Shot(dir, "01_exterior", new Vector3(36f, 18f, -44f), new Vector3(1f, 10f, 1f), 42f);
            Shot(dir, "08_jetty_close", new Vector3(X0 - 5f, F2 - 1.5f, Z0 - 6f), new Vector3(X0 + 1f, F2 - 0.3f, Z0), 50f);
            Shot(dir, "09_facade_south", new Vector3(4f, 7f, -24f), new Vector3(-1f, 7f, -5f), 50f);
            Shot(dir, "10_facade_west", new Vector3(-24f, 9f, 6f), new Vector3(-7f, 8f, 0f), 50f);
            Shot(dir, "11_stair_gallery", new Vector3(-22f, 7f, -20f), new Vector3(-6f, 4f, -5f), 50f);
            Shot(dir, "E1_front_elev", new Vector3(1f, 13f, -80f), new Vector3(1f, 13f, 0f), 0f, 16f);
            Shot(dir, "E2_west_elev", new Vector3(-80f, 13f, 1f), new Vector3(0f, 13f, 1f), 0f, 16f);
            Shot(dir, "01b_front", new Vector3(1f, 12f, -62f), new Vector3(1f, 12f, 0f), 32f);
            roof.SetActive(false);
            Shot(dir, "02_cutaway_persp", new Vector3(20f, 30f, -30f), new Vector3(0f, 6f, 0f), 46f);
            attic.SetActive(false);
            Shot(dir, "07_third_floor_top", new Vector3(1f, 50f, -0.01f), new Vector3(1f, 0f, 0f), 0f, 11f);
            f3.SetActive(false);
            Shot(dir, "06_second_floor_top", new Vector3(1f, 50f, -0.01f), new Vector3(1f, 0f, 0f), 0f, 11f);
            f2.SetActive(false);
            towerUp.SetActive(false);
            stairs.SetActive(false);
            Shot(dir, "03_ground_floor_top", new Vector3(1f, 50f, -0.01f), new Vector3(1f, 0f, 0f), 0f, 11f);
            stairs.SetActive(true);
            Shot(dir, "04_doll_eye_hall", new Vector3(4.2f, F1 + 0.9f, -4.6f), new Vector3(-1.5f, F1 + 1.5f, 1f), 75f);
            Shot(dir, "05_doll_eye_loot_line", new Vector3(8.5f, F1 + 0.9f, LineZ), new Vector3(-7f, F1 + 0.9f, LineZ), 70f);
            f2.SetActive(true);
            f3.SetActive(true);
            attic.SetActive(true);
            towerUp.SetActive(true);
            roof.SetActive(true);
            Debug.Log($"[DreamMovers] workshop captures in {dir}");
        }

        static void Shot(string dir, string name, Vector3 from, Vector3 at, float fov, float ortho = 0f)
        {
            var go = new GameObject("CaptureCamera");
            var cam = go.AddComponent<Camera>();
            go.transform.position = from;
            go.transform.LookAt(at);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.82f, 0.78f, 0.88f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            if (ortho > 0f)
            {
                cam.orthographic = true;
                cam.orthographicSize = ortho;
            }
            else
            {
                cam.fieldOfView = fov;
            }
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
