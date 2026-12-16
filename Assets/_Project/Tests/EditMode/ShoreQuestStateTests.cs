using EyesOnTheLight.Shore;
using NUnit.Framework;
using UnityEngine;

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

        [Test]
        public void PartialBackOffAndFreshOutwardStrokesUntieInOneGrip()
        {
            var state = ReadyForRope();
            Assert.That(state.PullKnot(0.25f), Is.True);
            Assert.That(state.PullKnot(0.5f), Is.False, "Track the peak after the counted pull");
            Assert.That(state.PullKnot(0.38f), Is.False, "Backing off only re-arms");
            Assert.That(state.PullKnot(0.49f), Is.False, "A new stroke needs the full 0.12 m");
            Assert.That(state.PullKnot(0.5f), Is.True);
            Assert.That(state.PullKnot(0.38f), Is.False);
            Assert.That(state.PullKnot(0.5f), Is.True);
            Assert.That(state.KnotPulls, Is.EqualTo(3));
            Assert.That(state.RopeDone, Is.True);
        }

        [Test]
        public void SlowReturnFromMaximumToRestNeverAddsAPull()
        {
            var state = ReadyForRope();
            Assert.That(state.PullKnot(0.5f), Is.True);
            for (int step = 99; step >= 0; step--)
                Assert.That(state.PullKnot(step * 0.005f), Is.False, "Returning sample " + step);
            Assert.That(state.KnotPulls, Is.EqualTo(1));
            Assert.That(state.PullKnot(0.25f), Is.True, "Returning to rest still re-arms normally");
        }

        [Test]
        public void HoldingContinuingOutwardAndSubTwelveCentimetreJitterDoNotCount()
        {
            var state = ReadyForRope();
            Assert.That(state.PullKnot(0.25f), Is.True);
            for (int step = 25; step <= 50; step++)
                Assert.That(state.PullKnot(step * 0.01f), Is.False);
            for (int repeat = 0; repeat < 5; repeat++)
            {
                Assert.That(state.PullKnot(0.5f), Is.False);
                Assert.That(state.PullKnot(0.39f), Is.False);
                Assert.That(state.PullKnot(0.5f), Is.False);
            }
            Assert.That(state.PullKnot(0.37f), Is.False);
            for (int repeat = 0; repeat < 5; repeat++)
            {
                Assert.That(state.PullKnot(0.48f), Is.False, "Jitter after re-arming is not a stroke");
                Assert.That(state.PullKnot(0.37f), Is.False);
            }
            Assert.That(state.KnotPulls, Is.EqualTo(1));
            Assert.That(state.PullKnot(0.5f), Is.True);
        }

        [Test]
        public void RearmedStrokeStartsFromTheLowestSampleAndStillNeedsQuarterMetreDistance()
        {
            var state = ReadyForRope();
            Assert.That(state.PullKnot(0.5f), Is.True);
            Assert.That(state.PullKnot(0.38f), Is.False);
            Assert.That(state.PullKnot(0.2f), Is.False);
            Assert.That(state.PullKnot(0.31f), Is.False);
            Assert.That(state.PullKnot(0.33f), Is.True, "Measure outward travel from the updated minimum");
            Assert.That(state.PullKnot(0.11f), Is.False);
            Assert.That(state.PullKnot(0.24f), Is.False, "Enough outward travel below 0.25 m cannot count");
            Assert.That(state.PullKnot(0.25f), Is.True);
        }

        [TestCase(0.5f)]
        [TestCase(0.38f)]
        public void ReleaseClearsPeakBackOffAndOutwardStrokeRequirements(float lastSample)
        {
            var state = ReadyForRope();
            Assert.That(state.PullKnot(0.5f), Is.True);
            Assert.That(state.PullKnot(lastSample), Is.False);
            state.ReleaseKnot();
            Assert.That(state.PullKnot(0.249f), Is.False);
            Assert.That(state.PullKnot(0.25f), Is.True, "Re-gripping must start a fresh stroke");
            Assert.That(state.PullKnot(0.26f), Is.False);
            Assert.That(state.PullKnot(0.15f), Is.False, "The previous grip's 0.5 m peak must be forgotten");
            Assert.That(state.PullKnot(0.26f), Is.False);
            Assert.That(state.KnotPulls, Is.EqualTo(2));
        }

        [TestCase(0.3f, 0f, 0f)]
        [TestCase(-0.3f, 0f, 0f)]
        [TestCase(0f, 0f, 0.3f)]
        [TestCase(0f, 0.3f, 0f)]
        public void XrPullCountsSidewaysTowardPositiveZAndUp(float x, float y, float z)
        {
            float distance = ShoreKnot.CalculatePullDistance(new Vector3(x, y, z), Vector3.back, false);
            Assert.That(distance, Is.EqualTo(0.3f).Within(0.00001f));
            Assert.That(ReadyForRope().PullKnot(distance), Is.True);
        }

        [TestCase(0.3f, 0f, 0f, 0f)]
        [TestCase(-0.3f, 0f, 0f, 0f)]
        [TestCase(0f, 0.3f, 0f, 0f)]
        [TestCase(0f, 0f, 0.3f, 0f)]
        [TestCase(0f, 0f, -0.3f, 0.3f)]
        [TestCase(0.3f, 0f, -0.4f, 0.4f)]
        [TestCase(0f, 0f, -2f, 0.5f)]
        public void DesktopPullKeepsTheClampedOutwardProjection(float x, float y, float z, float expected)
        {
            float distance = ShoreKnot.CalculatePullDistance(new Vector3(x, y, z), Vector3.back, true);
            Assert.That(distance, Is.EqualTo(expected).Within(0.00001f));
            Assert.That(ReadyForRope().PullKnot(distance), Is.EqualTo(expected >= ShoreQuestState.PullDistance));
        }

        [Test]
        public void LongXrPullsMeasureTheWholeArmSoTheNextPullRearmsWithinTwelveCentimetres()
        {
            var state = ReadyForRope();
            float Pull(float x) => ShoreKnot.CalculatePullDistance(new Vector3(x, 0f, 0f), Vector3.back, false);
            Assert.That(state.PullKnot(Pull(0.8f)), Is.True);
            Assert.That(state.PullKnot(Pull(0.67f)), Is.False);
            Assert.That(state.PullKnot(Pull(0.8f)), Is.True);
            Assert.That(ShoreKnot.CalculatePullDistance(Vector3.zero, Vector3.back, false), Is.Zero);
        }

        private static ShoreQuestState ReadyForRope()
        {
            var state = new ShoreQuestState();
            state.LoadOar(0); state.LoadOar(1);
            return state;
        }
    }
}
