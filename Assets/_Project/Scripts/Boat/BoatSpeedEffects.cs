using UnityEngine;

namespace EyesOnTheLight.Boat
{
    /// <summary>World-space foam is left behind the hull. The speed model already smooths every gain.</summary>
    [DefaultExecutionOrder(210)]
    public sealed class BoatSpeedEffects : MonoBehaviour
    {
        public BoatProgress progress;
        public ParticleSystem bow, port, starboard;
        public AudioSource rush;
        public const float FullEffectSpeed = BoatSpeedModel.MaxSpeed;
        public float NormalizedSpeed { get; private set; }
        public Scenery.StormLens lens;
        private RhythmRowingModel subscribed;

        private void BindRhythm()
        {
            var rhythm = progress != null && progress.rowing != null ? progress.rowing.Rhythm : null;
            if (subscribed == rhythm) return;
            if (subscribed != null) subscribed.OnJudged -= OnJudged;
            subscribed = rhythm;
            if (subscribed != null) subscribed.OnJudged += OnJudged;
        }
        private void OnJudged(RowingJudgment judgment) { if (lens != null) lens.Stroke(judgment.Grade); }

        private void LateUpdate() => Apply();
        public void Apply()
        {
            BindRhythm();
            float speed = progress != null && !progress.Model.Paused ? progress.Speed : 0f;
            NormalizedSpeed = Mathf.Clamp01(speed / FullEffectSpeed);
            Foam(bow, 100f, 2.8f);
            Foam(port, 48f, 1.2f);
            Foam(starboard, 48f, 1.2f);
            if (rush == null) return;
            rush.volume = 0.6f * NormalizedSpeed;
            rush.pitch = Mathf.Lerp(0.9f, 1.15f, NormalizedSpeed);
            if (Application.isPlaying && NormalizedSpeed > 0f && !rush.isPlaying) rush.Play();
            if (NormalizedSpeed == 0f && rush.isPlaying) rush.Stop();
        }

        private void Foam(ParticleSystem particles, float rate, float velocity)
        {
            if (particles == null) return;
            var emission = particles.emission;
            emission.rateOverTime = rate * NormalizedSpeed;
            var main = particles.main;
            main.startSpeed = velocity * NormalizedSpeed;
        }

        private void OnDisable()
        {
            if (subscribed != null) subscribed.OnJudged -= OnJudged;
            subscribed = null;
            if (lens != null) lens.ResetEffects();
            NormalizedSpeed = 0f;
            Foam(bow, 100f, 2.8f); Foam(port, 48f, 1.2f); Foam(starboard, 48f, 1.2f);
            if (rush != null) { rush.volume = 0f; rush.Stop(); }
        }
    }
}
