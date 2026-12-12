using System;
using UnityEditor;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static class BuildAll
    {
        // Batch entry point. An import-only invocation is successful, but explicitly requests a rerun.
        // There is no static/session flag: a fresh process uses Sample.isImported as the source of truth.
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Leave Play mode before building scenes.");
            if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (XriSamples.ImportMissing()) return;
            XRProjectSetup.Configure();
            SceneBuilder.Build();
            Debug.Log("BUILD_ALL_COMPLETE: XR configured; S0_Lakeshore, S1_Boat, S2_WalkOnWater, S3_ReachJesus saved and enabled in Build Settings.");
        }
    }
}
