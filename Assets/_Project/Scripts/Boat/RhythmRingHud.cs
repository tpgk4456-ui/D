using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Boat
{
    /// <summary>Boat-fixed, seated-eye rhythm cue. Only the child canvas is hidden so it can resume.</summary>
    public sealed class RhythmRingHud : MonoBehaviour
    {
        public SwingRowing rowing;
        public Transform head;
        [SerializeField] private Canvas canvas;
        [SerializeField] private UnityEngine.UI.Image targetRing, outerRing;
        [SerializeField] private Text judgment;
        private SwingRowing subscribed;
        private float popupAge = 1f;
        private RowingGrade popupGrade;
        private bool wasVisible;
        private static Sprite ringSprite;
        public Canvas HudCanvas => canvas;
        public RectTransform TargetRing => targetRing.rectTransform;
        public RectTransform OuterRing => outerRing.rectTransform;
        public Text JudgmentText => judgment;
        public bool IsVisible => canvas != null && canvas.gameObject.activeInHierarchy;
        public static readonly Color PerfectColor = new Color(0.15f, 0.7f, 1f, 1f);
        public static readonly Color GoodColor = new Color(1f, 0.9f, 0.05f, 1f);

        public void EnsureJudgmentOutline()
        {
            if (judgment == null) return;
            var outline = judgment.GetComponent<Outline>();
            if (outline == null) outline = judgment.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.015f, 0.025f, 0.045f, 1f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        public void Configure(SwingRowing source, Transform eye, Sprite sprite = null)
        {
            Unsubscribe();
            rowing = source; head = eye;
            if (canvas == null) Build();
            EnsureJudgmentOutline();
            targetRing.sprite = outerRing.sprite = sprite != null ? sprite : ProceduralRing();
            Place(); Subscribe(); Refresh(0f);
        }

        private void Build()
        {
            canvas = WorldSpaceUI.CreateCanvas("Rhythm Rings", transform, new Vector2(250f, 370f),
                head != null ? head.GetComponent<Camera>() : null);
            var group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            Color backing = IdyllicTitleStyle.Forest; backing.a = 0.55f;
            RoundedPanel.Create(canvas.transform, "Soft Green Backing", Vector2.zero, Vector2.one * 240f, backing, 120f);
            targetRing = CreateRing("Target Ring", new Color(1f, 0.98f, 0.91f, 0.9f));
            outerRing = CreateRing("Approach Ring", IdyllicTitleStyle.SunGold);
            RoundedPanel.Create(canvas.transform, "Gold Centre", Vector2.zero, Vector2.one * 9f,
                IdyllicTitleStyle.SunGold, 4.5f);
            // At 1.6 m this size keeps feedback above the 16 px snapshot cap-height floor.
            // Leave room for Noto Sans KR's line metrics and the popup's scale animation.
            judgment = WorldSpaceUI.CreateText(canvas.transform, "Judgment", "", new Vector2(0f, 146f),
                new Vector2(250f, 56f), 32, UiFont.Default);
            judgment.fontStyle = FontStyle.Bold;
            judgment.gameObject.AddComponent<Shadow>().effectColor = IdyllicTitleStyle.Forest;
        }

        private UnityEngine.UI.Image CreateRing(string name, Color color)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            root.transform.SetParent(canvas.transform, false);
            var ring = root.GetComponent<UnityEngine.UI.Image>();
            ring.rectTransform.anchoredPosition = Vector2.zero;
            ring.rectTransform.sizeDelta = Vector2.one * 72f;
            ring.color = color; ring.raycastTarget = false;
            ring.sprite = ProceduralRing();
            return ring;
        }

        private void Start()
        {
            if (canvas == null && rowing != null) Build();
            EnsureJudgmentOutline();
            Place(); Subscribe(); Refresh(0f);
        }
        private void OnEnable() { Subscribe(); Localization.Changed += Localize; }
        private void OnDisable()
        {
            Unsubscribe(); Localization.Changed -= Localize;
            wasVisible = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }
        private void Subscribe()
        {
            if (subscribed == rowing) return;
            Unsubscribe(); subscribed = rowing;
            if (subscribed != null) subscribed.Rhythm.OnJudged += ShowJudgment;
        }
        private void Unsubscribe()
        {
            if (subscribed != null) subscribed.Rhythm.OnJudged -= ShowJudgment;
            subscribed = null;
        }
        private void Place()
        {
            if (canvas == null || head == null) return;
            // Keep the cue in the boat's forward frame: looking aside does not move the target.
            Vector3 forward = Vector3.ProjectOnPlane(transform.parent != null ? transform.parent.forward : head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            canvas.transform.SetPositionAndRotation(head.position + forward * 1.6f - Vector3.up * 0.25f,
                Quaternion.LookRotation(forward, Vector3.up));
        }
        private void LateUpdate() => Refresh(Time.deltaTime);
        public void Refresh(float dt)
        {
            if (canvas == null) return;
            if (targetRing.sprite == null) targetRing.sprite = ProceduralRing();
            if (outerRing.sprite == null) outerRing.sprite = ProceduralRing();
            bool visible = rowing != null && !rowing.Paused;
            if (visible && !wasVisible) Place();
            wasVisible = visible;
            canvas.gameObject.SetActive(visible);
            if (!visible) { popupAge = 1f; return; }
            outerRing.rectTransform.localScale = Vector3.one * rowing.Rhythm.RingScale;
            popupAge = Mathf.Min(1f, popupAge + Mathf.Max(0f, dt) / 0.7f);
            judgment.rectTransform.localScale = Vector3.one * (1f + 0.18f * (1f - popupAge) * (1f - popupAge));
            judgment.rectTransform.anchoredPosition = new Vector2(0f, 146f + 7f * popupAge);
            Color tint = popupGrade == RowingGrade.Perfect ? PerfectColor : GoodColor;
            tint.a = 1f - popupAge; judgment.color = tint;
            Localize();
        }
        private void ShowJudgment(RowingJudgment result)
        {
            popupGrade = result.IsHit ? result.Grade : RowingGrade.None;
            popupAge = result.IsHit ? 0f : 1f;
            Localize();
        }
        private void Localize()
        {
            if (judgment == null || rowing == null) return;
            string key = popupGrade == RowingGrade.Perfect ? "rhythm_perfect" :
                popupGrade == RowingGrade.Good ? "rhythm_good" : null;
            judgment.text = key == null ? "" : Localization.Text(key);
        }

        private static Sprite ProceduralRing()
        {
            if (ringSprite != null) return ringSprite;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "Procedural Rhythm Ring", hideFlags = HideFlags.HideAndDontSave,
                  filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float radius = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude;
                    float alpha = Mathf.Clamp01(61f - radius) * Mathf.Clamp01(radius - 55f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            texture.SetPixels(pixels); texture.Apply(false, false);
            ringSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
            ringSprite.name = "Procedural Rhythm Ring"; ringSprite.hideFlags = HideFlags.HideAndDontSave;
            return ringSprite;
        }
    }
}
