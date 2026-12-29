using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// A cloth label behind the chosen line of a list. Put it into the list (UI Builder: Project > DreamMovers) before the
    /// buttons with the class "menu-item": it slides to the one under the mouse or with the keyboard, and is sewn on there.
    /// The mouse presses a line with as many clicks as "clicks" says; Enter and the gamepad press it at once. Colors: UI_Palette.uss (--dm-tag…), times:
    /// UI_Motion.uss, size and room at the sides: ".menu-tag" in UI_OutGame.uss.
    /// </summary>
    [UxmlElement]
    public partial class DMMenuTag : VisualElement
    {
        const string Tagged = "menu-tagged";
        const string OnLine = "menu-item--on";
        const string PlacedNow = "menu-tag--placed-now";
        const string Pressed = "menu-tag--pressed";
        const long NextFrameMs = 16;

        // The drawing, as parts of the label's height (button) and in px (thread).
        const float ButtonSize = 0.24f;
        const float LargestButton = 20f;
        const float HoleSize = 5f;
        const float HoleFromRight = 24f;
        const float ThreadWidth = 4f;
        const int ThreadPieces = 24;

        static readonly CustomStyleProperty<Color> HoleColor = new CustomStyleProperty<Color>("--dm-tag-hole-color");
        static readonly CustomStyleProperty<Color> ThreadColor = new CustomStyleProperty<Color>("--dm-tag-thread-color");
        static readonly CustomStyleProperty<Color> SeamColor = new CustomStyleProperty<Color>("--dm-tag-seam-color");
        static readonly CustomStyleProperty<float> Step = new CustomStyleProperty<float>("--dm-tag-step");

        readonly DMStitchBorder stitch = new DMStitchBorder { pickingMode = PickingMode.Ignore };
        readonly List<Button> lines = new List<Button>();
        Color hole = Color.black;
        Color thread = Color.red;
        Color seam = Color.red;
        float stepMs;
        bool placed;

        /// <summary>How many clicks press a line: 1, or 2 so that the first only chooses it.</summary>
        [UxmlAttribute("clicks")]
        public int Clicks { get; set; } = 1;

        /// <summary>The line it is on.</summary>
        public Button Chosen { get; private set; }

        public DMMenuTag()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("menu-tag");
            AddToClassList(PlacedNow);
            stitch.AddToClassList("menu-tag-stitch");
            Add(stitch);
            stitch.SewnOn += MarkDirtyRepaint;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
            RegisterCallbackOnce<AttachToPanelEvent>(_ => Bind());
            RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        /// <summary>The screen just opened: the lines come in one after another. The label stays on the line it was on.</summary>
        public void Open()
        {
            for (int i = 0; i < lines.Count; i++)
            {
                DMMotion.Enter(lines[i], (long)(stepMs * i));
            }
            stitch.Sew();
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
            // The ScrollView itself: styles do not see a class on the container inside it.
            VisualElement list = parent;
            list.AddToClassList(Tagged);
            list.Query<Button>(className: "menu-item").ForEach(line =>
            {
                lines.Add(line);
                line.clickable.activators.Clear();
                line.clickable.activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse, clickCount = Clicks });
                line.RegisterCallback<PointerEnterEvent>(_ => OnPointer(line));
                line.RegisterCallback<FocusInEvent>(_ => Choose(line));
                line.RegisterCallback<GeometryChangedEvent>(_ => Place());
                line.RegisterCallback<PointerDownEvent>(_ => AddToClassList(Pressed), TrickleDown.TrickleDown);
                line.RegisterCallback<PointerUpEvent>(_ => RemoveFromClassList(Pressed), TrickleDown.TrickleDown);
                line.RegisterCallback<PointerCaptureOutEvent>(_ => RemoveFromClassList(Pressed));
            });
            if (lines.Count > 0)
            {
                Choose(lines[0]);
            }
        }

        void OnPointer(Button line)
        {
            Choose(line);
            // Enter must press the line that is marked, not the one the keyboard was on before.
            if (focusController?.focusedElement is Button focused && focused != line && lines.Contains(focused))
            {
                line.Focus();
            }
        }

        void Choose(Button line)
        {
            if (line == Chosen)
            {
                return;
            }
            if (Chosen != null)
            {
                Chosen.RemoveFromClassList(OnLine);
                Chosen.style.paddingLeft = StyleKeyword.Null;
            }
            Chosen = line;
            Chosen.AddToClassList(OnLine);
            Place();
            stitch.Sew();
        }

        /// <summary>Around the words of the chosen line, with room for the button on the left and the hole on the right.</summary>
        void Place()
        {
            if (Chosen == null || !(Chosen.layout.height > 0f) || float.IsNaN(layout.x))
            {
                return;
            }
            float words = Chosen.MeasureTextSize(Chosen.text, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).x;
            style.width = resolvedStyle.paddingLeft + words + resolvedStyle.paddingRight;
            style.height = Chosen.layout.height;
            style.translate = new Translate(0f, Chosen.layout.y);
            Chosen.style.paddingLeft = resolvedStyle.paddingLeft + layout.x - Chosen.layout.x - Chosen.resolvedStyle.borderLeftWidth;
            if (!placed)
            {
                // The first time it is simply there.
                placed = true;
                schedule.Execute(() => RemoveFromClassList(PlacedNow)).StartingIn(NextFrameMs);
            }
        }

        void OnStyle(CustomStyleResolvedEvent e)
        {
            e.customStyle.TryGetValue(HoleColor, out hole);
            e.customStyle.TryGetValue(ThreadColor, out thread);
            e.customStyle.TryGetValue(SeamColor, out seam);
            e.customStyle.TryGetValue(Step, out stepMs);
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            if (!placed)
            {
                return;
            }
            Painter2D painter = context.painter2D;
            float middle = layout.height * 0.5f;
            painter.lineCap = LineCap.Round;

            // The button: a disc, its rim, and the thread crossed through it.
            float size = Mathf.Min(layout.height * ButtonSize, LargestButton);
            var button = new Vector2(resolvedStyle.paddingLeft * 0.54f, middle);
            Disc(painter, button, size, thread);
            painter.strokeColor = seam;
            painter.lineWidth = 2f;
            painter.BeginPath();
            painter.Arc(button, size * 0.7f, 0f, 360f);
            painter.Stroke();
            float cross = size * 0.25f;
            painter.strokeColor = resolvedStyle.backgroundColor;
            painter.lineWidth = size * 0.17f;
            painter.BeginPath();
            painter.MoveTo(button + new Vector2(-cross, -cross));
            painter.LineTo(button + new Vector2(cross, cross));
            painter.MoveTo(button + new Vector2(cross, -cross));
            painter.LineTo(button + new Vector2(-cross, cross));
            painter.Stroke();

            // The hole, and the thread that hangs out of it as far as it is sewn.
            var from = new Vector2(layout.width - HoleFromRight, middle);
            Disc(painter, from, HoleSize, hole);
            int pieces = Mathf.CeilToInt(ThreadPieces * stitch.Sewn);
            painter.strokeColor = thread;
            painter.lineWidth = ThreadWidth;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            painter.MoveTo(from);
            for (int i = 1; i <= pieces; i++)
            {
                painter.LineTo(from + Hang((float)i / ThreadPieces));
            }
            painter.Stroke();
        }

        static void Disc(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, 0f, 360f);
            painter.Fill();
        }

        /// <summary>A loose wave, 0..1 along it.</summary>
        static Vector2 Hang(float t) => new Vector2(138f * t, 14f * Mathf.Sin(t * Mathf.PI * 2f) * (1f - 0.4f * t) * -1f);
    }
}
