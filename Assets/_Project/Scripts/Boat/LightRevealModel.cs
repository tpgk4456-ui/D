using System;

namespace EyesOnTheLight.Boat
{
    public sealed class LightRevealModel
    {
        public const float FadeSeconds = 7f, ApproachSeconds = 14f, StartDistance = 120f, StopDistance = 60f;
        /// <summary>Degrees off the bow (left), so the mast never hides the figure from the player's seat.</summary>
        public const float BearingDegrees = -5.5f;
        private double elapsed;
        public float Brightness => Smooth((float)(elapsed / FadeSeconds));
        public float Approach => Smooth((float)((elapsed - FadeSeconds) / ApproachSeconds));
        public float FigureOpacity => Smooth((Approach - 0.55f) / 0.45f);
        public float Distance => StartDistance + (StopDistance - StartDistance) * Approach;
        public bool Arrived => elapsed >= FadeSeconds + ApproachSeconds;
        public void Tick(float dt, bool paused = false)
        {
            if (!paused && dt > 0f && !float.IsNaN(dt) && !float.IsInfinity(dt)) elapsed += dt;
        }
        private static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }
    }
}
