using UnityEngine;

namespace EyesOnTheLight.Boat
{
    public sealed class DiscipleRower : MonoBehaviour
    {
        public SwingRowing rowing;
        public Transform leftArm, rightArm;
        public float amplitude = 30f;
        private Quaternion leftRest, rightRest;
        private bool configured;
        public void Configure(Transform left, Transform right, SwingRowing source, float degrees = 30f)
        {
            Restore(); leftArm = left; rightArm = right; rowing = source;
            amplitude = Mathf.Max(0f, degrees);
            leftRest = left != null ? left.localRotation : Quaternion.identity;
            rightRest = right != null ? right.localRotation : Quaternion.identity;
            configured = true;
        }
        private void Start() { if (!configured) Configure(leftArm, rightArm, rowing, amplitude); }
        private void LateUpdate() => ApplyStroke();
        public void ApplyStroke()
        {
            if (!configured || rowing == null || rowing.Paused) return;
            float angle = Mathf.Sin(rowing.StrokePhase) * amplitude * rowing.StrokePower;
            if (leftArm != null) leftArm.localRotation = leftRest * Quaternion.Euler(angle, 0f, 0f);
            if (rightArm != null) rightArm.localRotation = rightRest * Quaternion.Euler(angle, 0f, 0f);
        }
        private void Restore()
        {
            if (!configured) return;
            if (leftArm != null) leftArm.localRotation = leftRest;
            if (rightArm != null) rightArm.localRotation = rightRest;
        }
        private void OnDisable() => Restore();
    }
}
