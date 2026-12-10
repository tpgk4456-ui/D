using System;

namespace EyesOnTheLight
{
    public enum SinkRescueState { Walking, Sinking, Rescuing }

    public sealed class SinkRescueModel
    {
        private readonly WindUpModel windUp;
        private float rescueStartDepth;
        private double rescueElapsed;

        public SinkRescueState State { get; private set; } = SinkRescueState.Walking;
        public float Depth { get; private set; }
        public float MaxDepth { get; }
        public float SinkSpeed { get; }
        public float RescueDuration { get; }
        public float RescueProgress { get; private set; }
        public int RescueCount { get; private set; }
        // Both non-walking states must block locomotion.
        public bool IsSinking => State != SinkRescueState.Walking;

        public SinkRescueModel(WindUpModel windUp, float maxDepth = 1.2f,
            float sinkSpeed = 0.4f, float rescueDuration = 1.5f)
        {
            this.windUp = windUp ?? throw new ArgumentNullException(nameof(windUp));
            if (maxDepth <= 0f) throw new ArgumentOutOfRangeException(nameof(maxDepth));
            if (sinkSpeed <= 0f) throw new ArgumentOutOfRangeException(nameof(sinkSpeed));
            if (rescueDuration <= 0f) throw new ArgumentOutOfRangeException(nameof(rescueDuration));
            MaxDepth = maxDepth;
            SinkSpeed = sinkSpeed;
            RescueDuration = rescueDuration;
        }

        public void BeginSinking()
        {
            if (State != SinkRescueState.Walking || !windUp.IsEmpty) return;
            State = SinkRescueState.Sinking;
            RescueProgress = 0f;
        }

        /// <returns>True once, on completion of each rescue.</returns>
        public bool Tick(float dt, bool focused)
        {
            dt = Math.Max(0f, dt);
            BeginSinking();
            if (State == SinkRescueState.Sinking)
            {
                if (focused)
                {
                    State = SinkRescueState.Rescuing;
                    rescueStartDepth = Depth;
                    rescueElapsed = 0f;
                }
                else Depth = Math.Min(MaxDepth, Depth + SinkSpeed * dt);
                return false;
            }
            if (State != SinkRescueState.Rescuing) return false;

            rescueElapsed += dt;
            RescueProgress = (float)Math.Min(1d, rescueElapsed / RescueDuration);
            Depth = rescueStartDepth * (1f - RescueProgress);
            if (RescueProgress < 1f) return false;
            State = SinkRescueState.Walking;
            windUp.SetSpring(0.5f);
            RescueCount++;
            return true;
        }
    }
}
