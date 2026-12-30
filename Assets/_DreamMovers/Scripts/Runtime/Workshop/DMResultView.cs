using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The settlement after a dream of a run: a photo of everyone, what came home, what it cost, or why the workshop closes.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DMResultView : MonoBehaviour
    {
        const string Good = "result-value--good";
        const string Bad = "result-value--bad";

        VisualElement root;
        Label title;
        Label why;
        VisualElement rows;
        Label footer;
        VisualElement photo;
        VisualElement picture;
        Label caption;
        VisualElement names;
        /// <summary>The titles on the screen are these.</summary>
        int namesShown;
        DMGroupPhoto group;
        DMRoundSettlement shown;

        /// <summary>It is up, so the HUD leaves its own result text out.</summary>
        public static bool IsShowing { get; private set; }

        void OnEnable()
        {
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.pickingMode = PickingMode.Ignore;
            title = root.Q<Label>("result-title");
            why = root.Q<Label>("result-why");
            rows = root.Q("result-rows");
            footer = root.Q<Label>("result-footer");
            photo = root.Q("result-photo");
            picture = root.Q("result-picture");
            caption = root.Q<Label>("result-caption");
            names = root.Q("result-names");
            root.style.display = DisplayStyle.None;
            shown = default;
            IsShowing = false;
        }

        void OnDisable()
        {
            IsShowing = false;
            group?.Dispose();
            group = null;
        }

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
                Fill(workshop.Rules, state);
                TakePhoto(state);
                namesShown = -1;
            }
            if (IsShowing && state.TryGetComponent(out DMTitles titles) && namesShown != titles.Version)
            {
                namesShown = titles.Version;
                FillNames(state, titles);
            }
        }

        void Fill(DMWorkshopRules rules, DMGameState state)
        {
            int broken = state.BrokenValue;
            bool over = shown.GameOver != DMGameOverReason.None;
            title.text = over ? DMText.Of("공방이 문을 닫았다") : shown.Success ? DMText.Of("수거 성공!") : DMText.Of("수거 실패...");
            title.EnableInClassList("result-title--bad", over || !shown.Success);
            DMCottonBall ownBall = Unity.Netcode.NetworkManager.Singleton != null ? DMCottonBall.ForClient(Unity.Netcode.NetworkManager.Singleton.LocalClientId) : null;
            bool tell = ownBall != null && ownBall.Cause.IsKnown;
            why.style.display = tell ? DisplayStyle.Flex : DisplayStyle.None;
            why.text = tell ? $"{DMCaughtWords.Line(ownBall.Cause)}\n{DMCaughtWords.Tip(ownBall.Cause.Why)}" : string.Empty;
            rows.Clear();
            TasksRow(state);
            if (shown.Success)
            {
                Row(DMCollection.IsRecord(shown.LootValue) ? DMText.With($"가져온 회수품 {shown.LootCount}개 · 새 기록!") : DMText.With($"공방으로 가져온 회수품 {shown.LootCount}개"),
                    $"{shown.LootValue:N0}", Good);
                if (shown.Reward > 0)
                {
                    Row(DMText.Of("의뢰 보수"), $"+{rules.Money(shown.Reward)}", Good);
                }
                if (DMFavors.Instance != null && DMFavors.Instance.Current != null)
                {
                    bool kept = shown.FavorReward > 0;
                    Row(DMText.With($"특별 부탁: {DMFavors.Instance.Current.Title}"), kept ? $"+{rules.Money(shown.FavorReward)}" : DMText.Of("놓침"), kept ? Good : null);
                }
            }
            else
            {
                if (shown.LootCount == 0)
                {
                    Row(DMText.Of("납품한 회수품"), DMText.Of("없음"));
                }
                else if (rules.keepsDeliveredOnFailure)
                {
                    Row(DMText.With($"공방에 남은 회수품 {shown.LootCount}개"), $"{shown.LootValue:N0}", Good);
                }
                else
                {
                    Row(DMText.With($"잃은 회수품 {shown.LootCount}개"), $"-{shown.LootValue:N0}", Bad);
                }
                Row(DMText.Of("의뢰 보수"), DMText.Of("받지 못함"), Bad);
                if (shown.RepairFee > 0)
                {
                    Row(DMText.Of("인형 수선비"), $"-{rules.Money(shown.RepairFee)}", Bad);
                }
            }
            ToolsRow(rules, shown.ToolsHome, DMText.Of("가져온 장비"), Good);
            ToolsRow(rules, shown.ToolsLost, shown.Success ? DMText.Of("두고 온 장비") : DMText.Of("잃은 장비"), Bad);
            if (broken > 0)
            {
                Row(DMText.Of("깨뜨린 금액"), $"{broken:N0}", Bad);
            }
            if (shown.ReputationChange != 0)
            {
                Row(DMText.Of("평판"), $"{shown.ReputationChange:+#;-#}", shown.ReputationChange > 0 ? Good : Bad);
            }
            if (shown.PaymentDay)
            {
                Row(DMText.Of("오늘은 납부일"), rules.Money(shown.Bill), Bad);
            }
            Row(DMText.Of("가진 돈"), rules.Money(shown.Money)).AddToClassList("result-row--total");
            ComeIn();
            footer.text = shown.GameOver == DMGameOverReason.Payment ? DMText.Of("납부일에 낼 돈이 없었다. 잠시 후 대기실로 돌아갑니다")
                : over ? DMText.Of("수선비를 낼 돈이 없어 인형들이 다시 잠든다. 잠시 후 대기실로 돌아갑니다")
                : shown.MerchantDay ? DMText.Of("골동품상이 오는 날이다. 잠시 후 공방으로 돌아갑니다") : DMText.Of("잠시 후 공방으로 돌아갑니다");
        }

        /// <summary>Their names, when there are any.</summary>
        void ToolsRow(DMWorkshopRules rules, uint kinds, string what, string mood)
        {
            var names = new List<string>();
            for (int i = 0; kinds != 0 && rules.equipment != null && i < rules.equipment.items.Count; i++)
            {
                if ((kinds & (1u << i)) != 0)
                {
                    names.Add(DMText.Of(rules.equipment.items[i].displayName));
                }
            }
            if (names.Count > 0)
            {
                Row(what, string.Join(", ", names), mood).AddToClassList("result-row--list");
            }
        }

        void TasksRow(DMGameState state)
        {
            int done = 0;
            for (int i = 0; i < state.Objectives.Count; i++)
            {
                done += state.Objectives[i].IsComplete ? 1 : 0;
            }
            if (state.Objectives.Count > 0)
            {
                Row(DMText.Of("마친 할 일"), $"{done} / {state.Objectives.Count}", done == state.Objectives.Count ? Good : Bad);
            }
        }

        /// <summary>The verdict first, then line by line, the photo last.</summary>
        void ComeIn()
        {
            const long lineMs = 140;
            long at = 2 * lineMs;
            DMMotion.Enter(title);
            if (why.text.Length > 0)
            {
                DMMotion.Enter(why, lineMs);
            }
            foreach (VisualElement row in rows.Children())
            {
                DMMotion.Enter(row, at);
                at += lineMs;
            }
            DMMotion.Enter(photo, at);
        }

        void TakePhoto(DMGameState state)
        {
            var people = new List<(DMLook, bool)>();
            for (int i = 0; i < state.Players.Count; i++)
            {
                DMPlayerEntry entry = state.Players[i];
                people.Add((entry.Look, DMCottonBall.ForClient(entry.ClientId) != null));
            }
            group ??= new DMGroupPhoto(1080, 880);
            group.Take(people);
            picture.style.backgroundImage = Background.FromRenderTexture(group.Picture);
            caption.text = shown.Success ? DMText.With($"{shown.Round}번째 꿈, 다 같이 찰칵") : DMText.With($"{shown.Round}번째 꿈, 다음엔 꼭");
            photo.EnableInClassList("result-photo--bad", !shown.Success);
        }

        /// <summary>Everyone's title, side by side in the order of the photo. They come after it.</summary>
        void FillNames(DMGameState state, DMTitles titles)
        {
            const long firstMs = 1100;
            const long stepMs = 220;
            names.Clear();
            ulong me = state.NetworkManager.LocalClientId;
            for (int i = 0; i < state.Players.Count; i++)
            {
                DMPlayerEntry player = state.Players[i];
                if (!titles.TryGet(player.ClientId, out DMTitle title, out int amount))
                {
                    continue;
                }
                var card = new VisualElement { pickingMode = PickingMode.Ignore };
                card.AddToClassList("result-named");
                card.EnableInClassList("result-named--me", player.ClientId == me);
                AddLine(card, player.Name.ToString(), "result-who");
                AddLine(card, DMText.Of(title.displayName), "result-honor");
                AddLine(card, title.Note(amount), "result-note");
                names.Add(card);
                DMMotion.Enter(card, firstMs + stepMs * names.childCount);
            }
        }

        static void AddLine(VisualElement card, string text, string look)
        {
            if (text.Length > 0)
            {
                var line = new Label(text) { pickingMode = PickingMode.Ignore };
                line.AddToClassList(look);
                card.Add(line);
            }
        }

        /// <summary>One line: what it is on the left, how much on the right.</summary>
        VisualElement Row(string name, string value, string mood = null)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("result-row");
            var left = new Label(name) { pickingMode = PickingMode.Ignore };
            left.AddToClassList("result-name");
            row.Add(left);
            var right = new Label(value) { pickingMode = PickingMode.Ignore };
            right.AddToClassList("result-value");
            if (mood != null)
            {
                right.AddToClassList(mood);
            }
            row.Add(right);
            rows.Add(row);
            return row;
        }
    }
}
