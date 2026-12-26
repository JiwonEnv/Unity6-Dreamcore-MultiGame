using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Part: the names players picked, over the other dolls' heads. Sits next to a UIDocument whose layout has a
    /// "name-tags" layer (UI_Friends.uxml); without this component there are just no names. Not over someone hiding, and
    /// not through walls or another friend: the name behind would read as the name of the one in front.
    /// Where two would lie over each other only the nearer one shows.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMNameTags : MonoBehaviour
    {
        [Tooltip("이 거리(m)보다 가까운 인형의 이름만 보인다.")]
        [SerializeField, Min(1f)] float distance = 12f;
        [Tooltip("켜면 벽 뒤에 있는 친구의 이름도 보인다.")]
        [SerializeField] bool throughWalls;

        /// <summary>How close to the line of sight a friend's head has to be to hide the one behind (m).</summary>
        const float HeadRadius = 0.35f;

        readonly struct Name
        {
            public readonly Vector3 Head;
            public readonly float Distance;
            public readonly Vector2 At;
            public readonly string Text;

            public Name(Vector3 head, float distance, Vector2 at, string text)
            {
                Head = head;
                Distance = distance;
                At = at;
                Text = text;
            }
        }

        readonly List<Label> tags = new List<Label>();
        readonly List<Name> names = new List<Name>();
        readonly List<Rect> taken = new List<Rect>();
        VisualElement layer;

        /// <summary>How many names are up now.</summary>
        public int ShownCount { get; private set; }

        void OnEnable()
        {
            layer = GetComponent<UIDocument>().rootVisualElement.Q("name-tags");
            tags.Clear();
        }

        // After the camera has moved.
        void LateUpdate()
        {
            ShownCount = 0;
            names.Clear();
            taken.Clear();
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            DMGameState state = DMGameState.Instance;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            if (layer != null && layer.panel != null && view != null && view.enabled && state != null && !menu && !DMStationScreens.IsAnyOpen)
            {
                foreach (DMDoll doll in DMDoll.All)
                {
                    // Not over the head it looks out of.
                    if (doll != null && !doll.IsOwner && doll != DMViewCamera.Instance.Spectator.Watched && !doll.IsHiding && state.TryGetPlayer(doll.OwnerClientId, out DMPlayerEntry entry))
                    {
                        Collect(view, doll, entry);
                    }
                }
                names.Sort((a, b) => a.Distance.CompareTo(b.Distance));
                for (int i = 0; i < names.Count; i++)
                {
                    if (!IsBehindAnother(i, view.transform.position))
                    {
                        Show(names[i]);
                    }
                }
            }
            for (int i = ShownCount; i < tags.Count; i++)
            {
                tags[i].style.display = DisplayStyle.None;
            }
        }

        void Collect(Camera view, DMDoll doll, in DMPlayerEntry entry)
        {
            Vector3 eye = view.transform.position;
            Vector3 to = doll.EyePosition - eye;
            if (to.sqrMagnitude > distance * distance || Vector3.Dot(to, view.transform.forward) <= 0.05f
                || (!throughWalls && DMPhysics.StaticLinecast(eye, doll.EyePosition, doll.transform)))
            {
                return;
            }
            // Over ears and hats.
            Vector3 over = doll.transform.position + Vector3.up * (doll.Height + 0.55f);
            names.Add(new Name(doll.EyePosition, to.magnitude, RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, over, view), entry.Name.ToString()));
        }

        /// <summary>One of the nearer heads is in front of this one.</summary>
        bool IsBehindAnother(int index, Vector3 eye)
        {
            Vector3 line = names[index].Head - eye;
            for (int i = 0; i < index; i++)
            {
                Vector3 toNearer = names[i].Head - eye;
                Vector3 along = Vector3.Project(toNearer, line);
                if ((toNearer - along).sqrMagnitude < HeadRadius * HeadRadius)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Nearest first: a name that would lie over one already up stays away.</summary>
        void Show(in Name name)
        {
            if (ShownCount == tags.Count)
            {
                var added = new Label { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                added.AddToClassList("name-tag");
                // A holder of no size at the point; the label centers itself over it.
                var holder = new VisualElement { pickingMode = PickingMode.Ignore };
                holder.AddToClassList("name-tag-anchor");
                holder.Add(added);
                layer.Add(holder);
                tags.Add(added);
            }
            Label tag = tags[ShownCount];
            tag.style.display = DisplayStyle.Flex;
            if (tag.text != name.Text)
            {
                tag.text = name.Text;
            }
            // Measured here and not taken from the last layout: a tag that was hidden has none.
            Vector2 size = tag.MeasureTextSize(name.Text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            var place = new Rect(name.At.x - size.x * 0.5f, name.At.y - size.y, size.x, size.y);
            foreach (Rect other in taken)
            {
                if (other.Overlaps(place))
                {
                    tag.style.display = DisplayStyle.None;
                    return;
                }
            }
            taken.Add(place);
            ShownCount++;
            tag.parent.style.translate = new Translate(name.At.x, name.At.y);
        }
    }
}
