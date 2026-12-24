using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The display of whatever tool is in this player's hand (<see cref="IDMToolHudSource"/>), and only while it is there. What
    /// matters this very moment (drawn how far, ready again when) is a ring around the crosshair, so nobody has to look away;
    /// name, count and keys are in the lower right corner. Made for any tool: which parts show is in its
    /// <see cref="DMToolHudData"/>. On the GameState prefab; layout UI_Tool.uxml, elements by name.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public class DMToolHud : MonoBehaviour
    {
        const float LooseRadius = 32f;
        const float FullRadius = 18f;
        const float FlashSeconds = 0.3f;
        const float ShakeSeconds = 0.35f;
        const float PopSeconds = 0.12f;
        const float KeysSeconds = 1f;

        VisualElement root;
        DMToolRing ring;
        Label hint;
        VisualElement corner;
        VisualElement icon;
        Label toolName;
        VisualElement countRow;
        Label count;
        Label total;
        Label keys;

        IDMToolHudSource shown;
        int shownLeft = -1;
        int shownTotal = -1;
        float fullSince = -1f;
        float popUntil;
        float nextKeys;

        /// <summary>The layout's root (tests).</summary>
        public VisualElement Root => root;
        public bool IsShown => shown != null;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMHud.KoreanFont);
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            ring = root.Q<DMToolRing>("tool-ring");
            hint = root.Q<Label>("tool-hint");
            corner = root.Q("tool-corner");
            icon = root.Q("tool-icon");
            toolName = root.Q<Label>("tool-name");
            countRow = root.Q("tool-count-row");
            count = root.Q<Label>("tool-count");
            total = root.Q<Label>("tool-total");
            keys = root.Q<Label>("tool-keys");
            root.style.display = DisplayStyle.None;
        }

        /// <summary>What this player holds that has something to show.</summary>
        static IDMToolHudSource InHand()
        {
            DMDoll doll = DMDoll.Local;
            DMValuable held = doll != null ? doll.Grab.HeldValuable : null;
            bool menu = DMOutGameUI.Instance != null && DMOutGameUI.Instance.Current != DMOutGameScreen.None;
            if (held == null || menu || DMOutGameUI.CoversScreen || !held.TryGetComponent(out IDMToolHudSource source) || source.HudData == null)
            {
                return null;
            }
            return source;
        }

        void LateUpdate()
        {
            IDMToolHudSource source = InHand();
            if (source != shown)
            {
                shown = source;
                root.style.display = source != null ? DisplayStyle.Flex : DisplayStyle.None;
                if (source != null)
                {
                    Begin(source);
                }
            }
            if (source == null)
            {
                return;
            }
            DMToolHudData data = source.HudData;
            DMToolHudState state = source.HudState;
            UpdateCount(data, state);
            UpdateRing(data, state);
            UpdateHint(data, state);
            UpdateCorner(state);
            if (Time.unscaledTime >= nextKeys)
            {
                // The keys can be changed in the settings.
                nextKeys = Time.unscaledTime + KeysSeconds;
                string text = source is IDMHandTool tool ? DMHudView.ToolText(tool, true) : "";
                if (keys.text != text)
                {
                    keys.text = text;
                }
            }
        }

        void Begin(IDMToolHudSource source)
        {
            DMToolHudData data = source.HudData;
            toolName.text = source.DisplayName;
            icon.style.display = data.icon != null ? DisplayStyle.Flex : DisplayStyle.None;
            icon.style.backgroundImage = new StyleBackground(data.icon);
            countRow.style.display = data.showCount ? DisplayStyle.Flex : DisplayStyle.None;
            shownLeft = shownTotal = -1;
            fullSince = -1f;
            popUntil = 0f;
            nextKeys = 0f;
        }

        void UpdateCount(DMToolHudData data, in DMToolHudState state)
        {
            if (!data.showCount || (state.Left == shownLeft && state.Total == shownTotal))
            {
                return;
            }
            if (shownLeft >= 0 && state.Left != shownLeft)
            {
                popUntil = Time.unscaledTime + PopSeconds;
            }
            shownLeft = state.Left;
            shownTotal = state.Total;
            count.text = state.Left.ToString();
            total.text = $"/ {state.Total}  {data.countName}";
            corner.EnableInClassList("tool-corner--low", state.Left <= data.lowAt);
            corner.EnableInClassList("tool-corner--empty", state.Left == 0);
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
            string text = state.Blocked ?? (empty ? data.emptyText : full ? data.fullText : low ? data.lowText : "");
            if (hint.text != text)
            {
                hint.text = text;
            }
            hint.style.visibility = string.IsNullOrEmpty(text) ? Visibility.Hidden : Visibility.Visible;
            hint.EnableInClassList("tool-hint--bad", state.Blocked != null || empty);
            hint.EnableInClassList("tool-hint--low", low && !empty && !full);
        }

        void UpdateCorner(in DMToolHudState state)
        {
            // Dimmed while it cannot be used.
            corner.EnableInClassList("tool-corner--waiting", state.Blocked != null);
            float since = Time.time - state.RefusedAt;
            float shake = since >= 0f && since < ShakeSeconds ? Mathf.Sin(since * 60f) * 7f * (1f - since / ShakeSeconds) : 0f;
            corner.style.translate = new Translate(shake, 0f);
            hint.style.translate = new Translate(shake, 0f);
            count.style.scale = new Scale(Vector3.one * (Time.unscaledTime < popUntil ? 1.35f : 1f));
        }
    }
}
