using UnityEngine;

namespace EyesOnTheLight.Scenery
{
    /// <summary>Owns the sea spectrum. HLSL receives these exact packed parameters, never a second preset.</summary>
    [ExecuteAlways]
    public sealed class StormSea : MonoBehaviour
    {
        public const int WaveCount = 5;
        public const float Gravity = 9.81f;
        // The 10.6 m hull (plus horizontal Gerstner travel) fits wholly inside this core.
        // 20% leaves up to 0.44 m of rolling swell; the distant storm is unchanged.
        public const float CalmAmplitude = 0.20f;
        public const float CalmInnerRadius = 6f, CalmOuterRadius = 20f;
        public Renderer surface;
        public Transform calmCenter;
        // S2 keeps a level walking rig. The retained, baked water mesh is for queries,
        // not a solid floor: its old crests otherwise depenetrate/block the capsule.
        public CharacterController walkingController;
        public MeshCollider[] samplingColliders = System.Array.Empty<MeshCollider>();
        [Min(0f)] public float calmRadius = CalmInnerRadius;
        [Min(0f)] public float calmOuterRadius = CalmOuterRadius;
        [Range(0f, 1.2f)] public float intensity = 1f;
        // x/y = direction, z = dimensionless steepness (k * amplitude), w = wavelength in metres.
        // Total steepness is 0.50 (0.60 at maximum intensity), below the overturning limit.
        [SerializeField] private Vector4[] waves =
        {
            new Vector4(1f, 0.25f, 0.14f, 52f),
            new Vector4(0.65f, 1f, 0.12f, 31f),
            new Vector4(-0.8f, 0.6f, 0.10f, 18f),
            new Vector4(0.3f, -1f, 0.08f, 10f),
            new Vector4(-1f, -0.4f, 0.06f, 6f)
        };
        private static StormSea active;
        private static readonly int[] WaveIds =
        {
            Shader.PropertyToID("_StormSeaWave0"), Shader.PropertyToID("_StormSeaWave1"),
            Shader.PropertyToID("_StormSeaWave2"), Shader.PropertyToID("_StormSeaWave3"),
            Shader.PropertyToID("_StormSeaWave4")
        };
        // -1 selects Unity's _Time.y; nonnegative values allow deterministic captures/tests.
        public static float TimeOverride { get; set; } = -1f;
        public static float CurrentTime => TimeOverride >= 0f ? TimeOverride : Time.time;
        public static bool IsActive => active != null && active.isActiveAndEnabled;

        public Vector4 GetWaveParameters(int index)
        {
            Vector4 wave = waves[index];
            Vector2 direction = new Vector2(wave.x, wave.y).normalized;
            if (direction.sqrMagnitude < 0.5f) direction = Vector2.right;
            return new Vector4(direction.x, direction.y, Mathf.Clamp(wave.z, 0f, 0.18f), Mathf.Clamp(wave.w, 6f, 60f));
        }

        public void ApplySettings()
        {
            active = this;
            SetWalkingWaterCollision(true);
            if (surface == null) surface = GetComponent<Renderer>();
            Material material = surface != null ? surface.sharedMaterial : null;
            if (material != null)
            {
                for (int i = 0; i < WaveCount; i++) material.SetVector(WaveIds[i], GetWaveParameters(i));
                material.SetFloat("_StormSeaIntensity", intensity);
            }
            Vector3 center = calmCenter != null ? calmCenter.position : Vector3.zero;
            Shader.SetGlobalVector("_StormSeaCalm", new Vector4(center.x, center.z, calmCenter != null ? calmRadius : 0f, CalmAmplitude));
            Shader.SetGlobalFloat("_StormSeaCalmOuterRadius", calmOuterRadius);
            Shader.SetGlobalFloat("_StormSeaTime", TimeOverride);
        }

        private void OnEnable() => ApplySettings();
        private void LateUpdate() => ApplySettings();
        private void OnDisable()
        {
            SetWalkingWaterCollision(false);
            if (active != this) return;
            active = null;
            Shader.SetGlobalVector("_StormSeaCalm", Vector4.zero);
            Shader.SetGlobalFloat("_StormSeaCalmOuterRadius", 0f);
            Shader.SetGlobalFloat("_StormSeaTime", -1f);
        }

        private void SetWalkingWaterCollision(bool ignore)
        {
            if (walkingController == null) return;
            foreach (var collider in samplingColliders)
                if (collider != null && Physics.GetIgnoreCollision(walkingController, collider) != ignore)
                    Physics.IgnoreCollision(walkingController, collider, ignore);
            // ApplySettings also runs in LateUpdate: route gates temporarily disable/re-enable
            // the controller, which can recreate its physics shape and clear pair exclusions.
        }

        // Smoothstep and its spatial derivative; mirrored in StormSeaWaves.hlsl.
        private void Attenuation(Vector2 point, out float scale, out Vector2 gradient)
        {
            scale = intensity;
            gradient = Vector2.zero;
            if (calmCenter == null || calmRadius <= 0f) return;
            Vector3 center = calmCenter.position;
            Vector2 delta = point - new Vector2(center.x, center.z);
            float distance = delta.magnitude;
            float falloff = Mathf.Max(0.001f, calmOuterRadius - calmRadius);
            float t = Mathf.Clamp01((distance - calmRadius) / falloff);
            scale *= Mathf.Lerp(CalmAmplitude, 1f, t * t * (3f - 2f * t));
            if (distance > 0.0001f)
                gradient = delta / distance * (intensity * (1f - CalmAmplitude) * 6f * t * (1f - t) / falloff);
        }

        /// <summary>Forward parametric surface, including horizontal Gerstner displacement and analytic tangents.</summary>
        public void EvaluateSurface(Vector2 point, float time, out Vector3 position, out Vector3 tangentX, out Vector3 tangentZ)
        {
            Attenuation(point, out float scale, out Vector2 gradient);
            Vector3 offset = Vector3.zero, dx = Vector3.zero, dz = Vector3.zero;
            for (int i = 0; i < WaveCount; i++)
            {
                Vector4 wave = GetWaveParameters(i);
                float k = 2f * Mathf.PI / wave.w;
                float phase = k * (wave.x * point.x + wave.y * point.y) - Mathf.Sqrt(Gravity * k) * time;
                float s = Mathf.Sin(phase), c = Mathf.Cos(phase), a = wave.z / k;
                offset += new Vector3(wave.x * a * c, a * s, wave.y * a * c);
                Vector3 derivative = new Vector3(-wave.x * wave.z * s, wave.z * c, -wave.y * wave.z * s);
                dx += derivative * wave.x;
                dz += derivative * wave.y;
            }
            position = new Vector3(point.x, transform.position.y, point.y) + offset * scale;
            tangentX = Vector3.right + dx * scale + offset * gradient.x;
            tangentZ = Vector3.forward + dz * scale + offset * gradient.y;
        }

        // Invert horizontal displacement so callers supply an actual world XZ, rather than a mesh's rest XZ.
        private static void Sample(Vector3 worldPos, float time, out Vector3 position, out Vector3 normal)
        {
            position = new Vector3(worldPos.x, 0f, worldPos.z);
            normal = Vector3.up;
            if (!IsActive) return;
            Vector2 point = new Vector2(worldPos.x, worldPos.z);
            for (int i = 0; i < 5; i++)
            {
                active.EvaluateSurface(point, time, out position, out Vector3 dx, out Vector3 dz);
                Vector2 error = new Vector2(position.x - worldPos.x, position.z - worldPos.z);
                float determinant = dx.x * dz.z - dz.x * dx.z;
                if (Mathf.Abs(determinant) < 0.001f) break;
                point -= new Vector2(dz.z * error.x - dz.x * error.y, dx.x * error.y - dx.z * error.x) / determinant;
            }
            active.EvaluateSurface(point, time, out position, out Vector3 tangentX, out Vector3 tangentZ);
            normal = Vector3.Cross(tangentZ, tangentX).normalized;
        }

        public static float SampleHeight(Vector3 worldPos, float time)
        {
            Sample(worldPos, time, out Vector3 position, out _);
            return position.y;
        }

        public static Vector3 SampleNormal(Vector3 worldPos, float time)
        {
            Sample(worldPos, time, out _, out Vector3 normal);
            return normal;
        }
    }
}
