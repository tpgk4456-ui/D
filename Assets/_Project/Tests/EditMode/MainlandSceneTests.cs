using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace EyesOnTheLight.Tests
{
    public sealed class MainlandSceneTests
    {
        private SceneSetup[] previousScenes;

        [OneTimeSetUp]
        public void BuildScenes()
        {
            previousScenes = EditorSceneManager.GetSceneManagerSetup();
            XriSamples.RequireImported();
            SceneBuilder.Build();
        }

        [OneTimeTearDown]
        public void RestoreScenes()
        {
            if (previousScenes != null && previousScenes.Length > 0 && previousScenes.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static GameObject OpenMainland()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
            Physics.SyncTransforms();
            return SceneManager.GetActiveScene().GetRootGameObjects().Single(r => r.name == "S0 Mainland Terrain");
        }

        [Test]
        public void MainlandIsCombinedStaticLitVertexColorGeometryWithinQuestBudget()
        {
            var root = OpenMainland();
            var filters = root.GetComponentsInChildren<MeshFilter>();
            Assert.That(filters, Has.Length.EqualTo(2));
            Assert.That(filters.Sum(f => f.sharedMesh.triangles.Length / 3), Is.LessThan(25000));
            Assert.That(root.GetComponentsInChildren<TeleportationArea>(), Is.Empty);
            Assert.That(root.GetComponentsInChildren<Collider>(), Has.Length.EqualTo(1));
            var material = filters[0].GetComponent<Renderer>().sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("EyesOnTheLight/VertexColorLowPoly"));
            foreach (var filter in filters)
            {
                Assert.That(filter.gameObject.isStatic, Is.True);
                Assert.That(AssetDatabase.Contains(filter.sharedMesh), Is.True);
                Assert.That(filter.GetComponent<Renderer>().sharedMaterial, Is.SameAs(material));
                Assert.That(filter.sharedMesh.colors, Has.Length.EqualTo(filter.sharedMesh.vertexCount));
                Assert.That(filter.sharedMesh.colors.All(c => c.a == 1f), Is.True, "Terrain responds to departure sunset");
            }
            var ground = root.GetComponentInChildren<MeshCollider>();
            Assert.That(ground.sharedMesh.normals.All(n => n.y > 0), Is.True);
            var dressing = filters.Single(f => f.name == "S0 Mainland Dressing").sharedMesh;
            Assert.That(dressing.normals.Take(48 * 6).All(n => n.y > 0), Is.True, "Dirt path must face up");
            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(RenderSettings.fogDensity, Is.InRange(0.002f, 0.005f));
            Assert.That(Camera.main.farClipPlane, Is.GreaterThanOrEqualTo(1000f));
        }

        [TestCase(-14.2f, -4f)]
        [TestCase(-14.2f, 2f)]
        [TestCase(-14.2f, 8f)]
        [TestCase(-8f, -8f)]
        [TestCase(-8f, 12f)]
        public void JustInlandOfDrySandDownwardRayHitsMainlandInsteadOfWater(float x, float z)
        {
            var root = OpenMainland();
            var ray = new Ray(new Vector3(x, 100, z), Vector3.down);
            var land = root.GetComponentInChildren<MeshCollider>();
            Assert.That(land.Raycast(ray, out var hit, 200), Is.True);
            Assert.That(hit.point.y, Is.GreaterThan(0.035f));
            Assert.That(Physics.Raycast(ray, out var first, 200, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(first.collider.transform.root.name.StartsWith("Water ("), Is.False);
            var walk = UnityEngine.Object.FindAnyObjectByType<ShoreWalkArea>();
            Assert.That(walk.TryGround(new Vector3(x, 0, z), out _), Is.False, "Mainland must not extend the walk area");
            Assert.That(walk.TryGround(walk.Clamp(new Vector3(x, 0, z)), out _), Is.True);
        }

        [Test]
        public void CoastConnectsBeachToFarHillsAndLandContinuesBehindPlayer()
        {
            var root = OpenMainland();
            var land = root.GetComponentInChildren<MeshCollider>();
            for (int z = -12; z <= 100; z += 2)
                AssertLand(-18, z);
            foreach (float x in new[] { -25f, -80f, -200f, -400f, -800f }) AssertLand(x, 2);
            foreach (var point in new[] { new Vector2(18, 70), new Vector2(21, 95), new Vector2(55, 82) })
                AssertLand(point.x, point.y);
            // Keep the boat and front lake open.
            Assert.That(land.Raycast(new Ray(new Vector3(3.5f, 100, 6.2f), Vector3.down), out _, 200), Is.False);

            void AssertLand(float x, float z)
            {
                Assert.That(land.Raycast(new Ray(new Vector3(x, 100, z), Vector3.down), out var hit, 200), Is.True, $"Land at {x}, {z}");
                Assert.That(hit.point.y, Is.GreaterThan(0.035f), $"Dry land at {x}, {z}");
            }
        }

        [Test]
        public void MainlandStaysBelowExistingCrowdAndPrayerPaths()
        {
            var root = OpenMainland();
            var land = root.GetComponentInChildren<MeshCollider>();
            foreach (var motion in UnityEngine.Object.FindObjectsByType<ShorePathMotion>())
                foreach (var point in motion.path)
                {
                    Assert.That(land.Raycast(new Ray(new Vector3(point.x, 100, point.z), Vector3.down), out var hit, 200), Is.True);
                    Assert.That(hit.point.y, Is.LessThanOrEqualTo(point.y + 0.05f), motion.name + " must remain above new terrain");
                }
        }

        [Test]
        public void RebuildingMainlandIsDeterministicAndKeepsOriginalSand()
        {
            var root = OpenMainland();
            var before = root.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh.vertices).ToArray();
            var sand = UnityEngine.Object.FindAnyObjectByType<ShoreWalkArea>().sand.sharedMesh;
            var sandVertices = sand.vertices;
            var sandTriangles = sand.triangles;
            SceneBuilder.Build();
            root = OpenMainland();
            var after = root.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < before.Length; i++) Assert.That(after[i].sharedMesh.vertices, Is.EqualTo(before[i]));
            sand = UnityEngine.Object.FindAnyObjectByType<ShoreWalkArea>().sand.sharedMesh;
            Assert.That(sand.vertices, Is.EqualTo(sandVertices));
            Assert.That(sand.triangles, Is.EqualTo(sandTriangles));
        }

        [TestCase("Box")]
        [TestCase("Crown")]
        public void MainlandSolidPrimitivesHaveOutwardFacingTriangles(string method)
        {
            var type = typeof(SceneBuilder).GetNestedType("MainlandMesh", BindingFlags.NonPublic);
            var mesh = Activator.CreateInstance(type, true);
            type.GetMethod(method).Invoke(mesh, new object[] { Vector3.zero, Vector3.one, Color.white });
            var vertices = (List<Vector3>)type.GetField("vertices").GetValue(mesh);
            for (int i = 0; i < vertices.Count; i += 3)
            {
                var a = vertices[i]; var b = vertices[i + 1]; var c = vertices[i + 2];
                Assert.That(Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3), Is.GreaterThan(0));
            }
        }
    }
}
