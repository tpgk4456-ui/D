using UnityEngine;

namespace EyesOnTheLight
{
    /// <summary>Measures upright, settled tracking poses without including any presentation lift.</summary>
    public sealed class EyeHeightModel
    {
        public float TargetHeight { get; set; }
        public bool HasMeasurement { get; private set; }
        public float MeasuredHeight { get; private set; }
        public bool IsStable { get; private set; }
        private float minimum, maximum, elapsed;
        private double sum;
        private int samples;

        // Tolerate float representation of the 0.12 m boundary.
        public float Lift => !HasMeasurement || Mathf.Abs(TargetHeight - MeasuredHeight) <= 0.12f + 0.000001f
            ? 0f : Mathf.Clamp(TargetHeight - MeasuredHeight, 0f, 0.9f);

        public EyeHeightModel(float targetHeight, float? acceptedHeight = null)
        {
            TargetHeight = targetHeight;
            if (acceptedHeight.HasValue)
            {
                HasMeasurement = true;
                MeasuredHeight = acceptedHeight.Value;
            }
        }

        /// <returns>True only when a stable measurement is first accepted or replaced.</returns>
        public bool Tick(float dt, float headHeight, float headUpY, bool tracked, bool allowRemeasure)
        {
            if (!tracked || !(headUpY > 0.8f) || !(headHeight >= 0.7f && headHeight <= 2.2f)
                || !(dt > 0f) || float.IsInfinity(dt))
            {
                RestartWindow();
                return false;
            }

            if (samples == 0 || Mathf.Max(maximum, headHeight) - Mathf.Min(minimum, headHeight) > 0.06f)
            {
                RestartWindow();
                minimum = maximum = headHeight;
            }
            minimum = Mathf.Min(minimum, headHeight);
            maximum = Mathf.Max(maximum, headHeight);
            sum += headHeight;
            samples++;
            // The first sample establishes the start; it does not prove the preceding dt was stable.
            if (samples > 1) elapsed += dt;
            IsStable = elapsed >= 0.6f;
            if (!IsStable) return false;

            float measured = (float)(sum / samples);
            if (HasMeasurement && (!allowRemeasure || Mathf.Abs(measured - MeasuredHeight) <= 0.15f)) return false;
            MeasuredHeight = measured;
            HasMeasurement = true;
            return true;
        }

        private void RestartWindow()
        {
            samples = 0;
            elapsed = 0f;
            sum = 0;
            IsStable = false;
        }
    }
}
