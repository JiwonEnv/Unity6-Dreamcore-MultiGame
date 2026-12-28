using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// One place on the screen where something may be said: a key and what it does here, or only words. Whoever has something
    /// to say says it every frame between <see cref="Begin"/> and <see cref="End"/>; nobody did, and it goes away. So no
    /// one has to remember to take a line down.
    /// </summary>
    [UxmlElement]
    public partial class DMPromptLine : VisualElement
    {
        readonly Label key;
        readonly Label words;
        readonly DMKeyHints hints = new DMKeyHints();
        DMPromptTone tone;
        bool said;

        public DMPromptLine()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("prompt-line");
            key = new Label { pickingMode = PickingMode.Ignore };
            key.AddToClassList("dm-key");
            words = new Label { pickingMode = PickingMode.Ignore };
            words.AddToClassList("prompt-text");
            Add(key);
            Add(words);
            Add(hints);
            style.display = DisplayStyle.None;
        }

        /// <summary>What it says, or null while it is away.</summary>
        public string Words => !DMMotion.IsShown(this) ? null : hints.Shown.Count > 0 ? hints.Text : words.text;

        public void Begin() => said = false;

        public void Say(string text, DMPromptTone newTone = DMPromptTone.Plain) => Say(null, text, newTone);

        /// <param name="keyName">The key to press for it; null when there is nothing to press.</param>
        /// <param name="pressed">That key is down now: it is seen going in.</param>
        public void Say(string keyName, string text, DMPromptTone newTone = DMPromptTone.Plain, bool pressed = false)
        {
            said = true;
            if (hints.Shown.Count > 0)
            {
                hints.Set(NoKeys);
                words.style.display = DisplayStyle.Flex;
            }
            if (words.text != text)
            {
                words.text = text;
            }
            key.style.display = keyName != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (keyName != null && key.text != keyName)
            {
                key.text = keyName;
            }
            key.EnableInClassList("dm-key--down", pressed);
            if (tone != newTone)
            {
                tone = newTone;
                EnableInClassList("prompt-line--warn", tone == DMPromptTone.Warn);
                EnableInClassList("prompt-line--good", tone == DMPromptTone.Good);
            }
        }

        static readonly List<DMKeyHint> NoKeys = new List<DMKeyHint>();

        /// <summary>Several keys at once instead of a sentence.</summary>
        public void Say(List<DMKeyHint> keys)
        {
            if (keys.Count == 0)
            {
                return;
            }
            said = true;
            key.style.display = DisplayStyle.None;
            words.style.display = DisplayStyle.None;
            hints.Set(keys);
        }

        public bool IsSaid => said;

        public void End() => DMMotion.Show(this, said);
    }
}
