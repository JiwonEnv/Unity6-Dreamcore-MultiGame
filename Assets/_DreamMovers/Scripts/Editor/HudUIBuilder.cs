using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers.Editor
{
    /// <summary>Adds the UI Toolkit HUD (Art/UI/Hud) to a scene. Same panel as the menus, drawn under them.</summary>
    public static class HudUIBuilder
    {
        const string Folder = ProjectFolders.Root + "/Art/UI/Hud";

        public static DMHudView AddTo()
        {
            var ui = new GameObject("HudUI");
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout("UI_Hud.uxml");
            document.sortingOrder = -10f;
            var view = ui.AddComponent<DMHudView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("priceTagLayout").objectReferenceValue = Layout("UI_PriceTag.uxml");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        static VisualTreeAsset Layout(string file)
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{Folder}/{file}");
            if (asset == null)
            {
                Debug.LogError($"[DreamMovers] HUD layout missing: {Folder}/{file}");
            }
            return asset;
        }
    }
}
