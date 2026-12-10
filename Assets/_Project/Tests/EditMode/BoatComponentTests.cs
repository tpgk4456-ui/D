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
        public void BoomReportsDuckingAtTheCrossingAndFreezesDuringDialogue()
        {
            var progress = Create("Progress").AddComponent<BoatProgress>();
            var head = Create("Head").transform;
            head.localPosition = Vector3.up * 1.7f;
            var pose = Create("Pose").AddComponent<BodyPoseDetector>();
            pose.head = head;
            pose.Calibrate();
            var boom = Create("Boom").AddComponent<SwingingBoom>();
            boom.Configure(progress, pose, minimumInterval: 8f, maximumInterval: 8f);
            int warnings = 0, dodges = 0;
            boom.OnWarning += () => warnings++;
            boom.OnDodged += () => dodges++;
            boom.Paused = true;
            boom.Step(20f);
            Assert.That(warnings, Is.Zero);
            boom.Paused = false;
            boom.Step(6.5f);
            Assert.That(warnings, Is.EqualTo(1));
            boom.Step(1.5f);
            head.localPosition = Vector3.up;
            boom.Step(0.5f);
            Assert.That(dodges, Is.Zero, "Do not report success until the swing finishes");
            boom.Step(0.5f);
            Assert.That(dodges, Is.EqualTo(1));
            boom.Step(0f);
            Assert.That(dodges, Is.EqualTo(1));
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
            storm.Step(90f);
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
        public void BoomWarnsThenPenalizesStandingHeadOnlyOncePerSwing()
        {
            var progress = Create("Progress").AddComponent<BoatProgress>();
            progress.Model.SetProgress(0.8f);
            Transform head = Create("Head").transform;
            head.localPosition = Vector3.up * 2f;
            var pose = head.gameObject.AddComponent<BodyPoseDetector>();
            pose.head = head;
            pose.Calibrate();
            var hitbox = Create("Head Hitbox").AddComponent<HeadHitbox>();
            var boom = Create("Boom").AddComponent<SwingingBoom>();
            boom.Configure(progress, pose, minimumInterval: 8f, maximumInterval: 8f);
            int shakes = 0;
            boom.OnCameraShake.AddListener(() => shakes++);
            boom.Step(6.5f);
            Assert.That(boom.Phase, Is.EqualTo(BoomPhase.Warning));
            boom.OnHeadHit(hitbox);
            Assert.That(progress.Progress, Is.EqualTo(0.8f));
            boom.Step(1.49f);
            Assert.That(boom.Phase, Is.EqualTo(BoomPhase.Warning));
            boom.Step(0.02f);
            Assert.That(boom.Phase, Is.EqualTo(BoomPhase.Swinging));
            head.localPosition = Vector3.up * 1.5f;
            boom.OnHeadHit(hitbox);
            Assert.That(shakes, Is.Zero);
            head.localPosition = Vector3.up * 2f;
            boom.OnHeadHit(hitbox);
            boom.OnHeadHit(hitbox);
            Assert.That(progress.Progress, Is.EqualTo(0.7f).Within(0.000001f));
            Assert.That(shakes, Is.EqualTo(1));
            boom.Step(1f);
            Assert.That(boom.Phase, Is.EqualTo(BoomPhase.Waiting));
        }

        [Test]
        public void RowerRotatesBothArmsRelativeToTheirOriginalPose()
        {
            Transform left = Create("Left arm").transform;
            Transform right = Create("Right arm").transform;
            left.localRotation = Quaternion.Euler(0f, 0f, 15f);
            right.localRotation = Quaternion.Euler(0f, 0f, -15f);
            Quaternion leftRest = left.localRotation;
            Quaternion rightRest = right.localRotation;
            var rower = Create("Disciple").AddComponent<DiscipleRower>();
            rower.Configure(left, right, 30f, 1f);
            rower.Step(0.25f);
            Assert.That(Quaternion.Angle(left.localRotation, leftRest * Quaternion.Euler(30f, 0f, 0f)), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(right.localRotation, rightRest * Quaternion.Euler(30f, 0f, 0f)), Is.LessThan(0.01f));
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
