using System;
using System.Linq;
using EyesOnTheLight.Story;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class StoryPaginationTests
    {
        private static DialogueLine Line(string text) =>
            DialogueDatabase.Parse(StoryModelTests.Json.Replace("하나 둘", text)).GetLine("a");

        [TestCase("First clause, another clause; final clause.")]
        [TestCase("First sentence! Another question? A final thought… Done.")]
        [TestCase("첫째 절、둘째 절。셋째 절，마지막 절.")]
        public void DialoguePagesEndAtPunctuationAndRetainEveryCharacter(string text)
        {
            var pages = StoryPagination.Dialogue(Line(text), (page, lines) => page.Length <= lines * 10);
            Assert.That(pages.Length, Is.GreaterThan(1));
            foreach (string page in pages.Take(pages.Length - 1))
                Assert.That(",;.!?…、。，".Contains(page.Last()), Is.True, page);
            SameText(pages, text);
        }

        [Test]
        public void KoreanClauseEndingsAreUsedOnlyWhenPunctuationDoesNotFit()
        {
            const string text = "빛을 바라보고 앞으로 걸으며 끝까지 가세요.";
            var pages = StoryPagination.Dialogue(Line(text), (page, lines) => page.Length <= lines * 6);
            Assert.That(pages, Is.EqualTo(new[] { "빛을 바라보고", "앞으로 걸으며", "끝까지 가세요." }));
            SameText(pages, text);
        }

        [Test]
        public void NarrationPrefersThreeLinesWhileSpeechPrefersTwo()
        {
            const string text = "First clause, another clause.";
            var spoken = Line(text);
            // Narration exists in the real resources; parse a minimal independent table here.
            var narration = DialogueDatabase.Parse("{\"speakers\":{\"narration\":{\"name\":\"\",\"color\":\"#999999\"}},"
                + "\"lines\":[{\"id\":\"n\",\"speaker\":\"narration\",\"text\":\"" + text + "\",\"mode\":\"dialogue\"}],\"hints\":[]}").GetLine("n");
            Assert.That(StoryPagination.Dialogue(spoken, (page, lines) => page.Length <= lines * 10).Length, Is.EqualTo(2));
            Assert.That(StoryPagination.Dialogue(narration, (page, lines) => page.Length <= lines * 10).Length, Is.EqualTo(1));
        }

        [TestCase("(Matthew 14:22)")]
        [TestCase("(마 14:22)")]
        public void ScriptureUsesThreeLinesAndKeepsItsReferenceWithTheFinalClause(string reference)
        {
            string text = "Go into the boat, go ahead of him to the other side, send them away. " + reference;
            var line = Line(text);
            Assert.That(StoryPagination.DialogueLines(line), Is.EqualTo(3));
            var pages = StoryPagination.Dialogue(line, (page, lines) => page.Length <= lines * 13);
            Assert.That(pages.Length, Is.GreaterThan(1));
            Assert.That(pages.Last(), Does.EndWith("send them away. " + reference));
            Assert.That(pages.Any(page => page.StartsWith("(")), Is.False);
            Assert.That(pages.Any(page => page.EndsWith("ahead of")), Is.False);
            SameText(pages, text);
        }

        [Test]
        public void LongSpokenClauseCanUseTheThirdLineWithoutSplittingWords()
        {
            const string text = "Go ahead of him to the other side.";
            var pages = StoryPagination.Dialogue(Line(text), (page, lines) => page.Length <= lines * 12);
            Assert.That(pages, Is.EqualTo(new[] { text }));
        }

        [Test]
        public void BarkPagesAreMeasuredIndependentlyAndNeverLeaveALoneReference()
        {
            const string text = "The Lord said he would go up the mountain alone to pray. (Matthew 14:23)";
            var pages = StoryPagination.Words(text, page => page.Length <= 25 && page == page.Trim());
            Assert.That(pages.All(page => page.Length <= 25), Is.True);
            Assert.That(pages.Last(), Is.EqualTo("pray. (Matthew 14:23)"));
            SameText(pages, text);
        }

        [Test]
        public void UnfittableDialogueClauseIsReportedInsteadOfClippingOrSplittingAPhrase()
        {
            Assert.Throws<InvalidOperationException>(() => StoryPagination.Dialogue(
                Line("A deliberately oversized unpunctuated clause"), (page, lines) => page.Length <= lines));
        }

        private static void SameText(string[] pages, string text) => Assert.That(
            new string(string.Concat(pages).Where(c => !char.IsWhiteSpace(c)).ToArray()),
            Is.EqualTo(new string(text.Where(c => !char.IsWhiteSpace(c)).ToArray())));
    }
}
