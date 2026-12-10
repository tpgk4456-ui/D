using System;
using System.Collections.Generic;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Story
{
    public sealed class BarkPlayer : MonoBehaviour
    {
        public BarkQueueState State { get; } = new BarkQueueState();
        public string CurrentId => State.CurrentId;
        private DialogueDatabase database;
        private DialogueBox dialogue;
        private StoryPanel panel;
        private Text speaker, body;
        private double remaining;
        private string[] pages = Array.Empty<string>();
        public int PageIndex { get; private set; }
        public int PageCount => pages.Length;
        private float bodyWidth, speakerWidth;
        private readonly Dictionary<string, string> sides = new Dictionary<string, string>();
        public bool BarkOnce(string id, string side) => EnqueueResolved(id, side, true);
        public bool Bark(string id, string side) => EnqueueResolved(id, side, false);
        private bool EnqueueResolved(string id, string side, bool once)
        {
            if (database == null) Configure(StoryDirector.Instance.Database, StoryDirector.Instance.Dialogue);
            database.GetLine(id);
            if (!State.Enqueue(id, once)) return false;
            sides[id] = side;
            Tick(0);
            return true;
        }
        public void RefreshPresentation() { Tick(0); panel?.Follow(0f); }
        public void Relocalize(DialogueDatabase data)
        {
            database = data;
            if (CurrentId != null) RenderCurrent(true);
        }

        public void Configure(DialogueDatabase data, DialogueBox box, Transform head = null)
        {
            database = data ?? throw new ArgumentNullException(nameof(data));
            if (dialogue != null)
            {
                dialogue.OnOpened -= DialogueOpened;
                dialogue.OnClosed -= DialogueClosed;
            }
            dialogue = box;
            if (dialogue != null)
            {
                dialogue.OnOpened += DialogueOpened;
                dialogue.OnClosed += DialogueClosed;
            }
            if (panel == null)
            {
                // The TOP edge stays 18 degrees below the horizon as the strip changes size.
                panel = new StoryPanel("Bark", transform, head, new Vector2(1100, 112), -18, 2.1f, 1f);
                speaker = panel.Text("Speaker", Vector2.zero, new Vector2(400, 76), 48);
                body = panel.Text("Line", Vector2.zero, new Vector2(700, 90), 56);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            panel.SetHead(head);
        }
        public bool Bark(string id) => Enqueue(id, false);
        public bool BarkOnce(string id) => Enqueue(id, true);
        private bool Enqueue(string id, bool once)
        {
            if (database == null)
            {
                StoryDirector director = StoryDirector.EnsureInstance();
                Configure(director.Database, director.Dialogue);
            }
            database.GetLine(id); // Validate before touching queue/once memory.
            bool added = State.Enqueue(id, once);
            if (added) sides.Remove(id);
            Tick(0);
            return added;
        }
        private void Update() => Tick(Time.unscaledDeltaTime);
        private void LateUpdate() { if (CurrentId != null && (dialogue == null || !dialogue.IsOpen)) panel?.Follow(Time.unscaledDeltaTime); }
        public void Tick(double dt)
        {
            if (panel == null) return;
            bool blocked = dialogue != null && dialogue.IsOpen;
            panel.SetVisible(!blocked && CurrentId != null);
            if (blocked) return; // Keep the interrupted bark and its remaining visible duration.
            if (CurrentId != null)
            {
                remaining -= dt;
                if (remaining <= 0)
                {
                    if (PageIndex + 1 < pages.Length) { PageIndex++; RenderPage(); }
                    else State.Complete(CurrentId);
                }
            }
            if (State.TryStartNext())
            {
                RenderCurrent();
            }
            panel.SetVisible(CurrentId != null);
        }
        private void RenderCurrent(bool preserveProgress = false)
        {
            int previousPage = PageIndex;
            double previousRemaining = remaining;
            DialogueLine line = database.GetLine(CurrentId);
            if (sides.TryGetValue(CurrentId, out string side))
                line = line.WithSide(side == "left" || side == "right" ? Localization.Text("side_" + side) : side);
            DialogueSpeaker person = database.GetSpeaker(line.Speaker);
            speaker.text = line.Speaker == "narration" ? "" : person.Name;
            if (ColorUtility.TryParseHtmlString(person.Color, out Color color)) speaker.color = color;
            speakerWidth = string.IsNullOrEmpty(speaker.text) ? 0f : Mathf.Ceil(speaker.preferredWidth) + 2f;
            bodyWidth = 1052f - speakerWidth - (speakerWidth > 0f ? 24f : 0f);
            pages = StoryPanel.WrapPages(body, line.Text, bodyWidth, 1);
            PageIndex = preserveProgress ? Mathf.Min(previousPage, pages.Length - 1) : 0;
            RenderPage();
            if (preserveProgress) remaining = previousRemaining;
        }
        private void RenderPage()
        {
            body.text = pages[PageIndex];
            // Keep the width used by the pager for multi-page strips. Re-tightening a
            // measured page to its preferred width can wrap it again (notably S0_31).
            float textWidth = pages.Length > 1 ? bodyWidth : Mathf.Min(bodyWidth, Mathf.Ceil(body.preferredWidth) + 4f);
            float textHeight = StoryPanel.Fit(body, textWidth);
            float nameHeight = StoryPanel.Fit(speaker, Mathf.Max(1f, speakerWidth));
            float gap = speakerWidth > 0f ? 24f : 0f;
            float width = speakerWidth + gap + textWidth;
            panel.Resize(new Vector2(width + 48f, Mathf.Max(nameHeight, textHeight) + 24f));
            StoryPanel.Place(speaker, -width * 0.5f + speakerWidth * 0.5f, 0f);
            StoryPanel.Place(body, width * 0.5f - textWidth * 0.5f, 0f);
            remaining = BarkQueueState.Duration(body.text);
        }
        private void OnDisable() { if (panel != null) panel.SetVisible(false); }
        private void DialogueOpened() => panel?.SetVisible(false);
        private void DialogueClosed() { if (isActiveAndEnabled) Tick(0); }
        private void OnDestroy()
        {
            if (dialogue == null) return;
            dialogue.OnOpened -= DialogueOpened;
            dialogue.OnClosed -= DialogueClosed;
        }
    }
}
