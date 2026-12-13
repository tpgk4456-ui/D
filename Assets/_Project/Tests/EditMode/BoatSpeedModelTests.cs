using System;
using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class BoatSpeedModelTests
    {
        [Test]
        public void StartsAtRestAndAcceleratesWithinTheSpeedCap()
        {
            var model = new BoatSpeedModel();
            Assert.That(model.RouteLength, Is.EqualTo(160f));
            Assert.That(model.Speed, Is.Zero);
            Assert.That(model.Distance, Is.Zero);
            model.Tick(0.1f, 1f);
            Assert.That(model.Speed, Is.InRange(0f, BoatSpeedModel.Acceleration * 0.1f));
            float speed = model.Speed;
            model.Tick(1f, 1f);
            Assert.That(model.Speed, Is.GreaterThan(speed));
            model.Tick(20f, 1f);
            Assert.That(model.Speed, Is.InRange(0f, BoatSpeedModel.MaxSpeed));
        }

        [Test]
        public void ReleasingInputCoastsThenStopsWithoutReverseOrLostDistance()
        {
            var model = new BoatSpeedModel();
            model.Tick(5f, 1f);
            float speed = model.Speed, distance = model.Distance;
            model.Tick(0.1f);
            Assert.That(model.Speed, Is.LessThan(speed));
            Assert.That(model.Distance, Is.GreaterThan(distance));
            for (int i = 0; i < 1000; i++)
            {
                distance = model.Distance;
                model.Tick(0.02f, -1f);
                Assert.That(model.Speed, Is.GreaterThanOrEqualTo(0f));
                Assert.That(model.Distance, Is.GreaterThanOrEqualTo(distance));
            }
            Assert.That(model.Speed, Is.Zero);
        }

        [Test]
        public void LowerPowerDeceleratesAndCannotExceedItsTarget()
        {
            var model = new BoatSpeedModel();
            model.Tick(5f, 1f);
            float speed = model.Speed;
            model.Tick(10f, 0.3f);
            Assert.That(model.Speed, Is.LessThan(speed));
            Assert.That(model.Speed, Is.LessThanOrEqualTo(BoatSpeedModel.MaxSpeed * 0.3f));
        }

        [Test]
        public void ProgressClampsAndGoalAndDistanceRemainMonotonic()
        {
            var model = new BoatSpeedModel(1f);
            float last = 0f;
            model.OnProgressChanged += value => { Assert.That(value, Is.InRange(last, 1f)); last = value; };
            model.Tick(10f, 1f);
            Assert.That(model.Progress, Is.EqualTo(1f));
            Assert.That(model.HasReachedGoal, Is.True);
            float distance = model.Distance;
            model.Tick(10f);
            Assert.That(model.Distance, Is.GreaterThanOrEqualTo(distance));
            Assert.That(model.Progress, Is.EqualTo(1f));
            Assert.That(last, Is.EqualTo(1f));
        }

        [Test]
        public void PauseFreezesSpeedDistanceProgressAndEventsIncludingDebugCompletion()
        {
            var model = new BoatSpeedModel();
            model.Tick(2f, 1f);
            float speed = model.Speed, distance = model.Distance, progress = model.Progress;
            int events = 0;
            model.OnProgressChanged += _ => events++;
            model.Paused = true;
            model.Tick(100f, 1f); model.Tick(100f); model.CompleteRoute();
            Assert.That(model.Speed, Is.EqualTo(speed));
            Assert.That(model.Distance, Is.EqualTo(distance));
            Assert.That(model.Progress, Is.EqualTo(progress));
            Assert.That(events, Is.Zero);
            model.Paused = false;
            model.Tick(0.1f, 1f);
            Assert.That(model.Distance, Is.GreaterThan(distance));
        }

        [TestCase(1f, 29f, 31f)]
        [TestCase(0.85f, 34f, 36f)]
        public void ConstantDriveMeetsTheTunedSpeedRange(float power, float minimum, float maximum)
        {
            var model = new BoatSpeedModel();
            double elapsed = 0;
            while (!model.HasReachedGoal && elapsed < 60d) { model.Tick(0.02f, power); elapsed += 0.02d; }
            Assert.That(model.HasReachedGoal, Is.True);
            Assert.That(elapsed, Is.InRange((double)minimum, maximum));
        }

        [Test]
        public void InputClampsAndInvalidTimeDoesNothing()
        {
            var model = new BoatSpeedModel();
            model.Tick(float.NaN, 1f); model.Tick(float.PositiveInfinity, 1f); model.Tick(-1f, 1f); model.Tick(0f, 1f);
            Assert.That(model.Distance, Is.Zero);
            model.Tick(1f, float.NaN); model.Tick(1f, float.PositiveInfinity); model.Tick(1f, -1f);
            Assert.That(model.Speed, Is.Zero);
            var full = new BoatSpeedModel(); full.Tick(1f, BoatSpeedModel.MaxPower);
            model.Tick(1f, 2f);
            Assert.That(model.Speed, Is.EqualTo(full.Speed));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoatSpeedModel(0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoatSpeedModel(float.NaN));
        }

        [Test]
        public void RevealCoastsForTwoSecondsAndDialogueFreezesThatClock()
        {
            var model = new BoatSpeedModel(); model.Tick(5f, 1f);
            float speed = model.Speed, start = model.Distance;
            model.BeginCoast(); model.BeginCoast(); // Idempotent: no continually resetting deceleration.
            Assert.That(model.Speed, Is.EqualTo(speed), "Reveal must not snap speed to zero");
            model.Tick(0.5f, 1f);
            Assert.That(model.Speed, Is.EqualTo(speed * 0.75f).Within(1e-5f));
            float held = model.Distance;
            model.Paused = true; model.Tick(20f, 1f);
            Assert.That(model.Distance, Is.EqualTo(held));
            model.Paused = false; model.Tick(1.52f, 1f);
            Assert.That(model.Speed, Is.Zero);
            Assert.That(model.Distance - start, Is.EqualTo(speed * BoatSpeedModel.CoastSeconds * 0.5f).Within(1e-4f));
            held = model.Distance; model.Tick(30f, 1f);
            Assert.That(model.Distance, Is.EqualTo(held), "Thrust remains disabled after reveal/timeout");
        }

        [Test]
        public void GoalAutomaticallyCutsThrustAndBoundsTheGlideEvenOnALongFrame()
        {
            var model = new BoatSpeedModel(); model.Tick(120f, 1f);
            Assert.That(model.RowingStopped, Is.True);
            Assert.That(model.Speed, Is.Zero);
            Assert.That(model.Distance, Is.InRange(model.RouteLength, model.RouteLength + BoatSpeedModel.MaximumCoastDistance));
        }

        [Test]
        public void FrameRatesGiveTheSameRouteTimingAndF9OnlyAdvances()
        {
            var coarse = new BoatSpeedModel(); var fine = new BoatSpeedModel();
            for (int i = 0; i < 400; i++) coarse.Tick(0.1f, 0.85f);
            for (int i = 0; i < 4000; i++) fine.Tick(0.01f, 0.85f);
            Assert.That(coarse.Distance, Is.EqualTo(fine.Distance).Within(0.05f));
            coarse.CompleteRoute();
            Assert.That(coarse.Progress, Is.EqualTo(1f));
            coarse.Tick(10f, 1f);
            float distance = coarse.Distance;
            coarse.CompleteRoute();
            Assert.That(coarse.Distance, Is.EqualTo(distance));
        }
    }
}
