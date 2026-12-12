using EyesOnTheLight.Shore;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class ShoreQuestStateTests
    {
        [Test]
        public void OnlyTwoDistinctValidDeliveredOarsUnlockRope()
        {
            var state = new ShoreQuestState();
            Assert.That(state.LoadOar(-1), Is.False);
            Assert.That(state.LoadOar(2), Is.False);
            Assert.That(state.LoadOar(1), Is.True, "Either oar can be delivered first");
            Assert.That(state.LoadOar(1), Is.False, "One oar cannot fill two sockets");
            Assert.That(state.OarsLoaded, Is.EqualTo(1));
            Assert.That(state.OarsDone, Is.False);
            Assert.That(state.LoadOar(0), Is.True);
            Assert.That(state.OarsDone, Is.True);
            Assert.That(state.DepartureEnabled, Is.False);
        }

        [Test]
        public void PullsBeforeLoadingBothOarsHaveNoEffect()
        {
            var state = new ShoreQuestState();
            for (int i = 0; i < 4; i++)
            {
                state.PullKnot(0.5f);
                state.ReleaseKnot();
            }
            state.LoadOar(0);
            Assert.That(state.PullKnot(0.5f), Is.False);
            Assert.That(state.KnotPulls, Is.Zero);
            Assert.That(state.RopeDone || state.DepartureEnabled, Is.False);
        }

        [Test]
        public void ThreeSeparateQuarterMetreStrokesEnableDeparture()
        {
            var state = ReadyForRope();
            Assert.That(state.PullKnot(0.249f), Is.False);
            Assert.That(state.PullKnot(0.25f), Is.True);
            Assert.That(state.PullKnot(0.6f), Is.False, "Holding outward cannot count another stroke");
            Assert.That(state.PullKnot(0.24f), Is.False, "Threshold jitter is not a new stroke");
            state.PullKnot(0.10f);
            Assert.That(state.PullKnot(0.3f), Is.True);
            Assert.That(state.DepartureEnabled, Is.False);
            state.ReleaseKnot();
            Assert.That(state.PullKnot(0.25f), Is.True, "Release and re-grip also resets the stroke");
            Assert.That(state.KnotPulls, Is.EqualTo(3));
            Assert.That(state.RopeDone && state.DepartureEnabled, Is.True);
            state.ReleaseKnot();
            Assert.That(state.PullKnot(0.5f), Is.False);
            Assert.That(state.KnotPulls, Is.EqualTo(3));
        }

        [Test]
        public void InvalidPullSamplesCannotProgressTheQuest()
        {
            var state = ReadyForRope();
            Assert.That(state.PullKnot(float.NaN), Is.False);
            Assert.That(state.PullKnot(float.PositiveInfinity), Is.False);
            Assert.That(state.PullKnot(-1), Is.False);
            Assert.That(state.KnotPulls, Is.Zero);
        }

        [Test]
        public void OptionalBasketIsRecordedOnceAndNeverGatesDeparture()
        {
            var state = ReadyForRope();
            for (int i = 0; i < 3; i++) { state.PullKnot(0.3f); state.ReleaseKnot(); }
            Assert.That(state.DepartureEnabled, Is.True);
            Assert.That(state.BasketLoaded, Is.False);
            Assert.That(state.LoadBasket(), Is.True);
            Assert.That(state.LoadBasket(), Is.False);
            Assert.That(state.DepartureEnabled, Is.True);
        }

        [Test]
        public void BasketBadgeSurvivesSceneOwnedQuestModelsUntilANewRun()
        {
            ShoreRunProgress.BeginRun();
            Assert.That(ShoreRunProgress.BasketLoaded, Is.False);
            ShoreRunProgress.RecordBasket();
            _ = new ShoreQuestState();
            Assert.That(ShoreRunProgress.BasketLoaded, Is.True);
            ShoreRunProgress.BeginRun();
            Assert.That(ShoreRunProgress.BasketLoaded, Is.False);
        }

        private static ShoreQuestState ReadyForRope()
        {
            var state = new ShoreQuestState();
            state.LoadOar(0); state.LoadOar(1);
            return state;
        }
    }
}
