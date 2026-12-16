using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using System.Reflection;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace EyesOnTheLight.Tests
{
    public sealed class HeadsetEyeHeightTests
    {
        [Test]
        public void CarriedFloorLiftAppliesImmediatelyAndDeviceModeClearsIt()
        {
            var carried = typeof(HeadsetEyeHeight).GetField("acceptedHeight", BindingFlags.Static | BindingFlags.NonPublic);
            object previous = carried.GetValue(null);
            var desktop = typeof(DesktopMode).GetProperty("IsActive");
            bool wasDesktop = DesktopMode.IsActive;
            var rig = new GameObject("Rig");
            rig.SetActive(false);
            try
            {
                carried.SetValue(null, (float?)1.22f);
                desktop.SetValue(null, false);
                var origin = rig.AddComponent<XROrigin>();
                var offset = new GameObject("Camera Offset");
                offset.transform.SetParent(rig.transform, false);
                var camera = new GameObject("Head", typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(offset.transform, false);
                origin.Origin = rig;
                origin.Camera = camera;
                origin.CameraFloorOffsetObject = offset;
                // Simulate XROrigin's negotiated mode without requiring a running XR subsystem.
                var mode = typeof(XROrigin).GetProperty("CurrentTrackingOriginMode");
                mode.SetValue(origin, TrackingOriginModeFlags.Floor);
                origin.CameraYOffset = 1.7f;
                var eyeHeight = rig.AddComponent<HeadsetEyeHeight>();
                eyeHeight.InvokeLifecycle("Awake");
                Assert.That(eyeHeight.AppliedLift, Is.EqualTo(0.48f).Within(0.00001f));
                eyeHeight.InvokeLifecycle("Update");
                Assert.That(eyeHeight.AppliedLift, Is.EqualTo(0.48f).Within(0.00001f));
                mode.SetValue(origin, TrackingOriginModeFlags.Device);
                eyeHeight.InvokeLifecycle("Update");
                Assert.That(eyeHeight.AppliedLift, Is.Zero);
                Assert.That(offset.transform.localPosition, Is.EqualTo(Vector3.zero));
            }
            finally
            {
                Object.DestroyImmediate(rig);
                carried.SetValue(null, previous);
                desktop.SetValue(null, wasDesktop);
            }
        }

        [Test]
        public void InsertedParentPreservesNestedRigReferencesAndRawTrackingPoses()
        {
            var boat = new GameObject("Boat");
            boat.SetActive(false);
            try
            {
                boat.transform.SetPositionAndRotation(new Vector3(3, 2, 4), Quaternion.Euler(0, 35, 0));
                var rig = new GameObject("Rig");
                rig.transform.SetParent(boat.transform, false);
                var origin = rig.AddComponent<XROrigin>();
                var offset = new GameObject("Camera Offset").transform;
                offset.SetParent(rig.transform, false);
                offset.localPosition = new Vector3(0.02f, -0.15f, 0.03f);
                var head = new GameObject("Head", typeof(Camera)).transform;
                head.SetParent(offset, false);
                head.localPosition = new Vector3(0.1f, 1.22f, 0.2f);
                var hand = new GameObject("Hand").transform;
                hand.SetParent(offset, false);
                hand.localPosition = new Vector3(-0.2f, 0.8f, 0.3f);
                origin.Origin = rig;
                origin.Camera = head.GetComponent<Camera>();
                origin.CameraFloorOffsetObject = offset.gameObject;
                Vector3 offsetLocal = offset.localPosition, headWorld = head.position, handWorld = hand.position;
                var context = new PlayerContext { head = head, originRoot = rig.transform };
                var eyeHeight = rig.AddComponent<HeadsetEyeHeight>();
                eyeHeight.InvokeLifecycle("Awake");
                var lift = eyeHeight.LiftTransform;
                Assert.That(lift.name, Is.EqualTo("Eye Height Lift"));
                Assert.That(lift.parent, Is.SameAs(rig.transform));
                Assert.That(offset.parent, Is.SameAs(lift));
                Assert.That(lift.localRotation, Is.EqualTo(Quaternion.identity));
                Assert.That(lift.localScale, Is.EqualTo(Vector3.one));
                Assert.That(origin.CameraFloorOffsetObject.transform, Is.SameAs(offset));
                Assert.That(context.TrackingSpace, Is.SameAs(offset));
                Assert.That(offset.localPosition, Is.EqualTo(offsetLocal));
                Assert.That(Vector3.Distance(head.position, headWorld), Is.LessThan(0.00001f));
                Assert.That(Vector3.Distance(hand.position, handWorld), Is.LessThan(0.00001f));
                lift.localPosition = Vector3.up * 0.48f;
                Assert.That(head.position.y - headWorld.y, Is.EqualTo(0.48f).Within(0.00001f));
                Assert.That(hand.position.y - handWorld.y, Is.EqualTo(0.48f).Within(0.00001f));
                Assert.That(head.localPosition.y, Is.EqualTo(1.22f));
                Assert.That(Vector3.Distance(offset.InverseTransformPoint(hand.position), hand.localPosition), Is.LessThan(0.00001f));
                eyeHeight.InvokeLifecycle("Awake");
                Assert.That(eyeHeight.LiftTransform, Is.SameAs(lift));
                Assert.That(rig.GetComponentsInChildren<HeadsetEyeHeight>(true).Length, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(boat); }
        }

        [TestCase(1.22f, 0.48f, false)]
        [TestCase(0.88f, 0.48f, true)]
        [TestCase(1.7f, 0f, false)]
        [TestCase(1.36f, 0f, true)]
        public void LocalWallJudgeRequiresSamePhysicalDropAfterLift(float height, float lift, bool dodged)
        {
            var history = new PoseHistory();
            for (int i = 0; i <= 60; i++) history.Add(new PoseSample
            {
                time = i / 100f, head = Vector3.up * height, eyeHeightLift = lift,
                headTracked = true, leftTracked = true, rightTracked = true
            });
            Assert.That(ObstacleJudge.Wall(history, 0f, 0.6f, 1.4f).dodged, Is.EqualTo(dodged));
        }
    }
}
