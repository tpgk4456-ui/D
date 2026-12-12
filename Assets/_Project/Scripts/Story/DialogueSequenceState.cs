using System;
using System.Collections.Generic;
using System.Globalization;

namespace EyesOnTheLight.Story
{
    /// <summary>Input- and clock-independent sequence/typewriter state. Replacing/cancelling skips completion.</summary>
    public sealed class DialogueSequenceState
    {
        public bool IsOpen => index >= 0;
        public DialogueLine Current => IsOpen ? lines[index] : null;
        public bool IsRevealing => IsOpen && revealed < characters.Length;
        public int PageIndex { get; private set; }
        public int PageCount => pages.Length;
        public string PageText => IsOpen ? pages[PageIndex] : "";
        public string VisibleText => !IsOpen ? "" : !IsRevealing ? PageText
            : PageText.Substring(0, characters[(int)revealed]);
        public Func<DialogueLine, string[]> Paginate { private get; set; }
        public event Action OnOpened;
        public event Action OnClosed;
        private DialogueLine[] lines = Array.Empty<DialogueLine>();
        private int index = -1;
        private int[] characters = Array.Empty<int>();
        private double revealed;
        private string[] pages = Array.Empty<string>();
        private Action completion;

        public void PlaySequence(IReadOnlyList<DialogueLine> sequence, Action onComplete = null)
        {
            if (sequence == null) throw new ArgumentNullException(nameof(sequence));
            var copy = new DialogueLine[sequence.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = sequence[i] ?? throw new ArgumentException("Sequence has a null line.", nameof(sequence));
            Cancel();
            if (copy.Length == 0) { onComplete?.Invoke(); return; }
            lines = copy;
            completion = onComplete;
            index = 0;
            BeginLine();
            OnOpened?.Invoke();
        }
        public void Tick(double seconds, double charactersPerSecond = 30)
        {
            if (!IsOpen || double.IsNaN(seconds) || double.IsNaN(charactersPerSecond)) return;
            revealed = Math.Min(characters.Length, revealed + Math.Max(0, seconds) * Math.Max(0, charactersPerSecond));
        }
        public void Advance()
        {
            if (!IsOpen) return;
            if (IsRevealing) { revealed = characters.Length; return; }
            if (PageIndex + 1 < pages.Length) { PageIndex++; BeginPage(); return; }
            if (++index < lines.Length) { BeginLine(); return; }
            Action done = completion;
            Close();
            done?.Invoke();
        }
        public void Cancel() { if (IsOpen) Close(); }
        public void Relocalize(Func<string, DialogueLine> resolve)
        {
            if (!IsOpen) return;
            bool wasRevealing = IsRevealing;
            for (int i = 0; i < lines.Length; i++) lines[i] = resolve(lines[i].Id);
            pages = Paginate?.Invoke(Current) ?? new[] { Current.Text };
            PageIndex = Math.Min(PageIndex, pages.Length - 1);
            characters = StringInfo.ParseCombiningCharacters(PageText);
            revealed = wasRevealing ? Math.Min(revealed, characters.Length) : characters.Length;
        }
        public void Skip()
        {
            if (!IsOpen) return;
            Action done = completion;
            Close();
            done?.Invoke();
        }
        private void BeginLine()
        {
            pages = Paginate?.Invoke(Current) ?? new[] { Current.Text };
            PageIndex = 0;
            BeginPage();
        }
        private void BeginPage() { characters = StringInfo.ParseCombiningCharacters(PageText); revealed = 0; }
        private void Close()
        {
            index = -1;
            completion = null;
            lines = Array.Empty<DialogueLine>();
            pages = Array.Empty<string>();
            PageIndex = 0;
            OnClosed?.Invoke();
        }
    }
}
