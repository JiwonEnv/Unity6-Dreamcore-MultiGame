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
            serialized.FindProperty("settings").objectReferenceValue = GameDataBuilder.Round();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>Who is speaking, the connection notice and the names over heads: under the HUD, so a name never covers its numbers.</summary>
        public static void AddFriendsTo(Transform parent)
        {
            var ui = new GameObject("FriendsUI");
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout("UI_Friends.uxml");
            document.sortingOrder = -12f;
            ui.AddComponent<DMFriendsHud>();
            ui.AddComponent<DMNameTags>();
        }

        /// <summary>What this player took along, over the HUD.</summary>
        public static void AddEquipmentTo(Transform parent)
        {
            var ui = new GameObject("EquipmentUI");
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout("UI_Equipment.uxml");
            document.sortingOrder = -6f;
            ui.AddComponent<DMEquipmentHud>();
        }

        /// <summary>What the tool in the hand says: the ring at the crosshair and its corner.</summary>
        public static void AddToolTo(Transform parent)
        {
            var ui = new GameObject("ToolUI");
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout("UI_Tool.uxml");
            document.sortingOrder = -5f;
            ui.AddComponent<DMToolHud>();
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
