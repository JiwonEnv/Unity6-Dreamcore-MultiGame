using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Part: draws what the players point at (<see cref="DMPointer"/>), through walls too. Sits next to a UIDocument whose layout
    /// has a "point-marks" layer (UI_Friends.uxml); without this component nothing is drawn.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMPointMarks : MonoBehaviour
    {
        readonly List<DMPointMark> marks = new List<DMPointMark>();
        VisualElement layer;

        /// <summary>How many are up now.</summary>
        public int ShownCount { get; private set; }

        void OnEnable()
        {
            layer = GetComponent<UIDocument>().rootVisualElement.Q("point-marks");
            marks.Clear();
        }

        // After the camera has moved.
        void LateUpdate()
        {
            ShownCount = 0;
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            if (layer != null && layer.panel != null && view != null && view.enabled && !menu && !DMStationScreens.IsAnyOpen)
            {
                foreach (DMDoll doll in DMDoll.All)
                {
                    DMPointer pointer = doll != null ? doll.Pointer : null;
                    if (pointer != null && pointer.Pointed != null)
                    {
                        if (ShownCount == marks.Count)
                        {
                            marks.Add(new DMPointMark());
                            layer.Add(marks[ShownCount]);
                        }
                        marks[ShownCount++].Show(pointer.Pointed, NameOf(doll), pointer.Settings, view);
                    }
                }
            }
            for (int i = ShownCount; i < marks.Count; i++)
            {
                marks[i].style.display = DisplayStyle.None;
            }
        }

        /// <summary>Empty for one's own.</summary>
        static string NameOf(DMDoll doll) =>
            !doll.IsOwner && DMGameState.Instance != null && DMGameState.Instance.TryGetPlayer(doll.OwnerClientId, out DMPlayerEntry entry) ? entry.Name.ToString() : string.Empty;
    }
}
