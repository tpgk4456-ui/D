using System.Collections.Generic;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class BoatComponentTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();

        private GameObject Create(string name)
        {
            var result = new GameObject(name);
            objects.Add(result);
            return result;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = objects.Count - 1; i >= 0; i--) Object.DestroyImmediate(objects[i]);
            objects.Clear();
        }


        [Test]
        public void StormClockPausesAndLightRemainsLockedUntilDialogueCompletion()
        {
            Create("XR Interaction Manager").AddComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
            var progress = Create("Progress").AddComponent<BoatProgress>();
            var storm = Create("Storm").AddComponent<StormEvents>();
            storm.Init(progress, progress.transform);
            storm.StoryControlled = true;
            storm.Paused = true;
            int revealed = 0, chosen = 0;
            storm.OnLightRevealed += () => revealed++;
            storm.OnLightChosen += () => chosen++;
            storm.Step(100f);
            Assert.That(storm.Elapsed, Is.Zero);
            Assert.That(revealed, Is.Zero);
            storm.Paused = false;
            storm.Step(119.9f);
            Assert.That(revealed, Is.Zero, "Timeout counts 120 unpaused seconds");
            storm.Step(0.1f);
            Assert.That(revealed, Is.EqualTo(1));
            storm.RevealPaused = true;
            storm.Step(100f);
            Assert.That(storm.Reveal.Brightness, Is.Zero, "Dialogue freezes the visual reveal clock too");
            storm.RevealPaused = false;
            storm.Step(LightRevealModel.FadeSeconds + LightRevealModel.ApproachSeconds);
            Assert.That(storm.CanChooseLight, Is.False);
            Assert.That(storm.ChooseLight(), Is.False);
            storm.AllowLightSelection();
            Assert.That(storm.CanChooseLight, Is.True);
            Assert.That(storm.ChooseLight(), Is.True);
            Assert.That(storm.ChooseLight(), Is.False);
            storm.Step(100f); // Story completion owns SceneFlow, not the old invitation timer.
            Assert.That(chosen, Is.EqualTo(1));
        }


        [Test]
        public void RowerRespondsToJudgmentInsteadOfFreeRunningAndFreezesWithTheMission()
        {
            Transform left = Create("Left arm").transform, right = Create("Right arm").transform;
            left.localRotation = Quaternion.Euler(0f, 0f, 15f);
            right.localRotation = Quaternion.Euler(0f, 0f, -15f);
            Quaternion leftRest = left.localRotation, rightRest = right.localRotation;
            var progress = Create("Progress").AddComponent<BoatProgress>();
            var rowing = Create("Swing rowing").AddComponent<SwingRowing>();
            rowing.progress = progress;
            rowing.Rhythm.Tick(RhythmRowingModel.LeadSeconds);
            Assert.That(rowing.StrokePower, Is.Zero);
            var rower = Create("Disciple").AddComponent<DiscipleRower>();
            rower.Configure(left, right, rowing, 30f);
            rower.ApplyStroke();
            Assert.That(Quaternion.Angle(left.localRotation, leftRest), Is.LessThan(0.51f), "Idle is tiny without a judged stroke");
            rowing.Rhythm.Stroke();
            rowing.Rhythm.Tick(0.5d); rower.ApplyStroke();
            Assert.That(rower.ArmPullDegrees, Is.EqualTo(24f).Within(0.01f));
            Assert.That(Quaternion.Angle(left.localRotation, leftRest), Is.GreaterThan(10f));
            Assert.That(Quaternion.Angle(right.localRotation, rightRest), Is.GreaterThan(10f));
            Quaternion pose = left.localRotation;
            progress.Model.Paused = true;
            rowing.Step(10f);
            Assert.That(rowing.Rhythm.Elapsed, Is.EqualTo(RhythmRowingModel.LeadSeconds + 0.5d));
            rower.ApplyStroke();
            Assert.That(left.localRotation, Is.EqualTo(pose));
        }

        [TestCase(50)]
        [TestCase(60)]
        public void ExplicitRhythmPowerReachesGoalEvenWhenAttachedRowingHasNoInput(int hz)
        {
            var progress = Create("Progress").AddComponent<BoatProgress>();
            progress.rowing = progress.gameObject.AddComponent<SwingRowing>();
            progress.rowing.progress = progress;
            var rhythm = new RhythmRowingModel();
            float dt = 1f / hz;
            int nextBeat = 0;
            for (int i = 0; i < 60 * hz && !progress.Model.HasReachedGoal; i++)
            {
                rhythm.Tick(dt);
                if (rhythm.Elapsed + 1e-6 >= rhythm.BeatTime(nextBeat))
                {
                    Assert.That(rhythm.Stroke().Grade, Is.EqualTo(RowingGrade.Perfect));
                    nextBeat++;
                }
                progress.Step(dt, rhythm.StrokePower);
            }
            Assert.That(progress.rowing.StrokePower, Is.Zero, "Explicit power must not read the idle input component");
            Assert.That(progress.Model.HasReachedGoal, Is.True);
            Assert.That(rhythm.Elapsed, Is.InRange(35d, 42d));
            Assert.That(rhythm.PerfectCount, Is.GreaterThan(30));
            Assert.That(rhythm.OffBeatCount, Is.Zero);
        }

        [Test]
        public void RowingGoalAnchorsReveal120MetresFromTravelledBoatAndCoastsToStop()
        {
            Create("XR Interaction Manager").AddComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
            var progress = Create("Progress").AddComponent<BoatProgress>();
            progress.transform.SetPositionAndRotation(new Vector3(12f, 0f, -100f), Quaternion.Euler(0f, 32f, 0f));
            var travel = progress.gameObject.AddComponent<BoatTravel>(); travel.Configure(progress);
            var storm = Create("Storm").AddComponent<StormEvents>();
            storm.Init(progress, progress.transform);
            for (int i = 0; i < 2500 && !progress.Model.HasReachedGoal; i++) progress.Step(0.02f, 1f);
            Vector3 expectedOrigin = travel.StartPosition + travel.StartForward * progress.Distance;
            float speed = progress.Speed;
            storm.Step(0.02f);
            Assert.That(storm.LightRevealed, Is.True);
            Assert.That(storm.Elapsed, Is.LessThan(120f));
            Assert.That(Vector3.Distance(storm.LightTarget.position,
                expectedOrigin + Vector3.up * 1.7f + (Quaternion.AngleAxis(LightRevealModel.BearingDegrees, Vector3.up) * travel.StartForward) * 120f), Is.LessThan(1e-4f));
            Assert.That(progress.Model.RowingStopped, Is.True);
            Assert.That(progress.Speed, Is.EqualTo(speed));
            Vector3 anchor = storm.LightTarget.position;
            progress.Step(2.02f, 1f); travel.Apply();
            Assert.That(progress.Speed, Is.Zero);
            Assert.That(Vector3.Distance(storm.LightTarget.position, anchor), Is.LessThan(1e-4f), "Light updates only on the reveal step");
            storm.Step(21.1f);
            Assert.That(Vector3.Distance(storm.LightTarget.position,
                progress.transform.position + Vector3.up * 1.7f + (Quaternion.AngleAxis(LightRevealModel.BearingDegrees, Vector3.up) * travel.StartForward) * 60f), Is.LessThan(1e-4f));
        }

        [Test]
        public void LongArrivalFrameStillKeepsSixtyMetresAfterTheFinalCoast()
        {
            Create("XR Interaction Manager").AddComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
            var progress = Create("Progress").AddComponent<BoatProgress>();
            var travel = progress.gameObject.AddComponent<BoatTravel>(); travel.Configure(progress);
            progress.Step(3f, 1f);
            var storm = Create("Storm").AddComponent<StormEvents>(); storm.Init(progress, progress.transform);
            storm.timeout = 0f; storm.Step(0f); storm.Step(21.1f);
            Assert.That(storm.CanChooseLight, Is.True);
            progress.Step(2.1f); travel.Apply(); storm.Step(0f);
            Assert.That(Vector3.ProjectOnPlane(storm.LightTarget.position - progress.transform.position, Vector3.up).magnitude,
                Is.EqualTo(60f).Within(0.001f));
        }

        [Test]
        public void CalmStopsRainAndWindAndRestoresConfiguredLightIntensity()
        {
            var rain = Create("Rain").AddComponent<ParticleSystem>();
            var wind = Create("Wind").AddComponent<AudioSource>();
            var sun = Create("Sun").AddComponent<Light>();
            var weather = Create("Weather").AddComponent<WeatherController>();
            weather.Configure(rain, wind, sun, 300f, 0.7f, 0.2f, 1.3f);
            weather.SetStorm();
            Assert.That(rain.emission.enabled, Is.True);
            Assert.That(wind.volume, Is.EqualTo(0.7f).Within(0.000001f));
            Assert.That(sun.intensity, Is.EqualTo(0.2f).Within(0.000001f));
            weather.SetCalm();
            Assert.That(rain.emission.enabled, Is.False);
            Assert.That(wind.volume, Is.Zero);
            Assert.That(sun.intensity, Is.EqualTo(1.3f).Within(0.000001f));
        }

        [Test]
        public void WalkingDirectorCreatesFixedOneHundredTenMetreTargetAndReusesDefaultStages()
        {
            Transform origin = Create("Origin").transform;
            Transform head = Create("Head").transform;
            head.SetParent(origin, false);
            head.localPosition = Vector3.up * 1.7f;
            var gauge = origin.gameObject.AddComponent<WindUpGauge>();
            var player = new PlayerContext { originRoot = origin, head = head, gauge = gauge };
            var director = Create("Director").AddComponent<WalkOnWaterDirector>();
            director.playOnStart = false;
            director.Init(player);
            Vector3 targetPosition = director.lightTarget.position;
            Assert.That(targetPosition, Is.EqualTo(new Vector3(0f, 1.7f, 110f)));
            Assert.That(gauge.lightTarget, Is.SameAs(director.lightTarget));
            Assert.That(director.spawner.sections.Count, Is.EqualTo(5));
            Assert.That(director.spawner.playOnStart, Is.False);
            Assert.That(director.spawner.driveRunTimer, Is.False);
            origin.position += Vector3.forward * 10f;
            Assert.That(director.lightTarget.position, Is.EqualTo(targetPosition));
            director.Stop();
        }
    }
}
