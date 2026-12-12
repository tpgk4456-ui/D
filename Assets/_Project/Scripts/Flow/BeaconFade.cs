using System;
using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>Fades only the decorative beam/reflection on approach, without instancing materials.</summary>
    public sealed class BeaconFade : MonoBehaviour
    {
        public Renderer[] glowRenderers = Array.Empty<Renderer>();
        public float nearDistance = 3f;
        public float farDistance = 15f;
        public float nearAlpha = 0.3f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Camera cached;
        private Color[] colors;
        private MaterialPropertyBlock[] originals;
        private MaterialPropertyBlock block;

        private void LateUpdate()
        {
            if (cached == null || !cached.isActiveAndEnabled) cached = Camera.main;
            ApplyForCamera(cached);
        }

        // Public sampling paths are shared with EditMode tests and snapshot capture.
        public float AlphaAtDistance(float distance) => Mathf.SmoothStep(Mathf.Clamp01(nearAlpha), 1f,
            Mathf.InverseLerp(nearDistance, farDistance, distance));

        public void ApplyForCamera(Camera camera)
        {
            if (camera == null) return;
            Configure();
            Vector3 offset = camera.transform.position - transform.position;
            offset.y = 0f; // Crouching/sinking must not brighten the final approach.
            float alpha = AlphaAtDistance(offset.magnitude);
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                var renderer = glowRenderers[i];
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                Color color = colors[i];
                color.a *= alpha;
                block.SetColor(BaseColor, color);
                renderer.SetPropertyBlock(block);
            }
        }

        private void Configure()
        {
            if (block != null) return;
            block = new MaterialPropertyBlock();
            colors = new Color[glowRenderers.Length];
            originals = new MaterialPropertyBlock[glowRenderers.Length];
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                var renderer = glowRenderers[i];
                if (renderer == null) continue;
                colors[i] = renderer.sharedMaterial.GetColor(BaseColor);
                originals[i] = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(originals[i]);
            }
        }

        public void Restore()
        {
            if (block == null) return;
            for (int i = 0; i < glowRenderers.Length; i++)
                if (glowRenderers[i] != null) glowRenderers[i].SetPropertyBlock(originals[i]);
        }

        private void OnDisable() => Restore();
    }
}
