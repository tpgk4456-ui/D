using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class ArmSwingModelTests
    {
        [TestCase(0f)]
        [TestCase(0.29f)]
        public void SpeedsBelowDeadzoneDoNotMove(float speed)
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(1f, speed, speed, false, 1f, false), Is.Zero);
            Assert.That(model.SwingSpeed, Is.Zero);
        }

        [Test]
        public void SpeedAtDeadzoneIsAccepted()
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(1f, 0.3f, 0.3f, false, 1f, false), Is.GreaterThan(0f));
        }

        [Test]
        public void AveragesHandSpeedsAndAppliesWalkScale()
        {
            var model = new ArmSwingModel();
            float speed = model.Tick(2f, 1f, 3f, false, 1f, false);
            Assert.That(model.SwingSpeed, Is.EqualTo(2f).Within(0.00001f));
            Assert.That(speed, Is.EqualTo(2.4f).Within(0.00001f));
        }

        [Test]
        public void SmoothsExponentiallyAndIndependentlyOfTickSize()
        {
            var single = new ArmSwingModel();
            var split = new ArmSwingModel();
            single.Tick(0.1f, 2f, 2f, false, 1f, false);
            split.Tick(0.05f, 2f, 2f, false, 1f, false);
            split.Tick(0.05f, 2f, 2f, false, 1f, false);
            Assert.That(single.SwingSpeed, Is.InRange(0.01f, 1.99f));
            Assert.That(split.SwingSpeed, Is.EqualTo(single.SwingSpeed).Within(0.00001f));
        }

        [Test]
        public void StoppedHandsDecayToRest()
        {
            var model = new ArmSwingModel();
            model.Tick(1f, 2f, 2f, false, 1f, false);
            Assert.That(model.Tick(1f, 0f, 0f, false, 1f, false), Is.Zero);
        }

        [TestCase(true, 1f, false)]
        [TestCase(false, 0f, false)]
        [TestCase(false, -0.1f, false)]
        [TestCase(false, 1f, true)]
        public void BlocksMovementWhenFocusedEmptyOrSinking(bool focused, float spring, bool sinking)
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(1f, 3f, 3f, focused, spring, sinking), Is.Zero);
            Assert.That(model.Tick(1f, 3f, 3f, focused, spring, sinking, true), Is.Zero);
        }

        [Test]
        public void KeyboardFallbackUsesOnePointFiveMetresPerSecondSwing()
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(0.01f, 0f, 0f, false, 0.5f, false, true),
                Is.EqualTo(1.5f * 1.2f).Within(0.00001f));
        }

        [Test]
        public void PositiveSpringAllowsWalking()
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(1f, 1f, 1f, false, 0.001f, false), Is.GreaterThan(0f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void NonPositiveTimeProducesNoMovement(float dt)
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(dt, 1f, 1f, false, 1f, false, true), Is.Zero);
            Assert.That(model.SwingSpeed, Is.Zero);
        }
    }
}
