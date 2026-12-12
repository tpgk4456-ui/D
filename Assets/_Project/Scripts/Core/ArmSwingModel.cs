using System;

namespace EyesOnTheLight
{
    public sealed class ArmSwingModel
    {
        public const float Deadzone = 0.3f;
        public const float DebugSwingSpeed = 1.5f;
        public float SwingSpeed { get; private set; }
        public float WalkScale { get; }
        public float Smoothing { get; }

        public ArmSwingModel(float walkScale = 1.2f, float smoothing = 10f)
        {
            if (walkScale < 0f) throw new ArgumentOutOfRangeException(nameof(walkScale));
            if (smoothing <= 0f) throw new ArgumentOutOfRangeException(nameof(smoothing));
            WalkScale = walkScale;
            Smoothing = smoothing;
        }

        /// <summary>Samples hand speeds in metres/second and returns permitted walking speed.</summary>
        public float Tick(float dt, float leftHandSpeed, float rightHandSpeed,
            bool focused, float spring, bool sinking, bool keyboardDebug = false)
        {
            if (dt <= 0f) return 0f;
            float target = (Math.Max(0f, leftHandSpeed) + Math.Max(0f, rightHandSpeed)) * 0.5f;
            if (target < Deadzone) target = 0f;
            float alpha = 1f - (float)Math.Exp(-Smoothing * dt);
            SwingSpeed += (target - SwingSpeed) * alpha;
            if (target == 0f && SwingSpeed < Deadzone) SwingSpeed = 0f;

            if (focused || spring <= 0f || sinking) return 0f;
            return (keyboardDebug ? DebugSwingSpeed : SwingSpeed) * WalkScale;
        }

        public void Reset() => SwingSpeed = 0f;
    }
}
