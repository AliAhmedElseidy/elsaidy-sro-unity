using System.Collections.Generic;
using System.Text;

namespace Elsaidy.Sro.UI
{
    /// <summary>
    /// Lightweight pure-C# Arabic text shaper & RTL visual reorderer for Unity uGUI Text.
    /// Zero external dependencies: applies Unicode Presentation Forms-B contextual glyphs
    /// (Isolated / Initial / Medial / Final), Lam-Alef ligatures, and RTL reordering
    /// while preserving embedded LTR words, numbers, and Unity rich-text tags.
    /// </summary>
    public static class ArabicFixer
    {
        private struct Forms
        {
            public readonly char Iso;
            public readonly char Fin;
            public readonly char Ini;
            public readonly char Med;
            public readonly bool JoinsNext;

            public Forms(char iso, char fin, char ini = '\0', char med = '\0')
            {
                Iso = iso;
                Fin = fin;
                Ini = ini;
                Med = med;
                JoinsNext = ini != '\0' && med != '\0';
            }
        }

        private static readonly Dictionary<char, Forms> GlyphMap = new Dictionary<char, Forms>
        {
            { '\u0621', new Forms('\uFE80', '\uFE80') },                         // ء
            { '\u0622', new Forms('\uFE81', '\uFE82') },                         // آ
            { '\u0623', new Forms('\uFE83', '\uFE84') },                         // أ
            { '\u0624', new Forms('\uFE85', '\uFE86') },                         // ؤ
            { '\u0625', new Forms('\uFE87', '\uFE88') },                         // إ
            { '\u0626', new Forms('\uFE89', '\uFE8A', '\uFE8B', '\uFE8C') },     // ئ
            { '\u0627', new Forms('\uFE8D', '\uFE8E') },                         // ا
            { '\u0628', new Forms('\uFE8F', '\uFE90', '\uFE91', '\uFE92') },     // ب
            { '\u0629', new Forms('\uFE93', '\uFE94') },                         // ة
            { '\u062A', new Forms('\uFE95', '\uFE96', '\uFE97', '\uFE98') },     // ت
            { '\u062B', new Forms('\uFE99', '\uFE9A', '\uFE9B', '\uFE9C') },     // ث
            { '\u062C', new Forms('\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0') },     // ج
            { '\u062D', new Forms('\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4') },     // ح
            { '\u062E', new Forms('\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8') },     // خ
            { '\u062F', new Forms('\uFEA9', '\uFEAA') },                         // د
            { '\u0630', new Forms('\uFEAB', '\uFEAC') },                         // ذ
            { '\u0631', new Forms('\uFEAD', '\uFEAE') },                         // ر
            { '\u0632', new Forms('\uFEAF', '\uFEB0') },                         // ز
            { '\u0633', new Forms('\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4') },     // س
            { '\u0634', new Forms('\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8') },     // ش
            { '\u0635', new Forms('\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC') },     // ص
            { '\u0636', new Forms('\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0') },     // ض
            { '\u0637', new Forms('\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4') },     // ط
            { '\u0638', new Forms('\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8') },     // ظ
            { '\u0639', new Forms('\uFEC9', '\uFECA', '\uFECB', '\uFECC') },     // ع
            { '\u063A', new Forms('\uFECD', '\uFECE', '\uFECF', '\uFED0') },     // غ
            { '\u0640', new Forms('\u0640', '\u0640', '\u0640', '\u0640') },     // ـ tatweel
            { '\u0641', new Forms('\uFED1', '\uFED2', '\uFED3', '\uFED4') },     // ف
            { '\u0642', new Forms('\uFED5', '\uFED6', '\uFED7', '\uFED8') },     // ق
            { '\u0643', new Forms('\uFED9', '\uFEDA', '\uFEDB', '\uFEDC') },     // ك
            { '\u0644', new Forms('\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0') },     // ل
            { '\u0645', new Forms('\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4') },     // م
            { '\u0646', new Forms('\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8') },     // ن
            { '\u0647', new Forms('\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC') },     // ه
            { '\u0648', new Forms('\uFEED', '\uFEEE') },                         // و
            { '\u0649', new Forms('\uFEEF', '\uFEF0') },                         // ى
            { '\u064A', new Forms('\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4') },     // ي
            // Common Persian/Arabic extensions
            { '\u067E', new Forms('\uFB56', '\uFB57', '\uFB58', '\uFB59') },     // پ
            { '\u0686', new Forms('\uFB7A', '\uFB7B', '\uFB7C', '\uFB7D') },     // چ
            { '\u0698', new Forms('\uFB8A', '\uFB8B') },                         // ژ
            { '\u06AF', new Forms('\uFB92', '\uFB93', '\uFB94', '\uFB95') },     // گ
            { '\u06CC', new Forms('\uFBFC', '\uFBFD', '\uFBFE', '\uFBFF') },     // ی
            { '\u06A9', new Forms('\uFB8E', '\uFB8F', '\uFB90', '\uFB91') },     // ک
        };

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\u0750' && c <= '\u077F'))
                    return true;
            }
            return false;
        }

        private static bool IsDiacritic(char c)
        {
            return (c >= '\u064B' && c <= '\u065F') || c == '\u0670';
        }

        private static bool TryGetLamAlef(char next, bool joinPrev, out char ligature)
        {
            switch (next)
            {
                case '\u0622': ligature = joinPrev ? '\uFEF6' : '\uFEF5'; return true; // لآ
                case '\u0623': ligature = joinPrev ? '\uFEF8' : '\uFEF7'; return true; // لأ
                case '\u0625': ligature = joinPrev ? '\uFEFA' : '\uFEF9'; return true; // لإ
                case '\u0627': ligature = joinPrev ? '\uFEFC' : '\uFEFB'; return true; // لا
                default: ligature = '\0'; return false;
            }
        }

        /// <summary>
        /// Shapes and visually orders Arabic text right-to-left for Unity uGUI Text.
        /// Non-Arabic strings pass through unchanged with zero allocations.
        /// </summary>
        public static string Fix(string input)
        {
            if (!ContainsArabic(input)) return input;

            // 1) Strip diacritics for clean glyph joining and apply contextual forms + Lam-Alef
            var clean = new List<char>(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                if (!IsDiacritic(input[i])) clean.Add(input[i]);
            }

            var shaped = new List<char>(clean.Count);
            var isRtlChar = new List<bool>(clean.Count);

            for (int i = 0; i < clean.Count; i++)
            {
                char cur = clean[i];
                if (!GlyphMap.TryGetValue(cur, out Forms curF))
                {
                    shaped.Add(cur);
                    isRtlChar.Add(false);
                    continue;
                }

                bool joinPrev = i > 0 && GlyphMap.TryGetValue(clean[i - 1], out Forms prevF) && prevF.JoinsNext;

                // Lam-Alef ligatures
                if (cur == '\u0644' && i + 1 < clean.Count && TryGetLamAlef(clean[i + 1], joinPrev, out char lamAlef))
                {
                    shaped.Add(lamAlef);
                    isRtlChar.Add(true);
                    i++;
                    continue;
                }

                bool joinNext = curF.JoinsNext && i + 1 < clean.Count && GlyphMap.ContainsKey(clean[i + 1]);
                char outChar = joinPrev && joinNext ? curF.Med
                             : joinPrev ? curF.Fin
                             : joinNext ? curF.Ini
                             : curF.Iso;
                shaped.Add(outChar);
                isRtlChar.Add(true);
            }

            // 2) Reverse entire run for RTL presentation, while keeping contiguous LTR tokens forward
            var sb = new StringBuilder(shaped.Count);
            int idx = shaped.Count - 1;
            while (idx >= 0)
            {
                if (isRtlChar[idx] || IsNeutralForRtl(shaped[idx]))
                {
                    sb.Append(MirrorBracket(shaped[idx]));
                    idx--;
                }
                else
                {
                    int end = idx;
                    int start = idx;
                    while (start > 0 && !isRtlChar[start - 1] && !IsNeutralForRtl(shaped[start - 1]))
                        start--;
                    for (int j = start; j <= end; j++)
                        sb.Append(shaped[j]);
                    idx = start - 1;
                }
            }
            return sb.ToString();
        }

        private static bool IsNeutralForRtl(char c)
        {
            return c == ' ' || c == '!' || c == '?' || c == '\u061F' || c == '\u060C' ||
                   c == '.' || c == ',' || c == ':' || c == ';' || c == '(' || c == ')';
        }

        private static char MirrorBracket(char c)
        {
            if (c == '(') return ')';
            if (c == ')') return '(';
            return c;
        }
    }
}
