using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The Korean texts in one C# file, each as the key the table knows it by: for an interpolated text what
    /// FormattableString.Format says ("금 {0}/{1}"). Reads the file letter by letter, so it needs no compiler.
    /// </summary>
    public class CodeText
    {
        /// <summary>Somebody turns it, or marked it for the table: DMText.Of, With, Key or Pack.</summary>
        static readonly Regex Marked = new Regex(@"DMText\.(Of|With|Key|Pack)\(\s*$", RegexOptions.Compiled);
        /// <summary>For the log, or the first value of a slot in an asset (what the asset says is collected there), or what a
        /// language calls itself (<see cref="DMLanguage.label"/>).</summary>
        static readonly Regex NotShown = new Regex(@"Debug\.\w+\([^;]*$|^\s*(public|\[SerializeField\]|\[.*\]\s*public)\s+string \w+ = $|new DMLanguage \{[^}]*label = $", RegexOptions.Compiled);

        /// <summary>The text itself; with values, numbered holes in their places.</summary>
        public string Text { get; private set; }
        public int Line { get; private set; }
        /// <summary>False: a player would see it, and no other language could reach it.</summary>
        public bool IsMarked { get; private set; }

        public static bool IsKorean(string text)
        {
            foreach (char c in text)
            {
                if (c >= '\uAC00' && c <= '\uD7A3')
                {
                    return true;
                }
            }
            return false;
        }

        public static List<CodeText> Read(string code)
        {
            var found = new List<CodeText>();
            for (int i = 0; i < code.Length;)
            {
                if (Starts(code, i, "//"))
                {
                    int end = code.IndexOf('\n', i);
                    i = end < 0 ? code.Length : end;
                }
                else if (Starts(code, i, "/*"))
                {
                    i = code.IndexOf("*/", i, System.StringComparison.Ordinal) + 2;
                }
                else if (code[i] == '\'')
                {
                    i = AfterLetter(code, i);
                }
                else if (IsString(code, i))
                {
                    i = ReadString(code, i, false, found);
                }
                else
                {
                    i++;
                }
            }
            return found;
        }

        static bool Starts(string code, int at, string with) => string.CompareOrdinal(code, at, with, 0, with.Length) == 0;

        static bool IsString(string code, int at) => code[at] == '"' || Starts(code, at, "$\"");

        /// <summary>Behind 'c' or '\n'.</summary>
        static int AfterLetter(string code, int at) => code.IndexOf('\'', at + 2) + 1;

        /// <param name="inside">It is a value in a text that is turned: DMText.With turns this one too.</param>
        /// <returns>Where the code goes on.</returns>
        static int ReadString(string code, int at, bool inside, List<CodeText> found)
        {
            string line = code.Substring(code.LastIndexOf('\n', at) + 1, at - code.LastIndexOf('\n', at) - 1);
            bool marked = inside || Marked.IsMatch(code.Substring(0, at).Length > 40 ? code.Substring(at - 40, 40) : code.Substring(0, at));
            int lineNumber = 1;
            for (int c = 0; c < at; c++)
            {
                lineNumber += code[c] == '\n' ? 1 : 0;
            }
            bool withValues = code[at] == '$';
            var text = new StringBuilder();
            int holes = 0;
            int i = at + (withValues ? 2 : 1);
            while (code[i] != '"')
            {
                if (code[i] == '\\')
                {
                    i = ReadEscaped(code, i, text);
                }
                else if (withValues && code[i] == '{' && code[i + 1] != '{')
                {
                    text.Append('{').Append(holes++);
                    i = ReadHole(code, i + 1, marked, text, found);
                }
                else
                {
                    if (withValues && code[i] == '{')
                    {
                        text.Append(code[i++]);
                    }
                    text.Append(code[i++]);
                }
            }
            string all = text.ToString();
            bool attribute = line.TrimStart().StartsWith("[") && line.Split('[').Length > line.Split(']').Length;
            if (IsKorean(all) && !attribute && (marked || !NotShown.IsMatch(line)))
            {
                found.Add(new CodeText { Text = all, Line = lineNumber, IsMarked = marked });
            }
            return i + 1;
        }

        /// <summary>A value: only how it is written (":N0") belongs to the text. Texts inside it are read on their own.</summary>
        static int ReadHole(string code, int i, bool marked, StringBuilder text, List<CodeText> found)
        {
            int depth = 0;
            while (depth > 0 || (code[i] != '}' && code[i] != ':'))
            {
                if (IsString(code, i))
                {
                    i = ReadString(code, i, marked, found);
                    continue;
                }
                if (code[i] == '\'')
                {
                    i = AfterLetter(code, i);
                    continue;
                }
                depth += code[i] == '(' || code[i] == '[' || code[i] == '{' ? 1 : code[i] == ')' || code[i] == ']' || code[i] == '}' ? -1 : 0;
                i++;
            }
            int end = code.IndexOf('}', i);
            text.Append(code, i, end + 1 - i);
            return end + 1;
        }

        static int ReadEscaped(string code, int i, StringBuilder text)
        {
            char c = code[i + 1];
            if (c == 'u')
            {
                text.Append((char)System.Convert.ToInt32(code.Substring(i + 2, 4), 16));
                return i + 6;
            }
            text.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c);
            return i + 2;
        }
    }
}
