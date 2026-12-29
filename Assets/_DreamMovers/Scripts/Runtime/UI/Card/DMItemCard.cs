using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The card of the thing in the hand or aimed at: name, price, how whole it is, who has to help, and the keys. Pictures
    /// where a picture will do, words for the rest. Elements by name in UI_Hud.uxml ("card-…"), looks in UI_Hud.uss.
    /// </summary>
    public class DMItemCard
    {
        const int GrabsToLearn = 3;
        const float KeysSeconds = 1f;

        /// <summary>Item grabs seen since the game was started; the grab key is only told to someone new.</summary>
        static int grabs;

        readonly VisualElement card;
        readonly VisualElement anchor;
        readonly Label name;
        readonly VisualElement task;
        readonly VisualElement worth;
        readonly Label value;
        readonly DMPips cracks;
        readonly Label sturdy;
        readonly VisualElement padding;
        readonly Label paddingCount;
        readonly VisualElement strap;
        readonly VisualElement calm;
        readonly VisualElement calmFill;
        readonly VisualElement heavy;
        readonly DMPips people;
        readonly Label peopleText;
        readonly Label pace;
        readonly Label quirk;
        readonly Label note;
        readonly DMKeyHints keys;
        readonly List<DMKeyHint> hints = new List<DMKeyHint>();

        int shown;
        float keysAt = -10f;
        bool wasHeld;

        /// <summary>What it tells about now, or null.</summary>
        public DMValuable Item { get; private set; }

        public DMItemCard(VisualElement root)
        {
            card = root.Q("card");
            anchor = card.parent;
            name = root.Q<Label>("card-name");
            task = root.Q("card-task");
            worth = root.Q("card-worth");
            value = root.Q<Label>("card-value");
            cracks = root.Q<DMPips>("card-cracks");
            sturdy = root.Q<Label>("card-sturdy");
            padding = root.Q("card-padding");
            paddingCount = root.Q<Label>("card-padding-count");
            strap = root.Q("card-strap");
            calm = root.Q("card-calm");
            calmFill = root.Q("card-calm-fill");
            heavy = root.Q("card-heavy");
            people = root.Q<DMPips>("card-people");
            peopleText = root.Q<Label>("card-people-text");
            pace = root.Q<Label>("card-pace");
            quirk = root.Q<Label>("card-quirk");
            note = root.Q<Label>("card-note");
            keys = root.Q<DMKeyHints>("card-keys");
        }

        static void Show(VisualElement element, bool visible)
        {
            DisplayStyle wanted = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != wanted)
            {
                element.style.display = wanted;
            }
        }

        static void Say(Label label, string text)
        {
            Show(label, !string.IsNullOrEmpty(text));
            label.text = text ?? string.Empty;
        }

        public void Update()
        {
            DMDoll doll = DMDoll.Local;
            DMValuable item = doll != null ? doll.Grab.HeldValuable : null;
            bool held = item != null;
            if (held && !wasHeld)
            {
                grabs++;
            }
            wasHeld = held;
            // The slot of what is in the hand says all about it (DMHotbar): the card is for what the player looks at beside it.
            bool armed = item is IDMHandTool || (doll != null && doll.Pocket != null && doll.Pocket.InHand != null);
            if (doll != null && (!held || armed))
            {
                held = false;
                item = doll.Grab.TraceForValuable();
            }
            anchor.EnableInClassList("card-anchor--held", held);
            anchor.EnableInClassList("card-anchor--armed", armed);
            keys.EnableInClassList("dm-keys--list", held);
            Item = item;
            Show(card, item != null);
            if (item == null)
            {
                shown = 0;
                return;
            }
            keys.Tick();
            bool wanted = DMGameState.Instance.Wants(item);
            // Percent of the usual speed under it.
            int speed = held ? Mathf.RoundToInt(doll.Grab.WalkScale * 100f) : 100;
            bool letGo = held && IsOverMusicBox(item);
            item.TryGetComponent(out IDMCardNote part);
            // Everything the card shows, in one number: rewritten only when one of them changes.
            int now = System.HashCode.Combine(item.GetInstanceID(), item.CurrentValue, item.Cracks, item.NumHolders, held, item.ShowsPrice, System.HashCode.Combine(item.Padding, item.IsStrapped, wanted, armed, item.IsScared ? 1f + item.Fear.Calm : 0f, letGo, DMLastInput.IsPad ? -speed : speed, System.HashCode.Combine(item.Quirk, part != null ? part.CardNoteState : 0)));
            // The keys can be changed in the settings: looked up once a second, not every frame.
            if (now == shown && Time.unscaledTime - keysAt < KeysSeconds)
            {
                return;
            }
            shown = now;
            keysAt = Time.unscaledTime;
            bool ball = item is DMCottonBall;
            name.text = ball ? item.DisplayName : item.Title;
            Show(task, wanted && !ball);
            TellWorth(item, !ball && item.ShowsPrice);
            TellWeight(item, item.PeopleNeeded(doll.Grab.MaxLiftKg), speed);
            Say(quirk, item.Quirk != null ? DMText.Of(item.Quirk.effect) : null);
            string own = part?.CardNote;
            Say(note, own ?? NoteOn(item, ball, held, armed, letGo));
            note.EnableInClassList("card-note--now", letGo);
            note.EnableInClassList("card-note--bad", own != null && part.IsCardNoteUrgent);
            hints.Clear();
            if (DMSettings.Current.showKeyHints && !letGo)
            {
                AddKeys(doll, item, held, armed);
            }
            keys.Set(hints);
        }

        void TellWorth(DMValuable item, bool priced)
        {
            Show(worth, priced);
            Show(calm, item.IsScared);
            if (item.IsScared)
            {
                calmFill.style.width = Length.Percent(item.Fear.Calm * 100f);
            }
            if (!priced)
            {
                return;
            }
            value.text = item.CurrentValue.ToString("N0");
            bool breaks = item.MaxCracks > 0 && !item.IsSturdy;
            Show(cracks, breaks);
            cracks.Set(item.Cracks, item.MaxCracks);
            Show(sturdy, item.MaxCracks > 0 && item.IsSturdy);
            Show(padding, item.Padding > 0);
            paddingCount.text = item.Padding.ToString();
            Show(strap, item.IsStrapped);
        }

        /// <summary>Told up front: that one of them cannot lift it alone, and how slowly it goes.</summary>
        void TellWeight(DMValuable item, int needed, int speed)
        {
            bool together = needed > 1;
            Show(heavy, together || speed < 100);
            Show(people, together);
            people.Set(Mathf.Min(item.NumHolders, needed), needed);
            Say(peopleText, together ? DMText.With($"{needed}명이 함께 들기") : null);
            heavy.EnableInClassList("card-heavy--enough", together && item.NumHolders >= needed);
            Say(pace, speed < 100 ? DMText.With($"걸음 {speed}%") : null);
        }

        static string NoteOn(DMValuable item, bool ball, bool held, bool armed, bool letGo)
        {
            if (letGo)
            {
                string who = item.NumHolders > 1 ? DMText.Of("모두 손을 놓으면") : DMText.Of("손을 놓으면");
                return ball ? DMText.With($"{who} 다시 일어난다") : DMText.With($"{who} 납품된다");
            }
            if (ball)
            {
                return DMText.Of("오르골에 놓으면 다시 일어난다");
            }
            if (item.IsScared && !armed)
            {
                return DMText.Of("자장가 태엽통으로 달래면 정화된다. 그 전에 깨지면 겁이 터진다");
            }
            // Until the first delivery: where it goes.
            return held && item.CanExtract && !DMHudMoments.SawDelivery ? DMText.Of("현관 홀의 오르골 위에 놓으면 납품") : null;
        }

        void AddKeys(DMDoll doll, DMValuable item, bool held, bool armed)
        {
            bool fits = doll.Pocket != null && doll.Pocket.Settings.Fits(item);
            if (held)
            {
                DMHandKeys.AddHeld(hints, doll, item);
            }
            else if (armed)
            {
                // With something in the hand the grab button is for that.
                if (item.IsScared && doll.Grab.HeldTool is DMPurifier)
                {
                    // Not while the bar at the bottom still tells the same about the box.
                    if (DMHotbar.Instance == null || DMHotbar.Instance.Line.Length == 0)
                    {
                        hints.Add(DMHandKeys.Soothe);
                    }
                }
                else if (fits)
                {
                    hints.Add(DMHandKeys.Store);
                }
            }
            else if (item is IDMHandTool)
            {
                hints.Add(DMHandKeys.Take);
            }
            else if (fits || grabs < GrabsToLearn)
            {
                hints.Add(DMHandKeys.Grab);
                if (fits)
                {
                    hints.Add(DMHandKeys.Store);
                }
            }
        }

        /// <summary>Held where it would count: only letting go is missing.</summary>
        static bool IsOverMusicBox(DMValuable item) =>
            item.CanExtract && DMExtractionZone.Instance != null && DMExtractionZone.Instance.Contains(item.transform.position);
    }
}
