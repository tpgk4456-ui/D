using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class BalanceComponentTests
    {
        [Test]
        public void TrackedSidewaysLeanUsesTrackingFrameAndHullMotionKeepsHeadHorizonStable()
        {
            bool previousDesktop = DesktopMode.IsActive;
            var boat = new GameObject("Balance test boat");
            try
            {
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, false);
                var rig = new GameObject("Stable tracking rig").transform;
                rig.SetParent(boat.transform, false);
                rig.localPosition = new Vector3(0f, 0.065f, -4.15f);
                var tracking = new GameObject("Tracking space").transform;
                tracking.SetParent(rig, false);
                var head = new GameObject("Tracked head").transform;
                head.SetParent(tracking, false);
                head.localPosition = new Vector3(0f, 1.7f, 0f);
                var progress = boat.AddComponent<BoatProgress>();
                progress.Model.SetProgress(0.45f);
                var rocker = boat.AddComponent<BoatRocker>();
                rocker.stableRig = rig;
                rocker.Configure(boat.transform);
                var balance = boat.AddComponent<BalanceController>();
                balance.progress = progress; balance.boat = boat.transform; balance.rocker = rocker;
                balance.head = head; balance.trackingSpace = tracking;
                balance.Initialize();
                head.localPosition += Vector3.right * 0.25f;
                balance.Step(1f);
                Assert.That(balance.LeanInput, Is.EqualTo(1f).Within(0.0001f));
                Vector3 eye = head.position;
                Quaternion horizon = head.rotation;
                rocker.Step(0.5f);
                Assert.That(Mathf.Abs(rocker.RollDegrees), Is.GreaterThan(0.1f));
                Assert.That(Vector3.Distance(head.position, eye), Is.LessThan(0.0001f));
                Assert.That(Quaternion.Angle(head.rotation, horizon), Is.LessThan(0.001f));
                balance.Step(0.02f);
                Assert.That(balance.LeanInput, Is.EqualTo(1f).Within(0.0001f), "Hull roll must not count as player lean");
                head.localPosition -= Vector3.right * 0.5f;
                balance.Step(0.02f);
                Assert.That(balance.LeanInput, Is.EqualTo(-1f).Within(0.0001f));
                progress.Model.Paused = true;
                float time = balance.Model.ActiveSeconds;
                Quaternion hullRotation = boat.transform.rotation;
                balance.Step(100f); rocker.Step(100f);
                Assert.That(balance.Model.ActiveSeconds, Is.EqualTo(time));
                Assert.That(Quaternion.Angle(boat.transform.rotation, hullRotation), Is.LessThan(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(boat);
                typeof(DesktopMode).GetProperty(nameof(DesktopMode.IsActive)).SetValue(null, previousDesktop);
            }
        }
    }
}
