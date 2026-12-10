using UnityEngine;

namespace EyesOnTheLight.Boat
{
    public sealed class BoatRocker : MonoBehaviour
    {
        public Transform boat;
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
            if (!configured || dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            elapsed += dt;
            float phase = elapsed * frequency * Mathf.PI * 2f;
            RollDegrees = Mathf.Sin(phase) * rollAmplitude;
            boat.localRotation = rest * Quaternion.Euler(Mathf.Sin(phase * 0.83f) * pitchAmplitude,
                0f, RollDegrees);
        }

        private void Restore() { if (configured && boat != null) boat.localRotation = rest; }
        private void OnDisable() => Restore();
    }
}
