using System;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyesOnTheLight.Story
{
    public sealed class DialogueBox : MonoBehaviour
    {
        [Min(1f)] public float charactersPerSecond = 30f;
        public bool IsOpen => State.IsOpen;
        public DialogueSequenceState State { get; } = new DialogueSequenceState();
        public event Action OnOpened { add => State.OnOpened += value; remove => State.OnOpened -= value; }
        public event Action OnClosed { add => State.OnClosed += value; remove => State.OnClosed -= value; }
        private DialogueDatabase database;
        private StoryPanel panel;
        private Text speaker, body, indicator;
        private DialogueLine displayed;
        private string laidOutPage;
        private InputAction advanceAction;

        public void Configure(DialogueDatabase data, Transform head = null)
        {
            database = data ?? throw new ArgumentNullException(nameof(data));
            if (panel == null)
            {
                panel = new StoryPanel("Dialogue", transform, head, new Vector2(1280, 250), -20, 2.4f);
                speaker = panel.Text("Speaker", Vector2.zero, new Vector2(1216, 78), 48);
                body = panel.Text("Line", Vector2.zero, new Vector2(1000, 180), 56, TextAnchor.UpperLeft);
                indicator = panel.Text("Advance", Vector2.zero, new Vector2(200, 64), 40, TextAnchor.MiddleRight);
                indicator.color = StoryPanel.Muted;
                State.Paginate = line => StoryPanel.DialoguePages(body, line, 1000f);
            }
            panel.SetHead(head);
        }

        public void PlaySequence(string[] ids, Action onComplete = null)
        {
            EnsureConfigured();
            if (ids == null) throw new ArgumentNullException(nameof(ids));
            var lines = new DialogueLine[ids.Length];
            for (int i = 0; i < ids.Length; i++) lines[i] = database.GetLine(ids[i]);
            State.PlaySequence(lines, onComplete);
            Render();
        }
        public void Advance() { if (IsOpen) GameAudio.Ui("ui_advance"); State.Advance(); Render(); }
        public void Cancel() { State.Cancel(); Render(); }
        public void Skip() { State.Skip(); Render(); }
        public void RefreshPresentation() { Render(); panel?.Follow(0f); }
        public void Relocalize(DialogueDatabase data)
        {
            database = data;
            State.Relocalize(data.GetLine);
            displayed = null;
            Render();
        }
        private void EnsureConfigured()
        {
            if (database == null) Configure(StoryDirector.EnsureInstance().Database);
        }
        private void OnEnable()
        {
            if (advanceAction == null)
            {
                advanceAction = new InputAction("Advance Dialogue", InputActionType.Button);
                advanceAction.AddBinding("<XRController>{RightHand}/primaryButton");
                advanceAction.AddBinding("<Keyboard>/enter");
                advanceAction.AddBinding("<Keyboard>/numpadEnter");
            }
            advanceAction.Enable();
        }
        private void OnDisable()
        {
            advanceAction?.Disable();
            Cancel();
        }
        private void OnDestroy() => advanceAction?.Dispose();
        private void Update()
        {
            if (!IsOpen) return;
            State.Tick(Time.unscaledDeltaTime, charactersPerSecond);
            if (advanceAction != null && advanceAction.WasPressedThisFrame()) Advance();
            Render();
        }
        private void LateUpdate() { if (IsOpen) panel?.Follow(Time.unscaledDeltaTime); }
        private void Render()
        {
            if (panel == null) return;
            panel.SetVisible(IsOpen);
            if (!IsOpen) { displayed = null; laidOutPage = null; return; }
            if (displayed != State.Current)
            {
                displayed = State.Current;
                DialogueSpeaker person = database.GetSpeaker(displayed.Speaker);
                speaker.text = displayed.Speaker == "narration" ? "" : person.Name;
                if (ColorUtility.TryParseHtmlString(person.Color, out Color color)) speaker.color = color;
            }
            body.text = State.VisibleText;
            indicator.text = Localization.Text(DesktopMode.IsActive ? "advance_desktop" : "advance_vr");
            if (laidOutPage == State.PageText) return;
            laidOutPage = State.PageText;
            // Reserve the complete page during typewriting so the box does not jump each frame.
            float height = StoryPanel.Fit(body, 1000f, State.PageText);
            panel.Resize(new Vector2(1280f, height + 94f));
            StoryPanel.Place(speaker, 0f, height * 0.5f);
            StoryPanel.Place(indicator, 508f, -height * 0.5f - 7f);
            StoryPanel.Place(body, -108f, -39f);
        }
    }
}
