using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>Quick spray growth, falling fade, then a quiet interval. No material instances.</summary>
    public sealed class SplashBurst : MonoBehaviour
    {
        // Optional S1 speed gain. Other scenes retain their authored weather-only bursts.
        public Boat.BoatProgress progress;
        public float period = 3.2f;
        public float growDuration = 0.22f;
        public float fadeDuration = 0.9f;
        public float rise = 0.22f;
        public float drop = 0.12f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Vector3 restPosition, restScale;
        private Renderer[] renderers;
        private Color[] colors;
        private MaterialPropertyBlock[] originals;
        private MaterialPropertyBlock block;
        private float elapsed;
        private bool configured;

        private void Start() { Configure(); Sample(0f); }
        private void Update() => Step(Time.deltaTime);

        public void Configure()
        {
            if (configured) return;
            restPosition = transform.localPosition;
            restScale = transform.localScale;
            renderers = GetComponentsInChildren<Renderer>(true);
            colors = new Color[renderers.Length];
            originals = new MaterialPropertyBlock[renderers.Length];
            block = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                colors[i] = renderers[i].sharedMaterial.GetColor(BaseColor);
                originals[i] = new MaterialPropertyBlock();
                renderers[i].GetPropertyBlock(originals[i]);
            }
            elapsed = 0f;
            configured = true;
        }

        public void Step(float dt)
        {
            if (dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            Configure();
            if (progress == null || (!progress.Model.Paused && progress.Speed > 0f))
                elapsed = Mathf.Repeat(elapsed + dt, Mathf.Max(period, growDuration + fadeDuration + 0.1f));
            Sample(elapsed);
        }

        // Snapshot capture and EditMode tests use the same public sampling path.
        public void ShowPeak() { Configure(); elapsed = Mathf.Max(0.01f, growDuration); Sample(elapsed); }

        private void Sample(float time)
        {
            float grow = Mathf.Max(0.01f, growDuration);
            float fade = Mathf.Max(0.01f, fadeDuration);
            float size, height, opacity;
            if (time < grow)
            {
                float t = time / grow;
                size = Mathf.Lerp(0.4f, 1f, t);
                height = rise * t;
                opacity = t;
            }
            else if (time < grow + fade)
            {
                float t = (time - grow) / fade;
                size = Mathf.Lerp(1f, 0.35f, t);
                height = Mathf.Lerp(rise, -drop, t);
                opacity = (1f - t) * (1f - t);
            }
            else { size = 0.4f; height = 0f; opacity = 0f; }
            if (progress != null) opacity *= progress.Model.Paused ? 0f
                : Mathf.Clamp01(progress.Speed / Boat.BoatSpeedEffects.FullEffectSpeed);
            transform.localPosition = restPosition + Vector3.up * height;
            transform.localScale = restScale * size;
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].GetPropertyBlock(block);
                Color color = colors[i];
                color.a *= opacity;
                block.SetColor(BaseColor, color);
                renderers[i].SetPropertyBlock(block);
            }
        }

        public void Restore()
        {
            if (!configured) return;
            transform.localPosition = restPosition;
            transform.localScale = restScale;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].SetPropertyBlock(originals[i]);
            elapsed = 0f;
        }
        private void OnDisable() => Restore();
    }
}
