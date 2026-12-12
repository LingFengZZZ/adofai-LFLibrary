using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LFLibrary
{
    internal static class CardTextLayout
    {
        private static readonly Regex Whitespace = new Regex(@"\s+");
        private static readonly Regex CreditSeparators = new Regex(@"\s*[,，、;；|]\s*|\s+[&＆/＋+]\s+");
        private const string Ellipsis = "…";
        private static readonly char[] Space = { ' ' };

        public static string SingleLine(string text)
        {
            return Whitespace.Replace(text ?? "", " ").Trim();
        }

        public static string Title(string text, float width, Func<string, float> measure)
        {
            if (measure(text) <= width) return text;
            int[] elements = StringInfo.ParseCombiningCharacters(text);
            int split = PrefixLength(text, elements, width, "", measure);
            if (split == 0) return Ellipsize(text, width, measure, false);

            if (split < text.Length && text[split] != ' ')
            {
                int wordBreak = text.LastIndexOf(' ', split - 1);
                if (wordBreak >= split / 2 && wordBreak > 0) split = wordBreak;
            }
            string first = text.Substring(0, split).TrimEnd(Space);
            string remaining = Ellipsize(text.Substring(split).TrimStart(Space), width, measure, false);
            return remaining.Length == 0 ? first : first + "\n" + remaining;
        }

        public static string Ellipsize(string text, float width, Func<string, float> measure, bool credit)
        {
            if (measure(text) <= width) return text;
            if (measure(Ellipsis) > width) return "";
            int length = PrefixLength(text, StringInfo.ParseCombiningCharacters(text), width, Ellipsis, measure);
            if (credit)
            {
                int nameEnd = 0;
                foreach (Match separator in CreditSeparators.Matches(text))
                {
                    if (separator.Index > length) break;
                    nameEnd = separator.Index;
                }
                if (nameEnd > 0) length = nameEnd;
            }
            return text.Substring(0, length).TrimEnd(Space) + Ellipsis;
        }

        private static int PrefixLength(string text, int[] elements, float width, string suffix, Func<string, float> measure)
        {
            int low = 0, high = elements.Length;
            while (low < high)
            {
                int middle = low + (high - low + 1) / 2;
                int end = middle == elements.Length ? text.Length : elements[middle];
                if (measure(text.Substring(0, end).TrimEnd(Space) + suffix) <= width) low = middle;
                else high = middle - 1;
            }
            return low == elements.Length ? text.Length : elements[low];
        }
    }
}
