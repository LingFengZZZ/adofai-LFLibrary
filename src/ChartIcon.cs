using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    internal sealed class ChartIcon
    {
        public readonly RectTransform Rect;
        private readonly RawImage image;
        private readonly Text fallback;
        private LevelRecord record;
        private Texture applied;
        private float size;
        private bool colorized;

        public ChartIcon(UIFactory ui, Transform parent)
        {
            Rect = ui.Rect("ChartIcon", parent);
            var diamond = Rect.gameObject.AddComponent<DifficultyBadge>();
            diamond.ReferenceStyle = true;
            diamond.raycastTarget = false;
            image = ui.Rect("TrackArt", Rect).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            fallback = ui.Label("♪", Rect, 24, new Color(.78f, .88f, .96f));
            fallback.alignment = TextAnchor.MiddleCenter;
            UIFactory.Stretch(fallback.rectTransform);
            ColorTrackIcons.Apply(image, null);
        }

        public void Bind(LevelRecord value)
        {
            bool enabled = Main.Settings.IconColors;
            if (object.ReferenceEquals(record, value) && colorized == enabled) return;
            record = value;
            colorized = enabled;
            fallback.text = value != null && value.IsFolder ? "◇" : "♪";
            fallback.gameObject.SetActive(value != null);
            applied = null;
            ColorTrackIcons.Apply(image, null);
        }

        public void Place(float x, float y, float diameter)
        {
            UIFactory.Place(Rect, x, y, diameter, diameter);
            if (size == diameter) return;
            size = diameter;
            fallback.fontSize = Mathf.Max(12, Mathf.RoundToInt(size * .28f));
            FitTexture();
        }

        public void UpdateTexture(ColorTrackIcons icons)
        {
            if (record == null) return;
            Bind(record);
            var ready = icons.Get(record);
            if (!ready) ready = null;
            if (object.ReferenceEquals(ready, applied)) return;
            applied = ready;
            fallback.gameObject.SetActive(!ColorTrackIcons.Apply(image, ready));
            FitTexture();
        }

        private void FitTexture()
        {
            if (!applied || size <= 0) return;
            float w = applied.width, h = applied.height;
            float scale = ReferenceLayout.IconScale(size, w, h);
            UIFactory.Place(image.rectTransform, (size - w * scale) * .5f, (size - h * scale) * .5f, w * scale, h * scale);
        }
    }
}
