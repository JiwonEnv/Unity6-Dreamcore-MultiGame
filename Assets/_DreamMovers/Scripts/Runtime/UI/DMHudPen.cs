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

        public void Text(string text, Vector2 center, Color color, int size)
        {
            style.fontSize = size;
            var content = new GUIContent(text);
            Vector2 extent = style.CalcSize(content);
            var rect = new Rect(center.x - extent.x * 0.5f, center.y - extent.y * 0.5f, extent.x, extent.y);
            style.normal.textColor = new Color(Ink.r, Ink.g, Ink.b, color.a);
            GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), content, style);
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
