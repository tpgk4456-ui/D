using System.Collections;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EyesOnTheLight.Tests
{
    public sealed class StormSeaPlayTests
    {
        private bool previousDesktop;
        private float previousTimeScale, previousCaptureDelta;

        [SetUp]
        public void SetUp()
        {
            previousDesktop = DesktopMode.ForceDesktopForTests;
            previousTimeScale = Time.timeScale;
            previousCaptureDelta = Time.captureDeltaTime;
            DesktopMode.ForceDesktopForTests = true;
            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / 60f;
        }

        [TearDown]
        public void TearDown()
        {
            StormSea.TimeOverride = -1f;
            DesktopMode.ForceDesktopForTests = previousDesktop;
            Time.timeScale = previousTimeScale;
            Time.captureDeltaTime = previousCaptureDelta;
        }

        [UnityTest]
        public IEnumerator StormHullFollowsWavesWithinLimitsWhileRigAndCameraStayLevel()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.S1_Boat);
            yield return null;
            var rocker = Object.FindAnyObjectByType<BoatRocker>();
            var rig = Object.FindAnyObjectByType<XROrigin>();
            Assert.That(rocker.waveDriven, Is.True);
            Vector3 rigPosition = rig.transform.position;
            Quaternion rigRotation = rig.transform.rotation, cameraRotation = rig.Camera.transform.localRotation;
            Vector3 cameraLocalPosition = rig.Camera.transform.localPosition;
            // Isolate rocking from the story pause and normal travel; advance the same time in CPU/HLSL.
            rocker.enabled = false;
            var progress = rocker.progress;
            rocker.progress = null;
            rocker.Configure(rocker.boat, BoatRocker.MaximumRoll, BoatRocker.MaximumPitch);
            float maxHeave = 0f, maxRoll = 0f, maxPitch = 0f;
            try
            {
                for (int i = 0; i < 240; i++)
                {
                    StormSea.TimeOverride = i / 60f;
                    rocker.Step(1f / 60f);
                    maxHeave = Mathf.Max(maxHeave, Mathf.Abs(rocker.HeaveMetres));
                    maxRoll = Mathf.Max(maxRoll, Mathf.Abs(rocker.RollDegrees));
                    maxPitch = Mathf.Max(maxPitch, Mathf.Abs(rocker.PitchDegrees));
                    // The hull now rides sheltered swell at 0.6 m / 6 / 4 degrees; headset tolerances stay unchanged.
                    Assert.That(Mathf.Abs(rocker.boat.localPosition.y), Is.LessThanOrEqualTo(BoatRocker.MaximumHeave + 0.00001f));
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, rocker.boat.localEulerAngles.z)), Is.LessThanOrEqualTo(BoatRocker.MaximumRoll + 0.001f));
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, rocker.boat.localEulerAngles.x)), Is.LessThanOrEqualTo(BoatRocker.MaximumPitch + 0.001f));
                    Assert.That(Vector3.Distance(rig.transform.position, rigPosition), Is.LessThan(0.001f));
                    Assert.That(Quaternion.Angle(rig.transform.rotation, rigRotation), Is.LessThan(0.001f));
                    Assert.That(Quaternion.Angle(rig.Camera.transform.localRotation, cameraRotation), Is.LessThan(0.001f));
                    Assert.That(Vector3.Distance(rig.Camera.transform.localPosition, cameraLocalPosition), Is.LessThan(0.001f));
                    yield return null;
                }
                Assert.That(maxHeave, Is.InRange(0.01f, BoatRocker.MaximumHeave));
                Assert.That(maxRoll, Is.InRange(0.05f, BoatRocker.MaximumRoll));
                Assert.That(maxPitch, Is.InRange(0.05f, BoatRocker.MaximumPitch));
            }
            finally
            {
                StormSea.TimeOverride = -1f;
                rocker.progress = progress;
                rocker.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator WalkingCapsuleCrossesRetainedWaterCrestsButStillCollidesWithSolidDebris()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.S2_WalkOnWater);
            yield return null;
            var sea = Object.FindAnyObjectByType<StormSea>();
            var controller = sea.walkingController;
            Assert.That(controller != null && controller.enabled, Is.True);
            Vector3 start = controller.transform.position;
            GameObject solid = null;
            try
            {
                for (int i = 0; i < 200; i++)
                {
                    // Exercise the same shape recreation as ObstacleSpawner's route gate.
                    if (i % 20 == 0)
                    {
                        controller.enabled = false;
                        controller.enabled = true;
                        yield return null;
                    }
                    controller.Move(Vector3.forward * 0.5f);
                    Assert.That(controller.transform.position.y, Is.EqualTo(start.y).Within(0.001f),
                        "Invisible baked crests must not lift the level headset");
                }
                Assert.That(controller.transform.position.z, Is.EqualTo(start.z + 100f).Within(0.05f));
                var director = Object.FindAnyObjectByType<WalkOnWaterDirector>();
                var debris = ObstacleFactory.Create(ObstacleType.FloatingDebris, director.player,
                    parameters: new ObstacleParameters { spawnDistance = 3f });
                solid = debris.gameObject;
                Physics.SyncTransforms();
                Assert.That(Physics.GetIgnoreCollision(controller, debris.activeVisual.GetComponent<Collider>()), Is.False);
                controller.Move(Vector3.forward * 5f);
                Assert.That(controller.transform.position.z, Is.LessThan(start.z + 102.6f),
                    "Excluding water must preserve solid floating-debris collision");
                LogAssert.NoUnexpectedReceived();
            }
            finally { if (solid != null) Object.Destroy(solid); }
        }

        [UnityTest]
        public IEnumerator WalkingSeaHasNoBoatShelterAndDoesNotMoveTheCamera()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.S2_WalkOnWater);
            yield return null;
            var sea = Object.FindAnyObjectByType<StormSea>();
            var rig = Object.FindAnyObjectByType<XROrigin>();
            Assert.That(sea.calmCenter, Is.Null);
            Vector3 initial = rig.transform.position;
            Quaternion rotation = rig.transform.rotation;
            for (int i = 0; i < 120; i++)
            {
                Assert.That(rig.transform.position.y, Is.EqualTo(initial.y).Within(0.001f));
                Assert.That(Quaternion.Angle(rig.transform.rotation, rotation), Is.LessThan(0.001f));
                yield return null;
            }
            rig.transform.position += Vector3.forward * 2f;
            sea.ApplySettings();
            Vector4 calm = Shader.GetGlobalVector("_StormSeaCalm");
            Assert.That(calm.z, Is.Zero, "S2 has no boat: moving the rig must never enable shelter.");
        }
    }
}
