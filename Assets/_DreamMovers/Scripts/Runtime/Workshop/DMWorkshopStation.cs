using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Put on any object with a <see cref="DMInteractable"/>: using it opens one of the workshop's screens
    /// (<see cref="DMStationScreens"/>), and the prompt says how things stand.
    /// </summary>
    [RequireComponent(typeof(DMInteractable))]
    public class DMWorkshopStation : MonoBehaviour, IDMPromptSource
    {
        [SerializeField] DMStationKind kind;
        [Tooltip("종류가 Facility일 때: 여기서 갖추는 시설.")]
        [SerializeField] DMFacilityData facility;

        DMInteractable interactable;

        public DMStationKind Kind => kind;
        public DMFacilityData Facility => facility;
        public DMInteractable Interactable => interactable;

        public string Prompt
        {
            get
            {
                DMWorkshop workshop = DMWorkshop.Instance;
                if (workshop == null)
                {
                    return "";
                }
                DMWorkshopStatus status = workshop.Status;
                switch (kind)
                {
                    case DMStationKind.Merchant:
                        return status.MerchantHere ? DMText.With($"골동품상과 거래하기 {workshop.MerchantTime}").TrimEnd()
                            : status.MerchantOnHisWay ? DMText.With($"창문 보기 (골동품상 도착까지 {workshop.MerchantTime})") : DMText.With($"창문 보기 (골동품상은 {status.RoundsToMerchant}판 뒤에 온다)");
                    case DMStationKind.QuestBoard:
                        return status.Bill > 0 ? DMText.Of("의뢰 보기 (먼저 낼 돈이 있다)") : DMText.Of("의뢰 고르기");
                    case DMStationKind.Ledger:
                        return status.Bill > 0 ? DMText.With($"돈 내기 ({workshop.Rules.Money(status.Bill)})") : DMAntiqueBook.FreshCount > 0
                            ? DMText.With($"장부 보기 · 새 골동품 {DMAntiqueBook.FreshCount}") : DMText.Of("장부 보기");
                    case DMStationKind.Equipment:
                        return status.Bill > 0 ? DMText.Of("장비 보기 (먼저 낼 돈이 있다)") : DMText.Of("장비 챙기기 · 사기");
                    default:
                        return facility != null ? DMText.With($"{facility.displayName} 갖추기 ({workshop.LevelOf(facility)}단계)") : "";
                }
            }
        }

        void Awake() => interactable = GetComponent<DMInteractable>();

        void OnEnable() => interactable.WasUsed += Open;

        void OnDisable() => interactable.WasUsed -= Open;

        void Open()
        {
            if (DMStationScreens.Instance != null)
            {
                DMStationScreens.Instance.Open(this);
            }
        }
    }
}
