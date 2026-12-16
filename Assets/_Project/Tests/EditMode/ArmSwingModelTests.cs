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
            Assert.That(model.Tick(1f, speed, speed, 1f, false), Is.Zero);
            Assert.That(model.SwingSpeed, Is.Zero);
        }

        [Test]
        public void SpeedAtDeadzoneIsAccepted()
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(1f, 0.3f, 0.3f, 1f, false), Is.GreaterThan(0f));
        }

        [Test]
        public void AveragesHandSpeedsAndAppliesWalkScale()
        {
            var model = new ArmSwingModel(1.2f);
            float speed = model.Tick(2f, 1f, 3f, 1f, false);
            Assert.That(model.SwingSpeed, Is.EqualTo(2f).Within(0.00001f));
            Assert.That(speed, Is.EqualTo(2.4f).Within(0.00001f));
        }

        [Test]
        public void SmoothsExponentiallyAndIndependentlyOfTickSize()
        {
            var single = new ArmSwingModel();
            var split = new ArmSwingModel();
            single.Tick(0.1f, 2f, 2f, 1f, false);
            split.Tick(0.05f, 2f, 2f, 1f, false);
            split.Tick(0.05f, 2f, 2f, 1f, false);
            Assert.That(single.SwingSpeed, Is.InRange(0.01f, 1.99f));
            Assert.That(split.SwingSpeed, Is.EqualTo(single.SwingSpeed).Within(0.00001f));
        }

        [Test]
        public void StoppedHandsDecayToRest()
        {
            var model = new ArmSwingModel();
            model.Tick(1f, 2f, 2f, 1f, false);
            Assert.That(model.Tick(1f, 0f, 0f, 1f, false), Is.Zero);
        }

        [TestCase(0f, false)]
        [TestCase(-0.1f, false)]
        [TestCase(1f, true)]
        public void BlocksMovementWhenEmptyOrSinking(float spring, bool sinking)
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(1f, 3f, 3f, spring, sinking), Is.Zero);
            Assert.That(model.Tick(1f, 3f, 3f, spring, sinking, true), Is.Zero);
        }

        [Test]
        public void DesktopAndHandsShareTuningAndReachFourPointTwoAfterShortRamp()
        {
            var keyboard = new ArmSwingModel();
            var hands = new ArmSwingModel();
            float speed = keyboard.Tick(0.25f, 0f, 0f, 1f, false, true);
            Assert.That(speed, Is.InRange(3.98f, 4.2f));
            Assert.That(hands.Tick(0.25f, 1.5f, 1.5f, 1f, false), Is.EqualTo(speed).Within(0.00001f));
            Assert.That(keyboard.Tick(2f, 0f, 0f, 1f, false, true), Is.EqualTo(4.2f).Within(0.00001f));
            float decayed = keyboard.Tick(0.1f, 0f, 0f, 1f, false);
            Assert.That(decayed, Is.InRange(0.1f, 4.1f));
            Assert.That(keyboard.Tick(0.15f, 0f, 0f, 1f, false), Is.Zero);
            Assert.That(new ArmSwingModel().Tick(2f, 100f, 100f, 1f, false), Is.EqualTo(4.5f).Within(0.00001f));
        }

        [Test]
        public void PositiveSpringAllowsWalking()
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(1f, 1f, 1f, 0.001f, false), Is.GreaterThan(0f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void NonPositiveTimeProducesNoMovement(float dt)
        {
            var model = new ArmSwingModel();
            Assert.That(model.Tick(dt, 1f, 1f, 1f, false, true), Is.Zero);
            Assert.That(model.SwingSpeed, Is.Zero);
        }
    }
}
