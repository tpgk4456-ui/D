using EyesOnTheLight.Boat;
using NUnit.Framework;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class BoatTravelTests
    {
        [TestCase(0f)]
        [TestCase(73f)]
        public void DistanceMovesExactlyAlongCapturedForwardWithoutAccumulationOrRotation(float yaw)
        {
            var boat = new GameObject("Travel test boat");
            try
            {
                boat.transform.SetPositionAndRotation(new Vector3(4f, 0.2f, -100f), Quaternion.Euler(0f, yaw, 0f));
                var progress = boat.AddComponent<BoatProgress>();
                var travel = boat.AddComponent<BoatTravel>(); travel.Configure(progress);
                var rig = new GameObject("Level rig").transform; rig.SetParent(boat.transform, false);
                rig.localPosition = new Vector3(0f, 0.065f, -4.15f);
                var hull = new GameObject("Rocking Hull").transform; hull.SetParent(boat.transform, false);
                var rocker = boat.AddComponent<BoatRocker>(); rocker.progress = progress; rocker.stableRig = rig;
                rocker.Configure(hull);
                Vector3 start = boat.transform.position, rigStart = rig.position;
                Quaternion rotation = boat.transform.rotation, rigRotation = rig.rotation;
                progress.Step(3f, 1f); rocker.Step(0.5f); travel.Apply(); travel.Apply();
                Vector3 delta = travel.StartForward * progress.Distance;
                Assert.That(Vector3.Distance(boat.transform.position, start + delta), Is.LessThan(1e-4f));
                Assert.That(Vector3.Distance(rig.position, rigStart + delta), Is.LessThan(1e-4f));
                Assert.That(Quaternion.Angle(boat.transform.rotation, rotation), Is.LessThan(0.001f));
                Assert.That(Quaternion.Angle(rig.rotation, rigRotation), Is.LessThan(0.001f));
                Assert.That(Quaternion.Angle(hull.localRotation, Quaternion.identity), Is.GreaterThan(0.1f));
                Vector3 held = boat.transform.position;
                progress.Model.Paused = true; progress.Step(10f, 1f); rocker.Step(10f); travel.Apply();
                Assert.That(Vector3.Distance(boat.transform.position, held), Is.LessThan(1e-4f));
                progress.Model.Paused = false; progress.Model.BeginCoast();
                progress.Step(BoatSpeedModel.CoastSeconds + 0.02f, 1f); travel.Apply();
                Assert.That(progress.Speed, Is.Zero);
                Assert.That(Vector3.Distance(boat.transform.position, start + travel.StartForward * progress.Distance), Is.LessThan(1e-4f));
            }
            finally { Object.DestroyImmediate(boat); }
        }

        [Test]
        public void WakeAndRushAreZeroAtRestScaleWithSpeedAndStopDuringDialogue()
        {
            var boat = new GameObject("Effects test boat");
            try
            {
                var progress = boat.AddComponent<BoatProgress>();
                var effects = boat.AddComponent<BoatSpeedEffects>(); effects.progress = progress;
                ParticleSystem Foam(string name)
                {
                    var root = new GameObject(name); root.transform.SetParent(boat.transform, false);
                    return root.AddComponent<ParticleSystem>();
                }
                effects.bow = Foam("Bow"); effects.port = Foam("Port"); effects.starboard = Foam("Starboard");
                effects.rush = boat.AddComponent<AudioSource>(); effects.Apply();
                foreach (var foam in new[] { effects.bow, effects.port, effects.starboard })
                {
                    Assert.That(foam.emission.rateOverTime.constant, Is.Zero);
                    Assert.That(foam.main.startSpeed.constant, Is.Zero);
                }
                Assert.That(effects.rush.volume, Is.Zero);
                Assert.That(effects.rush.pitch, Is.EqualTo(0.9f).Within(1e-5f));
                progress.Step(0.5f, 1f); effects.Apply();
                float slow = effects.bow.emission.rateOverTime.constant, slowPitch = effects.rush.pitch;
                Assert.That(slow, Is.GreaterThan(0f));
                progress.Step(4f, 1f); effects.Apply();
                Assert.That(effects.bow.emission.rateOverTime.constant, Is.GreaterThan(slow));
                Assert.That(effects.port.emission.rateOverTime.constant, Is.GreaterThan(0f));
                Assert.That(effects.starboard.emission.rateOverTime.constant, Is.EqualTo(effects.port.emission.rateOverTime.constant));
                Assert.That(effects.rush.volume, Is.EqualTo(0.6f * progress.Speed / BoatSpeedEffects.FullEffectSpeed).Within(1e-5f));
                Assert.That(effects.rush.pitch, Is.GreaterThan(slowPitch).And.LessThanOrEqualTo(1.15f));
                progress.Model.Paused = true; effects.Apply();
                Assert.That(effects.bow.emission.rateOverTime.constant, Is.Zero);
                Assert.That(effects.rush.volume, Is.Zero);
                progress.Model.Paused = false; progress.Model.BeginCoast();
                progress.Step(2.02f, 1f); effects.Apply();
                Assert.That(effects.NormalizedSpeed, Is.Zero);
                Assert.That(effects.port.emission.rateOverTime.constant, Is.Zero);
                Assert.That(effects.starboard.emission.rateOverTime.constant, Is.Zero);
                Assert.That(effects.rush.volume, Is.Zero);
            }
            finally { Object.DestroyImmediate(boat); }
        }
    }
}
