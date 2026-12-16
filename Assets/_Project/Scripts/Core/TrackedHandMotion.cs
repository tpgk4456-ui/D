using UnityEngine;
using UnityEngine.XR;
namespace EyesOnTheLight
{
    public static class TrackedHandMotion
    {
        public static bool IsTracked(XRNode node, Transform hand)
        {
            if (hand == null || !hand.gameObject.activeInHierarchy) return false;
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid && device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked
                && device.TryGetFeatureValue(CommonUsages.trackingState, out InputTrackingState state)
                && (state & InputTrackingState.Position) != 0) return true;
            // The hand transforms are driven through the Input System, so accept what it reports as well.
            var controller = node == XRNode.LeftHand ? UnityEngine.InputSystem.XR.XRController.leftHand
                : UnityEngine.InputSystem.XR.XRController.rightHand;
            return controller != null && controller.added && controller.isTracked.isPressed
                && ((InputTrackingState)controller.trackingState.ReadValue() & InputTrackingState.Position) != 0;
        }
        public static Vector3 Velocity(Transform hand, Transform space, float dt, bool tracked,
            ref Vector3 previous, ref bool sampled)
        {
            if (!tracked || space == null || dt <= 0f) { sampled = false; return Vector3.zero; }
            Vector3 current = space.InverseTransformPoint(hand.position);
            Vector3 velocity = sampled ? (current - previous) / dt : Vector3.zero;
            previous = current; sampled = true;
            return velocity.sqrMagnitude <= 36f ? velocity : Vector3.zero;
        }
    }
}
