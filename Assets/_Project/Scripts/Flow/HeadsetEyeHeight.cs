using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace EyesOnTheLight.Flow
{
    /// <summary>Raises the entire tracked space without competing with XR, shake or sinking offsets.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XROrigin))]
    [DefaultExecutionOrder(-175)]
    public sealed class HeadsetEyeHeight : MonoBehaviour
    {
        private static float? acceptedHeight;
        private static readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
        private XROrigin origin;
        private Transform head, lift;
        private TitleMenu title;
        private BodyPoseDetector bodyPose;
        private EyeHeightModel model;
        private bool appliedFirstLift, calibrated;
        private float glideStart, glideTarget, glideTime;
        public float AppliedLift => lift != null ? lift.localPosition.y : 0f;
        public Transform LiftTransform => lift;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => acceptedHeight = null;

        private void Awake()
        {
            // Idempotent also when explicitly initialized by EditMode tests.
            if (lift != null) return;
            origin = GetComponent<XROrigin>();
            if (origin.Camera == null || origin.CameraFloorOffsetObject == null) return;
            Transform offset = origin.CameraFloorOffsetObject.transform;
            if (offset == transform || !offset.IsChildOf(transform)) return;
            head = origin.Camera.transform;
            bodyPose = GetComponentInChildren<BodyPoseDetector>(true);
            title = FindAnyObjectByType<TitleMenu>();
            model = new EyeHeightModel(origin.CameraYOffset, acceptedHeight);

            int sibling = offset.GetSiblingIndex();
            lift = new GameObject("Eye Height Lift").transform;
            lift.SetParent(offset.parent, false);
            lift.SetSiblingIndex(sibling);
            // Identity parent preserves the offset's local pose, scale and all serialized references.
            offset.SetParent(lift, false);
            ApplyLift(model.Lift);
        }

        private void Update()
        {
            if (lift == null) Awake();
            if (lift == null) return;
            bool floor = InFloorMode();
            var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool tracked = !DesktopMode.IsActive && floor && device.isValid
                && device.TryGetFeatureValue(CommonUsages.isTracked, out bool isTracked) && isTracked
                && device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state)
                && (state & (InputTrackingState.Position | InputTrackingState.Rotation))
                    == (InputTrackingState.Position | InputTrackingState.Rotation);
            bool titleShowing = title != null && title.IsShowing;
            model.TargetHeight = origin.CameraYOffset;
            if (model.Tick(Time.unscaledDeltaTime, head.localPosition.y, (head.localRotation * Vector3.up).y,
                tracked, titleShowing || !model.HasMeasurement))
            {
                acceptedHeight = model.MeasuredHeight;
                Debug.Log($"HEADSET_EYE_HEIGHT measured={model.MeasuredHeight:F2} target={model.TargetHeight:F2} lift={model.Lift:F2}");
            }

            ApplyLift(floor && !DesktopMode.IsActive ? model.Lift : 0f);
            // A carried baseline protects against accepting/calibrating a duck on scene entry.
            if (!calibrated && tracked && model.IsStable && model.HasMeasurement && bodyPose != null
                && Mathf.Abs(head.localPosition.y - model.MeasuredHeight) <= 0.12f)
            {
                bodyPose.Calibrate();
                bodyPose.Refresh();
                calibrated = true;
            }
        }

        // XROrigin only fills CurrentTrackingOriginMode from a later runtime event, so ask the runtime as well.
        private bool InFloorMode()
        {
            if (origin.CurrentTrackingOriginMode == TrackingOriginModeFlags.Floor) return true;
            SubsystemManager.GetSubsystems(inputs);
            foreach (var input in inputs)
                if (input.running && input.GetTrackingOriginMode() == TrackingOriginModeFlags.Floor) return true;
            return false;
        }

        private void ApplyLift(float target)
        {
            if (!InFloorMode() || DesktopMode.IsActive)
            {
                lift.localPosition = Vector3.zero;
                appliedFirstLift = false;
                return;
            }
            if (!model.HasMeasurement) return;
            if (!appliedFirstLift)
            {
                appliedFirstLift = true;
                glideStart = glideTarget = target;
                glideTime = 0.4f;
                lift.localPosition = Vector3.up * target;
                return;
            }
            if (target != glideTarget)
            {
                glideStart = AppliedLift;
                glideTarget = target;
                glideTime = 0f;
            }
            glideTime += Time.unscaledDeltaTime;
            lift.localPosition = Vector3.up * Mathf.SmoothStep(glideStart, glideTarget, glideTime / 0.4f);
        }
    }
}
