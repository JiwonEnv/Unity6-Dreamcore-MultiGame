using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>One box of the bar at the bottom: its key, what is in it, how much is left. Its look is in UI_Hotbar.uss.</summary>
    public class DMHotbarSlot : VisualElement
    {
        const float PopSeconds = 0.12f;
        const float ShakeSeconds = 0.35f;

        readonly Label key = new Label();
        readonly VisualElement icon = new VisualElement();
        readonly DMItemGlyph glyph = new DMItemGlyph();
        readonly Label word = new Label();
        readonly Label count = new Label();
        float popUntil;
        int shownCount = -1;

        /// <summary>What it says instead of a picture, and its number (tests).</summary>
        public string Word => word.text;
        public string Count => count.text;
        public string Key => key.text;

        public DMHotbarSlot()
        {
            AddToClassList("slot");
            icon.AddToClassList("slot-icon");
            glyph.AddToClassList("slot-glyph");
            word.AddToClassList("slot-word");
            count.AddToClassList("slot-count");
            key.AddToClassList("slot-key");
            Add(icon);
            Add(glyph);
            Add(word);
            Add(count);
            Add(key);
            ShowNothing();
        }

        /// <summary>Its number becomes the large one over the box.</summary>
        public void Select(bool on) => EnableInClassList("slot--chosen", on);

        public void SetKey(string text)
        {
            Write(key, text);
            Show(key, !string.IsNullOrEmpty(text));
        }

        public void ShowNothing() => Fill(null, null, "");

        public void ShowTool(DMToolHudData data, string name, in DMToolHudState state, int uses)
        {
            Fill(data.icon, null, data.icon != null ? "" : name);
            // What it has of its own and what everyone shares: whichever ends first.
            int left = Mathf.Min(uses, data.showCount ? state.Left : int.MaxValue);
            bool counted = left != int.MaxValue;
            SetCount(counted ? left : -1, counted && left <= (left == uses ? 1 : data.lowAt));
            EnableInClassList("slot--spent", left == 0);
            float since = Time.time - state.RefusedAt;
            style.translate = new Translate(since >= 0f && since < ShakeSeconds ? Mathf.Sin(since * 60f) * 7f * (1f - since / ShakeSeconds) : 0f, 0f);
        }

        public void ShowAntique(DMValuable item)
        {
            Fill(null, item, "");
            SetCount(-1, false);
            EnableInClassList("slot--spent", false);
        }

        /// <param name="left">Dreams it still lasts, or 0 when it does not wear.</param>
        public void ShowEquipment(Texture2D picture, string name, bool used, bool on)
        {
            Fill(picture, null, picture != null ? "" : name);
            SetCount(-1, false);
            EnableInClassList("slot--spent", used);
            EnableInClassList("slot--on", on);
        }

        void Fill(Texture2D picture, DMValuable item, string text)
        {
            Show(icon, picture != null);
            if (icon.style.backgroundImage.value.texture != picture)
            {
                icon.style.backgroundImage = new StyleBackground(picture);
            }
            Show(glyph, item != null);
            if (item != null)
            {
                glyph.Set(item);
            }
            Write(word, text);
            Show(word, text != "");
            bool empty = picture == null && item == null && text == "";
            EnableInClassList("slot--empty", empty);
            if (empty)
            {
                SetCount(-1, false);
                EnableInClassList("slot--spent", false);
                EnableInClassList("slot--on", false);
                style.translate = new Translate(0f, 0f);
            }
        }

        void SetCount(int now, bool low)
        {
            if (now != shownCount)
            {
                if (shownCount >= 0 && now >= 0)
                {
                    popUntil = Time.unscaledTime + PopSeconds;
                }
                shownCount = now;
                count.text = now >= 0 ? now.ToString() : "";
                Show(count, now >= 0);
            }
            count.EnableInClassList("slot-count--low", low);
            count.EnableInClassList("slot-count--pop", Time.unscaledTime < popUntil);
        }

        static void Write(Label label, string text)
        {
            if (label.text != text)
            {
                label.text = text;
            }
        }

        static void Show(VisualElement element, bool visible)
        {
            DisplayStyle wanted = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != wanted)
            {
                element.style.display = wanted;
            }
        }
    }
}
