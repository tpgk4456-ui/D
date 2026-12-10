using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class BoatMissionModelTests
    {
        [Test]
        public void BailingRisesAtDesignRatePausesAndClamps()
        {
            var water = new BailingModel();
            water.Tick(10f);
            Assert.That(water.Level, Is.EqualTo(0.12f).Within(0.000001f));
            water.Tick(50f, true);
            water.Tick(float.NaN); water.Tick(float.PositiveInfinity); water.Tick(-10);
            Assert.That(water.Level, Is.EqualTo(0.12f).Within(0.000001f));
            water.Tick(1000f);
            Assert.That(water.Level, Is.EqualTo(1f));
            water.SetLevel(-1f);
            Assert.That(water.Level, Is.Zero);
        }

        [Test]
        public void EfficiencyIsFlatUntilPointThreeAndFallsToPointSixFiveAtFullWater()
        {
            var water = new BailingModel();
            Assert.That(water.Efficiency, Is.EqualTo(1f));
            water.SetLevel(0.3f);
            Assert.That(water.Efficiency, Is.EqualTo(1f).Within(0.000001f));
            water.SetLevel(0.65f);
            Assert.That(water.Efficiency, Is.EqualTo(0.825f).Within(0.000001f));
            water.SetLevel(1f);
            Assert.That(water.Efficiency, Is.EqualTo(0.65f));
            var rowing = new RowingModel(0.2f) { Efficiency = water.Efficiency };
            rowing.AddPull(2f, 1f);
            Assert.That(rowing.Progress, Is.EqualTo(0.265f).Within(0.000001f));
            rowing.Tick(1f, keyboardDebug: true);
            Assert.That(rowing.Progress, Is.EqualTo(0.31f).Within(0.000001f));
        }

        [Test]
        public void ScoopRequiresWaterAndOneFillRemovesExactlyOneToss()
        {
            var water = new BailingModel();
            Assert.That(water.Fill(), Is.False);
            Assert.That(water.Toss(), Is.False);
            water.SetLevel(0.5f);
            Assert.That(water.Fill(), Is.True);
            Assert.That(water.Fill(), Is.False);
            Assert.That(water.Level, Is.EqualTo(0.5f));
            Assert.That(water.Toss(), Is.True);
            Assert.That(water.Level, Is.EqualTo(0.35f).Within(0.000001f));
            Assert.That(water.Toss(), Is.False);
            water.SetLevel(0.01f); water.Fill(); water.Toss();
            Assert.That(water.Level, Is.Zero);
        }

        [Test]
        public void StartingFloodEmptiesInSixTossesIncludingContinuedIngress()
        {
            var water = new BailingModel(BailingModel.MissionStartLevel);
            int tosses = 0;
            while (water.Level > 0f && tosses < 10)
            {
                water.Tick(0.7f); water.Fill(); water.Toss(); tosses++;
            }
            Assert.That(tosses, Is.EqualTo(6));
            Assert.That(water.Level, Is.Zero);
        }

        [Test]
        public void LeanOrStationaryHandBlockAvoidsBarrel()
        {
            var barrel = new RollingBarrelModel();
            barrel.Begin();
            Assert.That(barrel.Begin(), Is.False, "Only one barrel at a time");
            Assert.That(barrel.Resolve(0.25f, false), Is.EqualTo(BarrelResult.Avoided));
            barrel.Begin();
            Assert.That(barrel.Resolve(-0.3f, false), Is.EqualTo(BarrelResult.Avoided));
            barrel.Begin();
            Assert.That(barrel.Resolve(0f, true), Is.EqualTo(BarrelResult.Blocked));
        }

        [Test]
        public void BarrelCostsPointZeroFiveOnceAndGivesOneSecondInvulnerability()
        {
            var barrel = new RollingBarrelModel();
            var rowing = new RowingModel(0.5f);
            barrel.Begin();
            if (barrel.Resolve(0, false) == BarrelResult.Hit) rowing.PushBack(RollingBarrelModel.Penalty);
            Assert.That(rowing.Progress, Is.EqualTo(0.45f).Within(0.000001f));
            Assert.That(barrel.Resolve(0, false), Is.EqualTo(BarrelResult.None));
            barrel.Begin();
            Assert.That(barrel.Resolve(0, false), Is.EqualTo(BarrelResult.Avoided));
            barrel.Tick(0.99f);
            Assert.That(barrel.Invulnerability, Is.GreaterThan(0));
            barrel.Tick(0.02f);
            barrel.Begin();
            Assert.That(barrel.Resolve(0, false), Is.EqualTo(BarrelResult.Hit));
        }
    }
}
