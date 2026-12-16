using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using EyesOnTheLight.Flow;

namespace EyesOnTheLight
{
    public sealed class ArmSwingLocomotion : MonoBehaviour
    {
        public XROrigin xrOrigin;
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;
        public WindUpGauge gauge;
        public SinkRescueController sinkRescue;
        [Min(0f)] public float walkScale = ArmSwingModel.DefaultWalkScale;
        [Min(0.01f)] public float smoothing = 12f;
        public bool allowKeyboardDebug = true;
        public Key debugKey = Key.R;
        [Tooltip("False in desktop test mode: only the debug key drives walking, hand motion is ignored.")]
        public bool useHandMotion = true;
        public bool Paused { get; set; }
        public float CurrentSpeed { get; private set; }
        public event System.Action<float> OnWalked;

        private ArmSwingModel model;
        private Vector3 previousLeft;
        private Vector3 previousRight;
        private bool sampledLeft;
        private bool sampledRight;

        private void Awake()
        {
            if (xrOrigin == null) xrOrigin = GetComponentInParent<XROrigin>();
            if (gauge == null) gauge = GetComponent<WindUpGauge>();
            if (sinkRescue == null) sinkRescue = GetComponent<SinkRescueController>();
            if (head == null && xrOrigin != null && xrOrigin.Camera != null) head = xrOrigin.Camera.transform;
        }

        private void OnEnable()
        {
            model = new ArmSwingModel(walkScale, smoothing);
            sampledLeft = sampledRight = false;
        }

        private void Update()
        {
            if (Paused) { CurrentSpeed = 0f; model.Reset(); sampledLeft = sampledRight = false; return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Transform root = xrOrigin != null && xrOrigin.Origin != null ? xrOrigin.Origin.transform : transform;
            Transform trackingSpace = xrOrigin != null && xrOrigin.CameraFloorOffsetObject != null
                ? xrOrigin.CameraFloorOffsetObject.transform : root;
            bool headset = Application.isPlaying && !DesktopMode.IsActive && DesktopMode.HeadsetAvailable();
            float leftSpeed = SampleSpeed(leftHand, trackingSpace, dt, ref previousLeft, ref sampledLeft,
                !headset || TrackedHandMotion.IsTracked(XRNode.LeftHand, leftHand), headset);
            float rightSpeed = SampleSpeed(rightHand, trackingSpace, dt, ref previousRight, ref sampledRight,
                !headset || TrackedHandMotion.IsTracked(XRNode.RightHand, rightHand), headset);
            bool debugHeld = allowKeyboardDebug && debugKey != Key.None && Keyboard.current != null
                && Keyboard.current[debugKey].isPressed;
            if (!useHandMotion) leftSpeed = rightSpeed = 0f;
            float speed = model.Tick(dt, leftSpeed, rightSpeed,
                gauge != null ? gauge.Spring : 0f, sinkRescue != null && sinkRescue.IsSinking, debugHeld);
            CurrentSpeed = speed;
            if (head == null || speed <= 0f) return;
            Vector3 direction = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            Vector3 movement = direction * speed * dt;
            CharacterController controller = root.GetComponent<CharacterController>();
            Vector3 before = root.position;
            if (controller != null && controller.enabled) controller.Move(movement);
            else root.position += movement;
            float distance = Vector3.ProjectOnPlane(root.position - before, Vector3.up).magnitude;
            if (distance > 0f) OnWalked?.Invoke(distance);
        }

        private static float SampleSpeed(Transform hand, Transform trackingSpace, float dt,
            ref Vector3 previous, ref bool sampled, bool tracked, bool rejectSpikes)
        {
            if (!tracked || hand == null || !hand.gameObject.activeInHierarchy)
            {
                sampled = false;
                return 0f;
            }
            // Tracking-space samples exclude both origin movement and the camera's sinking offset.
            Vector3 current = trackingSpace.InverseTransformPoint(hand.position);
            float speed = sampled ? trackingSpace.TransformVector(current - previous).magnitude / dt : 0f;
            previous = current;
            sampled = true;
            return rejectSpikes ? ShoreSwingModel.ValidSpeed(speed) : speed;
        }
    }
}
