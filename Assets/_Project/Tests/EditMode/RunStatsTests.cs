using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class RunStatsTests
    {
        [TearDown]
        public void TearDown() => RunStats.Current.Dispose();

        [Test]
        public void ResetClearsCountersAndUnsubscribesPreviousRun()
        {
            RunStats first = RunStats.Reset();
            first.Tick(12f);
            ObstacleEvents.Hit(ObstacleType.Lightning);
            ObstacleEvents.Dodged(ObstacleType.FlyingDebris);
            first.RecordRescue();
            RunStats second = RunStats.Reset();
            Assert.That(second.Time, Is.Zero);
            Assert.That(second.Rescues, Is.Zero);
            Assert.That(second.HitsPerType[ObstacleType.Lightning], Is.Zero);
            Assert.That(second.DodgesPerType[ObstacleType.FlyingDebris], Is.Zero);
            ObstacleEvents.Hit(ObstacleType.Lightning);
            Assert.That(first.HitsPerType[ObstacleType.Lightning], Is.EqualTo(1));
            Assert.That(second.HitsPerType[ObstacleType.Lightning], Is.EqualTo(1));
            second.Dispose();
            ObstacleEvents.Hit(ObstacleType.Lightning);
            Assert.That(second.HitsPerType[ObstacleType.Lightning], Is.EqualTo(1));
        }

        [Test]
        public void StatsSubscribeToRescueEventAndRemoveListenerOnResetAndDispose()
        {
            var root = new GameObject("Rescue source");
            try
            {
                var sink = root.AddComponent<SinkRescueController>();
                RunStats first = RunStats.Reset(sink);
                sink.OnRescued.Invoke();
                Assert.That(first.Rescues, Is.EqualTo(1));
                RunStats second = RunStats.Reset(sink);
                sink.OnRescued.Invoke();
                Assert.That(first.Rescues, Is.EqualTo(1));
                Assert.That(second.Rescues, Is.EqualTo(1));
                second.Dispose();
                sink.OnRescued.Invoke();
                Assert.That(second.Rescues, Is.EqualTo(1));
            }
            finally
            {
                RunStats.Current.Dispose();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void InstanceRatingUsesAccumulatedTimeAndRescues()
        {
            var stats = new RunStats();
            stats.Tick(-100f);
            stats.Tick(300f);
            Assert.That(stats.Time, Is.EqualTo(300f));
            Assert.That(stats.GetStarRating(), Is.EqualTo(3));
            stats.Tick(0.1f);
            Assert.That(stats.GetStarRating(), Is.EqualTo(2));
            stats.RecordRescue();
            stats.RecordRescue();
            stats.RecordRescue();
            Assert.That(stats.GetStarRating(), Is.EqualTo(1));
        }

        [Test]
        public void StoppedTimerPreservesResultTimeAndResetStartsANewTimer()
        {
            RunStats stats = RunStats.Reset();
            stats.Tick(185f);
            stats.StopTimer();
            stats.Tick(60f);
            Assert.That(stats.Time, Is.EqualTo(185f));
            Assert.That(stats.IsTimerRunning, Is.False);
            Assert.That(RunStats.Reset().IsTimerRunning, Is.True);
        }

        [Test]
        public void AttachingNextScenesRescueControllerPreservesRunAndAvoidsDuplicateListeners()
        {
            var root = new GameObject("Next scene rescue source");
            try
            {
                RunStats stats = RunStats.Reset();
                stats.Tick(25f);
                var sink = root.AddComponent<SinkRescueController>();
                stats.AttachSink(sink);
                stats.AttachSink(sink);
                sink.OnRescued.Invoke();
                ObstacleEvents.Hit(ObstacleType.Lightning);
                Assert.That(stats.Time, Is.EqualTo(25f));
                Assert.That(stats.Rescues, Is.EqualTo(1));
                Assert.That(stats.HitsPerType[ObstacleType.Lightning], Is.EqualTo(1));
            }
            finally { RunStats.Current.Dispose(); Object.DestroyImmediate(root); }
        }
    }
}
