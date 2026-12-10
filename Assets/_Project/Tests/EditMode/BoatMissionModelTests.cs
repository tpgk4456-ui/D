using EyesOnTheLight.Boat;
using NUnit.Framework;

namespace EyesOnTheLight.Tests
{
    public sealed class BoatMissionModelTests
    {
        [Test]
        public void BalanceUnlocksAtMidpointOr38UnpausedSecondsAndWavesGrowInThreePhases()
        {
            var balance = new BalanceModel();
            balance.Tick(100f, 0f, paused: true);
            balance.Tick(37f, 0f);
            Assert.That(balance.Unlocked, Is.False);
            balance.Tick(1.1f, 0f);
            Assert.That(balance.Phase, Is.EqualTo(1));
            float first = balance.WaveAmplitude;
            balance.Tick(5f, 0f);
            Assert.That(balance.Phase, Is.EqualTo(2));
            Assert.That(balance.WaveAmplitude, Is.GreaterThan(first));
            balance.Tick(5f, 0f);
            Assert.That(balance.Phase, Is.EqualTo(3));
            Assert.That(balance.WaveAmplitude, Is.EqualTo(12f));
            var early = new BalanceModel();
            early.Tick(0.02f, 0f, 0.45f);
            Assert.That(early.Active, Is.True);
        }

        [Test]
        public void CorrectCounterLeanReducesRollAndTwelveCumulativeSafeSecondsCompletes()
        {
            var idle = new BalanceModel();
            var balanced = new BalanceModel();
            double idleRoll = 0, balancedRoll = 0;
            for (int i = 0; i < 600; i++)
            {
                idle.Tick(0.02f, 0f, 0.45f);
                balanced.Tick(0.02f, balanced.DisturbanceDegrees / 12f, 0.45f);
                idleRoll += System.Math.Abs(idle.RollDegrees);
                balancedRoll += System.Math.Abs(balanced.RollDegrees);
            }
            Assert.That(balancedRoll, Is.LessThan(idleRoll * 0.2));
            balanced.Tick(0.02f, balanced.DisturbanceDegrees / 12f);
            Assert.That(balanced.SafeSeconds, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(balanced.Completed, Is.True);
            Assert.That(balanced.Active, Is.False);
        }

        [Test]
        public void UnsafeTimeRetainsSafeProgressAndSplashTemporarilySlowsRowingWithoutLockout()
        {
            var balance = new BalanceModel();
            balance.Tick(2f, 0f, 0.45f);
            float safe = balance.SafeSeconds;
            // Lean with the tilt to provoke a sustained rail splash.
            for (int i = 0; i < 400 && balance.Splashes == 0; i++)
                balance.Tick(0.02f, balance.DisturbanceDegrees >= 0f ? -1f : 1f);
            Assert.That(balance.Splashes, Is.GreaterThan(0));
            Assert.That(balance.SafeSeconds, Is.GreaterThanOrEqualTo(safe));
            Assert.That(balance.Efficiency, Is.EqualTo(0.65f));
            var rowing = new RowingModel(0.2f) { Efficiency = balance.Efficiency };
            rowing.AddPull(2f, 1f);
            Assert.That(rowing.Progress, Is.EqualTo(0.265f).Within(0.00001f));
            for (int i = 0; i < 200; i++) balance.Tick(0.02f, balance.DisturbanceDegrees / 12f);
            Assert.That(balance.Efficiency, Is.EqualTo(1f));
            for (int i = 0; i < 1000 && !balance.Completed; i++) balance.Tick(0.02f, balance.DisturbanceDegrees / 12f);
            Assert.That(balance.Completed, Is.True);
            Assert.That(System.Math.Abs(balance.RollDegrees), Is.LessThanOrEqualTo(BalanceModel.MaxRoll));
        }

        [Test]
        public void DialogueFreezesWaveRollSafeTimeAndPenaltyAndInvalidInputsAreIgnored()
        {
            var balance = new BalanceModel();
            balance.Tick(2f, -1f, 0.45f);
            float roll = balance.RollDegrees, safe = balance.SafeSeconds, time = balance.ActiveSeconds;
            float penalty = balance.PenaltyRemaining;
            balance.Tick(100f, 1f, paused: true);
            balance.Tick(float.NaN, 1f); balance.Tick(float.PositiveInfinity, 1f); balance.Tick(-1f, 1f);
            Assert.That(balance.RollDegrees, Is.EqualTo(roll));
            Assert.That(balance.SafeSeconds, Is.EqualTo(safe));
            Assert.That(balance.ActiveSeconds, Is.EqualTo(time));
            Assert.That(balance.PenaltyRemaining, Is.EqualTo(penalty));
        }

        [Test]
        public void LightIsInvisibleAt120MetresFadesBeforeApproachingAndNeverComesInside28Metres()
        {
            var light = new LightRevealModel();
            Assert.That(light.Distance, Is.EqualTo(120f));
            Assert.That(light.Brightness, Is.Zero);
            Assert.That(light.FigureOpacity, Is.Zero);
            light.Tick(0.05f);
            Assert.That(light.Brightness, Is.LessThan(0.001f));
            Assert.That(light.Distance, Is.EqualTo(120f));
            light.Tick(3.45f);
            Assert.That(light.Brightness, Is.EqualTo(0.5f).Within(0.001f));
            light.Tick(3.5f);
            Assert.That(light.Brightness, Is.EqualTo(1f));
            Assert.That(light.Distance, Is.EqualTo(120f));
            light.Tick(7f);
            Assert.That(light.Distance, Is.EqualTo(74f).Within(0.001f));
            Assert.That(light.FigureOpacity, Is.Zero);
            light.Tick(7f);
            Assert.That(light.Arrived, Is.True);
            Assert.That(light.Distance, Is.EqualTo(28f));
            Assert.That(light.FigureOpacity, Is.EqualTo(1f));
            light.Tick(1000f);
            Assert.That(light.Distance, Is.EqualTo(28f));
        }

        [Test]
        public void RevealClockPausesAndRejectsInvalidTime()
        {
            var light = new LightRevealModel();
            light.Tick(1f);
            float brightness = light.Brightness;
            light.Tick(100f, true); light.Tick(float.NaN); light.Tick(float.PositiveInfinity); light.Tick(-1f);
            Assert.That(light.Brightness, Is.EqualTo(brightness));
            Assert.That(light.Distance, Is.GreaterThanOrEqualTo(50f));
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
