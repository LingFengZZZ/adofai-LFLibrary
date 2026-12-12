using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LFLibrary
{
    // Transparent pointer surface. Cards position themselves along the curve.
    internal sealed class CarouselTrack : Image, IScrollHandler
    {
        public Action<float> Wheel;

        public void OnScroll(PointerEventData eventData)
        {
            if (eventData.scrollDelta.y == 0 || Wheel == null) return;
            Wheel(-eventData.scrollDelta.y);
            eventData.Use();
        }
    }
}
