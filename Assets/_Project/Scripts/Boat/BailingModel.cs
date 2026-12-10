using System;

namespace EyesOnTheLight.Boat
{
    public sealed class BailingModel
    {
        public const float RisePerSecond = 0.012f, TossAmount = 0.15f, MissionStartLevel = 0.75f;
        private double level;
        public float Level => (float)level;
        public bool Filled { get; private set; }
        public float Efficiency => (float)(1d - 0.35d * Math.Max(0d, level - 0.3d) / 0.7d);
        public BailingModel(float initialLevel = 0f) => SetLevel(initialLevel);
        public void SetLevel(float value)
        {
            if (!float.IsNaN(value) && !float.IsInfinity(value)) level = Math.Max(0d, Math.Min(1d, value));
        }
        public void Tick(float dt, bool paused = false)
        {
            if (!paused && dt > 0f && !float.IsInfinity(dt)) level = Math.Min(1d, level + dt * (double)RisePerSecond);
        }
        public bool Fill()
        {
            if (Filled || level <= 0d) return false;
            Filled = true;
            return true;
        }
        public bool Toss()
        {
            if (!Filled) return false;
            Filled = false;
            level = Math.Max(0d, level - TossAmount);
            return true;
        }
    }
}
