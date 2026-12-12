using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace EyesOnTheLight
{
    [DefaultExecutionOrder(-100)]
    public sealed class SinkRescueController : MonoBehaviour
    {
        public XROrigin xrOrigin;
        public Transform cameraOffset;
        public Transform lightTarget;
        public WindUpGauge gauge;
        public Volume sinkingVolume;
        public UnityEvent OnRescued = new UnityEvent();
        public UnityEvent OnSinking = new UnityEvent();
        public bool Paused { get; set; }

        private SinkRescueModel model;
        private WindUpGauge subscribedGauge;
        private float appliedDepth;
        private Vector3 rescueDirection;
        private float appliedRescueProgress;

        public SinkRescueState State => model != null ? model.State : SinkRescueState.Walking;
        public bool IsSinking => model != null && model.IsSinking;
        public int RescueCount => model != null ? model.RescueCount : 0;
        public float Depth => model != null ? model.Depth : 0f;

        private Transform OriginRoot => xrOrigin != null && xrOrigin.Origin != null
            ? xrOrigin.Origin.transform : transform;

        private void Awake()
        {
            if (xrOrigin == null) xrOrigin = GetComponentInParent<XROrigin>();
            if (gauge == null) gauge = GetComponent<WindUpGauge>();
            if (cameraOffset == null && xrOrigin != null && xrOrigin.CameraFloorOffsetObject != null)
                cameraOffset = xrOrigin.CameraFloorOffsetObject.transform;
        }

        private void OnEnable() => EnsureModel();

        private void EnsureModel()
        {
            if (gauge == null) return;
            if (model == null) model = new SinkRescueModel(gauge.Model);
            if (subscribedGauge == gauge) return;
            Unsubscribe();
            subscribedGauge = gauge;
            subscribedGauge.OnEmpty.AddListener(BeginSinking);
            BeginSinking();
        }

        private void BeginSinking()
        {
            if (Paused || model == null) return;
            bool wasSinking = model.IsSinking;
            model.BeginSinking();
            if (!wasSinking && model.IsSinking) OnSinking.Invoke();
        }

        private void Start()
        {
            EnsureModel();
            ApplyDepth();
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (cameraOffset != null)
                cameraOffset.localPosition += Vector3.up * appliedDepth;
            appliedDepth = 0f;
            if (sinkingVolume != null) sinkingVolume.weight = 0f;
        }

        private void Unsubscribe()
        {
            if (subscribedGauge != null) subscribedGauge.OnEmpty.RemoveListener(BeginSinking);
            subscribedGauge = null;
        }

        private void Update()
        {
            if (Paused) return;
            EnsureModel();
            if (model == null || gauge == null) return;
            BeginSinking();
            SinkRescueState previousState = model.State;
            bool rescued = model.Tick(Time.deltaTime, gauge.IsFocused);
            if (previousState != SinkRescueState.Rescuing && model.State == SinkRescueState.Rescuing)
            {
                Transform target = lightTarget != null ? lightTarget : gauge.lightTarget;
                rescueDirection = target != null
                    ? Vector3.ProjectOnPlane(OriginRoot.position - target.position, Vector3.up).normalized
                    : Vector3.zero;
                appliedRescueProgress = 0f;
            }
            if (model.State == SinkRescueState.Rescuing || rescued)
            {
                Vector3 movement = rescueDirection * (1.5f * (model.RescueProgress - appliedRescueProgress));
                CharacterController controller = OriginRoot.GetComponent<CharacterController>();
                if (controller != null && controller.enabled) controller.Move(movement);
                else OriginRoot.position += movement;
                appliedRescueProgress = model.RescueProgress;
            }
            ApplyDepth();
            if (rescued) OnRescued.Invoke();
        }

        private void ApplyDepth()
        {
            if (model == null) return;
            if (cameraOffset != null)
            {
                // Apply only the change, preserving the rig's floor/device tracking baseline.
                cameraOffset.localPosition += Vector3.up * (appliedDepth - model.Depth);
                appliedDepth = model.Depth;
            }
            if (sinkingVolume != null) sinkingVolume.weight = model.Depth / model.MaxDepth;
        }
    }
}
