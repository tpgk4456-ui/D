using NUnit.Framework;
namespace EyesOnTheLight.Tests
{
    public sealed class ShoreSwingModelTests
    {
        [Test]
        public void BothHandsRequiredUnlessExcused()
        {
            var m = new ShoreSwingModel();
            for (int i=0;i<60;i++) Assert.That(m.Tick(1f/90f, 2f, 0f), Is.Zero);
            m.Reset();
            for (int i=0;i<60;i++) m.Tick(1f/90f, 1f, 0f, false, true);
            Assert.That(m.Speed, Is.GreaterThan(0.8f));
            m.Reset();
            for (int i=0;i<60;i++) Assert.That(m.Tick(1f/90f, 0.7f, 0f, false, true), Is.Zero);
        }
        [Test]
        public void StopsWithinPointThreeSecondsAndKnotStopsImmediately()
        {
            var m = new ShoreSwingModel();
            for (int i=0;i<90;i++) m.Tick(1f/90f, 6f, 6f);
            Assert.That(m.Speed, Is.InRange(2f,2.4f));
            for (int i=0;i<26;i++) m.Tick(1f/90f, 0f, 0f);
            Assert.That(m.Speed, Is.Zero);
            for (int i=0;i<90;i++) m.Tick(1f/90f, 2f, 2f);
            Assert.That(m.Tick(1f/90f, 2f, 2f, knotHeld:true), Is.Zero);
        }
        [Test]
        public void EndpointPauseAndHysteresisDoNotStutter()
        {
            var m = new ShoreSwingModel();
            for (int i=0;i<60;i++) m.Tick(1f/90f, 1f, 1f);
            for (int i=0;i<9;i++) Assert.That(m.Tick(1f/90f, 0f, 0f), Is.GreaterThan(0f));
            for (int i=0;i<60;i++) Assert.That(m.Tick(1f/90f, 0.45f, 0.45f), Is.GreaterThan(0f));
        }
        [Test]
        public void RejectsSpikesInvalidSamplesAndLostHands()
        {
            var m = new ShoreSwingModel();
            for (int i=0;i<60;i++) Assert.That(m.Tick(1f/90f, 6.01f, float.NaN), Is.Zero);
            Assert.That(m.Tick(0.1f, 4f, 4f, true, true), Is.Zero);
            Assert.That(m.Tick(float.NaN, 2f, 2f), Is.Zero);
            Assert.That(ShoreSwingModel.ValidSpeed(float.PositiveInfinity), Is.Zero);
        }
    }
}
