using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LFLibrary
{
    // Hue/saturation wheel. The wheel rect keeps a centered pivot so a local point maps
    // directly to an angle (hue) and a distance (saturation).
    public sealed class ColorWheelControl : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private RectTransform wheel;
        private RectTransform handle;
        private Action<float, float> changed;
        private float hue, saturation;

        public void Initialize(RectTransform wheelRect, RectTransform handleRect, Action<float, float> onChanged)
        {
            wheel = wheelRect;
            handle = handleRect;
            changed = onChanged;
            PositionHandle();
        }

        public void SetValue(float h, float s)
        {
            hue = Mathf.Repeat(h, 1f);
            saturation = Mathf.Clamp01(s);
            PositionHandle();
        }

        public void OnPointerDown(PointerEventData eventData) { Drag(eventData); }
        public void OnDrag(PointerEventData eventData) { Drag(eventData); }

        private void Drag(PointerEventData eventData)
        {
            if (!wheel) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(wheel, eventData.position,
                eventData.pressEventCamera, out local)) return;
            float radius = Mathf.Max(1f, wheel.rect.width * .5f);
            hue = Mathf.Repeat(Mathf.Atan2(local.y, local.x) / (Mathf.PI * 2f), 1f);
            saturation = Mathf.Clamp01(local.magnitude / radius);
            PositionHandle();
            if (changed != null) changed(hue, saturation);
        }

        private void PositionHandle()
        {
            if (!wheel || !handle) return;
            float radius = Mathf.Max(1f, wheel.rect.width * .5f);
            float angle = hue * Mathf.PI * 2f;
            handle.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (saturation * radius);
        }
    }
}
