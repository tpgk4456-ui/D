using System;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Story
{
    // Resolve the S2 hint after the faith HUD has advanced its lazy head follow/feedback.
    [DefaultExecutionOrder(100)]
    public sealed class HintCard : MonoBehaviour
    {
        public HintQueueState State { get; } = new HintQueueState();
        public bool IsShowing => State.CurrentId != null;
        public string CurrentId => State.CurrentId;
        private DialogueDatabase database;
        private StoryPanel panel;
        private Text body, desktop;
        private HintIcon icon;
        private Transform cameraHead;
        private FaithGaugeHud faithHud;
        private float contentWidth = 956f;
        public int PageIndex => 0;
        public int PageCount => IsShowing ? 1 : 0;
        private float completionTime = -1;
        private const float CompletionDuration = 0.45f;

        public void Configure(DialogueDatabase data, Transform head = null)
        {
            database = data ?? throw new ArgumentNullException(nameof(data));
            if (panel == null)
            {
                // Bottom pivot: content grows upward, never down over the light at the horizon.
                panel = new StoryPanel("Hint Card", transform, head, new Vector2(1100, 180), 14, 2.15f, 0f);
                Stretch(StoryPanel.Image(panel.Canvas.transform, "Warm Border", Vector2.zero, Vector2.zero, StoryPanel.Warm), 0f);
                Stretch(StoryPanel.Image(panel.Canvas.transform, "Inset", Vector2.zero, Vector2.zero, StoryPanel.Backdrop), 3f);
                var slot = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(HintIcon));
                slot.transform.SetParent(panel.Canvas.transform, false);
                var rect = slot.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(72, 72);
                rect.anchoredPosition = new Vector2(-490, 0);
                icon = slot.GetComponent<HintIcon>();
                icon.color = StoryPanel.Warm;
                icon.raycastTarget = false;
                body = panel.Text("Hint", new Vector2(48, 0), new Vector2(956, 180), 44);
                desktop = panel.Text("Desktop Keys", Vector2.zero, new Vector2(956, 64), 40);
                desktop.color = StoryPanel.Warm;
            }
            panel.SetHead(head);
            cameraHead = head != null ? head : Camera.main != null ? Camera.main.transform : null;
            faithHud = null;
        }
        private static void Stretch(UnityEngine.UI.Image image, float inset)
        {
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.one * inset;
            image.rectTransform.offsetMax = -Vector2.one * inset;
        }
        public void RefreshPresentation() => Follow(0f);
        public void Relocalize(DialogueDatabase data)
        {
            database = data;
            if (IsShowing) RenderCurrent();
        }
        public bool Show(string hintId) => Enqueue(hintId, false);
        public bool ShowOnce(string hintId) => Enqueue(hintId, true);
        private bool Enqueue(string id, bool once)
        {
            if (database == null) Configure(StoryDirector.EnsureInstance().Database);
            database.GetHint(id);
            bool added = State.Enqueue(id, once);
            StartNext();
            return added;
        }
        public bool Complete(string hintId)
        {
            if (hintId == null) return false;
            if (CurrentId != hintId) return State.Complete(hintId); // A completed queued task never flashes up later.
            if (completionTime >= 0) return false;
            completionTime = 0;
            icon.Kind = "check";
            icon.color = StoryPanel.Done;
            return true;
        }
        private void Update() => Tick(Time.unscaledDeltaTime);
        public void Tick(float dt)
        {
            if (panel == null) return;
            if (IsShowing && (CurrentId == "T1" ? body.text != (DesktopMode.IsActive ? database.GetHint(CurrentId).Desktop : database.GetHint(CurrentId).Text)
                : desktop.gameObject.activeSelf != (DesktopMode.IsActive && !string.IsNullOrEmpty(desktop.text))))
                RenderCurrent();
            if (completionTime >= 0)
            {
                completionTime += dt;
                panel.Group.alpha = 1f - Mathf.Clamp01(completionTime / CompletionDuration);
                if (completionTime >= CompletionDuration)
                {
                    State.Complete(CurrentId);
                    completionTime = -1;
                    panel.SetVisible(false);
                    StartNext();
                }
            }
        }
        private void StartNext()
        {
            if (!State.TryStartNext()) return;
            GameAudio.Ui("hint_chime");
            RenderCurrent();
            completionTime = -1;
            panel.Group.alpha = 1;
            panel.SetVisible(true);
        }
        private void RenderCurrent()
        {
            DialogueHint hint = database.GetHint(CurrentId);
            bool desktopRowing = CurrentId == "T1" && DesktopMode.IsActive;
            desktop.text = desktopRowing || string.IsNullOrEmpty(hint.Desktop) ? "" : Localization.Format("hint_desktop", hint.Desktop);
            desktop.gameObject.SetActive(DesktopMode.IsActive && !string.IsNullOrEmpty(desktop.text));
            body.text = desktopRowing ? hint.Desktop : hint.Text;
            contentWidth = 956f;
            LayoutContent();
            icon.Kind = completionTime >= 0 ? "check" : hint.Icon;
            icon.color = completionTime >= 0 ? StoryPanel.Done : StoryPanel.Warm;
            Follow(0f);
        }
        private void LayoutContent()
        {
            float textHeight = StoryPanel.Fit(body, contentWidth);
            float keysHeight = desktop.gameObject.activeSelf ? StoryPanel.Fit(desktop, contentWidth) : 0f;
            float contentHeight = Mathf.Max(72f, textHeight + keysHeight);
            panel.Resize(new Vector2(contentWidth + 144f, contentHeight + 24f));
            StoryPanel.Place(body, 48f, keysHeight * 0.5f);
            StoryPanel.Place(desktop, 48f, -textHeight * 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(-contentWidth * 0.5f - 12f, 0f);
        }
        private void Follow(float dt)
        {
            if (panel != null && HeadsetUiMaterial.IsHeadset)
            {
                panel.HeadsetElevation = database != null && database.TryGetHint("T4", out _) ? 30f : (float?)null;
                panel.Follow(dt);
                return;
            }
            panel?.Follow(dt);
            if (panel == null || cameraHead == null || !database.TryGetHint("T4", out _)) return;
            // Only S2 owns this HUD. S0/S1/S3 keep the existing horizon-relative layout.
            if (faithHud == null)
                foreach (var candidate in FindObjectsByType<FaithGaugeHud>(FindObjectsInactive.Include))
                    if (candidate.gameObject.scene == gameObject.scene && candidate.head == cameraHead)
                    { faithHud = candidate; break; }
            var camera = cameraHead.GetComponent<Camera>();
            if (faithHud == null || camera == null) return;

            // A capture temporarily switches this HUD to ScreenSpaceCamera. Resolve the restored
            // overlay rect BEFORE dividing by Screen dimensions (otherwise KO sees the old RT size).
            Canvas.ForceUpdateCanvases();
            const float distance = 2.15f, scale = 0.0018f, gap = 0.014f, topMargin = 0.015f;
            float viewHeight = 2f * distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float gaugeTop = faithHud.ViewportBounds(camera).yMax;
            float bottom = gaugeTop + gap;
            float maxWidth = Mathf.Max(200f, viewHeight * camera.aspect * 0.82f / scale - 144f);
            contentWidth = Mathf.Min(956f, maxWidth);
            // Always remeasure, even at the same width: a hidden canvas or a mode switch may
            // have changed Text.pixelsPerUnit since RenderCurrent measured the desktop key row.
            while (true)
            {
                LayoutContent();
                if (((RectTransform)panel.Canvas.transform).rect.height * scale / viewHeight
                    <= 1f - topMargin - bottom || contentWidth >= maxWidth) break;
                contentWidth = Mathf.Min(contentWidth + 100f, maxWidth);
            }
            float height = ((RectTransform)panel.Canvas.transform).rect.height * scale / viewHeight;
            float factor = bottom + height <= 1f - topMargin ? 1f
                : Mathf.Clamp((1f - topMargin - bottom) / height, 0.8f, 1f);
            float subtitleTop = 0.015f;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (canvas.gameObject.scene != gameObject.scene ||
                    (canvas.name != "Bark" && canvas.name != "Subtitles")) continue;
                var corners = new Vector3[4];
                ((RectTransform)canvas.transform).GetWorldCorners(corners);
                foreach (var corner in corners)
                    subtitleTop = Mathf.Max(subtitleTop, canvas.renderMode == RenderMode.ScreenSpaceOverlay
                        ? corner.y / Screen.height : camera.WorldToViewportPoint(corner).y);
            }
            // Exceptionally large supplied text can use less than 80%; retain every glyph and
            // leave room for the whole gauge envelope as well as the subtitle/bark bar.
            float available = 1f - topMargin - subtitleTop - gap * 2f - faithHud.ViewportBounds(camera).height;
            factor = Mathf.Min(factor, Mathf.Max(0.001f, available / height));
            height *= factor;
            faithHud.MakeRoomForHint(camera, 1f - topMargin - height - gap, subtitleTop + gap, dt);
            bottom = faithHud.ViewportBounds(camera).yMax + gap;
            panel.Canvas.transform.localScale = Vector3.one * (scale * factor);
            panel.Canvas.transform.SetPositionAndRotation(cameraHead.position + cameraHead.rotation *
                new Vector3(0f, (bottom - 0.5f) * viewHeight, distance), cameraHead.rotation);
        }
        private void LateUpdate()
        {
            if (IsShowing) Follow(Time.unscaledDeltaTime);
            else faithHud?.ReleaseHintSpace(0f);
        }
        private void OnEnable() { if (IsShowing) panel?.SetVisible(true); }
        private void OnDisable()
        {
            panel?.SetVisible(false);
            faithHud?.ReleaseHintSpace(0f);
        }
    }
}
