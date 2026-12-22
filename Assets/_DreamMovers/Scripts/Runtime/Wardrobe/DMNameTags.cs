using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Part: the names players picked, over the other dolls' heads. Sits next to a UIDocument whose layout has a
    /// "name-tags" layer (UI_Friends.uxml); without this component there are just no names. Not over someone hiding, and
    /// not through walls.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMNameTags : MonoBehaviour
    {
        [Tooltip("이 거리(m)보다 가까운 인형의 이름만 보인다.")]
        [SerializeField, Min(1f)] float distance = 12f;
        [Tooltip("켜면 벽 뒤에 있는 친구의 이름도 보인다.")]
        [SerializeField] bool throughWalls;

        readonly List<Label> tags = new List<Label>();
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
            Camera view = DMViewCamera.Instance != null ? DMViewCamera.Instance.Camera : null;
            DMGameState state = DMGameState.Instance;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            if (layer != null && layer.panel != null && view != null && view.enabled && state != null && !menu && !DMStationScreens.IsAnyOpen)
            {
                foreach (DMDoll doll in DMDoll.All)
                {
                    if (doll != null && !doll.IsOwner && !doll.IsHiding && state.TryGetPlayer(doll.OwnerClientId, out DMPlayerEntry entry))
                    {
                        Show(view, doll, entry);
                    }
                }
            }
            for (int i = ShownCount; i < tags.Count; i++)
            {
                tags[i].style.display = DisplayStyle.None;
            }
        }

        void Show(Camera view, DMDoll doll, in DMPlayerEntry entry)
        {
            Vector3 eye = view.transform.position;
            Vector3 to = doll.EyePosition - eye;
            if (to.sqrMagnitude > distance * distance || Vector3.Dot(to, view.transform.forward) <= 0.05f
                || (!throughWalls && DMPhysics.StaticLinecast(eye, doll.EyePosition, doll.transform)))
            {
                return;
            }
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
            Label tag = tags[ShownCount++];
            tag.style.display = DisplayStyle.Flex;
            string name = entry.Name.ToString();
            if (tag.text != name)
            {
                tag.text = name;
            }
            // Over ears and hats.
            Vector3 over = doll.transform.position + Vector3.up * (doll.Height + 0.55f);
            Vector2 at = RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, over, view);
            tag.parent.style.translate = new Translate(at.x, at.y);
        }
    }
}
