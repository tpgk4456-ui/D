using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>Sprite-free rounded geometry, including hollow borders, saved with generated scenes.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoundedPanel : MaskableGraphic
    {
        [SerializeField, Min(0f)] private float cornerRadius = 48f;
        [SerializeField, Range(2, 32)] private int cornerSegments = 12;
        [SerializeField, Min(0f)] private float borderWidth;

        public float CornerRadius
        {
            get => cornerRadius;
            set { cornerRadius = Mathf.Max(0f, value); SetVerticesDirty(); }
        }
        public int CornerSegments
        {
            get => cornerSegments;
            set { cornerSegments = Mathf.Clamp(value, 2, 32); SetVerticesDirty(); }
        }
        // Zero fills the rectangle; a positive width draws only the border ring.
        public float BorderWidth
        {
            get => borderWidth;
            set { borderWidth = Mathf.Max(0f, value); SetVerticesDirty(); }
        }

        public static RoundedPanel Create(Transform parent, string name, Vector2 position, Vector2 size,
            Color tint, float radius = 48f, float border = 0f)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(RoundedPanel));
            root.transform.SetParent(parent, false);
            var panel = root.GetComponent<RoundedPanel>();
            panel.rectTransform.anchoredPosition = position;
            panel.rectTransform.sizeDelta = size;
            panel.CornerRadius = radius;
            panel.BorderWidth = border;
            panel.color = tint;
            panel.raycastTarget = false;
            return panel;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            float halfSize = Mathf.Min(rect.width, rect.height) * 0.5f;
            float radius = Mathf.Clamp(cornerRadius, 0f, halfSize);
            int segments = Mathf.Clamp(cornerSegments, 2, 32);
            int count = 4 * (segments + 1);
            float width = Mathf.Clamp(borderWidth, 0f, halfSize);
            bool ring = width > 0f && width < halfSize;
            Rect inner = new Rect(rect.x + width, rect.y + width, rect.width - 2f * width, rect.height - 2f * width);
            float innerRadius = Mathf.Max(0f, radius - width);
            if (!ring) mesh.AddVert(rect.center, color, Vector2.zero);
            for (int i = 0; i < count; i++)
            {
                mesh.AddVert(Perimeter(rect, radius, segments, i), color, Vector2.zero);
                if (ring) mesh.AddVert(Perimeter(inner, innerRadius, segments, i), color, Vector2.zero);
            }
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                if (ring)
                {
                    Triangle(mesh, i * 2, next * 2, next * 2 + 1);
                    Triangle(mesh, i * 2, next * 2 + 1, i * 2 + 1);
                }
                else Triangle(mesh, 0, i + 1, next + 1);
            }
        }

        private static Vector2 Perimeter(Rect rect, float radius, int segments, int index)
        {
            int corner = index / (segments + 1);
            float angle = (-90f + corner * 90f + index % (segments + 1) * 90f / segments) * Mathf.Deg2Rad;
            var centre = new Vector2(corner < 2 ? rect.xMax - radius : rect.xMin + radius,
                corner == 0 || corner == 3 ? rect.yMin + radius : rect.yMax - radius);
            return centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private static void Triangle(VertexHelper mesh, int a, int b, int c)
        {
            // Clamped radii can join identical endpoints (a square or a circular pill).
            // Omit zero-area triangles rather than emitting degenerate geometry.
            UIVertex va = default, vb = default, vc = default;
            mesh.PopulateUIVertex(ref va, a);
            mesh.PopulateUIVertex(ref vb, b);
            mesh.PopulateUIVertex(ref vc, c);
            if (Vector3.Cross(vb.position - va.position, vc.position - va.position).sqrMagnitude > 0.000001f)
                mesh.AddTriangle(a, b, c);
        }
    }
}
