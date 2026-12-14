using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace EyesOnTheLight.EditorTools
{
    public static class XRProjectSetup
    {
        private const string LoaderName = "UnityEngine.XR.OpenXR.OpenXRLoader";

        [MenuItem("Eyes on the Light/1. Configure XR")]
        public static void Configure()
        {
            EnsureRuntimeShaders();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            ConfigureTarget(BuildTargetGroup.Standalone);
            bool androidInstalled = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            if (!androidInstalled)
                Debug.LogWarning("Android build support is not installed. Saving XR Management and supported Player settings; OpenXR Android features may require installing the module and rerunning Configure XR.");
            ConfigureTarget(BuildTargetGroup.Android);
            AndroidSetting("minimum API 32", () => PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32);
            AndroidSetting("IL2CPP", () => PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP));
            AndroidSetting("ARM64", () => PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64);
            AssetDatabase.SaveAssets();
            Debug.Log("XR_PROJECT_SETUP_COMPLETE: Linear color, OpenXR Standalone/Android configuration saved where supported.");
        }

        // Called by scene generation AND direct player builds; never depend on editor Shader.Find
        // succeeding as evidence that a dynamically created material will survive player stripping.
        public static void EnsureRuntimeShaders()
        {
            string[] names =
            {
                "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Lit",
                "EyesOnTheLight/UnfoggedAdditive", "EyesOnTheLight/VertexColorSpray",
                "EyesOnTheLight/VertexColorLowPoly", "EyesOnTheLight/IdyllicGroundTriplanar",
                "EyesOnTheLight/StormSea", "EyesOnTheLight/StormWave"
            };
            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            SerializedProperty included = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in names)
            {
                Shader shader = Shader.Find(name);
                if (shader == null) throw new InvalidOperationException("Required build shader is missing: " + name);
                bool exists = false;
                for (int i = 0; i < included.arraySize; i++)
                    exists |= included.GetArrayElementAtIndex(i).objectReferenceValue == shader;
                if (exists) continue;
                int index = included.arraySize++;
                included.GetArrayElementAtIndex(index).objectReferenceValue = shader;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureDesktopPlayer()
        {
            EnsureRuntimeShaders();
            var perTarget = GeneralSettings();
            if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Standalone))
                perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Standalone);
            var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
            // Keep automatic OpenXR startup: the same Windows build is used for PC VR via Quest Link.
            // Without a headset, XR init fails gracefully and DesktopMode takes over.
            general.InitManagerOnStart = true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }

        private static XRGeneralSettingsPerBuildTarget GeneralSettings()
        {
            // GetOrCreate is internal in XR Management 4.7. Use its public settings key and creation APIs.
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget settings)
                || settings == null)
            {
                string guid = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget").FirstOrDefault();
                settings = guid == null ? null : AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings == null)
                {
                    SceneBuilder.EnsureFolder("Assets/XR/Settings");
                    settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(settings, "Assets/XR/Settings/XRGeneralSettingsPerBuildTarget.asset");
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, settings, true);
            }
            return settings;
        }

        private static void ConfigureTarget(BuildTargetGroup group)
        {
            // These settings assets can be created without switching the active build target.
            var perTarget = GeneralSettings();
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            var general = perTarget.SettingsForBuildTarget(group);
            var manager = perTarget.ManagerSettingsForBuildTarget(group);
            // PC has no headset by default: skip XR start-up there so desktop test mode runs without OpenXR errors.
            general.InitManagerOnStart = group != BuildTargetGroup.Standalone || EditorStartup.PcHeadsetEnabled;
            manager.automaticLoading = manager.automaticRunning = true;
            bool assigned = manager.activeLoaders.Any(l => l != null && l.GetType().FullName == LoaderName);
            if (!assigned)
            {
                try { assigned = XRPackageMetadataStore.AssignLoader(manager, LoaderName, group); }
                catch (Exception e) when (group == BuildTargetGroup.Android)
                { Debug.LogWarning("Android OpenXR loader assignment unavailable: " + e.Message); }
            }
            // Verify AssignLoader: its metadata ordering can omit unavailable build targets.
            assigned &= manager.activeLoaders.Any(l => l != null && l.GetType().FullName == LoaderName);
            if (!assigned && group == BuildTargetGroup.Standalone)
                throw new InvalidOperationException("Could not assign the Standalone OpenXR loader.");
            if (!assigned) Debug.LogWarning("Android OpenXR loader could not be assigned. Install Android build support and rerun Configure XR.");
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(perTarget);

            try
            {
                FeatureHelpers.RefreshFeatures(group);
                var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (openXR == null)
                {
                    if (group == BuildTargetGroup.Standalone) throw new InvalidOperationException("Standalone OpenXR settings are missing.");
                    Debug.LogWarning("Android OpenXR settings are unavailable without Android build support. Oculus Touch and Meta Quest Support must be enabled by rerunning Configure XR after module installation.");
                    return;
                }
                Enable(openXR.GetFeature<OculusTouchControllerProfile>(), "Oculus Touch Controller Profile", group, true);
                if (group == BuildTargetGroup.Android)
                {
                    // meta-openxr 2.6.1's Meta Quest feature set requires this OpenXR feature.
                    // Do not enable its AR/passthrough features for this fully virtual game.
                    Enable(FeatureHelpers.GetFeatureWithIdForBuildTarget(group, "com.unity.openxr.feature.metaquest"),
                        "Meta Quest Support", group, false);
                }
                EditorUtility.SetDirty(openXR);
            }
            catch (Exception e) when (group == BuildTargetGroup.Android)
            { Debug.LogWarning("Android OpenXR features could not be configured on this installation: " + e.Message + ". Install Android build support and rerun Configure XR."); }
        }

        private static void Enable(OpenXRFeature feature, string name, BuildTargetGroup group, bool required)
        {
            if (feature == null)
            {
                if (required) throw new InvalidOperationException(name + " is unavailable for " + group);
                Debug.LogWarning(name + " is unavailable for " + group + "; rerun Configure XR after installing Android support.");
                return;
            }
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        private static void AndroidSetting(string name, Action apply)
        {
            try { apply(); }
            catch (Exception e) { Debug.LogWarning("Android " + name + " could not be saved: " + e.Message); }
        }
    }
}
