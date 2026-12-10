using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class ObstacleRuleTests
    {
        [TestCase(ObstacleSide.Left, 0.26f, true)]
        [TestCase(ObstacleSide.Left, 0.25f, false)]
        [TestCase(ObstacleSide.Left, -0.4f, false)]
        [TestCase(ObstacleSide.Left, 0f, false)]
        [TestCase(ObstacleSide.Right, -0.26f, true)]
        [TestCase(ObstacleSide.Right, -0.25f, false)]
        [TestCase(ObstacleSide.Right, 0.4f, false)]
        [TestCase(ObstacleSide.Right, 0f, false)]
        [TestCase(ObstacleSide.Front, 1f, false)]
        public void SideWaveRequiresStrictLeanAwayFromOrigin(ObstacleSide side, float lean, bool expected)
        {
            Assert.That(SideWave.CanDodge(lean, side), Is.EqualTo(expected));
        }

        [TestCase(0f, 0f, false)]
        [TestCase(1.19f, 0f, false)]
        [TestCase(1.2f, 0f, false)]
        [TestCase(1.21f, 0f, true)]
        [TestCase(-1.21f, 0f, true)]
        [TestCase(0f, 1.21f, true)]
        [TestCase(0.9f, 0.9f, true)]
        public void LightningUsesStrictHorizontalDistanceFromRing(float x, float z, bool expected)
        {
            Vector3 centre = Vector3.zero;
            Assert.That(Lightning.CanDodge(centre + new Vector3(x, 100f, z), centre, 1.2f), Is.EqualTo(expected));
        }

        [TestCase(1.5f, 2f, false)]
        [TestCase(2f, 2f, false)]
        [TestCase(2.01f, 2f, true)]
        public void LightningUsesConfiguredRadius(float distance, float radius, bool expected)
        {
            Assert.That(Lightning.CanDodge(Vector3.forward * distance, Vector3.zero, radius), Is.EqualTo(expected));
        }

        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, false)]
        public void WaveWallAccumulatesEveryDuckSample(bool previous, bool current, bool expected)
        {
            Assert.That(WaveWall.CanDodge(previous, current), Is.EqualTo(expected));
        }

        [Test]
        public void WaveWallFailsAfterStandingUpInMiddleEvenIfDuckingAtBothEnds()
        {
            bool result = true;
            foreach (bool sample in new[] { true, true, false, true, true })
                result = WaveWall.CanDodge(result, sample);
            Assert.That(result, Is.False);
        }

        [Test]
        public void WaveWallAcceptsDuckingThroughoutWindow()
        {
            bool result = true;
            for (int i = 0; i < 90; i++) result = WaveWall.CanDodge(result, true);
            Assert.That(result, Is.True);
        }

        [TestCase(-1f, false)]
        [TestCase(0f, false)]
        [TestCase(1.49f, false)]
        [TestCase(1.5f, true)]
        [TestCase(2f, true)]
        public void FlyingDebrisDeflectionIncludesSpeedThreshold(float speed, bool expected)
        {
            Assert.That(FlyingDebris.CanDeflect(speed), Is.EqualTo(expected));
        }

        [TestCase(-2f, false)]
        [TestCase(0f, false)]
        [TestCase(1f, false)]
        [TestCase(1.01f, true)]
        public void FloatingDebrisCompletesOnlyAfterPassingIt(float forwardDistance, bool expected)
        {
            Assert.That(FloatingDebris.HasPassed(new Vector3(5f, 3f, forwardDistance), Vector3.zero,
                Vector3.forward, 1f), Is.EqualTo(expected));
        }

        [TestCase(240f, 0, 3)]
        [TestCase(300f, 0, 3)]
        [TestCase(300.01f, 0, 2)]
        [TestCase(240f, 1, 2)]
        [TestCase(240f, 2, 2)]
        [TestCase(500f, 2, 2)]
        [TestCase(240f, 3, 1)]
        [TestCase(500f, 10, 1)]
        public void RunStatsStarsUseTimeAndRescues(float time, int rescues, int expected)
        {
            Assert.That(RunStats.CalculateStarRating(time, rescues), Is.EqualTo(expected));
        }
    }
}
