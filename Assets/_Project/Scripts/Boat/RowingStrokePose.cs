using UnityEngine;

namespace EyesOnTheLight.Boat
{
    /// <summary>One judged stroke on the shared rhythm clock; retarget from the current pose.</summary>
    public sealed class RowingStrokePose
    {
        public const float Duration = 0.8f;
        private double started = double.NegativeInfinity;
        private float strength, fromLean, fromPull;
        public float Lean { get; private set; }
        public float Pull { get; private set; }
        public bool Active(double now) => now - started < Duration;
        public float IdleBlend(double now) => Smooth((float)(now - started - Duration) / 0.3f);
        public void Begin(double now, RowingGrade grade, float? currentLean = null, float? currentPull = null)
        {
            Sample(now);
            fromLean = currentLean ?? Lean; fromPull = currentPull ?? Pull; started = now;
            strength = grade == RowingGrade.Perfect ? 1f : grade == RowingGrade.Good ? 0.75f : 0.3f;
        }
        public void Sample(double now)
        {
            float age = (float)(now - started);
            if (age < 0.16f)
            {
                float t = Smooth(age / 0.16f);
                Lean = Mathf.Lerp(fromLean, 18f * strength, t);
                Pull = Mathf.Lerp(fromPull, -10f * strength, t);
            }
            else if (age < 0.5f)
            {
                float t = Smooth((age - 0.16f) / 0.34f);
                Lean = Mathf.Lerp(18f, -12f, t) * strength;
                Pull = Mathf.Lerp(-10f, 24f, t) * strength;
            }
            else if (age < Duration)
            {
                float t = Smooth((age - 0.5f) / 0.3f);
                Lean = Mathf.Lerp(-12f * strength, 0f, t);
                Pull = Mathf.Lerp(24f * strength, 0f, t);
            }
            else Lean = Pull = 0f;
        }
        public void Reset() { started = double.NegativeInfinity; Lean = Pull = 0f; }
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
