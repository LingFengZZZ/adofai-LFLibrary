using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    public sealed class GlassHighlight : MonoBehaviour
    {
        public void Initialize(UIFactory factory)
        {
            AddStroke(factory, "TopSheen", new Color(.92f, .97f, 1f, .13f), true);
            AddStroke(factory, "BottomShade", new Color(.01f, .025f, .045f, .22f), false);
        }

        private void AddStroke(UIFactory factory, string name, Color color, bool top)
        {
            var image = factory.Panel(name, transform, color, false);
            var rt = image.rectTransform;
            rt.anchorMin = new Vector2(0, top ? 1 : 0);
            rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(.5f, top ? 1 : 0);
            rt.sizeDelta = new Vector2(0, 1);
            image.raycastTarget = false;
        }
    }
}
