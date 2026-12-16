using EyesOnTheLight.Boat;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EyesOnTheLight.Tests
{
    public sealed class RhythmRingHudTests
    {
        [TestCase(Language.English)]
        [TestCase(Language.Korean)]
        public void EveryFeedbackLabelMeetsSnapshotReadabilityAndFitsItsRect(Language language)
        {
            Language previous = Localization.Current;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boat = new GameObject("Rhythm text test boat");
            SceneManager.MoveGameObjectToScene(boat, scene);
            try
            {
                Localization.SetLanguage(language, false);
                var progress = boat.AddComponent<BoatProgress>();
                var rowing = boat.AddComponent<SwingRowing>(); rowing.progress = progress;
                var camera = new GameObject("Head", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(boat.transform, false);
                camera.transform.localPosition = Vector3.up * 1.6f;
                camera.fieldOfView = 60f; camera.aspect = 1280f / 720f;
                var hud = boat.AddComponent<RhythmRingHud>(); hud.Configure(rowing, camera.transform);

                void CheckFeedback()
                {
                    // Check the full popup, its fade, and its resting scale with the same
                    // verifier used by scene snapshots.
                    foreach (float dt in new[] { 0f, 0.35f, 0.35f })
                    {
                        hud.Refresh(dt);
                        Canvas.ForceUpdateCanvases();
                        Assert.That(hud.IsVisible, Is.True);
                        Assert.That(hud.JudgmentText.text, Is.Not.Empty);
                        SceneSnapshot.VerifyStoryText(camera, "Rhythm feedback " + language);
                        foreach (Text text in hud.HudCanvas.GetComponentsInChildren<Text>())
                            Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1f), text.name);
                    }
                }

                rowing.Rhythm.Tick(RhythmRowingModel.LeadSeconds);
                Assert.That(rowing.Rhythm.Stroke().Grade, Is.EqualTo(RowingGrade.Perfect));
                hud.Refresh(0f);
                Assert.That(hud.JudgmentText.color, Is.EqualTo(new Color(0.15f, 0.7f, 1f, 1f)));
                var outline = hud.JudgmentText.GetComponent<Outline>();
                Assert.That(outline, Is.Not.Null);
                Assert.That(outline.effectColor.maxColorComponent, Is.LessThan(0.1f));
                Assert.That(outline.effectColor.a, Is.EqualTo(1f));
                CheckFeedback();
                rowing.Rhythm.Tick(1.15d);
                Assert.That(rowing.Rhythm.Stroke().Grade, Is.EqualTo(RowingGrade.Good));
                hud.Refresh(0f);
                Assert.That(hud.JudgmentText.color, Is.EqualTo(new Color(1f, 0.9f, 0.05f, 1f)));
                CheckFeedback();
                Assert.That(rowing.Rhythm.Stroke().Grade, Is.EqualTo(RowingGrade.OffBeat));
                hud.Refresh(0f);
                Assert.That(hud.JudgmentText.text, Is.Empty);
                Assert.That(hud.JudgmentText.color.a, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(boat);
                if (SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
                Localization.SetLanguage(previous, false);
            }
        }

        [Test]
        public void HudUsesSharedFontConcentricRingsLocalizedFeedbackAndMissionGating()
        {
            var boat = new GameObject("Rhythm HUD test boat");
            Language language = Localization.Current;
            try
            {
                var progress = boat.AddComponent<BoatProgress>();
                var rowing = boat.AddComponent<SwingRowing>(); rowing.progress = progress;
                var camera = new GameObject("Head", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(boat.transform, false); camera.transform.localPosition = Vector3.up * 1.6f;
                var host = new GameObject("HUD"); host.transform.SetParent(boat.transform, false);
                var hud = host.AddComponent<RhythmRingHud>(); hud.Configure(rowing, camera.transform);
                int children = hud.GetComponentsInChildren<Graphic>(true).Length;
                hud.Configure(rowing, camera.transform);
                Assert.That(hud.GetComponentsInChildren<Graphic>(true).Length, Is.EqualTo(children));
                Assert.That(hud.IsVisible, Is.True);
                Assert.That(hud.HudCanvas.worldCamera, Is.SameAs(camera));
                Assert.That(hud.HudCanvas.GetComponent<RectTransform>().rect.width * hud.HudCanvas.transform.localScale.x,
                    Is.EqualTo(0.5f).Within(1e-4));
                Assert.That(hud.TargetRing.anchoredPosition, Is.EqualTo(hud.OuterRing.anchoredPosition));
                Assert.That(hud.TargetRing.sizeDelta, Is.EqualTo(hud.OuterRing.sizeDelta));
                foreach (Graphic graphic in hud.GetComponentsInChildren<Graphic>(true)) Assert.That(graphic.raycastTarget, Is.False);
                foreach (Text text in hud.GetComponentsInChildren<Text>(true)) Assert.That(text.font, Is.SameAs(UiFont.Default));
                Assert.That(hud.GetComponentsInChildren<Text>(true), Has.Length.EqualTo(1), "Only judgment text remains in the HUD");
                Localization.SetLanguage(Language.English, false);
                rowing.Rhythm.Tick(0.6d); hud.Refresh(0f);
                Assert.That(hud.OuterRing.localScale.x, Is.EqualTo(3f).Within(1e-3));
                rowing.Rhythm.Tick(0.9d); rowing.Rhythm.Stroke(); hud.Refresh(0f);
                Assert.That(hud.OuterRing.localScale.x, Is.EqualTo(1f).Within(1e-3));
                Assert.That(hud.JudgmentText.text, Is.EqualTo("Perfect!"));
                Localization.SetLanguage(Language.Korean, false); hud.Refresh(0f);
                Assert.That(hud.JudgmentText.text, Is.EqualTo(Localization.Text("rhythm_perfect")));
                hud.Refresh(0.7f); Assert.That(hud.JudgmentText.color.a, Is.Zero);
                rowing.Rhythm.Stroke(); hud.Refresh(0f);
                Assert.That(hud.JudgmentText.text, Is.Empty, "Off-beat strokes have no popup in either language");
                progress.Model.Paused = true; hud.Refresh(0f); Assert.That(hud.IsVisible, Is.False);
                progress.Model.Paused = false; hud.Refresh(0f); Assert.That(hud.IsVisible, Is.True);
                progress.Model.BeginCoast(); hud.Refresh(0f); Assert.That(hud.IsVisible, Is.False);
                progress.Init(); progress.Model.CompleteRoute(); hud.Refresh(0f); Assert.That(hud.IsVisible, Is.False);
            }
            finally { Object.DestroyImmediate(boat); Localization.SetLanguage(language, false); }
        }

        [Test]
        public void SavedS1HasPersistentHollowRingSpritesInEditMode()
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
                EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[1], OpenSceneMode.Single);
                var hud = Object.FindAnyObjectByType<RhythmRingHud>(FindObjectsInactive.Include);
                Assert.That(hud, Is.Not.Null);
                Assert.That(hud.GetComponentsInChildren<Text>(true), Has.Length.EqualTo(1));
                foreach (RectTransform ring in new[] { hud.TargetRing, hud.OuterRing })
                {
                    Sprite sprite = ring.GetComponent<UnityEngine.UI.Image>().sprite;
                    Assert.That(sprite, Is.Not.Null, ring.name);
                    Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo("Assets/_Project/Art/UI/RhythmRing.png"));
                    Texture2D texture = sprite.texture;
                    Assert.That(texture.GetPixel(texture.width / 2, texture.height / 2).a, Is.LessThan(0.01f));
                    Assert.That(texture.GetPixel(122, texture.height / 2).a, Is.GreaterThan(0.5f));
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                    Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
                    Assert.That(importer.alphaIsTransparency, Is.True);
                    Assert.That(importer.mipmapEnabled, Is.False);
                }
            }
            finally
            {
                if (System.Array.TrueForAll(previous, scene => !string.IsNullOrEmpty(scene.path)) && previous.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }
    }
}
