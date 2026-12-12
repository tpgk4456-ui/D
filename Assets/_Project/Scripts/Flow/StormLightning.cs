using EyesOnTheLight.Boat;
using EyesOnTheLight.Story;
using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>Far-sky decoration only. Cached mesh/audio; no gameplay hazard or camera effects.</summary>
    public sealed class StormLightning : MonoBehaviour
    {
        public GameObject bolt;
        public Light directionalLight;
        public WeatherController weather;
        public StormEvents storm;
        public DialogueBox dialogue;
        public Transform observer;
        public Renderer fallbackSky;
        public int seed = 2101;
        public Vector2 interval = new Vector2(6f, 14f);
        public float visibleDuration = 0.25f;
        public StormLightningModel Model { get; private set; }
        public bool Flashing => flashing;
        private bool NarrativeSuppressed => (storm != null && (storm.LightRevealed
                || (storm.LightTarget != null && storm.LightTarget.gameObject.activeInHierarchy)))
            || (dialogue != null && dialogue.IsOpen && dialogue.State.Current?.Speaker == "jesus");
        public bool IsSuppressed => (weather != null && !weather.IsStorm) || NarrativeSuppressed;
        private float age, intensityBefore, skyExposureBefore, thunderRemaining = -1f;
        private Color ambientBefore, fogBefore;
        private bool flashing, sheet;
        private int pulses;
        private float scale;
        private Material sky, skySource;
        private AudioSource thunder;
        private Renderer[] boltRenderers;
        private Color[] boltColors;
        private Vector3 boltCenter;
        // Created lazily: Unity forbids MaterialPropertyBlock construction in field initializers.
        private MaterialPropertyBlock blockStorage;
        private MaterialPropertyBlock skyBeforeStorage;
        private MaterialPropertyBlock block => blockStorage ??= new MaterialPropertyBlock();
        private MaterialPropertyBlock skyBefore => skyBeforeStorage ??= new MaterialPropertyBlock();

        private void Start()
        {
            if (dialogue == null) dialogue = StoryDirector.Instance.Dialogue;
            if (observer == null && Camera.main != null) observer = Camera.main.transform;
            Initialize();
        }
        public void Initialize()
        {
            if (Model != null) return;
            Model = new StormLightningModel(seed);
            if (bolt != null)
            {
                boltRenderers = bolt.GetComponentsInChildren<Renderer>(true);
                boltColors = new Color[boltRenderers.Length];
                Bounds bounds = new Bounds();
                for (int i = 0; i < boltRenderers.Length; i++)
                {
                    if (i == 0) bounds = boltRenderers[i].bounds; else bounds.Encapsulate(boltRenderers[i].bounds);
                    boltColors[i] = boltRenderers[i].sharedMaterial.GetColor("_BaseColor");
                }
                boltCenter = bolt.transform.InverseTransformPoint(bounds.center);
                bolt.SetActive(false);
            }
            if (Application.isPlaying)
            {
                thunder = GameAudio.Source(gameObject, GameAudio.Clip("thunder_crack"), true, 0.55f);
                thunder.minDistance = 80f; thunder.maxDistance = 1000f;
            }
        }
        // After DialogueBox.Update, so newly advanced Jesus lines cancel the flash this frame.
        private void LateUpdate() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            Initialize();
            if (IsSuppressed)
            {
                ClearFlash(); thunderRemaining = -1f;
                if (thunder != null) thunder.Stop();
                return;
            }
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (thunderRemaining >= 0f)
            {
                thunderRemaining -= dt;
                if (thunderRemaining <= 0f) { thunderRemaining = -1f; if (thunder != null) thunder.Play(); }
            }
            if (flashing)
            {
                age += dt;
                if (StormAccessibility.ReduceFlashing) { pulses = 1; scale = 0.5f; }
                if (age >= (pulses - 1) * StormLightningModel.PulseSpacing + visibleDuration) ClearFlash();
                else ApplyFlash();
            }
            if (Model.Tick(dt, false, StormAccessibility.ReduceFlashing))
            {
                ClearFlash();
                sheet = Model.Sheet;
                pulses = Model.PulseCount; scale = Model.IntensityScale;
                visibleDuration = Model.BoltDuration;
                PlaceBolt(); BeginFlash();
                thunderRemaining = Model.ThunderDelay;
            }
        }
        private void PlaceBolt()
        {
            Vector3 forward = observer != null ? Vector3.ProjectOnPlane(observer.forward, Vector3.up).normalized : Vector3.forward;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            Vector3 direction = Quaternion.AngleAxis(Model.Azimuth, Vector3.up) * forward;
            Vector3 origin = observer != null ? observer.position : transform.position;
            Vector3 center = origin + direction * Model.Distance + Vector3.up * (Model.Distance * 0.25f);
            transform.position = center;
            if (bolt == null) return;
            bolt.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            bolt.transform.position += center - bolt.transform.TransformPoint(boltCenter);
        }
        // Deterministic, silent peak for editor snapshots/tests; does not advance the runtime clock.
        public void ShowFlash()
        {
            Initialize(); ClearFlash();
            if (NarrativeSuppressed || (Application.isPlaying && weather != null && !weather.IsStorm)) return;
            sheet = false; pulses = StormAccessibility.ReduceFlashing ? 1 : 3;
            scale = StormAccessibility.ReduceFlashing ? 0.5f : 1f;
            BeginFlash();
        }
        private void BeginFlash()
        {
            ambientBefore = RenderSettings.ambientLight; fogBefore = RenderSettings.fogColor;
            if (directionalLight != null) intensityBefore = directionalLight.intensity;
            // Flash a private skybox copy so editor snapshots never mutate a generated asset.
            Material source = RenderSettings.skybox;
            if (source != null)
            {
                if (sky == null || source != skySource)
                {
                    Obstacles.ObstacleBase.DestroyOwned(sky);
                    sky = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
                }
                else sky.CopyPropertiesFromMaterial(source);
                skySource = source;
                RenderSettings.skybox = sky;
            }
            if (sky != null && sky.HasProperty("_Exposure")) skyExposureBefore = sky.GetFloat("_Exposure");
            if (fallbackSky != null) fallbackSky.GetPropertyBlock(skyBefore);
            age = 0f; flashing = true;
            ApplyFlash();
        }
        private void ApplyFlash()
        {
            int pulse = Mathf.FloorToInt(age / StormLightningModel.PulseSpacing);
            float phase = age - pulse * StormLightningModel.PulseSpacing;
            float brightness = pulse < pulses ? Mathf.Clamp01(1f - phase / StormLightningModel.PulseDuration) * scale : 0f;
            if (bolt != null) bolt.SetActive(!sheet && pulse < pulses && phase < visibleDuration);
            if (directionalLight != null) directionalLight.intensity = intensityBefore + 0.18f * brightness;
            RenderSettings.ambientLight = ambientBefore * (1f + 1.5f * brightness);
            RenderSettings.fogColor = fogBefore * (1f + 0.5f * brightness);
            if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", skyExposureBefore * (1f + 0.6f * brightness));
            if (fallbackSky != null)
            {
                fallbackSky.GetPropertyBlock(block);
                block.SetColor("_BaseColor", fallbackSky.sharedMaterial.GetColor("_BaseColor") * (1f + 0.6f * brightness));
                fallbackSky.SetPropertyBlock(block);
            }
            if (boltRenderers != null)
                for (int i = 0; i < boltRenderers.Length; i++)
                {
                    boltRenderers[i].GetPropertyBlock(block);
                    Color color = boltColors[i];
                    color.r *= scale; color.g *= scale; color.b *= scale;
                    block.SetColor("_BaseColor", color);
                    boltRenderers[i].SetPropertyBlock(block);
                }
        }
        public void ClearFlash()
        {
            if (flashing)
            {
                RenderSettings.ambientLight = ambientBefore; RenderSettings.fogColor = fogBefore;
                if (directionalLight != null && !(weather != null && !weather.IsStorm
                    && Mathf.Approximately(directionalLight.intensity, weather.calmLightIntensity)))
                    directionalLight.intensity = intensityBefore;
                if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", skyExposureBefore);
                if (sky != null && RenderSettings.skybox == sky) RenderSettings.skybox = skySource;
                if (fallbackSky != null) fallbackSky.SetPropertyBlock(skyBefore);
            }
            flashing = false;
            if (bolt != null) bolt.SetActive(false);
        }
        private void OnDisable()
        {
            ClearFlash(); thunderRemaining = -1f;
            if (thunder != null) thunder.Stop();
        }
        private void OnDestroy()
        {
            ClearFlash();
            Obstacles.ObstacleBase.DestroyOwned(sky);
        }
    }
}
