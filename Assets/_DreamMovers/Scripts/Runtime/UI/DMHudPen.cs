using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>Writes the IMGUI HUD's words: one style with a shadow, its colors, and the name of the interact key.</summary>
    public class DMHudPen
    {
        public static readonly Color Paper = new Color(1f, 0.97f, 0.9f);
        public static readonly Color Warning = new Color(1f, 0.45f, 0.35f);
        public static readonly Color Good = new Color(0.55f, 1f, 0.6f);
        static readonly Color Ink = new Color(0.12f, 0.1f, 0.1f);

        static string interactKey;
        static float interactKeyAt = -1f;

        GUIStyle style;

        /// <summary>The key the player bound to interact (rebindable), looked up once a second rather than every frame.</summary>
        public static string InteractKey
        {
            get
            {
                // Under 0: the clock started over (play mode without a domain reload).
                float since = Time.unscaledTime - interactKeyAt;
                if (interactKey == null || since > 1f || since < 0f)
                {
                    interactKey = DMControls.Interact.GetBindingDisplayString();
                    interactKeyAt = Time.unscaledTime;
                }
                return interactKey;
            }
        }

        /// <summary>From OnGUI, before the first word: the skin is only there then.</summary>
        public void Prepare()
        {
            style ??= new GUIStyle(GUI.skin.label)
            {
                font = DMHud.KoreanFont, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = false,
                wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset()
            };
        }

        /// <summary>A length of the 1080p design in this screen's pixels, with the UI and text size the player picked.</summary>
        public static float Px(float length) => length * DMScreenScale.PixelsPerUnit * DMScreenScale.Text;

        /// <summary>The height of a line near the top: under the margin the player set.</summary>
        public static float FromTop(float length) => Screen.height * DMScreenScale.Margin + Px(length);

        public static float FromBottom(float length) => Screen.height * (1f - DMScreenScale.Margin) - Px(length);

        /// <summary>A height as a part of the screen, but never lower than this far above the bottom (the pocket boxes are there).</summary>
        public static float Above(float part, float bottom) => Mathf.Min(Screen.height * part, FromBottom(bottom));

        /// <param name="size">In pixels at 1080p; written larger or smaller with the screen and the player's sizes.</param>
        /// <param name="boxed">With high contrast, on a dark box. Not for the crosshair: it would cover what is aimed at.</param>
        public void Text(string text, Vector2 center, Color color, int size, bool boxed = true)
        {
            style.fontSize = Mathf.RoundToInt(Px(Mathf.Max(size, DMScreenSettings.Current.smallestText)));
            var content = new GUIContent(text);
            Vector2 extent = style.CalcSize(content);
            float widest = Screen.width * 0.94f;
            style.wordWrap = extent.x > widest;
            if (style.wordWrap)
            {
                extent = new Vector2(widest, style.CalcHeight(content, widest));
            }
            var rect = new Rect(center.x - extent.x * 0.5f, center.y - extent.y * 0.5f, extent.x, extent.y);
            if (boxed && DMSettings.Current.highContrast)
            {
                float edge = Px(6f);
                GUI.DrawTexture(new Rect(rect.x - edge, rect.y, rect.width + edge * 2f, rect.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.8f * color.a), 0f, 0f);
            }
            style.normal.textColor = new Color(Ink.r, Ink.g, Ink.b, color.a);
            float shadow = Px(1.5f);
            GUI.Label(new Rect(rect.x + shadow, rect.y + shadow, rect.width, rect.height), content, style);
            style.normal.textColor = color;
            GUI.Label(rect, content, style);
        }

        /// <summary>World point to GUI coordinates; false behind the camera.</summary>
        public static bool Project(Camera view, Vector3 world, out Vector2 gui)
        {
            Vector3 screen = view.WorldToScreenPoint(world);
            gui = new Vector2(screen.x, Screen.height - screen.y);
            return screen.z > 0f;
        }
    }
}
