using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class SwingRowingModelTests
    {
        [TestCase(0f)]
        [TestCase(0.1f)]
        [TestCase(0.2f)]
        public void DeadZoneProducesNoPower(float speed) => Assert.That(SwingRowingModel.MapPower(speed, -speed), Is.Zero);

        [Test]
        public void OneHandCountsAndTwoHandsReachFullPowerInEitherDirection()
        {
            Assert.That(SwingRowingModel.MapPower(1.4f, 0f), Is.EqualTo(0.7f).Within(0.00001f));
            Assert.That(SwingRowingModel.MapPower(0f, -1.4f), Is.EqualTo(0.7f).Within(0.00001f));
            Assert.That(SwingRowingModel.MapPower(1.4f, -1.4f), Is.EqualTo(1f));
            Assert.That(SwingRowingModel.MapPower(-10f, 10f), Is.EqualTo(1f));
            Assert.That(SwingRowingModel.MapPower(0.8f, 0.8f), Is.EqualTo(0.5f).Within(0.00001f));
        }

        [Test]
        public void WindowAveragesAbsoluteVelocityBeforeMappingPower()
        {
            var model = new SwingRowingModel();
            model.Tick(0.2f, 1.4f, -1.4f);
            Assert.That(model.Tick(0.2f, -1.4f, 1.4f), Is.EqualTo(1f));
            // Half the 0.4 s window moving at 1.4 m/s, half at rest: mean 0.7 m/s.
            Assert.That(model.Tick(0.2f, 0f, 0f), Is.EqualTo(SwingRowingModel.MapPower(0.7f, 0.7f)).Within(0.00001f));
            Assert.That(model.Tick(0.4f, 0f, 0f), Is.EqualTo(0f).Within(0.00001f));
        }

        [Test]
        public void WindowIsTimeWeightedAcrossDifferentFrameLengths()
        {
            var model = new SwingRowingModel();
            model.Tick(0.1f, 1.4f, 1.4f);
            float power = model.Tick(0.3f, 0.6f, 0.6f);
            Assert.That(power, Is.EqualTo(SwingRowingModel.MapPower(0.8f, 0.8f)).Within(0.00001f));
        }

        [Test]
        public void TrackingLossAndPauseResetDiscardOldMotion()
        {
            var model = new SwingRowingModel();
            model.Tick(0.4f, 1.4f, 1.4f);
            Assert.That(model.Tick(0.02f, 100f, 1.4f, false, true), Is.EqualTo(0.7f).Within(0.00001f));
            Assert.That(model.Tick(0.02f, 100f, 100f, false, false), Is.Zero);
            Assert.That(model.Tick(0.02f, 0f, 0f), Is.Zero);
            model.Tick(0.4f, 1.4f, 1.4f); model.Reset();
            Assert.That(model.Tick(0.02f, 0f, 0f), Is.Zero);
        }

        [Test]
        public void InvalidValuesDoNotGeneratePower()
        {
            Assert.That(SwingRowingModel.MapPower(float.NaN, float.PositiveInfinity), Is.Zero);
            var model = new SwingRowingModel();
            Assert.That(model.Tick(float.NaN, 10f, 10f), Is.Zero);
            Assert.That(model.Tick(0.02f, float.NaN, float.NegativeInfinity), Is.Zero);
        }
    }
}
