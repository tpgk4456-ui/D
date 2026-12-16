using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace EyesOnTheLight.Tests
{
    public sealed class QuestSetupTests
    {
        [SetUp]
        public void RequireAndroidBuildSupport()
        {
            if (TestContext.CurrentContext.Test.MethodName == nameof(StandaloneUsesMultiPass)) return;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                Assert.Ignore("Unity Hub에서 Android Build Support를 추가한 뒤 Configure XR을 실행하세요.");
        }

        [Test]
        public void StandaloneUsesMultiPass()
        {
            Assert.That(SavedOpenXRSettings(BuildTargetGroup.Standalone).renderMode, Is.EqualTo(OpenXRSettings.RenderMode.MultiPass));
        }

        [Test]
        public void AndroidStartsWithOpenXR()
        {
            Assert.That(EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                out XRGeneralSettingsPerBuildTarget perTarget), Is.True);
            Assert.That(perTarget, Is.Not.Null);
            var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            Assert.That(general, Is.Not.Null);
            Assert.That(general.InitManagerOnStart, Is.True);
            Assert.That(general.Manager, Is.Not.Null);
            Assert.That(general.Manager.automaticLoading, Is.True);
            Assert.That(general.Manager.automaticRunning, Is.True);
            Assert.That(general.Manager.activeLoaders.Any(loader => loader is OpenXRLoader), Is.True,
                "The saved Android loader list must contain OpenXR.");
        }

        [TestCase(BuildTargetGroup.Android)]
        [TestCase(BuildTargetGroup.Standalone)]
        public void QuestControllerProfilesAreEnabled(BuildTargetGroup group)
        {
            var settings = SavedOpenXRSettings(group);
            AssertEnabled(settings.GetFeature<OculusTouchControllerProfile>());
            AssertEnabled(settings.GetFeature<MetaQuestTouchPlusControllerProfile>());
        }

        [Test]
        public void AndroidHasMetaQuestSupportAndSinglePassRendering()
        {
            var settings = SavedOpenXRSettings(BuildTargetGroup.Android);
            AssertEnabled(settings.GetFeature<MetaQuestFeature>());
            Assert.That(settings.renderMode, Is.EqualTo(OpenXRSettings.RenderMode.SinglePassInstanced));
        }

        [Test]
        public void AndroidPlayerUsesQuestSettings()
        {
            Assert.That(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android), Is.False);
            Assert.That(PlayerSettings.GetGraphicsAPIs(BuildTarget.Android), Is.EqualTo(new[] { GraphicsDeviceType.Vulkan }));
            Assert.That(PlayerSettings.Android.textureCompressionFormats, Is.EqualTo(new[] { TextureCompressionFormat.ASTC }));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), Is.EqualTo("com.eyesonthelight.vr"));
            Assert.That((int)PlayerSettings.Android.minSdkVersion, Is.GreaterThanOrEqualTo(32));
        }

        [Test]
        public void MobilePipelineSupportsLakeDepthAndColour()
        {
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.That(mobile, Is.Not.Null);
            Assert.That(mobile.supportsCameraDepthTexture, Is.True);
            Assert.That(mobile.supportsCameraOpaqueTexture, Is.True);
            Assert.That(mobile.msaaSampleCount, Is.EqualTo(4));
            Assert.That(mobile.renderScale, Is.EqualTo(1f).Within(0.0001f));
        }

        private static void AssertEnabled(OpenXRFeature feature)
        {
            Assert.That(feature, Is.Not.Null, "A required OpenXR feature is missing from the saved settings.");
            Assert.That(feature.enabled, Is.True, feature.GetType().Name);
        }

        private static OpenXRSettings SavedOpenXRSettings(BuildTargetGroup group)
        {
            // OpenXR's GetSettingsForBuildTargetGroup can create and save a missing settings asset.
            // Read the serialized platform map instead so this test cannot repair its own failure.
            Assert.That(EditorBuildSettings.TryGetConfigObject(Constants.k_SettingsKey,
                out ScriptableObject packageSettings), Is.True);
            Assert.That(packageSettings, Is.Not.Null);
            var serialized = new SerializedObject(packageSettings);
            var keys = serialized.FindProperty("Keys");
            var values = serialized.FindProperty("Values");
            Assert.That(keys, Is.Not.Null);
            Assert.That(values, Is.Not.Null);
            Assert.That(values.arraySize, Is.EqualTo(keys.arraySize));
            for (int i = 0; i < keys.arraySize; i++)
            {
                if (keys.GetArrayElementAtIndex(i).intValue != (int)group) continue;
                var settings = values.GetArrayElementAtIndex(i).objectReferenceValue as OpenXRSettings;
                Assert.That(settings, Is.Not.Null, group + " OpenXR settings are missing.");
                return settings;
            }
            Assert.Fail(group + " is missing from the saved OpenXR platform map. Run Configure XR first.");
            return null;
        }
    }
}
