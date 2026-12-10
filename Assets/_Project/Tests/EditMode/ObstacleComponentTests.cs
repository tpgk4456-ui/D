using System.Collections.Generic;
using EyesOnTheLight.Obstacles;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class ObstacleComponentTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();
        private PlayerContext player;
        private RunStats stats;

        private GameObject Create(string name)
        {
            var result = new GameObject(name);
            objects.Add(result);
            return result;
        }

        [SetUp]
        public void SetUp()
        {
            Transform root = Create("Origin").transform;
            Transform space = Create("Tracking space").transform;
            space.SetParent(root, false);
            Transform head = Create("Head").transform;
            head.SetParent(space, false);
            head.localPosition = Vector3.up * 1.7f;
            Transform left = Create("Left hand").transform;
            Transform right = Create("Right hand").transform;
            left.SetParent(space, false);
            right.SetParent(space, false);
            var pose = root.gameObject.AddComponent<BodyPoseDetector>();
            pose.head = head;
            pose.Calibrate();
            var gauge = root.gameObject.AddComponent<WindUpGauge>();
            gauge.head = head;
            gauge.lightTarget = Create("Light").transform;
            gauge.lightTarget.position = new Vector3(0f, 1.7f, 50f);
            gauge.Configure();
            player = new PlayerContext
            {
                head = head, leftHand = left, rightHand = right, originRoot = root,
                gauge = gauge, pose = pose, lightTarget = gauge.lightTarget
            };
            stats = RunStats.Reset();
        }

        private T Spawn<T>(ObstacleType type, ObstacleSide side = ObstacleSide.Left, ObstacleParameters parameters = null)
            where T : ObstacleBase
        {
            ObstacleBase obstacle = ObstacleFactory.Create(type, player, side, parameters);
            objects.Add(obstacle.gameObject);
            return (T)obstacle;
        }

        [TearDown]
        public void TearDown()
        {
            stats.Dispose();
            for (int i = objects.Count - 1; i >= 0; i--)
                if (objects[i] != null) Object.DestroyImmediate(objects[i]);
            objects.Clear();
        }

        [Test]
        public void StoryWarningsUseResolvedSideAndPassageIsDistinctFromDeflectionAndCancellation()
        {
            int warnings = 0, deflections = 0, passages = 0;
            ObstacleSide warnedSide = ObstacleSide.Auto;
            System.Action<ObstacleBase, ObstacleSide> warning = (obstacle, side) => { warnings++; warnedSide = side; };
            System.Action<FlyingDebris> deflection = debris => deflections++;
            System.Action<ObstacleBase> passage = obstacle => passages++;
            ObstacleEvents.OnWarning += warning;
            ObstacleEvents.OnDeflected += deflection;
            ObstacleEvents.OnPassed += passage;
            try
            {
                var cancelled = Spawn<FlyingDebris>(ObstacleType.FlyingDebris, ObstacleSide.Auto);
                Assert.That(warnedSide, Is.EqualTo(ObstacleSide.Left).Or.EqualTo(ObstacleSide.Right));
                cancelled.Cancel();
                Assert.That(passages, Is.Zero);
                var missed = Spawn<FlyingDebris>(ObstacleType.FlyingDebris);
                missed.Step(6f);
                Assert.That(passages, Is.EqualTo(1));
                Assert.That(deflections, Is.Zero, "A miss is not a hand deflection");
                var hit = Spawn<FlyingDebris>(ObstacleType.FlyingDebris);
                hit.Step(1.5f);
                hit.OnHeadHit(null);
                Assert.That(passages, Is.EqualTo(2), "Hit obstacles also finish their tutorial");
                var deflected = Spawn<FlyingDebris>(ObstacleType.FlyingDebris, ObstacleSide.Right);
                deflected.Step(1.5f);
                Assert.That(deflected.TryDeflect(Vector3.right * 2f, player.head.position), Is.True);
                Assert.That(deflections, Is.EqualTo(1));
                Assert.That(passages, Is.EqualTo(2));
                deflected.Step(0.5f);
                Assert.That(passages, Is.EqualTo(3));
                Assert.That(warnings, Is.EqualTo(4));
            }
            finally
            {
                ObstacleEvents.OnWarning -= warning;
                ObstacleEvents.OnDeflected -= deflection;
                ObstacleEvents.OnPassed -= passage;
            }
        }

        [TestCase(ObstacleType.FloatingDebris, 0f)]
        [TestCase(ObstacleType.FlyingDebris, 1.5f)]
        [TestCase(ObstacleType.SideWave, 2f)]
        [TestCase(ObstacleType.Lightning, 1.5f)]
        [TestCase(ObstacleType.WaveWall, 3f)]
        public void FactoryCreatesEachPrimitiveObstacleWithDesignWarning(ObstacleType type, float warning)
        {
            ObstacleBase obstacle = Spawn<ObstacleBase>(type);
            Assert.That(obstacle.Context, Is.SameAs(player));
            Assert.That(obstacle.telegraphDuration, Is.EqualTo(warning));
            Assert.That(obstacle.Phase, Is.EqualTo(warning == 0f ? ObstaclePhase.Active : ObstaclePhase.Telegraph));
            Assert.That(obstacle.activeVisual.GetComponent<Renderer>().sharedMaterial, Is.Not.Null);
        }

        [Test]
        public void FloatingDebrisIsSolidOnCollidingLayerAndOnlyCountsDodgeAfterPassing()
        {
            var debris = Spawn<FloatingDebris>(ObstacleType.FloatingDebris);
            Collider collider = debris.activeVisual.GetComponent<Collider>();
            Assert.That(collider.isTrigger, Is.False);
            Assert.That(Physics.GetIgnoreLayerCollision(player.originRoot.gameObject.layer, collider.gameObject.layer), Is.False);
            Assert.That(debris.transform.position.x, Is.Zero.Within(0.0001f));
            Assert.That(debris.transform.position.z, Is.InRange(0f, player.lightTarget.position.z));
            debris.OnHeadHit(null);
            Assert.That(player.gauge.Spring, Is.EqualTo(1f));
            debris.Step(100f);
            Assert.That(debris.IsComplete, Is.False);
            player.head.position = debris.transform.position + Vector3.forward * 2f;
            debris.Step(0f);
            debris.Step(1f);
            Assert.That(stats.DodgesPerType[ObstacleType.FloatingDebris], Is.EqualTo(1));
            Assert.That(stats.HitsPerType[ObstacleType.FloatingDebris], Is.Zero);
        }

        [Test]
        public void FlyingHitIsGatedByTelegraphAndOnlyReportsOnceWithCameraShake()
        {
            var debris = Spawn<FlyingDebris>(ObstacleType.FlyingDebris);
            int shakes = 0;
            System.Action<float> handler = strength => shakes++;
            ObstacleEvents.OnCameraShake += handler;
            try
            {
                debris.OnHeadHit(null);
                Assert.That(player.gauge.Spring, Is.EqualTo(1f));
                debris.Step(1.5f);
                debris.OnHeadHit(null);
                debris.OnHeadHit(null);
                Assert.That(player.gauge.Spring, Is.EqualTo(0.75f));
                Assert.That(stats.HitsPerType[ObstacleType.FlyingDebris], Is.EqualTo(1));
                Assert.That(stats.DodgesPerType[ObstacleType.FlyingDebris], Is.Zero);
                Assert.That(shakes, Is.EqualTo(1));
            }
            finally { ObstacleEvents.OnCameraShake -= handler; }
        }

        [TestCase(ObstacleSide.Left, -1f)]
        [TestCase(ObstacleSide.Right, 1f)]
        public void FlyingSpawnIsAtHeadHeightInSideAngleRange(ObstacleSide side, float sign)
        {
            var debris = Spawn<FlyingDebris>(ObstacleType.FlyingDebris, side, new ObstacleParameters { sideAngle = 75f });
            Vector3 delta = debris.transform.position - player.head.position;
            Assert.That(delta.y, Is.Zero.Within(0.0001f));
            Assert.That(Vector3.Angle(delta, player.Forward), Is.InRange(60f, 120f));
            Assert.That(Mathf.Sign(delta.x), Is.EqualTo(sign));
            Assert.That(debris.speed, Is.EqualTo(4f));
        }

        [Test]
        public void FlyingDeflectionRequiresActiveContactAndCannotHitAfterDeflection()
        {
            var debris = Spawn<FlyingDebris>(ObstacleType.FlyingDebris);
            Assert.That(debris.TryDeflect(Vector3.right * 2f, Vector3.zero), Is.False);
            debris.Step(1.5f);
            Assert.That(debris.TryDeflect(Vector3.right * 1.49f, Vector3.zero), Is.False);
            Assert.That(debris.TryDeflect(Vector3.right * 1.5f, Vector3.zero), Is.True);
            Assert.That(debris.GetComponent<Rigidbody>().isKinematic, Is.False);
            debris.OnHeadHit(null);
            debris.Step(0.5f);
            debris.Step(1f);
            Assert.That(player.gauge.Spring, Is.EqualTo(1f));
            Assert.That(stats.DodgesPerType[ObstacleType.FlyingDebris], Is.EqualTo(1));
        }

        [Test]
        public void HandSpeedExcludesOriginAndTrackingOffsetMotionButIncludesTrackedHandMotion()
        {
            var hand = Create("Hand hitbox");
            hand.transform.SetParent(player.leftHand, false);
            var deflector = hand.AddComponent<HandDeflector>();
            deflector.Configure(player.TrackingSpace);
            deflector.Sample(0.1f);
            player.originRoot.position += Vector3.forward * 10f;
            player.TrackingSpace.localPosition += Vector3.down;
            deflector.Sample(0.1f);
            Assert.That(deflector.Speed, Is.Zero.Within(0.0001f));
            player.leftHand.localPosition += Vector3.right * 0.15f;
            deflector.Sample(0.1f);
            Assert.That(deflector.Speed, Is.EqualTo(1.5f).Within(0.0001f));
            var debris = Spawn<FlyingDebris>(ObstacleType.FlyingDebris);
            debris.Step(1.5f);
            deflector.HandleTrigger(debris.activeVisual.GetComponent<Collider>());
            Assert.That(debris.IsDeflected, Is.True);
        }

        [TestCase(ObstacleSide.Left, 0.3f)]
        [TestCase(ObstacleSide.Right, -0.3f)]
        public void SideWaveUsesPoseAtImpactRatherThanAtWarning(ObstacleSide side, float lean)
        {
            var wave = Spawn<SideWave>(ObstacleType.SideWave, side);
            wave.Step(2f);
            wave.OnHeadHit(null);
            Assert.That(player.gauge.Spring, Is.EqualTo(1f));
            player.head.localPosition += Vector3.right * lean;
            wave.Step(0.25f);
            wave.Step(0.25f);
            Assert.That(player.gauge.Spring, Is.EqualTo(1f));
            Assert.That(stats.DodgesPerType[ObstacleType.SideWave], Is.EqualTo(1));
        }

        [Test]
        public void SideWaveHitCostsThirtyPercentAndPushesRootOneMetreAwayHorizontally()
        {
            var wave = Spawn<SideWave>(ObstacleType.SideWave);
            wave.Step(2.25f);
            Assert.That(player.gauge.Spring, Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(player.originRoot.position, Is.EqualTo(Vector3.back));
            wave.Step(1f);
            Assert.That(stats.HitsPerType[ObstacleType.SideWave], Is.EqualTo(1));
            Assert.That(stats.DodgesPerType[ObstacleType.SideWave], Is.Zero);
        }

        [Test]
        public void GaugeInvulnerabilityAlsoSuppressesSideWavePush()
        {
            player.gauge.Hit(0.25f);
            var wave = Spawn<SideWave>(ObstacleType.SideWave);
            wave.Step(2.5f);
            Assert.That(player.gauge.Spring, Is.EqualTo(0.75f));
            Assert.That(player.originRoot.position, Is.EqualTo(Vector3.zero));
        }

        [TestCase(false, 0.6f, 1, 0)]
        [TestCase(true, 1f, 0, 1)]
        public void LightningEvaluatesHeadAtStrikeAndCompletesAfterStrike(bool escape, float spring, int hits, int dodges)
        {
            var lightning = Spawn<Lightning>(ObstacleType.Lightning);
            Assert.That(lightning.radius, Is.EqualTo(1.2f));
            if (escape) player.head.position += Vector3.right * 2f;
            lightning.Step(1.5f);
            Assert.That(player.gauge.Spring, Is.EqualTo(spring).Within(0.0001f));
            Assert.That(lightning.IsComplete, Is.False);
            lightning.Step(0.25f);
            Assert.That(stats.HitsPerType[ObstacleType.Lightning], Is.EqualTo(hits));
            Assert.That(stats.DodgesPerType[ObstacleType.Lightning], Is.EqualTo(dodges));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LightningRegistersThreatThroughStrikeAndUnregistersOnFinishOrCancel(bool cancel)
        {
            var fear = player.originRoot.gameObject.AddComponent<FearLookDetector>();
            fear.head = player.head;
            player.gauge.fearLookDetector = fear;
            var lightning = Spawn<Lightning>(ObstacleType.Lightning);
            player.head.position += Vector3.left * 3f;
            player.head.LookAt(lightning.transform.position);
            Assert.That(fear.IsFearLook, Is.True);
            if (cancel) lightning.Cancel();
            else
            {
                lightning.Step(1.5f);
                Assert.That(fear.IsFearLook, Is.True);
                lightning.Step(0.25f);
            }
            Assert.That(fear.IsFearLook, Is.False);
            Assert.That(stats.DodgesPerType[ObstacleType.Lightning], Is.EqualTo(cancel ? 0 : 1));
        }

        [Test]
        public void WaveWallRequiresDuckingForWholePassAndEmptiesGaugeWhenStandingMidway()
        {
            var wall = Spawn<WaveWall>(ObstacleType.WaveWall);
            Assert.That(wall.visualCue.activeSelf, Is.True);
            Assert.That(wall.visualCue.GetComponent<Renderer>().sharedMaterial.renderQueue, Is.LessThan(3000));
            player.head.localPosition = Vector3.up * 1.2f;
            wall.Step(3f);
            wall.Step(0.5f);
            Assert.That(player.gauge.Spring, Is.EqualTo(1f));
            int empty = 0;
            player.gauge.OnEmpty.AddListener(() => empty++);
            player.head.localPosition = Vector3.up * 1.7f;
            wall.Step(0.1f);
            Assert.That(player.gauge.IsEmpty, Is.True);
            Assert.That(empty, Is.EqualTo(1));
            player.head.localPosition = Vector3.up * 1.2f;
            wall.Step(1f);
            Assert.That(wall.IsComplete, Is.True);
            Assert.That(stats.HitsPerType[ObstacleType.WaveWall], Is.EqualTo(1));
            Assert.That(stats.DodgesPerType[ObstacleType.WaveWall], Is.Zero);
        }

        [Test]
        public void WaveWallDodgeCompletesOnlyAfterFullOnePointFiveSecondPass()
        {
            var wall = Spawn<WaveWall>(ObstacleType.WaveWall);
            player.head.localPosition = Vector3.up * 1.2f;
            wall.Step(3f);
            wall.OnHeadHit(null);
            wall.Step(1.49f);
            Assert.That(wall.IsComplete, Is.False);
            Assert.That(stats.DodgesPerType[ObstacleType.WaveWall], Is.Zero);
            wall.Step(0.02f);
            Assert.That(player.gauge.Spring, Is.EqualTo(1f));
            Assert.That(stats.DodgesPerType[ObstacleType.WaveWall], Is.EqualTo(1));
        }

        [Test]
        public void TelegraphDurationCanBeOverriddenWithoutCountingCancellationAsDodge()
        {
            var debris = Spawn<FlyingDebris>(ObstacleType.FlyingDebris, ObstacleSide.Right,
                new ObstacleParameters { telegraphDuration = 0.5f });
            debris.Step(0.49f);
            Assert.That(debris.Phase, Is.EqualTo(ObstaclePhase.Telegraph));
            debris.Step(0.02f);
            Assert.That(debris.Phase, Is.EqualTo(ObstaclePhase.Active));
            debris.Cancel();
            Assert.That(stats.DodgesPerType[ObstacleType.FlyingDebris], Is.Zero);
        }
    }
}
