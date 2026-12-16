using System;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public struct PoseSample
    {
        public float time;
        public Vector3 head, left, right, rigPosition, worldHead;
        public Quaternion headRotation, leftRotation, rightRotation;
        public bool headTracked, leftTracked, rightTracked, desktopDuck;
        public float lean;
        public float eyeHeightLift;
        public bool Tracked => headTracked && leftTracked && rightTracked;
    }

    /// <summary>Timestamped rig-local poses. Keeps a predecessor for clipping time-weighted windows.</summary>
    public sealed class PoseHistory
    {
        public const float Duration = 1f;
        public const int Capacity = 512;
        public const int VelocityFrames = 5;
        public const float PeakWindow = 0.12f;
        public const float LeanFilterTime = 0.04f;
        private readonly PoseSample[] samples = new PoseSample[Capacity];
        private int first;
        public int Count { get; private set; }
        public PoseSample this[int index] => index >= 0 && index < Count
            ? samples[(first + index) % Capacity] : throw new ArgumentOutOfRangeException(nameof(index));

        public void Add(PoseSample sample)
        {
            if (Count > 0 && sample.time < this[Count - 1].time)
                throw new ArgumentException("Pose timestamps must be ordered.");
            if (Count > 0 && sample.time == this[Count - 1].time)
            { samples[(first + Count - 1) % Capacity] = sample; return; }
            if (Count == Capacity) { first = (first + 1) % Capacity; Count--; }
            samples[(first + Count++) % Capacity] = sample;
            while (Count > 2 && this[1].time < sample.time - Duration)
            { first = (first + 1) % Capacity; Count--; }
        }

        public Vector3 Velocity(bool leftHand, int endIndex)
        {
            int start = Mathf.Max(0, endIndex - VelocityFrames);
            if (endIndex <= start) return Vector3.zero;
            float dt = this[endIndex].time - this[start].time;
            if (dt <= 0f) return Vector3.zero;
            // Sum displacement / sum dt, rather than averaging variable-dt instantaneous speeds.
            return ((leftHand ? this[endIndex].left : this[endIndex].right)
                - (leftHand ? this[start].left : this[start].right)) / dt;
        }

        public Vector3 PeakVelocity(bool leftHand)
        {
            Vector3 peak = Vector3.zero;
            if (Count == 0) return peak;
            float since = this[Count - 1].time - PeakWindow;
            for (int i = Count - 1; i > 0 && this[i].time >= since; i--)
            {
                Vector3 velocity = Velocity(leftHand, i);
                if (velocity.sqrMagnitude > peak.sqrMagnitude) peak = velocity;
            }
            return peak;
        }

        public static float SmoothLean(float previous, float current, float dt) =>
            Mathf.Lerp(previous, current, 1f - Mathf.Exp(-Mathf.Max(0f, dt) / LeanFilterTime));
    }
}
