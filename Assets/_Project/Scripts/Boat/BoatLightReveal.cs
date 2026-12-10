using UnityEngine;

namespace EyesOnTheLight.Boat
{
    /// <summary>S1-only fade. S2's distance-based BeaconFade and its authored materials stay independent.</summary>
    public sealed class BoatLightReveal : MonoBehaviour
    {
        public Renderer[] glow = System.Array.Empty<Renderer>();
        public Renderer[] figure = System.Array.Empty<Renderer>();
        public Light pointLight;
        public float Brightness { get; private set; }
        public float FigureOpacity { get; private set; }
        private MaterialPropertyBlock block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public void Apply(float brightness, float figureOpacity)
        {
            Brightness = Mathf.Clamp01(brightness);
            FigureOpacity = Mathf.Clamp01(figureOpacity);
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var renderer in glow)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColor, new Color(1.8f, 1.8f, 1.8f, Brightness * 0.7f));
                renderer.SetPropertyBlock(block);
            }
            foreach (var renderer in figure)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColor, new Color(1.4f, 1.4f, 1.4f, FigureOpacity));
                renderer.SetPropertyBlock(block);
            }
            if (pointLight != null) { pointLight.color = Color.white; pointLight.intensity = 6f * Brightness; }
        }
    }
}
