using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>The screen that asks which workshop to go on with (UI_Workshops.uxml): a row for each, and a small button to empty it.</summary>
    public class DMWorkshopPicker
    {
        class Row
        {
            public Button Choose;
            public Label Title;
            public Label Money;
            public Label Detail;
            public Button Clear;
        }

        readonly List<Row> rows = new List<Row>();
        readonly DMPopup popup;
        Action then;

        public DMWorkshopPicker(VisualElement screen, DMPopup popup)
        {
            this.popup = popup;
            VisualElement list = screen.Q("workshops");
            for (int i = 0; i < DMWorkshopSlots.Count; i++)
            {
                int slot = i;
                var line = new VisualElement();
                line.AddToClassList("workshop-row");
                var row = new Row { Choose = new Button(() => Choose(slot)) { name = $"workshop-{slot + 1}" }, Title = new Label(), Money = new Label(), Detail = new Label(), Clear = new Button(() => AskClear(slot)) { text = DMText.Of("비우기") } };
                row.Choose.AddToClassList("workshop-choose");
                row.Title.AddToClassList("workshop-title");
                row.Money.AddToClassList("workshop-money");
                row.Detail.AddToClassList("workshop-detail");
                row.Clear.AddToClassList("button--small");
                row.Clear.AddToClassList("dm-risky");
                var head = new VisualElement { pickingMode = PickingMode.Ignore };
                head.AddToClassList("workshop-head");
                head.Add(row.Title);
                head.Add(row.Money);
                row.Choose.Add(head);
                row.Choose.Add(row.Detail);
                line.Add(row.Choose);
                line.Add(row.Clear);
                list.Add(line);
                rows.Add(row);
            }
        }

        /// <param name="whenChosen">Goes on into the room.</param>
        public void Open(Action whenChosen)
        {
            then = whenChosen;
            Fill();
        }

        public void Choose(int slot)
        {
            DMWorkshopSlots.Choose(slot);
            then?.Invoke();
        }

        void AskClear(int slot)
        {
            popup.Show(DMText.Of("공방 비우기"), DMText.With($"공방 {slot + 1}의 돈과 물건, 시설을 비우고 처음부터 시작할까요? 게임 안에서는 되돌릴 수 없습니다. 옷과 도감은 그대로 남습니다."),
                DMText.Of("비우기"), () => Clear(slot), DMText.Of("취소"));
        }

        void Clear(int slot)
        {
            DMWorkshopSlots.Clear(slot);
            Fill();
        }

        void Fill()
        {
            for (int slot = 0; slot < rows.Count; slot++)
            {
                Row row = rows[slot];
                DMWorkshopSave save = DMWorkshopSlots.Look(slot);
                bool last = slot == DMWorkshopSlots.Current;
                row.Title.text = last && save != null ? DMText.With($"공방 {slot + 1}  ·  지난번에 한 곳") : DMText.With($"공방 {slot + 1}");
                row.Detail.text = save == null ? DMText.Of("비어 있음. 처음부터 시작한다")
                    : DMText.With($"꿈 {save.roundsPlayed}번  ·  평판 {save.reputation}  ·  {When(DMWorkshopSlots.LastPlayed(slot), DateTime.Now)}");
                row.Money.text = save != null ? DMText.With($"돈 {save.money:N0}") : string.Empty;
                row.Choose.EnableInClassList("workshop-choose--last", last && save != null);
                // Where the arrow keys and the gamepad start.
                row.Choose.parent.EnableInClassList("dm-pad-first", last);
                // Nothing in it, nothing to empty; the rows stay equally wide.
                row.Clear.SetEnabled(save != null);
                row.Clear.style.visibility = save != null ? Visibility.Visible : Visibility.Hidden;
            }
        }

        /// <summary>The way one says it: today and yesterday by name, the rest by date.</summary>
        public static string When(DateTime time, DateTime now)
        {
            int days = (now.Date - time.Date).Days;
            return days == 0 ? DMText.With($"오늘 {time:HH:mm}")
                : days == 1 ? DMText.With($"어제 {time:HH:mm}")
                : time.Year == now.Year ? DMText.With($"{time.Month}월 {time.Day}일") : DMText.With($"{time.Year}년 {time.Month}월 {time.Day}일");
        }
    }
}
