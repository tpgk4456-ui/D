using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class RowingModelTests
    {
        [Test]
        public void DialoguePauseBlocksHeadwindBothOarsAndBoomPenaltyUntilResumed()
        {
            var model = new RowingModel(0.5f) { Paused = true };
            int changes = 0;
            model.OnProgressChanged += value => changes++;
            model.Tick(90f, 20f, true);
            model.AddPull(20f, 10f);
            model.PushBack(0.1f);
            Assert.That(model.Progress, Is.EqualTo(0.5f));
            Assert.That(model.HasReachedGoal, Is.False);
            Assert.That(changes, Is.Zero);
            model.Paused = false;
            model.AddPull(2f, 1f);
            Assert.That(model.Progress, Is.EqualTo(0.6f).Within(0.000001f));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void HeadwindDecaysAtPointZeroTwoPerSecond()
        {
            var model = new RowingModel(0.8f);
            model.Tick(10f);
            Assert.That(model.Progress, Is.EqualTo(0.6f).Within(0.000001f));
        }

        [Test]
        public void PullAddsSpeedTimesDurationTimesPointZeroFive()
        {
            var model = new RowingModel(0.2f);
            model.AddPull(2f, 3f);
            Assert.That(model.Progress, Is.EqualTo(0.5f).Within(0.000001f));
        }

        [Test]
        public void CombinedTickAppliesBothPullAndHeadwind()
        {
            var model = new RowingModel(0.4f);
            model.Tick(2f, 3f);
            Assert.That(model.Progress, Is.EqualTo(0.66f).Within(0.000001f));
        }

        [Test]
        public void PushingHandForwardDoesNotCountAsPulling()
        {
            var model = new RowingModel(0.5f);
            model.AddPull(-10f, 3f);
            model.Tick(1f, -10f);
            Assert.That(model.Progress, Is.EqualTo(0.48f).Within(0.000001f));
        }

        [Test]
        public void MultipleOarsDoNotDuplicateHeadwind()
        {
            var model = new RowingModel(0.5f);
            model.AddPull(1f, 1f);
            model.AddPull(1f, 1f);
            model.Tick(1f);
            Assert.That(model.Progress, Is.EqualTo(0.58f).Within(0.000001f));
        }

        [Test]
        public void ProgressClampsAtBothEndsAndBoomPushbackIsOneTenth()
        {
            var model = new RowingModel();
            model.Tick(100f);
            Assert.That(model.Progress, Is.Zero);
            model.AddPull(100f, 100f);
            Assert.That(model.Progress, Is.EqualTo(1f));
            model.PushBack();
            Assert.That(model.Progress, Is.EqualTo(0.9f).Within(0.000001f));
            model.PushBack(10f);
            Assert.That(model.Progress, Is.Zero);
        }

        [Test]
        public void KeyboardDebugMakesProgressWithoutTrackedControllers()
        {
            var model = new RowingModel();
            model.Tick(5f, keyboardDebug: true);
            Assert.That(model.Progress, Is.EqualTo(0.4f).Within(0.000001f));
        }

        [Test]
        public void GoalIsRememberedUntilResetEvenIfHeadwindArrivesBeforeStormUpdate()
        {
            var model = new RowingModel();
            model.AddPull(20f, 1f);
            model.Tick(1f);
            Assert.That(model.Progress, Is.LessThan(1f));
            Assert.That(model.HasReachedGoal, Is.True);
            model.Reset();
            Assert.That(model.HasReachedGoal, Is.False);
            Assert.That(model.Progress, Is.Zero);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidDurationsCannotCorruptProgress(float dt)
        {
            var model = new RowingModel(0.5f);
            model.Tick(dt, 10f, true);
            model.AddPull(10f, dt);
            Assert.That(model.Progress, Is.EqualTo(0.5f));
        }

        [Test]
        public void FrameTicksAgreeWithSingleTick()
        {
            var model = new RowingModel(0.2f);
            for (int frame = 0; frame < 600; frame++) model.Tick(1f / 60f, 1f);
            Assert.That(model.Progress, Is.EqualTo(0.5f).Within(0.000001f));
        }
    }
}
