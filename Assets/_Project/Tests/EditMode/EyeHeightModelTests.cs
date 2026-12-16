using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class EyeHeightModelTests
    {
        private static void Settle(EyeHeightModel model, float height, bool remeasure = true,
            float upY = 1f, bool tracked = true)
        {
            for (int i = 0; i < 80; i++) model.Tick(0.01f, height, upY, tracked, remeasure);
        }

        [TestCase(1.22f, 0.48f)]
        [TestCase(1.65f, 0f)]
        [TestCase(1.9f, 0f)]
        [TestCase(1.58f, 0f)]
        public void StableUprightHeightSetsOnlyUpwardLift(float height, float expected)
        {
            var model = new EyeHeightModel(1.7f);
            Settle(model, height);
            Assert.That(model.HasMeasurement, Is.True);
            Assert.That(model.MeasuredHeight, Is.EqualTo(height).Within(0.00001f));
            Assert.That(model.Lift, Is.EqualTo(expected).Within(0.00001f));
        }

        [TestCase(0.65f, 1f)]
        [TestCase(1.1f, -1f)]
        [TestCase(1.1f, 0.8f)]
        [TestCase(2.21f, 1f)]
        public void DeskInvertedTiltedAndOutOfRangePosesAreRejected(float height, float upY)
        {
            var model = new EyeHeightModel(1.7f);
            Settle(model, height, upY: upY);
            Assert.That(model.HasMeasurement, Is.False);
            Assert.That(model.Lift, Is.Zero);
        }

        [Test]
        public void PickingUpAndContinuouslyMovingHeadRestartsWindow()
        {
            var model = new EyeHeightModel(1.7f);
            for (int i = 0; i < 200; i++) model.Tick(0.01f, 0.8f + i * 0.006f, 1f, true, true);
            Assert.That(model.HasMeasurement, Is.False);
        }

        [Test]
        public void JitterInsideSixCentimetreBandIsAccepted()
        {
            var model = new EyeHeightModel(1.7f);
            for (int i = 0; i < 80; i++) model.Tick(0.01f, i % 2 == 0 ? 1.20f : 1.24f, 1f, true, true);
            Assert.That(model.HasMeasurement, Is.True);
            Assert.That(model.MeasuredHeight, Is.EqualTo(1.22f).Within(0.001f));
        }

        [Test]
        public void FullBandMattersEvenWhenSuccessiveStepsAreSmall()
        {
            var model = new EyeHeightModel(1.7f);
            for (int i = 0; i < 200; i++) model.Tick(0.01f, 1.2f + (i % 20) * 0.005f, 1f, true, true);
            Assert.That(model.HasMeasurement, Is.False);
        }

        [Test]
        public void RequiresSixTenthsOfObservedStability()
        {
            var model = new EyeHeightModel(1.7f);
            model.Tick(1f, 1.22f, 1f, true, true);
            for (int i = 0; i < 59; i++) model.Tick(0.01f, 1.22f, 1f, true, true);
            Assert.That(model.HasMeasurement, Is.False);
            model.Tick(0.02f, 1.22f, 1f, true, true);
            Assert.That(model.HasMeasurement, Is.True);
        }

        [Test]
        public void RemeasureAllowsSittingAndStandingButIgnoresSmallChanges()
        {
            var model = new EyeHeightModel(1.7f);
            Settle(model, 1.65f);
            Settle(model, 1.55f);
            Assert.That(model.MeasuredHeight, Is.EqualTo(1.65f).Within(0.00001f));
            Settle(model, 1.22f);
            Assert.That(model.Lift, Is.EqualTo(0.48f).Within(0.00001f));
            Settle(model, 1.65f);
            Assert.That(model.Lift, Is.Zero);
        }

        [Test]
        public void DuckWithRemeasureOffKeepsAcceptedHeightAndLift()
        {
            var model = new EyeHeightModel(1.7f);
            Settle(model, 1.22f, false);
            Settle(model, 0.85f, false);
            Assert.That(model.IsStable, Is.True);
            Assert.That(model.MeasuredHeight, Is.EqualTo(1.22f).Within(0.00001f));
            Assert.That(model.Lift, Is.EqualTo(0.48f).Within(0.00001f));
            Settle(model, 1.9f, false);
            Assert.That(model.Lift, Is.EqualTo(0.48f).Within(0.00001f));
        }

        [Test]
        public void CarriedMeasurementSuppliesLiftBeforeAnyNewPose()
        {
            var model = new EyeHeightModel(1.7f, 1.22f);
            Assert.That(model.HasMeasurement, Is.True);
            Assert.That(model.IsStable, Is.False);
            Assert.That(model.Lift, Is.EqualTo(0.48f).Within(0.00001f));
            Settle(model, 0.85f, false);
            Assert.That(model.MeasuredHeight, Is.EqualTo(1.22f));
        }

        [Test]
        public void LiftIsClampedToNineTenths()
        {
            var model = new EyeHeightModel(1.7f);
            Settle(model, 0.7f);
            Assert.That(model.Lift, Is.EqualTo(0.9f));
        }

        [Test]
        public void UntrackedPoseRestartsWindowButKeepsAcceptedMeasurement()
        {
            var model = new EyeHeightModel(1.7f);
            for (int i = 0; i < 50; i++) model.Tick(0.01f, 1.22f, 1f, true, true);
            model.Tick(0.01f, 1.22f, 1f, false, true);
            for (int i = 0; i < 50; i++) model.Tick(0.01f, 1.22f, 1f, true, true);
            Assert.That(model.HasMeasurement, Is.False);
            Settle(model, 1.22f);
            Settle(model, 1.65f, tracked: false);
            Assert.That(model.IsStable, Is.False);
            Assert.That(model.Lift, Is.EqualTo(0.48f).Within(0.00001f));
        }

        [TestCase(float.NaN, 1f)]
        [TestCase(1.22f, float.NaN)]
        public void InvalidPoseCannotBeAccepted(float height, float upY)
        {
            var model = new EyeHeightModel(1.7f);
            Settle(model, height, upY: upY);
            Assert.That(model.HasMeasurement, Is.False);
        }
    }
}
