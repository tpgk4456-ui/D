using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using EyesOnTheLight.Story;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class PlayerBuildRegressionTests
    {
        [Test]
        public void EveryRuntimeShaderLookupIsRetainedInThePlayer()
        {
            var included = new HashSet<string>(StringComparer.Ordinal);
            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SerializedProperty shaders = settings.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < shaders.arraySize; i++)
                if (shaders.GetArrayElementAtIndex(i).objectReferenceValue is Shader shader) included.Add(shader.name);

            // A material only counts if reachable by an enabled scene or a Resources directory.
            string[] roots = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)
                .Concat(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)
                    && p.Contains("/Resources/") && !AssetDatabase.IsValidFolder(p))).ToArray();
            foreach (string path in AssetDatabase.GetDependencies(roots, true).Where(p =>
                p.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)))
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset is Material material && material.shader != null) included.Add(material.shader.name);

            var calls = new Regex(@"\bShader\s*\.\s*Find\s*\(");
            var literal = new Regex("\\bShader\\s*\\.\\s*Find\\s*\\(\\s*\"([^\"]+)\"\\s*\\)");
            int count = 0;
            foreach (string path in Directory.GetFiles(Path.Combine(Application.dataPath, "_Project/Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(path);
                MatchCollection names = literal.Matches(source);
                Assert.That(names.Count, Is.EqualTo(calls.Matches(source).Count), "Non-literal Shader.Find needs an explicit retention test: " + path);
                foreach (Match name in names)
                {
                    count++;
                    Assert.That(included, Does.Contain(name.Groups[1].Value), path + ": runtime shader would be stripped");
                }
            }
            Assert.That(count, Is.GreaterThan(0), "Source scanner must find the runtime lookups");
        }

        [Test]
        public void ShaderRetentionSetupIsIdempotentAndPreservesExistingEntries()
        {
            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            int before = settings.FindProperty("m_AlwaysIncludedShaders").arraySize;
            XRProjectSetup.EnsureRuntimeShaders();
            settings.Update();
            int once = settings.FindProperty("m_AlwaysIncludedShaders").arraySize;
            XRProjectSetup.EnsureRuntimeShaders();
            settings.Update();
            Assert.That(settings.FindProperty("m_AlwaysIncludedShaders").arraySize, Is.EqualTo(once));
            Assert.That(once, Is.GreaterThanOrEqualTo(before));
        }

        [Test]
        public void HandleSceneLoadedStillSetsUpDesktopAndTitleWhenFadeThrows()
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            bool forced = DesktopMode.ForceDesktopForTests, active = DesktopMode.IsActive;
            try
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                DesktopMode.ForceDesktopForTests = true;
                var origin = new GameObject("XR Origin", typeof(XROrigin)).GetComponent<XROrigin>();
                var offset = new GameObject("Camera Offset");
                offset.transform.SetParent(origin.transform, false);
                var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(offset.transform, false);
                camera.tag = "MainCamera";
                origin.Camera = camera;
                origin.CameraFloorOffsetObject = offset;
                var title = new GameObject("Title").AddComponent<TitleMenu>();
                title.Configure(null, camera.transform);
                title.MenuCanvas.gameObject.SetActive(false);
                var flow = new GameObject("Failing Fade Flow").AddComponent<FailingFadeSceneFlow>();
                LogAssert.Expect(LogType.Warning, "Scene setup continued after fade failed: simulated missing player fade");
                typeof(SceneFlow).GetMethod("HandleSceneLoaded", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(flow, new object[] { scene, LoadSceneMode.Single });
                Assert.That(flow.FadeAttempted, Is.True);
                Assert.That(DesktopMode.IsActive, Is.True);
                Assert.That(origin.GetComponent<DesktopRig>(), Is.Not.Null);
                Assert.That(title.IsShowing, Is.True);
                Assert.That(title.MenuCanvas.GetComponent<CanvasGroup>().alpha, Is.Zero, "Title starts its normal fade-in");
            }
            finally
            {
                DesktopMode.ForceDesktopForTests = forced;
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, active);
                Restore(previous);
            }
        }

        [Test]
        public void DesktopCameraClearsFallbackTrackingOffsetAndPreservesAuthoredOriginYaw()
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var origin = new GameObject("XR Origin", typeof(XROrigin)).GetComponent<XROrigin>();
                origin.transform.SetPositionAndRotation(new Vector3(4, 2, -3), Quaternion.Euler(0, 20, 0));
                var offset = new GameObject("Camera Offset");
                offset.transform.SetParent(origin.transform, false);
                offset.transform.localPosition = Vector3.up * 1.7f;
                var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(offset.transform, false);
                camera.transform.localRotation = Quaternion.Euler(14, 65, 3);
                origin.CameraFloorOffsetObject = offset;
                origin.Camera = camera;
                var rig = origin.gameObject.AddComponent<DesktopRig>();
                typeof(DesktopRig).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rig, null);
                Assert.That(offset.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(origin.enabled, Is.False);
                Assert.That(origin.transform.InverseTransformPoint(camera.transform.position).y, Is.EqualTo(1.7f).Within(0.001f));
                Assert.That(Vector3.Angle(camera.transform.forward, origin.transform.forward), Is.LessThan(0.001f));
                // Model a simulator's remaining sceneLoaded callback restoring its world-space
                // offset after DesktopRig.Awake. Start must reclaim it even while the title is idle.
                offset.transform.position = Vector3.zero;
                typeof(DesktopRig).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rig, null);
                Assert.That(offset.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(origin.transform.InverseTransformPoint(camera.transform.position).y, Is.EqualTo(1.7f).Within(0.001f));
            }
            finally { Restore(previous); }
        }

        [TestCase(35f, 100f)]
        [TestCase(-35f, -100f)]
        public void DesktopDialogueStaysInViewImmediatelyAfterMouseLook(float pitch, float yaw)
        {
            bool active = DesktopMode.IsActive;
            var root = new GameObject("Dialogue viewport regression");
            try
            {
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, true);
                var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.fieldOfView = 60f;
                camera.aspect = 16f / 9f;
                var dialogue = root.AddComponent<DialogueBox>();
                dialogue.Configure(DialogueDatabase.Load("S0"), camera.transform);
                dialogue.PlaySequence(new[] { "S0_01" });
                dialogue.RefreshPresentation();
                camera.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
                dialogue.RefreshPresentation();
                Canvas.ForceUpdateCanvases();
                var panel = root.GetComponentsInChildren<Canvas>().Single(c => c.name == "Dialogue");
                Rect rect = SceneSnapshot.StoryViewportRect(camera, (RectTransform)panel.transform);
                Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(1f));
                Assert.That(rect.yMin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(rect.yMax, Is.LessThanOrEqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(root);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, active);
            }
        }

        [Test]
        public void SmokeArgumentsHaveBoundedInvariantTimeouts()
        {
            Assert.That(PlayerSmokeRun.TryReadOptions(new[] { "game.exe", "-smoketest" }, out bool smoke, out float seconds), Is.True);
            Assert.That(smoke, Is.True);
            Assert.That(seconds, Is.EqualTo(20f));
            Assert.That(PlayerSmokeRun.TryReadOptions(new[] { "-desktop", "-autoquit", "2.5" }, out smoke, out seconds), Is.True);
            Assert.That(smoke, Is.False);
            Assert.That(seconds, Is.EqualTo(2.5f));
            Assert.That(PlayerSmokeRun.TryReadOptions(Array.Empty<string>(), out _, out _), Is.False);
            foreach (string invalid in new[] { "NaN", "Infinity", "-1", "0", "3601", "oops", "2,5" })
                Assert.That(PlayerSmokeRun.TryReadOptions(new[] { "-autoquit", invalid }, out _, out _), Is.False, invalid);
            Assert.That(PlayerSmokeRun.TryReadOptions(new[] { "-autoquit" }, out _, out _), Is.False);
        }

        private static void Restore(SceneSetup[] scenes)
        {
            if (scenes.Length > 0 && scenes.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(scenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }

    public sealed class FailingFadeSceneFlow : SceneFlow
    {
        public bool FadeAttempted { get; private set; }
        protected override void AttachFade(Camera camera)
        {
            FadeAttempted = true;
            throw new InvalidOperationException("simulated missing player fade");
        }
    }
}
