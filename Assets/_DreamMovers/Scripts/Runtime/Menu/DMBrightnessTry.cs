using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Three dolls in the dark beside the brightness row, as dark things in the game look at the brightness chosen now: the
    /// menu lies over the game, so there is nothing else to judge by. How dark they are is
    /// <see cref="DMScreenSettings.triedShades"/>.
    /// </summary>
    public class DMBrightnessTry
    {
        const string Doll = "try-doll";

        readonly VisualElement picture;

        public DMBrightnessTry(VisualElement root) => picture = root.Q("brightness-try");

        public void Show(float brightness)
        {
            if (picture == null)
            {
                return;
            }
            Vector3Int shades = DMScreenSettings.Current.triedShades;
            int index = 0;
            foreach (VisualElement doll in picture.Children())
            {
                if (doll.ClassListContains(Doll) && index < 3)
                {
                    float shade = shades[index++] / 255f;
                    Color seen = DMPictureBrightness.Seen(new Color(shade, shade, shade), brightness);
                    foreach (VisualElement part in doll.Children())
                    {
                        part.style.backgroundColor = seen;
                    }
                }
            }
        }
    }
}
