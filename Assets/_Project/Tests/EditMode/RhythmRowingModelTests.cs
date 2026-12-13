using System;
using System.Collections.Generic;
using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class RhythmRowingModelTests
    {
        [Test]
        public void ClockHasLeadAndFixedBeatsAndFreezesWhileGated()
        {
            var model = new RhythmRowingModel();
            var beats = new List<int>(); model.OnBeat += beats.Add;
            model.Tick(20d, false);
            Assert.That(model.Elapsed, Is.Zero);
            model.Tick(1.49d); Assert.That(beats, Is.Empty);
            model.Tick(0.01d); CollectionAssert.AreEqual(new[] { 0 }, beats);
            Assert.That(Math.Cos(model.BeatPhase), Is.EqualTo(1d).Within(1e-6));
            model.Stroke();
            model.Tick(20d, false);
            Assert.That(model.Elapsed, Is.EqualTo(1.5d).Within(1e-6));
            Assert.That(model.Drive, Is.Zero);
            Assert.That(model.Stroke().Grade, Is.EqualTo(RowingGrade.OffBeat), "Gating cannot reopen a consumed cycle");
            model.Tick(1d); CollectionAssert.AreEqual(new[] { 0, 1 }, beats);
            Assert.That(model.BeatTime(2), Is.EqualTo(3.5d));
        }

        [TestCase(-0.1000011d, RowingGrade.Good)]
        [TestCase(-0.10d, RowingGrade.Perfect)]
        [TestCase(0d, RowingGrade.Perfect)]
        [TestCase(0.10d, RowingGrade.Perfect)]
        [TestCase(0.1000011d, RowingGrade.Good)]
        [TestCase(-0.22d, RowingGrade.Good)]
        [TestCase(0.22d, RowingGrade.Good)]
        [TestCase(-0.22001d, RowingGrade.OffBeat)]
        [TestCase(0.22001d, RowingGrade.OffBeat)]
        public void StrokeWindowsIncludeBoundaries(double offset, RowingGrade grade)
        {
            var model = new RhythmRowingModel(); model.Tick(model.BeatTime(0) + offset);
            RowingJudgment result = model.Stroke();
            Assert.That(result.Grade, Is.EqualTo(grade));
            Assert.That(result.Beat, Is.Zero);
            Assert.That(result.Offset, Is.EqualTo(offset).Within(1e-6));
            Assert.That(model.Drive, Is.EqualTo(grade == RowingGrade.Perfect ? 1d :
                grade == RowingGrade.Good ? 0.65d : RhythmRowingModel.OffBeatDrive).Within(1e-6));
        }

        [TestCase(-0.4d, RowingGrade.OffBeat)]
        [TestCase(-0.15d, RowingGrade.Good)]
        [TestCase(-0.05d, RowingGrade.Perfect)]
        public void OnlyFirstStrokeInCycleCanHitAndEarlyStraysForfeitTheBeat(double offset, RowingGrade firstGrade)
        {
            var model = new RhythmRowingModel();
            model.Tick(model.BeatTime(0) + offset);
            Assert.That(model.Stroke().Grade, Is.EqualTo(firstGrade));
            model.Tick(-offset);
            RowingJudgment repeat = model.Stroke();
            Assert.That(repeat.Beat, Is.Zero);
            Assert.That(repeat.Grade, Is.EqualTo(RowingGrade.OffBeat));
            Assert.That(model.PerfectCount, Is.EqualTo(firstGrade == RowingGrade.Perfect ? 1 : 0));
            Assert.That(model.GoodCount, Is.EqualTo(firstGrade == RowingGrade.Good ? 1 : 0));
            Assert.That(model.OffBeatCount, Is.EqualTo(firstGrade == RowingGrade.OffBeat ? 2 : 1));
            model.Tick(model.Interval);
            Assert.That(model.Stroke().Grade, Is.EqualTo(RowingGrade.Perfect), "The next cycle is independently available");
        }

        [TestCase(1d)]
        [TestCase(1.3d)]
        public void CyclesIncludeTheirLeftBoundaryAndExcludeTheirRightBoundary(double interval)
        {
            var model = new RhythmRowingModel(interval);
            model.Tick(model.BeatTime(0) - interval / 2d);
            Assert.That(model.Stroke().Beat, Is.Zero);
            model.Tick(interval - 0.00001d);
            Assert.That(model.Stroke().Beat, Is.Zero);
            model.Tick(0.00001d);
            Assert.That(model.Stroke().Beat, Is.EqualTo(1));
            model.Tick(interval / 2d);
            Assert.That(model.Stroke().Grade, Is.EqualTo(RowingGrade.OffBeat), "The boundary stroke forfeited beat 1");
        }

        [Test]
        public void UnplayedBeatsPassWithoutJudgmentsOrAdditionalDrivePenalty()
        {
            var model = new RhythmRowingModel();
            int judgments = 0; model.OnJudged += _ => judgments++;
            model.Tick(30d);
            Assert.That(judgments, Is.Zero);
            Assert.That(model.LastJudgment.Grade, Is.EqualTo(RowingGrade.None));
            Assert.That(model.PerfectCount + model.GoodCount + model.OffBeatCount, Is.Zero);
            model.Stroke();
            double drive = model.Drive;
            model.Tick(2d);
            Assert.That(judgments, Is.EqualTo(1));
            Assert.That(model.Drive, Is.EqualTo(drive * Math.Exp(-2d / RhythmRowingModel.DriveDecayBeats)).Within(1e-6));
        }

        [Test]
        public void ImpulsesUseMaximumSoWeakerAndRepeatedStrokesNeverCutOrStackDrive()
        {
            var model = new RhythmRowingModel(); model.Tick(model.BeatTime(0)); model.Stroke();
            Assert.That(model.Drive, Is.EqualTo(1f));
            Assert.That(model.StrokePower, Is.EqualTo(Math.Min(BoatSpeedModel.MaxPower, model.Drive)));
            model.Tick(0.05d);
            float held = model.Drive;
            for (int i = 0; i < 20; i++)
                Assert.That(model.Stroke().Grade, Is.EqualTo(RowingGrade.OffBeat));
            Assert.That(model.Drive, Is.EqualTo(held));
            model.Tick(0.8d); held = model.Drive;
            Assert.That(model.Stroke().Grade, Is.EqualTo(RowingGrade.Good));
            Assert.That(model.Drive, Is.EqualTo(Math.Max(held, 0.65f)));
            model.Tick(60.5d); Assert.That(model.StrokePower, Is.Zero);
            for (int i = 0; i < 20; i++) model.Stroke();
            Assert.That(model.Drive, Is.EqualTo(RhythmRowingModel.OffBeatDrive).Within(1e-6));
            model.ClearDrive(); Assert.That(model.StrokePower, Is.Zero);
        }

        [TestCase(0d, 60, 35d, 42d)]
        [TestCase(-0.15d, 60, 50d, 60d)]
        [TestCase(0.15d, 60, 50d, 60d)]
        [TestCase(0.4d, 60, 90d, 130d)]
        [TestCase(0d, 50, 35d, 42d)]
        [TestCase(-0.15d, 50, 50d, 60d)]
        [TestCase(0.15d, 50, 50d, 60d)]
        [TestCase(0.4d, 50, 90d, 130d)]
        public void TimedAndOffBeatRowingMeetThe160MetreGoalTargets(double offset, int hz, double minimum, double maximum)
        {
            double time = Simulate(offset, true, out var boat, out var rhythm, hz);
            Assert.That(boat.HasReachedGoal, Is.True);
            Assert.That(time, Is.InRange(minimum, maximum));
            if (offset == 0d) Assert.That(rhythm.PerfectCount, Is.GreaterThan(20));
            else if (Math.Abs(offset) <= RhythmRowingModel.GoodWindow) Assert.That(rhythm.GoodCount, Is.GreaterThan(40));
            else Assert.That(rhythm.PerfectCount + rhythm.GoodCount, Is.Zero);
            TestContext.WriteLine($"{hz} Hz, offset {offset:F2}: goal at {time:F3} s");
        }

        [TestCase(0.15d, 0d)]
        [TestCase(0.35d, 0d)]
        public void DesktopAndVrSpamStillMoveButAreClearlySlowerThanAllGood(double period, double start)
        {
            double time = SimulateSchedule(start, period, out var boat, out var rhythm);
            double goodTime = Simulate(0.15d, true, out _, out _);
            Assert.That(boat.HasReachedGoal, Is.True);
            Assert.That(boat.Distance, Is.GreaterThan(0f));
            Assert.That(time, Is.InRange(90d, 130d));
            Assert.That(time, Is.GreaterThan(goodTime * 1.5d));
            Assert.That(rhythm.OffBeatCount, Is.GreaterThan(rhythm.PerfectCount + rhythm.GoodCount));
            TestContext.WriteLine($"60 Hz, spam every {period:F2} s from {start:F2} s: goal at {time:F3} s");
        }

        public static double Simulate(double offset, bool input, out BoatSpeedModel boat, out RhythmRowingModel rhythm, int hz = 60) =>
            SimulateSchedule(input ? RhythmRowingModel.LeadSeconds + offset : double.PositiveInfinity,
                RhythmRowingModel.DefaultInterval, out boat, out rhythm, hz);

        private static double SimulateSchedule(double nextStroke, double period, out BoatSpeedModel boat, out RhythmRowingModel rhythm, int hz = 60)
        {
            boat = new BoatSpeedModel(); rhythm = new RhythmRowingModel();
            float dt = 1f / hz;
            for (int frame = 1; frame <= 300 * hz; frame++)
            {
                rhythm.Tick(dt);
                if (rhythm.Elapsed + 1e-6 >= nextStroke) { rhythm.Stroke(); nextStroke += period; }
                boat.Tick(dt, rhythm.StrokePower);
                if (boat.HasReachedGoal) return frame / (double)hz;
            }
            return 300d;
        }

        [Test]
        public void NoInputNeverMovesAndStoppingAfterHitsCoastsToRest()
        {
            Simulate(0d, false, out var boat, out var idle);
            Assert.That(boat.Distance, Is.Zero); Assert.That(boat.HasReachedGoal, Is.False);
            Assert.That(idle.PerfectCount + idle.GoodCount + idle.OffBeatCount, Is.Zero);
            var rhythm = new RhythmRowingModel(); rhythm.Tick(1.5d); rhythm.Stroke();
            for (int i = 0; i < 1800; i++) { rhythm.Tick(1f / 60f); boat.Tick(1f / 60f, rhythm.StrokePower); }
            Assert.That(boat.Distance, Is.GreaterThan(0f).And.LessThan(160f));
            Assert.That(boat.Speed, Is.Zero);
        }

        [TestCase(0, 1.0d)]
        [TestCase(4, 1.0d)]
        [TestCase(3, 1.3d)]
        public void RingsAreConcentricAtExactlyOneOnBeatAndThreeBeforeApproach(int index, double interval)
        {
            var model = new RhythmRowingModel(interval);
            model.Tick(model.BeatTime(index) - 0.9d);
            Assert.That(model.RingScale, Is.EqualTo(3f).Within(1e-3));
            model.Tick(0.9d);
            Assert.That(model.RingScale, Is.EqualTo(1f).Within(1e-3));
        }

        [Test]
        public void InvalidTimeDoesNotAdvanceOrProduceDrive()
        {
            var model = new RhythmRowingModel();
            model.Tick(double.NaN); model.Tick(double.PositiveInfinity); model.Tick(-1d); model.Tick(0d);
            Assert.That(model.Elapsed, Is.Zero); Assert.That(model.Drive, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => new RhythmRowingModel(0d));
        }
    }
}
