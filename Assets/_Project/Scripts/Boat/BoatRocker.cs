using UnityEngine;
using EyesOnTheLight.Scenery;

namespace EyesOnTheLight.Boat
{
    public sealed class BoatRocker : MonoBehaviour
    {
        public Transform boat;
        public BoatProgress progress;
        // Keep the tracking rig level: only the hull/environment tilts, never the headset.
        public Transform stableRig;
        [Range(0f, 6f)] public float rollAmplitude = 3f;
        [Range(0f, 5f)] public float pitchAmplitude = 2f;
        [Min(0f)] public float frequency = 0.25f;
        public bool waveDriven;
        public const float MaximumHeave = 0.6f, MaximumRoll = 6f, MaximumPitch = 4f;
        private Vector3 restPosition;
        private Quaternion rest;
        private float elapsed;
        private bool configured;
        public float RollDegrees { get; private set; }
        public float PitchDegrees { get; private set; }
        public float HeaveMetres { get; private set; }

        public void Configure(Transform boatTransform, float roll = 3f, float pitch = 2f, float cyclesPerSecond = 0.25f)
        {
            Restore();
            boat = boatTransform != null ? boatTransform : transform;
            rollAmplitude = Mathf.Clamp(roll, 0f, MaximumRoll);
            pitchAmplitude = Mathf.Clamp(pitch, 0f, 5f);
            frequency = Mathf.Max(0f, cyclesPerSecond);
            rest = boat.localRotation;
            restPosition = boat.localPosition;
            RollDegrees = PitchDegrees = HeaveMetres = 0f;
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
            if (waveDriven && StormSea.IsActive)
            {
                StepWaves(dt);
                return;
            }
            float phase = elapsed * frequency * Mathf.PI * 2f;
            float targetRoll = Mathf.Sin(phase) * rollAmplitude;
            RollDegrees = Mathf.MoveTowards(RollDegrees, targetRoll, 12f * dt);
            PitchDegrees = Mathf.Sin(phase * 0.83f) * pitchAmplitude;
            ApplyPose(restPosition, rest * Quaternion.Euler(PitchDegrees, 0f, RollDegrees));
        }

        private void StepWaves(float dt)
        {
            // Sample in the unrocked frame: the previous tilt/heave must not feed back into the next one.
            Transform parent = boat.parent;
            Vector3 center = parent != null ? parent.TransformPoint(restPosition) : restPosition;
            Quaternion frame = parent != null ? parent.rotation * rest : rest;
            Vector3 forward = frame * Vector3.forward, right = frame * Vector3.right;
            float time = StormSea.CurrentTime;
            float bow = StormSea.SampleHeight(center + forward * 4f, time);
            float stern = StormSea.SampleHeight(center - forward * 4f, time);
            float port = StormSea.SampleHeight(center - right * 1.4f, time);
            float starboard = StormSea.SampleHeight(center + right * 1.4f, time);
            float heave = Mathf.Clamp((bow + stern + port + starboard) * 0.25f - center.y, -MaximumHeave, MaximumHeave);
            float pitchLimit = Mathf.Min(MaximumPitch, pitchAmplitude), rollLimit = Mathf.Min(MaximumRoll, rollAmplitude);
            float pitch = Mathf.Clamp(Mathf.Atan2(stern - bow, 8f) * Mathf.Rad2Deg, -pitchLimit, pitchLimit);
            float roll = Mathf.Clamp(Mathf.Atan2(starboard - port, 2.8f) * Mathf.Rad2Deg, -rollLimit, rollLimit);
            float blend = 1f - Mathf.Exp(-2f * dt);
            HeaveMetres = Mathf.Lerp(HeaveMetres, heave, blend);
            PitchDegrees = Mathf.Lerp(PitchDegrees, pitch, blend);
            RollDegrees = Mathf.Lerp(RollDegrees, roll, blend);
            ApplyPose(restPosition + Vector3.up * HeaveMetres, rest * Quaternion.Euler(PitchDegrees, 0f, RollDegrees));
        }

        private void ApplyPose(Vector3 position, Quaternion rotation)
        {
            bool compensate = stableRig != null && stableRig.IsChildOf(boat);
            Quaternion rigRotation = compensate ? stableRig.rotation : Quaternion.identity;
            Vector3 rigPosition = compensate ? stableRig.position : Vector3.zero;
            boat.SetLocalPositionAndRotation(position, rotation);
            if (compensate) stableRig.SetPositionAndRotation(rigPosition, rigRotation);
        }

        private void Restore() { if (configured && boat != null) ApplyPose(restPosition, rest); }
        private void OnDisable() => Restore();
    }
}
