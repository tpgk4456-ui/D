using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class RowingStrokePoseTests
    {
        [TestCase(RowingGrade.Perfect, 18f, 24f)]
        [TestCase(RowingGrade.Good, 13.5f, 18f)]
        [TestCase(RowingGrade.OffBeat, 5.4f, 7.2f)]
        public void CatchDriveAndRecoveryHaveGradedStrength(RowingGrade grade, float catchLean, float drivePull)
        {
            var pose = new RowingStrokePose(); pose.Begin(2d, grade);
            pose.Sample(2.16d); Assert.That(pose.Lean, Is.EqualTo(catchLean).Within(0.001f));
            pose.Sample(2.5d); Assert.That(pose.Pull, Is.EqualTo(drivePull).Within(0.001f));
            pose.Sample(2.81d); Assert.That(pose.Lean, Is.Zero); Assert.That(pose.Pull, Is.Zero);
            Assert.That(pose.Active(2.81d), Is.False);
        }

        [Test]
        public void RetargetingDuringDriveKeepsTheCurrentPoseAndIdleReturnsGradually()
        {
            var pose = new RowingStrokePose(); pose.Begin(1.5d, RowingGrade.Perfect); pose.Sample(1.95d);
            float lean = pose.Lean, pull = pose.Pull;
            pose.Begin(1.95d, RowingGrade.OffBeat); pose.Sample(1.95d);
            Assert.That(pose.Lean, Is.EqualTo(lean)); Assert.That(pose.Pull, Is.EqualTo(pull));
            pose.Sample(2.76d);
            Assert.That(pose.Lean, Is.Zero); Assert.That(pose.Pull, Is.Zero);
            Assert.That(pose.IdleBlend(2.76d), Is.LessThan(0.01f));
            Assert.That(pose.IdleBlend(3.06d), Is.EqualTo(1f));
            pose.Begin(3.1d, RowingGrade.Good, 0.4f, 0f); pose.Sample(3.1d);
            Assert.That(pose.Lean, Is.EqualTo(0.4f), "A stroke from idle keeps the rendered starting lean");
        }
    }
}
