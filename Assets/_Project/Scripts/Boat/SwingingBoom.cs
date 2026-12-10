using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.Events;

namespace EyesOnTheLight.Boat
{
    public enum BoomPhase { Waiting, Warning, Swinging }

    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class SwingingBoom : MonoBehaviour, IObstacle
    {
        public Transform pivot;
        public BoatProgress boatProgress;
        public BodyPoseDetector pose;
        public AudioSource creak;
        public float minInterval = 8f;
        public float maxInterval = 12f;
        public float warningDuration = 1.5f;
        public float swingDuration = 1f;
        public float swingAngle = 65f;
        public bool useAuthoredRest;
        public Vector3 authoredRestEuler;
        public UnityEvent OnCameraShake = new UnityEvent();
        public BoomPhase Phase { get; private set; }
        public bool Paused { get; set; }
        public event System.Action OnWarning;
        public event System.Action OnDodged;
        public event System.Action OnHit;
        private Quaternion rest;
        private float remaining;
        private float elapsed;
        private float direction = 1f;
        private bool hitThisSwing;
        private bool duckedAtCrossing;
        private bool configured;

        public void Configure(BoatProgress progress, BodyPoseDetector bodyPose, Transform boomPivot = null,
            AudioSource warningAudio = null, float minimumInterval = 8f, float maximumInterval = 12f)
        {
            if (configured && pivot != null) pivot.localRotation = rest;
            boatProgress = progress;
            pose = bodyPose;
            pivot = boomPivot != null ? boomPivot : transform;
            creak = warningAudio;
            minInterval = Mathf.Max(warningDuration + swingDuration, minimumInterval);
            maxInterval = Mathf.Max(minInterval, maximumInterval);
            rest = useAuthoredRest ? Quaternion.Euler(authoredRestEuler) : pivot.localRotation;
            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            GetComponent<BoxCollider>().isTrigger = true;
            Phase = BoomPhase.Waiting;
            direction = 1f;
            elapsed = 0f;
            remaining = Random.Range(minInterval, maxInterval) - warningDuration;
            configured = true;
            ApplyAngle(-swingAngle);
        }

        private void Start() { if (!configured) Configure(boatProgress, pose, pivot, creak, minInterval, maxInterval); }
        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        public void Step(float dt)
        {
            if (Paused) { if (creak != null && creak.isPlaying) creak.Pause(); return; }
            if (!configured || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (Phase == BoomPhase.Warning && creak != null) creak.UnPause();
            if (Phase == BoomPhase.Waiting)
            {
                remaining -= dt;
                if (remaining > 0f) return;
                Phase = BoomPhase.Warning;
                elapsed = 0f;
                OnWarning?.Invoke();
                if (creak != null && creak.clip != null) { creak.spatialBlend = 1f; creak.Play(); }
            }
            else elapsed += dt;
            if (Phase == BoomPhase.Warning)
            {
                ApplyAngle(-direction * swingAngle + Mathf.Sin(elapsed * 24f) * 2f);
                if (elapsed < warningDuration) return;
                Phase = BoomPhase.Swinging;
                elapsed = 0f;
                hitThisSwing = false;
                duckedAtCrossing = false;
            }
            if (Phase != BoomPhase.Swinging) return;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, swingDuration));
            if (pose != null && t >= 0.35f && t <= 0.65f)
            {
                pose.Refresh();
                duckedAtCrossing |= pose.IsDucking;
            }
            ApplyAngle(Mathf.Lerp(-direction * swingAngle, direction * swingAngle, Mathf.SmoothStep(0f, 1f, t)));
            if (t < 1f) return;
            if (!hitThisSwing && duckedAtCrossing) OnDodged?.Invoke();
            direction = -direction;
            Phase = BoomPhase.Waiting;
            remaining = Mathf.Max(0f, Random.Range(minInterval, maxInterval) - warningDuration - swingDuration);
        }

        private void ApplyAngle(float angle) { if (pivot != null) pivot.localRotation = rest * Quaternion.Euler(0f, angle, 0f); }

        public void OnHeadHit(HeadHitbox hitbox)
        {
            if (Paused || hitbox == null || Phase != BoomPhase.Swinging || hitThisSwing || boatProgress == null) return;
            if (pose != null) { pose.Refresh(); if (pose.IsDucking) return; }
            hitThisSwing = true;
            boatProgress.Model.PushBack(0.1f);
            GameAudio.Play("hit_thud", transform.position);
            OnHit?.Invoke();
            ObstacleEvents.CameraShake(0.25f);
            OnCameraShake.Invoke();
        }

        // Stay catches a head already inside the trigger when a warning becomes an active swing.
        private void OnTriggerEnter(Collider other) => HandleContact(other);
        private void OnTriggerStay(Collider other) => HandleContact(other);
        public void HandleContact(Collider other)
        { if (other != null) OnHeadHit(other.GetComponentInParent<HeadHitbox>()); }
        private void OnDisable()
        {
            if (configured && pivot != null) pivot.localRotation = rest;
            if (creak != null) creak.Stop();
        }
    }
}
