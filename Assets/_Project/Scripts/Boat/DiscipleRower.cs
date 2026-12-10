using UnityEngine;

namespace EyesOnTheLight.Boat
{
    public sealed class DiscipleRower : MonoBehaviour
    {
        public Transform leftArm;
        public Transform rightArm;
        public float amplitude = 30f;
        public float cyclesPerSecond = 0.6f;
        public float phaseOffset;
        private Quaternion leftRest;
        private Quaternion rightRest;
        private float elapsed;
        private bool configured;

        public void Configure(Transform left, Transform right, float degrees = 30f, float rate = 0.6f, float phase = 0f)
        {
            Restore();
            leftArm = left;
            rightArm = right;
            amplitude = Mathf.Max(0f, degrees);
            cyclesPerSecond = Mathf.Max(0f, rate);
            phaseOffset = phase;
            leftRest = left != null ? left.localRotation : Quaternion.identity;
            rightRest = right != null ? right.localRotation : Quaternion.identity;
            elapsed = 0f;
            configured = true;
        }

        private void Start()
        { if (!configured) Configure(leftArm, rightArm, amplitude, cyclesPerSecond, phaseOffset); }
        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            if (!configured || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            elapsed += dt;
            float angle = Mathf.Sin(elapsed * cyclesPerSecond * Mathf.PI * 2f + phaseOffset) * amplitude;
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
