using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The long cloth on a rod that the main menu lies on. What is put into it is sewn onto the cloth. <see cref="Unroll"/>: the
    /// cloth hangs rolled up under the rod, falls out of the roll like a real one (<see cref="DMClothSheet"/>), and swings until it
    /// is still, with all that is sewn on; any press or arrow key while it falls finishes it at once.
    /// While it does, its screen (the class "cloth-screen") has the class "menu-unrolling", for what comes last (the name tag). Pictures and sizes:
    /// ".menu-banner" in UI_OutGame.uss, weight and times: UI_Motion.uss.
    /// </summary>
    [UxmlElement]
    public partial class DMMenuBanner : VisualElement
    {
        const string Unrolling = "menu-unrolling";
        const string ScreenClass = "cloth-screen";
        const long FrameMs = 16;
        /// <summary>The last of its swinging fades within this, so that it ends just where it was laid out.</summary>
        const float CalmMs = 600f;

        static readonly CustomStyleProperty<float> Wait = new CustomStyleProperty<float>("--unroll-wait");
        static readonly CustomStyleProperty<float> SwingTime = new CustomStyleProperty<float>("--cloth-swing-ms");
        static readonly CustomStyleProperty<float> Gravity = new CustomStyleProperty<float>("--cloth-gravity");
        static readonly CustomStyleProperty<float> Air = new CustomStyleProperty<float>("--cloth-air");
        static readonly CustomStyleProperty<float> Flick = new CustomStyleProperty<float>("--cloth-flick");
        static readonly CustomStyleProperty<float> Dip = new CustomStyleProperty<float>("--cloth-dip");

        // The window cuts off what still is in the roll: it is moved up by that much, and the cloth in it down again. So
        // nothing is laid out anew on the way, and every button already is where it will be.
        readonly VisualElement window = Part("menu-banner-window");
        readonly VisualElement hanging = Part("menu-banner-hanging");
        readonly VisualElement cloth = Part("menu-banner-cloth");
        readonly VisualElement roll = Part("menu-banner-roll");
        readonly DMClothRoll turning;
        readonly DMClothDrawing drawing;
        readonly DMClothDrawing rollShadow;
        readonly List<VisualElement> sewnOn = new List<VisualElement>();
        IVisualElementScheduledItem running;
        DMClothSheet sheet;
        DMClothSheet.Feel feel;
        float waitMs;
        float swingMs;
        float since;
        float last;
        float outSince;

        public override VisualElement contentContainer => cloth;
        public bool IsUnrolling { get; private set; }

        VisualElement Screen
        {
            get
            {
                VisualElement above = parent;
                while (above != null && !above.ClassListContains(ScreenClass))
                {
                    above = above.parent;
                }
                return above;
            }
        }

        public DMMenuBanner()
        {
            AddToClassList("menu-banner");
            hanging.Add(Part("menu-banner-shadow"));
            hanging.Add(drawing = new DMClothDrawing(cloth, shade: false));
            hanging.Add(cloth);
            hanging.Add(rollShadow = new DMClothDrawing(cloth, shade: true));
            window.Add(hanging);
            roll.Add(turning = new DMClothRoll(cloth));
            hierarchy.Add(window);
            hierarchy.Add(roll);
            hierarchy.Add(Part("menu-banner-rod"));
            foreach (string side in new[] { "menu-banner-cord--left", "menu-banner-cord--right" })
            {
                VisualElement cord = Part("menu-banner-cord");
                cord.AddToClassList(side);
                hierarchy.Add(cord);
            }
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
            RegisterCallback<AttachToPanelEvent>(OnAttached);
            RegisterCallback<DetachFromPanelEvent>(OnDetached);
        }

        /// <summary>From rolled up to all the way down. With "reduce motion" it simply hangs there.</summary>
        public void Unroll()
        {
            Finish();
            if (DMSettings.Current.reduceMotion)
            {
                return;
            }
            IsUnrolling = true;
            since = -1f;
            Screen?.AddToClassList(Unrolling);
            running ??= schedule.Execute(Run).Every(FrameMs);
            running.Resume();
            ShowRolledUp(0f, 0f);
        }

        /// <summary>Hangs there whole and still, whatever it was doing.</summary>
        public void Finish()
        {
            running?.Pause();
            sheet = null;
            style.translate = StyleKeyword.Null;
            LetGo();
            cloth.style.unityBackgroundImageTintColor = StyleKeyword.Null;
            drawing.Show(null, 0f);
            rollShadow.Show(null, 0f);
            foreach (VisualElement sewn in sewnOn)
            {
                sewn.style.translate = StyleKeyword.Null;
                sewn.style.rotate = StyleKeyword.Null;
            }
            sewnOn.Clear();
        }

        /// <summary>All of it is out of the roll: what hangs below it may come.</summary>
        void LetGo()
        {
            IsUnrolling = false;
            Screen?.RemoveFromClassList(Unrolling);
            window.style.translate = StyleKeyword.Null;
            hanging.style.translate = StyleKeyword.Null;
            roll.style.opacity = StyleKeyword.Null;
        }

        void Run()
        {
            if (!(cloth.layout.height > 0f))
            {
                return;
            }
            float now = Time.realtimeSinceStartup;
            if (since < 0f)
            {
                since = last = now;
            }
            float passed = now - last;
            last = now;
            if ((now - since) * 1000f < waitMs)
            {
                ShowRolledUp(0f, 0f);
                return;
            }
            if (sheet == null)
            {
                sheet = new DMClothSheet(cloth.layout.width, cloth.layout.height, feel);
                // From here on the drawing shows it, bent.
                cloth.style.unityBackgroundImageTintColor = Color.clear;
                this.Query<DMMenuLine>().ForEach(sewnOn.Add);
                this.Query(className: "game-logo").ForEach(sewnOn.Add);
            }
            sheet.Move(passed);
            if (IsUnrolling && sheet.Out >= 1f)
            {
                LetGo();
                outSince = now;
            }
            float bent = IsUnrolling ? 1f : 1f - Mathf.SmoothStep(0f, 1f, ((now - outSince) * 1000f - swingMs) / CalmMs);
            if (bent <= 0f)
            {
                Finish();
                return;
            }
            Vector2 size = cloth.layout.size;
            if (IsUnrolling)
            {
                ShowRolledUp(sheet.Out, DMClothDrawing.Seen(sheet, size, 0.5f, sheet.Out, bent).y);
            }
            style.translate = new Translate(0f, sheet.RodDown * bent);
            drawing.Show(sheet, bent);
            rollShadow.Show(sheet, bent);
            foreach (VisualElement sewn in sewnOn)
            {
                Carry(sewn, size, bent);
            }
            this.Q<DMMenuPin>()?.Follow();
        }

        /// <summary>Takes something along with the spot of the cloth it is sewn to.</summary>
        void Carry(VisualElement sewn, Vector2 size, float bent)
        {
            Vector2 at = sewn.parent.ChangeCoordinatesTo(cloth, sewn.layout.center);
            float half = sewn.layout.width * 0.5f / size.x, across = at.x / size.x, down = at.y / size.y;
            if (down > sheet.Out)
            {
                // Still in the roll. It stays where it will come out, for the eye as for the mouse.
                return;
            }
            Vector2 leftEnd = DMClothDrawing.Seen(sheet, size, across - half, down, bent);
            Vector2 rightEnd = DMClothDrawing.Seen(sheet, size, across + half, down, bent);
            Vector2 moved = (leftEnd + rightEnd) * 0.5f - at;
            sewn.style.translate = new Translate(moved.x, moved.y);
            sewn.style.rotate = new Rotate(Angle.Radians(Mathf.Atan2(rightEnd.y - leftEnd.y, rightEnd.x - leftEnd.x)));
        }

        /// <param name="part">How much of the cloth is out of the roll, 0..1.</param>
        /// <param name="edge">How far down the cloth that is, as it is seen.</param>
        void ShowRolledUp(float part, float edge)
        {
            float whole = window.layout.height;
            float hidden = whole > 0f ? whole - Mathf.Min(edge, whole) : 0f;
            window.style.translate = whole > 0f ? new Translate(0f, -hidden) : new Translate(0f, Length.Percent(-100f));
            hanging.style.translate = whole > 0f ? new Translate(0f, hidden) : new Translate(0f, Length.Percent(100f));
            // As much cloth as is still in it: its thickness goes with the root of that, down to
            // nothing at the end. It hangs under the rod at first, and
            // soon has the edge of the cloth behind its middle, so that it always covers the cut.
            float thick = Mathf.Sqrt(1f - part);
            float above = roll.layout.height * thick * 0.5f * Mathf.Clamp01(part * 5f);
            roll.style.translate = new Translate(0f, edge - above);
            roll.style.scale = new Scale(new Vector2(1f, thick));
            turning.Turn(part, thick);
            roll.style.opacity = 1f;
        }

        void OnStyle(CustomStyleResolvedEvent e)
        {
            e.customStyle.TryGetValue(Wait, out waitMs);
            e.customStyle.TryGetValue(SwingTime, out swingMs);
            e.customStyle.TryGetValue(Gravity, out feel.Gravity);
            e.customStyle.TryGetValue(Air, out feel.Air);
            e.customStyle.TryGetValue(Flick, out feel.Flick);
            e.customStyle.TryGetValue(Dip, out feel.Dip);
        }

        void OnAttached(AttachToPanelEvent e)
        {
            VisualElement top = e.destinationPanel.visualTree;
            top.RegisterCallback<PointerDownEvent>(OnPressed, TrickleDown.TrickleDown);
            top.RegisterCallback<NavigationMoveEvent>(OnPressed, TrickleDown.TrickleDown);
            top.RegisterCallback<NavigationSubmitEvent>(OnPressed, TrickleDown.TrickleDown);
        }

        void OnDetached(DetachFromPanelEvent e)
        {
            VisualElement top = e.originPanel.visualTree;
            top.UnregisterCallback<PointerDownEvent>(OnPressed, TrickleDown.TrickleDown);
            top.UnregisterCallback<NavigationMoveEvent>(OnPressed, TrickleDown.TrickleDown);
            top.UnregisterCallback<NavigationSubmitEvent>(OnPressed, TrickleDown.TrickleDown);
        }

        void OnPressed(EventBase _)
        {
            // Not before the first frame of it: that press is the one that opened the menu.
            if (IsUnrolling && since >= 0f)
            {
                Finish();
            }
        }

        static VisualElement Part(string className)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.AddToClassList(className);
            return part;
        }
    }
}
