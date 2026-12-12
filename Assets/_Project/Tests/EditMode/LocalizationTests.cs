using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using EyesOnTheLight.Ending;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyesOnTheLight.Tests
{
    public sealed class LocalizationTests
    {
        [Test]
        public void SwitchingLanguageImmediatelyChangesAVisibleLabelAndSubtitle()
        {
            Language previous = Localization.Current;
            var root = new GameObject("Localization label test");
            try
            {
                Localization.SetLanguage(Language.English, false);
                var label = WorldSpaceUI.CreateText(root.transform, "Visible label", "", Vector2.zero, new Vector2(500, 100), 48);
                label.gameObject.AddComponent<LocalizedLabel>().Bind("start");
                var subtitle = root.AddComponent<Subtitle>();
                subtitle.ShowKey("ending", 4f);
                Assert.That(label.gameObject.activeInHierarchy, Is.True);
                Assert.That(label.text, Is.EqualTo("Start"));
                Localization.SetLanguage(Language.Korean, false);
                Assert.That(label.text, Is.EqualTo("시작"));
                Assert.That(subtitle.CurrentText, Is.EqualTo(Localization.Text("ending")));
                Localization.SetLanguage(Language.English, false);
                Assert.That(label.text, Is.EqualTo("Start"));
                Assert.That(subtitle.CurrentText, Does.Contain("Matthew 14:31"));
            }
            finally { Object.DestroyImmediate(root); Localization.SetLanguage(previous, false); }
        }

        [Test]
        public void SwitchingPreservesDialogueCallbacksHintsQuestsAndQueuedSideBarks()
        {
            Language previous = Localization.Current;
            var root = new GameObject("Localization story test");
            try
            {
                Localization.SetLanguage(Language.English, false);
                var story = root.AddComponent<StoryDirector>();
                story.LoadScene("S2");
                story.Quests.Model.Add("Q1", "quest_oars", 2);
                story.Quests.Model.AddProgress("Q1");
                int opened = 0, closed = 0, completed = 0;
                story.Dialogue.OnOpened += () => opened++;
                story.Dialogue.OnClosed += () => closed++;
                story.PlaySequence(new[] { "S2_03", "S2_04" }, () => completed++);
                story.Dialogue.Advance();
                story.Hints.Show("T5");
                story.Barks.BarkOnce("S2_20", "left");
                Assert.That(story.Barks.BarkOnce("S2_20", "right"), Is.False);
                Localization.SetLanguage(Language.Korean, false);
                var labels = root.GetComponentsInChildren<Text>(true);
                Assert.That(labels.Single(t => t.name == "Line" && t.transform.parent.name == "Dialogue").text,
                    Is.EqualTo(story.Dialogue.State.PageText));
                Assert.That(story.Database.GetHint("T5").Text,
                    Does.StartWith(labels.Single(t => t.name == "Hint").text));
                Assert.That(labels.Single(t => t.name == "Quest 0").text, Does.Contain("노 찾기 (1/2)"));
                Assert.That(story.Hints.CurrentId, Is.EqualTo("T5"));
                Assert.That(story.Dialogue.State.Current.Id, Is.EqualTo("S2_03"));
                Assert.That(opened, Is.EqualTo(1));
                Assert.That(closed, Is.Zero);
                Assert.That(completed, Is.Zero);
                story.Dialogue.Skip();
                Assert.That(completed, Is.EqualTo(1));
                Assert.That(labels.Single(t => t.name == "Line" && t.transform.parent.name == "Bark").text,
                    Is.Not.Empty);
                Assert.That(story.Database.GetLine("S2_20").WithSide("왼쪽").Text,
                    Does.StartWith(labels.Single(t => t.name == "Line" && t.transform.parent.name == "Bark").text));
                Localization.SetLanguage(Language.English, false);
                Assert.That(story.Database.GetLine("S2_20").WithSide("left").Text,
                    Does.StartWith(labels.Single(t => t.name == "Line" && t.transform.parent.name == "Bark").text));
                Assert.That(story.Barks.State.PendingCount, Is.Zero);
                Assert.That(story.Quests.Model.Get("Q1").Progress, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(root); Localization.SetLanguage(previous, false); }
        }

        [Test]
        public void VisibleResultsAndButtonLabelsRefreshWithoutChangingStats()
        {
            Language previous = Localization.Current;
            var root = new GameObject("Localized result test");
            try
            {
                Localization.SetLanguage(Language.English, false);
                var result = root.AddComponent<ResultPanel>();
                result.Show();
                string english = result.SummaryText;
                Assert.That(english, Does.Contain("Time"));
                Assert.That(result.RetryButton.GetComponentInChildren<Text>().text, Is.EqualTo("Play Again"));
                Localization.SetLanguage(Language.Korean, false);
                Assert.That(result.SummaryText, Does.Contain("걸린 시간"));
                Assert.That(result.RetryButton.GetComponentInChildren<Text>().text, Is.EqualTo("다시 하기"));
                Localization.SetLanguage(Language.English, false);
                Assert.That(result.SummaryText, Is.EqualTo(english));
                Assert.That(result.PanelCanvas.gameObject.activeInHierarchy, Is.True);
            }
            finally { Object.DestroyImmediate(root); Localization.SetLanguage(previous, false); }
        }

        [TestCase(Language.English)]
        [TestCase(Language.Korean)]
        public void RowingHintSwitchesFullInstructionsWithInputMode(Language language)
        {
            Language previous = Localization.Current;
            bool previousDesktop = DesktopMode.IsActive;
            var root = new GameObject("Rowing hint mode test");
            try
            {
                Localization.SetLanguage(language, false);
                var hints = root.AddComponent<HintCard>();
                var data = DialogueDatabase.Load("S1");
                hints.Configure(data);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, false);
                hints.Show("T1");
                var label = root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Hint");
                Assert.That(label.text, Is.EqualTo(data.GetHint("T1").Text));
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, true);
                hints.Tick(0f);
                Assert.That(label.text, Is.EqualTo(data.GetHint("T1").Desktop));
                Assert.That(root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Desktop Keys").gameObject.activeSelf, Is.False);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, false);
                hints.Tick(0f);
                Assert.That(label.text, Is.EqualTo(data.GetHint("T1").Text));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Localization.SetLanguage(previous, false);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, previousDesktop);
            }
        }

        [TestCase(Language.English)]
        [TestCase(Language.Korean)]
        public void EveryTranslationFitsCompactPagesWithoutLosingText(Language language) =>
            CheckTranslations(language, DesktopMode.IsActive, hintsOnly: false);

        [TestCase(Language.English, false)]
        [TestCase(Language.Korean, false)]
        [TestCase(Language.English, true)]
        [TestCase(Language.Korean, true)]
        public void EveryHintFitsOneCardWithoutPaging(Language language, bool desktop) =>
            CheckTranslations(language, desktop, hintsOnly: true);

        private static void CheckTranslations(Language language, bool desktop, bool hintsOnly)
        {
            Language previous = Localization.Current;
            bool previousDesktop = DesktopMode.IsActive;
            var previousScenes = EditorSceneManager.GetSceneManagerSetup();
            var testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Translation layout test");
            SceneManager.MoveGameObjectToScene(root, testScene);
            try
            {
                var camera = new GameObject("Layout camera", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.transform.localPosition = Vector3.up * 1.7f;
                camera.fieldOfView = 60f;
                camera.aspect = 1280f / 720f;
                var target = new GameObject("Jesus Light Target");
                target.transform.SetParent(root.transform, false);
                target.transform.localPosition = new Vector3(0f, 1.7f, 60f);
                Localization.SetLanguage(language, false);
                // EditMode has no runtime bootstrap; exercise the real desktop/VR branches.
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, desktop);
                var dialogue = root.AddComponent<DialogueBox>();
                var hints = root.AddComponent<HintCard>();
                var barks = root.AddComponent<BarkPlayer>();
                for (int scene = 0; scene < 3; scene++)
                {
                    var data = DialogueDatabase.Load("S" + scene);
                    dialogue.Configure(data, camera.transform);
                    hints.Configure(data, camera.transform);
                    barks.Configure(data, dialogue, camera.transform);
                    foreach (var line in data.Lines.Values.Where(_ => !hintsOnly))
                    {
                        var pages = new List<string>();
                        if (line.Mode == "dialogue")
                        {
                            dialogue.PlaySequence(new[] { line.Id });
                            while (dialogue.IsOpen)
                            {
                                if (dialogue.State.IsRevealing) dialogue.Advance();
                                pages.Add(dialogue.State.PageText);
                                dialogue.RefreshPresentation();
                                CheckLabels(root, line.Id);
                                SceneSnapshot.VerifyStoryText(camera, line.Id);
                                dialogue.Advance();
                            }
                            AssertSameText(string.Concat(pages), line.Text, line.Id);
                        }
                        else
                        {
                            dialogue.Cancel(); barks.State.Clear(); barks.Bark(line.Id, "right");
                            for (int page = 0; page < barks.PageCount; page++)
                            {
                                barks.RefreshPresentation();
                                pages.Add(root.GetComponentsInChildren<Text>().Single(t => t.name == "Line").text);
                                CheckLabels(root, line.Id);
                                SceneSnapshot.VerifyStoryText(camera, line.Id);
                                if (page + 1 < barks.PageCount) barks.Tick(1000);
                            }
                            AssertSameText(string.Concat(pages), line.WithSide(Localization.Text("side_right")).Text, line.Id);
                        }
                    }
                    dialogue.Cancel();
                    barks.State.Clear(); barks.Tick(0);
                    foreach (var hint in data.Hints.Values.Where(_ => hintsOnly))
                    {
                        hints.State.Clear();
                        hints.Show(hint.Id);
                        hints.RefreshPresentation();
                        Assert.That(hints.PageCount, Is.EqualTo(1), hint.Id);
                        var label = root.GetComponentsInChildren<Text>().Single(t => t.name == "Hint");
                        string expected = hint.Id == "T1" && desktop ? hint.Desktop : hint.Text;
                        Assert.That(label.text, Is.EqualTo(expected), hint.Id);
                        CheckLabels(root, hint.Id);
                        SceneSnapshot.VerifyStoryText(camera, hint.Id);
                        hints.Tick(1000);
                        Assert.That(label.text, Is.EqualTo(expected), "Hint must never auto-page: " + hint.Id);
                        Assert.That(hints.PageIndex, Is.Zero, hint.Id);
                    }
                    hints.State.Clear(); hints.gameObject.SetActive(false); hints.gameObject.SetActive(true);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Localization.SetLanguage(previous, false);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, previousDesktop);
                if (previousScenes.Length > 0 && previousScenes.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static void AssertSameText(string actual, string expected, string id) => Assert.That(
            new string(actual.Where(c => !char.IsWhiteSpace(c)).ToArray()),
            Is.EqualTo(new string(expected.Where(c => !char.IsWhiteSpace(c)).ToArray())), id);

        private static void CheckLabels(GameObject root, string id)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var text in root.GetComponentsInChildren<Text>())
            {
                Assert.That(text.resizeTextForBestFit, Is.False, id);
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 1), id + "/" + text.name);
                Assert.That(text.fontSize, Is.EqualTo(text.name == "Speaker" ? 48 : text.name == "Hint" ? 44 :
                    text.name == "Line" ? 56 : 40), id);
                Assert.That(text.canvas.GetComponent<CanvasScaler>().dynamicPixelsPerUnit, Is.GreaterThanOrEqualTo(2));
                if (text.name == "Line" || text.name == "Hint")
                {
                    var settings = text.GetGenerationSettings(new Vector2(text.rectTransform.rect.width, 10000f));
                    settings.verticalOverflow = VerticalWrapMode.Overflow;
                    using (var generator = new TextGenerator())
                    {
                        generator.Populate(text.text, settings);
                        int maxLines = text.transform.parent.name == "Bark" ? 1 : 3;
                        Assert.That(generator.lineCount, Is.LessThanOrEqualTo(maxLines), id + "/" + text.name);
                    }
                }
                var bounds = ((RectTransform)text.canvas.transform).rect;
                var corners = new Vector3[4];
                text.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector3 local = text.canvas.transform.InverseTransformPoint(corner);
                    Assert.That(local.x, Is.InRange(bounds.xMin - 1f, bounds.xMax + 1f), id + "/" + text.name);
                    Assert.That(local.y, Is.InRange(bounds.yMin - 1f, bounds.yMax + 1f), id + "/" + text.name);
                }
            }
        }
    }
}
