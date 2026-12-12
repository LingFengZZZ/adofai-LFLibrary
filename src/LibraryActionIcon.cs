using UnityEngine;
using UnityEngine.UI;

namespace LFLibrary
{
    internal sealed class LibraryActionIcon : MaskableGraphic
    {
        public bool Refresh;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 center = rectTransform.rect.center;
            const float radius = 8.5f;
            if (Refresh)
            {
                const int segments = 24;
                Vector2 direction = Vector2.zero;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (340f - 292f * i / segments) * Mathf.Deg2Rad;
                    direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Pair(mesh, center, direction, radius, 6.5f);
                }
                Vector2 endpoint = center + direction * 7.5f;
                Vector2 tangent = new Vector2(direction.y, -direction.x);
                Triangle(mesh, endpoint + tangent * 4f, endpoint + direction * 3.6f, endpoint - direction * 3.6f);
                return;
            }
            const int points = 32;
            for (int i = 0; i <= points; i++)
            {
                float angle = (i + .5f) * Mathf.PI * 2 / points;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Pair(mesh, center, direction, i % 4 < 2 ? 10f : 7.8f, 3.7f);
            }
        }

        private void Pair(VertexHelper mesh, Vector2 center, Vector2 direction, float outer, float inner)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(center + direction * outer, color, Vector2.zero);
            mesh.AddVert(center + direction * inner, color, Vector2.zero);
            if (i == 0) return;
            mesh.AddTriangle(i - 2, i - 1, i);
            mesh.AddTriangle(i, i - 1, i + 1);
        }

        private void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
        }
    }
}
