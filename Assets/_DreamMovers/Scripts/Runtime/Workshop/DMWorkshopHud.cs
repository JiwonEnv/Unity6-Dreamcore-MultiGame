using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The workshop's corner of the screen: money, reputation, and when the merchant and the payment come.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMWorkshopHud : MonoBehaviour
    {
        VisualElement root;
        Label money;
        Label reputation;
        Label merchant;
        Label payment;
        DMWorkshopStatus shown;
        string merchantTime;
        bool filled;

        void Awake()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            root.pickingMode = PickingMode.Ignore;
            money = root.Q<Label>("workshop-money");
            reputation = root.Q<Label>("workshop-reputation");
            merchant = root.Q<Label>("workshop-merchant");
            payment = root.Q<Label>("workshop-payment");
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
            if (!visible || (filled && shown.Equals(workshop.Status) && merchantTime == workshop.MerchantTime))
            {
                return;
            }
            if (filled && shown.MerchantHere != workshop.Status.MerchantHere)
            {
                DMHud.ShowMessage(shown.MerchantHere ? "골동품상이 떠났다" : "골동품상이 창밖에 왔다");
            }
            if (!filled && workshop.Status.RoundsPlayed == 0 && workshop.Rules.startEquipment.Count > 0)
            {
                DMHud.ShowMessage("장비 선반에 낡은 도구가 있다. 챙겨 가자");
            }
            filled = true;
            shown = workshop.Status;
            merchantTime = workshop.MerchantTime;
            money.text = workshop.Rules.Money(shown.Money);
            reputation.text = $"평판 {shown.Reputation} · {shown.RoundsPlayed}판";
            merchant.text = shown.MerchantHere ? $"골동품상이 창밖에 와 있다 {merchantTime}".TrimEnd()
                : shown.MerchantOnHisWay ? $"골동품상 도착까지 {merchantTime}" : $"골동품상 {shown.RoundsToMerchant}판 뒤";
            payment.style.display = shown.Bill > 0 || shown.RoundsToPayment > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            payment.text = shown.Bill > 0 ? $"납부일: {workshop.Rules.Money(shown.Bill)}"
                : $"납부일 {shown.RoundsToPayment}판 뒤 · {workshop.Rules.Money(shown.NextPayment)}";
            payment.EnableInClassList("workshop-line--due", shown.Bill > 0 || (shown.RoundsToPayment == 1 && shown.Money < shown.NextPayment));
        }
    }
}
