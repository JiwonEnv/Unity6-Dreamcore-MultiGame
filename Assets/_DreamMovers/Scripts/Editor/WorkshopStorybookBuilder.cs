using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static DreamMovers.Editor.GrayboxKit;
using static DreamMovers.Editor.WorkshopHouse;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The storybook version of the workshop test scene: <see cref="WorkshopHouse"/> on a larger island, with a deck, an
    /// outside stair to a gallery, awnings and a spool of thread for a tower top (from the art-direction sheet, sized to
    /// our modules). Menu: Dream Movers/Build Workshop Storybook Blockout (Test).
    /// Batch: -executeMethod DreamMovers.Editor.WorkshopStorybookBuilder.Build
    /// </summary>
    public static class WorkshopStorybookBuilder
    {
        public const string ScenePath = "Assets/_Sandbox/WorkshopStorybook.unity";
        const float SpoolBase = F4;            // the tower wall stops at the attic floor, a 9 m spool sits on top
        const float DeckDepth = 2.5f;          // south deck z -7.5 .. -5 (covers the 0.5 jetty + a 2 m walk)
        const float DeckWest = 2f;             // west deck x -9 .. -7
        static readonly Color Thread = new Color(0.62f, 0.5f, 0.85f);
        static readonly Color Brass = new Color(0.8f, 0.65f, 0.3f);
        static readonly Color Awning = new Color(0.86f, 0.62f, 0.78f);

        [MenuItem("Dream Movers/Build Workshop Storybook Blockout (Test)")]
        public static void Build()
        {
            Scene scene = Assemble(new Style
            {
                Name = "WorkshopStorybook",
                AssetFolder = "Assets/_Sandbox/WorkshopStorybook",
                IslandSize = new Vector2(44f, 36f),
                IslandTip = -22f,
                DockX = -28f,
                TowerTop = SpoolBase,
                AddTowerTop = AddSpoolTop,
                GalleryDoor = true,
                FrontDeck = DeckDepth,
                AddAround = BuildStorybook
            });
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        static void AddSpoolTop(GameObject roof)
        {
            Box(roof, "Chimney_2", Span(2.5f, F4, -1f, 3.5f, Ridge + 0.5f, 0f), "Rock", new Color(0.6f, 0.5f, 0.45f), false);
            BuildSpoolTop(roof);
        }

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
            Disc(spool, "Flange_Bottom", SpoolBase + 0.3f, 0.3f, 7.8f, woodLight);
            Disc(spool, "Thread", SpoolBase + 4.5f, 3.9f, 5.6f, Thread);
            Disc(spool, "Flange_Top", SpoolBase + 8.7f, 0.3f, 7.8f, woodLight);
            Disc(spool, "Knob", SpoolBase + 9.5f, 0.5f, 2f, woodLight);
            Label(spool, "실패 탑 (Ø7, 9 m)", new Vector3(TowerCenter.x, SpoolBase + 10.8f, TowerCenter.z - 4f), 0.5f);

            var scissors = Group(roof, "Scissors 가위 장식 (길이 8)");
            scissors.transform.localPosition = new Vector3(TowerCenter.x - 4.2f, SpoolBase + 6f, TowerCenter.z - 3f);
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
            Label(roof, "가위 장식", new Vector3(TowerCenter.x - 5.5f, SpoolBase + 12f, TowerCenter.z - 3.5f), 0.5f);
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

        /// <summary>Renders review shots of the built scene. Batch: -executeMethod DreamMovers.Editor.WorkshopStorybookBuilder.Capture -captureDir &lt;folder&gt;</summary>
        public static void Capture() => WorkshopHouse.Capture(ScenePath, CaptureFolder("TestEvidence/WorkshopStorybook"), dir =>
        {
            Shot(dir, "00_front_left", new Vector3(-28f, 14f, -40f), new Vector3(0f, 10f, 0f), 45f);
            Shot(dir, "11_stair_gallery", new Vector3(-22f, 7f, -20f), new Vector3(-6f, 4f, -5f), 50f);
        });
    }
}
