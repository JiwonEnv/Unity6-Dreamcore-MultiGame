using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The mirror in the workshop: this player's collection (<see cref="DMCollectionPage"/>) and the doll beside it as it looks
    /// now. Everything hangs on this one object: delete it and the rest goes on. Layout: UI_Collection.uxml.
    /// </summary>
    [RequireComponent(typeof(DMInteractable), typeof(UIDocument))]
    public class DMCollectionMirror : DMWorkshopScreen, IDMPromptSource
    {
        DMInteractable interactable;
        VisualElement root;
        VisualElement doll;
        Label count;
        DMDollMirror mirror;
        bool open;

        public DMInteractable Interactable => interactable;
        public override bool IsOpen => open;
        public override VisualElement Root => root;
        public DMCollectionPage Page { get; private set; }
        public string Prompt => DMCollection.FreshCount == 0 ? DMText.Of("거울 보기 · 장식품 도감") : DMText.With($"거울 보기 · 새 장식품 {DMCollection.FreshCount}개");

        void Awake() => interactable = GetComponent<DMInteractable>();

        void OnEnable()
        {
            // The document makes its elements anew each time it is switched on.
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.style.display = DisplayStyle.None;
            DMUISounds.Attach(root);
            Page = root.Q<DMCollectionPage>();
            Page.Filled += () => count.text = DMCollectionPage.CountText;
            doll = root.Q("collection-doll");
            count = root.Q<Label>("collection-count");
            root.Q<Button>("collection-close").clicked += AskClose;
            root.Q<Button>("collection-bare").clicked += DMCollection.TakeAllOff;
            interactable.WasUsed += AskOpen;
        }

        void OnDisable()
        {
            interactable.WasUsed -= AskOpen;
            AskClose();
            // The other screens may be gone already (the scene is closing).
            if (open)
            {
                Close();
            }
        }

        void AskOpen()
        {
            if (DMStationScreens.Instance != null)
            {
                DMStationScreens.Instance.Open(this);
            }
        }

        void AskClose()
        {
            if (open && DMStationScreens.Instance != null)
            {
                DMStationScreens.Instance.Close();
            }
        }

        public override void Open()
        {
            open = true;
            DMMotion.Show(root, true);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                mirror = new DMDollMirror(560, 840);
                doll.style.backgroundImage = Background.FromRenderTexture(mirror.Picture);
            }
            Page.Show();
        }

        public override void StepTab(int step) => Page.StepTab(step);

        public override void Close()
        {
            open = false;
            DMMotion.Show(root, false);
            Page.Hide();
            doll.style.backgroundImage = StyleKeyword.None;
            mirror?.Dispose();
            mirror = null;
        }

        void Update()
        {
            if (!open)
            {
                return;
            }
            mirror?.Tick(DMMyLook.Worn);
            Page.Tick();
        }
    }
}
