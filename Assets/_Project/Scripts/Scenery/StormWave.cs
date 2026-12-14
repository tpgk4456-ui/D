using UnityEngine;

namespace EyesOnTheLight.Scenery
{
    /// <summary>Visual-only sea attachment. Never moves the obstacle's judgment root.</summary>
    [ExecuteAlways]
    public sealed class StormWave : MonoBehaviour
    {
        public float length = 12f;
        private Renderer surface;
        private StormSea sea;
        private MaterialPropertyBlock properties;
        private static readonly int[] WaveIds =
        {
            Shader.PropertyToID("_StormSeaWave0"), Shader.PropertyToID("_StormSeaWave1"),
            Shader.PropertyToID("_StormSeaWave2"), Shader.PropertyToID("_StormSeaWave3"),
            Shader.PropertyToID("_StormSeaWave4")
        };
        public void ApplySurface()
        {
            if (surface == null) surface = GetComponent<Renderer>();
            if (surface == null) return;
            if (sea == null) sea = FindAnyObjectByType<StormSea>();
            properties ??= new MaterialPropertyBlock();
            Vector3 left = transform.TransformPoint(Vector3.left * length * 0.5f);
            Vector3 right = transform.TransformPoint(Vector3.right * length * 0.5f);
            float time = StormSea.CurrentTime;
            surface.GetPropertyBlock(properties);
            properties.SetVector("_SeaHeights", new Vector4(
                StormSea.SampleHeight(left, time) - transform.position.y,
                StormSea.SampleHeight(transform.position, time) - transform.position.y,
                StormSea.SampleHeight(right, time) - transform.position.y, sea != null ? sea.transform.position.y : 0f));
            if (sea != null)
            {
                for (int i = 0; i < StormSea.WaveCount; i++)
                    properties.SetVector(WaveIds[i], sea.GetWaveParameters(i));
                properties.SetFloat("_StormSeaIntensity", sea.intensity);
            }
            surface.SetPropertyBlock(properties);
        }
        private void OnEnable() => ApplySurface();
        private void LateUpdate() => ApplySurface();
    }
}
