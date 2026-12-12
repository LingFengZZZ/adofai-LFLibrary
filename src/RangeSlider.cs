using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LFLibrary
{
    // Two-handle difficulty range. The track shows the same colour ramp the difficulty
    // labels use, so the selected band is readable without extra legend text.
    public sealed class RangeSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public const int Maximum = 10;
        private const float UnratedShare = 1f / Maximum; // difficulty 0 occupies the first eighth

        private RectTransform track;
        private RectTransform minHandle;
        private RectTransform maxHandle;
        private Action<int, int> changed;
        private Action committed;
        private int minValue, maxValue;
        private float lastWidth = -1;
        private int dragIndex = -1;

        public void Initialize(UIFactory ui, int min, int max, Action<int, int> onChanged, Action onCommitted)
        {
            changed = onChanged;
            committed = onCommitted;
            var background = ui.GlassPanel("Track", transform, new Color(.74f, .81f, .90f), 3f);
            track = background.rectTransform;
            UIFactory.Stretch(track, 0, 6, 0, 6);
            var ramp = new GameObject("Ramp", typeof(RectTransform), typeof(RawImage));
            ramp.transform.SetParent(track, false);
            var image = ramp.GetComponent<RawImage>();
            image.texture = BuildRamp();
            image.color = Color.white;
            image.raycastTarget = false;
            image.uvRect = new Rect(0, 0, 1, 1);
            UIFactory.Stretch((RectTransform)ramp.transform, 1, 1, 1, 1);
            minHandle = Handle(ui, "MinHandle", 0);
            maxHandle = Handle(ui, "MaxHandle", 1);
            SetValues(min, max);
        }

        private RectTransform Handle(UIFactory ui, string name, int index)
        {
            var panel = ui.GlassPanel(name, transform, Color.white, 3f);
            panel.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Accent;
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0, .5f);
            panel.rectTransform.pivot = new Vector2(.5f, .5f);
            panel.rectTransform.sizeDelta = new Vector2(10, 20);
            panel.raycastTarget = true;
            var drag = panel.gameObject.AddComponent<RangeHandle>();
            drag.Owner = this;
            drag.Index = index;
            return panel.rectTransform;
        }

        public void SetValues(int min, int max)
        {
            minValue = Mathf.Clamp(min, 0, Maximum);
            maxValue = Mathf.Clamp(max, 0, Maximum);
            if (minValue > maxValue) minValue = maxValue;
            Apply(false);
        }

        public int Min { get { return minValue; } }
        public int Max { get { return maxValue; } }

        // Pressing must not jump the handle; movement starts on the next drag event.
        public void BeginDrag(int index, PointerEventData eventData) { dragIndex = index; }

        // Clicking the track itself moves the nearest handle; with both handles stacked the
        // direction decides which one opens up.
        public void OnPointerDown(PointerEventData eventData) { SetFromTrack(eventData); }
        public void OnDrag(PointerEventData eventData) { SetFromTrack(eventData); }

        private void SetFromTrack(PointerEventData eventData)
        {
            if (!track || track.rect.width <= 0) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position,
                eventData.pressEventCamera, out local)) return;
            float position = Mathf.Clamp01(local.x / track.rect.width);
            int value = Mathf.RoundToInt(position * Maximum);
            int target;
            if (minValue == maxValue) target = value < minValue ? 0 : 1;
            else target = Mathf.Abs(value - minValue) <= Mathf.Abs(value - maxValue) ? 0 : 1;
            dragIndex = target;
            if (target == 0) minValue = Mathf.Min(value, maxValue);
            else maxValue = Mathf.Max(value, minValue);
            Apply(true);
        }

        public void Drag(int index, PointerEventData eventData)
        {
            if (!track || track.rect.width <= 0) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position,
                eventData.pressEventCamera, out local)) return;
            float position = Mathf.Clamp01(local.x / track.rect.width);
            int value = Mathf.RoundToInt(position * Maximum);
            if (dragIndex < 0) dragIndex = index;
            if (minValue == maxValue)
            {
                // Both handles share one spot, so only the topmost receives the press. Pick
                // the side the finger moves towards and keep it for the rest of the drag;
                // otherwise a range stuck at 10-10 can never be opened again.
                if (value < minValue) dragIndex = 0;
                else if (value > maxValue) dragIndex = 1;
                else return;
            }
            if (dragIndex == 0) minValue = Mathf.Min(value, maxValue);
            else maxValue = Mathf.Max(value, minValue);
            Apply(true);
        }

        public void Release()
        {
            dragIndex = -1;
            if (committed != null) committed();
        }

        // The canvas is rebuilt on resize, so handle positions are refreshed with it.
        private void LateUpdate()
        {
            if (!track) return;
            if (Mathf.Abs(track.rect.width - lastWidth) > .5f) Apply(false);
        }

        private void Apply(bool notify)
        {
            if (!track) return;
            float width = track.rect.width;
            lastWidth = width;
            Position(minHandle, minValue, width);
            Position(maxHandle, maxValue, width);
            if (notify && changed != null) changed(minValue, maxValue);
        }

        private static void Position(RectTransform handle, int value, float width)
        {
            if (!handle) return;
            handle.anchoredPosition = new Vector2(value * width / Maximum, 0);
        }

        private static Texture2D BuildRamp()
        {
            const int length = 256;
            var texture = new Texture2D(length, 1, TextureFormat.RGBA32, false);
            var pixels = new Color[length];
            for (int x = 0; x < length; x++)
            {
                float t = x / (float)(length - 1);
                Color color;
                if (t < UnratedShare)
                {
                    color = new Color(.52f, .54f, .57f, 1f); // difficulty 0 / folders
                }
                else
                {
                    string hex = LibraryModel.DifficultyColorHex((t - UnratedShare) / (1f - UnratedShare));
                    if (!ColorUtility.TryParseHtmlString("#" + hex, out color)) color = Color.white;
                }
                pixels[x] = color;
            }
            texture.SetPixels(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply(false, true);
            return texture;
        }
    }

    internal sealed class RangeHandle : MonoBehaviour, IDragHandler, IPointerDownHandler, IEndDragHandler
    {
        public RangeSlider Owner;
        public int Index;

        public void OnPointerDown(PointerEventData eventData) { if (Owner) Owner.BeginDrag(Index, eventData); }
        public void OnDrag(PointerEventData eventData) { if (Owner) Owner.Drag(Index, eventData); }
        public void OnEndDrag(PointerEventData eventData) { if (Owner) Owner.Release(); }
    }
}
