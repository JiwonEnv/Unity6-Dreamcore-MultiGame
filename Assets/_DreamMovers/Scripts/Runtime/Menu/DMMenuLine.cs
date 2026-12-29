using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// One cloth button: put a Button into it. Behind the button's words lie, each a picture of its own, the shadow, the glow,
    /// the cloth, the lit cloth and the two sewn-on buttons. Pictures, sizes and room: ".menu-line" in UI_OutGame.uss.
    /// "menu-line--lilac" changes the color of its sewn-on buttons, "menu-line--small" is a less important line.
    /// </summary>
    [UxmlElement]
    public partial class DMMenuLine : VisualElement
    {
        const string Lit = "menu-line--on";
        const string Pressed = "menu-line--pressed";

        readonly VisualElement rightSewn;
        Button button;

        public Button Button => button ??= this.Q<Button>();

        public DMMenuLine()
        {
            AddToClassList("menu-line");
            Layer(this, "menu-line-shadow");
            Layer(this, "menu-line-glow");
            Layer(this, "menu-line-cloth");
            Layer(this, "menu-line-cloth-on");
            Sewn("menu-line-sewn--left");
            rightSewn = Sewn("menu-line-sewn--right");
            RegisterCallback<PointerDownEvent>(_ => AddToClassList(Pressed), TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(_ => RemoveFromClassList(Pressed), TrickleDown.TrickleDown);
            RegisterCallback<PointerCaptureOutEvent>(_ => RemoveFromClassList(Pressed), TrickleDown.TrickleDown);
        }

        public void SetLit(bool lit) => EnableInClassList(Lit, lit);

        /// <summary>The middle of the right sewn-on button, as a place in another element.</summary>
        public Vector2 PlaceForPin(VisualElement seenFrom) => rightSewn.ChangeCoordinatesTo(seenFrom, rightSewn.contentRect.center);

        VisualElement Sewn(string side)
        {
            VisualElement sewn = Layer(this, "menu-line-sewn");
            sewn.AddToClassList(side);
            Layer(sewn, "menu-line-sewn-on");
            return sewn;
        }

        static VisualElement Layer(VisualElement on, string className)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.AddToClassList(className);
            on.Add(layer);
            return layer;
        }
    }
}
