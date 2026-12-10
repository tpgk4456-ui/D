using UnityEngine;

namespace EyesOnTheLight.Boat
{
    public sealed class BoatRocker : MonoBehaviour
    {
        public Transform boat;
        public BalanceController balance;
        public BoatProgress progress;
        // Keep the tracking rig level: only the hull/environment tilts, never the headset.
        public Transform stableRig;
        [Range(0f, 5f)] public float rollAmplitude = 3f;
        [Range(0f, 5f)] public float pitchAmplitude = 2f;
        [Min(0f)] public float frequency = 0.25f;
        private Quaternion rest;
        private float elapsed;
        private bool configured;
        public float RollDegrees { get; private set; }

        public void Configure(Transform boatTransform, float roll = 3f, float pitch = 2f, float cyclesPerSecond = 0.25f)
        {
            Restore();
            boat = boatTransform != null ? boatTransform : transform;
            rollAmplitude = Mathf.Clamp(roll, 0f, 5f);
            pitchAmplitude = Mathf.Clamp(pitch, 0f, 5f);
            frequency = Mathf.Max(0f, cyclesPerSecond);
            rest = boat.localRotation;
            elapsed = 0f;
            configured = true;
        }

        private void Start() { if (!configured) Configure(boat, rollAmplitude, pitchAmplitude, frequency); }
        private void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            if (!configured || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)
                || (progress != null && progress.Model.Paused)) return;
            elapsed += dt;
            float phase = elapsed * frequency * Mathf.PI * 2f;
            float targetRoll = balance != null && balance.Unlocked ? balance.Model.RollDegrees : Mathf.Sin(phase) * rollAmplitude;
            RollDegrees = Mathf.MoveTowards(RollDegrees, targetRoll, 12f * dt);
            ApplyRotation(rest * Quaternion.Euler(Mathf.Sin(phase * 0.83f) * pitchAmplitude, 0f, RollDegrees));
        }

        private void ApplyRotation(Quaternion rotation)
        {
            Quaternion rigRotation = stableRig != null ? stableRig.rotation : Quaternion.identity;
            Vector3 rigPosition = stableRig != null ? stableRig.position : Vector3.zero;
            boat.localRotation = rotation;
            if (stableRig != null) stableRig.SetPositionAndRotation(rigPosition, rigRotation);
        }

        private void Restore() { if (configured && boat != null) ApplyRotation(rest); }
        private void OnDisable() => Restore();
    }
}
