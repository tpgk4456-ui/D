using EyesOnTheLight.Flow;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class StormLightningModelTests
    {
        [Test]
        public void SeedRepeatsIntervalsAndStrikeChoicesWithinDesignRanges()
        {
            var a = new StormLightningModel(2101);
            var b = new StormLightningModel(2101);
            int sheets = 0;
            for (int i = 0; i < 1000; i++)
            {
                Assert.That(a.Remaining, Is.EqualTo(b.Remaining));
                Assert.That(a.Remaining, Is.InRange(6f, 14f));
                Assert.That(a.Tick(a.Remaining, false, false), Is.True);
                Assert.That(b.Tick(b.Remaining, false, false), Is.True);
                Assert.That(a.Azimuth, Is.EqualTo(b.Azimuth).And.InRange(-70f, 70f));
                Assert.That(a.Distance, Is.EqualTo(b.Distance));
                Assert.That(a.BoltDuration, Is.EqualTo(b.BoltDuration).And.InRange(0.15f, 0.3f));
                Assert.That(a.ThunderDelay, Is.InRange(0.3f, 2f));
                Assert.That(a.Sheet, Is.EqualTo(b.Sheet));
                Assert.That(a.PulseCount, Is.EqualTo(b.PulseCount).And.InRange(2, 3));
                if (a.Sheet) sheets++;
            }
            Assert.That(sheets, Is.InRange(190, 310));
        }

        [Test]
        public void PausingFreezesScheduleAndDoesNotConsumeRandomChoices()
        {
            var a = new StormLightningModel(12);
            var b = new StormLightningModel(12);
            Assert.That(a.Tick(100f, true, false), Is.False);
            Assert.That(a.Remaining, Is.EqualTo(b.Remaining));
            a.Tick(a.Remaining, false, false); b.Tick(b.Remaining, false, false);
            Assert.That(a.Azimuth, Is.EqualTo(b.Azimuth));
            Assert.That(a.LastInterval, Is.EqualTo(b.LastInterval));
            float remaining = a.Remaining;
            a.Tick(float.NaN, false, false); a.Tick(float.PositiveInfinity, false, false); a.Tick(-1, false, false);
            Assert.That(a.Remaining, Is.EqualTo(remaining));
        }

        [Test]
        public void ReducedFlashingHalvesIntensityRemovesRestrikesAndPreservesSeedSequence()
        {
            var normal = new StormLightningModel(21);
            var reduced = new StormLightningModel(21);
            for (int i = 0; i < 30; i++)
            {
                normal.Tick(normal.Remaining, false, false);
                reduced.Tick(reduced.Remaining, false, true);
                Assert.That(reduced.IntensityScale, Is.EqualTo(normal.IntensityScale * 0.5f));
                Assert.That(reduced.PulseCount, Is.EqualTo(1));
                Assert.That(reduced.Azimuth, Is.EqualTo(normal.Azimuth));
                Assert.That(reduced.LastInterval, Is.EqualTo(normal.LastInterval));
            }
            Assert.That(StormLightningModel.PulseDuration, Is.LessThanOrEqualTo(0.12f));
            Assert.That(StormLightningModel.PulseSpacing * 3f, Is.GreaterThan(1f));
        }
    }
}
