using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    // Windows build for testing on a PC without a headset (desktop mode starts automatically).
    public static class BuildWindowsDesktop
    {
        [MenuItem("Eyes on the Light/4. Build Windows (PC test)")]
        public static void Run() => Build(false);

        [MenuItem("Eyes on the Light/5. Build Windows Development")]
        public static void RunDevelopment() => Build(true);

        private static void Build(bool development)
        {
            XRProjectSetup.ConfigureDesktopPlayer();
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new System.InvalidOperationException("No enabled scenes. Enable the saved S0–S3 scenes in Build Settings.");
            if (scenes[0] != SceneBuilder.ScenePaths[0])
                throw new System.InvalidOperationException("The Windows player must start at S0's title. Enable the saved S0–S3 scenes in Build Settings.");
            string output = Path.GetFullPath(Path.Combine(Application.dataPath,
                development ? "../Builds/Windows_Dev/EyesOnTheLight.exe" : "../Builds/Windows/EyesOnTheLight.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0 || !File.Exists(output))
                throw new System.InvalidOperationException("WINDOWS_BUILD_FAILED " + output + " " + report.summary.result
                    + " (errors: " + report.summary.totalErrors + ")");
            Debug.Log("WINDOWS_BUILD_COMPLETE " + output);
        }
    }
}
