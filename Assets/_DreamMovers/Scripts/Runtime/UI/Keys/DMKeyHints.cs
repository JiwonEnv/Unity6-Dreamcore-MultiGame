using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Several keys and what each does: a bright box for the key, a word or two beside it. Beside each other, or one under the
    /// other with the class "dm-keys--list". The looks are in UI_Common.uss.
    /// </summary>
    [UxmlElement]
    public partial class DMKeyHints : VisualElement
    {
        sealed class Row : VisualElement
        {
            readonly Label key = Cap();
            readonly Label with = Cap();
            readonly Label words = new Label { pickingMode = PickingMode.Ignore };
            DMKeyHint hint;

            public Row()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("dm-key-hint");
                words.AddToClassList("dm-key-words");
                Add(key);
                Add(with);
                Add(words);
            }

            static Label Cap()
            {
                var cap = new Label { pickingMode = PickingMode.Ignore };
                cap.AddToClassList("dm-key");
                return cap;
            }

            public void Set(DMKeyHint now)
            {
                hint = now;
                key.text = now.Key;
                with.text = now.With ?? string.Empty;
                with.style.display = now.With != null ? DisplayStyle.Flex : DisplayStyle.None;
                words.text = now.Words;
            }

            public void Tick() => key.EnableInClassList("dm-key--down", hint.Action != null && hint.Action.IsPressed());
        }

        readonly List<Row> rows = new List<Row>();
        readonly List<DMKeyHint> shown = new List<DMKeyHint>();

        public DMKeyHints()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("dm-keys");
            style.display = DisplayStyle.None;
        }

        public IReadOnlyList<DMKeyHint> Shown => shown;

        /// <summary>Everything it says, in one line (tests).</summary>
        public string Text => string.Join(" · ", shown);

        /// <summary>Every frame if you like: only what is new is written. Nothing in the list: it is gone.</summary>
        public void Set(List<DMKeyHint> hints)
        {
            if (!IsNew(hints))
            {
                Tick();
                return;
            }
            shown.Clear();
            shown.AddRange(hints);
            while (rows.Count < shown.Count)
            {
                var row = new Row();
                rows.Add(row);
                Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].style.display = i < shown.Count ? DisplayStyle.Flex : DisplayStyle.None;
                if (i < shown.Count)
                {
                    rows[i].Set(shown[i]);
                }
            }
            style.display = shown.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            Tick();
        }

        /// <summary>Shows which of the keys are down now.</summary>
        public void Tick()
        {
            for (int i = 0; i < shown.Count; i++)
            {
                rows[i].Tick();
            }
        }

        bool IsNew(List<DMKeyHint> hints)
        {
            if (hints.Count != shown.Count)
            {
                return true;
            }
            for (int i = 0; i < hints.Count; i++)
            {
                if (!hints[i].Equals(shown[i]))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
