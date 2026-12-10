using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>Bevelled geometry that survives generated scene serialization without transient sprites.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WarmPanel : MaskableGraphic
    {
        public static readonly Color Gold = new Color32(233, 196, 106, 255);
        public static readonly Color Dark = new Color(0.035f, 0.055f, 0.075f, 0.9f);
        public static WarmPanel Create(Transform parent, string name, Vector2 position, Vector2 size, Color tint)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(WarmPanel));
            root.transform.SetParent(parent, false);
            var panel = root.GetComponent<WarmPanel>();
            panel.rectTransform.anchoredPosition = position;
            panel.rectTransform.sizeDelta = size;
            panel.color = tint;
            panel.raycastTarget = false;
            return panel;
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float cut = Mathf.Min(24f, Mathf.Min(r.width, r.height) * 0.25f);
            var points = new[] {
                new Vector2(r.xMin + cut, r.yMin), new Vector2(r.xMax - cut, r.yMin),
                new Vector2(r.xMax, r.yMin + cut), new Vector2(r.xMax, r.yMax - cut),
                new Vector2(r.xMax - cut, r.yMax), new Vector2(r.xMin + cut, r.yMax),
                new Vector2(r.xMin, r.yMax - cut), new Vector2(r.xMin, r.yMin + cut)
            };
            mesh.AddVert(r.center, color, Vector2.zero);
            foreach (Vector2 point in points) mesh.AddVert(point, color, Vector2.zero);
            for (int i = 0; i < points.Length; i++) mesh.AddTriangle(0, i + 1, (i + 1) % points.Length + 1);
        }
    }
}
