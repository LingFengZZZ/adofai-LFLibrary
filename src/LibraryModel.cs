using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace LFLibrary
{
    public enum LibrarySource { All, Workshop, Local, Favorites }
    public enum LibrarySort { Title, Artist, Author, Difficulty, Recent }

    public sealed class LevelRecord
    {
        public string Key, Title, Artist, Author, Description, Directory, IconPath, PreviewPath, Hash;
        public string ParentFolder;
        public string IconColorHex = "FFFFFF";
        public string[] Tags = new string[0];
        public int Difficulty;
        public bool IsWorkshop, IsFolder;
        public bool SeizureWarning;
        public string SearchText;
    }

    public static class LibraryModel
    {
        private static readonly Regex RichTags = new Regex("<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex DescriptionBreaks = new Regex(@"<\s*(?:br\s*/?|/p)\s*>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex DescriptionTags = new Regex(
            @"</?(?:b|i|u|s|strikethrough|color|alpha|size|font|material|align|line-height|line-indent|indent|margin|margin-left|margin-right|cspace|mspace|voffset|pos|width|link|mark|style|noparse|nobr|uppercase|lowercase|smallcaps|sub|sup|p)(?:\s+[^<>]*|=[^<>]*)?>|<#[0-9a-f]{6}(?:[0-9a-f]{2})?>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly int[] DifficultyStops = { 0x48D88A, 0xE4D34E, 0xEA6262, 0xA879E8 };
        public static string Plain(string text) { return RichTags.Replace(text ?? "", ""); }
        public static string Normalize(string text) { return Plain(text).ToLowerInvariant(); }

        // Descriptions contain prose as well as Unity/TMP markup. A generic <...>
        // expression deletes ordinary content such as <中文简介> or "1 < 2 > 0".
        public static string DescriptionText(string text)
        {
            text = DescriptionBreaks.Replace(text ?? "", "\n");
            text = DescriptionTags.Replace(text, "");
            text = text.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\u2028', '\n').Replace('\u2029', '\n');
            var result = new StringBuilder(text.Length);
            foreach (char c in text)
                if ((!char.IsControl(c) || c == '\n' || c == '\t') && c != '\uFEFF') result.Append(c);
            return result.ToString().Trim();
        }

        public static bool IsDescriptionPlaceholder(string text)
        {
            text = DescriptionText(text).TrimEnd('。', '.', '!', '！').Trim();
            if (string.IsNullOrWhiteSpace(text)) return true;
            string[] placeholders = { "该谱面暂无简介", "暂无简介", "没有简介", "无简介", "无描述", "暂无描述", "No description", "No description provided", "No description available", "설명이 없습니다", "紹介文はありません" };
            return placeholders.Any(value => string.Equals(text, value, StringComparison.OrdinalIgnoreCase));
        }

        // A localized index placeholder must not prevent checking actual level metadata.
        public static string ChooseDescription(string indexed, string fileText, bool completed, bool error, int language, string localized = null)
        {
            localized = DescriptionText(localized);
            if (!string.IsNullOrWhiteSpace(localized)) return localized;
            fileText = DescriptionText(fileText);
            if (!string.IsNullOrWhiteSpace(fileText)) return fileText;
            if (!IsDescriptionPlaceholder(indexed)) return indexed;
            return Localization.Text(language, !completed ? "descriptionLoading" : error ? "descriptionReadError" : "noDescription");
        }

        // Difficulty 1/4/7/10 lands on green/yellow/red/purple; each label
        // gets a subtle light-to-saturated character gradient within that band.
        public static string DifficultyRichText(int difficulty)
        { return DifficultyRichText(difficulty, 1); }

        public static string DifficultyRichText(int difficulty, int language)
        {
            if (difficulty <= 0) return "<color=#858A92>" + Localization.Text(language, "difficulty") + " —</color>";
            string label = Localization.Text(language, "difficulty") + " " + difficulty;
            float progress = Math.Max(0, Math.Min(1, (difficulty - 1) / 9f));
            int baseRgb = DifficultyRgb(progress);
            var output = new StringBuilder(label.Length * 32);
            for (int i = 0; i < label.Length; i++)
            {
                float position = label.Length <= 1 ? .5f : i / (float)(label.Length - 1);
                float brightness = .78f + position * .30f;
                int r = Math.Min(255, (int)(((baseRgb >> 16) & 255) * brightness));
                int g = Math.Min(255, (int)(((baseRgb >> 8) & 255) * brightness));
                int b = Math.Min(255, (int)((baseRgb & 255) * brightness));
                output.Append("<color=#").Append(r.ToString("X2")).Append(g.ToString("X2")).Append(b.ToString("X2"))
                    .Append(">").Append(label[i]).Append("</color>");
            }
            return output.ToString();
        }

        public static string DifficultyColorHex(float progress)
        { return DifficultyRgb(progress).ToString("X6"); }

        private static int DifficultyRgb(float progress)
        {
            progress = Math.Max(0, Math.Min(1, progress));
            float position = progress * (DifficultyStops.Length - 1);
            int segment = Math.Min(DifficultyStops.Length - 2, (int)position);
            float t = position - segment;
            int left = DifficultyStops[segment], right = DifficultyStops[segment + 1];
            int r = (int)Math.Round(((left >> 16) & 255) + (((right >> 16) & 255) - ((left >> 16) & 255)) * t);
            int g = (int)Math.Round(((left >> 8) & 255) + (((right >> 8) & 255) - ((left >> 8) & 255)) * t);
            int b = (int)Math.Round((left & 255) + ((right & 255) - (left & 255)) * t);
            return (r << 16) | (g << 8) | b;
        }

        public static List<LevelRecord> Query(IEnumerable<LevelRecord> records, string query,
            LibrarySource source, LibrarySort sort, Func<string, bool> favorite,
            Func<string, string> userTags, Func<string, long> lastPlayed,
            int minDifficulty = 0, int maxDifficulty = 10)
        {
            var terms = Normalize(query).Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var filtered = records.Where(r =>
                (source != LibrarySource.Workshop || r.IsWorkshop) &&
                (source != LibrarySource.Local || !r.IsWorkshop) &&
                (source != LibrarySource.Favorites || favorite(r.Key)) &&
                r.Difficulty >= minDifficulty && r.Difficulty <= maxDifficulty &&
                terms.All(term => ((r.SearchText ?? "") + " " + Normalize(userTags(r.Key))).Contains(term)));
            IOrderedEnumerable<LevelRecord> ordered;
            switch (sort)
            {
                case LibrarySort.Artist: ordered = filtered.OrderBy(r => r.Artist, StringComparer.CurrentCultureIgnoreCase); break;
                case LibrarySort.Author: ordered = filtered.OrderBy(r => r.Author, StringComparer.CurrentCultureIgnoreCase); break;
                case LibrarySort.Difficulty: ordered = filtered.OrderByDescending(r => r.Difficulty); break;
                case LibrarySort.Recent: ordered = filtered.OrderByDescending(r => lastPlayed(r.Key)); break;
                default: ordered = filtered.OrderBy(r => r.Title, StringComparer.CurrentCultureIgnoreCase); break;
            }
            return ordered.ThenBy(r => r.Key, StringComparer.Ordinal).ToList();
        }

        public static int Columns(float width, bool grid)
        { return grid ? Math.Max(1, (int)((width + 14) / 242)) : 1; }

        public static void VisibleRange(int count, int columns, float stride, float scroll,
            float height, out int first, out int last)
        {
            first = Math.Max(0, ((int)Math.Floor(Math.Max(0, scroll) / stride) - 1) * columns);
            last = Math.Min(count, ((int)Math.Ceiling((Math.Max(0, scroll) + height) / stride) + 1) * columns);
            first = Math.Min(first, count);
        }

        // Preview metadata may contain relative paths. Do not allow it to read outside the item.
        public static string SafeAssetPath(string directory, string relative)
        {
            if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(relative)) return null;
            try
            {
                if (System.IO.Path.IsPathRooted(relative)) return null;
                string root = System.IO.Path.GetFullPath(directory).TrimEnd('\\', '/') + System.IO.Path.DirectorySeparatorChar;
                string full = System.IO.Path.GetFullPath(System.IO.Path.Combine(root, relative));
                return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
            }
            catch { return null; }
        }
    }
}
