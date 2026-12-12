using System;

namespace LFLibrary
{
    // Dimensions are in canvas units. CanvasScaler.Expand guarantees at least 1440 × 900.
    public sealed class WindowLayout
    {
        public const float BodyTop = 76f, ListTop = 250f, OverviewHeight = 94f;
        private const float Margin = 30f, ColumnGap = 42f;
        public const float ToolLeft = 14f, ToolSize = 38f, ToolGap = 6f, GridInset = 66f;
        public readonly float BrowserLeft, BrowserWidth, DetailLeft, DetailWidth;
        public float ToolCenter { get { return ListTop + ViewportHeight * .5f; } }
        public readonly float DetailHeight, ViewportHeight, ArtworkHeight, OverviewTop, WarningTop, ActionTop;

        public WindowLayout(float canvasWidth, float canvasHeight)
        {
            BrowserLeft = Margin;
            float available = canvasWidth - BrowserLeft - ColumnGap - Margin;
            BrowserWidth = Math.Min(780f, available * .47f);
            DetailLeft = BrowserLeft + BrowserWidth + ColumnGap;
            DetailWidth = canvasWidth - DetailLeft - Margin;
            DetailHeight = canvasHeight - BodyTop - Margin;
            ViewportHeight = DetailHeight - ListTop - 31f;
            ActionTop = DetailHeight - 46f;
            WarningTop = ActionTop - 38f;
            OverviewTop = WarningTop - OverviewHeight - 8f;
            ArtworkHeight = OverviewTop - 10f;
        }
    }
}
