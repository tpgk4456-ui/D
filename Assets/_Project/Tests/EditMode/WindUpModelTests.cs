using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class WindUpModelTests
    {
        [Test]
        public void StartsFull()
        {
            var model = new WindUpModel();
            Assert.That(model.Spring, Is.EqualTo(1f));
            Assert.That(model.IsEmpty, Is.False);
        }

        [Test]
        public void WindsFromEmptyToFullInTwoSeconds()
        {
            var model = new WindUpModel();
            model.SetSpring(0f);
            model.Tick(1f, true, false);
            Assert.That(model.Spring, Is.EqualTo(0.5f).Within(0.00001f));
            model.Tick(1f, true, false);
            Assert.That(model.Spring, Is.EqualTo(1f));
        }

        [Test]
        public void UnwindsFromFullToEmptyInEightSeconds()
        {
            var model = new WindUpModel();
            model.Tick(4f, false, false);
            Assert.That(model.Spring, Is.EqualTo(0.5f).Within(0.00001f));
            model.Tick(4f, false, false);
            Assert.That(model.Spring, Is.Zero);
            Assert.That(model.IsEmpty, Is.True);
        }

        [Test]
        public void FearDoublesUnwindAndEmptiesInFourSeconds()
        {
            var model = new WindUpModel();
            model.Tick(2f, false, true);
            Assert.That(model.Spring, Is.EqualTo(0.5f).Within(0.00001f));
            model.Tick(2f, false, true);
            Assert.That(model.IsEmpty, Is.True);
        }

        [Test]
        public void FocusStillWindsWhileLookingAtFear()
        {
            var model = new WindUpModel();
            model.SetSpring(0f);
            model.Tick(2f, true, true);
            Assert.That(model.Spring, Is.EqualTo(1f));
        }

        [Test]
        public void HitSubtractsAndRejectsFurtherHitsForOneSecond()
        {
            var model = new WindUpModel();
            Assert.That(model.Hit(0.25f), Is.True);
            Assert.That(model.Spring, Is.EqualTo(0.75f));
            Assert.That(model.IsInvulnerable, Is.True);
            Assert.That(model.Hit(0.4f), Is.False);
            model.Tick(0.5f, true, false);
            Assert.That(model.Hit(0.4f), Is.False);
            model.Tick(0.5f, true, false);
            Assert.That(model.IsInvulnerable, Is.False);
            Assert.That(model.Hit(0.4f), Is.True);
            Assert.That(model.Spring, Is.EqualTo(0.6f).Within(0.00001f));
        }

        [Test]
        public void InvulnerabilityExpiresWhileUnwindingToo()
        {
            var model = new WindUpModel();
            model.Hit(0.25f);
            model.Tick(1f, false, false);
            Assert.That(model.Hit(0.25f), Is.True);
            Assert.That(model.Spring, Is.EqualTo(0.375f).Within(0.00001f));
        }

        [Test]
        public void TickAndHitClampToZeroAndOne()
        {
            var model = new WindUpModel();
            model.Tick(100f, true, false);
            Assert.That(model.Spring, Is.EqualTo(1f));
            model.Tick(100f, false, true);
            Assert.That(model.Spring, Is.Zero);
            model.Tick(100f, true, false);
            model.Hit(10f);
            Assert.That(model.Spring, Is.Zero);
            model.SetSpring(-10f);
            Assert.That(model.Spring, Is.Zero);
            model.SetSpring(10f);
            Assert.That(model.Spring, Is.EqualTo(1f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void NonPositiveHitsDoNotHealOrGrantInvulnerability(float amount)
        {
            var model = new WindUpModel();
            model.SetSpring(0.5f);
            Assert.That(model.Hit(amount), Is.False);
            Assert.That(model.Spring, Is.EqualTo(0.5f));
            Assert.That(model.IsInvulnerable, Is.False);
        }

        [Test]
        public void SixtyFpsTicksReachBothEndpointsOnTime()
        {
            var model = new WindUpModel();
            for (int i = 0; i < 480; i++) model.Tick(1f / 60f, false, false);
            Assert.That(model.IsEmpty, Is.True);
            for (int i = 0; i < 120; i++) model.Tick(1f / 60f, true, false);
            Assert.That(model.Spring, Is.EqualTo(1f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void NonPositiveTimeDoesNotChangeSpringOrExpireInvulnerability(float dt)
        {
            var model = new WindUpModel();
            model.Hit(0.25f);
            model.Tick(dt, false, true);
            Assert.That(model.Spring, Is.EqualTo(0.75f));
            Assert.That(model.IsInvulnerable, Is.True);
        }
    }
}
