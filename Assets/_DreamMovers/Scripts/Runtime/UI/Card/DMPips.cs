using System.Collections.Generic;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// A small number to be seen, not read: that many little pictures in a row, the first ones changed ("dm-pip--on").
    /// What they look like is up to the style (UI_Common.uss: "pips--cracks", "pips--people").
    /// </summary>
    [UxmlElement]
    public partial class DMPips : VisualElement
    {
        /// <summary>Past this many a row says nothing at a glance any more.</summary>
        const int Most = 8;

        readonly List<VisualElement> pips = new List<VisualElement>();

        public DMPips()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("dm-pips");
        }

        public int On { get; private set; }
        public int Total { get; private set; }

        public void Set(int on, int total)
        {
            if (on == On && total == Total)
            {
                return;
            }
            bool changed = total == Total;
            On = on;
            Total = total;
            int count = total < Most ? total : Most;
            while (pips.Count < count)
            {
                var pip = new VisualElement { pickingMode = PickingMode.Ignore };
                pip.AddToClassList("dm-pip");
                pips.Add(pip);
                Add(pip);
            }
            for (int i = 0; i < pips.Count; i++)
            {
                bool lit = i < on;
                if (changed && lit && !pips[i].ClassListContains("dm-pip--on"))
                {
                    DMMotion.Pop(pips[i]);
                }
                pips[i].style.display = i < count ? DisplayStyle.Flex : DisplayStyle.None;
                pips[i].EnableInClassList("dm-pip--on", lit);
            }
        }
    }
}
