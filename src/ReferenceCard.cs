using System;
using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    internal sealed class ReferenceCard
    {
        public readonly RectTransform Root;
        private readonly CanvasGroup visibility;
        private readonly ChamferedGraphic surface;
        private readonly ChartIcon icon;
        private readonly ChartCardText text;
        private LevelRecord record;
        private string lastClickKey;
        private float lastClickTime;

        public ReferenceCard(UIFactory ui, Transform parent, Action<LevelRecord> select, Action<LevelRecord> play)
        {
            var hit = ui.Panel("Chart", parent, Color.clear, false);
            hit.canvasRenderer.cullTransparentMesh = false;
            Root = hit.rectTransform;
            visibility = Root.gameObject.AddComponent<CanvasGroup>();
            var button = Root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                var requested = record;
                if (requested == null) return;
                bool doubleClick = lastClickKey == requested.Key && Time.unscaledTime - lastClickTime < .30f;
                lastClickKey = requested.Key;
                lastClickTime = Time.unscaledTime;
                if (doubleClick) play(requested);
                else select(requested);
            });
            surface = ui.ArrowPanel("ChartFace", Root);
            surface.raycastTarget = false;
            icon = new ChartIcon(ui, Root);
            text = new ChartCardText(ui, Root, 38, 27, 24);
        }

        public void Place(LevelRecord value, float slot, bool focused)
        {
            if (!object.ReferenceEquals(record, value))
            {
                lastClickKey = null;
                record = value;
                icon.Bind(value);
            }
            float x, y, width, height, diamond;
            ReferenceLayout.Card(slot, out x, out y, out width, out height, out diamond);
            float textLeft = diamond + 15;
            float textWidth = ReferenceLayout.TextWidth(width, height, diamond, 15);
            UIFactory.Place(Root, x, y, width, height);
            UIFactory.Place(surface.rectTransform, diamond * .5f, 0, width - diamond * .5f, height);
            icon.Place(0, (height - diamond) * .5f, diamond);
            text.Place(value, textLeft, height * .16f, textWidth, 68, 30);
            surface.color = focused ? Color.white : new Color(.94f, .96f, 1f, .90f);
            visibility.alpha = ReferenceLayout.Opacity(slot);
            visibility.blocksRaycasts = visibility.alpha >= .2f;
        }

        public void UpdateTexture(ColorTrackIcons icons)
        {
            if (Root.gameObject.activeInHierarchy) icon.UpdateTexture(icons);
        }
    }
}
