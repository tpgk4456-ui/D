using System;

namespace EyesOnTheLight
{
    public sealed class WindUpModel
    {
        public const float InvulnerabilityDuration = 1f;
        private float invulnerabilityRemaining;
        private double spring = 1d;

        public float WindTime { get; }
        public float HoldTime { get; }
        public float Spring => (float)spring;
        public bool IsEmpty => spring <= 0d;
        public bool IsInvulnerable => invulnerabilityRemaining > 0.000001f;

        public WindUpModel(float windTime = 2f, float holdTime = 8f)
        {
            if (windTime <= 0f) throw new ArgumentOutOfRangeException(nameof(windTime));
            if (holdTime <= 0f) throw new ArgumentOutOfRangeException(nameof(holdTime));
            WindTime = windTime;
            HoldTime = holdTime;
        }

        public void Tick(float dt, bool focused, bool fearLook)
        {
            if (dt <= 0f) return;
            invulnerabilityRemaining = Math.Max(0f, invulnerabilityRemaining - dt);
            // Keep accumulation in double precision so frame-sized ticks reach the endpoints on time.
            double change = focused ? (double)dt / WindTime : -(double)dt / HoldTime * (fearLook ? 2d : 1d);
            spring = Math.Max(0d, Math.Min(1d, spring + change));
        }

        /// <returns>True only when this hit is accepted.</returns>
        public bool Hit(float amount)
        {
            if (amount <= 0f || IsInvulnerable) return false;
            spring = Math.Max(0d, spring - amount);
            invulnerabilityRemaining = InvulnerabilityDuration;
            return true;
        }

        public void SetSpring(float value)
        {
            spring = Math.Max(0d, Math.Min(1d, value));
        }
    }
}
