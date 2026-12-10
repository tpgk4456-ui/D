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
            var terrain = filters.Single(f => f.name == "S0 Mainland Land").sharedMesh;
            Assert.That(terrain.normals.All(n => n.y > 0), Is.True, "Rendered terrain must face up");
            Assert.That(ground.sharedMesh, Is.Not.SameAs(terrain), "Physics uses a separately tessellated mesh");
            Assert.That(ground.sharedMesh.normals.All(n => n.y > 0), Is.True, "Collision terrain must face up");
            AssertColliderEdges(ground.sharedMesh.vertices, ground.sharedMesh.triangles);
            var dressing = filters.Single(f => f.name == "S0 Mainland Dressing").sharedMesh;
            Assert.That(dressing.normals.Take(48 * 6).All(n => n.y > 0), Is.True, "Dirt path must face up");
            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(RenderSettings.fogDensity, Is.InRange(0.002f, 0.005f));
            Assert.That(Camera.main.farClipPlane, Is.GreaterThanOrEqualTo(1000f));
        }

        [TestCase(-4f)]
        [TestCase(2f)]
        [TestCase(8f)]
        public void MainlandStaysBelowSandAtTheEdgeThenRisesInland(float z)
        {
            var land = OpenMainland().GetComponentInChildren<MeshCollider>();
            float previousHeight = float.NegativeInfinity;
            foreach (float x in new[] { -13.5f, -13.6f, -13.8f, -14.2f, -14.7f })
            {
                Assert.That(land.Raycast(new Ray(new Vector3(x, 100, z), Vector3.down), out var hit, 200), Is.True);
                if (x == -13.5f) Assert.That(hit.point.y, Is.LessThan(0.035f), "Keep the existing sand on top");
                Assert.That(hit.point.y, Is.GreaterThanOrEqualTo(previousHeight - 0.001f), "Land rises smoothly inland");
                previousHeight = hit.point.y;
            }
            Assert.That(previousHeight, Is.GreaterThan(0.1f), "Land clearly rises out of the water");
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

        [Test]
        public void MainlandColliderSubdivisionPreservesTheSurfaceAndAvoidsHugeTriangles()
        {
            var type = typeof(SceneBuilder).GetNestedType("MainlandMesh", BindingFlags.NonPublic);
            var mesh = Activator.CreateInstance(type, true);
            var a = new Vector3(-1500, 7, -1500);
            var b = new Vector3(-3300, 19, -1500);
            var c = new Vector3(-1500, 13, 1500);
            type.GetMethod("ColliderFace").Invoke(mesh, new object[] { a, b, c });
            var vertices = (List<Vector3>)type.GetField("vertices").GetValue(mesh);
            var triangles = (List<int>)type.GetField("triangles").GetValue(mesh);
            Assert.That(triangles.Count, Is.GreaterThan(3));
            AssertColliderEdges(vertices.ToArray(), triangles.ToArray());
            var normal = Vector3.Cross(b - a, c - a);
            double projectedArea = 0;
            for (int i = 0; i < vertices.Count; i += 3)
            {
                var faceNormal = Vector3.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]);
                Assert.That(faceNormal.y, Is.GreaterThan(0), "Preserve upward winding");
                projectedArea += faceNormal.y;
            }
            foreach (var vertex in vertices)
                Assert.That(Mathf.Abs(Vector3.Dot(vertex - a, normal.normalized)), Is.LessThan(0.001f), "Stay on the source plane");
            Assert.That(projectedArea, Is.EqualTo(normal.y).Within(1f), "Preserve the whole source triangle");
        }

        private static void AssertColliderEdges(Vector3[] vertices, int[] triangles)
        {
            for (int i = 0; i < triangles.Length; i += 3)
                for (int edge = 0; edge < 3; edge++)
                    Assert.That(Vector3.Distance(vertices[triangles[i + edge]], vertices[triangles[i + (edge + 1) % 3]]),
                        Is.LessThanOrEqualTo(250.001f), "Collider edges stay below the 500 m PhysX warning threshold");
        }
    }
}
