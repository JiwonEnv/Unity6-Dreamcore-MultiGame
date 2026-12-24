using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The settlement after a dream of a run: what came home, what it cost, or why the workshop closes.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMResultView : MonoBehaviour
    {
        VisualElement root;
        Label title;
        Label lines;
        Label footer;
        DMRoundSettlement shown;
        readonly StringBuilder text = new StringBuilder();

        /// <summary>It is up, so the HUD leaves its own result text out.</summary>
        public static bool IsShowing { get; private set; }

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            root.pickingMode = PickingMode.Ignore;
            title = root.Q<Label>("result-title");
            lines = root.Q<Label>("result-lines");
            footer = root.Q<Label>("result-footer");
            root.style.display = DisplayStyle.None;
            shown = default;
            IsShowing = false;
        }

        void OnDisable() => IsShowing = false;

        void LateUpdate()
        {
            DMWorkshop workshop = DMWorkshop.Instance;
            DMGameState state = DMGameState.Instance;
            bool ended = state != null && (state.RoundState == DMRoundState.Success || state.RoundState == DMRoundState.Failed);
            IsShowing = ended && workshop != null && workshop.LastRound.IsSet && !DMOutGameUI.CoversScreen
                && (DMOutGameUI.Instance == null || DMOutGameUI.Instance.Current == DMOutGameScreen.None);
            DisplayStyle display = IsShowing ? DisplayStyle.Flex : DisplayStyle.None;
            if (root.style.display != display)
            {
                root.style.display = display;
            }
            if (IsShowing && !shown.Equals(workshop.LastRound))
            {
                shown = workshop.LastRound;
                Fill(workshop.Rules, state.BrokenValue);
            }
        }

        void Fill(DMWorkshopRules rules, int broken)
        {
            bool over = shown.GameOver != DMGameOverReason.None;
            title.text = over ? "공방이 문을 닫았다" : shown.Success ? "수거 성공!" : "수거 실패...";
            title.EnableInClassList("result-title--bad", over || !shown.Success);
            text.Clear();
            if (shown.Success)
            {
                text.AppendLine($"공방으로 가져온 회수품 {shown.LootCount}개 · 가치 {shown.LootValue:N0}");
                if (shown.Reward > 0)
                {
                    text.AppendLine($"의뢰 보수 +{rules.Money(shown.Reward)}");
                }
            }
            else
            {
                text.AppendLine(shown.LootCount == 0 ? "납품한 회수품이 없다"
                    : rules.keepsDeliveredOnFailure ? $"납품해 둔 회수품 {shown.LootCount}개는 공방에 남았다 · 가치 {shown.LootValue:N0}"
                    : $"가져오던 회수품 {shown.LootCount}개를 잃었다 · 가치 {shown.LootValue:N0}");
                text.AppendLine("의뢰 보수는 받지 못했다");
                if (shown.RepairFee > 0)
                {
                    text.AppendLine($"인형 수선비 -{rules.Money(shown.RepairFee)}");
                }
            }
            if (broken > 0)
            {
                text.AppendLine($"깨뜨린 금액 {broken:N0}");
            }
            if (shown.ReputationChange != 0)
            {
                text.AppendLine($"평판 {shown.ReputationChange:+#;-#}");
            }
            text.AppendLine($"가진 돈 {rules.Money(shown.Money)}");
            if (shown.PaymentDay)
            {
                text.AppendLine($"오늘은 납부일: {rules.Money(shown.Bill)}");
            }
            lines.text = text.ToString().TrimEnd();
            footer.text = shown.GameOver == DMGameOverReason.Payment ? "납부일에 낼 돈이 없었다. 잠시 후 대기실로 돌아갑니다"
                : over ? "수선비를 낼 돈이 없어 인형들이 다시 잠든다. 잠시 후 대기실로 돌아갑니다"
                : shown.MerchantDay ? "골동품상이 오는 날이다. 잠시 후 공방으로 돌아갑니다" : "잠시 후 공방으로 돌아갑니다";
        }
    }
}
