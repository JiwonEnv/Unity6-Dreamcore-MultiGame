using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static DreamMovers.Editor.GrayboxKit;
using static DreamMovers.Editor.WorkshopHouse;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Test scene for the dream workshop (공방) at play scale: a copy of the waiting room scene (network, dolls, HUD and
    /// out-game UI as they are) with the graybox room swapped for <see cref="WorkshopHouse"/> on its floating island,
    /// so the size can be checked by walking it as a 1.1 m doll. This version has a pointed tower.
    /// Menu: Dream Movers/Build Workshop Blockout (Test). Batch: -executeMethod DreamMovers.Editor.WorkshopBlockoutBuilder.Build
    /// </summary>
    public static class WorkshopBlockoutBuilder
    {
        public const string ScenePath = "Assets/_Sandbox/WorkshopBlockout.unity";
        const float SpireBase = 22f;

        [MenuItem("Dream Movers/Build Workshop Blockout (Test)")]
        public static void Build()
        {
            Scene scene = Assemble();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        /// <summary>The scene, open but not saved: the caller saves it under its own name.</summary>
        public static Scene Assemble() => WorkshopHouse.Assemble(new Style
        {
            Name = "WorkshopBlockout",
            AssetFolder = "Assets/_Sandbox/WorkshopBlockout",
            IslandSize = new Vector2(36f, 30f),
            IslandTip = -19f,
            DockX = -24f,
            TowerTop = SpireBase,
            AddTowerTop = AddSpire
        });

        static void AddSpire(GameObject roof)
        {
            GameObject cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cone.name = "TowerTop (22 ~ 25, 바늘 29)";
            cone.transform.SetParent(roof.transform, false);
            cone.transform.localPosition = new Vector3(TowerCenter.x, SpireBase + 1.5f, TowerCenter.z);
            cone.transform.localScale = new Vector3(TowerRadius * 2.3f, 1.5f, TowerRadius * 2.3f);
            Object.DestroyImmediate(cone.GetComponent<Collider>());
            Paint(cone, "Roof", new Color(0.55f, 0.4f, 0.52f));
            GameObject needle = Box(roof, "Needle", Vector3.zero, "Brass", new Color(0.75f, 0.6f, 0.3f), false);
            needle.transform.localPosition = new Vector3(TowerCenter.x + 0.6f, SpireBase + 5f, TowerCenter.z);
            needle.transform.localScale = new Vector3(0.3f, 5f, 0.3f);
            needle.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        }

        /// <summary>Renders review shots of the built scene. Batch: -executeMethod DreamMovers.Editor.WorkshopBlockoutBuilder.Capture -captureDir &lt;folder&gt;</summary>
        public static void Capture() => WorkshopHouse.Capture(ScenePath, CaptureFolder("TestEvidence/WorkshopBlockout"));
    }
}
