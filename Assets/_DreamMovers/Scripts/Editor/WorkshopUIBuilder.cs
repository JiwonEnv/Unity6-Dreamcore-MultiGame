using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers.Editor
{
    /// <summary>Makes the workshop's screens (layouts in Art/UI/Workshop): stations, merchant window, corner numbers, settlement.</summary>
    public static class WorkshopUIBuilder
    {
        public const string Folder = ProjectFolders.Root + "/Art/UI/Workshop";

        /// <summary>The screens the workshop's stations open, and the numbers in the corner.</summary>
        public static DMStationScreens AddTo()
        {
            var root = new GameObject("WorkshopUI");
            DMMerchantView merchant = AddMerchant(root.transform);
            var panel = Document(root.transform, "StationPanel", "UI_Station.uxml", -3f).AddComponent<DMStationPanel>();
            Set(panel, "cardLayout", Layout("UI_StationCard.uxml"));
            Document(root.transform, "WorkshopHud", "UI_WorkshopHud.uxml", -8f).AddComponent<DMWorkshopHud>();
            var screens = root.AddComponent<DMStationScreens>();
            Set(screens, "merchant", merchant);
            Set(screens, "panel", panel);
            return screens;
        }

        public static DMMerchantView AddMerchant(Transform parent)
        {
            var view = Document(parent, "MerchantUI", "UI_Merchant.uxml", -3f).AddComponent<DMMerchantView>();
            Set(view, "itemLayout", Layout("UI_MerchantItem.uxml"));
            return view;
        }

        public static void AddResultTo(Transform parent) => Document(parent, "ResultUI", "UI_Result.uxml", -6f).AddComponent<DMResultView>();

        static GameObject Document(Transform parent, string name, string file, float order)
        {
            var ui = new GameObject(name);
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout(file);
            document.sortingOrder = order;
            return ui;
        }

        static VisualTreeAsset Layout(string file)
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{Folder}/{file}");
            if (asset == null)
            {
                Debug.LogError($"[DreamMovers] workshop layout missing: {Folder}/{file}");
            }
            return asset;
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
