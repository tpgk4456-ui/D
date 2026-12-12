using System.Linq;
using System.Reflection;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class TitleStyleTests
    {
        private SceneSetup[] previousScenes;
        private Language previousLanguage;

        [SetUp]
        public void RememberContext()
        {
            previousScenes = EditorSceneManager.GetSceneManagerSetup();
            previousLanguage = Localization.Current;
        }

        [TearDown]
        public void RestoreContext()
        {
            Localization.SetLanguage(previousLanguage, false);
            if (previousScenes.Length > 0 && previousScenes.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static TitleMenu OpenSavedTitle()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
            return SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<TitleMenu>(true)).Single();
        }

        [Test]
        public void SavedS0UsesRoundedTranslucentTitleAndPillsAndReconfigureAddsNothing()
        {
            var title = OpenSavedTitle();
            AssertRoundedStyle(title);
            AssertDecorations(title);
            int graphics = title.MenuCanvas.GetComponentsInChildren<Graphic>(true).Length;
            int canvases = title.GetComponentsInChildren<Canvas>(true).Length;
            // Configure must keep the references and artwork restored from the saved scene.
            for (int i = 0; i < 2; i++) title.Configure(null, Camera.main.transform);
            Assert.That(title.MenuCanvas.GetComponentsInChildren<Graphic>(true).Length, Is.EqualTo(graphics));
            Assert.That(title.GetComponentsInChildren<Canvas>(true).Length, Is.EqualTo(canvases));
            AssertRoundedStyle(title);
            AssertDecorations(title);
        }

        [Test]
        public void RuntimeConfigureUsesTheSamePersistentArtworkAndRoundedStyle()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Title style camera", typeof(Camera)).GetComponent<Camera>();
            var title = new GameObject("Title").AddComponent<TitleMenu>();
            title.Configure(null, camera.transform);
            AssertRoundedStyle(title);
            AssertDecorations(title);
        }

        private static void AssertRoundedStyle(TitleMenu title)
        {
            Assert.That(title.MenuCanvas.GetComponentsInChildren<WarmPanel>(true), Is.Empty,
                "Story panels retain WarmPanel; the title has its own style");
            var panel = title.MenuCanvas.transform.Find("Ivory Panel").GetComponent<RoundedPanel>();
            Assert.That(panel.rectTransform.sizeDelta, Is.EqualTo(new Vector2(1700, 1020)));
            Assert.That(panel.CornerRadius, Is.EqualTo(48f));
            Assert.That(panel.BorderWidth, Is.Zero);
            Assert.That(panel.color, Is.EqualTo(IdyllicTitleStyle.Ivory));
            Assert.That(panel.color.a, Is.InRange(0.78f, 0.85f));
            var border = title.MenuCanvas.transform.Find("Leaf Border").GetComponent<RoundedPanel>();
            Assert.That(border.BorderWidth, Is.EqualTo(6f), "The border must be hollow to preserve panel transparency");
            Assert.That(border.color, Is.EqualTo(IdyllicTitleStyle.Border));
            var highlight = title.MenuCanvas.transform.Find("Inner Highlight").GetComponent<RoundedPanel>();
            Assert.That(highlight.BorderWidth, Is.EqualTo(2f));
            Assert.That(highlight.color.a, Is.LessThan(0.5f));
            foreach (var button in new[] { title.EnglishButton, title.KoreanButton, title.StartButton })
            {
                var pill = button.GetComponent<RoundedPanel>();
                Assert.That(pill, Is.Not.Null, button.name);
                Assert.That(button.targetGraphic, Is.SameAs(pill));
                Assert.That(pill.raycastTarget, Is.True, "Keep VR ray and mouse button hit targets");
                Assert.That(pill.CornerRadius, Is.EqualTo(pill.rectTransform.rect.height * 0.5f));
                Assert.That(pill.color, Is.EqualTo(Color.white), "ColorBlock tints must not be multiplied by another fill");
                var ring = button.transform.Find("Pill Border").GetComponent<RoundedPanel>();
                Assert.That(ring.BorderWidth, Is.EqualTo(3f));
                Assert.That(ring.raycastTarget, Is.False);
            }
            Assert.That(title.MenuCanvas.transform.Find("Title").GetComponent<Text>().color, Is.EqualTo(IdyllicTitleStyle.Forest));
            Assert.That(title.MenuCanvas.transform.Find("Title").GetComponent<Shadow>(), Is.Not.Null);
            var startShadow = title.StartButton.GetComponents<Shadow>().Single(s => !(s is Outline));
            var languageShadow = title.EnglishButton.GetComponents<Shadow>().Single(s => !(s is Outline));
            Assert.That(startShadow.effectDistance.sqrMagnitude, Is.GreaterThan(languageShadow.effectDistance.sqrMagnitude));
        }

        [TestCase(Language.English)]
        [TestCase(Language.Korean)]
        public void SavedTitleKeepsLanguageMarkerAndEveryLabelHasAccessibleContrast(Language language)
        {
            var title = OpenSavedTitle();
            Localization.SetLanguage(language, false);
            title.RefreshPresentation();
            Canvas.ForceUpdateCanvases();
            var selected = language == Language.English ? title.EnglishButton : title.KoreanButton;
            var unselected = language == Language.English ? title.KoreanButton : title.EnglishButton;
            Assert.That(selected.colors.normalColor, Is.Not.EqualTo(unselected.colors.normalColor));
            Assert.That(selected.GetComponentInChildren<Text>().color, Is.Not.EqualTo(unselected.GetComponentInChildren<Text>().color));
            Assert.That(selected.GetComponent<Outline>().enabled, Is.True);
            Assert.That(unselected.GetComponent<Outline>().enabled, Is.False);
            Assert.That(title.StartButton.GetComponent<Outline>().enabled, Is.False);
            Assert.That(title.StartButton.colors.normalColor, Is.EqualTo(IdyllicTitleStyle.SunGold));
            foreach (var button in new[] { selected, unselected, title.StartButton })
            {
                var colors = button.colors;
                Assert.That(colors.highlightedColor, Is.Not.EqualTo(colors.normalColor));
                Assert.That(colors.pressedColor, Is.Not.EqualTo(colors.normalColor));
                Assert.That(colors.selectedColor, Is.Not.EqualTo(colors.normalColor));
                Assert.That(colors.highlightedColor, Is.Not.EqualTo(colors.pressedColor));
                // A hover/focus tint alone cannot impersonate the chosen language.
                if (button == unselected)
                    foreach (Color tint in new[] { colors.highlightedColor, colors.selectedColor, colors.pressedColor })
                        Assert.That(tint, Is.Not.EqualTo(selected.colors.normalColor));
                var label = button.GetComponentInChildren<Text>();
                foreach (Color fill in new[] { colors.normalColor, colors.highlightedColor, colors.selectedColor,
                    colors.pressedColor, colors.disabledColor })
                    foreach (Color world in new[] { Color.black, Color.white })
                    {
                        Color background = Over(fill * button.targetGraphic.color, Over(IdyllicTitleStyle.Ivory, world));
                        Assert.That(Contrast(label.color, background), Is.GreaterThanOrEqualTo(4.5f),
                            language + "/" + button.name + "/" + fill);
                    }
            }
            foreach (var text in title.MenuCanvas.GetComponentsInChildren<Text>(true).Where(t => t.GetComponentInParent<Button>() == null))
                foreach (Color world in new[] { Color.black, Color.white })
                    Assert.That(Contrast(text.color, Over(IdyllicTitleStyle.Ivory, world)), Is.GreaterThanOrEqualTo(4.5f), text.name);
            AssertDecorations(title); // Includes the full Korean text rects even when English is active.
        }

        private static void AssertDecorations(TitleMenu title)
        {
            Canvas.ForceUpdateCanvases();
            Transform canvas = title.MenuCanvas.transform;
            var images = title.MenuCanvas.GetComponentsInChildren<RawImage>(true);
            Assert.That(images.Length, Is.EqualTo(14));
            Assert.That(images.Count(i => i.name.StartsWith("Top Left")), Is.EqualTo(4));
            Assert.That(images.Count(i => i.name.StartsWith("Bottom Right")), Is.EqualTo(4));
            Assert.That(images.Count(i => i.name.Contains("Title Sprig")), Is.EqualTo(6));
            var expectedTextures = new[] { "Leaf_01.png", "Leaf_02.png", "Leaf_03.png", "Blossom.png" }
                .Select(name => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Idyllic Fantasy Nature/Textures/FX/" + name)).ToArray();
            Assert.That(expectedTextures.All(t => t != null), Is.True);
            Assert.That(images.Select(i => i.texture).Distinct(), Is.EquivalentTo(expectedTextures));
            var obstacles = title.MenuCanvas.GetComponentsInChildren<Text>(true).Select(t => t.rectTransform)
                .Concat(title.MenuCanvas.GetComponentsInChildren<Button>(true).Select(b => (RectTransform)b.transform)).ToArray();
            Rect panel = ((RectTransform)canvas).rect;
            foreach (var image in images)
            {
                Assert.That(image.raycastTarget, Is.False, image.name);
                Assert.That(AssetDatabase.Contains(image.texture), Is.True, "Texture must survive scene serialization: " + image.name);
                Rect bounds = CanvasBounds(image.rectTransform, canvas);
                Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(panel.xMin), image.name);
                Assert.That(bounds.xMax, Is.LessThanOrEqualTo(panel.xMax), image.name);
                Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(panel.yMin), image.name);
                Assert.That(bounds.yMax, Is.LessThanOrEqualTo(panel.yMax), image.name);
                foreach (var obstacle in obstacles)
                    Assert.That(bounds.Overlaps(CanvasBounds(obstacle, canvas)), Is.False, image.name + " covers " + obstacle.name);
            }
        }

        private static Rect CanvasBounds(RectTransform rect, Transform canvas)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var points = corners.Select(canvas.InverseTransformPoint).ToArray();
            return Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
        }

        private static Color Over(Color foreground, Color background) => new Color(
            foreground.r * foreground.a + background.r * (1f - foreground.a),
            foreground.g * foreground.a + background.g * (1f - foreground.a),
            foreground.b * foreground.a + background.b * (1f - foreground.a), 1f);

        private static float Contrast(Color a, Color b)
        {
            float first = Luminance(a), second = Luminance(b);
            return (Mathf.Max(first, second) + 0.05f) / (Mathf.Min(first, second) + 0.05f);
        }

        private static float Luminance(Color color) => 0.2126f * Linear(color.r) + 0.7152f * Linear(color.g) + 0.0722f * Linear(color.b);
        private static float Linear(float value) => value <= 0.04045f ? value / 12.92f : Mathf.Pow((value + 0.055f) / 1.055f, 2.4f);

        [TestCase(1700f, 1020f, 48f, 0f, 12)]
        [TestCase(1700f, 1020f, 48f, 6f, 12)]
        [TestCase(540f, 176f, 88f, 0f, 12)]
        [TestCase(540f, 176f, 88f, 3f, 12)]
        [TestCase(176f, 176f, 999f, 6f, 16)]
        [TestCase(540f, 176f, 0f, 3f, 2)]
        [TestCase(540f, 176f, 88f, 999f, 12)]
        public void RoundedMeshHasExpectedAreaAndNoDegenerateTriangles(float width, float height, float radius, float border, int segments)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = RoundedPanel.Create(null, "Geometry test", Vector2.zero, new Vector2(width, height), Color.white, radius, border);
            panel.CornerSegments = segments;
            var mesh = new Mesh();
            try
            {
                using (var helper = new VertexHelper())
                {
                    typeof(RoundedPanel).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                        .Invoke(panel, new object[] { helper });
                    helper.FillMesh(mesh);
                }
                Vector3[] vertices = mesh.vertices;
                int[] triangles = mesh.triangles;
                Assert.That(triangles.Length, Is.GreaterThan(0));
                float area = 0f;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                    float signedArea = Vector3.Cross(b - a, c - a).z * 0.5f;
                    Assert.That(signedArea, Is.GreaterThan(0f), "Consistent winding and non-degenerate faces");
                    area += signedArea;
                }
                float clampedRadius = Mathf.Min(radius, Mathf.Min(width, height) * 0.5f);
                float expectedArea = RoundedArea(width, height, clampedRadius);
                if (border > 0f && border < Mathf.Min(width, height) * 0.5f)
                    expectedArea -= RoundedArea(width - 2f * border, height - 2f * border, Mathf.Max(0f, clampedRadius - border));
                Assert.That(area, Is.EqualTo(expectedArea).Within(expectedArea * 0.004f), "A border ring must leave the centre empty");
                Assert.That(vertices.All(v => Mathf.Abs(v.x) <= width * 0.5f + 0.01f && Mathf.Abs(v.y) <= height * 0.5f + 0.01f), Is.True);
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        private static float RoundedArea(float width, float height, float radius) => width * height - (4f - Mathf.PI) * radius * radius;
    }
}
