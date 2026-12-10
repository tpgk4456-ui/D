using UnityEngine;
using UnityEngine.Rendering;

namespace EyesOnTheLight.Flow
{
    /// <summary>Shaders retained by XRProjectSetup. Missing optional visuals never stop gameplay.</summary>
    public static class RuntimeMaterials
    {
        public static Material Unlit(string name)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("Runtime Unlit unavailable; skipping visual: " + name);
                return null;
            }
            return new Material(shader) { name = name };
        }

        public static Material Lit(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = shader != null ? new Material(shader) { name = name } : Unlit(name);
            if (material != null) material.SetColor("_BaseColor", color);
            return material;
        }

        public static Material Fade(string name, int renderQueue)
        {
            Material material = Unlit(name);
            if (material == null) return null;
            material.renderQueue = renderQueue;
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            return material;
        }
    }
}
