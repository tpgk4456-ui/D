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
        public float StrokePower { get; private set; }
        public float StrokePhase { get; private set; }
        public const float StrokeSoundInterval = 0.7f;
        private readonly SwingRowingModel model = new SwingRowingModel();
        private float previousLeft, previousRight, audioCooldown;
        private bool sampledLeft, sampledRight;

        public bool Paused => progress == null || progress.Model.Paused || progress.Model.RowingStopped || progress.Model.HasReachedGoal;
        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (Paused) { ResetInput(); return; }
            audioCooldown = Mathf.Max(0f, audioCooldown - dt);
            if (DesktopMode.IsActive)
            {
                ResetSamples();
                StrokePower = Keyboard.current != null && Keyboard.current.rKey.isPressed ? SwingRowingModel.DesktopPower : 0f;
            }
            else
            {
                bool leftTracked = IsTracked(XRNode.LeftHand, leftHand);
                bool rightTracked = IsTracked(XRNode.RightHand, rightHand);
                float left = Velocity(leftHand, dt, leftTracked, ref previousLeft, ref sampledLeft);
                float right = Velocity(rightHand, dt, rightTracked, ref previousRight, ref sampledRight);
                StrokePower = model.Tick(dt, left, right, leftTracked, rightTracked);
            }
            StrokePhase = Mathf.Repeat(StrokePhase + dt * StrokePower * 0.8f * Mathf.PI * 2f, Mathf.PI * 2f);
            if (StrokePower > 0.3f && audioCooldown <= 0f)
            {
                if (strokeAudio != null && Application.isPlaying) strokeAudio.Play();
                audioCooldown = StrokeSoundInterval;
            }
        }

        private static bool IsTracked(XRNode node, Transform hand)
        {
            if (hand == null || !hand.gameObject.activeInHierarchy) return false;
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked
                && device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state)
                && (state & InputTrackingState.Position) != 0;
        }
        private float Velocity(Transform hand, float dt, bool tracked, ref float previous, ref bool sampled)
        {
            if (!tracked || trackingSpace == null) { sampled = false; return 0f; }
            float current = trackingSpace.InverseTransformPoint(hand.position).z;
            float velocity = sampled ? (current - previous) / dt : 0f;
            previous = current; sampled = true;
            return velocity;
        }
        private void ResetSamples() { model.Reset(); sampledLeft = sampledRight = false; }
        private void ResetInput() { StrokePower = 0f; ResetSamples(); }
        private void OnDisable() => ResetInput();
    }
}
