using System;

namespace EyesOnTheLight.Boat
{
    /// <summary>Forward distance and speed shared by travel, rowing and speed feedback.</summary>
    public sealed class BoatSpeedModel
    {
        public const float DefaultRouteLength = 160f;
        public const float MaxSpeed = 5.6f;
        public const float MaxPower = 1.2f;
        public const float Acceleration = 4.4f;
        public const float Drag = 0.1f;
        public const float WaterDrag = 0.42f;
        public const float CoastSeconds = 2f;
        public const float MaximumCoastDistance = MaxSpeed * CoastSeconds * 0.5f;
        private double speed, distance;
        private double coastDeceleration;
        public bool RowingStopped { get; private set; }
        public float Speed => (float)speed;
        public float Distance => (float)distance;
        public float RouteLength { get; }
        public float Progress => (float)Math.Min(1d, distance / RouteLength);
        public bool HasReachedGoal => distance >= RouteLength;
        public bool Paused { get; set; }
        public event Action<float> OnProgressChanged;

        public BoatSpeedModel(float routeLength = DefaultRouteLength)
        {
            if (!IsFinite(routeLength) || routeLength <= 0f)
                throw new ArgumentOutOfRangeException(nameof(routeLength));
            RouteLength = routeLength;
        }

        public void Tick(float dt, float strokePower = 0f)
        {
            if (Paused || !IsFinite(dt) || dt <= 0f) return;
            double power = IsFinite(strokePower) ? Math.Max(0d, Math.Min(MaxPower, strokePower)) : 0d;
            float previous = Progress;
            // Small integration steps keep long frames and offline simulation consistent.
            double remaining = dt;
            while (remaining > 0d)
            {
                double step = Math.Min(0.02d, remaining);
                if (HasReachedGoal) BeginCoast();
                if (RowingStopped && speed > 0d && coastDeceleration > 0d)
                    step = Math.Min(step, speed / coastDeceleration);
                double target = MaxSpeed * Math.Min(1d, power);
                double thrust = speed < target ? Acceleration * power : 0d;
                double next = RowingStopped
                    ? Math.Max(0d, speed - coastDeceleration * step)
                    : Math.Max(0d, speed + (thrust - Drag - WaterDrag * speed) * step);
                if (!RowingStopped && speed <= target) next = Math.Min(target, next);
                double advance = (speed + next) * 0.5d * step;
                if (!RowingStopped && distance < RouteLength && distance + advance >= RouteLength)
                {
                    // Split at the exact crossing so a fast frame cannot add distance beyond the bounded glide.
                    double toGoal = RouteLength - distance;
                    double atGoal = Math.Sqrt(Math.Max(0d, speed * speed + 2d * (next - speed) / step * toGoal));
                    double used = 2d * toGoal / (speed + atGoal);
                    distance = RouteLength; speed = atGoal;
                    remaining -= Math.Min(step, used);
                    BeginCoast();
                    continue;
                }
                distance += advance;
                speed = next;
                remaining -= step;
            }
            if (Progress != previous) OnProgressChanged?.Invoke(Progress);
        }

        /// <summary>Reveal/timeout disables thrust, but only dialogue pauses the coast clock.</summary>
        public void BeginCoast()
        {
            if (RowingStopped) return;
            RowingStopped = true;
            coastDeceleration = speed / CoastSeconds;
        }

        /// <summary>Forward-only completion used by the Editor/development F9 shortcut.</summary>
        public void CompleteRoute()
        {
            if (Paused || HasReachedGoal) return;
            distance = Math.Max(distance, RouteLength);
            OnProgressChanged?.Invoke(Progress);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
