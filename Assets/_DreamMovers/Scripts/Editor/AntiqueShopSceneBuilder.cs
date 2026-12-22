using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Builds Assets/_Sandbox/AntiqueShop/AntiqueShop.unity: the antique dealer's screen with made-up antiques and money.
    /// Menu: Dream Movers/Build Antique Shop Sandbox. Batch: -executeMethod DreamMovers.Editor.AntiqueShopSceneBuilder.Build
    /// </summary>
    public static class AntiqueShopSceneBuilder
    {
        const string Folder = "Assets/_Sandbox/AntiqueShop";
        public const string ScenePath = Folder + "/AntiqueShop.unity";

        [MenuItem("Dream Movers/Build Antique Shop Sandbox")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = new Color(0.2f, 0.15f, 0.2f);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            DMMerchantView view = WorkshopUIBuilder.AddMerchant(null);

            var fake = new GameObject("FakeStockAndTill").AddComponent<DMMerchantSandbox>();
            Set(fake, "view", view);
            Set(fake, "appraisal", GameDataBuilder.Appraisal());
            Set(fake, "valuables", GameDataBuilder.ChapterOne());
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[DreamMovers] built {ScenePath}");
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
