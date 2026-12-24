using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace DreamMovers
{
    /// <summary>
    /// Makes every letter the game uses ahead of time, a few in each frame from the first screen on. A letter is otherwise
    /// made the first time it is drawn, and for the Korean system font that stops the picture for up to 0.05 s: in play
    /// that happened just when something happened (a friend is caught, a new prompt). The list is written by the editor's
    /// GlyphListBuilder; letters not in it (a player's name) still work, they are made when needed.
    /// </summary>
    public class DMGlyphWarmup : MonoBehaviour
    {
        public const string ResourceName = "DMGlyphs";

        /// <summary>Time for it in one frame (seconds): a letter takes one or two thousandths.</summary>
        const float FrameBudget = 0.004f;

        /// <summary>Almost invisible: text that is fully clear may be skipped.</summary>
        static readonly Color Unseen = new Color(0f, 0f, 0f, 0.004f);

        string letters;
        GUIStyle style;
        bool drawn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var list = Resources.Load<TextAsset>(ResourceName);
            if (list != null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var warmup = new GameObject("DM Glyph Warmup").AddComponent<DMGlyphWarmup>();
                warmup.letters = list.text;
                DontDestroyOnLoad(warmup.gameObject);
            }
        }

        IEnumerator Start()
        {
            // The screens (UI Toolkit) and the lines drawn over play (IMGUI) each keep their own letters, made by Unity the
            // first time they draw with the font: OnGUI draws one, the first screen the other.
            // In a build they do not say which font they came from, but only those in use have letters by now.
            while (!drawn)
            {
                yield return null;
            }
            yield return null;
            List<FontAsset> stores = Resources.FindObjectsOfTypeAll<FontAsset>().Where(f => f.characterTable.Count > 0).ToList();
            int made = 0;
            float spent = 0f;
            foreach (char letter in letters)
            {
                float started = Time.realtimeSinceStartup;
                string one = letter.ToString();
                foreach (FontAsset store in stores)
                {
                    // Without the table of spaces between letters: Hangul has none, and reading it is what takes longest.
                    made += store.TryAddCharacters(one) ? 1 : 0;
                }
                spent += Time.realtimeSinceStartup - started;
                if (spent >= FrameBudget)
                {
                    spent = 0f;
                    yield return null;
                }
            }
            Debug.Log($"[DreamMovers] {letters.Length} letters ready in {stores.Count} stores ({made} made)");
            Destroy(gameObject);
        }

        void OnGUI()
        {
            if (drawn || Event.current.type != EventType.Repaint)
            {
                return;
            }
            // Bold like every line of DMHud. The Latin letters, which do have such spaces, are made here the usual way.
            style ??= new GUIStyle(GUI.skin.label) { font = DMHud.KoreanFont, fontStyle = FontStyle.Bold, fontSize = 8, wordWrap = true };
            style.normal.textColor = Unseen;
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), new string(letters.Where(c => c <= '~').ToArray()), style);
            drawn = true;
        }
    }
}
