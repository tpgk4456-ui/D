using System.Linq;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EyesOnTheLight.Tests
{
    public sealed class FaithGaugeHudTests
    {
        private SceneSetup[] previous;
        private Language language;
        private FaithGaugeHud hud;
        private bool previousDesktop;

        [SetUp]
        public void OpenWalkingScene()
        {
            previous = EditorSceneManager.GetSceneManagerSetup(); language = Localization.Current;
            previousDesktop = DesktopMode.IsActive;
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[2], OpenSceneMode.Single);
            hud = Object.FindAnyObjectByType<FaithGaugeHud>();
            Assert.That(hud, Is.Not.Null, "BuildAll.Run must generate the faith HUD before tests.");
            hud.SetPresentationMode(true, true); hud.Refresh(0f);
        }

        [TearDown]
        public void Restore()
        {
            Localization.SetLanguage(language, false);
            typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, previousDesktop);
            if (previous.Length > 0 && previous.All(scene => !string.IsNullOrEmpty(scene.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void SavedS2HasExactlyOneBoundHudWithPersistentSpritesAndSharedFont()
        {
            Assert.That(Object.FindObjectsByType<FaithGaugeHud>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(hud.gauge, Is.SameAs(Object.FindAnyObjectByType<WindUpGauge>()));
            Assert.That(hud.head, Is.SameAs(hud.gauge.head));
            Assert.That(hud.director, Is.SameAs(Object.FindAnyObjectByType<WalkOnWaterDirector>()));
            foreach (var graphic in hud.GetComponentsInChildren<Graphic>(true)) Assert.That(graphic.raycastTarget, Is.False);
            foreach (var image in hud.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                Assert.That(image.sprite, Is.Not.Null, image.name);
                Assert.That(AssetDatabase.Contains(image.sprite), Is.True, image.name);
            }
            foreach (var text in hud.GetComponentsInChildren<Text>(true)) Assert.That(text.font, Is.SameAs(UiFont.Default));
        }

        [Test]
        public void DesktopCanvasIsCentredAboveGazeAndScalesFrom1080p()
        {
            Assert.That(hud.HudCanvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(hud.Panel.anchorMin, Is.EqualTo(new Vector2(0.5f, 0.73f)));
            Assert.That(hud.Panel.anchorMax, Is.EqualTo(hud.Panel.anchorMin));
            Assert.That(hud.Panel.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(hud.Panel.sizeDelta.x / 1920f, Is.EqualTo(0.42f).Within(0.01f));
            Assert.That(hud.Panel.sizeDelta.y / 1080f, Is.EqualTo(0.08f).Within(0.01f));
            var scaler = hud.HudCanvas.GetComponent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
        }

        [Test]
        public void SpringSetsTargetLowAndEmptyStatesAndLocalizesImmediately()
        {
            Rebind();
            hud.gauge.SetSpring(0.5f); hud.Refresh(0.1f);
            Assert.That(hud.FillTarget, Is.EqualTo(0.5f));
            Assert.That(hud.FillImage.fillAmount, Is.GreaterThan(0.5f).And.LessThan(1f));
            hud.Refresh(1f); Assert.That(hud.FillImage.fillAmount, Is.EqualTo(0.5f).Within(0.001f));
            hud.gauge.SetSpring(0.2f); hud.Refresh(0f);
            Assert.That(hud.IsLow, Is.True);
            Assert.That(hud.FillImage.sprite.name, Is.EqualTo("FaithCoral"));
            foreach (var locale in new[] { Language.English, Language.Korean })
            {
                Localization.SetLanguage(locale, false); hud.Refresh(0f);
                Assert.That(Localization.Table(locale)["faith_label"], Is.EqualTo(locale == Language.English ? "Faith" : "믿음"));
                Assert.That(hud.LabelText.text, Is.EqualTo(Localization.Text("faith_label")));
                Assert.That(hud.PercentText.text, Is.EqualTo("20%"));
                Assert.That(Localization.Table(locale)["control_r"], Is.EqualTo("R"));
                Assert.That(Localization.Table(locale)["desktop_help"], Does.Not.Contain("Space"));
            }
            hud.gauge.SetSpring(0f); hud.Refresh(1f);
            Assert.That(hud.IsEmpty, Is.True); Assert.That(hud.IsLow, Is.False);
            Assert.That(hud.FillImage.fillAmount, Is.Zero);
        }

        [Test]
        public void HitShowsLostChunkThenFadesAndPauseStopsHiddenAnimations()
        {
            // Rebind the saved source through the same public configuration used by the builder.
            Rebind();
            hud.gauge.SetSpring(1f); hud.Refresh(1f);
            hud.gauge.Hit(0.35f); hud.Refresh(0.05f);
            Assert.That(hud.GhostImage.fillAmount, Is.GreaterThan(hud.FillImage.fillAmount));
            Assert.That(hud.GhostImage.color.a, Is.GreaterThan(0f));
            Assert.That(hud.Panel.localScale.y, Is.LessThan(1f));
            hud.Refresh(1f); Assert.That(hud.GhostImage.color.a, Is.Zero);
            hud.gauge.Paused = true; hud.Refresh(0f);
            Assert.That(hud.IsVisible, Is.False);
            Vector3 hiddenScale = hud.Panel.localScale;
            hud.Refresh(100f); Assert.That(hud.Panel.localScale, Is.EqualTo(hiddenScale));
            hud.gauge.SetSpring(0.5f); hud.gauge.Paused = false; hud.Refresh(0f);
            Assert.That(hud.IsVisible, Is.True);
            Assert.That(hud.FillImage.fillAmount, Is.EqualTo(0.5f));
        }

        [Test]
        public void VrCanvasFollowsLazilyAtTwoMetresAndNeverEntersNearComfortZone()
        {
            hud.SetPresentationMode(false, true);
            Assert.That(hud.HudCanvas.renderMode, Is.EqualTo(RenderMode.WorldSpace));
            Vector3 offset = hud.HudCanvas.transform.position - hud.head.position;
            Assert.That(offset.magnitude, Is.EqualTo(2.2f).Within(0.001f));
            Assert.That(Vector3.Angle(hud.head.forward, offset), Is.EqualTo(11f).Within(0.01f));
            Vector3 before = hud.HudCanvas.transform.position;
            hud.head.rotation *= Quaternion.Euler(0, 35, 0);
            hud.Refresh(0.02f);
            Assert.That(Vector3.Distance(before, hud.HudCanvas.transform.position), Is.InRange(0.001f, 0.3f));
            hud.head.position = hud.HudCanvas.transform.position - hud.head.forward * 0.1f;
            hud.Refresh(0.001f);
            Assert.That(Vector3.Distance(hud.head.position, hud.HudCanvas.transform.position), Is.GreaterThanOrEqualTo(1.4999f));
        }

        [Test]
        public void SnapshotPreparationUsesCaptureCameraAndPreservesFaithValue()
        {
            hud.gauge.SetSpring(0.5f);
            hud.PrepareForCapture(hud.head.GetComponent<Camera>());
            Assert.That(hud.HudCanvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera));
            Assert.That(hud.HudCanvas.worldCamera, Is.SameAs(hud.head.GetComponent<Camera>()));
            Assert.That(hud.FillImage.fillAmount, Is.EqualTo(0.5f));
            Assert.That(hud.PercentText.text, Is.EqualTo("50%"));
        }

        [TestCase(1920, 1080, true, 60f)]
        [TestCase(1280, 720, true, 60f)]
        [TestCase(1920, 1200, true, 60f)]
        [TestCase(1280, 800, true, 60f)]
        [TestCase(1920, 1080, false, 60f)]
        [TestCase(1280, 720, false, 60f)]
        [TestCase(1920, 1200, false, 60f)]
        [TestCase(1280, 800, false, 60f)]
        [TestCase(1920, 1080, false, 90f)]
        [TestCase(1280, 720, false, 90f)]
        [TestCase(1920, 1200, false, 90f)]
        [TestCase(1280, 800, false, 90f)]
        public void S2HintsRemainReadableAndClearOfFaithAndSubtitles(int width, int height, bool desktopMode, float fov)
        {
            var camera = hud.head.GetComponent<Camera>();
            var target = new RenderTexture(width, height, 24);
            var oldTarget = camera.targetTexture;
            try
            {
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, desktopMode);
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                camera.fieldOfView = fov;
                hud.head.SetPositionAndRotation(new Vector3(0f, 1.7f, 0f), Quaternion.identity);
                hud.gauge.Paused = false;
                hud.SetPresentationMode(desktopMode, true);
                if (desktopMode)
                {
                    // Camera.Render uses the same screen-space geometry as the desktop overlay.
                    hud.PrepareForCapture(camera);
                }
                else hud.Refresh(0f);
                Canvas.ForceUpdateCanvases();
                Rect gauge = ScreenRect(camera, hud.Panel, width, height);
                if (desktopMode)
                {
                    Assert.That(gauge.center.x / width, Is.EqualTo(0.5f).Within(0.001f));
                    Assert.That(gauge.center.y / height, Is.EqualTo(0.73f).Within(0.001f));
                    float expectedScale = Mathf.Sqrt(width / 1920f * (height / 1080f));
                    Assert.That(gauge.width, Is.EqualTo(806f * expectedScale).Within(1f),
                        "The target texture must exercise the requested desktop resolution/scaler.");
                }
                else Assert.That(hud.HudCanvas.renderMode, Is.EqualTo(RenderMode.WorldSpace));

                var story = StoryDirector.EnsureInstance();
                story.LoadScene("S2", hud.head);
                var subtitles = Object.FindAnyObjectByType<Subtitle>();
                subtitles.Configure(hud.head);
                foreach (var locale in new[] { Language.English, Language.Korean })
                {
                    Localization.SetLanguage(locale, false);
                    story.Barks.State.Clear();
                    story.Bark("S2_10"); story.Barks.RefreshPresentation();
                    // Every real S2 hint includes T4 (the snapshot failure), the longest T5
                    // translation plus desktop keys, and the other long warning translations.
                    foreach (var hint in story.Database.Hints.Values.OrderByDescending(h => h.Text.Length + h.Desktop.Length))
                    {
                        story.Hints.State.Clear();
                        story.Hints.Show(hint.Id);
                        foreach (var pose in new[] { Quaternion.identity, Quaternion.Euler(15f, 35f, 8f) })
                        {
                            hud.head.rotation = pose;
                            if (!desktopMode) hud.Refresh(0.02f); // Retain real lazy-follow lag.
                            subtitles.Follow(1f);
                            story.Barks.RefreshPresentation();
                            Canvas.ForceUpdateCanvases();
                            story.Hints.RefreshPresentation();
                            Canvas.ForceUpdateCanvases();
                            var hintCanvas = story.Hints.GetComponentsInChildren<Canvas>().Single(c => c.name == "Hint Card");
                            Rect hintRect = ScreenRect(camera, (RectTransform)hintCanvas.transform, width, height);
                            Rect gaugeRect = ScreenRect(camera, hud.Panel, width, height);
                            string context = $"{locale}/{hint.Id}/{width}x{height}/{desktopMode}/{fov}/{pose}";
                            Assert.That(hintRect.Overlaps(gaugeRect), Is.False, context + ": hint/gauge");
                            Assert.That(hintRect.xMin, Is.GreaterThanOrEqualTo(0f), context);
                            Assert.That(hintRect.xMax, Is.LessThanOrEqualTo(width), context);
                            Assert.That(hintRect.yMin, Is.GreaterThanOrEqualTo(0f), context);
                            Assert.That(hintRect.yMax, Is.LessThanOrEqualTo(height), context);
                            foreach (var subtitle in new[] {
                                story.Barks.GetComponentInChildren<Canvas>(), subtitles.GetComponentInChildren<Canvas>() })
                            {
                                Rect subtitleRect = ScreenRect(camera, (RectTransform)subtitle.transform, width, height);
                                Assert.That(hintRect.Overlaps(subtitleRect), Is.False, context + ": hint/" + subtitle.name);
                                Assert.That(gaugeRect.Overlaps(subtitleRect), Is.False, context + ": gauge/" + subtitle.name);
                            }
                            foreach (var text in hintCanvas.GetComponentsInChildren<Text>())
                            {
                                Assert.That(text.resizeTextForBestFit, Is.False, context);
                                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height),
                                    context + ": truncated " + text.name);
                                Rect textRect = ScreenRect(camera, text.rectTransform, width, height);
                                Assert.That(textRect.xMin, Is.GreaterThanOrEqualTo(hintRect.xMin - 0.1f), context);
                                Assert.That(textRect.xMax, Is.LessThanOrEqualTo(hintRect.xMax + 0.1f), context);
                                Assert.That(textRect.yMin, Is.GreaterThanOrEqualTo(hintRect.yMin - 0.1f), context);
                                Assert.That(textRect.yMax, Is.LessThanOrEqualTo(hintRect.yMax + 0.1f), context);
                            }
                            Assert.That(hintCanvas.GetComponentsInChildren<Text>().Single(t => t.name == "Hint").text,
                                Is.EqualTo(hint.Text), context + ": full translation");
                        }
                    }
                }
            }
            finally
            {
                camera.targetTexture = oldTarget;
                Object.DestroyImmediate(target);
            }
        }

        private static Rect ScreenRect(Camera camera, RectTransform rect, int width, int height)
        {
            Rect viewport = SceneSnapshot.StoryViewportRect(camera, rect);
            return Rect.MinMaxRect(viewport.xMin * width, viewport.yMin * height,
                viewport.xMax * width, viewport.yMax * height);
        }

        private void Rebind()
        {
            Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/Faith" + name + ".png");
            hud.Configure(hud.gauge, hud.head, hud.director, Load("Pill"), Load("Warm"), Load("Coral"), Load("Flame"), Load("Glow"));
        }
    }
}
