using System;
using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace EyesOnTheLight.EditorTools
{
    /// <summary>Targeted, repeatable changes to the saved S1 assets. Never invokes SceneBuilder.</summary>
    public static class Migration08b
    {
        private const string S1 = "Assets/_Project/Scenes/S1_Boat.unity";
        private const string Prefabs = "Assets/_Project/Prefabs/S1/";

        [MenuItem("Tools/Eyes on the Light/Migrations/08b Boat and S1")]
        public static void Run()
        {
            // Never silently save or discard someone's open, unsaved scene edits.
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scene edits before running Migration08b.");
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditPrefab("Disciple_Rower_1", root => ConfigureRower(Require<DiscipleRower>(root)));
                EditPrefab("Disciple_Rower_2", root => ConfigureRower(Require<DiscipleRower>(root)));
                EditPrefab("JesusAndLight", ConfigureLight);
                var scene = EditorSceneManager.OpenScene(S1, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var rowers = roots.SelectMany(r => r.GetComponentsInChildren<DiscipleRower>(true)).ToArray();
                if (rowers.Length != 2) throw new InvalidOperationException("S1 requires exactly two disciples.");
                foreach (var rower in rowers)
                {
                    if (rower.rowing == null) throw new InvalidOperationException("Missing saved disciple rowing source.");
                    ConfigureRower(rower); PrefabUtility.RecordPrefabInstancePropertyModifications(rower);
                }
                var storm = roots.SelectMany(r => r.GetComponentsInChildren<StormEvents>(true)).Single();
                if (storm.LightTarget == null) throw new InvalidOperationException("Missing saved S1 light target.");
                ConfigureLight(storm.LightTarget.gameObject);
                var hud = roots.SelectMany(r => r.GetComponentsInChildren<RhythmRingHud>(true)).Single();
                hud.EnsureJudgmentOutline();
                var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single(c => c.CompareTag("MainCamera"));
                // Existing 1200 m camera and 100 m rays are already sufficient; preserve larger hand edits.
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, LightRevealModel.StartDistance + 40f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
                var rays = roots.SelectMany(r => r.GetComponentsInChildren<XRRayInteractor>(true)).ToArray();
                if (rays.Length < 2) throw new InvalidOperationException("Missing S1 controller rays.");
                foreach (var ray in rays)
                {
                    ray.maxRaycastDistance = Mathf.Max(ray.maxRaycastDistance, 100f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ray);
                }
                var mask = roots.SelectMany(r => r.GetComponentsInChildren<HullWaterMask>(true)).Single();
                if (mask.boat == null || mask.water.Length == 0 || mask.water.Any(r => r == null))
                    throw new InvalidOperationException("Missing saved hull water mask references.");
                mask.Apply();
                // Figure and pillar use existing unfogged shaders, so the authored storm fog is preserved.
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save S1.");
                AssetDatabase.SaveAssets();
                Debug.Log("MIGRATION_08b_COMPLETE");
            }
            finally
            {
                if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static void EditPrefab(string name, Action<GameObject> edit)
        {
            string path = Prefabs + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                throw new InvalidOperationException("Missing prefab: " + path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) throw new InvalidOperationException("Could not save prefab: " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static T Require<T>(GameObject root) where T : Component
        {
            var components = root.GetComponentsInChildren<T>(true);
            if (components.Length != 1) throw new InvalidOperationException(root.name + " requires one " + typeof(T).Name);
            return components[0];
        }

        private static void ConfigureRower(DiscipleRower rower)
        {
            var body = rower.transform.Find("Body");
            var arms = rower.transform.Find("Arms");
            if (body == null || arms == null || body == arms)
                throw new InvalidOperationException("Expected separate Body and Arms/oar assemblies: " + rower.name);
            var filter = body.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || arms.GetComponent<MeshFilter>()?.sharedMesh == null)
                throw new InvalidOperationException("Missing disciple body or held-oar mesh.");
            Bounds bounds = filter.sharedMesh.bounds;
            rower.torso = body; rower.leftArm = arms; rower.rightArm = null; rower.amplitude = 30f;
            rower.hipPivot = body.localPosition + body.localRotation * new Vector3(bounds.center.x, bounds.min.y + 0.65f, bounds.center.z);
            EditorUtility.SetDirty(rower);
        }

        private static void ConfigureLight(GameObject root)
        {
            var visual = Require<BoatLightReveal>(root);
            var collider = root.GetComponent<SphereCollider>();
            var interactable = root.GetComponent<XRSimpleInteractable>();
            if (collider == null || interactable == null || visual.figure.Length == 0 || visual.figure.Any(r => r == null))
                throw new InvalidOperationException("Missing S1 reveal figure, collider or interactable.");
            // Keep roughly the former angular selection size at 60 m (3.5 / 28 * 60).
            collider.radius = Mathf.Max(collider.radius, 7.5f);
            var figure = visual.figure[0].transform;
            while (figure.parent != root.transform && figure.parent != null) figure = figure.parent;
            if (figure.parent != root.transform) throw new InvalidOperationException("Figure must be below S1 light root.");
            figure.localScale = Vector3.one * 1.6f;
            var column = root.transform.Find("Cream Light Column");
            if (column == null)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Cream Light Column"; column = quad.transform; column.SetParent(root.transform, false);
                UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.AddComponent<Billboard>().yAxisOnly = true;
            }
            var renderer = column.GetComponent<MeshRenderer>();
            if (renderer == null) throw new InvalidOperationException("S1 column is missing its renderer.");
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Generated/Jesus Cream Light Column.mat");
            if (material == null || material.shader == null || material.shader.name != "EyesOnTheLight/UnfoggedAdditive")
                throw new InvalidOperationException("Missing unfogged light column material.");
            column.localPosition = new Vector3(0f, 7.3f, 0.5f);
            column.localScale = new Vector3(1.5f, 18f, 1f);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            visual.glow = visual.glow.Where(r => r != null && r != renderer).Concat(new[] { renderer }).ToArray();
            visual.Apply(0f, 0f);
            EditorUtility.SetDirty(visual); EditorUtility.SetDirty(collider); EditorUtility.SetDirty(figure);
            PrefabUtility.RecordPrefabInstancePropertyModifications(visual);
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            PrefabUtility.RecordPrefabInstancePropertyModifications(figure);
            PrefabUtility.RecordPrefabInstancePropertyModifications(column);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
    }
}
