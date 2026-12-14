using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        public const float S0WaterHeight = 0f;
        public const string S0WaterMaterialPath = GeneratedFolder + "/S0 Idyllic Lake.mat";
        public const string IdyllicWaterPrefabPath = "Assets/Idyllic Fantasy Nature/Prefabs/Water.prefab";

        private static GameObject CreateS0Lake()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(IdyllicWaterPrefabPath);
            var lake = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            lake.transform.position = Vector3.up * S0WaterHeight;
            // The graph's vertex blocks have no input edges: its ripples are normals only.
            // Use the demo's smooth built-in Plane, extended beyond the 1200 m camera far plane.
            lake.transform.localScale = new Vector3(260f, 1f, 260f);
            GameObjectUtility.SetStaticEditorFlags(lake, 0);
            var renderer = lake.GetComponent<MeshRenderer>();
            var source = prefab.GetComponent<MeshRenderer>().sharedMaterial;
            var material = AssetDatabase.LoadAssetAtPath<Material>(S0WaterMaterialPath);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, S0WaterMaterialPath);
            }
            else material.CopyPropertiesFromMaterial(source);
            material.name = "S0 Idyllic Lake";
            // Ocean's cyan shallow/deep colours and both package normals are retained.
            // Match the demo's world-space ripple density on this larger plane.
            material.SetVector("_Refraction_Scale", new Vector4(260f, 145.6f, 0, 0));
            material.SetVector("_Foam_Scale", new Vector4(1857.143f, 2600f, 0, 0));
            material.SetFloat("_Water_Speed", 0.12f);
            material.SetFloat("_Normal_Strength", 0.14f);
            material.SetFloat("_Refraction_Strength", 0.035f);
            material.SetFloat("_Foam_Amount", 0.025f);
            material.SetFloat("_Depth_Distance", 0.7f);
            // Draw before the world-space title/UI; a horizon-sized transparent bounds centre
            // cannot reliably sort by distance against a nearby canvas.
            // URP's ShaderGraphLitGUI otherwise resets the explicit queue during validation.
            material.SetFloat("_QueueControl", 1f); // BaseShaderGUI.QueueControl.UserOverride
            material.SetFloat("_QueueOffset", -10f);
            material.renderQueue = (int)RenderQueue.Transparent - 10;
            EditorUtility.SetDirty(material);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return lake;
        }
    }
}
