using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Story;
using UnityEngine;

namespace EyesOnTheLight.Boat
{
    public sealed class RollingBarrel : MonoBehaviour
    {
        public BoatProgress progress;
        public BoatRocker rocker;
        public BalanceController balance;
        public BodyPoseDetector pose;
        public Transform head, boat, visual;
        public AudioSource rollingAudio;
        public ThreatIndicator indicator;
        public float rollThreshold = 2f;
        public RollingBarrelModel Model { get; } = new RollingBarrelModel();
        public bool IsRolling => Model.Active;
        public const float WarningSeconds = 1.5f, TravelSeconds = 1.6f;
        private float elapsed, nextBarrel = 30f, motion, previousRoll;
        private Vector3 start, destination, centre;
        private float retreat;
        private bool ready;

        private void Start() => Initialize();
        public void Initialize()
        {
            if (ready) return;
            centre = boat.InverseTransformPoint(head.position);
            centre.y = 0.34f;
            visual.gameObject.SetActive(false);
            ready = true;
        }
        private void FixedUpdate() => Step(Time.fixedDeltaTime);
        public void Step(float dt)
        {
            if (!ready || progress.Model.Paused || dt <= 0f || float.IsInfinity(dt))
            { if (rollingAudio != null && rollingAudio.isPlaying) rollingAudio.Pause(); return; }
            elapsed += dt;
            // Balance needs its own left/right cues. Secure the barrel until that mission ends.
            if (balance != null && balance.Model.Active)
            {
                if (Model.Active) StoryDirector.Instance.CompleteHint("T1c");
                Model.Cancel();
                retreat = 0f;
                visual.gameObject.SetActive(false);
                if (indicator != null) indicator.telegraphing = false;
                if (rollingAudio != null) rollingAudio.Stop();
                nextBarrel = elapsed + 3f;
                previousRoll = 0f;
                return;
            }
            Model.Tick(dt);
            float roll = rocker != null ? Mathf.Abs(rocker.RollDegrees) : 0f;
            if (!Model.Active && retreat <= 0f && elapsed >= nextBarrel && previousRoll < rollThreshold && roll >= rollThreshold)
                Begin();
            previousRoll = roll;
            if (Model.Active)
            {
                if (rollingAudio != null && !rollingAudio.isPlaying) rollingAudio.UnPause();
                motion += dt;
                float t = Mathf.Clamp01((motion - WarningSeconds) / TravelSeconds);
                visual.localPosition = Vector3.Lerp(start, destination, t);
                visual.localRotation = Quaternion.Euler(t * 540f, 0f, 0f);
                if (t >= 1f) Resolve(false);
            }
            else if (retreat > 0f)
            {
                retreat -= dt;
                visual.localPosition += new Vector3(0.9f, 0f, 0.6f) * dt;
                visual.Rotate(Vector3.right, -160f * dt, Space.Self);
                if (retreat <= 0f) visual.gameObject.SetActive(false);
            }
        }
        private void Begin()
        {
            if (!Model.Begin()) return;
            // At the default 0.25 Hz, absolute roll crosses the threshold every 2 s.
            // Leave that wait inside the requested 15-20 s spawn interval.
            nextBarrel = elapsed + Random.Range(15f, 18f);
            motion = 0f;
            // Stay aft of the last bench so the loose barrel follows clear floorboards.
            start = centre + new Vector3(rocker.RollDegrees < 0f ? -0.8f : 0.8f, 0f, 0.9f);
            destination = centre;
            visual.localPosition = start;
            visual.gameObject.SetActive(true);
            indicator.telegraphing = true;
            if (rollingAudio != null) rollingAudio.Play();
            var story = StoryDirector.Instance;
            story.BarkOnce("S1_40");
            story.Hints.ShowOnce("T1c");
        }
        public bool Block()
        {
            if (!ready || progress.Model.Paused || !Model.Active) return false;
            Resolve(true);
            return true;
        }
        private void Resolve(bool block)
        {
            pose?.Refresh();
            Vector3 offset = boat.InverseTransformPoint(head.position) - centre;
            float lean = Mathf.Max(Mathf.Abs(pose != null ? pose.LeanX : 0f), new Vector2(offset.x, offset.z).magnitude);
            BarrelResult result = Model.Resolve(lean, block);
            if (result == BarrelResult.None) return;
            indicator.telegraphing = false;
            if (rollingAudio != null) rollingAudio.Stop();
            retreat = 0.65f;
            var story = StoryDirector.Instance;
            story.CompleteHint("T1c");
            if (result == BarrelResult.Blocked)
            {
                story.BarkOnce("S1_41");
                GameAudio.Play("deflect_whack", visual.position);
            }
            else if (result == BarrelResult.Hit)
            {
                progress.Model.PushBack(RollingBarrelModel.Penalty);
                story.BarkOnce("S1_42");
                GameAudio.Play("hit_thud", visual.position);
                ObstacleEvents.CameraShake(0.12f);
            }
        }
        private void OnDisable()
        {
            Model.Cancel();
            if (indicator != null) indicator.telegraphing = false;
            if (rollingAudio != null) rollingAudio.Stop();
        }
    }
}
