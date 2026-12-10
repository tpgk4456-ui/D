using System;

namespace EyesOnTheLight.Boat
{
    /// <summary>Deterministic waves, counterweight, cumulative success and recoverable spray penalty.</summary>
    public sealed class BalanceModel
    {
        public const float UnlockSeconds = 38f, UnlockProgress = 0.45f, RequiredSafeSeconds = 12f;
        public const float MaxRoll = 14f, SafeRoll = 3.5f, SplashRoll = 10f, PenaltySeconds = 3f;
        private double elapsed, waveTime, safeTime, unsafeTime, penalty;
        public bool Unlocked { get; private set; }
        public bool Completed => safeTime >= RequiredSafeSeconds;
        public bool Active => Unlocked && !Completed;
        public float SafeSeconds => (float)safeTime;
        public float ActiveSeconds => (float)waveTime;
        public int Phase => Math.Min(3, 1 + (int)(waveTime / 5d));
        public float WaveAmplitude => 6f + 3f * (float)Math.Min(2d, waveTime / 5d);
        public float DisturbanceDegrees { get; private set; }
        public float RollDegrees { get; private set; }
        public float Efficiency => penalty > 0d ? 0.65f : 1f;
        public float PenaltyRemaining => (float)penalty;
        public int Splashes { get; private set; }
        public bool InSafeZone => Active && Math.Abs(RollDegrees) <= SafeRoll;

        public void Tick(float dt, float lean, float progress = 0f, bool paused = false)
        {
            if (paused || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            if (float.IsNaN(lean) || float.IsInfinity(lean)) lean = 0f;
            lean = Math.Max(-1f, Math.Min(1f, lean));
            // Substeps preserve phase boundaries, splash timing and safe time on long frames.
            double remaining = dt;
            while (remaining > 0.0000001d)
            {
                double step = Math.Min(remaining, 0.02d);
                remaining -= step;
                elapsed += step;
                if (!Unlocked && (elapsed >= UnlockSeconds || progress >= UnlockProgress)) Unlocked = true;
                if (!Unlocked) continue;
                waveTime += step;
                penalty = Math.Max(0d, penalty - step);
                DisturbanceDegrees = (float)(Math.Sin(waveTime * Math.PI * 0.28d) * (Completed ? 3f : WaveAmplitude));
                float target = Math.Max(-MaxRoll, Math.Min(MaxRoll, DisturbanceDegrees - (Completed ? 0f : lean * 12f)));
                double delta = (target - RollDegrees) * (1d - Math.Exp(-step / 0.32d));
                RollDegrees += (float)Math.Max(-12d * step, Math.Min(12d * step, delta));
                if (!Active) continue;
                if (Math.Abs(RollDegrees) <= SafeRoll) safeTime = Math.Min(RequiredSafeSeconds, safeTime + step);
                unsafeTime = Math.Abs(RollDegrees) >= SplashRoll ? unsafeTime + step : 0d;
                if (unsafeTime >= 0.65d && penalty <= 0d)
                {
                    Splashes++;
                    penalty = PenaltySeconds;
                    unsafeTime = 0d;
                }
            }
        }
    }
}
