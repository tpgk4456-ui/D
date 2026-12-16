using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Obstacles
{
    /// <summary>One large localized warning in the free band below faith and above subtitles.</summary>
    [DefaultExecutionOrder(400)]
    public sealed class HazardWarning : MonoBehaviour
    {
        public Canvas WarningCanvas { get; private set; }
        public Text Label { get; private set; }
        public float TimeFraction { get; private set; }
        private ObstacleBase owner;
        private Transform head;
        private ObstacleSide side;
        private RectTransform bar;
        private FaithGaugeHud faith;
        private Canvas[] neighbours;
        private bool positioned;
        private Quaternion heading;
        private float initialDistance;
        private static readonly Vector3[] Corners = new Vector3[4];
        public const float Distance = 2f, Scale = 0.0015f;
        private const float Width = 1220f, Height = 92f;

        public static string MessageKey(ObstacleType type, ObstacleSide side, bool desktop)
        {
            switch (type)
            {
                case ObstacleType.SideWave: return side == ObstacleSide.Left ? "hazard_wave_left" : "hazard_wave_right";
                case ObstacleType.Lightning: return "hazard_lightning";
                case ObstacleType.WaveWall: return desktop ? "hazard_wall_desktop" : "hazard_wall";
                case ObstacleType.FlyingDebris: return "hazard_flying";
                default: return "hazard_barrel";
            }
        }
        public void Configure(ObstacleBase obstacle, Transform eye, ObstacleSide direction)
        {
            owner = obstacle; head = eye; side = direction;
            initialDistance = Mathf.Max(.1f, Vector3.Dot(owner.transform.position - head.position, owner.transform.forward));
            WarningCanvas = WorldSpaceUI.CreateCanvas("Hazard Warning", transform, new Vector2(Width, Height), head.GetComponent<Camera>());
            WarningCanvas.sortingOrder = 35;
            WarningCanvas.transform.localScale = Vector3.one * Scale;
            Label = WorldSpaceUI.CreateText(WarningCanvas.transform, "Warning Text", "", new Vector2(0f, 10f), new Vector2(Width, 64f), 36);
            Label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = Label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 1f); outline.effectDistance = Vector2.one * 2f;
            bar = new GameObject("Time Bar", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
            bar.SetParent(WarningCanvas.transform, false); bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = new Vector2(-Width * 0.5f, -32f); bar.sizeDelta = new Vector2(Width, 7f);
            bar.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            neighbours = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            foreach (var hud in FindObjectsByType<FaithGaugeHud>())
                if (hud.head == head) { faith = hud; break; }
            Step(0f);
        }
        private void LateUpdate() => Step(Time.unscaledDeltaTime);
        public void Step(float dt)
        {
            if (owner == null || head == null || WarningCanvas == null) return;
            bool visible = !owner.IsComplete && (owner.Context == null || owner.Context.gauge == null || !owner.Context.gauge.Paused);
            WarningCanvas.gameObject.SetActive(visible);
            if (!visible) return;
            Label.text = Localization.Text(MessageKey(owner.Type, side, DesktopMode.IsActive));
            TimeFraction = owner.telegraphDuration > 0f ? owner.WarningRemaining / owner.telegraphDuration
                : Mathf.Clamp01(Vector3.Dot(owner.transform.position - head.position, owner.transform.forward) / initialDistance);
            bar.sizeDelta = new Vector2(Width * TimeFraction, 7f);
            heading = positioned ? Quaternion.Slerp(heading, head.rotation, 1f - Mathf.Exp(-Mathf.Max(0f, dt) * 2.5f)) : head.rotation;
            float lag = Quaternion.Angle(heading, head.rotation);
            if (lag > 20f) heading = Quaternion.RotateTowards(heading, head.rotation, lag - 20f);
            WarningCanvas.transform.localScale = Vector3.one * Scale;
            WarningCanvas.transform.SetPositionAndRotation(head.position + heading * Vector3.forward * Distance, heading);
            var camera = head.GetComponent<Camera>();
            if (camera != null)
            {
                float bottom = 0.06f, top = faith != null && faith.IsVisible ? faith.ViewportBounds(camera).yMin - 0.018f : 0.62f;
                if (neighbours != null) foreach (Canvas neighbour in neighbours)
                {
                    if (neighbour == null || !neighbour.gameObject.activeInHierarchy) continue;
                    if (neighbour.name != "Bark" && neighbour.name != "Subtitles") continue;
                    bottom = Mathf.Max(bottom, Bounds(neighbour, camera).yMax + 0.018f);
                }
                float depth = Mathf.Max(1.5f, camera.WorldToViewportPoint(WarningCanvas.transform.position).z);
                float viewHeight = 2f * depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
                float half = Height * Scale / viewHeight * 0.5f;
                float y = Mathf.Max(bottom + half, top - half);
                // Correct vertical overlap immediately; heading follows lazily and remains in world space.
                Vector3 position = camera.WorldToViewportPoint(WarningCanvas.transform.position);
                position.y = y;
                WarningCanvas.transform.position = camera.ViewportToWorldPoint(position);
                FitBand(camera, bottom, top);
            }
            positioned = true;
        }
        private void FitBand(Camera camera, float bottom, float top)
        {
            Rect bounds = Bounds(WarningCanvas, camera);
            float factor = Mathf.Min(1f, Mathf.Max(0.01f, top - bottom) / Mathf.Max(.001f, bounds.height),
                .94f / Mathf.Max(.001f, bounds.width));
            WarningCanvas.transform.localScale *= factor * .99f;
            ((RectTransform)WarningCanvas.transform).GetWorldCorners(Corners);
            float lowerX = float.NegativeInfinity, upperX = float.PositiveInfinity;
            float lowerY = float.NegativeInfinity, upperY = float.PositiveInfinity;
            foreach (Vector3 corner in Corners)
            {
                Vector3 point = camera.WorldToViewportPoint(corner);
                float height = 2f * point.z * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
                lowerX = Mathf.Max(lowerX, (.03f - point.x) * height * camera.aspect);
                upperX = Mathf.Min(upperX, (.97f - point.x) * height * camera.aspect);
                lowerY = Mathf.Max(lowerY, (bottom - point.y) * height);
                upperY = Mathf.Min(upperY, (top - point.y) * height);
            }
            WarningCanvas.transform.position += camera.transform.right * Mathf.Clamp(0f, lowerX, upperX)
                + camera.transform.up * Mathf.Clamp(0f, lowerY, upperY);
        }
        public static Rect Bounds(Canvas canvas, Camera camera)
        {
            ((RectTransform)canvas.transform).GetWorldCorners(Corners);
            Vector2 min = Vector2.one * float.PositiveInfinity, max = Vector2.one * float.NegativeInfinity;
            foreach (Vector3 corner in Corners)
            {
                Vector2 p = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? new Vector2(corner.x / Screen.width, corner.y / Screen.height) : (Vector2)camera.WorldToViewportPoint(corner);
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        private void OnDisable() { if (WarningCanvas != null) WarningCanvas.gameObject.SetActive(false); }
    }
}
