using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class ObstacleSpawnerTests
    {
        private GameObject root;
        private GameObject light;
        private ObstacleSpawner spawner;
        private List<StageSection> sections;
        private PlayerContext player;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Player");
            var head = new GameObject("Head").transform;
            head.SetParent(root.transform, false);
            head.localPosition = Vector3.up * 1.7f;
            var left = new GameObject("Left").transform;
            var right = new GameObject("Right").transform;
            left.SetParent(root.transform, false);
            right.SetParent(root.transform, false);
            light = new GameObject("Light");
            light.transform.position = new Vector3(0f, 1.7f, 50f);
            var gauge = root.AddComponent<WindUpGauge>();
            var pose = root.AddComponent<BodyPoseDetector>();
            pose.head = head;
            pose.Calibrate();
            player = new PlayerContext
            {
                head = head, leftHand = left, rightHand = right, originRoot = root.transform,
                gauge = gauge, pose = pose, lightTarget = light.transform
            };
            spawner = root.AddComponent<ObstacleSpawner>();
            spawner.playOnStart = false;
            sections = DefaultStageFactory.Create();
            spawner.Init(player, sections);
        }

        [TearDown]
        public void TearDown()
        {
            spawner.Stop();
            RunStats.Current.Dispose();
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(light);
            foreach (StageSection section in sections)
            {
                Object.DestroyImmediate(section.pattern);
                Object.DestroyImmediate(section);
            }
        }

        [Test]
        public void DirectorUsesSuppliedStageAssetsAndProgressRoute()
        {
            var director = root.AddComponent<WalkOnWaterDirector>();
            director.playOnStart = false;
            director.Init(player, spawner, sceneFlow: root.AddComponent<SceneFlow>(), target: light.transform);
            Assert.That(spawner.sections, Is.EqualTo(sections));
            Assert.That(spawner.UsesWalkProgress, Is.True);
            director.Begin();
            Assert.That(spawner.IsPlaying, Is.True);
            director.Begin();
            Assert.That(root.GetComponentsInChildren<HandDeflector>().Length, Is.EqualTo(2));
            root.transform.position = Vector3.forward * 49f;
            director.Step(0f);
            Assert.That(director.HasArrived, Is.False, "Proximity alone must not skip the required WaveWall");
            director.Stop();
            Assert.That(sections.All(section => section != null && section.pattern != null), Is.True);
        }

        [TestCase(1.2f)]
        [TestCase(4.2f)]
        [TestCase(4.5f)]
        public void CompleteWalkRunsEachAuthoredEncounterOnceBeforeArrival(float speed)
        {
            light.transform.position = new Vector3(0f, 1.7f, 110f);
            spawner.ConfigureWalkProgress(player.head.position, light.transform.position);
            var arm = root.AddComponent<ArmSwingLocomotion>(); arm.head = player.head;
            typeof(ArmSwingLocomotion).GetProperty("CurrentSpeed").SetValue(arm, speed);
            int warnings = 0, passed = 0;
            System.Action<ObstacleBase, ObstacleSide> warn = (o, side) => { if (o.Context == player) warnings++; };
            System.Action<ObstacleBase> pass = o => { if (o.Context == player) passed++; };
            ObstacleEvents.OnWarning += warn; ObstacleEvents.OnPassed += pass;
            try
            {
                spawner.Play();
                for (int frame = 0; frame < 20000 && spawner.IsPlaying; frame++)
                {
                    root.transform.position += Vector3.forward * speed * .01f;
                    player.head.localPosition = Vector3.up * 1.2f;
                    if (spawner.ActiveObstacles.Any(o => o is FloatingDebris)) player.head.localPosition += Vector3.right * 2.5f;
                    spawner.Step(.01f);
                    foreach (var obstacle in spawner.ActiveObstacles.ToArray()) obstacle.Step(.01f);
                }
                Assert.That(warnings, Is.EqualTo(8)); Assert.That(passed, Is.EqualTo(8));
                Assert.That(spawner.RequiredEncountersComplete, Is.True);
                Assert.That(spawner.IsPlaying, Is.False);
                Assert.That(spawner.CurrentSectionIndex, Is.EqualTo(5));
                Assert.That(root.transform.position.z, Is.GreaterThanOrEqualTo(110f));
            }
            finally { ObstacleEvents.OnWarning -= warn; ObstacleEvents.OnPassed -= pass; }
        }

        [Test]
        public void RequiredTelegraphAllowsRunningPastFarEdgeAndOnlyCapsFourMetresBeyondIt()
        {
            sections[0].pattern.entries.Clear();
            sections[0].pattern.entries.Add(new ObstacleEntry { time = 0f, type = ObstacleType.Lightning, required = true });
            spawner.ConfigureWalkProgress(player.head.position, light.transform.position);
            spawner.Play(); spawner.Step(0f);
            ObstacleBase lightning = spawner.ActiveObstacles.Single();
            root.transform.position = new Vector3(2f, 0f, 3f); spawner.Step(.1f);
            Assert.That(root.transform.position, Is.EqualTo(new Vector3(2f, 0f, 3f)));
            root.transform.position = new Vector3(2f, 0f, 30f); spawner.Step(.1f);
            Assert.That(root.transform.position.z, Is.EqualTo(6.2f).Within(.001f));
            Assert.That(root.transform.position.x, Is.EqualTo(2f));
            root.transform.position = Vector3.back; spawner.Step(0f);
            Assert.That(root.transform.position.z, Is.EqualTo(-1f));
            spawner.Paused = player.gauge.Paused = true;
            float elapsed = spawner.SectionElapsed; spawner.Step(10f); lightning.Step(10f);
            Assert.That(spawner.SectionElapsed, Is.EqualTo(elapsed));
            Assert.That(lightning.Phase, Is.EqualTo(ObstaclePhase.Telegraph));
            spawner.Paused = player.gauge.Paused = false;
            lightning.Step(5f); spawner.Step(0f);
            root.transform.position = Vector3.forward * 10f; spawner.Step(0f);
            Assert.That(root.transform.position.z, Is.EqualTo(10f));
        }

        [Test]
        public void CancelledRequiredObstacleIsRetriedRatherThanUnlockingTheSection()
        {
            spawner.ConfigureWalkProgress(player.head.position, light.transform.position);
            spawner.Play();
            spawner.Step(5f);
            var first = spawner.ActiveObstacles.Single();
            first.Cancel();
            spawner.Step(0f);
            Assert.That(spawner.ActiveObstacles, Is.Empty);
            spawner.Step(0.81f);
            Assert.That(spawner.ActiveObstacles.Single(), Is.Not.SameAs(first));
            Assert.That(spawner.RequiredEncountersComplete, Is.False);
            Assert.That(spawner.CurrentSectionIndex, Is.Zero);
        }

        [Test]
        public void TimedFallbackTraversesAllSectionsAndFinishesOnceAtNominalDuration()
        {
            var changed = new List<string>(); int finished = 0;
            spawner.OnSectionChanged += section => changed.Add(section.sectionName);
            spawner.OnAllSectionsFinished += () => finished++;
            float total = sections.Sum(section => section.duration);
            spawner.Play(); spawner.Step(total - .1f);
            Assert.That(spawner.CurrentSection, Is.SameAs(sections[4]));
            spawner.Step(.2f); spawner.Step(5f);
            Assert.That(changed, Is.EqualTo(new[] { "Practice", "DebrisField", "Storm", "WaveWall", "Arrival" }));
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(RunStats.Current.Time, Is.EqualTo(total).Within(.00001f));
            Assert.That(spawner.IsPlaying, Is.False); Assert.That(spawner.ActiveObstacles, Is.Empty);
            Assert.That(root.GetComponentsInChildren<HandDeflector>(), Is.Empty);
        }

        [Test]
        public void SpawnerCreatesOneTriggerSpherePerHandAndRemovesOnlyItsOwnObjectsOnStop()
        {
            spawner.Play();
            HandDeflector[] hands = root.GetComponentsInChildren<HandDeflector>();
            Assert.That(hands.Length, Is.EqualTo(2));
            foreach (HandDeflector hand in hands)
            {
                Assert.That(hand.GetComponent<SphereCollider>().isTrigger, Is.True);
                Assert.That(hand.GetComponent<Rigidbody>().isKinematic, Is.True);
            }
            spawner.Stop();
            Assert.That(root.GetComponentsInChildren<HandDeflector>(), Is.Empty);
            Assert.That(player.leftHand, Is.Not.Null);
            Assert.That(player.rightHand, Is.Not.Null);
        }

        [Test]
        public void TimedFallbackSortsEntriesAndWaitsForBarrelResolutionAndRecovery()
        {
            sections[0].duration = 5f; sections[0].pattern.entries.Clear();
            sections[0].pattern.entries.Add(new ObstacleEntry { time = .6f, type = ObstacleType.FloatingDebris });
            sections[0].pattern.entries.Add(new ObstacleEntry { time = .2f, type = ObstacleType.FloatingDebris });
            spawner.Play(); spawner.Step(.19f); Assert.That(spawner.ActiveObstacles, Is.Empty);
            spawner.Step(.02f); ObstacleBase first = spawner.ActiveObstacles.Single();
            spawner.Step(1f); Assert.That(spawner.ActiveObstacles.Count, Is.EqualTo(1));
            player.head.position = first.transform.position + Vector3.forward * 2f;
            first.Step(0f); spawner.Step(0f); spawner.Step(.79f); Assert.That(spawner.ActiveObstacles, Is.Empty);
            spawner.Step(.02f); Assert.That(spawner.ActiveObstacles.Count, Is.EqualTo(1));
            var next = spawner.ActiveObstacles.Single(); spawner.Step(5f);
            Assert.That(next == null, Is.True);
            Assert.That(RunStats.Current.DodgesPerType[ObstacleType.FloatingDebris], Is.EqualTo(1));
        }

        [Test]
        public void BunchedBodyActionsWaitForResolutionAndRecoveryGap()
        {
            sections[0].pattern.entries.Clear();
            sections[0].pattern.entries.Add(new ObstacleEntry { time = 0f, type = ObstacleType.SideWave });
            sections[0].pattern.entries.Add(new ObstacleEntry { time = 0f, type = ObstacleType.Lightning });
            spawner.Play();
            Assert.That(spawner.ActiveObstacles.Count, Is.EqualTo(1));
            spawner.Step(0.1f);
            Assert.That(spawner.ActiveObstacles.Count, Is.EqualTo(1));
            spawner.ActiveObstacles[0].Step(5f);
            spawner.Step(0f);
            spawner.Step(0.79f);
            Assert.That(spawner.ActiveObstacles, Is.Empty);
            spawner.Step(0.02f);
            Assert.That(spawner.ActiveObstacles.Single().Type, Is.EqualTo(ObstacleType.Lightning));
        }

        [Test]
        public void CompletedObstaclesAreCleanedOnNextSpawnerStep()
        {
            spawner.Play();
            spawner.Step(0f);
            ObstacleBase obstacle = spawner.ActiveObstacles[0];
            player.head.position = obstacle.transform.position + Vector3.forward * 2f;
            obstacle.Step(0f);
            spawner.Step(0f);
            Assert.That(spawner.ActiveObstacles, Is.Empty);
            Assert.That(obstacle == null, Is.True);
            Assert.That(RunStats.Current.DodgesPerType[ObstacleType.FloatingDebris], Is.EqualTo(1));
        }

        [Test]
        public void ProgressRunNeverSpawnsFromClockOrWhileSinkingOrRescuing()
        {
            sections[0].pattern.entries.Clear();
            sections[0].pattern.entries.Add(new ObstacleEntry { time = sections[0].duration * .5f,
                type = ObstacleType.Lightning, required = true });
            spawner.ConfigureWalkProgress(player.head.position, light.transform.position);
            spawner.Play(); spawner.Step(100f);
            Assert.That(spawner.ActiveObstacles, Is.Empty, "Standing still cannot start a distance encounter by elapsed time");
            var sink = root.AddComponent<SinkRescueController>(); player.sinkController = sink;
            sink.gauge = player.gauge;
            sink.InvokeLifecycle("OnEnable"); // EditMode does not subscribe the gauge through Unity's lifecycle.
            player.gauge.SetSpring(0f); Assert.That(sink.IsSinking, Is.True);
            root.transform.position = Vector3.forward * 3f; spawner.Step(10f);
            Assert.That(spawner.ActiveObstacles, Is.Empty);
            var field = typeof(SinkRescueController).GetField("model", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var model = (SinkRescueModel)field.GetValue(sink); model.Tick(.1f, true);
            Assert.That(sink.State, Is.EqualTo(SinkRescueState.Rescuing)); spawner.Step(10f);
            Assert.That(spawner.ActiveObstacles, Is.Empty);
            model.Tick(2f, true); spawner.Step(0f);
            Assert.That(spawner.ActiveObstacles.Single().Type, Is.EqualTo(ObstacleType.Lightning));
            sink.InvokeLifecycle("OnDisable");
        }

        [Test]
        public void PlayingAgainResetsStatsAndDoesNotDuplicateHandHitboxes()
        {
            spawner.Play();
            spawner.Step(1f);
            ObstacleEvents.Hit(ObstacleType.Lightning);
            spawner.Play();
            Assert.That(RunStats.Current.Time, Is.Zero);
            Assert.That(RunStats.Current.HitsPerType[ObstacleType.Lightning], Is.Zero);
            Assert.That(root.GetComponentsInChildren<HandDeflector>().Length, Is.EqualTo(2));
        }

        [Test]
        public void DirectorCanReuseBoatStatsAndOwnTimerBeyondTheArrivalSchedule()
        {
            RunStats stats = RunStats.Reset();
            stats.Tick(25f);
            stats.RecordRescue();
            spawner.driveRunTimer = false;
            spawner.Play(false);
            spawner.Step(240f);
            Assert.That(RunStats.Current, Is.SameAs(stats));
            Assert.That(stats.Time, Is.EqualTo(25f));
            Assert.That(stats.Rescues, Is.EqualTo(1));
            // Finishing the schedule must not remove the continuing run's event subscriptions.
            int previousHits = stats.HitsPerType[ObstacleType.Lightning];
            ObstacleEvents.Hit(ObstacleType.Lightning);
            Assert.That(stats.HitsPerType[ObstacleType.Lightning], Is.EqualTo(previousHits + 1));
            stats.Tick(10f);
            Assert.That(stats.Time, Is.EqualTo(35f));
        }
    }
}
