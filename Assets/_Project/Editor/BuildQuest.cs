using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyesOnTheLight.EditorTools
{
    public static class BuildQuest
    {
        [MenuItem("Eyes on the Light/6. Quest 앱 만들기 (APK)")]
        public static void Run() => Build(false, false);

        [MenuItem("Eyes on the Light/7. Quest에 설치하고 실행")]
        public static void RunOnDevice() => Build(true, true);

        // Batch entry point: builds the development APK without requiring a connected headset.
        public static void RunDevelopment() => Build(true, false);

        private static void Build(bool development, bool autoRun)
        {
            BuildTargetGroup previousGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            try
            {
                if (Application.dataPath.Any(c => c > 127))
                    throw new InvalidOperationException("프로젝트 경로에 한글이 있으면 Android 앱을 만들 수 없습니다. 영어로만 된 경로에서 프로젝트를 여세요: " + Application.dataPath);
                XRProjectSetup.Configure();
                // OpenXR's Quest validation reads the selected group; on Standalone it throws and counts as a build error.
                EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Android;
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Unity Hub에서 Android Build Support를 추가하세요.");

                string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0)
                    throw new InvalidOperationException("No enabled scenes. Enable the saved S0–S3 scenes in Build Settings.");
                if (scenes[0] != SceneBuilder.ScenePaths[0])
                    throw new InvalidOperationException("The Quest player must start at S0's title. Put the saved S0 scene first in Build Settings.");
                foreach (string scene in scenes)
                    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                        throw new InvalidOperationException("Enabled scene is missing: " + scene);

                // Build only saved scenes; never save the user's open work implicitly.
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty)
                        throw new InvalidOperationException("열린 장면을 먼저 저장하거나 변경을 취소한 뒤 다시 빌드하세요.");

                EditorUserBuildSettings.buildAppBundle = false;
                string output = Path.GetFullPath(Path.Combine(Application.dataPath,
                    development ? "../Builds/Quest_Dev/EyesOnTheLight.apk" : "../Builds/Quest/EyesOnTheLight.apk"));
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                BuildOptions options = development ? BuildOptions.Development : BuildOptions.None;
                if (autoRun) options |= BuildOptions.AutoRunPlayer;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = options,
                });
                if (report == null)
                    throw new InvalidOperationException(output + " (no build report)");
                if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0 || !File.Exists(output))
                    throw new InvalidOperationException(output + " " + report.summary.result
                        + " (errors: " + report.summary.totalErrors + ")");
                Debug.Log("QUEST_BUILD_COMPLETE " + output);
            }
            catch (Exception e)
            {
                throw new InvalidOperationException("QUEST_BUILD_FAILED " + e.Message, e);
            }
            finally { EditorUserBuildSettings.selectedBuildTargetGroup = previousGroup; }
        }
    }
}
