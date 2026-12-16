using System;

namespace EyesOnTheLight
{
    public sealed class ArmSwingModel
    {
        public const float Deadzone = 0.3f;
        public const float DebugSwingSpeed = 1.5f;
        public const float DefaultWalkScale = 2.8f, MaximumSpeed = 4.5f;
        public const float DesktopSpeed = 4.2f;
        public float SwingSpeed { get; private set; }
        public float WalkScale { get; }
        public float Smoothing { get; }

        public ArmSwingModel(float walkScale = DefaultWalkScale, float smoothing = 12f)
        {
            if (walkScale < 0f) throw new ArgumentOutOfRangeException(nameof(walkScale));
            if (smoothing <= 0f) throw new ArgumentOutOfRangeException(nameof(smoothing));
            WalkScale = walkScale;
            Smoothing = smoothing;
        }

        /// <summary>Samples hand speeds in metres/second and returns permitted walking speed.</summary>
        public float Tick(float dt, float leftHandSpeed, float rightHandSpeed,
            float spring, bool sinking, bool keyboardDebug = false)
        {
            if (dt <= 0f) return 0f;
            float target = (Math.Max(0f, leftHandSpeed) + Math.Max(0f, rightHandSpeed)) * 0.5f;
            if (keyboardDebug) target = DebugSwingSpeed;
            target = Math.Min(target, WalkScale > 0f ? MaximumSpeed / WalkScale : 0f);
            if (target < Deadzone) target = 0f;
            float alpha = 1f - (float)Math.Exp(-Smoothing * dt);
            SwingSpeed += (target - SwingSpeed) * alpha;
            if (target == 0f && SwingSpeed < Deadzone) SwingSpeed = 0f;

            if (spring <= 0f || sinking) return 0f;
            return Math.Min(MaximumSpeed, SwingSpeed * WalkScale);
        }

        public void Reset() => SwingSpeed = 0f;
    }
}
