using System;
using System.Collections.Generic;

namespace EyesOnTheLight.Boat
{
    /// <summary>Time-weighted mean absolute tracking-space Z velocity; independent of XR and Unity.</summary>
    public sealed class SwingRowingModel
    {
        public const float WindowSeconds = 0.4f;
        public const float DeadZone = 0.2f;
        public const float FullPowerSpeed = 1.4f;
        public const float SingleHandPower = 0.7f;
        public const float DesktopPower = 0.85f;
        private readonly SpeedWindow left = new SpeedWindow(), right = new SpeedWindow();

        public float Tick(float dt, float leftVelocity, float rightVelocity, bool leftTracked = true, bool rightTracked = true)
        {
            if (dt <= 0f || !Finite(dt)) return 0f;
            float a = leftTracked ? left.Add(dt, leftVelocity) : left.Reset();
            float b = rightTracked ? right.Add(dt, rightVelocity) : right.Reset();
            return MapPower(a, b);
        }

        public void Reset() { left.Reset(); right.Reset(); }

        public static float MapPower(float leftSpeed, float rightSpeed)
        {
            float a = HandPower(leftSpeed), b = HandPower(rightSpeed);
            // One hand can reach 70%; two equally energetic hands reach 100%.
            return SingleHandPower * Math.Max(a, b) + (1f - SingleHandPower) * Math.Min(a, b);
        }
        private static float HandPower(float speed) => !Finite(speed) ? 0f :
            Math.Max(0f, Math.Min(1f, (Math.Abs(speed) - DeadZone) / (FullPowerSpeed - DeadZone)));
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private sealed class SpeedWindow
        {
            private struct Sample { public double Duration, Speed; }
            private readonly Queue<Sample> samples = new Queue<Sample>(64);
            private Sample oldest;
            private double duration, integral;
            public float Add(float dt, float velocity)
            {
                double speed = Finite(velocity) ? Math.Abs(velocity) : 0d;
                samples.Enqueue(new Sample { Duration = dt, Speed = speed });
                duration += dt;
                integral += speed * dt;
                while (duration > WindowSeconds)
                {
                    if (oldest.Duration <= 0d) oldest = samples.Dequeue();
                    double removed = Math.Min(oldest.Duration, duration - WindowSeconds);
                    duration -= removed;
                    integral -= oldest.Speed * removed;
                    oldest.Duration -= removed;
                }
                return (float)Math.Max(0d, integral / duration);
            }
            public float Reset()
            {
                samples.Clear(); oldest = default; duration = integral = 0d;
                return 0f;
            }
        }
    }
}
