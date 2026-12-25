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
    /// made the first time it is drawn, and for a Korean font that stops the picture for up to 0.05 s: in play
    /// that happened just when something happened (a friend is caught, a new prompt). The list is written by the editor's
    /// GlyphListBuilder; letters not in it (a player's name) still work, they are made when needed.
    /// </summary>
    public class DMGlyphWarmup : MonoBehaviour
    {
        public const string ResourceName = "DMGlyphs";

        /// <summary>Time for it in one frame (seconds): a letter takes one or two thousandths.</summary>
        const float FrameBudget = 0.004f;

        string letters;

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
            // The letters are kept by fonts Unity makes the first time a screen is drawn. In a build they do not say which font
            // they came from, but only those in use have letters by now.
            while (!Stores().Any())
            {
                yield return null;
            }
            yield return null;
            List<FontAsset> stores = Stores().ToList();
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

        static IEnumerable<FontAsset> Stores() => Resources.FindObjectsOfTypeAll<FontAsset>().Where(f => f.characterTable.Count > 0);
    }
}
