using UnityEngine;

namespace EyesOnTheLight.Flow
{
    public sealed class WeatherController : MonoBehaviour
    {
        public ParticleSystem rain;
        public AudioSource wind;
        public AudioClip calmAmbience, stormAmbience;
        public Light directionalLight;
        public bool stormOnStart;
        [Min(0f)] public float stormRainRate = 500f;
        [Range(0f, 1f)] public float stormWindVolume = 0.8f;
        [Min(0f)] public float stormLightIntensity = 0.25f;
        [Min(0f)] public float calmLightIntensity = 1f;
        public bool IsStorm { get; private set; }
        public Scenery.StormRainRig stormRain;

        private void Start() => Apply(stormOnStart);

        public void Configure(ParticleSystem rainParticles, AudioSource windAudio, Light sun,
            float rainRate = 500f, float windVolume = 0.8f, float stormIntensity = 0.25f, float calmIntensity = 1f)
        {
            rain = rainParticles;
            wind = windAudio;
            directionalLight = sun;
            stormRainRate = Mathf.Max(0f, rainRate);
            stormWindVolume = Mathf.Clamp01(windVolume);
            stormLightIntensity = Mathf.Max(0f, stormIntensity);
            calmLightIntensity = Mathf.Max(0f, calmIntensity);
        }

        public void SetStorm() => Apply(true);
        public void SetCalm() => Apply(false);

        private void Apply(bool storm)
        {
            IsStorm = storm;
            if (stormRain != null) stormRain.SetStorm(storm);
            if (rain != null)
            {
                var emission = rain.emission;
                emission.enabled = storm;
                emission.rateOverTime = storm ? stormRainRate : 0f;
                if (storm) rain.Play();
                else rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (wind != null)
            {
                AudioClip clip = storm ? stormAmbience : calmAmbience;
                if (clip != null && wind.clip != clip) { wind.Stop(); wind.clip = clip; }
                wind.volume = clip != null ? (storm ? GameAudio.StormVolume : GameAudio.CalmVolume) : storm ? stormWindVolume : 0f;
                wind.loop = true;
                if ((storm || clip != null) && wind.clip != null && !wind.isPlaying) wind.Play();
                else if (!storm && clip == null) wind.Stop();
            }
            if (directionalLight != null) directionalLight.intensity = storm ? stormLightIntensity : calmLightIntensity;
        }
    }
}
