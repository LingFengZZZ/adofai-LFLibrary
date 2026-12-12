using System.Globalization;

namespace LFLibrary
{
    // A clear judgement is the hit-margin preset the clear happened under:
    // Lenient (宽判) < Normal (标判) < Strict (严判). Accuracy is kept in the game's own
    // scale (1.0 = 100%, and it can exceed 1 with speed multipliers), so display multiplies
    // by 100 exactly once.
    public static class LevelStats
    {
        public const int MarginNone = 0, MarginLenient = 1, MarginNormal = 2, MarginStrict = 3;

        public static int MarginFromDifficulty(int difficulty)
        {
            switch (difficulty)
            {
                case 0: return MarginLenient;
                case 1: return MarginNormal;
                case 2: return MarginStrict;
                default: return MarginNone;
            }
        }

        public static int BetterJudgement(int current, int candidate)
        { return candidate > current ? candidate : current; }

        public static float BetterAccuracy(float current, float candidate)
        { return candidate > current ? candidate : current; }

        public static string JudgeKey(int judgement)
        {
            switch (judgement)
            {
                case MarginStrict: return "judgeStrict";
                case MarginNormal: return "judgeNormal";
                case MarginLenient: return "judgeLenient";
                default: return "judgeNone";
            }
        }

        public static string FormatAccuracy(float fraction)
        { return fraction > 0f ? (fraction * 100f).ToString("0.00", CultureInfo.InvariantCulture) + "%" : "\u2014"; }
    }
}
