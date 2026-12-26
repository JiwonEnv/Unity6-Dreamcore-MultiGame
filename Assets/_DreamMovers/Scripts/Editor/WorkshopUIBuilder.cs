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
            view.gameObject.AddComponent<DMMerchantGoodsView>();
            return view;
        }

        public static void AddResultTo(Transform parent) => Document(parent, "ResultUI", "UI_Result.uxml", -6f).AddComponent<DMResultView>();

        /// <summary>The list of people on a board of its own; the object carries its layout with it.</summary>
        public static void AddPeopleTo(GameObject board)
        {
            Fill(board.AddComponent<UIDocument>(), "UI_People.uxml", -3f);
            board.AddComponent<DMPeopleBoard>();
        }

        /// <summary>The collection on the mirror; the object carries its layouts with it.</summary>
        public static void AddCollectionTo(GameObject mirror)
        {
            Fill(mirror.AddComponent<UIDocument>(), "UI_Collection.uxml", -3f);
            mirror.AddComponent<DMCollectionMirror>();
        }

        /// <summary>The monster notebook on its stand; the object carries its layouts with it.</summary>
        public static void AddMonsterBookTo(GameObject stand)
        {
            Fill(stand.AddComponent<UIDocument>(), "UI_MonsterBook.uxml", -3f);
            Set(stand.AddComponent<DMMonsterStand>(), "tileLayout", Layout("UI_CollectionTile.uxml"));
        }

        /// <summary>Over the result, under the menus.</summary>
        public static void AddCollectionNoteTo(Transform parent) =>
            Document(parent, "CollectionNoteUI", "UI_CollectionNote.uxml", -2f).AddComponent<DMCollectionNote>();

        static GameObject Document(Transform parent, string name, string file, float order)
        {
            var ui = new GameObject(name);
            ui.transform.SetParent(parent, false);
            Fill(ui.AddComponent<UIDocument>(), file, order);
            return ui;
        }

        static void Fill(UIDocument document, string file, float order)
        {
            document.panelSettings = OutGameUIBuilder.PanelSettings();
            document.visualTreeAsset = Layout(file);
            document.sortingOrder = order;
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
