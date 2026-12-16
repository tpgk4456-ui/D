using EyesOnTheLight.Flow;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
namespace EyesOnTheLight.Shore
{
    [DefaultExecutionOrder(100)]
    public sealed class ShoreSwingWalk : MonoBehaviour
    {
        public ShoreSceneController shore;
        private XROrigin rig;
        private Transform leftHand, rightHand;
        private ShoreItem[] items;
        private readonly ShoreSwingModel model = new ShoreSwingModel();
        private Vector3 previousLeft, previousRight, direction;
        private bool sampledLeft, sampledRight;
        private void Start()
        {
            rig = shore.origin.GetComponentInParent<XROrigin>();
            foreach (var child in shore.origin.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Left Controller") leftHand = child;
                if (child.name == "Right Controller") rightHand = child;
            }
            items = FindObjectsByType<ShoreItem>(FindObjectsInactive.Include);
        }
        private bool Holding(Transform hand)
        {
            if (hand == null || items == null) return false;
            foreach (var item in items)
                if (item != null && item.shore == shore && item.isSelected)
                    foreach (var interactor in item.interactorsSelecting)
                        if (interactor.transform == hand || interactor.transform.IsChildOf(hand)) return true;
            return false;
        }
        private void Update()
        {
            if (!Application.isPlaying || DesktopMode.IsActive || !DesktopMode.HeadsetAvailable()
                || shore == null || !shore.CanExplore || rig == null || shore.walkArea == null)
            { ResetMotion(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Transform space = rig.CameraFloorOffsetObject != null ? rig.CameraFloorOffsetObject.transform : rig.Origin.transform;
            bool lt = TrackedHandMotion.IsTracked(XRNode.LeftHand, leftHand);
            bool rt = TrackedHandMotion.IsTracked(XRNode.RightHand, rightHand);
            float a = TrackedHandMotion.Velocity(leftHand, space, dt, lt, ref previousLeft, ref sampledLeft).magnitude;
            float b = TrackedHandMotion.Velocity(rightHand, space, dt, rt, ref previousRight, ref sampledRight).magnitude;
            float speed = model.Tick(dt, a, b, !lt || Holding(leftHand), !rt || Holding(rightHand), shore.knot != null && shore.knot.IsHeld);
            Vector3 forward = Vector3.ProjectOnPlane(shore.head.forward, Vector3.up).normalized;
            direction = direction.sqrMagnitude < 0.001f ? forward : Vector3.Slerp(direction, forward, 1f - Mathf.Exp(-dt / 0.15f)).normalized;
            if (speed <= 0f) return;
            Vector3 before = shore.origin.position;
            // ShoreWalkArea owns the capsule sweep; no second CharacterController.Move.
            shore.walkArea.Walk(shore.origin, shore.head, direction * speed * dt);
            shore.RecordSwingWalk(Vector3.ProjectOnPlane(shore.origin.position - before, Vector3.up).magnitude);
        }
        private void ResetMotion() { model.Reset(); sampledLeft = sampledRight = false; direction = Vector3.zero; }
        private void OnDisable() => ResetMotion();
    }
}
