using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Part: shows what players say with the wheel (<see cref="DMQuickTalk"/>): over the head of whoever is in the picture, also behind
    /// a wall, and with the name in the corner of the friends. Sits next to a UIDocument whose layout has "talk-bubbles" and
    /// "talk-lines" (UI_Friends.uxml); without this component nothing is shown.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMTalkView : MonoBehaviour
    {
        class Line
        {
            public DMSaid Said;
            public Label Text;
            public VisualElement Bubble;
        }

        readonly List<Line> lines = new List<Line>();
        VisualElement bubbles;
        VisualElement corner;

        /// <summary>How many bubbles are in the picture now (tests).</summary>
        public int BubbleCount { get; private set; }

        void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            bubbles = root.Q("talk-bubbles");
            corner = root.Q("talk-lines");
            lines.Clear();
        }

        // After the camera has moved.
        void LateUpdate()
        {
            DMQuickTalk talk = DMQuickTalk.Instance;
            BubbleCount = 0;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                if (talk == null || !Contains(talk.Said, lines[i].Said))
                {
                    lines[i].Text.RemoveFromHierarchy();
                    lines[i].Bubble.RemoveFromHierarchy();
                    lines.RemoveAt(i);
                }
            }
            if (talk == null || bubbles == null || bubbles.panel == null)
            {
                return;
            }
            foreach (DMSaid said in talk.Said)
            {
                if (!lines.Exists(line => line.Said == said))
                {
                    lines.Add(Write(said));
                }
            }
            bool menu = (DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None) || DMStationScreens.IsAnyOpen;
            corner.style.display = menu ? DisplayStyle.None : DisplayStyle.Flex;
            bubbles.style.display = corner.style.display;
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            foreach (Line line in lines)
            {
                bool seen = !menu && view != null && Place(line, view);
                line.Bubble.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;
                BubbleCount += seen ? 1 : 0;
            }
        }

        static bool Contains(IReadOnlyList<DMSaid> all, DMSaid said)
        {
            foreach (DMSaid other in all)
            {
                if (other == said)
                {
                    return true;
                }
            }
            return false;
        }

        Line Write(DMSaid said)
        {
            string name = DMGameState.Instance != null && DMGameState.Instance.TryGetPlayer(said.Who, out DMPlayerEntry entry) ? entry.Name.ToString() : string.Empty;
            var text = new Label($"{name}: {said.Words}") { pickingMode = PickingMode.Ignore };
            text.AddToClassList("talk-line");
            corner.Add(text);
            DMMotion.Enter(text);
            // A holder of no size at the point; the words stand over it.
            var bubble = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
            bubble.AddToClassList("talk-anchor");
            var words = new Label(said.Words) { pickingMode = PickingMode.Ignore };
            words.AddToClassList("talk-bubble");
            bubble.Add(words);
            bubbles.Add(bubble);
            return new Line { Said = said, Text = text, Bubble = bubble };
        }

        /// <summary>False: not in the picture, or the player looks out of that head.</summary>
        bool Place(Line line, Camera view)
        {
            DMViewCamera camera = DMViewCamera.Instance;
            bool own = NetworkManager.Singleton != null && line.Said.Who == NetworkManager.Singleton.LocalClientId;
            bool watched = camera.Spectator.Watched != null && camera.Spectator.Watched.OwnerClientId == line.Said.Who;
            if ((own && camera.InOwnEyes) || watched || !line.Said.TryGetHead(out Vector3 head))
            {
                return false;
            }
            Vector3 seen = view.WorldToViewportPoint(head);
            if (seen.z < 0.05f || seen.x < 0f || seen.x > 1f || seen.y < 0f || seen.y > 1f)
            {
                return false;
            }
            Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(bubbles.panel, head, view);
            line.Bubble.style.translate = new Translate(at.x, at.y);
            return true;
        }
    }
}
