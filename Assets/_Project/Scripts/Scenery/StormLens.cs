using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace EyesOnTheLight.Scenery
{
    /// <summary>One switch for lens rain and stroke rush. Never changes an XR projection.</summary>
    [DefaultExecutionOrder(220)]
    [DisallowMultipleComponent]
    public sealed class StormLens : MonoBehaviour
    {
        public bool effectsEnabled = true;
        [Range(0f, 1f)] public float rainStrength = 0.72f;
        [Range(0f, 1f)] public float rushStrength = 0.8f;
        [Range(10f, 14f)] public float fovKick = 12f;
        public Camera targetCamera;
        public WeatherController weather;
        public BoatSpeedEffects boat;
        public const float Attack = 0.1f, Release = 0.6f;
        public float Rain { get; private set; }
        public float Rush { get; private set; }
        public float EffectTime => capturePeak ? 12.1f : Time.time;
        private float strokeAge = 100f, strokeStrength, originalFov;
        private bool ownsFov, capturePeak;
        public bool CanRender => isActiveAndEnabled && ShouldRender(gameObject.scene.name, effectsEnabled, Rain, Rush);

        public static bool ShouldRender(string scene, bool enabled, float rain, float rush) => enabled
            && (scene == "S1_Boat" || scene == "S2_WalkOnWater") && (rain > 0f || rush > 0f);
        public static float Envelope(float age) => age < 0f ? 0f : age < Attack
            ? Mathf.SmoothStep(0f, 1f, age / Attack)
            : 1f - Mathf.SmoothStep(0f, 1f, (age - Attack) / Release);
        public void Stroke(RowingGrade grade)
        {
            if (grade != RowingGrade.Perfect && grade != RowingGrade.Good) return;
            strokeAge = 0f;
            strokeStrength = grade == RowingGrade.Perfect ? 1f : 0.62f;
        }
        private void OnEnable() => SceneManager.activeSceneChanged += SceneChanged;
        private void SceneChanged(Scene before, Scene after) => ResetEffects();
        private void LateUpdate() => Step(Time.deltaTime, XRSettings.isDeviceActive || (targetCamera != null && targetCamera.stereoEnabled));
        public void Step(float dt, bool xrActive)
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            bool stormScene = gameObject.scene.name == "S1_Boat" || gameObject.scene.name == "S2_WalkOnWater";
            bool paused = Time.timeScale == 0f || (boat != null && boat.progress != null && boat.progress.Model.Paused);
            bool active = effectsEnabled && stormScene && (weather == null || weather.IsStorm || !Application.isPlaying);
            if (!active || paused) { ResetEffects(); return; }
            if (dt > 0f && !float.IsNaN(dt) && !float.IsInfinity(dt)) strokeAge += dt;
            float speed = boat != null ? boat.NormalizedSpeed : 0f;
            float pulse = Envelope(strokeAge) * strokeStrength;
            Rain = rainStrength * (xrActive ? 0.5f : 1f);
            Rush = rushStrength * Mathf.Clamp01(pulse + 0.12f * speed) * (xrActive ? 0.35f : 1f);
            ApplyFov(xrActive || rushStrength <= 0f ? 0f : pulse, xrActive);
        }
        private void ApplyFov(float pulse, bool xrActive)
        {
            if (xrActive || pulse <= 0f || targetCamera == null) { RestoreFov(); return; }
            if (!ownsFov) { originalFov = targetCamera.fieldOfView; ownsFov = true; }
            targetCamera.fieldOfView = originalFov + fovKick * pulse;
        }
        public void PreviewStrokePeak()
        {
            capturePeak = true;
            bool xr = XRSettings.isDeviceActive || (targetCamera != null && targetCamera.stereoEnabled);
            Rain = rainStrength * (xr ? 0.5f : 1f); Rush = rushStrength * (xr ? 0.35f : 1f);
            ApplyFov(rushStrength > 0f ? 1f : 0f, xr);
        }
        public void PrepareForCamera(Camera camera)
        {
            if (capturePeak) return;
            if (!Application.isPlaying) Step(0f, XRSettings.isDeviceActive || camera.stereoEnabled);
        }
        private void RestoreFov()
        {
            if (ownsFov && targetCamera != null) targetCamera.fieldOfView = originalFov;
            ownsFov = false;
        }
        public void ResetEffects()
        {
            RestoreFov(); Rain = Rush = 0f; strokeAge = 100f; strokeStrength = 0f; capturePeak = false;
        }
        private void OnDisable() { SceneManager.activeSceneChanged -= SceneChanged; ResetEffects(); }
    }
}
