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

        /// <summary>Who is speaking, the connection notice and the names over heads, over the HUD and under the menus.</summary>
        public static void AddFriendsTo(Transform parent)
        {
            var ui = new GameObject("FriendsUI");
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout("UI_Friends.uxml");
            document.sortingOrder = -5f;
            ui.AddComponent<DMFriendsHud>();
            ui.AddComponent<DMNameTags>();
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
