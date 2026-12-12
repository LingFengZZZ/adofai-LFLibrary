using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    internal sealed class ChamferedGraphic : MaskableGraphic
    {
        public bool ArrowTip;
        public float CornerCut;
        public Color RimTint = new Color(.74f, .80f, .89f, .87f);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0 || rect.height <= 0) return;
            float edge = ArrowTip ? Mathf.Min(8f, rect.height * .045f) : Mathf.Min(3f, rect.height * .11f);
            float drop = edge * .7f;
            // Recessed blue edge, an ice-white highlight, and the inset front face.
            AddLayer(mesh, new Rect(rect.x + drop, rect.y - drop, rect.width, rect.height), RimTint);
            AddLayer(mesh, rect, new Color(.97f, .99f, 1f, .96f));
            Rect inner = Rect.MinMaxRect(rect.xMin + edge, rect.yMin + edge, rect.xMax - edge, rect.yMax - edge);
            AddLayer(mesh, inner, color);
        }

        private void AddLayer(VertexHelper mesh, Rect rect, Color tint)
        {
            int first = mesh.currentVertCount;
            float left = rect.xMin, right = rect.xMax, bottom = rect.yMin, top = rect.yMax;
            if (CornerCut > 0)
            {
                float cut = Mathf.Min(CornerCut, Mathf.Min(rect.width * .24f, rect.height * .38f));
                mesh.AddVert(new Vector2(left + cut, top), tint, Vector2.zero);
                mesh.AddVert(new Vector2(right - cut, top), tint, Vector2.zero);
                mesh.AddVert(new Vector2(right, top - cut), tint, Vector2.zero);
                mesh.AddVert(new Vector2(right, bottom + cut), tint, Vector2.zero);
                mesh.AddVert(new Vector2(right - cut, bottom), tint, Vector2.zero);
                mesh.AddVert(new Vector2(left + cut, bottom), tint, Vector2.zero);
                mesh.AddVert(new Vector2(left, bottom + cut), tint, Vector2.zero);
                mesh.AddVert(new Vector2(left, top - cut), tint, Vector2.zero);
            }
            else
            {
                float tip = ReferenceLayout.ArrowTip(rect.width, rect.height);
                float start = ArrowTip ? 0 : tip;
                mesh.AddVert(new Vector2(left + start, top), tint, Vector2.zero);
                mesh.AddVert(new Vector2(right - tip, top), tint, Vector2.zero);
                mesh.AddVert(new Vector2(right, rect.center.y), tint, Vector2.zero);
                mesh.AddVert(new Vector2(right - tip, bottom), tint, Vector2.zero);
                mesh.AddVert(new Vector2(left + start, bottom), tint, Vector2.zero);
                if (!ArrowTip) mesh.AddVert(new Vector2(left, rect.center.y), tint, Vector2.zero);
            }
            for (int i = first + 1; i < mesh.currentVertCount - 1; i++)
                mesh.AddTriangle(first, i, i + 1);
        }
    }
}
