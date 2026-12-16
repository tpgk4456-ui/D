using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Flow
{
    /// <summary>S2's read-only faith display. The host stays enabled when its canvas is hidden.</summary>
    public sealed class FaithGaugeHud : MonoBehaviour
    {
        public WindUpGauge gauge;
        public Transform head;
        public WalkOnWaterDirector director;
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform panel, badge, shineWindow;
        [SerializeField] private UnityEngine.UI.Image fill, ghost, flash, flame, glow, shine, track;
        [SerializeField] private Text label, percent;
        [SerializeField] private Text[] motes;
        [SerializeField] private Sprite warmSprite, lowSprite;
        private WindUpGauge subscribedGauge;
        private WalkOnWaterDirector subscribedDirector;
        private bool desktop = true, positioned, wasVisible;
        private float target = 1f, displayed = 1f, ghostValue = 1f, hitAge = 1f, clock;
        private float hintShift;
        private bool hintReleasing;
        private Vector3 hintLocalOffset;
        // Includes badge glow, rising plus signs, shadow and the animated pill envelope.
        private static readonly Rect LayoutEnvelope = UnityEngine.Rect.MinMaxRect(-420f, -85f, 420f, 110f);
        private static readonly Color Ivory = new Color32(255, 246, 227, 255);
        private static readonly Color Coral = new Color32(243, 104, 91, 255);
        private static readonly Color Grey = new Color32(134, 143, 132, 255);

        public Canvas HudCanvas => canvas;
        public RectTransform Panel => panel;
        public UnityEngine.UI.Image FillImage => fill;
        public UnityEngine.UI.Image GhostImage => ghost;
        public Text LabelText => label;
        public Text PercentText => percent;
        public float FillTarget => target;
        public bool IsLow => target > 0f && target < 0.3f;
        public bool IsEmpty => target <= 0f;
        public bool IsVisible => canvas != null && canvas.gameObject.activeInHierarchy;

        public void Configure(WindUpGauge source, Transform eye, WalkOnWaterDirector walk,
            Sprite pill, Sprite warm, Sprite low, Sprite flameIcon, Sprite glowIcon)
        {
            Unsubscribe();
            gauge = source; head = eye; director = walk;
            warmSprite = warm; lowSprite = low;
            if (canvas == null) Build(pill, flameIcon, glowIcon);
            SetPresentationMode(!Application.isPlaying || DesktopMode.IsActive, true);
            Subscribe();
            target = displayed = ghostValue = gauge != null ? gauge.Spring : 0f;
            Refresh(0f);
        }

        private void Build(Sprite pill, Sprite flameIcon, Sprite glowIcon)
        {
            canvas = WorldSpaceUI.CreateCanvas("Faith Gauge", transform, new Vector2(806f, 86f), null);
            canvas.sortingOrder = 30;
            var group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            panel = Rect("Faith Pill", canvas.transform, Vector2.zero, new Vector2(806f, 86f));
            Image("Soft Shadow", panel, pill, new Vector2(4f, -7f), new Vector2(806f, 86f),
                new Color(0.08f, 0.14f, 0.09f, 0.35f), true);
            Image("Ivory Outline", panel, pill, Vector2.zero, new Vector2(806f, 86f), Ivory, true);
            track = Image("Leaf Track", panel, pill, new Vector2(3f, 0f), new Vector2(786f, 68f),
                IdyllicTitleStyle.Forest, true);
            // Stencil clips the sweep at the rounded track; the nested rect clips it at the fill edge.
            track.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            ghost = Image("Lost Faith Ghost", track.transform, warmSprite, Vector2.zero, new Vector2(786f, 68f), Ivory);
            fill = Image("Warm Faith Fill", track.transform, warmSprite, Vector2.zero, new Vector2(786f, 68f), Color.white);
            foreach (var image in new[] { ghost, fill })
            {
                image.type = UnityEngine.UI.Image.Type.Filled;
                image.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                image.fillOrigin = 0;
            }
            shineWindow = Rect("Shine Clip", track.transform, Vector2.zero, Vector2.zero);
            shineWindow.anchorMin = Vector2.zero; shineWindow.anchorMax = Vector2.one;
            shineWindow.offsetMin = shineWindow.offsetMax = Vector2.zero;
            shineWindow.gameObject.AddComponent<RectMask2D>();
            shine = Image("Winding Shine", shineWindow, glowIcon, Vector2.zero, new Vector2(110f, 150f), Color.white);
            flash = Image("Hit Flash", panel, pill, Vector2.zero, new Vector2(806f, 86f), new Color(1f, 1f, 1f, 0f), true);

            badge = Rect("Light Badge", panel, new Vector2(-354f, 0f), Vector2.one * 100f);
            glow = Image("Badge Glow", badge, glowIcon, Vector2.zero, Vector2.one * 146f, IdyllicTitleStyle.SunGold);
            Image("Badge Outline", badge, pill, Vector2.zero, Vector2.one * 100f, Ivory, true);
            Image("Badge Leaf", badge, pill, Vector2.zero, Vector2.one * 84f, IdyllicTitleStyle.Forest, true);
            flame = Image("Little Flame", badge, flameIcon, new Vector2(0f, 3f), new Vector2(51f, 66f), Color.white);
            label = WorldSpaceUI.CreateText(panel, "Faith Label", "", new Vector2(-208f, 0f), new Vector2(174f, 74f), 34, UiFont.Default);
            percent = WorldSpaceUI.CreateText(panel, "Faith Percent", "", new Vector2(287f, 0f), new Vector2(182f, 80f), 46, UiFont.Default);
            foreach (Text text in new[] { label, percent })
            {
                text.color = IdyllicTitleStyle.Forest; text.fontStyle = FontStyle.Bold;
                var outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = Ivory; outline.effectDistance = Vector2.one * 1.5f;
            }
            motes = new Text[3];
            for (int i = 0; i < motes.Length; i++)
            {
                motes[i] = WorldSpaceUI.CreateText(panel, "Winding Plus " + i, "+", Vector2.zero, new Vector2(56f, 64f), 32, UiFont.Default);
                motes[i].fontStyle = FontStyle.Bold;
            }
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchoredPosition = position; rect.sizeDelta = size;
            return rect;
        }

        private static UnityEngine.UI.Image Image(string name, Transform parent, Sprite sprite,
            Vector2 position, Vector2 size, Color color, bool sliced = false)
        {
            var rect = Rect(name, parent, position, size);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite; image.color = color; image.raycastTarget = false;
            if (sliced) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public void SetPresentationMode(bool useDesktop, bool force = false)
        {
            if (canvas == null || (!force && desktop == useDesktop)) return;
            RemoveHintOffset(); hintShift = 0f;
            desktop = useDesktop; positioned = false;
            canvas.renderMode = desktop ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
            canvas.worldCamera = head != null ? head.GetComponent<Camera>() : null;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var rect = (RectTransform)canvas.transform;
            if (desktop)
            {
                rect.localScale = Vector3.one;
                panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.73f);
            }
            else
            {
                rect.sizeDelta = new Vector2(806f, 86f);
                rect.localScale = Vector3.one * 0.00175f;
                panel.anchorMin = panel.anchorMax = Vector2.one * 0.5f;
            }
            panel.anchoredPosition = Vector2.zero;
            FollowHead(0f, true);
        }

        private void OnEnable() { Subscribe(); Localization.Changed += Localize; }
        private void OnDisable()
        {
            Unsubscribe(); Localization.Changed -= Localize;
            if (canvas != null) canvas.gameObject.SetActive(false);
            wasVisible = positioned = false;
        }
        private void Subscribe()
        {
            if (subscribedGauge == gauge && subscribedDirector == director) return;
            Unsubscribe(); subscribedGauge = gauge; subscribedDirector = director;
            if (subscribedGauge != null)
            {
                subscribedGauge.OnSpringChanged += SpringChanged;
                subscribedGauge.OnHit.AddListener(Hit);
            }
            if (subscribedDirector != null) subscribedDirector.OnArrived += Arrived;
        }
        private void Unsubscribe()
        {
            if (subscribedGauge != null)
            {
                subscribedGauge.OnSpringChanged -= SpringChanged;
                subscribedGauge.OnHit.RemoveListener(Hit);
            }
            if (subscribedDirector != null) subscribedDirector.OnArrived -= Arrived;
            subscribedGauge = null; subscribedDirector = null;
        }
        private void SpringChanged(float value) => target = Mathf.Clamp01(value);
        private void Arrived() { if (canvas != null) canvas.gameObject.SetActive(false); wasVisible = false; }
        private void Hit()
        {
            if (!IsVisible || gauge == null || gauge.Paused) return;
            ghostValue = Mathf.Max(ghostValue, Mathf.Max(target, displayed)); hitAge = 0f;
        }
        private void LateUpdate()
        {
            Subscribe(); SetPresentationMode(DesktopMode.IsActive);
            Refresh(Time.unscaledDeltaTime);
        }

        /// <summary>Advance visual feedback with unscaled seconds. Hidden HUDs consume no animation time.</summary>
        public void Refresh(float unscaledSeconds)
        {
            if (canvas == null) return;
            RemoveHintOffset();
            target = gauge != null ? gauge.Spring : 0f;
            bool visible = gauge != null && !gauge.Paused && (director == null || !director.HasArrived);
            canvas.gameObject.SetActive(visible);
            if (!visible)
            {
                wasVisible = false; hitAge = 1f; ghostValue = target;
                return;
            }
            float dt = Mathf.Max(0f, unscaledSeconds);
            if (!wasVisible) { displayed = ghostValue = target; FollowHead(0f, true); }
            wasVisible = true;
            FollowHead(dt, false);
            clock += dt; hitAge = Mathf.Min(1f, hitAge + dt / 0.75f);
            displayed = Mathf.Lerp(displayed, target, 1f - Mathf.Exp(-dt * 9f));
            if (Mathf.Abs(displayed - target) < 0.001f) displayed = target;
            fill.fillAmount = displayed;
            fill.sprite = IsLow ? lowSprite : warmSprite;
            fill.color = IsEmpty ? Grey : Color.white;
            track.color = IsEmpty ? Grey : IdyllicTitleStyle.Forest;
            if (hitAge >= 1f) ghostValue = displayed;
            else if (hitAge > 0.25f) ghostValue = Mathf.Lerp(ghostValue, target, 1f - Mathf.Exp(-dt * 4f));
            ghost.fillAmount = Mathf.Max(displayed, ghostValue);
            ghost.color = new Color(1f, 0.95f, 0.8f, hitAge < 1f ? (1f - hitAge) * 0.65f : 0f);
            float impact = Mathf.Clamp01(1f - hitAge * 3f);
            flash.color = new Color(1f, 1f, 1f, impact * 0.8f);
            float beat = IsLow ? Mathf.Pow(Mathf.Max(0f, Mathf.Sin(clock * 7f)), 6f) : 0f;
            panel.localScale = new Vector3(1f + beat * 0.018f + impact * 0.045f, 1f + beat * 0.045f - impact * 0.16f, 1f);
            panel.anchoredPosition = new Vector2(Mathf.Sin(hitAge * 85f) * impact * 10f, 0f);
            panel.localRotation = Quaternion.Euler(0f, 0f, IsLow ? Mathf.Sin(clock * 5f) * 0.5f : 0f);
            bool focused = gauge.IsFocused && !IsEmpty;
            float pulse = 1f + Mathf.Sin(clock * 3f) * 0.035f;
            badge.localScale = Vector3.one * pulse;
            flame.color = IsEmpty ? Grey : IsLow ? Color.Lerp(Coral, Ivory, 0.35f + 0.25f * Mathf.Sin(clock * 23f)) : Color.white;
            glow.color = IsEmpty ? Color.clear : new Color(1f, 0.78f, 0.33f,
                (focused ? 0.8f : IsLow ? 0.24f + 0.12f * Mathf.Sin(clock * 23f) : 0.3f) * pulse);
            shineWindow.anchorMax = new Vector2(displayed, 1f);
            shine.rectTransform.anchorMin = shine.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            shine.rectTransform.anchoredPosition = new Vector2(Mathf.Repeat(clock * 0.65f, 1f) * 960f - 80f, 0f);
            shine.color = new Color(1f, 1f, 1f, focused ? 0.6f : 0f);
            for (int i = 0; i < motes.Length; i++)
            {
                float age = Mathf.Repeat(clock * 0.7f + i / 3f, 1f);
                motes[i].rectTransform.anchoredPosition = new Vector2(-65f + i * 92f, 4f + age * 60f);
                motes[i].color = new Color(1f, 0.96f, 0.77f, focused ? Mathf.Sin(age * Mathf.PI) * 0.85f : 0f);
            }
            Localize();
            if (hintReleasing) ReleaseHintSpace(dt);
            else ApplyHintOffset(head != null ? head.GetComponent<Camera>() : null);
        }

        /// <summary>Projected visual envelope, shared by hint layout and its regression checks.</summary>
        public Rect ViewportBounds(Camera camera)
        {
            Vector2 min = Vector2.one * float.PositiveInfinity, max = Vector2.one * float.NegativeInfinity;
            foreach (Vector3 point in EnvelopePoints(camera))
            {
                min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
            return UnityEngine.Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private Vector3[] EnvelopePoints(Camera camera)
        {
            var points = new Vector3[4];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 world = panel.TransformPoint(new Vector3(i < 2 ? LayoutEnvelope.xMin : LayoutEnvelope.xMax,
                    i % 2 == 0 ? LayoutEnvelope.yMin : LayoutEnvelope.yMax, 0f));
                points[i] = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? new Vector3(world.x / Screen.width, world.y / Screen.height, 1f)
                    : camera.WorldToViewportPoint(world);
            }
            return points;
        }

        /// <summary>Reserve the space above the HUD without changing its size or feedback visuals.</summary>
        public void MakeRoomForHint(Camera camera, float maximumTop, float minimumBottom, float dt)
        {
            RemoveHintOffset(); hintReleasing = false;
            float depth = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? 1f
                : camera.WorldToViewportPoint(panel.position).z;
            float lower = float.NegativeInfinity, upper = float.PositiveInfinity;
            foreach (Vector3 point in EnvelopePoints(camera))
            {
                // Account for each corner's depth when the lazy VR canvas is tilted.
                lower = Mathf.Max(lower, (minimumBottom - point.y) * point.z / depth);
                upper = Mathf.Min(upper, (maximumTop - point.y) * point.z / depth);
            }
            float desired = Mathf.Clamp(0f, lower, upper);
            hintShift = Mathf.Lerp(hintShift, desired, 1f - Mathf.Exp(-8f * Mathf.Max(0f, dt)));
            // Safety takes effect on this frame; easing must never pass through the hint/subtitles.
            hintShift = Mathf.Clamp(hintShift, lower, upper);
            ApplyHintOffset(camera);
        }

        public void ReleaseHintSpace(float dt)
        {
            if (canvas == null) return;
            RemoveHintOffset(); hintReleasing = true;
            hintShift *= Mathf.Exp(-8f * Mathf.Max(0f, dt));
            if (Mathf.Abs(hintShift) < 0.00001f) hintShift = 0f;
            ApplyHintOffset(head != null ? head.GetComponent<Camera>() : null);
        }

        private void RemoveHintOffset()
        {
            if (panel != null) panel.localPosition -= hintLocalOffset;
            hintLocalOffset = Vector3.zero;
        }

        private void ApplyHintOffset(Camera camera)
        {
            if (camera == null || hintShift == 0f) return;
            Vector3 delta = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? Vector3.up * (hintShift * Screen.height)
                : camera.transform.up * (hintShift * 2f * camera.WorldToViewportPoint(panel.position).z
                    * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            hintLocalOffset = panel.parent.InverseTransformVector(delta);
            panel.localPosition += hintLocalOffset;
        }

        private void Localize()
        {
            if (label == null) return;
            label.text = Localization.Text("faith_label");
            percent.text = Mathf.RoundToInt(target * 100f) + "%";
        }

        private readonly HeadsetPanelAnchor headsetAnchor = new HeadsetPanelAnchor();
        private void FollowHead(float dt, bool snap)
        {
            if (desktop || head == null || canvas == null) return;
            if (HeadsetUiMaterial.IsHeadset)
            {
                canvas.transform.localScale = Vector3.one * (0.00175f * EyesOnTheLight.Story.StoryPanel.HeadsetFactor);
                headsetAnchor.Place(canvas.transform, head, 2.2f * EyesOnTheLight.Story.StoryPanel.HeadsetFactor, 11f, dt, snap || !positioned);
                HeadsetUiMaterial.Apply(canvas); positioned = true; return;
            }
            Vector3 direction = (head.forward * Mathf.Cos(11f * Mathf.Deg2Rad)
                + head.up * Mathf.Sin(11f * Mathf.Deg2Rad)).normalized;
            Vector3 desired = head.position + direction * 2.2f;
            Quaternion rotation = Quaternion.LookRotation(direction, head.up);
            float blend = snap || !positioned ? 1f : 1f - Mathf.Exp(-dt * 3f);
            Transform hud = canvas.transform;
            hud.SetPositionAndRotation(Vector3.Lerp(hud.position, desired, blend), Quaternion.Slerp(hud.rotation, rotation, blend));
            Vector3 offset = hud.position - head.position;
            if (offset.magnitude < 1.5f) hud.position = head.position + (offset.sqrMagnitude > 0.001f ? offset.normalized : direction) * 1.5f;
            positioned = true;
        }

        // Camera.Render does not draw overlay canvases. Snapshot callers restore these canvas settings.
        public void PrepareForCapture(Camera camera)
        {
            SetPresentationMode(true, true);
            Refresh(0f);
            displayed = target; fill.fillAmount = displayed;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera; canvas.planeDistance = camera.nearClipPlane + 0.1f;
            Localize(); Canvas.ForceUpdateCanvases();
        }
    }
}
