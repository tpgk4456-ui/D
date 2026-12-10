using System;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    /// <summary>No sample assembly references: this must compile before either sample is imported.</summary>
    public static class XriSamples
    {
        public const string RerunMarker = "SAMPLES_IMPORTED_RERUN_REQUIRED";
        public const string SampleRoot = "Assets/Samples/XR Interaction Toolkit/3.6.0";

        private static Sample[] Required()
        {
            var samples = Sample.FindByPackage("com.unity.xr.interaction.toolkit", "").ToArray();
            int starter = Array.FindIndex(samples, s => s.displayName == "Starter Assets");
            int simulator = Array.FindIndex(samples, s => s.displayName == "XR Interaction Simulator");
            if (simulator < 0)
                simulator = Array.FindIndex(samples, s => s.displayName == "XR Device Simulator");
            if (starter < 0 || simulator < 0)
                throw new InvalidOperationException("XRI Starter Assets and an XR simulator sample must be available in the installed package.");
            return new[] { samples[starter], samples[simulator] };
        }

        /// <returns>True if imports were performed and the caller must stop until the next invocation.</returns>
        public static bool ImportMissing()
        {
            var missing = Required().Where(s => !s.isImported).ToArray();
            if (missing.Length == 0) return false;

            // Log BEFORE importing, since Refresh inside Sample.Import can schedule a domain reload.
            // Defer reloads until BOTH imports finish; never build scenes using not-yet-compiled samples.
            Debug.Log(RerunMarker + ": importing " + string.Join(", ", missing.Select(s => s.displayName))
                + ". Run EyesOnTheLight.EditorTools.BuildAll.Run again in a second Unity batch process.");
            EditorApplication.LockReloadAssemblies();
            try
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var sample in missing)
                    {
                        if (!sample.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports))
                            throw new InvalidOperationException("Sample import failed: " + sample.displayName);
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
                AssetDatabase.SaveAssets();
                Debug.Log(RerunMarker + ": sample files imported. No scenes built in this invocation; rerun the same command.");
            }
            finally { EditorApplication.UnlockReloadAssemblies(); }
            return true;
        }

        public static void RequireImported()
        {
            if (Required().Any(s => !s.isImported))
                throw new InvalidOperationException("Run BuildAll.Run to import samples, then rerun it after compilation. " + RerunMarker);
        }

        public static GameObject FindPrefab(string name, string sampleName = null)
        {
            string root = sampleName == null ? SampleRoot : SampleRoot + "/" + sampleName;
            if (!AssetDatabase.IsValidFolder(root))
                throw new InvalidOperationException("Missing sample folder: " + root + ". Run BuildAll.Run twice before tests.");
            var matches = AssetDatabase.FindAssets("t:Prefab", new[] { root })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => System.IO.Path.GetFileNameWithoutExtension(p) == name)
                .OrderBy(p => p, StringComparer.Ordinal).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected one " + name + " prefab under " + root + "; found " + matches.Length);
            return AssetDatabase.LoadAssetAtPath<GameObject>(matches[0]);
        }

        public static GameObject SimulatorPrefab()
        {
            var simulator = Required()[1];
            return FindPrefab(simulator.displayName, simulator.displayName);
        }
    }
}
