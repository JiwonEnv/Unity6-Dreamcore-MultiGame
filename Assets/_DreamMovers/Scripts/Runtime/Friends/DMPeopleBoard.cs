using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// A board in the workshop with the same list of people as the pause screen (<see cref="DMParticipantList"/>), to set
    /// friends' volumes before leaving. Everything it needs hangs on its one object: delete or switch that off and it is gone.
    /// Layout: UI_People.uxml.
    /// </summary>
    [RequireComponent(typeof(DMInteractable), typeof(UIDocument))]
    public class DMPeopleBoard : DMWorkshopScreen, IDMPromptSource
    {
        DMInteractable interactable;
        VisualElement root;
        DMParticipantList list;
        bool open;

        public DMInteractable Interactable => interactable;
        public override bool IsOpen => open;
        public string Prompt => "인원 명단 보기";

        void Awake() => interactable = GetComponent<DMInteractable>();

        void OnEnable()
        {
            // The document makes its elements anew each time it is switched on.
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            root.style.display = DisplayStyle.None;
            DMUISounds.Attach(root);
            list = new DMParticipantList(root, (id, who) => DMOutGameUI.Instance?.AskKick(id, who));
            root.Q<Button>("people-close").clicked += AskClose;
            interactable.WasUsed += AskOpen;
        }

        void OnDisable()
        {
            interactable.WasUsed -= AskOpen;
            AskClose();
            // The other screens may be gone already (the scene is closing).
            open = false;
        }

        void AskOpen()
        {
            if (DMSession.IsSolo)
            {
                DMHud.ShowMessage("혼자 하는 중이라 명단에 다른 사람이 없다");
            }
            else if (DMStationScreens.Instance != null)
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
            root.style.display = DisplayStyle.Flex;
            list.Refresh();
        }

        public override void Close()
        {
            open = false;
            root.style.display = DisplayStyle.None;
            list.SaveChanges();
        }

        void Update()
        {
            if (open)
            {
                list.Tick();
            }
        }
    }
}
