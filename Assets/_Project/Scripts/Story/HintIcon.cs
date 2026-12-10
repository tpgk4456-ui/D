using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Story
{
    /// <summary>Small shared stroke icons; no art or colliders required.</summary>
    public sealed class HintIcon : MaskableGraphic
    {
        private string kind = "button";
        public string Kind { get => kind; set { kind = value; SetVerticesDirty(); } }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (kind == "check")
            { Line(mesh, -0.32f, 0, -0.08f, -0.24f); Line(mesh, -0.08f, -0.24f, 0.36f, 0.30f); return; }
            if (kind == "keyboard")
            {
                Box(mesh, -0.44f, -0.28f, 0.44f, 0.28f);
                for (int row = 0; row < 2; row++)
                    for (int col = 0; col < 4; col++)
                        Line(mesh, -0.30f + col * 0.19f, -0.1f + row * 0.2f, -0.24f + col * 0.19f, -0.1f + row * 0.2f);
                Line(mesh, -0.16f, -0.20f, 0.16f, -0.20f);
                return;
            }
            if (kind == "stick")
            {
                Ring(mesh, Vector2.zero, 0.34f);
                Line(mesh, 0, -0.08f, 0.16f, 0.20f);
                Ring(mesh, new Vector2(0.16f, 0.20f), 0.1f);
                return;
            }
            if (kind == "grip" || kind == "trigger")
            {
                Box(mesh, -0.22f, -0.4f, 0.22f, 0.22f);
                Ring(mesh, new Vector2(0, 0.22f), 0.23f);
                if (kind == "grip")
                    for (int i = 0; i < 3; i++) Line(mesh, -0.32f, -0.08f - i * 0.1f, 0.05f, -0.08f - i * 0.1f);
                else { Line(mesh, 0.25f, 0.12f, 0.40f, 0.02f); Line(mesh, 0.40f, 0.02f, 0.27f, -0.16f); }
                return;
            }
            Ring(mesh, Vector2.zero, 0.34f);
            Line(mesh, -0.12f, -0.16f, 0, 0.18f);
            Line(mesh, 0, 0.18f, 0.12f, -0.16f);
            Line(mesh, -0.08f, -0.04f, 0.08f, -0.04f);
        }
        private void Box(VertexHelper mesh, float x1, float y1, float x2, float y2)
        {
            Line(mesh, x1, y1, x2, y1); Line(mesh, x2, y1, x2, y2);
            Line(mesh, x2, y2, x1, y2); Line(mesh, x1, y2, x1, y1);
        }
        private void Ring(VertexHelper mesh, Vector2 center, float radius)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Vector2 q = center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius;
                Line(mesh, p.x, p.y, q.x, q.y);
            }
        }
        private void Line(VertexHelper mesh, float x1, float y1, float x2, float y2)
        {
            Rect rect = rectTransform.rect;
            Vector2 a = rect.center + new Vector2(x1 * rect.width, y1 * rect.height);
            Vector2 b = rect.center + new Vector2(x2 * rect.width, y2 * rect.height);
            Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized * rect.width * 0.025f;
            int start = mesh.currentVertCount;
            mesh.AddVert(a - normal, color, Vector2.zero); mesh.AddVert(a + normal, color, Vector2.zero);
            mesh.AddVert(b + normal, color, Vector2.zero); mesh.AddVert(b - normal, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
