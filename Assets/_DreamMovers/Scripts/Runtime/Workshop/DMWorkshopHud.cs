using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The workshop's corner of the screen: money, reputation, and when the merchant and the payment come.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMWorkshopHud : MonoBehaviour
    {
        VisualElement root;
        DMCountUp money;
        Label reputation;
        Label merchant;
        Label payment;
        Label quest;
        DMQuestData shownQuest;
        DMWorkshopStatus shown;
        string merchantTime;
        bool filled;

        void Awake()
        {
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.pickingMode = PickingMode.Ignore;
            money = new DMCountUp(root.Q<Label>("workshop-money"), amount => DMWorkshop.Instance != null ? DMWorkshop.Instance.Rules.Money(amount) : string.Empty);
            reputation = root.Q<Label>("workshop-reputation");
            merchant = root.Q<Label>("workshop-merchant");
            payment = root.Q<Label>("workshop-payment");
            quest = root.Q<Label>("workshop-quest");
            root.style.display = DisplayStyle.None;
        }

        void LateUpdate()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            bool visible = workshop != null && workshop.IsOpen && !DMOutGameUI.CoversScreen && !DMStationScreens.IsAnyOpen
                && (DMOutGameUI.Instance == null || DMOutGameUI.Instance.Current == DMOutGameScreen.None);
            DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (root.style.display != display)
            {
                root.style.display = display;
            }
            DMQuestData next = DMQuestChoice.Instance != null ? DMQuestChoice.Instance.Quest : null;
            if (!visible || (filled && next == shownQuest && shown.Equals(workshop.Status) && merchantTime == workshop.MerchantTime))
            {
                return;
            }
            if (filled && shown.MerchantHere != workshop.Status.MerchantHere)
            {
                DMHud.ShowMessage(shown.MerchantHere ? DMText.Of("골동품상이 떠났다") : DMText.Of("골동품상이 창밖에 왔다"));
            }
            if (!filled && workshop.Status.RoundsPlayed == 0 && workshop.Rules.startEquipment.Count > 0)
            {
                DMHud.ShowMessage(DMText.Of("장비 선반에 낡은 도구가 있다. 챙겨 가자"));
            }
            filled = true;
            shownQuest = next;
            quest.text = next != null ? DMText.With($"다음 꿈: {DMText.Of(next.displayName)}") : DMText.Of("다음 꿈: 의뢰 게시판에서 고르기");
            quest.EnableInClassList("workshop-line--next", next != null);
            shown = workshop.Status;
            merchantTime = workshop.MerchantTime;
            money.Set(shown.Money);
            reputation.text = DMText.With($"평판 {shown.Reputation} · {shown.RoundsPlayed}판");
            merchant.text = shown.MerchantHere ? DMText.With($"골동품상이 창밖에 와 있다 {merchantTime}").TrimEnd()
                : shown.MerchantOnHisWay ? DMText.With($"골동품상 도착까지 {merchantTime}") : DMText.With($"골동품상 {shown.RoundsToMerchant}판 뒤");
            payment.style.display = shown.Bill > 0 || shown.RoundsToPayment > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            payment.text = shown.Bill > 0 ? DMText.With($"납부일: {workshop.Rules.Money(shown.Bill)}")
                : DMText.With($"납부일 {shown.RoundsToPayment}판 뒤 · {workshop.Rules.Money(shown.NextPayment)}");
            payment.EnableInClassList("workshop-line--due", shown.Bill > 0 || (shown.RoundsToPayment == 1 && shown.Money < shown.NextPayment));
        }
    }
}
