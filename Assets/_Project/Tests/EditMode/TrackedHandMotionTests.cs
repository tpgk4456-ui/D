using NUnit.Framework;
using UnityEngine;
namespace EyesOnTheLight.Tests
{
    public sealed class TrackedHandMotionTests
    {
        [Test]
        public void RigTeleportTurnAndHeightLiftDoNotCreateVelocity()
        {
            var rig = new GameObject("Rig");
            try
            {
                var offset = new GameObject("Offset").transform;
                offset.SetParent(rig.transform, false);
                var hand = new GameObject("Hand").transform;
                hand.SetParent(offset, false); hand.localPosition = new Vector3(0.2f, 1f, 0.3f);
                Vector3 previous = default; bool sampled = false;
                TrackedHandMotion.Velocity(hand, offset, 0.01f, true, ref previous, ref sampled);
                rig.transform.SetPositionAndRotation(new Vector3(10f, 3f, -8f), Quaternion.Euler(0,90,0));
                offset.localPosition = Vector3.up * 0.48f;
                Assert.That(TrackedHandMotion.Velocity(hand, offset, 0.01f, true, ref previous, ref sampled).magnitude, Is.LessThan(0.001f));
            }
            finally { Object.DestroyImmediate(rig); }
        }
        [Test]
        public void UntrackedReacquisitionAndSpikesDoNotCreateVelocity()
        {
            var rig = new GameObject("Rig"); var hand = new GameObject("Hand");
            try
            {
                hand.transform.SetParent(rig.transform, false);
                Vector3 previous = default; bool sampled = false;
                TrackedHandMotion.Velocity(hand.transform, rig.transform, 0.01f, true, ref previous, ref sampled);
                hand.transform.localPosition = Vector3.up;
                Assert.That(TrackedHandMotion.Velocity(hand.transform, rig.transform, 0.01f, true, ref previous, ref sampled), Is.EqualTo(Vector3.zero));
                hand.transform.localPosition = Vector3.one * 4f;
                Assert.That(TrackedHandMotion.Velocity(hand.transform, rig.transform, 0.01f, false, ref previous, ref sampled), Is.EqualTo(Vector3.zero));
                Assert.That(TrackedHandMotion.Velocity(hand.transform, rig.transform, 0.01f, true, ref previous, ref sampled), Is.EqualTo(Vector3.zero));
                hand.transform.localPosition += Vector3.up * 0.01f;
                Assert.That(TrackedHandMotion.Velocity(hand.transform, rig.transform, 0.01f, true, ref previous, ref sampled).y, Is.EqualTo(1f).Within(0.001f));
            }
            finally { Object.DestroyImmediate(hand); Object.DestroyImmediate(rig); }
        }
    }
}
