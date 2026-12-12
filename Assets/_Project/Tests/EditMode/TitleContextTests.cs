using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Tests
{
    public sealed class TitleContextTests
    {
        [Test]
        public void BothTablesContainEveryLiteralLocalizationAndPromptKey()
        {
            var english = Localization.Table(Language.English);
            var korean = Localization.Table(Language.Korean);
            Assert.That(korean.Keys, Is.EquivalentTo(english.Keys));
            var literal = new Regex("Localization\\.(?:Text|Format)\\(\"([^\"]+)\"\\s*[,)]|\"((?:control_|prompt_)[^\"]+)\"");
            string root = Path.Combine(Application.dataPath, "_Project");
            foreach (string path in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                .Where(p => !p.Contains(Path.DirectorySeparatorChar + "Tests" + Path.DirectorySeparatorChar)))
                foreach (Match match in literal.Matches(File.ReadAllText(path)))
                {
                    string key = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
                    Assert.That(english.ContainsKey(key), Is.True, path + ": " + key);
                    Assert.That(korean.ContainsKey(key), Is.True, path + ": " + key);
                }
            foreach (string value in english.Values.Concat(korean.Values))
            {
                Assert.That(value, Is.Not.Empty);
                Assert.That(value, Does.Not.Contain("??"));
                // Mono's linguistic substring search can treat U+FFFD as ignorable.
                // The char overload checks the actual Unicode code point ordinally.
                Assert.That(value.IndexOf('\uFFFD'), Is.EqualTo(-1), value);
            }
            var utf8 = new UTF8Encoding(false, true);
            foreach (string path in Directory.GetFiles(Path.Combine(root, "Resources"), "*.json", SearchOption.AllDirectories))
            {
                string json = File.ReadAllText(path, utf8); // Reject malformed UTF-8 too.
                Assert.That(json.IndexOf('\uFFFD'), Is.EqualTo(-1), path);
                if (!path.Contains(Path.DirectorySeparatorChar + "Dialogue" + Path.DirectorySeparatorChar)) continue;
                var dialogue = DialogueDatabase.Parse(json);
                foreach (var speaker in dialogue.Speakers.Values)
                    Assert.That(speaker.Name.IndexOf('\uFFFD'), Is.EqualTo(-1), path + ": speaker");
                foreach (var line in dialogue.Lines.Values)
                    Assert.That(line.Text.IndexOf('\uFFFD'), Is.EqualTo(-1), path + ": " + line.Id);
                foreach (var hint in dialogue.Hints.Values)
                {
                    Assert.That(hint.Text.IndexOf('\uFFFD'), Is.EqualTo(-1), path + ": " + hint.Id);
                    Assert.That(hint.Desktop.IndexOf('\uFFFD'), Is.EqualTo(-1), path + ": desktop " + hint.Id);
                }
            }
        }

        [TestCase(Language.English, true)]
        [TestCase(Language.Korean, true)]
        [TestCase(Language.English, false)]
        [TestCase(Language.Korean, false)]
        public void TitleAndEveryPromptFitWithCrispReadableText(Language language, bool desktop)
        {
            var previousScenes = EditorSceneManager.GetSceneManagerSetup();
            Language previous = Localization.Current;
            bool wasDesktop = DesktopMode.IsActive;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                Localization.SetLanguage(language, false);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, desktop);
                var camera = new GameObject("Title test camera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.position = Vector3.up * 1.7f;
                camera.fieldOfView = 60f;
                camera.aspect = 1280f / 720f;
                var title = new GameObject("Title").AddComponent<TitleMenu>();
                title.Configure(null, camera.transform);
                Assert.That(title.MenuCanvas.GetComponent<GraphicRaycaster>(), Is.Not.Null);
                Assert.That(title.StartButton.GetComponentInChildren<Text>().text, Is.EqualTo(Localization.Text("start")));
                Assert.That(title.MenuCanvas.GetComponentsInChildren<Button>().Length, Is.EqualTo(3));
                CheckLabels(title.MenuCanvas);
                SceneSnapshot.VerifyStoryText(camera, "Title fit " + language);
                Rect titleRect = SceneSnapshot.StoryViewportRect(camera, (RectTransform)title.MenuCanvas.transform);
                Assert.That(titleRect.xMin, Is.GreaterThan(0));
                Assert.That(titleRect.xMax, Is.LessThan(1));
                Assert.That(titleRect.yMin, Is.GreaterThan(0));
                Assert.That(titleRect.yMax, Is.LessThan(1));
                title.MenuCanvas.gameObject.SetActive(false);

                var prompt = new GameObject("Prompt").AddComponent<InteractionPrompt>();
                prompt.Configure(camera.transform);
                var table = Localization.Table(language);
                var controls = table.Keys.Where(k => k.StartsWith("control_")).ToArray();
                foreach (string action in table.Keys.Where(k => k.StartsWith("prompt_")))
                    foreach (string control in controls)
                    {
                        prompt.Show(control, action);
                        Assert.That(prompt.IsShowing, Is.True, control + "/" + action);
                        CheckLabels(prompt.PromptCanvas);
                        SceneSnapshot.VerifyStoryText(camera, "Prompt fit " + language + "/" + control + "/" + action);
                    }
                SceneSnapshot.VerifyStoryText(camera, "Prompt fit " + language);
            }
            finally
            {
                Localization.SetLanguage(previous, false);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, wasDesktop);
                if (previousScenes.Length > 0 && previousScenes.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static void CheckLabels(Canvas canvas)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var text in canvas.GetComponentsInChildren<Text>())
            {
                Assert.That(text.resizeTextForBestFit, Is.False);
                if (string.IsNullOrEmpty(text.text)) continue;
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 1f), text.name);
                Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1f), text.name);
                Assert.That(text.canvas.scaleFactor, Is.GreaterThanOrEqualTo(2f));
            }
        }

        [Test]
        public void PromptKeepsClearOfSimultaneousStoryPanels()
        {
            var previousScenes = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                var camera = new GameObject("Prompt camera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.position = Vector3.up * 1.7f;
                camera.fieldOfView = 60;
                camera.aspect = 1280f / 720f;
                var story = new GameObject("Story").AddComponent<StoryDirector>();
                story.LoadScene("S2", camera.transform);
                story.Hints.ShowOnce("T4");
                story.Bark("S2_10");
                story.Hints.RefreshPresentation();
                story.Barks.RefreshPresentation();
                var prompt = new GameObject("Prompt").AddComponent<InteractionPrompt>();
                prompt.Configure(camera.transform);
                prompt.RefreshPresentation(); // Cache the real story canvases.
                foreach (float pitch in new[] { -30f, 0f, 30f })
                {
                    camera.transform.rotation = Quaternion.Euler(pitch, 0, 0);
                    prompt.Show("control_space", "prompt_walk");
                    Canvas.ForceUpdateCanvases();
                    if (pitch == 0f) Assert.That(prompt.IsShowing, Is.True);
                    if (!prompt.IsShowing) continue; // No free space: hiding is preferable to covering tutorials.
                    Rect own = SceneSnapshot.StoryViewportRect(camera, (RectTransform)prompt.PromptCanvas.transform);
                    foreach (var canvas in story.GetComponentsInChildren<Canvas>())
                        if (canvas.name == "Dialogue" || canvas.name == "Hint Card" || canvas.name == "Bark")
                            Assert.That(own.Overlaps(SceneSnapshot.StoryViewportRect(camera, (RectTransform)canvas.transform)), Is.False);
                }
            }
            finally
            {
                if (previousScenes.Length > 0 && previousScenes.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
