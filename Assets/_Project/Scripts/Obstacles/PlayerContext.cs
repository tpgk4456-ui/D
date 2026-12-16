using System;
using UnityEngine;
using UnityEngine.XR;
using EyesOnTheLight.Flow;

namespace EyesOnTheLight.Obstacles
{
    [Serializable]
    public sealed class PlayerContext
    {
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;
        public Transform originRoot;
        public WindUpGauge gauge;
        public BodyPoseDetector pose;
        public SinkRescueController sinkController;
        public Transform lightTarget;

        public Vector3 ToLocal(Vector3 point) => TrackingSpace != null ? TrackingSpace.InverseTransformPoint(point) : point;
        public Vector3 ToWorld(Vector3 point) => TrackingSpace != null ? TrackingSpace.TransformPoint(point) : point;

        public PoseSample Capture(float time, float previousLean, float dt)
        {
            if (pose != null) pose.Refresh();
            bool synthetic = DesktopMode.IsActive || !Application.isPlaying || !XRSettings.enabled;
            Vector3 headPosition = head != null ? ToLocal(head.position) : Vector3.zero;
            Quaternion inverse = TrackingSpace != null ? Quaternion.Inverse(TrackingSpace.rotation) : Quaternion.identity;
            var eyeHeight = !DesktopMode.IsActive && head != null ? head.GetComponentInParent<HeadsetEyeHeight>() : null;
            return new PoseSample
            {
                time = time, head = headPosition, worldHead = head != null ? head.position : Vector3.zero,
                rigPosition = TrackingSpace != null ? TrackingSpace.position : Vector3.zero,
                left = leftHand != null ? ToLocal(leftHand.position) : Vector3.zero,
                right = rightHand != null ? ToLocal(rightHand.position) : Vector3.zero,
                headRotation = head != null ? inverse * head.rotation : Quaternion.identity,
                leftRotation = leftHand != null ? inverse * leftHand.rotation : Quaternion.identity,
                rightRotation = rightHand != null ? inverse * rightHand.rotation : Quaternion.identity,
                headTracked = head != null && (synthetic || Tracked(XRNode.Head)),
                leftTracked = leftHand != null && (synthetic || Tracked(XRNode.LeftHand)),
                rightTracked = rightHand != null && (synthetic || Tracked(XRNode.RightHand)),
                lean = PoseHistory.SmoothLean(previousLean, headPosition.x - (pose != null ? pose.CenterX : 0f), dt),
                desktopDuck = DesktopMode.IsActive && pose != null && pose.IsDucking,
                eyeHeightLift = eyeHeight != null ? eyeHeight.AppliedLift : 0f
            };
        }

        private static bool Tracked(XRNode node)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
        }

        public Vector3 Forward
        {
            get
            {
                Vector3 direction = lightTarget != null && head != null
                    ? lightTarget.position - head.position
                    : originRoot != null ? originRoot.forward : Vector3.forward;
                direction = Vector3.ProjectOnPlane(direction, Vector3.up);
                return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            }
        }

        // BodyPoseDetector measures head.localPosition.x in this coordinate system.
        public Transform TrackingSpace => head != null && head.parent != null ? head.parent : originRoot;
        public float WaterHeight => originRoot != null ? originRoot.position.y : 0f;
        public float ForwardSpeed => originRoot != null && originRoot.TryGetComponent<ArmSwingLocomotion>(out var arm)
            ? Mathf.Max(0f, Vector3.Dot(Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized * arm.CurrentSpeed, Forward)) : 0f;

        // Predict once, intentionally short of arrival: both continuing and stopping clear the area.
        public Vector3 PredictHazard(float seconds, float minimumAhead = 0f) =>
            new Vector3(head.position.x, WaterHeight, head.position.z)
            + Forward * ObstacleJudge.PredictDistance(ForwardSpeed, seconds, minimumAhead);
        public FearLookDetector Fear => gauge != null && gauge.fearLookDetector != null
            ? gauge.fearLookDetector
            : originRoot != null ? originRoot.GetComponentInChildren<FearLookDetector>() : null;
    }
}
