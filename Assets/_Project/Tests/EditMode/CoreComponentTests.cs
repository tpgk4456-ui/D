using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class CoreComponentTests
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
        public void PausedGaugeKeepsFocusTrackingButDoesNotDrainWindOrTakeHits()
        {
            var gauge = Create("Gauge").AddComponent<WindUpGauge>();
            gauge.head = Create("Head").transform;
            gauge.lightTarget = Create("Light").transform;
            gauge.lightTarget.position = Vector3.forward * 10f;
            gauge.SetSpring(0.5f);
            gauge.Paused = true;
            gauge.Step(10f);
            gauge.Hit(1f);
            Assert.That(gauge.IsFocused, Is.True);
            Assert.That(gauge.Spring, Is.EqualTo(0.5f));
            gauge.head.rotation = Quaternion.Euler(0, 90f, 0);
            gauge.Step(10f);
            Assert.That(gauge.IsFocused, Is.False);
            Assert.That(gauge.Spring, Is.EqualTo(0.5f));
            gauge.Paused = false;
            gauge.Step(1f);
            Assert.That(gauge.Spring, Is.LessThan(0.5f));
        }

        [Test]
        public void FearOnsetIsAnEventAndCannotRepeatEverySample()
        {
            var detector = Create("Fear").AddComponent<FearLookDetector>();
            detector.head = Create("Head").transform;
            int onsets = 0;
            detector.OnFearLook += () => onsets++;
            detector.Sample();
            detector.head.rotation = Quaternion.Euler(60f, 0, 0);
            detector.Sample();
            detector.Sample();
            Assert.That(onsets, Is.EqualTo(1));
            detector.head.rotation = Quaternion.identity;
            detector.Sample();
            detector.head.rotation = Quaternion.Euler(60f, 0, 0);
            detector.Sample();
            Assert.That(onsets, Is.EqualTo(2));
        }

        [TestCase(44f, false)]
        [TestCase(45f, false)]
        [TestCase(46f, true)]
        [TestCase(-60f, false)]
        public void FearDetectsOnlyDownwardPitchBeyondFortyFiveDegrees(float pitch, bool expected)
        {
            var detector = Create("Fear").AddComponent<FearLookDetector>();
            detector.head = Create("Head").transform;
            detector.head.rotation = Quaternion.Euler(pitch, 0f, 0f);
            Assert.That(detector.IsFearLook, Is.EqualTo(expected));
        }

        [Test]
        public void FearUsesActiveRegisteredThreatsWithinTwentyFiveDegrees()
        {
            var detector = Create("Fear").AddComponent<FearLookDetector>();
            detector.head = Create("Head").transform;
            Transform threat = Create("Lightning").transform;
            threat.position = Vector3.forward * 10f;
            Assert.That(detector.IsFearLook, Is.False);
            detector.RegisterThreat(threat);
            detector.RegisterThreat(threat);
            Assert.That(detector.IsFearLook, Is.True);
            threat.gameObject.SetActive(false);
            Assert.That(detector.IsFearLook, Is.False);
            threat.gameObject.SetActive(true);
            threat.position = Quaternion.Euler(0f, 26f, 0f) * Vector3.forward * 10f;
            Assert.That(detector.IsFearLook, Is.False);
            threat.position = Quaternion.Euler(0f, 24f, 0f) * Vector3.forward * 10f;
            Assert.That(detector.IsFearLook, Is.True);
            detector.UnregisterThreat(threat);
            Assert.That(detector.IsFearLook, Is.False);
        }

        [Test]
        public void DestroyedThreatsAndMissingHeadAreIgnored()
        {
            var detector = Create("Fear").AddComponent<FearLookDetector>();
            Assert.That(detector.IsFearLook, Is.False);
            detector.head = Create("Head").transform;
            var threat = new GameObject("Temporary threat");
            detector.RegisterThreat(threat.transform);
            Object.DestroyImmediate(threat);
            Assert.That(detector.IsFearLook, Is.False);
        }

        [TestCase(0f, true)]
        [TestCase(14f, true)]
        [TestCase(16f, false)]
        public void GaugeFocusUsesHeadToLightAngle(float yaw, bool expected)
        {
            var gauge = Create("Gauge").AddComponent<WindUpGauge>();
            gauge.Configure();
            gauge.head = Create("Head").transform;
            gauge.lightTarget = Create("Light").transform;
            gauge.lightTarget.position = Vector3.forward * 10f;
            gauge.head.rotation = Quaternion.Euler(0f, yaw, 0f);
            gauge.Step(0f);
            Assert.That(gauge.IsFocused, Is.EqualTo(expected));
        }

        [Test]
        public void GaugeEventsFireForAcceptedHitsAndEachEmptyTransition()
        {
            var gauge = Create("Gauge").AddComponent<WindUpGauge>();
            gauge.Configure();
            int hits = 0;
            int empties = 0;
            gauge.OnHit.AddListener(() => hits++);
            gauge.OnEmpty.AddListener(() => empties++);
            gauge.Hit(1f);
            gauge.Hit(1f);
            gauge.Step(0f);
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(empties, Is.EqualTo(1));
            gauge.SetSpring(1f);
            gauge.SetSpring(0f);
            gauge.SetSpring(0f);
            Assert.That(empties, Is.EqualTo(2));
        }

        [Test]
        public void PoseDetectorCalibratesAndReadsHeadLocalPosition()
        {
            Transform parent = Create("Origin").transform;
            parent.position = new Vector3(10f, 10f, 10f);
            Transform head = Create("Head").transform;
            head.SetParent(parent, false);
            head.localPosition = new Vector3(0.5f, 2f, 0f);
            var detector = parent.gameObject.AddComponent<BodyPoseDetector>();
            detector.head = head;
            detector.Calibrate();
            head.localPosition = new Vector3(0.2f, 1.5f, 0f);
            detector.Refresh();
            Assert.That(detector.IsDucking, Is.True);
            Assert.That(detector.IsLeaningLeft, Is.True);
            Assert.That(detector.LeanX, Is.EqualTo(-0.3f).Within(0.00001f));
            detector.Calibrate();
            Assert.That(detector.IsDucking, Is.False);
            Assert.That(detector.LeanX, Is.Zero);
        }

        [Test]
        public void HitboxHasRequiredKinematicTriggerCapsule()
        {
            var hitbox = Create("Hitbox").AddComponent<HeadHitbox>();
            hitbox.Configure();
            Rigidbody body = hitbox.GetComponent<Rigidbody>();
            CapsuleCollider capsule = hitbox.GetComponent<CapsuleCollider>();
            Assert.That(body.isKinematic, Is.True);
            Assert.That(body.useGravity, Is.False);
            Assert.That(capsule.isTrigger, Is.True);
            Assert.That(capsule.radius, Is.EqualTo(0.2f));
            Assert.That(capsule.height, Is.EqualTo(0.5f));
        }

        [Test]
        public void HitboxDispatchesToObstacleOnColliderParent()
        {
            var hitbox = Create("Hitbox").AddComponent<HeadHitbox>();
            hitbox.Configure();
            var obstacle = Create("Obstacle").AddComponent<TestHeadObstacle>();
            GameObject child = Create("Obstacle collider");
            child.transform.SetParent(obstacle.transform, false);
            var collider = child.AddComponent<BoxCollider>();
            hitbox.HandleTriggerEnter(collider);
            Assert.That(obstacle.LastHitbox, Is.SameAs(hitbox));
            Assert.That(obstacle.HitCount, Is.EqualTo(1));
        }

        [Test]
        public void HitboxIgnoresCollidersWithoutObstacles()
        {
            var hitbox = Create("Hitbox").AddComponent<HeadHitbox>();
            hitbox.Configure();
            var collider = Create("Environment").AddComponent<BoxCollider>();
            Assert.DoesNotThrow(() => hitbox.HandleTriggerEnter(collider));
        }
    }

    public sealed class TestHeadObstacle : MonoBehaviour, IObstacle
    {
        public HeadHitbox LastHitbox { get; private set; }
        public int HitCount { get; private set; }

        public void OnHeadHit(HeadHitbox hitbox)
        {
            LastHitbox = hitbox;
            HitCount++;
        }
    }
}
