using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LFLibrary
{
    // Single-handle 0..1 slider used by the RGB colour picker. Dragging anywhere on the
    // track moves the handle; the parent receives relative positions from the event system.
    public sealed class ColorChannelSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private RectTransform track;
        private RectTransform handle;
        private Image fill;
        private Action<float> changed;
        private float value;
        private float lastWidth = -1f;

        public void Initialize(UIFactory ui, Color tint, Action<float> onChanged)
        {
            track = (RectTransform)transform;
            changed = onChanged;
            var fillImage = ui.Panel("Fill", transform, new Color(tint.r, tint.g, tint.b, .85f));
            fill = fillImage;
            fill.raycastTarget = false;
            var knob = ui.GlassPanel("Handle", transform, new Color(1f, 1f, 1f, .95f), 3f);
            knob.raycastTarget = true;
            handle = knob.rectTransform;
            handle.sizeDelta = new Vector2(9, 16);
            Apply();
        }

        public void SetValue(float v)
        {
            value = Mathf.Clamp01(v);
            Apply();
        }

        public void OnPointerDown(PointerEventData eventData) { Drag(eventData); }
        public void OnDrag(PointerEventData eventData) { Drag(eventData); }

        private void LateUpdate()
        {
            if (!track) return;
            if (Mathf.Abs(track.rect.width - lastWidth) > .5f) Apply();
        }

        private void Drag(PointerEventData eventData)
        {
            if (!track) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position,
                eventData.pressEventCamera, out local)) return;
            value = Mathf.Clamp01(local.x / Mathf.Max(1f, track.rect.width));
            Apply();
            if (changed != null) changed(value);
        }

        private void Apply()
        {
            if (!track) return;
            float width = track.rect.width;
            lastWidth = width;
            if (handle)
            {
                handle.anchorMin = handle.anchorMax = new Vector2(0, .5f);
                handle.pivot = new Vector2(.5f, .5f);
                handle.anchoredPosition = new Vector2(value * width, 0);
            }
            if (fill)
            {
                fill.rectTransform.anchorMin = new Vector2(0, 0);
                fill.rectTransform.anchorMax = new Vector2(Mathf.Max(.0001f, value), 1);
                fill.rectTransform.offsetMin = Vector2.zero;
                fill.rectTransform.offsetMax = Vector2.zero;
            }
        }
    }
}
