using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Opens and closes the workshop's screens on this machine, one at a time. While one is up the doll stands still and the
    /// mouse is free (<see cref="DMOutGameUI.Blocking"/> asks here); Esc closes it.
    /// </summary>
    public class DMStationScreens : MonoBehaviour
    {
        public static DMStationScreens Instance { get; private set; }

        [SerializeField] DMMerchantView merchant;
        [SerializeField] DMStationPanel panel;

        DMWorkshop workshop;
        /// <summary>One that brings its own layout, while it is open.</summary>
        DMWorkshopScreen other;

        public static bool IsAnyOpen => Instance != null && (Instance.merchant.IsOpen || Instance.panel.IsOpen || Instance.OtherOpen);

        /// <summary>The layout of the one that is up, for choosing in it with keys; null while none is.</summary>
        public static VisualElement TopRoot => !IsAnyOpen ? null
            : Instance.merchant.IsOpen ? Instance.merchant.Root : Instance.panel.IsOpen ? Instance.panel.Root : Instance.other.Root;

        /// <summary>The next tab of the one that is up, or the one before; most have none.</summary>
        public void StepTab(int step)
        {
            if (OtherOpen)
            {
                other.StepTab(step);
            }
        }

        bool OtherOpen => other != null && other.IsOpen;

        public DMMerchantView Merchant => merchant;
        public DMStationPanel Panel => panel;

        void Awake()
        {
            Instance = this;
            merchant.Closed += GiveMouseBack;
            panel.CloseAsked += Close;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            Follow(null);
        }

        public void Open(DMWorkshopStation station)
        {
            DMWorkshop current = DMWorkshop.Instance;
            if (current == null || !current.IsOpen || IsAnyOpen)
            {
                return;
            }
            Follow(current);
            switch (station.Kind)
            {
                case DMStationKind.Merchant:
                    if (current.Status.MerchantHere)
                    {
                        merchant.Open(current, current);
                        DMAntiqueBook.Appraised(current.Rules, current.Items);
                    }
                    else
                    {
                        DMHud.ShowMessage(current.Status.MerchantOnHisWay ? DMText.With($"창밖이 비어 있다. 골동품상은 {current.MerchantTime} 뒤에 온다")
                            : DMText.With($"창밖이 비어 있다. 골동품상은 {current.Status.RoundsToMerchant}판 뒤에 온다"));
                    }
                    break;
                case DMStationKind.QuestBoard:
                    panel.Open(new DMQuestBoardPage(current));
                    break;
                case DMStationKind.Ledger:
                    OpenLedger();
                    break;
                case DMStationKind.Equipment:
                    if (current.Rules.equipment != null)
                    {
                        panel.Open(new DMEquipmentPage(current));
                    }
                    break;
                case DMStationKind.Facility:
                    if (station.Facility != null)
                    {
                        panel.Open(new DMFacilityPage(current, station.Facility));
                    }
                    break;
            }
        }

        void OpenLedger() => panel.Open(new DMLedgerPage(workshop, AskStartOver, OpenAntiques));

        void OpenAntiques() => panel.Open(new DMAntiquePage(workshop, OpenLedger));

        public void Open(DMWorkshopScreen screen)
        {
            if (DMWorkshop.Instance == null || !DMWorkshop.Instance.IsOpen || IsAnyOpen)
            {
                return;
            }
            other = screen;
            other.Open();
        }

        void AskStartOver()
        {
            DMOutGameUI ui = DMOutGameUI.Instance;
            if (ui != null)
            {
                ui.ShowPopup(DMText.Of("처음부터 다시"), DMText.Of("지금까지의 공방을 모두 지우고 새로 시작할까요? 되돌릴 수 없습니다."), DMText.Of("새로 시작"), () => workshop.StartOver(), DMText.Of("취소"));
            }
        }

        public void Close()
        {
            if (merchant.IsOpen)
            {
                merchant.Close();
            }
            else if (panel.IsOpen)
            {
                panel.Close();
                GiveMouseBack();
            }
            else if (OtherOpen)
            {
                other.Close();
                GiveMouseBack();
            }
        }

        static void GiveMouseBack()
        {
            // Not from under a menu that opened over it.
            if (DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current == DMOutGameScreen.None)
            {
                DMOutGameUI.Instance.Resume();
            }
        }

        void Follow(DMWorkshop next)
        {
            if (workshop != null)
            {
                workshop.Changed -= panel.Refresh;
            }
            workshop = next;
            if (workshop != null)
            {
                workshop.Changed += panel.Refresh;
            }
        }

        void Update()
        {
            // Off to a dream, or the room closed.
            if (IsAnyOpen && (DMRoomFlow.IsChangingScene || DMWorkshop.Instance == null))
            {
                Close();
            }
            if (merchant.IsOpen)
            {
                merchant.ShowTimeLeft(DMWorkshop.Instance.MerchantTime);
                if (!DMWorkshop.Instance.Status.MerchantHere)
                {
                    Close();
                }
            }
        }
    }
}
