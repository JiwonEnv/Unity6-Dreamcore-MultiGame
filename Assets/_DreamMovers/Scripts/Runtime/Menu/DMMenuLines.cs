using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// A list of cloth buttons (<see cref="DMMenuLine"/>) of which one is always chosen: the one under the mouse or with the
    /// keyboard. The chosen one lights up; a moment later the pin (<see cref="DMMenuPin"/>) is stuck into it.
    /// Usable in UI Builder under Project > DreamMovers.
    /// </summary>
    [UxmlElement]
    public partial class DMMenuLines : VisualElement
    {
        readonly List<DMMenuLine> lines = new List<DMMenuLine>();
        readonly DMMenuPin pin = new DMMenuPin();
        DMMenuLine chosen;

        /// <summary>The button of the line that is lit.</summary>
        public Button Chosen => chosen?.Button;
        public DMMenuPin Pin => pin;

        public DMMenuLines()
        {
            AddToClassList("menu-lines");
            RegisterCallbackOnce<AttachToPanelEvent>(_ => Bind());
        }

        /// <summary>As if the chosen line was clicked.</summary>
        public void Press()
        {
            if (Chosen == null || !Chosen.enabledInHierarchy)
            {
                return;
            }
            using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
            submit.target = Chosen;
            Chosen.SendEvent(submit);
        }

        void Bind()
        {
            this.Query<DMMenuLine>().ToList(lines);
            foreach (DMMenuLine line in lines)
            {
                line.RegisterCallback<PointerEnterEvent>(_ => OnPointer(line));
                line.RegisterCallback<FocusInEvent>(_ => Choose(line));
            }
            // Over all of them.
            Add(pin);
            if (lines.Count > 0)
            {
                // Lit from the start; the pin waits until somebody chooses.
                Light(lines[0]);
            }
        }

        void OnPointer(DMMenuLine line)
        {
            Choose(line);
            // Enter must press the line that is lit, not the one the keyboard was on before.
            if (focusController?.focusedElement is Button focused && focused != line.Button && lines.Exists(l => l.Button == focused))
            {
                line.Button.Focus();
            }
        }

        void Choose(DMMenuLine line)
        {
            Light(line);
            pin.StickInto(line);
        }

        void Light(DMMenuLine line)
        {
            chosen?.SetLit(false);
            chosen = line;
            chosen.SetLit(true);
        }
    }
}
