using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Keys in the layouts' own texts: write {back} or {Jump} in the UXML and the key of the device in use stands there,
    /// "Esc" or the picture of a button. Also puts "dm-pad" on the panel while a gamepad is used, for what looks different
    /// then ("dm-only-keys" and "dm-only-pad" show in one of the two). Screens join through <see cref="DMScreenScale.Attach"/>.
    /// </summary>
    public static class DMKeyText
    {
        const string PadClass = "dm-pad";

        static readonly Dictionary<TextElement, string> written = new Dictionary<TextElement, string>();
        static readonly HashSet<VisualElement> panels = new HashSet<VisualElement>();
        static readonly List<TextElement> gone = new List<TextElement>();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Listen()
        {
            written.Clear();
            panels.Clear();
            DMLastInput.Changed -= Refresh;
            DMLastInput.Changed += Refresh;
            // Another key was picked for something, or another look for the buttons.
            DMSettings.Changed -= Refresh;
            DMSettings.Changed += Refresh;
        }

        /// <summary>Every text under this one that names a key.</summary>
        public static void Add(VisualElement root)
        {
            root.Query<TextElement>().Where(e => e.text != null && e.text.Contains("{") && !written.ContainsKey(e)).ForEach(e =>
            {
                written[e] = e.text;
                Write(e);
            });
            if (root.panel != null)
            {
                panels.Add(root.panel.visualTree);
                root.panel.visualTree.EnableInClassList(PadClass, DMLastInput.IsPad);
            }
        }

        /// <summary>Another device, or another key for something.</summary>
        public static void Refresh()
        {
            foreach (VisualElement panel in panels)
            {
                panel.EnableInClassList(PadClass, DMLastInput.IsPad);
            }
            gone.Clear();
            foreach (TextElement element in written.Keys)
            {
                if (element.panel == null)
                {
                    gone.Add(element);
                }
                else
                {
                    Write(element);
                }
            }
            gone.ForEach(element => written.Remove(element));
        }

        static void Write(TextElement element)
        {
            string text = Fill(written[element]);
            if (element.text != text)
            {
                element.text = text;
            }
        }

        /// <summary>The text with its keys filled in.</summary>
        public static string Fill(string template)
        {
            int open;
            int from = 0;
            while ((open = template.IndexOf('{', from)) >= 0)
            {
                int close = template.IndexOf('}', open);
                if (close < 0)
                {
                    break;
                }
                string key = Key(template.Substring(open + 1, close - open - 1));
                template = template.Substring(0, open) + key + template.Substring(close + 1);
                from = open + key.Length;
            }
            return template;
        }

        static string Key(string name) => name switch
        {
            "back" => DMMenuKeys.BackName,
            "before" => DMMenuKeys.BeforeName,
            "next" => DMMenuKeys.NextName,
            "pause" => DMMenuKeys.PauseName,
            _ => Button(name),
        };

        /// <summary>{pad:buttonSouth} is that button; anything else is an action of <see cref="DMControls"/>.</summary>
        static string Button(string name)
        {
            const string pad = "pad:";
            if (name.StartsWith(pad, StringComparison.Ordinal))
            {
                return DMPadGlyphs.Of("<Gamepad>/" + name.Substring(pad.Length));
            }
            UnityEngine.InputSystem.InputAction action = DMControls.Map.FindAction(name);
            return action != null ? DMControls.KeyName(action) : "{" + name + "}";
        }
    }
}
