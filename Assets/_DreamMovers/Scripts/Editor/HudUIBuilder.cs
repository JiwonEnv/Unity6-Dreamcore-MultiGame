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
            ui.AddComponent<DMPointMarks>();
            ui.AddComponent<DMRescueMarks>();
            ui.AddComponent<DMSoundCaptions>();
            ui.AddComponent<DMTalkView>();
            ui.AddComponent<DMOldToolsGuide>();
        }

        /// <summary>The boxes at the bottom: the pocket and what this player took along.</summary>
        public static void AddHotbarTo(Transform parent)
        {
            var ui = new GameObject("HotbarUI");
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout("UI_Hotbar.uxml");
            document.sortingOrder = -6f;
            ui.AddComponent<DMHotbar>();
        }

        /// <summary>What the tool in the hand says: the ring at the crosshair.</summary>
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

        /// <summary>What is said for a moment: keys to press, monsters' signals, messages; and the line around what is aimed at.</summary>
        public static void AddPromptsTo(Transform parent)
        {
            var ui = new GameObject("PromptUI");
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout("UI_Prompt.uxml");
            document.sortingOrder = -7f;
            ui.AddComponent<DMPrompts>();
            var serialized = new SerializedObject(ui.AddComponent<DMAimHighlight>());
            serialized.FindProperty("outline").objectReferenceValue = Outline();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Whose screen a caught player watches, and the keys for it.</summary>
        public static void AddSpectateTo(Transform parent) => Add<DMSpectateBar>(parent, "SpectateUI", "UI_Spectate.uxml", -6f);

        /// <summary>The wheel of emotes and of things to say.</summary>
        public static void AddEmotesTo(Transform parent) => Add<DMWheel>(parent, "EmoteUI", "UI_Emotes.uxml", -4f);

        /// <summary>The seconds until everyone leaves, over the screens of the workshop.</summary>
        public static void AddDepartureTo(Transform parent) => Add<DMDepartureView>(parent, "DepartureUI", "UI_Departure.uxml", 20f);

        static void Add<T>(Transform parent, string name, string layout, float order) where T : Component
        {
            var ui = new GameObject(name);
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout(layout);
            document.sortingOrder = order;
            ui.AddComponent<T>();
        }

        static Material Outline()
        {
            const string path = ProjectFolders.Root + "/Art/MaterialLibrary/M_Outline.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("DreamMovers/Outline"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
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
