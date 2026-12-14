using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class StormSeaFreeboardTests
    {
        // Boat_Storm.fbx, placed at scale 1 and y=0 by SceneBuilder.CreateBoat:
        // lowest gunwale centreline vertex = (+/-1.69, 0.68, -1.65) m in hull space.
        // Use that conservative height, below the rail crown (0.751999 m), NOT the
        // entire Hull mesh's max y (3.921954 m), which includes the mast.
        public const float GunwaleHeight = 0.68f;
        private const float RequiredFreeboard = 0.10f, WallOffset = 0.05f, Dt = 1f / 30f;
        private static readonly float[] Stations =
            { -5.25f, -5.15f, -4.38f, -3.2f, -1.65f, 0f, 1.7f, 3.25f, 4.42f, 5.25f, 5.35f };
        private SceneSetup[] previous;
        private GameObject seaObject, boatObject;
        private StormSea sea;
        private Transform hull, rig;
        private BoatRocker rocker;
        private HullWaterMask mask;

        [SetUp]
        public void SetUp()
        {
            previous = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            seaObject = new GameObject("Freeboard sea");
            sea = seaObject.AddComponent<StormSea>();
            boatObject = new GameObject("Boat Root");
            boatObject.transform.position = SceneBuilder.BoatStartPosition;
            hull = new GameObject("Rocking Hull").transform;
            hull.SetParent(boatObject.transform, false);
            rig = new GameObject("Stable rig").transform;
            rig.SetParent(boatObject.transform, false);
            rig.localPosition = new Vector3(0f, 0.065f, -4.15f);
            sea.calmCenter = boatObject.transform;
            sea.ApplySettings();
            rocker = boatObject.AddComponent<BoatRocker>();
            rocker.stableRig = rig;
            rocker.waveDriven = true;
            rocker.Configure(hull, BoatRocker.MaximumRoll, BoatRocker.MaximumPitch);
            mask = boatObject.AddComponent<HullWaterMask>();
            mask.boat = hull;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(boatObject);
            Object.DestroyImmediate(seaObject);
            StormSea.TimeOverride = -1f;
            if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }

        [Test]
        public void ConservativeGunwaleHeightComesFromTheActualS1Model()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Boat_Storm.fbx");
            Assert.That(model, Is.Not.Null);
            float nearest = float.PositiveInfinity;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
                data[0].GetVertices(vertices);
                foreach (Vector3 vertex in vertices)
                {
                    Vector3 point = model.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                    nearest = Mathf.Min(nearest, Vector3.Distance(point, new Vector3(1.69f, GunwaleHeight, -1.65f)));
                }
            }
            Assert.That(nearest, Is.LessThan(0.001f), "Re-measure freeboard if the boat model or its import scale changes.");
        }

        [TestCase(false, 1f)]
        [TestCase(true, 1f)]
        [TestCase(false, 1.2f)]
        [TestCase(true, 1.2f)]
        public void WaterStaysBelowGunwaleFor120SecondsAtRestAndAlongS1Route(bool moving, float intensity)
        {
            sea.intensity = intensity;
            sea.ApplySettings();
            var travel = new BoatSpeedModel();
            // Every tapered station plus half-metre intervals checks between the control points too.
            float[] outline = Stations.Concat(Enumerable.Range(0, 21).Select(i => -5f + i * 0.5f)).Distinct().ToArray();
            Vector3 rigLocal = rig.localPosition;
            Quaternion rigRotation = rig.rotation;
            float minimum = float.PositiveInfinity, maxHeave = 0f, maxSwell = 0f;
            string worst = "";
            for (int frame = 0; frame <= 120 * 30; frame++)
            {
                float time = frame * Dt;
                StormSea.TimeOverride = time;
                float dt = frame == 0 ? 0f : Dt;
                if (moving) travel.Tick(dt, 1f);
                // Match Update rocking followed by BoatTravel.LateUpdate. Check after travel,
                // when the hull mask and moving calm globals are used by the renderer.
                rocker.Step(dt);
                boatObject.transform.position = SceneBuilder.BoatStartPosition + Vector3.forward * travel.Distance;
                foreach (float z in outline)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float x = side * (HullWaterMask.HalfWidth(z) + WallOffset);
                        Vector3 water = hull.TransformPoint(new Vector3(x, GunwaleHeight, z));
                        water.y = StormSea.SampleHeight(water, time);
                        float freeboard = GunwaleHeight - hull.InverseTransformPoint(water).y;
                        if (freeboard < minimum)
                        {
                            minimum = freeboard;
                            worst = $"t={time:F3}, x={x:F3}, z={z:F3}";
                        }
                    }
                maxHeave = Mathf.Max(maxHeave, Mathf.Abs(rocker.HeaveMetres));
                maxSwell = Mathf.Max(maxSwell, Mathf.Abs(StormSea.SampleHeight(boatObject.transform.position, time)));
                Assert.That(rig.localPosition, Is.EqualTo(rigLocal));
                Assert.That(Quaternion.Angle(rig.rotation, rigRotation), Is.LessThan(0.001f));
            }
            TestContext.WriteLine($"S1 moving={moving}, intensity={intensity}: min freeboard={minimum:F6} m ({worst}), max heave={maxHeave:F6} m");
            Assert.That(minimum, Is.GreaterThanOrEqualTo(RequiredFreeboard), worst);
            Assert.That(maxHeave, Is.GreaterThan(0.20f), "The hull must follow the swell beyond its former heave cap.");
            Assert.That(maxHeave, Is.LessThanOrEqualTo(BoatRocker.MaximumHeave));
            Assert.That(maxSwell, Is.InRange(0.3f * intensity, 0.5f * intensity), "Shelter must retain visibly rolling swell.");
            if (moving) Assert.That(travel.Distance, Is.InRange(BoatSpeedModel.DefaultRouteLength,
                BoatSpeedModel.DefaultRouteLength + BoatSpeedModel.MaximumCoastDistance + 0.001f));
        }

        [TestCase(-2f)]
        [TestCase(0f)]
        [TestCase(1.5f)]
        [TestCase(3f)]
        [TestCase(6f)]
        [TestCase(20f)]
        public void EntireInteriorAboveFloorIsMaskedWithoutCeiling(float height)
        {
            hull.localPosition = Vector3.up * BoatRocker.MaximumHeave;
            hull.localRotation = Quaternion.Euler(BoatRocker.MaximumPitch, 0f, BoatRocker.MaximumRoll);
            foreach (float z in Stations.Skip(1).Take(Stations.Length - 2))
                foreach (float side in new[] { -0.95f, 0f, 0.95f })
                {
                    Vector3 point = hull.TransformPoint(new Vector3(side * HullWaterMask.HalfWidth(z), height, z));
                    // Roundoff at exactly -2 after a matrix round trip is covered in the identity-frame check below.
                    if (height > HullWaterMask.HullFloor) Assert.That(mask.Masks(point), Is.True, $"height={height}, z={z}");
                }
            hull.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Assert.That(mask.Masks(hull.TransformPoint(new Vector3(0f, height, 0f))), Is.True);
            Assert.That(mask.Masks(hull.TransformPoint(new Vector3(0f, HullWaterMask.HullFloor - 0.01f, 0f))), Is.False);
            Assert.That(mask.Masks(hull.TransformPoint(new Vector3(HullWaterMask.HalfWidth(0f) + WallOffset, height, 0f))), Is.False);
            Assert.That(mask.Masks(hull.TransformPoint(new Vector3(0f, height, 5.36f))), Is.False);
        }

        [Test]
        public void WaveDrivenHullCompensatesARigParentedInsideIt()
        {
            rig.SetParent(hull, true);
            Vector3 position = rig.position;
            Quaternion rotation = rig.rotation;
            for (int frame = 0; frame < 120 * 30; frame++)
            {
                StormSea.TimeOverride = frame * Dt;
                rocker.Step(Dt);
                Assert.That(Vector3.Distance(rig.position, position), Is.LessThan(0.001f));
                Assert.That(Quaternion.Angle(rig.rotation, rotation), Is.LessThan(0.001f));
            }
        }
    }
}
