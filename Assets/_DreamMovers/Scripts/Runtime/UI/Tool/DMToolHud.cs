using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The display of whatever tool is in this player's hand (<see cref="IDMToolHudSource"/>), and only while it is there. What
    /// matters this very moment (drawn how far, ready again when) is a ring around the crosshair, so nobody has to look away;
    /// name, count and keys are on the bar at the bottom (<see cref="DMHotbar"/>). Made for any tool: which parts show is in
    /// its <see cref="DMToolHudData"/>. On the GameState prefab; layout UI_Tool.uxml, elements by name.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMToolHud : MonoBehaviour
    {
        const float LooseRadius = 32f;
        const float FullRadius = 18f;
        const float FlashSeconds = 0.3f;
        const float ShakeSeconds = 0.35f;

        VisualElement root;
        DMToolRing ring;
        Label hint;

        IDMToolHudSource shown;
        float fullSince = -1f;
        int shownLeft;
        float countNoteAt;

        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;
        public bool IsShown => shown != null;

        void OnEnable()
        {
            root = DMScreenScale.Attach(GetComponent<UIDocument>());
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            ring = root.Q<DMToolRing>("tool-ring");
            hint = root.Q<Label>("tool-hint");
            root.style.display = DisplayStyle.None;
        }

        /// <summary>This player is reading what they hold: the bar, the crosshair and the tasks would only lie over it.</summary>
        public static bool FillsView
        {
            get
            {
                IDMToolHudSource source = InHand();
                return source != null && source.HudState.FillsView;
            }
        }

        /// <summary>What this player holds that has something to show.</summary>
        static IDMToolHudSource InHand()
        {
            DMDoll doll = DMDoll.Local;
            DMValuable held = doll != null ? doll.Grab.HeldValuable : null;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            if (held == null || menu || DMOutGameUI.CoversScreen)
            {
                return null;
            }
            // A thing on the thread has nothing of its own to show, but it can be wound up to be thrown.
            if (!held.TryGetComponent(out IDMToolHudSource source))
            {
                source = doll.Throw;
            }
            return source != null && source.HudData != null ? source : null;
        }

        void LateUpdate()
        {
            IDMToolHudSource source = InHand();
            if (source != shown)
            {
                shown = source;
                root.style.display = source != null ? DisplayStyle.Flex : DisplayStyle.None;
                fullSince = -1f;
                countNoteAt = Time.time;
            }
            if (source == null)
            {
                return;
            }
            DMToolHudData data = source.HudData;
            DMToolHudState state = source.HudState;
            UpdateRing(data, state);
            UpdateHint(data, state);
            Shake(state);
        }

        void UpdateRing(DMToolHudData data, in DMToolHudState state)
        {
            bool charging = data.showCharge && state.Charge > 0f;
            bool cooling = !charging && data.showCooldown && state.Readiness < 1f;
            ring.style.visibility = charging || cooling ? Visibility.Visible : Visibility.Hidden;
            if (!charging || state.Charge < 1f)
            {
                fullSince = -1f;
            }
            else if (fullSince < 0f)
            {
                fullSince = Time.unscaledTime;
                DMSounds.Play(DMSoundCue.Click, Vector3.zero, 0.5f);
            }
            if (charging)
            {
                // It closes in on the crosshair the further it is drawn, and glints once at the end.
                bool full = fullSince >= 0f;
                float glint = full ? Mathf.Clamp01(1f - (Time.unscaledTime - fullSince) / FlashSeconds) : 0f;
                ring.Set(state.Charge, Mathf.Lerp(LooseRadius, FullRadius, state.Charge) + 7f * glint, 4f + 4f * glint, full ? Color.Lerp(data.fullColor, Color.white, glint) : data.chargeColor);
            }
            else if (cooling)
            {
                ring.Set(state.Readiness, FullRadius, 2.5f, data.cooldownColor);
            }
        }

        void UpdateHint(DMToolHudData data, in DMToolHudState state)
        {
            bool empty = data.showCount && state.Left <= 0;
            bool full = fullSince >= 0f;
            bool low = data.showCount && state.Left <= data.lowAt;
            bool note = SaysCount(data, state);
            string text = state.Blocked ?? DMText.Of(empty && note ? data.emptyText : full ? data.fullText : low && note ? data.lowText : "");
            if (hint.text != text)
            {
                hint.text = text;
            }
            hint.style.visibility = string.IsNullOrEmpty(text) ? Visibility.Hidden : Visibility.Visible;
            hint.EnableInClassList("tool-hint--bad", state.Blocked != null || empty);
            hint.EnableInClassList("tool-hint--low", low && !empty && !full);
        }

        /// <summary>That few or none are left is said for a moment, not over whatever the player looks at from then on.</summary>
        bool SaysCount(DMToolHudData data, in DMToolHudState state)
        {
            if (state.Left != shownLeft)
            {
                shownLeft = state.Left;
                countNoteAt = Time.time;
            }
            return data.countNoteSeconds <= 0f || Time.time - Mathf.Max(countNoteAt, state.RefusedAt) < data.countNoteSeconds;
        }

        void Shake(in DMToolHudState state)
        {
            float since = Time.time - state.RefusedAt;
            float by = since >= 0f && since < ShakeSeconds ? Mathf.Sin(since * 60f) * 7f * (1f - since / ShakeSeconds) : 0f;
            hint.style.translate = new Translate(by, 0f);
        }
    }
}
