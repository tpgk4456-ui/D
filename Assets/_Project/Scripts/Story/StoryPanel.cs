using EyesOnTheLight.Flow;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Story
{
    /// <summary>Non-interactive uGUI only: no raycaster, raycast targets, or colliders.</summary>
    internal sealed class StoryPanel
    {
        internal static readonly Color Backdrop = new Color(0.035f, 0.055f, 0.075f, 0.92f);
        internal static readonly Color Warm = new Color(0.96f, 0.77f, 0.35f);
        internal static readonly Color Muted = new Color(0.68f, 0.73f, 0.76f);
        internal static readonly Color Done = new Color(0.55f, 0.85f, 0.69f);
        public Canvas Canvas { get; }
        public CanvasGroup Group { get; }
        private Transform head;
        private readonly float elevation;
        internal float? HeadsetElevation;
        private readonly HeadsetPanelAnchor headsetAnchor = new HeadsetPanelAnchor();
        internal const float HeadsetFactor = 1.5f / 2.4f;
        private readonly float distance;
        private readonly RectTransform backdrop;
        private bool placed;
        private Quaternion yaw;
        private readonly Vector3[] groundCorners = new Vector3[4];

        public StoryPanel(string name, Transform owner, Transform cameraHead, Vector2 size, float angle,
            float distance = 2f, float pivotY = 0.5f)
        {
            head = cameraHead;
            elevation = angle;
            this.distance = distance;
            Canvas = WorldSpaceUI.CreateCanvas(name, owner, size, null);
            // Hidden views must measure at the same density as their first visible frame.
            Canvas.scaleFactor = Canvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit;
            Canvas.transform.localScale = Vector3.one * 0.0018f;
            ((RectTransform)Canvas.transform).pivot = new Vector2(0.5f, pivotY);
            Group = Canvas.gameObject.AddComponent<CanvasGroup>();
            Group.blocksRaycasts = false;
            Group.interactable = false;
            backdrop = Image(Canvas.transform, "Backdrop", Vector2.zero, size, Backdrop).rectTransform;
            Resize(size);
            SetVisible(false);
        }

        public void Resize(Vector2 size)
        {
            ((RectTransform)Canvas.transform).sizeDelta = size;
            backdrop.anchorMin = backdrop.anchorMax = Vector2.one * 0.5f;
            backdrop.anchoredPosition = Vector2.zero;
            backdrop.sizeDelta = size;
        }

        // Measure at the real font/density. Never shrink glyphs to make a translation fit.
        internal static float Fit(Text label, float width, string fullText = null)
        {
            label.rectTransform.sizeDelta = new Vector2(width, 10000f);
            var settings = label.GetGenerationSettings(new Vector2(width, 0f));
            float height = Mathf.Ceil(label.cachedTextGeneratorForLayout.GetPreferredHeight(
                fullText ?? label.text, settings) / label.pixelsPerUnit) + 2f;
            label.rectTransform.sizeDelta = new Vector2(width, height);
            return height;
        }

        internal static string[] WrapPages(Text label, string text, float width, int linesPerPage)
            => StoryPagination.Words(text, page => FitsLines(label, page, width, linesPerPage));

        internal static string[] DialoguePages(Text label, DialogueLine line, float width)
            => StoryPagination.Dialogue(line, (page, lines) => FitsLines(label, page, width, lines));

        private static bool FitsLines(Text label, string text, float width, int lines)
        {
            // Measure each candidate independently. Slicing indices from the full paragraph
            // can produce a different wrap when leading spaces or glyph kerning change.
            var settings = label.GetGenerationSettings(new Vector2(width - 2f, 10000f));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.generateOutOfBounds = true;
            using (var generator = new TextGenerator())
            {
                generator.Populate(text, settings);
                return generator.lineCount <= lines;
            }
        }

        internal static void Place(Text label, float x, float y)
        {
            label.rectTransform.anchoredPosition = new Vector2(x, y);
        }

        public void SetHead(Transform value) { head = value; placed = false; }
        public void SetVisible(bool visible)
        {
            if (visible && !Canvas.gameObject.activeSelf) placed = false;
            Canvas.gameObject.SetActive(visible);
            if (visible && !placed && HeadsetUiMaterial.IsHeadset) Follow(0f);
        }
        public void Follow(float dt)
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            Quaternion target = Quaternion.LookRotation(forward.normalized, Vector3.up);
            float blend = 1f - Mathf.Exp(-5f * Mathf.Max(0f, dt));
            yaw = placed ? Quaternion.Slerp(yaw, target, blend) : target;
            // Mouse-look can pitch or turn instantly. A desktop HUD must follow the actual view,
            // otherwise yaw-only placement and smoothing leave dialogue below/beside the viewport.
            // Keep the comfortable, horizon-relative follow used by tracked VR unchanged.
            Quaternion rotation = (DesktopMode.IsActive ? head.rotation : yaw) * Quaternion.Euler(-elevation, 0f, 0f);
            Canvas.transform.SetPositionAndRotation(head.position + rotation * Vector3.forward * distance, rotation);
            if (HeadsetUiMaterial.IsHeadset)
            {
                Canvas.transform.localScale = Vector3.one * (0.0018f * HeadsetFactor);
                headsetAnchor.Place(Canvas.transform, head, distance * HeadsetFactor, HeadsetElevation ?? elevation, dt, !placed);
                HeadsetUiMaterial.Apply(Canvas);
                var origin = head.GetComponentInParent<XROrigin>();
                if (origin != null)
                {
                    float floor = (origin.Origin != null ? origin.Origin.transform : origin.transform).position.y + 0.1f;
                    ((RectTransform)Canvas.transform).GetWorldCorners(groundCorners);
                    float bottom = float.PositiveInfinity;
                    for (int i = 0; i < groundCorners.Length; i++) bottom = Mathf.Min(bottom, groundCorners[i].y);
                    // The backdrop is centred independently of the canvas pivot; include its real bounds too.
                    backdrop.GetWorldCorners(groundCorners);
                    for (int i = 0; i < groundCorners.Length; i++) bottom = Mathf.Min(bottom, groundCorners[i].y);
                    if (bottom < floor) Canvas.transform.position += Vector3.up * (floor - bottom);
                }
            }
            Canvas.worldCamera = head.GetComponent<Camera>();
            placed = true;
        }

        public Text Text(string name, Vector2 position, Vector2 size, int fontSize,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            Text label = WorldSpaceUI.CreateText(Canvas.transform, name, "", position, size, fontSize);
            label.alignment = alignment;
            label.supportRichText = false;
            label.resizeTextForBestFit = false;
            label.lineSpacing = 1.08f;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        internal static UnityEngine.UI.Image Image(Transform parent, string name, Vector2 position,
            Vector2 size, Color color, bool rounded = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            image.color = color;
            if (rounded)
            {
                image.sprite = RoundedSprite;
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }
            return image;
        }

        private static Sprite roundedSprite;
        private static Sprite RoundedSprite
        {
            get
            {
                if (roundedSprite != null) return roundedSprite;
                const int size = 32, radius = 10;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "Story Rounded Panel", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius));
                        float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius));
                        float distance = new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude;
                        texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius + 0.5f - distance)));
                    }
                texture.Apply(false, true);
                roundedSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                    100f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
                roundedSprite.hideFlags = HideFlags.HideAndDontSave;
                return roundedSprite;
            }
        }
    }
}
