using EyesOnTheLight.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace EyesOnTheLight.Boat
{
    [DefaultExecutionOrder(-100)]
    public sealed class SwingRowing : MonoBehaviour
    {
        public BoatProgress progress;
        public Transform trackingSpace, leftHand, rightHand;
        public AudioSource strokeAudio;
        public RhythmRowingModel Rhythm { get; } = new RhythmRowingModel();
        public float StrokePower => Paused ? 0f : Rhythm.StrokePower;
        public float StrokePhase => Rhythm.BeatPhase;
        public float HitKick { get; private set; }
        public const float StrokeRefractorySeconds = 0.35f;
        private readonly SwingRowingModel swing = new SwingRowingModel();
        private readonly RowingCycleModel cycles = new RowingCycleModel();
        private Vector3 previousLeftPose, previousRightPose;
        private float previousLeft, previousRight, strokeCooldown;
        private bool sampledLeft, sampledRight, swingAboveThreshold;
        private int keyboardFrame = -1;

        public bool Paused => progress == null || progress.Model.Paused || progress.Model.RowingStopped || progress.Model.HasReachedGoal;
        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (Paused) { ResetInput(); return; }
            Rhythm.Tick(dt);
            HitKick = Mathf.MoveTowards(HitKick, 0f, dt * 5f);
            strokeCooldown = Mathf.Max(0f, strokeCooldown - dt);
            bool stroke;
            if (DesktopMode.IsActive)
            {
                ResetSamples();
                stroke = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && keyboardFrame != Time.frameCount;
                if (stroke) keyboardFrame = Time.frameCount;
            }
            else
            {
                bool leftTracked = TrackedHandMotion.IsTracked(XRNode.LeftHand, leftHand);
                bool rightTracked = TrackedHandMotion.IsTracked(XRNode.RightHand, rightHand);
                if (Application.isPlaying && !DesktopMode.IsActive && DesktopMode.HeadsetAvailable())
                {
                    Vector3 a = TrackedHandMotion.Velocity(leftHand, trackingSpace, dt, leftTracked, ref previousLeftPose, ref sampledLeft);
                    Vector3 b = TrackedHandMotion.Velocity(rightHand, trackingSpace, dt, rightTracked, ref previousRightPose, ref sampledRight);
                    stroke = cycles.Tick(dt, a.y, a.z, b.y, b.z, leftTracked, rightTracked);
                }
                else
                {
                    float left = Velocity(leftHand, dt, leftTracked, ref previousLeft, ref sampledLeft);
                    float right = Velocity(rightHand, dt, rightTracked, ref previousRight, ref sampledRight);
                    bool above = swing.Tick(dt, left, right, leftTracked, rightTracked) > 0.5f;
                    stroke = above && !swingAboveThreshold && strokeCooldown <= 0f;
                    swingAboveThreshold = above;
                }
            }
            if (!stroke) return;
            strokeCooldown = StrokeRefractorySeconds;
            RowingJudgment result = Rhythm.Stroke();
            bool perfect = result.Grade == RowingGrade.Perfect;
            HitKick = Mathf.Max(HitKick, result.IsHit ? 1f : 0.2f);
            if (strokeAudio != null && strokeAudio.clip != null && Application.isPlaying)
                strokeAudio.PlayOneShot(strokeAudio.clip, perfect ? 1f : result.IsHit ? 0.65f : 0.26f);
            if (result.IsHit && !DesktopMode.IsActive)
            {
                Pulse(XRNode.LeftHand, perfect ? 0.45f : 0.25f);
                Pulse(XRNode.RightHand, perfect ? 0.45f : 0.25f);
            }
        }

        private static void Pulse(XRNode node, float strength)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid && device.TryGetHapticCapabilities(out var capabilities)
                && capabilities.supportsImpulse && capabilities.numChannels > 0)
                device.SendHapticImpulse(0u, strength, 0.06f);
        }
        private float Velocity(Transform hand, float dt, bool tracked, ref float previous, ref bool sampled)
        {
            if (!tracked || trackingSpace == null) { sampled = false; return 0f; }
            float current = trackingSpace.InverseTransformPoint(hand.position).z;
            float velocity = sampled ? (current - previous) / dt : 0f;
            previous = current; sampled = true;
            return velocity;
        }
        private void ResetSamples() { cycles.Reset(); swing.Reset(); sampledLeft = sampledRight = swingAboveThreshold = false; }
        private void ResetInput()
        {
            Rhythm.ClearDrive(); HitKick = strokeCooldown = 0f;
            keyboardFrame = Time.frameCount;
            ResetSamples();
        }
        private void OnDisable() => ResetInput();
    }
}
