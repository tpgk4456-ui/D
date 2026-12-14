using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class ObstacleJudgeTests
    {
        private static PoseSample Sample(float time, float lean = 0f, float height = 1.7f, bool tracked = true) =>
            new PoseSample { time = time, head = new Vector3(lean, height, 0), lean = lean,
                headTracked = tracked, leftTracked = tracked, rightTracked = tracked };

        private static PoseHistory History(System.Func<float, PoseSample> sample, float end = 0.6f)
        {
            var history = new PoseHistory();
            for (int i = 0; i <= Mathf.RoundToInt(end * 100); i++) history.Add(sample(i / 100f));
            return history;
        }

        [Test]
        public void FastHandCrossesDebrisBetweenFramesEvenWhenBothEndpointsMiss()
        {
            Vector3 a = Vector3.left, b = Vector3.right;
            Assert.That(a.magnitude, Is.GreaterThan(0.5f));
            Assert.That(b.magnitude, Is.GreaterThan(0.5f));
            Assert.That(ObstacleJudge.JudgeHand(a, b, Vector3.zero, Vector3.back * 0.1f,
                0.225f, Vector3.right * 20f), Is.EqualTo(HandContact.Deflect));
        }

        [Test]
        public void MovingDebrisCrossesStationaryHandAndCountsAsSoftBlock()
        {
            Assert.That(ObstacleJudge.JudgeHand(Vector3.zero, Vector3.zero, Vector3.forward,
                Vector3.back, 0.225f, Vector3.right * 0.5f), Is.EqualTo(HandContact.Block));
        }

        [Test]
        public void SwingClearlyMovingWithDebrisIsRejected()
        {
            Assert.That(ObstacleJudge.JudgeHand(Vector3.zero, Vector3.right * 0.1f,
                Vector3.zero, Vector3.right, 0.225f, Vector3.right * 2), Is.EqualTo(HandContact.None));
        }

        [Test]
        public void SweptHeadDetectsDebrisPassingCompletelyThroughIt()
        {
            Assert.That(ObstacleJudge.SweepClearance(Vector3.zero, Vector3.right * 0.1f,
                ObstacleJudge.HeadRadius, Vector3.forward * 2, Vector3.back * 2, 0.18f), Is.LessThan(0f));
            Assert.That(ObstacleJudge.SweepClearance(Vector3.zero, Vector3.zero,
                0.12f, Vector3.right, Vector3.right + Vector3.forward, 0.18f), Is.GreaterThan(0f));
        }

        [Test]
        public void SegmentGeometryHandlesCrossingParallelAndDegenerateCapsules()
        {
            Assert.That(ObstacleJudge.SegmentDistance(Vector3.left, Vector3.right, Vector3.back,
                Vector3.forward), Is.Zero.Within(0.00001f));
            Assert.That(ObstacleJudge.SegmentDistance(Vector3.zero, Vector3.right, Vector3.up,
                Vector3.up + Vector3.right), Is.EqualTo(1f).Within(0.00001f));
            Assert.That(ObstacleJudge.CapsuleSegment(Vector3.zero, Vector3.zero, 0.2f,
                Vector3.left, Vector3.right), Is.True);
            Assert.That(ObstacleJudge.SegmentSphere(Vector3.zero, Vector3.zero, Vector3.zero, 0.1f), Is.True);
        }

        [TestCase(0.21f, true)]
        [TestCase(0.12f, false)]
        public void SideWaveUsesSeventyOrFortyPercentOfTimeWindow(float safeTime, bool dodged)
        {
            var history = History(t => Sample(t, t >= 0.1f && t < 0.1f + safeTime - 0.00001f ? 0.2f : 0f));
            var result = ObstacleJudge.SideWave(history, 0.3f, ObstacleSide.Left);
            Assert.That(result.trackingLost, Is.False);
            Assert.That(result.dodged, Is.EqualTo(dodged));
            Assert.That(result.safeFraction, Is.EqualTo(safeTime / 0.3f).Within(0.0001f));
        }

        [Test]
        public void SideWaveHysteresisHoldsUntilReleasedAndRespectsSafeSide()
        {
            Assert.That(ObstacleJudge.LeanState(false, 0.17f), Is.False);
            Assert.That(ObstacleJudge.LeanState(false, 0.18f), Is.True);
            Assert.That(ObstacleJudge.LeanState(true, 0.12f), Is.True);
            Assert.That(ObstacleJudge.LeanState(true, 0.119f), Is.False);
            var history = History(t => Sample(t, t < 0.15f ? -0.2f : -0.14f));
            Assert.That(ObstacleJudge.SideWave(history, 0.3f, ObstacleSide.Right).dodged, Is.True);
            Assert.That(ObstacleJudge.SideWave(history, 0.3f, ObstacleSide.Left).dodged, Is.False);
        }

        [TestCase(0.05f, true)]
        [TestCase(0.20f, false)]
        public void WallToleratesBriefPopUpButRejectsSustainedViolation(float popTime, bool dodged)
        {
            var history = History(t => Sample(t, height: t >= 0.2f && t < 0.2f + popTime - 0.00001f ? 1.7f : 1.2f));
            var result = ObstacleJudge.Wall(history, 0f, 0.6f, 1.4f);
            Assert.That(result.dodged, Is.EqualTo(dodged));
            Assert.That(result.longestViolation, Is.EqualTo(popTime).Within(0.0001f));
        }

        [Test]
        public void WallGraceAndOutsideCrossingDoNotPunishLateDuck()
        {
            var history = History(t => Sample(t, height: t < 0.2f || t >= 0.5f ? 1.7f : 1.2f));
            Assert.That(ObstacleJudge.Wall(history, 0.1f, 0.5f, 1.4f).dodged, Is.True);
        }

        [Test]
        public void WallRejectsCumulativeViolationsEvenWhenEachRunIsShort()
        {
            var history = History(t => Sample(t, height: (t >= 0.2f && t < 0.29f) ||
                (t >= 0.4f && t < 0.49f) ? 1.7f : 1.2f));
            var result = ObstacleJudge.Wall(history, 0f, 0.6f, 1.4f);
            Assert.That(result.longestViolation, Is.LessThan(0.12f));
            Assert.That(result.dodged, Is.False);
        }

        [TestCase(0.21f, false)]
        [TestCase(0.29f, true)]
        [TestCase(0.34f, true)]
        [TestCase(0.41f, false)]
        public void LightningUsesBestDistanceOnlyInsideStrikeWindow(float escapeTime, bool dodge)
        {
            var history = History(t => Sample(t, Mathf.Abs(t - escapeTime) < 0.001f ? 1.1f : 0f));
            Assert.That(ObstacleJudge.Lightning(history, 0.35f, Vector3.zero, 1.2f).dodged, Is.EqualTo(dodge));
        }

        [Test]
        public void LightningCountsEscapeAtEndBoundary()
        {
            var history = History(t => Sample(t, t >= 0.4f ? 1.1f : 0f));
            Assert.That(ObstacleJudge.Lightning(history, 0.35f, Vector3.zero, 1.2f).dodged, Is.True);
        }

        [Test]
        public void AllWindowsFavorPlayerOnTrackingLossOrMissingHistory()
        {
            foreach (var history in new[] { new PoseHistory(), History(t => Sample(t, tracked: Mathf.Abs(t - 0.3f) > 0.001f)) })
            {
                Assert.That(ObstacleJudge.SideWave(history, 0.3f, ObstacleSide.Left).dodged, Is.True);
                Assert.That(ObstacleJudge.Wall(history, 0f, 0.6f, 1.4f).dodged, Is.True);
                Assert.That(ObstacleJudge.Lightning(history, 0.3f, Vector3.zero, 1.2f).dodged, Is.True);
            }
        }

        [Test]
        public void LostTrackingOutsideWindowDoesNotGrantDodge()
        {
            var history = History(t => Sample(t, tracked: t > 0.05f));
            Assert.That(ObstacleJudge.SideWave(history, 0.3f, ObstacleSide.Left).dodged, Is.False);
        }

        [Test]
        public void FilterConvergesWithoutOvershootAndIsFrameRateIndependent()
        {
            float fine = 0f, coarse = 0f;
            for (int i = 0; i < 100; i++) fine = PoseHistory.SmoothLean(fine, 0.3f, 0.001f);
            for (int i = 0; i < 10; i++) coarse = PoseHistory.SmoothLean(coarse, 0.3f, 0.01f);
            Assert.That(fine, Is.EqualTo(coarse).Within(0.00001f));
            Assert.That(fine, Is.InRange(0.27f, 0.3f));
            Assert.That(PoseHistory.SmoothLean(0.2f, 0.3f, 0f), Is.EqualTo(0.2f));
        }

        [Test]
        public void VelocityUsesFiveIntervalsWithVariableFrameTimesAndRecentPeakExpires()
        {
            var history = new PoseHistory();
            foreach (float t in new[] { 0f, 0.01f, 0.03f, 0.04f, 0.08f, 0.1f })
            {
                var pose = Sample(t); pose.left = Vector3.right * t * 2f; history.Add(pose);
            }
            Assert.That(history.Velocity(true, 5).x, Is.EqualTo(2f).Within(0.00001f));
            Assert.That(history.PeakVelocity(true).x, Is.EqualTo(2f).Within(0.00001f));
            for (int i = 11; i <= 50; i++)
            { var pose = Sample(i * 0.01f); pose.left = Vector3.right * 0.2f; history.Add(pose); }
            Assert.That(history.PeakVelocity(true), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void HistoryWrapsRetainsOneSecondAndRejectsReversedTime()
        {
            var history = new PoseHistory();
            for (int i = 0; i < 2000; i++) history.Add(Sample(i * 0.002f));
            Assert.That(history.Count, Is.LessThanOrEqualTo(PoseHistory.Capacity));
            Assert.That(history[0].time, Is.LessThanOrEqualTo(3.998f - PoseHistory.Duration));
            int count = history.Count;
            history.Add(Sample(history[history.Count - 1].time));
            Assert.That(history.Count, Is.EqualTo(count));
            Assert.Throws<System.ArgumentException>(() => history.Add(Sample(0f)));
        }
    }
}
