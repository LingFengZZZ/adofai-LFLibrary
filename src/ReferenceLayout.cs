using System;

namespace LFLibrary
{
    internal static class ReferenceLayout
    {
        public const float Width = 2048, Height = 1152;
        public const int SlotCount = 4;
        private static readonly float[] Left = { 156, 252, 158, 160 };
        private static readonly float[] Top = { 182, 343, 592, 803 };
        private static readonly float[] CardWidth = { 600, 700, 670, 655 };
        private static readonly float[] CardHeight = { 182, 202, 208, 205 };
        private static readonly float[] Diamond = { 195, 232, 232, 221 };

        public static float Scale(float width, float height)
        {
            return Math.Min(width / Width, height / Height);
        }

        public static float First(float position, int count)
        {
            return Math.Max(0, Math.Min(Math.Max(0, count - SlotCount), position - 1));
        }

        public static float ArrowTip(float width, float height)
        {
            return Math.Min(width * .30f, height * .54f);
        }

        public static float TextWidth(float width, float height, float diamond, float spacing)
        {
            return width - diamond - spacing - ArrowTip(width - diamond * .5f, height) - 12;
        }

        public static float IconScale(float diameter, float width, float height)
        {
            // A centered rectangle fits a diamond when its width plus height fits the diameter.
            return diameter * .65f / (width + height);
        }

        public static float Opacity(float slot)
        {
            return Math.Max(0, Math.Min(1, Math.Min(slot + 1, SlotCount - slot)));
        }

        public static void Card(float slot, out float x, out float y, out float width, out float height, out float badge)
        {
            int a = Math.Max(0, Math.Min(SlotCount - 2, (int)Math.Floor(slot)));
            float t = slot - a;
            x = Interpolate(Left, a, Math.Max(0, Math.Min(1, t)));
            y = Interpolate(Top, a, t);
            width = Interpolate(CardWidth, a, Math.Max(0, Math.Min(1, t)));
            height = Interpolate(CardHeight, a, Math.Max(0, Math.Min(1, t)));
            badge = Interpolate(Diamond, a, Math.Max(0, Math.Min(1, t)));
        }

        private static float Interpolate(float[] values, int a, float t)
        {
            return values[a] + (values[a + 1] - values[a]) * t;
        }
    }
}
