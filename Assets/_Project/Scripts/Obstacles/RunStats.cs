using System;
using System.Collections.Generic;

namespace EyesOnTheLight.Obstacles
{
    public sealed class RunStats : IDisposable
    {
        public static RunStats Current { get; private set; } = new RunStats();
        public float Time => (float)elapsed;
        public int Rescues { get; private set; }
        public bool IsTimerRunning { get; private set; } = true;
        public IReadOnlyDictionary<ObstacleType, int> HitsPerType => hits;
        public IReadOnlyDictionary<ObstacleType, int> DodgesPerType => dodges;
        private double elapsed;
        private readonly Dictionary<ObstacleType, int> hits = new Dictionary<ObstacleType, int>();
        private readonly Dictionary<ObstacleType, int> dodges = new Dictionary<ObstacleType, int>();
        private SinkRescueController sinkController;
        private bool subscribed;

        public RunStats()
        {
            foreach (ObstacleType type in Enum.GetValues(typeof(ObstacleType)))
            {
                hits[type] = 0;
                dodges[type] = 0;
            }
        }

        public static RunStats Reset(SinkRescueController sink = null)
        {
            Current.Dispose();
            Current = new RunStats();
            Current.AttachSink(sink);
            return Current;
        }

        // The run starts in the boat; the rescue controller belongs to the next scene.
        public void AttachSink(SinkRescueController sink)
        {
            if (!subscribed)
            {
                ObstacleEvents.OnHit += RecordHit;
                ObstacleEvents.OnDodged += RecordDodge;
                subscribed = true;
            }
            if (sinkController != null) sinkController.OnRescued.RemoveListener(RecordRescue);
            sinkController = sink;
            if (sinkController != null) sinkController.OnRescued.AddListener(RecordRescue);
        }

        public void StopTimer() => IsTimerRunning = false;

        public void Tick(float dt)
        {
            if (IsTimerRunning && dt > 0f && !float.IsInfinity(dt)) elapsed += dt;
        }

        public void RecordHit(ObstacleType type) => hits[type]++;
        public void RecordDodge(ObstacleType type) => dodges[type]++;
        public void RecordRescue() => Rescues++;
        public int GetStarRating() => CalculateStarRating(Time, Rescues);

        public static int CalculateStarRating(float time, int rescues)
        {
            if (time <= 300f && rescues == 0) return 3;
            return rescues <= 2 ? 2 : 1;
        }

        public void Dispose()
        {
            if (subscribed)
            {
                ObstacleEvents.OnHit -= RecordHit;
                ObstacleEvents.OnDodged -= RecordDodge;
            }
            if (sinkController != null) sinkController.OnRescued.RemoveListener(RecordRescue);
            sinkController = null;
            subscribed = false;
        }
    }
}
