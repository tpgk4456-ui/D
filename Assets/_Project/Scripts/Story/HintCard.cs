using System;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Story
{
    public sealed class HintCard : MonoBehaviour
    {
        public HintQueueState State { get; } = new HintQueueState();
        public bool IsShowing => State.CurrentId != null;
        public string CurrentId => State.CurrentId;
        private DialogueDatabase database;
        private StoryPanel panel;
        private Text body, desktop;
        private HintIcon icon;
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
        }
        private static void Stretch(UnityEngine.UI.Image image, float inset)
        {
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = Vector2.one * inset;
            image.rectTransform.offsetMax = -Vector2.one * inset;
        }
        public void RefreshPresentation() { panel?.Follow(0f); }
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
            float textHeight = StoryPanel.Fit(body, 956f);
            float keysHeight = desktop.gameObject.activeSelf ? StoryPanel.Fit(desktop, 956f) : 0f;
            float contentHeight = Mathf.Max(72f, textHeight + keysHeight);
            panel.Resize(new Vector2(1100f, contentHeight + 24f));
            StoryPanel.Place(body, 48f, keysHeight * 0.5f);
            StoryPanel.Place(desktop, 48f, -textHeight * 0.5f);
            icon.Kind = completionTime >= 0 ? "check" : hint.Icon;
            icon.color = completionTime >= 0 ? StoryPanel.Done : StoryPanel.Warm;
        }
        private void LateUpdate() { if (IsShowing) panel?.Follow(Time.unscaledDeltaTime); }
        private void OnEnable() { if (IsShowing) panel?.SetVisible(true); }
        private void OnDisable() { panel?.SetVisible(false); }
    }
}
