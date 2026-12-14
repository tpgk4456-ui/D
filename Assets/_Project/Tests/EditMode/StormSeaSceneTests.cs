using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class StormSeaSceneTests
    {
        private SceneSetup[] previous;
        [OneTimeSetUp]
        public void OpenSavedScene()
        {
            previous = EditorSceneManager.GetSceneManagerSetup();
            XriSamples.RequireImported();
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
        }
        [OneTimeTearDown]
        public void Restore()
        {
            if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TestCase(0, "Water_Day")]
        [TestCase(1, "Water_Storm_Boat")]
        [TestCase(2, "Water_Storm")]
        [TestCase(3, "Water_Dawn")]
        public void VisualSeaReplacesOnlyStormRenderersAndRetainsStableCollision(int index, string waterName)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[index], OpenSceneMode.Single);
            var water = GameObject.Find("Water (" + waterName + ")");
            var renderers = water.GetComponentsInChildren<Renderer>();
            Assert.That(renderers, Is.Not.Empty);
            bool storm = index == 1 || index == 2;
            Assert.That(renderers.All(r => r.enabled == !storm), Is.True);
            var expectedShader = index == 0 ? AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.IdyllicWaterPrefabPath)
                .GetComponent<MeshRenderer>().sharedMaterial.shader.name : "EyesOnTheLight/VertexColorLowPoly";
            Assert.That(renderers.All(r => r.sharedMaterial.shader.name == expectedShader), Is.True);
            var visual = GameObject.Find("Storm Sea");
            if (!storm) { Assert.That(visual, Is.Null); return; }
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.GetComponentsInChildren<Collider>(), Is.Empty);
            foreach (var filter in water.GetComponentsInChildren<MeshFilter>())
            {
                var collider = filter.GetComponent<MeshCollider>();
                Assert.That(collider, Is.Not.Null);
                Assert.That(collider.enabled, Is.True);
                Assert.That(collider.sharedMesh, Is.SameAs(filter.sharedMesh));
                var point = index == 1 ? SceneBuilder.BoatStartPosition : Vector3.forward * 10f;
                Physics.SyncTransforms();
                Assert.That(collider.Raycast(new Ray(point + Vector3.up * 20f, Vector3.down), out _, 40f), Is.True);
            }
            var renderer = visual.GetComponent<MeshRenderer>();
            Assert.That(renderer.enabled, Is.True);
            Shader shader = renderer.sharedMaterial.shader;
            Assert.That(shader.name, Is.EqualTo("EyesOnTheLight/StormSea"));
            Assert.That(shader.isSupported, Is.True);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            var data = ShaderUtil.GetShaderData(shader).GetSerializedSubshader(0);
            Assert.That(data.PassCount, Is.EqualTo(1));
            Assert.That(data.GetPass(0).Name, Is.EqualTo("ForwardLit").IgnoreCase);
            Assert.That(renderer.sharedMaterial.GetTexture("_DetailNormalA"), Is.Not.Null);
            Assert.That(renderer.sharedMaterial.GetTexture("_DetailNormalB"), Is.Not.Null);
            var sea = visual.GetComponent<StormSea>();
            Assert.That(sea.intensity, Is.EqualTo(index == 1 ? 1f : 0.8f));
            Assert.That(sea.calmRadius, Is.EqualTo(StormSea.CalmInnerRadius));
            Assert.That(sea.calmOuterRadius, Is.EqualTo(StormSea.CalmOuterRadius));
            // Unity's fake-null Transform is IEnumerable; compare with == so NUnit never enumerates it.
            if (index == 1) Assert.That(sea.calmCenter == GameObject.Find("Boat Root").transform, Is.True);
            else Assert.That(sea.calmCenter == null, Is.True, "S2 has no boat shelter");
            sea.ApplySettings();
            Assert.That(Shader.GetGlobalVector("_StormSeaCalm").z, Is.EqualTo(index == 1 ? StormSea.CalmInnerRadius : 0f));
            if (index == 1)
            {
                Assert.That(sea.walkingController == null, Is.True);
                Assert.That(sea.samplingColliders, Is.Empty);
                Assert.That(Object.FindAnyObjectByType<BoatRocker>().waveDriven, Is.True);
                Assert.That(Object.FindAnyObjectByType<BoatRocker>().rollAmplitude, Is.EqualTo(BoatRocker.MaximumRoll));
                Assert.That(Object.FindAnyObjectByType<BoatRocker>().pitchAmplitude, Is.EqualTo(BoatRocker.MaximumPitch));
                Assert.That(Object.FindAnyObjectByType<HullWaterMask>().water, Is.EqualTo(new Renderer[] { renderer }));
            }
            else
            {
                Assert.That(sea.walkingController == Object.FindAnyObjectByType<XROrigin>()
                    .GetComponent<CharacterController>(), Is.True);
                Assert.That(sea.samplingColliders, Is.EquivalentTo(water.GetComponentsInChildren<MeshCollider>()));
                foreach (var collider in sea.samplingColliders)
                    Assert.That(Physics.GetIgnoreCollision(sea.walkingController, collider), Is.True,
                        "Retained water is queryable, but must not push/block the level S2 capsule");
                sea.enabled = false;
                foreach (var collider in sea.samplingColliders)
                    Assert.That(Physics.GetIgnoreCollision(sea.walkingController, collider), Is.False);
                sea.enabled = true;
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void SavedGridIsDenseThroughoutRouteAndCoversTheOriginalHorizon(int index)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[index], OpenSceneMode.Single);
            var mesh = GameObject.Find("Storm Sea").GetComponent<MeshFilter>().sharedMesh;
            Assert.That(AssetDatabase.Contains(mesh), Is.True);
            Assert.That(mesh.indexFormat, Is.EqualTo(UnityEngine.Rendering.IndexFormat.UInt32));
            Assert.That(mesh.vertexCount, Is.LessThan(200000));
            Assert.That(mesh.bounds.extents.y, Is.GreaterThanOrEqualTo(6f));
            var vertices = mesh.vertices;
            float start = index == 1 ? SceneBuilder.BoatStartPosition.z : 0f;
            float end = index == 1 ? start + BoatSpeedModel.DefaultRouteLength + BoatSpeedModel.MaximumCoastDistance
                + LightRevealModel.StartDistance : WalkOnWaterDirector.DefaultLightDistance;
            var xs = vertices.Select(v => v.x).Distinct().OrderBy(v => v).ToArray();
            var zs = vertices.Select(v => v.z).Distinct().OrderBy(v => v).ToArray();
            Check(xs, -25f, 25f); Check(zs, start - 25f, end + 25f);
            var old = GameObject.Find(index == 1 ? "Water (Water_Storm_Boat)" : "Water (Water_Storm)");
            foreach (var renderer in old.GetComponentsInChildren<Renderer>())
            {
                Assert.That(xs.First(), Is.LessThanOrEqualTo(renderer.bounds.min.x + 0.01f));
                Assert.That(xs.Last(), Is.GreaterThanOrEqualTo(renderer.bounds.max.x - 0.01f));
                Assert.That(zs.First(), Is.LessThanOrEqualTo(renderer.bounds.min.z + 0.01f));
                Assert.That(zs.Last(), Is.GreaterThanOrEqualTo(renderer.bounds.max.z - 0.01f));
            }

            void Check(float[] axis, float min, float max)
            {
                for (int i = 1; i < axis.Length; i++)
                    if (axis[i] >= min && axis[i - 1] <= max)
                        Assert.That(axis[i] - axis[i - 1], Is.LessThanOrEqualTo(0.5001f));
            }
        }
    }
}
