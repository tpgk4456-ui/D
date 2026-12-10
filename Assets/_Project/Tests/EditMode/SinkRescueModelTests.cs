using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class SinkRescueModelTests
    {
        private WindUpModel windUp;
        private SinkRescueModel model;

        [SetUp]
        public void SetUp()
        {
            windUp = new WindUpModel();
            model = new SinkRescueModel(windUp);
        }

        [Test]
        public void StartsWalkingAtSurface()
        {
            model.Tick(10f, false);
            Assert.That(model.State, Is.EqualTo(SinkRescueState.Walking));
            Assert.That(model.Depth, Is.Zero);
            Assert.That(model.IsSinking, Is.False);
            Assert.That(model.RescueCount, Is.Zero);
        }

        [Test]
        public void EmptySpringStartsSinkingAtPointFourMetresPerSecond()
        {
            windUp.SetSpring(0f);
            model.Tick(1f, false);
            Assert.That(model.State, Is.EqualTo(SinkRescueState.Sinking));
            Assert.That(model.IsSinking, Is.True);
            Assert.That(model.Depth, Is.EqualTo(0.4f).Within(0.00001f));
        }

        [Test]
        public void WaitsAtMaximumDepthWithoutGameOver()
        {
            windUp.SetSpring(0f);
            model.Tick(3f, false);
            Assert.That(model.Depth, Is.EqualTo(1.2f).Within(0.00001f));
            model.Tick(100f, false);
            Assert.That(model.Depth, Is.EqualTo(1.2f).Within(0.00001f));
            Assert.That(model.State, Is.EqualTo(SinkRescueState.Sinking));
            Assert.That(model.RescueCount, Is.Zero);
        }

        [Test]
        public void FocusRescuesOverOnePointFiveSecondsAndResetsSpring()
        {
            windUp.SetSpring(0f);
            model.Tick(3f, false);
            Assert.That(model.Tick(0f, true), Is.False);
            Assert.That(model.State, Is.EqualTo(SinkRescueState.Rescuing));
            Assert.That(model.IsSinking, Is.True);
            Assert.That(model.Tick(0.75f, true), Is.False);
            Assert.That(model.RescueProgress, Is.EqualTo(0.5f).Within(0.00001f));
            Assert.That(model.Depth, Is.EqualTo(0.6f).Within(0.00001f));
            Assert.That(model.RescueCount, Is.Zero);
            windUp.Tick(0.75f, true, false);
            Assert.That(model.Tick(0.75f, true), Is.True);
            Assert.That(model.State, Is.EqualTo(SinkRescueState.Walking));
            Assert.That(model.Depth, Is.Zero);
            Assert.That(model.IsSinking, Is.False);
            Assert.That(model.RescueCount, Is.EqualTo(1));
            Assert.That(windUp.Spring, Is.EqualTo(0.5f));
            Assert.That(model.Tick(1f, true), Is.False);
            Assert.That(model.RescueCount, Is.EqualTo(1));
        }

        [Test]
        public void RescueContinuesAfterFocusIsLost()
        {
            windUp.SetSpring(0f);
            model.Tick(1f, false);
            model.Tick(0f, true);
            Assert.That(model.Tick(1.5f, false), Is.True);
            Assert.That(windUp.Spring, Is.EqualTo(0.5f));
        }

        [Test]
        public void EmptyNotificationLatchesBeforeFocusCanRefillSpring()
        {
            windUp.SetSpring(0f);
            model.BeginSinking();
            windUp.Tick(0.1f, true, false);
            model.Tick(0.1f, true);
            Assert.That(model.State, Is.EqualTo(SinkRescueState.Rescuing));
        }

        [Test]
        public void CountsRepeatedRescuesOnceEach()
        {
            for (int i = 1; i <= 3; i++)
            {
                windUp.SetSpring(0f);
                model.Tick(1f, false);
                model.Tick(0f, true);
                Assert.That(model.Tick(2f, false), Is.True);
                Assert.That(model.Depth, Is.Zero);
                Assert.That(model.RescueCount, Is.EqualTo(i));
                Assert.That(windUp.Spring, Is.EqualTo(0.5f));
            }
        }

        [Test]
        public void SixtyFpsRescueCompletesAfterNinetyTicks()
        {
            windUp.SetSpring(0f);
            model.Tick(3f, false);
            model.Tick(0f, true);
            for (int i = 0; i < 89; i++) Assert.That(model.Tick(1f / 60f, true), Is.False);
            Assert.That(model.Tick(1f / 60f, true), Is.True);
            Assert.That(model.RescueCount, Is.EqualTo(1));
            Assert.That(windUp.Spring, Is.EqualTo(0.5f));
        }

        [Test]
        public void RefillingWithoutFocusDoesNotCancelSinking()
        {
            windUp.SetSpring(0f);
            model.Tick(1f, false);
            windUp.SetSpring(1f);
            model.Tick(1f, false);
            Assert.That(model.State, Is.EqualTo(SinkRescueState.Sinking));
        }

        [Test]
        public void NegativeTimeDoesNotReverseDepth()
        {
            windUp.SetSpring(0f);
            model.Tick(1f, false);
            model.Tick(-1f, false);
            Assert.That(model.Depth, Is.EqualTo(0.4f).Within(0.00001f));
        }
    }
}
