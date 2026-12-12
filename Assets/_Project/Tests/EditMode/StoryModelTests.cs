using System;
using System.Collections.Generic;
using EyesOnTheLight.Story;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class StoryModelTests
    {
        [Test]
        public void PagesKeepTheLineIdAndCompleteOnlyAfterTheLastPage()
        {
            var state = new DialogueSequenceState { Paginate = line => line.Text.Split(' ') };
            int opened = 0, closed = 0, completed = 0;
            state.OnOpened += () => opened++;
            state.OnClosed += () => closed++;
            state.PlaySequence(new[] { Lines()[0] }, () => completed++);
            Assert.That(state.PageCount, Is.EqualTo(2));
            state.Tick(1, 1);
            Assert.That(state.VisibleText, Is.EqualTo("하"));
            state.Advance();
            Assert.That(state.VisibleText, Is.EqualTo("하나"));
            state.Advance();
            Assert.That(state.Current.Id, Is.EqualTo("a"));
            Assert.That(state.PageIndex, Is.EqualTo(1));
            Assert.That(state.IsRevealing, Is.True);
            Assert.That(completed, Is.Zero);
            state.Advance();
            Assert.That(state.VisibleText, Is.EqualTo("둘"));
            state.Advance();
            Assert.That(state.IsOpen, Is.False);
            Assert.That(opened, Is.EqualTo(1));
            Assert.That(closed, Is.EqualTo(1));
            Assert.That(completed, Is.EqualTo(1));
        }

        [Test]
        public void RelocalizingAPageKeepsRevealStateAndClampsToTheNewPageCount()
        {
            var state = new DialogueSequenceState { Paginate = line => line.Text.Split(' ') };
            int completed = 0;
            state.PlaySequence(new[] { Lines()[0] }, () => completed++);
            state.Advance();
            state.Advance();
            state.Advance();
            var translated = DialogueDatabase.Parse(Json.Replace("하나 둘", "One"));
            state.Relocalize(translated.GetLine);
            Assert.That(state.PageIndex, Is.Zero);
            Assert.That(state.VisibleText, Is.EqualTo("One"));
            Assert.That(state.IsRevealing, Is.False);
            Assert.That(completed, Is.Zero);
            state.Skip();
            state.Skip();
            Assert.That(completed, Is.EqualTo(1));
        }

        [Test]
        public void MissingLocalizedIdsUseAlternateAndWarnOnlyWhenUsed()
        {
            var primary = DialogueDatabase.Parse(Json.Replace("\"id\":\"b\"", "\"id\":\"other\"")
                .Replace("\"id\":\"h\"", "\"id\":\"otherHint\""));
            var warnings = new List<string>();
            var data = DialogueDatabase.WithFallback(primary, DialogueDatabase.Parse(Json), warnings.Add);
            Assert.That(warnings, Is.Empty);
            Assert.That(data.GetLine("a").Id, Is.EqualTo("a"));
            Assert.That(warnings, Is.Empty);
            Assert.That(data.GetLine("b").Text, Is.EqualTo("끝"));
            Assert.That(data.GetHint("h").Text, Is.EqualTo("잡으세요"));
            Assert.That(warnings, Is.EqualTo(new[] { "b", "h" }));
            Assert.That(data.TryGetLine("missing", out _), Is.False);
            Assert.Throws<KeyNotFoundException>(() => data.GetHint("missing"));
        }

        [Test]
        public void RelocalizingARevealedSequenceKeepsPositionAndCompletion()
        {
            var state = new DialogueSequenceState();
            int completed = 0, opened = 0, closed = 0;
            state.OnOpened += () => opened++;
            state.OnClosed += () => closed++;
            state.PlaySequence(Lines(), () => completed++);
            state.Advance();
            var english = DialogueDatabase.Parse(Json.Replace("하나 둘", "One two").Replace("끝", "End"));
            state.Relocalize(english.GetLine);
            Assert.That(state.Current.Id, Is.EqualTo("a"));
            Assert.That(state.VisibleText, Is.EqualTo("One two"));
            Assert.That(opened, Is.EqualTo(1));
            Assert.That(closed, Is.Zero);
            state.Advance();
            Assert.That(state.Current.Text, Is.EqualTo("End"));
            state.Skip();
            Assert.That(completed, Is.EqualTo(1));
        }

        internal const string Json = "{\"speakers\":{\"peter\":{\"name\":\"베드로\",\"color\":\"#5E9E98\"}}," +
            "\"lines\":[{\"id\":\"a\",\"speaker\":\"peter\",\"text\":\"하나 둘\",\"mode\":\"dialogue\"}," +
            "{\"id\":\"b\",\"speaker\":\"peter\",\"text\":\"끝\",\"mode\":\"bark\"}]," +
            "\"hints\":[{\"id\":\"h\",\"text\":\"잡으세요\",\"desktop\":\"E\"}]}";
        private static DialogueLine[] Lines()
        {
            var database = DialogueDatabase.Parse(Json);
            return new[] { database.GetLine("a"), database.GetLine("b") };
        }

        [Test]
        public void SkipCompletesExactlyOnceAndAllowsCompletionToOpenTheNextSequence()
        {
            var state = new DialogueSequenceState();
            int completed = 0, closed = 0;
            state.OnClosed += () => closed++;
            state.PlaySequence(Lines(), () =>
            {
                completed++;
                state.PlaySequence(Lines(), () => completed++);
            });
            state.Skip();
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(state.IsOpen, Is.True, "A chained sequence survives the old sequence's completion");
            state.Skip();
            state.Skip();
            Assert.That(state.IsOpen, Is.False);
            Assert.That(completed, Is.EqualTo(2));
            Assert.That(closed, Is.EqualTo(2));
            state.PlaySequence(Lines(), () => completed++);
            state.Cancel();
            state.Skip();
            Assert.That(completed, Is.EqualTo(2), "Cancel still discards completion");
        }

        [Test]
        public void SideTokensResolvePerLineWithoutChangingTheDatabase()
        {
            var data = DialogueDatabase.Parse(Json.Replace("끝", "{side}! {side}!"));
            var line = data.GetLine("b");
            var left = line.WithSide("왼쪽");
            var right = line.WithSide("오른쪽");
            Assert.That(left.Text, Is.EqualTo("왼쪽! 왼쪽!"));
            Assert.That(right.Text, Is.EqualTo("오른쪽! 오른쪽!"));
            Assert.That(line.Text, Is.EqualTo("{side}! {side}!"));
            Assert.That(left.Id, Is.EqualTo(line.Id));
            Assert.That(left.Speaker, Is.EqualTo(line.Speaker));
        }

        [Test]
        public void DatabaseReadsDictionaryUnicodeModesAndOptionalHintFields()
        {
            var data = DialogueDatabase.Parse(Json.Replace("끝", "\\uB05D"));
            Assert.That(data.GetSpeaker("peter").Name, Is.EqualTo("베드로"));
            Assert.That(data.GetSpeaker("peter").Color, Is.EqualTo("#5E9E98"));
            Assert.That(data.GetLine("b").Text, Is.EqualTo("끝"));
            Assert.That(data.GetLine("b").Mode, Is.EqualTo("bark"));
            Assert.That(data.GetHint("h").Desktop, Is.EqualTo("E"));
            Assert.That(data.GetHint("h").Icon, Is.EqualTo("button"));
            Assert.That(data.TryGetLine("missing", out _), Is.False);
            Assert.That(data.TryGetHint("missing", out _), Is.False);
            Assert.That(data.TryGetLine("A", out _), Is.False);
            Assert.Throws<KeyNotFoundException>(() => data.GetLine("missing"));
        }

        [Test]
        public void DatabaseRejectsBadSchemaDuplicatesAndMalformedJson()
        {
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse(Json + "garbage"));
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse(Json.Replace("#5E9E98", "blue")));
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse(Json.Replace("\"id\":\"b\"", "\"id\":\"a\"")));
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse(Json.Replace("\"speaker\":\"peter\"", "\"speaker\":\"unknown\"")));
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse(Json.Replace("\"mode\":\"bark\"", "\"mode\":\"invalid\"")));
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse("{\"speakers\":{},\"speakers\":{}}"));
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse("{\"speakers\":{},\"lines\":[],\"hints\":[null]}"));
            Assert.Throws<FormatException>(() => DialogueDatabase.Parse(Json.Replace("하나 둘", "\\x")));
            Assert.Throws<ArgumentNullException>(() => DialogueDatabase.Parse(null));
        }

        [Test]
        public void AdvanceFinishesTypewriterThenChangesLineAndCompletesExactlyOnce()
        {
            var state = new DialogueSequenceState();
            int opened = 0, closed = 0, completed = 0;
            state.OnOpened += () => opened++;
            state.OnClosed += () => closed++;
            state.PlaySequence(Lines(), () => completed++);
            Assert.That(state.VisibleText, Is.Empty);
            state.Tick(0.04);
            Assert.That(state.VisibleText, Is.EqualTo("하"));
            state.Advance();
            Assert.That(state.Current.Id, Is.EqualTo("a"));
            Assert.That(state.VisibleText, Is.EqualTo("하나 둘"));
            state.Advance();
            Assert.That(state.Current.Id, Is.EqualTo("b"));
            state.Advance();
            Assert.That(state.IsOpen, Is.True);
            Assert.That(state.VisibleText, Is.EqualTo("끝"));
            state.Advance();
            state.Advance();
            state.Tick(100);
            Assert.That(state.IsOpen, Is.False);
            Assert.That(state.Current, Is.Null);
            Assert.That(state.VisibleText, Is.Empty);
            Assert.That(opened, Is.EqualTo(1));
            Assert.That(closed, Is.EqualTo(1));
            Assert.That(completed, Is.EqualTo(1));
        }

        [Test]
        public void NaturalRevealEmptySequencesCancellationAndReplacementHaveDefinedCompletion()
        {
            var state = new DialogueSequenceState();
            int completed = 0, closed = 0;
            state.OnClosed += () => closed++;
            state.PlaySequence(Lines(), () => completed++);
            state.Tick(-1);
            Assert.That(state.VisibleText, Is.Empty);
            state.Tick(10);
            Assert.That(state.IsRevealing, Is.False);
            state.Advance();
            Assert.That(state.Current.Id, Is.EqualTo("b"));
            state.PlaySequence(Lines(), () => completed++);
            Assert.That(closed, Is.EqualTo(1));
            state.Cancel();
            state.Cancel();
            Assert.That(closed, Is.EqualTo(2));
            Assert.That(completed, Is.Zero);
            state.PlaySequence(Array.Empty<DialogueLine>(), () => completed++);
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(state.IsOpen, Is.False);
        }

        [Test]
        public void SequenceCopiesCallerArrayAndCompletionCanOpenAnotherSequence()
        {
            var state = new DialogueSequenceState();
            var lines = Lines();
            state.PlaySequence(new[] { lines[1] }, () => state.PlaySequence(Lines()));
            lines[1] = null;
            state.Advance();
            state.Advance();
            Assert.That(state.IsOpen, Is.True);
            Assert.That(state.Current.Id, Is.EqualTo("a"));
            Assert.Throws<ArgumentException>(() => state.PlaySequence(new DialogueLine[] { null }));
            Assert.That(state.Current.Id, Is.EqualTo("a"));
        }

        [Test]
        public void BarkQueueCapsPendingAtTwoAndReplacesOlderDuplicates()
        {
            var queue = new BarkQueueState();
            queue.Enqueue("current");
            Assert.That(queue.TryStartNext(), Is.True);
            queue.Enqueue("oldest");
            queue.Enqueue("b");
            queue.Enqueue("c");
            Assert.That(queue.PendingCount, Is.EqualTo(2));
            Assert.That(queue.Enqueue("current"), Is.False);
            queue.Enqueue("b"); // c,b: the old copy of b is dropped.
            queue.Complete("current");
            queue.TryStartNext();
            Assert.That(queue.CurrentId, Is.EqualTo("c"));
            queue.Complete("c");
            queue.TryStartNext();
            Assert.That(queue.CurrentId, Is.EqualTo("b"));
            Assert.That(BarkQueueState.Duration("12345"), Is.EqualTo(2.5).Within(0.00001));
        }

        [Test]
        public void BarkOnceRemembersAcceptedNormalBarksAndResetsPerScene()
        {
            var queue = new BarkQueueState();
            Assert.That(queue.Enqueue("a", true), Is.True);
            Assert.That(queue.Enqueue("a", true), Is.False);
            queue.TryStartNext();
            queue.Complete("a");
            Assert.That(queue.Enqueue("a", true), Is.False);
            Assert.That(queue.Enqueue("b"), Is.True);
            Assert.That(queue.Enqueue("b", true), Is.False);
            queue.Clear();
            Assert.That(queue.CurrentId, Is.Null);
            Assert.That(queue.PendingCount, Is.Zero);
            Assert.That(queue.Enqueue("a", true), Is.True);
        }

        [Test]
        public void DroppedBarkDoesNotConsumeOnceUntilItActuallyStarts()
        {
            var queue = new BarkQueueState();
            queue.Enqueue("dropped", true);
            queue.Enqueue("b");
            queue.Enqueue("c");
            Assert.That(queue.HasSeen("dropped"), Is.False);
            Assert.That(queue.Enqueue("dropped", true), Is.True);
            queue.TryStartNext();
            Assert.That(queue.CurrentId, Is.EqualTo("c"));
            queue.Complete("c");
            queue.TryStartNext();
            Assert.That(queue.CurrentId, Is.EqualTo("dropped"));
            Assert.That(queue.HasSeen("dropped"), Is.True);
        }

        [Test]
        public void HintsQueueWithoutInterruptingCurrentAndCanCompletePendingHints()
        {
            var queue = new HintQueueState();
            queue.Enqueue("first", true);
            queue.TryStartNext();
            queue.Enqueue("second");
            queue.Enqueue("third");
            queue.Enqueue("fourth");
            Assert.That(queue.PendingCount, Is.EqualTo(3));
            Assert.That(queue.TryStartNext(), Is.False);
            Assert.That(queue.CurrentId, Is.EqualTo("first"));
            Assert.That(queue.Complete("second"), Is.True);
            Assert.That(queue.Complete("missing"), Is.False);
            queue.Complete("first");
            queue.TryStartNext();
            Assert.That(queue.CurrentId, Is.EqualTo("third"));
            Assert.That(queue.Enqueue("first", true), Is.False);
            Assert.That(queue.Enqueue("first"), Is.True); // Ordinary Show supports reminder cards.
            Assert.That(queue.Enqueue("third"), Is.False);
        }

        [Test]
        public void QuestLockProgressCompletionAndNoOpChangesEmitExactlyOneEventEach()
        {
            var model = new QuestLogModel();
            var changes = new List<string>();
            model.OnChanged += q => changes.Add(q.Id + ":" + q.State + ":" + q.Progress);
            Quest quest = model.Add("oars", "노 찾기", 2, locked: true);
            Assert.That(quest.Optional, Is.False);
            Assert.That(model.AddProgress("oars"), Is.False);
            Assert.That(model.Complete("oars"), Is.False);
            Assert.That(model.Activate("oars"), Is.True);
            Assert.That(model.Activate("oars"), Is.False);
            Assert.That(model.SetProgress("oars", -10), Is.False);
            Assert.That(model.AddProgress("oars"), Is.True);
            Assert.That(model.SetProgress("oars", 1), Is.False);
            Assert.That(model.AddProgress("oars", int.MaxValue), Is.True);
            Assert.That(quest.Progress, Is.EqualTo(2));
            Assert.That(quest.State, Is.EqualTo(QuestState.Done));
            Assert.That(model.SetProgress("oars", 0), Is.False);
            Assert.That(model.Complete("oars"), Is.False);
            Assert.That(changes, Is.EqualTo(new[] { "oars:Locked:0", "oars:Active:0", "oars:Active:1", "oars:Done:2" }));
            Assert.That(model.Add("basket", "바구니 싣기", optional: true).Optional, Is.True);
            Assert.That(model.Complete("basket"), Is.True);
            Assert.That(model.TryGet("missing", out _), Is.False);
            Assert.That(model.Quests[0], Is.SameAs(quest));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Add("bad", "Bad", 0));
            Assert.Throws<ArgumentException>(() => model.Add("oars", "Duplicate"));
        }
    }
}
