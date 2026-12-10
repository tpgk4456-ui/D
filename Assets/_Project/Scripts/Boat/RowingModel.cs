using System;

namespace EyesOnTheLight.Boat
{
    public sealed class RowingModel
    {
        public const float HeadwindPerSecond = 0.02f;
        public const float PullScale = 0.05f;
        public const float DebugPullSpeed = 2f;
        private double progress;
        public bool Paused { get; set; }
        public float Efficiency { get; set; } = 1f;
        public event Action<float> OnProgressChanged;
        public float Progress => (float)progress;
        public bool HasReachedGoal { get; private set; }

        public RowingModel(float initialProgress = 0f) => SetProgress(initialProgress);

        public void Tick(float dt, float pullSpeed = 0f, bool keyboardDebug = false)
        {
            if (Paused || !IsPositiveFinite(dt)) return;
            double speed = IsPositiveFinite(pullSpeed) ? pullSpeed : 0d;
            if (keyboardDebug) speed += DebugPullSpeed;
            SetValue(progress + (speed * PullScale * Efficiency - HeadwindPerSecond) * dt);
        }

        // Separate pulls let multiple oars contribute without applying headwind more than once per frame.
        public void AddPull(float pullSpeed, float dt)
        {
            if (!Paused && IsPositiveFinite(dt) && IsPositiveFinite(pullSpeed))
                SetValue(progress + (double)pullSpeed * dt * PullScale * Efficiency);
        }

        public void PushBack(float amount = 0.1f)
        {
            if (!Paused && IsPositiveFinite(amount)) SetValue(progress - amount);
        }

        public void SetProgress(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            SetValue(value);
        }

        public void Reset() { progress = 0d; HasReachedGoal = false; }

        private void SetValue(double value)
        {
            double previous = progress;
            progress = Math.Max(0d, Math.Min(1d, value));
            if (progress >= 1d) HasReachedGoal = true;
            if (progress != previous) OnProgressChanged?.Invoke(Progress);
        }

        private static bool IsPositiveFinite(float value) => value > 0f && !float.IsInfinity(value);
    }
}
