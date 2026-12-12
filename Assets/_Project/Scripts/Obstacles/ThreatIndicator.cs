using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Obstacles
{
    /// <summary>One compact peripheral arrow per threat, with no raycast or collider surface.</summary>
    public sealed class ThreatIndicator : MonoBehaviour
    {
        public Transform head, threat, lightTarget;
        public ObstacleBase obstacle;
        public bool telegraphing;
        public Color tint = new Color(1f, 0.7f, 0.25f);
        public float Alpha { get; private set; }
        private Canvas canvas;
        private CanvasGroup group;
        private ThreatArrow arrow;
        public static bool IsOutsideView(Vector3 forward, Vector3 toThreat) =>
            toThreat.sqrMagnitude > 0.0001f && Vector3.Angle(forward, toThreat) > 35f;

        public static Color ColorFor(ObstacleType type)
        {
            switch (type)
            {
                case ObstacleType.FlyingDebris: return new Color(1f, 0.65f, 0.27f);
                case ObstacleType.SideWave: return new Color(0.35f, 0.85f, 1f);
                case ObstacleType.Lightning: return new Color(1f, 0.95f, 0.35f);
                case ObstacleType.WaveWall: return new Color(0.35f, 0.6f, 1f);
                default: return new Color(0.85f, 0.55f, 0.3f);
            }
        }
        private void LateUpdate() => Step(Time.unscaledDeltaTime);
        public void Step(float dt)
        {
            if (head == null || threat == null) return;
            var camera = head.GetComponent<Camera>();
            if (camera == null) return;
            bool warning = obstacle != null ? obstacle.Phase == ObstaclePhase.Telegraph && !obstacle.IsResolved : telegraphing;
            Vector3 toThreat = threat.position - head.position;
            bool show = warning && IsOutsideView(head.forward, toThreat);
            Vector3 local = head.InverseTransformDirection(toThreat);
            Vector2 direction = new Vector2(local.x, local.y);
            // A threat directly behind still has a stable left/right edge bearing.
            if (direction.sqrMagnitude < 0.001f) direction = Vector2.right;
            direction.Normalize();
            float edge = Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            Vector2 point = Vector2.one * 0.5f + direction * (0.42f / edge);
            if (lightTarget != null && lightTarget.gameObject.activeInHierarchy)
            {
                Vector3 light = camera.WorldToViewportPoint(lightTarget.position);
                // Include the full arrow bounds plus a generous padding around the beacon.
                if (light.z > 0f && Mathf.Abs(light.x - point.x) < 0.07f && Mathf.Abs(light.y - point.y) < 0.09f)
                {
                    point.y = light.y > 0.5f ? 0.15f : 0.85f;
                    if (Mathf.Abs(light.y - point.y) < 0.09f) show = false;
                }
            }
            Alpha = Mathf.MoveTowards(Alpha, show ? 1f : 0f, Mathf.Max(0f, dt) * 6f);
            if (canvas == null && Alpha <= 0f) return;
            EnsureView();
            group.alpha = Alpha;
            canvas.gameObject.SetActive(Alpha > 0f);
            canvas.worldCamera = camera;
            canvas.transform.SetPositionAndRotation(camera.ViewportToWorldPoint(new Vector3(point.x, point.y, 1.7f)), head.rotation);
            arrow.color = tint;
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
        private void EnsureView()
        {
            if (canvas != null) return;
            canvas = WorldSpaceUI.CreateCanvas("Peripheral Threat Arrow", transform, new Vector2(56, 56), null);
            canvas.transform.localScale = Vector3.one * 0.0018f;
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            var shape = new GameObject("Arrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(ThreatArrow));
            shape.transform.SetParent(canvas.transform, false);
            arrow = shape.GetComponent<ThreatArrow>();
            arrow.rectTransform.sizeDelta = new Vector2(48, 40);
            arrow.raycastTarget = false;
        }
        private void OnDisable() { Alpha = 0f; if (canvas != null) canvas.gameObject.SetActive(false); }
    }

    public sealed class ThreatArrow : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            vh.AddVert(new Vector3(24, 0), color, Vector2.zero);
            vh.AddVert(new Vector3(-18, 20), color, Vector2.zero);
            vh.AddVert(new Vector3(-6, 0), color, Vector2.zero);
            vh.AddVert(new Vector3(-18, -20), color, Vector2.zero);
            vh.AddTriangle(0, 1, 2); vh.AddTriangle(0, 2, 3);
        }
    }
}
