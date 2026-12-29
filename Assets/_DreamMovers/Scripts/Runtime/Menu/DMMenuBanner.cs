using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The long cloth on a rod that the main menu lies on. What is put into it is sewn onto the cloth. <see cref="Unroll"/>: the
    /// cloth hangs rolled up under the rod and runs down, and the roll gets thinner; any press or arrow key finishes it at once.
    /// While it does, its parent has the class "menu-unrolling", for what comes last (the name tag). Pictures and sizes:
    /// ".menu-banner" in UI_OutGame.uss, times: UI_Motion.uss.
    /// </summary>
    [UxmlElement]
    public partial class DMMenuBanner : VisualElement
    {
        const string Unrolling = "menu-unrolling";
        const long FrameMs = 16;
        /// <summary>The roll is gone over the last part of the way, where the cloth's two tips fall out of it.</summary>
        const float RollFadesFrom = 0.86f;

        static readonly CustomStyleProperty<float> Wait = new CustomStyleProperty<float>("--unroll-wait");
        static readonly CustomStyleProperty<float> UnrollTime = new CustomStyleProperty<float>("--unroll-time");
        static readonly CustomStyleProperty<float> Thinnest = new CustomStyleProperty<float>("--unroll-thinnest");

        // The window cuts off what still is in the roll: it is moved up by that much, and the cloth in it down again. So
        // nothing is laid out anew on the way, and every button already is where it will be.
        readonly VisualElement window = Part("menu-banner-window");
        readonly VisualElement hanging = Part("menu-banner-hanging");
        readonly VisualElement cloth = Part("menu-banner-cloth");
        readonly VisualElement roll = Part("menu-banner-roll");
        IVisualElementScheduledItem running;
        float waitMs;
        float unrollMs;
        float thinnest = 1f;
        float since;

        public override VisualElement contentContainer => cloth;
        public bool IsUnrolling { get; private set; }

        public DMMenuBanner()
        {
            AddToClassList("menu-banner");
            hanging.Add(Part("menu-banner-shadow"));
            hanging.Add(cloth);
            window.Add(hanging);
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
            if (DMSettings.Current.reduceMotion)
            {
                Finish();
                return;
            }
            IsUnrolling = true;
            since = -1f;
            parent.AddToClassList(Unrolling);
            Reveal(0f);
            running ??= schedule.Execute(Run).Every(FrameMs);
            running.Resume();
        }

        /// <summary>Hangs there whole, whatever it was doing.</summary>
        public void Finish()
        {
            running?.Pause();
            IsUnrolling = false;
            parent.RemoveFromClassList(Unrolling);
            window.style.translate = StyleKeyword.Null;
            hanging.style.translate = StyleKeyword.Null;
            roll.style.opacity = StyleKeyword.Null;
        }

        void Run()
        {
            if (!(window.layout.height > 0f))
            {
                return;
            }
            if (since < 0f)
            {
                since = Time.realtimeSinceStartup;
            }
            float ms = (Time.realtimeSinceStartup - since) * 1000f - waitMs;
            if (ms >= unrollMs)
            {
                Finish();
                DMMotion.Swing(hanging);
                return;
            }
            Reveal(Mathf.SmoothStep(0f, 1f, ms / unrollMs));
        }

        /// <param name="part">How much of the cloth is out of the roll, 0..1.</param>
        void Reveal(float part)
        {
            float hidden = 100f * (1f - part);
            window.style.translate = new Translate(0f, Length.Percent(-hidden));
            hanging.style.translate = new Translate(0f, Length.Percent(hidden));
            // Its upper edge on the lower edge of the cloth at first, its lower edge at the end: it always covers the cut.
            float thick = Mathf.Lerp(1f, thinnest, part);
            float down = window.layout.height > 0f ? part * (window.layout.height - roll.layout.height * thick) : 0f;
            roll.style.translate = new Translate(0f, down);
            roll.style.scale = new Scale(new Vector2(1f, thick));
            roll.style.opacity = Mathf.InverseLerp(1f, RollFadesFrom, part);
        }

        void OnStyle(CustomStyleResolvedEvent e)
        {
            e.customStyle.TryGetValue(Wait, out waitMs);
            e.customStyle.TryGetValue(UnrollTime, out unrollMs);
            e.customStyle.TryGetValue(Thinnest, out thinnest);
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
