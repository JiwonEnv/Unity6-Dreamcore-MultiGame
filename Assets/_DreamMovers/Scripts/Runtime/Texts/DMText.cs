using System;
using System.Text.RegularExpressions;

namespace DreamMovers
{
    /// <summary>
    /// Every text a player reads goes through here, so it can be shown in another language. The Korean text in the code is
    /// itself the key: the table (Resources/DMTexts.csv, collected by the editor) says what it is called elsewhere, and a
    /// text without a translation stays Korean. While the game is Korean nothing is looked up.
    /// <para>Of: a text or a name, right where it is shown. With: the same with values in it. Key and Pack: for a text that is
    /// sent to another player or kept, whose own game then turns it with Of (their language may be another one).</para>
    /// </summary>
    public static class DMText
    {
        /// <summary>Between a sent text and its values.</summary>
        const char Between = '\u001f';
        static readonly Regex Hole = new Regex(@"\{(\d+)([^{}]*)\}", RegexOptions.Compiled);

        /// <summary>Null while the game is Korean.</summary>
        static DMTextTable table;

        /// <summary>Set once at the start (<see cref="DMLanguageStart"/>): many texts are read once and kept.</summary>
        public static void Use(DMTextTable language) => table = language;

        public static bool IsTranslated => table != null;

        /// <summary>This text in the player's language. Also opens what <see cref="Pack"/> made.</summary>
        public static string Of(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            if (text.IndexOf(Between) >= 0)
            {
                string[] parts = text.Split(Between);
                var values = new object[parts.Length - 1];
                Array.Copy(parts, 1, values, 0, values.Length);
                return Fill(parts[0], values);
            }
            return table != null ? table.Of(text) : text;
        }

        /// <summary>A text with values: With($"금 {cracks}/{most}"). Texts among the values are turned too.</summary>
        public static string With(FormattableString text) => table != null ? Fill(text.Format, text.GetArguments()) : text.ToString();

        /// <summary>Only marks the text for the table and leaves it Korean.</summary>
        public static string Key(string text) => text;

        /// <summary>Like <see cref="Key"/> for a text with values: one string that <see cref="Of"/> reads at the other end.</summary>
        public static string Pack(FormattableString text)
        {
            object[] values = text.GetArguments();
            // How a number is written ("{0:N0}") is settled here: what travels is text.
            foreach (Match hole in Hole.Matches(text.Format))
            {
                int index = int.Parse(hole.Groups[1].Value);
                if (!(values[index] is string))
                {
                    values[index] = string.Format("{0" + hole.Groups[2].Value + "}", values[index]);
                }
            }
            return values.Length == 0 ? text.ToString() : text.Format + Between + string.Join(Between.ToString(), values);
        }

        static string Fill(string format, object[] values)
        {
            var turned = new object[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                turned[i] = values[i] is string word ? Of(word) : values[i];
            }
            if (table == null)
            {
                return string.Format(format, turned);
            }
            try
            {
                return string.Format(table.Of(format), turned);
            }
            catch (FormatException)
            {
                // A translation with a broken hole. The project check finds these; the player still gets to read something.
                return string.Format(format, turned);
            }
        }
    }
}
