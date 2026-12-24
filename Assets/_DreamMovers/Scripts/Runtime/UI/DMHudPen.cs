using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>
    /// Writes the IMGUI HUD's words, each on a dark plate so they can be read over any room, and prompts with their key as
    /// a badge in front (as the pocket boxes have it).
    /// </summary>
    public class DMHudPen
    {
        public static readonly Color Paper = new Color(1f, 0.97f, 0.9f);
        public static readonly Color Warning = new Color(1f, 0.6f, 0.51f);
        public static readonly Color Good = new Color(0.53f, 0.9f, 0.59f);
        static readonly Color Ink = new Color(0.17f, 0.11f, 0.2f);
        /// <summary>As in UI_Palette.uss: --dm-shade, and --dm-text for a key.</summary>
        static readonly Color Shade = new Color(0.08f, 0.05f, 0.11f, 0.68f);
        static readonly Color KeyPlate = new Color(1f, 0.97f, 0.9f);

        /// <summary>Words of this size and more are in the title font.</summary>
        const int TitleFrom = 34;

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
                alignment = TextAnchor.MiddleCenter, richText = false,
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

        /// <summary>The size in this screen's pixels, and the font for it: large words are in the title font.</summary>
        void SetSize(int size)
        {
            style.fontSize = Mathf.RoundToInt(Px(Mathf.Max(size, DMScreenSettings.Current.smallestText)));
            style.font = size >= TitleFrom ? DMFontSet.Current.title : DMFontSet.Current.body;
        }

        /// <param name="size">In pixels at 1080p; written larger or smaller with the screen and the player's sizes.</param>
        public void Text(string text, Vector2 center, Color color, int size)
        {
            SetSize(size);
            var content = new GUIContent(text);
            Vector2 extent = style.CalcSize(content);
            float widest = Screen.width * 0.94f;
            style.wordWrap = extent.x > widest;
            if (style.wordWrap)
            {
                extent = new Vector2(widest, style.CalcHeight(content, widest));
            }
            var rect = new Rect(center.x - extent.x * 0.5f, center.y - extent.y * 0.5f, extent.x, extent.y);
            Plate(Grown(rect, 14f, 4f), BehindWords(color.a));
            Write(rect, content, color);
        }

        /// <summary>The crosshair: light with a dark edge, so it shows on any wall.</summary>
        public void Dot(Vector2 center)
        {
            // As large with larger texts: only the UI size counts.
            float size = 7f * DMScreenScale.PixelsPerUnit;
            float edge = size + 5f * DMScreenScale.PixelsPerUnit;
            Disc(center, edge, new Color(Ink.r, Ink.g, Ink.b, 0.75f));
            Disc(center, size, Paper);
        }

        static void Disc(Vector2 center, float size, Color color) =>
            GUI.DrawTexture(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, size * 0.5f);

        /// <summary>What a key does here: the key as a badge, the words after it, both on one plate.</summary>
        public void Prompt(string key, string text, Vector2 center, Color color, int size)
        {
            SetSize(size);
            style.wordWrap = false;
            var keyContent = new GUIContent(key);
            var content = new GUIContent(text);
            Vector2 keySize = style.CalcSize(keyContent);
            Vector2 textSize = style.CalcSize(content);
            keySize.x = Mathf.Max(keySize.x + Px(16f), keySize.y);
            float gap = Px(12f);
            float width = keySize.x + gap + textSize.x;
            var all = new Rect(center.x - width * 0.5f, center.y - textSize.y * 0.5f, width, textSize.y);
            Plate(Grown(all, 12f, 6f), BehindWords(color.a));
            var badge = new Rect(all.x, all.y, keySize.x, all.height);
            Plate(badge, KeyPlate);
            style.normal.textColor = Ink;
            GUI.Label(badge, keyContent, style);
            Write(new Rect(badge.xMax + gap, all.y, textSize.x, all.height), content, color);
        }

        static Color BehindWords(float alpha) => DMSettings.Current.highContrast ? new Color(0f, 0f, 0f, 0.88f * alpha) : new Color(Shade.r, Shade.g, Shade.b, Shade.a * alpha);

        static Rect Grown(Rect rect, float x, float y) => new Rect(rect.x - Px(x), rect.y - Px(y), rect.width + Px(x) * 2f, rect.height + Px(y) * 2f);

        static void Plate(Rect rect, Color color) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, Px(10f));

        void Write(Rect rect, GUIContent content, Color color)
        {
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
