using System;

namespace EyesOnTheLight.Flow
{
    public static class StormAccessibility
    {
        public static bool ReduceFlashing { get; set; } = false;
    }

    /// <summary>Seeded decoration clock independent of Unity time and gameplay lightning.</summary>
    public sealed class StormLightningModel
    {
        public const float MinimumInterval = 6f, MaximumInterval = 14f;
        public const float PulseDuration = 0.1f, PulseSpacing = 0.38f;
        private readonly Random random;
        public float Remaining { get; private set; }
        public float LastInterval { get; private set; }
        public float Azimuth { get; private set; }
        public float Distance { get; private set; }
        public float BoltDuration { get; private set; }
        public float ThunderDelay => Math.Max(0.3f, Math.Min(2f, Distance / 343f));
        public bool Sheet { get; private set; }
        public int PulseCount { get; private set; }
        public float IntensityScale { get; private set; }

        public StormLightningModel(int seed)
        {
            random = new Random(seed);
            Schedule();
        }
        public bool Tick(float dt, bool paused, bool reduceFlashing)
        {
            if (paused || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return false;
            Remaining -= dt;
            if (Remaining > 0f) return false;
            Azimuth = Range(-70f, 70f);
            Distance = Range(110f, 620f);
            BoltDuration = Range(0.15f, 0.3f);
            Sheet = random.Next(4) == 0;
            int pulses = 2 + random.Next(2);
            PulseCount = reduceFlashing ? 1 : pulses;
            IntensityScale = reduceFlashing ? 0.5f : 1f;
            Schedule();
            return true;
        }
        private float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();
        private void Schedule() => Remaining = LastInterval = Range(MinimumInterval, MaximumInterval);
    }
}
