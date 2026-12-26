using System;

namespace DreamMovers
{
    /// <summary>
    /// The gamepad's buttons as small pictures inside a text. They are in one sheet, UI_PadGlyphs.png, cut in the order of
    /// <see cref="Names"/>; the menu Dream Movers makes a font from it (PadGlyphBuilder), so they take the color of the text.
    /// </summary>
    public static class DMPadGlyphs
    {
        public const string AssetName = "DMPadGlyphs";
        public const int Columns = 8;
        /// <summary>The first of them in that font; from here on no language has letters.</summary>
        public const char FirstLetter = '\uE000';

        /// <summary>x_: only on an Xbox pad, p_: only on a PlayStation one. The rest look the same on both.</summary>
        public static readonly string[] Names =
        {
            "x_buttonSouth", "x_buttonEast", "x_buttonWest", "x_buttonNorth", "x_leftShoulder", "x_rightShoulder", "x_leftTrigger", "x_rightTrigger",
            "p_buttonSouth", "p_buttonEast", "p_buttonWest", "p_buttonNorth", "p_leftShoulder", "p_rightShoulder", "p_leftTrigger", "p_rightTrigger",
            "leftStick", "rightStick", "leftStickPress", "rightStickPress", "dpad", "dpad_up", "dpad_down", "dpad_left",
            "dpad_right", "x_start", "x_select", "p_start", "p_select",
        };

        /// <summary>The one with this name out of <see cref="Names"/>, as written in a text.</summary>
        public static string Named(string name) => In(Array.IndexOf(Names, name));

        static string In(int index) => $"<font=\"{AssetName}\">{(char)(FirstLetter + index)}</font>";

        /// <summary>The picture of a control ("&lt;Gamepad&gt;/buttonSouth"), to be put into a text. Its bare name when there is none.</summary>
        public static string Of(string path)
        {
            // Without the device, which may be a certain make: "dpad/up" is dpad_up.
            string name = path.Substring(path.IndexOf('/') + 1).Replace('/', '_');
            string own = (DMLastInput.IsPlayStation ? "p_" : "x_") + name;
            int found = Array.IndexOf(Names, own);
            found = found >= 0 ? found : Array.IndexOf(Names, name);
            return found >= 0 ? In(found) : name;
        }
    }
}
