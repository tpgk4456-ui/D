using System;
using UnityEngine;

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
        public FearLookDetector Fear => gauge != null && gauge.fearLookDetector != null
            ? gauge.fearLookDetector
            : originRoot != null ? originRoot.GetComponentInChildren<FearLookDetector>() : null;
    }
}
