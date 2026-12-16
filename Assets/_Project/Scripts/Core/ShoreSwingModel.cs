using System;
using System.Collections.Generic;
namespace EyesOnTheLight
{
    /// <summary>Time-weighted walking intent, independent of Unity and XR.</summary>
    public sealed class ShoreSwingModel
    {
        public const float WindowSeconds = 0.35f;
        private readonly SpeedWindow left = new SpeedWindow(), right = new SpeedWindow();
        private bool walking;
        private float quietTime;
        public float Speed { get; private set; }
        public float Tick(float dt, float leftSpeed, float rightSpeed, bool leftExcused = false,
            bool rightExcused = false, bool knotHeld = false)
        {
            if (!Finite(dt) || dt <= 0f) return 0f;
            if (knotHeld) { Reset(); return 0f; }
            leftSpeed = ValidSpeed(leftSpeed); rightSpeed = ValidSpeed(rightSpeed);
            float a = leftExcused ? left.Clear() : left.Add(dt, leftSpeed);
            float b = rightExcused ? right.Clear() : right.Add(dt, rightSpeed);
            float average = leftExcused ? b : rightExcused ? a : (a + b) * 0.5f;
            bool allowed = !(leftExcused && rightExcused);
            if (!walking) walking = allowed && (leftExcused || rightExcused ? average >= 0.8f : a >= 0.5f && b >= 0.5f);
            else walking = allowed && average >= 0.3f;
            quietTime = (leftExcused || leftSpeed < 0.05f) && (rightExcused || rightSpeed < 0.05f) ? quietTime + dt : 0f;
            if (quietTime >= 0.25f) walking = false;
            if (!walking) { Speed = 0f; return 0f; }
            float target = Math.Max(0.8f, Math.Min(2.4f, average * 1.3f));
            Speed += (target - Speed) * (1f - (float)Math.Exp(-dt / 0.2f));
            return Speed;
        }
        public void Reset() { left.Clear(); right.Clear(); walking = false; Speed = quietTime = 0f; }
        public static float ValidSpeed(float speed) => Finite(speed) && speed >= 0f && speed <= 6f ? speed : 0f;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private sealed class SpeedWindow
        {
            private struct Sample { public float Time, Speed; }
            private readonly Queue<Sample> samples = new Queue<Sample>();
            private Sample oldest;
            private float time, sum;
            public float Add(float dt, float speed)
            {
                samples.Enqueue(new Sample { Time = dt, Speed = speed }); time += dt; sum += dt * speed;
                while (time > WindowSeconds)
                {
                    if (oldest.Time <= 0f) oldest = samples.Dequeue();
                    float remove = Math.Min(oldest.Time, time - WindowSeconds);
                    time -= remove; sum -= remove * oldest.Speed; oldest.Time -= remove;
                }
                return Math.Max(0f, sum / WindowSeconds);
            }
            public float Clear() { samples.Clear(); oldest = default; time = sum = 0f; return 0f; }
        }
    }
}
