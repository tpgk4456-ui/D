using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class BodyPoseModelTests
    {
        [Test]
        public void UncalibratedPoseDoesNotReportDodges()
        {
            var model = new BodyPoseModel();
            model.Tick(-1f, -1f);
            Assert.That(model.IsCalibrated, Is.False);
            Assert.That(model.IsDucking, Is.False);
            Assert.That(model.IsLeaningLeft, Is.False);
            Assert.That(model.IsLeaningRight, Is.False);
        }

        [Test]
        public void CalibrationCapturesHeightAndCenter()
        {
            var model = new BodyPoseModel();
            model.Calibrate(1f, 1.75f);
            Assert.That(model.StandHeight, Is.EqualTo(1.75f));
            Assert.That(model.CenterX, Is.EqualTo(1f));
            Assert.That(model.LeanX, Is.Zero);
            Assert.That(model.IsDucking, Is.False);
        }

        [TestCase(1.59f, true)]
        [TestCase(1.6f, false)]
        [TestCase(1.61f, false)]
        public void DucksOnlyBelowEightyPercentOfCalibratedHeight(float height, bool expected)
        {
            var model = new BodyPoseModel();
            model.Calibrate(0f, 2f);
            model.Tick(0f, height);
            Assert.That(model.IsDucking, Is.EqualTo(expected));
        }

        [TestCase(0.74f, true, false)]
        [TestCase(0.75f, false, false)]
        [TestCase(1f, false, false)]
        [TestCase(1.25f, false, false)]
        [TestCase(1.26f, false, true)]
        public void LeansOnlyBeyondQuarterMetreFromCalibratedCenter(float x, bool left, bool right)
        {
            var model = new BodyPoseModel();
            model.Calibrate(1f, 2f);
            model.Tick(x, 2f);
            Assert.That(model.LeanX, Is.EqualTo(x - 1f).Within(0.00001f));
            Assert.That(model.IsLeaningLeft, Is.EqualTo(left));
            Assert.That(model.IsLeaningRight, Is.EqualTo(right));
        }

        [Test]
        public void RecalibrationClearsOldDuckAndLean()
        {
            var model = new BodyPoseModel();
            model.Calibrate(0f, 2f);
            model.Tick(-0.5f, 1f);
            Assert.That(model.IsDucking && model.IsLeaningLeft, Is.True);
            model.Calibrate(-0.5f, 1f);
            Assert.That(model.LeanX, Is.Zero);
            Assert.That(model.IsDucking, Is.False);
            Assert.That(model.IsLeaningLeft, Is.False);
        }
    }
}
