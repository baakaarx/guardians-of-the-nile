using System.Collections.Generic;
using System.Text;

namespace Nile
{
    /// <summary>
    /// Lightweight Arabic text shaper for Unity's legacy IMGUI / GUI.Label rendering.
    /// Unity's built-in font does not do contextual letter joining nor right-to-left ordering,
    /// so Arabic strings render as disconnected letters in reverse order. This class maps each
    /// letter to the correct Arabic Presentation Forms-B glyph and reorders the line visually.
    /// Supports: isolated / initial / medial / final forms, lam-alef ligatures, tatweel,
    /// combining marks (harakat stay attached to their letter) and embedded LTR runs
    /// (numbers and Latin words keep their own reading direction).
    /// </summary>
    public static class ArabicShaper
    {
        /// <summary>Set to false when using a text renderer that already shapes Arabic (e.g. RTL TMP plugin).</summary>
        public static bool Enabled = true;

        // Letters whose presentation forms we know, in table order.
        private const string Bases = "\u0621\u0622\u0623\u0624\u0625\u0626\u0627\u0629\u0628\u062A\u062B\u062C\u062D\u062E\u062F\u0630\u0631\u0632\u0633\u0634\u0635\u0636\u0637\u0638\u0639\u063A\u0641\u0642\u0643\u0644\u0645\u0646\u0647\u0648\u0649\u064A";

        private static readonly char[] Isolated =
        {
            '\uFE80','\uFE81','\uFE83','\uFE85','\uFE87','\uFE89','\uFE8D','\uFE93','\uFE8F','\uFE95',
            '\uFE99','\uFE9D','\uFEA1','\uFEA5','\uFEA9','\uFEAB','\uFEAD','\uFEAF','\uFEB1','\uFEB5',
            '\uFEB9','\uFEBD','\uFEC1','\uFEC5','\uFEC9','\uFECD','\uFED1','\uFED5','\uFED9','\uFEDD',
            '\uFEE1','\uFEE5','\uFEE9','\uFEED','\uFEEF','\uFEF1'
        };

        private static readonly char[] Final =
        {
            '\0','\uFE82','\uFE84','\uFE86','\uFE88','\uFE8A','\uFE8E','\uFE94','\uFE90','\uFE96',
            '\uFE9A','\uFE9E','\uFEA2','\uFEA6','\uFEAA','\uFEAC','\uFEAE','\uFEB0','\uFEB2','\uFEB6',
            '\uFEBA','\uFEBE','\uFEC2','\uFEC6','\uFECA','\uFECE','\uFED2','\uFED6','\uFEDA','\uFEDE',
            '\uFEE2','\uFEE6','\uFEEA','\uFEEE','\uFEF0','\uFEF2'
        };

        private static readonly char[] Initial =
        {
            '\0','\0','\0','\0','\0','\uFE8B','\0','\0','\uFE91','\uFE97',
            '\uFE9B','\uFE9F','\uFEA3','\uFEA7','\0','\0','\0','\0','\uFEB3','\uFEB7',
            '\uFEBB','\uFEBF','\uFEC3','\uFEC7','\uFECB','\uFECF','\uFED3','\uFED7','\uFEDB','\uFEDF',
            '\uFEE3','\uFEE7','\uFEEB','\0','\0','\uFEF3'
        };

        private static readonly char[] Medial =
        {
            '\0','\0','\0','\0','\0','\uFE8C','\0','\0','\uFE92','\uFE98',
            '\uFE9C','\uFEA0','\uFEA4','\uFEA8','\0','\0','\0','\0','\uFEB4','\uFEB8',
            '\uFEBC','\uFEC0','\uFEC4','\uFEC8','\uFECC','\uFED0','\uFED4','\uFED8','\uFEDC','\uFEE0',
            '\uFEE4','\uFEE8','\uFEEC','\0','\0','\uFEF4'
        };

        private static int IndexOfBase(char c)
        {
            for (int i = 0; i < Bases.Length; i++)
                if (Bases[i] == c) return i;
            return -1;
        }

        public static bool IsArabic(char c)
        {
            return (c >= '\u0600' && c <= '\u06FF') || (c >= '\u0750' && c <= '\u077F') ||
                   (c >= '\uFB50' && c <= '\uFDFF') || (c >= '\uFE70' && c <= '\uFEFF');
        }

        public static bool ContainsArabic(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
                if (IsArabic(text[i])) return true;
            return false;
        }

        private static bool IsMark(char c)
        {
            return (c >= '\u064B' && c <= '\u065F') || c == '\u0670' || c == '\u06D6' || c == '\u06D7' ||
                   (c >= '\u06D8' && c <= '\u06DF') || (c >= '\u06E0' && c <= '\u06E4') ||
                   (c >= '\u06E7' && c <= '\u06E8') || (c >= '\u06EA' && c <= '\u06ED');
        }

        private static bool IsWordChar(char c)
        {
            return IndexOfBase(c) >= 0 || c == '\u0640';
        }

        private static bool CanJoinNext(char c)
        {
            if (c == '\u0640') return true;
            int i = IndexOfBase(c);
            return i >= 0 && Initial[i] != '\0';
        }

        private static bool CanJoinPrevious(char c)
        {
            if (c == '\u0640') return true;
            int i = IndexOfBase(c);
            return i >= 0 && Final[i] != '\0';
        }

        private static bool IsLtrClusterChar(char c)
        {
            bool latin = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
            bool symbol = c == '.' || c == ',' || c == ':' || c == '%' || c == '+' || c == '/' ||
                          c == '-' || c == '_' || c == '\'' || c == '*' || c == '#' || c == '$';
            return latin || symbol;
        }

        private static char Mirror(char c)
        {
            if (c == '(') return ')';
            if (c == ')') return '(';
            if (c == '[') return ']';
            if (c == ']') return '[';
            if (c == '{') return '}';
            if (c == '}') return '{';
            if (c == '<') return '>';
            if (c == '>') return '<';
            return c;
        }

        /// <summary>Shapes and reorders an Arabic string for visual (RTL) display.</summary>
        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input) || !Enabled || !ContainsArabic(input)) return input;

            int count = input.Length;
            var text = new List<string>(count);
            var baseChar = new List<char>(count);
            var removable = new List<bool>(count);

            for (int i = 0; i < count; i++)
            {
                char c = input[i];
                if (IsMark(c) && text.Count > 0)
                {
                    text[text.Count - 1] = text[text.Count - 1] + c;
                    continue;
                }
                text.Add(c.ToString());
                baseChar.Add(c);
                removable.Add(false);
            }

            int total = text.Count;
            for (int i = 0; i < total; i++)
            {
                char c = baseChar[i];
                if (c == '\u0640' || !IsWordChar(c)) continue;

                bool joinPrev = i > 0 && IsWordChar(baseChar[i - 1]) && CanJoinNext(baseChar[i - 1]);
                bool joinNext = i + 1 < total && IsWordChar(baseChar[i + 1]) && CanJoinPrevious(baseChar[i + 1]);

                // Lam + alef becomes a single mandatory ligature.
                if (c == '\u0644' && joinNext && IsAlefVariant(baseChar[i + 1]))
                {
                    char ligature = LamAlef(baseChar[i + 1], joinPrev);
                    text[i] = ligature.ToString();
                    text[i + 1] = string.Empty;
                    removable[i + 1] = true;
                    continue;
                }

                int index = IndexOfBase(c);
                if (index < 0) continue;
                char form;
                if (joinPrev && joinNext) form = Medial[index];
                else if (joinPrev) form = Final[index];
                else if (joinNext) form = Initial[index];
                else form = Isolated[index];
                if (form == '\0') form = Isolated[index];
                text[i] = form.ToString();
            }

            var builder = new StringBuilder(count + 8);
            int cursor = total - 1;
            while (cursor >= 0)
            {
                if (removable[cursor])
                {
                    cursor--;
                    continue;
                }

                if (IsLtrClusterChar(baseChar[cursor]))
                {
                    int end = cursor;
                    while (cursor >= 0 && (removable[cursor] || IsLtrClusterChar(baseChar[cursor]))) cursor--;
                    for (int k = cursor + 1; k <= end; k++)
                        if (!removable[k]) builder.Append(text[k]);
                    continue;
                }

                char single = baseChar[cursor];
                if (text[cursor].Length == 1) builder.Append(Mirror(single));
                else builder.Append(text[cursor]);
                cursor--;
            }

            return builder.ToString();
        }

        private static bool IsAlefVariant(char c)
        {
            return c == '\u0622' || c == '\u0623' || c == '\u0625' || c == '\u0627';
        }

        private static char LamAlef(char alef, bool joinPrev)
        {
            switch (alef)
            {
                case '\u0622': return joinPrev ? '\uFEF6' : '\uFEF5'; // lam + alef madda
                case '\u0623': return joinPrev ? '\uFEF8' : '\uFEF7'; // lam + alef hamza above
                case '\u0625': return joinPrev ? '\uFEFA' : '\uFEF9'; // lam + alef hamza below
                default: return joinPrev ? '\uFEFC' : '\uFEFB';       // lam + alef
            }
        }
    }
}
