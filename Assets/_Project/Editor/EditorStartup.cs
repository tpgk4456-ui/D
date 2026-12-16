using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    // Editor conveniences for PC testing: Play always starts at the title scene, the title scene is
    // opened once per session, play mode reloads scripts cleanly, and XR start-up on PC is opt-in.
    [InitializeOnLoad]
    public static class EditorStartup
    {
        public const string TitleScene = "Assets/_Project/Scenes/S0_Lakeshore.unity";
        private const string PcHeadsetKey = "EyesOnTheLight.PcHeadset";
        private const string OpenedKey = "EyesOnTheLight.OpenedTitle";
        private const string PcHeadsetMenu = "Eyes on the Light/PC에서 VR 헤드셋 사용 (Quest Link)";

        public static bool PcHeadsetEnabled => EditorPrefs.GetBool(PcHeadsetKey, false);

        static EditorStartup()
        {
            if (Application.isBatchMode) return; // keep batch builds and test runs untouched
            EditorApplication.delayCall += Setup;
        }

        private static void Setup()
        {
            var title = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScene);
            if (title != null) EditorSceneManager.playModeStartScene = title;

            // The URP template turns off domain/scene reload; static game state must reset between plays.
            EditorSettings.enterPlayModeOptionsEnabled = false;

            var openXR = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
            if (openXR != null && openXR.renderMode != UnityEngine.XR.OpenXR.OpenXRSettings.RenderMode.MultiPass)
            {
                // Repair the open Editor's cached setting: PC instanced uGUI misses the right eye.
                openXR.renderMode = UnityEngine.XR.OpenXR.OpenXRSettings.RenderMode.MultiPass;
                EditorUtility.SetDirty(openXR);
                AssetDatabase.SaveAssets();
            }
            ApplyPcHeadsetSetting();

            if (title != null && !SessionState.GetBool(OpenedKey, false) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool(OpenedKey, true);
                var active = EditorSceneManager.GetActiveScene();
                bool placeholder = string.IsNullOrEmpty(active.path) || active.path == "Assets/Scenes/SampleScene.unity";
                if (placeholder && !active.isDirty) EditorSceneManager.OpenScene(TitleScene);
            }
        }

        private static void ApplyPcHeadsetSetting()
        {
            var perTarget = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (perTarget == null || perTarget.InitManagerOnStart == PcHeadsetEnabled) return;
            perTarget.InitManagerOnStart = PcHeadsetEnabled;
            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }

        [MenuItem(PcHeadsetMenu)]
        private static void TogglePcHeadset()
        {
            EditorPrefs.SetBool(PcHeadsetKey, !PcHeadsetEnabled);
            ApplyPcHeadsetSetting();
            Debug.Log(PcHeadsetEnabled
                ? "PC에서 XR(헤드셋) 시작을 켰어요. 헤드셋이 없으면 OpenXR 오류가 뜰 수 있어요."
                : "PC에서 XR 시작을 껐어요. Play하면 데스크톱 테스트 모드로 실행돼요.");
        }

        [MenuItem(PcHeadsetMenu, true)]
        private static bool TogglePcHeadsetValidate()
        {
            Menu.SetChecked(PcHeadsetMenu, PcHeadsetEnabled);
            return true;
        }

        [MenuItem("Eyes on the Light/0. 타이틀 씬 열기 (S0)", priority = -10)]
        private static void OpenTitle()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(TitleScene);
        }
    }
}
