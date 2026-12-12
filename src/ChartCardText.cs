using System;
using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    internal sealed class ChartCardText
    {
        private readonly Text title, mapper, artist;
        private readonly int titleSize, wrappedSize;
        private LevelRecord record;
        private int language = -1, fittedWidth = -1;
        private string fullTitle, fullMapper, fullArtist;

        public ChartCardText(UIFactory ui, Transform parent, int titleSize, int wrappedSize, int creditSize)
        {
            this.titleSize = titleSize;
            this.wrappedSize = wrappedSize;
            title = ui.Label("", parent, titleSize);
            title.fontStyle = FontStyle.Bold;
            mapper = ui.Label("", parent, creditSize, ui.Muted);
            artist = ui.Label("", parent, creditSize, ui.Muted);
            title.horizontalOverflow = mapper.horizontalOverflow = artist.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = mapper.verticalOverflow = artist.verticalOverflow = VerticalWrapMode.Overflow;
        }

        public void Place(LevelRecord value, float left, float top, float width, float titleHeight, float creditHeight)
        {
            UIFactory.Place(title.rectTransform, left, top, width, titleHeight);
            UIFactory.Place(mapper.rectTransform, left, top + titleHeight + 2, width, creditHeight);
            UIFactory.Place(artist.rectTransform, left, top + titleHeight + 2 + creditHeight, width, creditHeight);

            if (!object.ReferenceEquals(value, record) || language != Main.Settings.Language)
            {
                record = value;
                language = Main.Settings.Language;
                fullTitle = CardTextLayout.SingleLine(value.Title);
                fullMapper = CardTextLayout.SingleLine(Localization.Credit(language, "mapper", value.Author));
                fullArtist = CardTextLayout.SingleLine(Localization.Credit(language, "composer", value.Artist));
                fittedWidth = -1;
            }

            // Interpolating cards change width each frame. Fit to a slightly narrower band.
            int available = Mathf.Max(0, Mathf.FloorToInt((width - 2f) / 4f) * 4);
            if (fittedWidth == available) return;
            fittedWidth = available;
            title.fontSize = titleSize;
            if (Measurer(title)(fullTitle) <= available)
                title.text = fullTitle;
            else
            {
                title.fontSize = wrappedSize;
                title.text = CardTextLayout.Title(fullTitle, available, Measurer(title));
            }
            mapper.text = CardTextLayout.Ellipsize(fullMapper, available, Measurer(mapper), true);
            artist.text = CardTextLayout.Ellipsize(fullArtist, available, Measurer(artist), true);
        }

        private static Func<string, float> Measurer(Text label)
        {
            var settings = label.GetGenerationSettings(Vector2.zero);
            var generator = label.cachedTextGeneratorForLayout;
            float pixelsPerUnit = label.pixelsPerUnit;
            return value => generator.GetPreferredWidth(value, settings) / pixelsPerUnit;
        }
    }
}
