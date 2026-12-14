using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.EditorTools
{
    public static class HandOwnedSceneAudit
    {
        public static void Run()
        {
            var report = new List<string>();
            var errors = new List<string>();
            foreach (string path in SceneBuilder.ScenePaths)
            {
                var scene = EditorSceneManager.OpenScene(path);
                int scripts = 0, missing = 0, transient = 0, materials = 0;
                foreach (var t in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                {
                    scripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    foreach (var renderer in t.GetComponents<Renderer>())
                        foreach (var material in renderer.sharedMaterials)
                            if (material == null) { materials++; errors.Add(path + ": null material " + t.name); }
                    foreach (var component in t.GetComponents<Component>().Where(c => c != null))
                    {
                        var serialized = new SerializedObject(component);
                        var property = serialized.GetIterator();
                        while (property.Next(true))
                        {
                            if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                            Object value = property.objectReferenceValue;
                            if (value == null && property.objectReferenceEntityIdValue != EntityId.None)
                            { missing++; errors.Add(path + ": missing " + t.name + "/" + property.propertyPath); }
                            if (value != null && (value is Material || value is Mesh || value is Texture || value is ScriptableObject)
                                && !EditorUtility.IsPersistent(value))
                            { transient++; errors.Add(path + ": transient " + t.name + "/" + property.propertyPath + " -> " + value.name); }
                        }
                    }
                }
                report.Add($"{path}: missingScripts={scripts} missingReferences={missing} nullMaterials={materials} transientAssets={transient}");
                if (scripts + missing + materials + transient > 0) errors.Add(path + ": audit failed");
            }
            report.AddRange(errors);
            File.WriteAllLines(".orchestra/06n-fresh-audit.log", report);
            foreach (var line in report) Debug.Log(line);
            if (errors.Count > 0) throw new InvalidOperationException("Hand-owned scene audit failed; see .orchestra/06n-fresh-audit.log");
        }
    }
}
