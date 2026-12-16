using System;
using System.Linq;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EyesOnTheLight.EditorTools
{
    /// <summary>Preserves hand-authored S2 content. Run once before tests/builds; safe to repeat.</summary>
    public static class Migration08a
    {
        private const string ScenePath = "Assets/_Project/Scenes/S2_WalkOnWater.unity";
        private const string EnvironmentPath = "Assets/_Project/Prefabs/S2/S2_Environment.prefab";

        [MenuItem("Eyes on the Light/Migrations/08a Dodgeable Hazards")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before migration 08a.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) throw new InvalidOperationException("Missing saved S2 scene.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(EnvironmentPath) == null) throw new InvalidOperationException("Missing S2 environment prefab.");
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (!opened && scene.isDirty) throw new InvalidOperationException("Save hand edits in S2 before migration 08a.");
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var arms = all.Select(t => t.GetComponent<ArmSwingLocomotion>()).Where(a => a != null).ToArray();
                if (arms.Length != 1) throw new InvalidOperationException("Expected exactly one S2 ArmSwingLocomotion.");
                var decoration = all.Where(t => t.name == "Walking Scene Decoration").ToArray();
                if (decoration.Length != 1) throw new InvalidOperationException("Missing unique Walking Scene Decoration.");
                var planks = decoration[0].GetComponentsInChildren<Transform>(true).Where(t => t.name == "Decor Plank").ToArray();
                if (planks.Length > 1) throw new InvalidOperationException("Ambiguous S2 decorative planks.");
                // Validate every asset and shader before changing scene objects.
                var defaults = DefaultStageFactory.Create();
                try
                {
                    foreach (var section in defaults)
                    {
                        var saved = AssetDatabase.LoadAssetAtPath<StageSection>("Assets/_Project/Generated/Stages/" + section.sectionName + ".asset");
                        if (saved == null || saved.pattern == null) throw new InvalidOperationException("Missing stage: " + section.sectionName);
                        // Replacing the schedule also replaces its serialized audio references.
                        // Resolve all existing catalog clips before mutating any saved assets.
                        foreach (var entry in section.pattern.entries)
                        {
                            string id = GameAudio.WarningId(entry.type);
                            entry.parameters.telegraphSound = GameAudio.Clip(id);
                            if (entry.parameters.telegraphSound == null)
                                throw new InvalidOperationException("Missing warning clip: " + id);
                        }
                    }
                    Shader shader = Shader.Find(GroundHazardMarker.ShaderName);
                    if (shader == null) throw new InvalidOperationException("Missing ground marker shader.");
                    var graphics = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
                    var included = graphics.FindProperty("m_AlwaysIncludedShaders");
                    if (included == null || !included.isArray) throw new InvalidOperationException("Missing always-included shader list.");
                    bool exists = false;
                    for (int i = 0; i < included.arraySize; i++) exists |= included.GetArrayElementAtIndex(i).objectReferenceValue == shader;
                    if (!exists) included.GetArrayElementAtIndex(included.arraySize++).objectReferenceValue = shader;
                    graphics.ApplyModifiedPropertiesWithoutUndo();
                    foreach (var section in defaults)
                    {
                        var saved = AssetDatabase.LoadAssetAtPath<StageSection>("Assets/_Project/Generated/Stages/" + section.sectionName + ".asset");
                        saved.duration = section.duration; saved.startProgress = section.startProgress; saved.endProgress = section.endProgress;
                        saved.pattern.entries = section.pattern.entries;
                        EditorUtility.SetDirty(saved); EditorUtility.SetDirty(saved.pattern);
                    }
                    arms[0].walkScale = ArmSwingModel.DefaultWalkScale; arms[0].smoothing = 12f;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(arms[0]);
                    EditorUtility.SetDirty(arms[0]);
                    RemovePrefabPlank();
                    // Also remove a scene-only copy/override if one exists after prefab propagation.
                    foreach (Transform plank in planks)
                        if (plank != null) UnityEngine.Object.DestroyImmediate(plank.gameObject);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save S2 migration.");
                    AssetDatabase.SaveAssets();
                }
                finally
                {
                    foreach (var section in defaults)
                    { UnityEngine.Object.DestroyImmediate(section.pattern); UnityEngine.Object.DestroyImmediate(section); }
                }
                Debug.Log("MIGRATION_08a_COMPLETE");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static void RemovePrefabPlank()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(EnvironmentPath);
            try
            {
                var decoration = root.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == "Walking Scene Decoration").ToArray();
                if (decoration.Length != 1) throw new InvalidOperationException("Missing unique decoration in the S2 environment prefab.");
                var planks = decoration[0].GetComponentsInChildren<Transform>(true).Where(t => t.name == "Decor Plank").ToArray();
                if (planks.Length > 1) throw new InvalidOperationException("Ambiguous planks in the S2 environment prefab.");
                if (planks.Length == 0) return; // Already migrated.
                UnityEngine.Object.DestroyImmediate(planks[0].gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, EnvironmentPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Could not save the S2 environment prefab.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
