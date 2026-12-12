using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    // Reference-style diagonal black crystal badge with a cyan glass rim.
    public sealed class DifficultyBadge : MaskableGraphic
    {
        private static readonly Color Cyan = new Color(.39f, .91f, 1f, .98f);
        private static readonly Color Dark = new Color(.035f, .045f, .065f, .99f);

        public bool ReferenceStyle;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            if (ReferenceStyle)
            {
                AddDiamond(vh, new Rect(rect.x + 2, rect.y - 5, rect.width, rect.height), new Color(.53f, .56f, .66f, .20f));
                AddDiamond(vh, rect, new Color(.99f, .99f, 1f));
                AddDiamond(vh, Inset(rect, rect.width * .035f), new Color(.68f, .95f, 1f));
                AddDiamond(vh, Inset(rect, rect.width * .072f), new Color(.055f, .065f, .08f));
                AddDiamond(vh, Inset(rect, rect.width * .092f), new Color(.17f, .19f, .22f));
                AddDiamond(vh, Inset(rect, rect.width * .104f), new Color(.085f, .097f, .112f));
                return;
            }
            float inset = Mathf.Min(rect.width, rect.height) * .13f;
            AddDiamond(vh, rect, Cyan);
            AddDiamond(vh, Inset(rect, inset * .54f), new Color(.93f, .98f, 1f, .94f));
            AddDiamond(vh, Inset(rect, inset), Dark);
        }

        private static Rect Inset(Rect r, float amount)
        { return new Rect(r.xMin + amount, r.yMin + amount, r.width - amount * 2f, r.height - amount * 2f); }

        private static void AddDiamond(VertexHelper vh, Rect r, Color tint)
        {
            int baseVertex = vh.currentVertCount;
            Vector2[] p =
            {
                new Vector2(r.center.x, r.yMax),
                new Vector2(r.xMax, r.center.y),
                new Vector2(r.center.x, r.yMin),
                new Vector2(r.xMin, r.center.y)
            };
            for (int i = 0; i < p.Length; i++)
            {
                var v = UIVertex.simpleVert;
                v.color = tint;
                v.position = p[i];
                vh.AddVert(v);
            }
            vh.AddTriangle(baseVertex, baseVertex + 1, baseVertex + 2);
            vh.AddTriangle(baseVertex, baseVertex + 2, baseVertex + 3);
        }
    }
}
