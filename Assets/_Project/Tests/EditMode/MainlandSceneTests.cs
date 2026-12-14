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
        public void OpenSavedScenes()
        {
            previousScenes = EditorSceneManager.GetSceneManagerSetup();
            XriSamples.RequireImported();
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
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
            return GameObject.Find("S0 Terrain");
        }

        [Test]
        public void MainlandUsesEditableTerrainWithInstancedDetailsAndLitLayers()
        {
            var terrain = OpenMainland().GetComponent<Terrain>();
            Assert.That(terrain.terrainData.heightmapResolution, Is.GreaterThanOrEqualTo(513));
            Assert.That(terrain.materialTemplate.shader.name, Is.EqualTo("Universal Render Pipeline/Terrain/Lit"));
            Assert.That(terrain.terrainData.terrainLayers.Length, Is.EqualTo(5));
            Assert.That(terrain.drawInstanced, Is.True);
            Assert.That(terrain.detailObjectDistance, Is.InRange(50, 90));
            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(Camera.main.farClipPlane, Is.GreaterThanOrEqualTo(1000));
        }

        [TestCase(-4f)]
        [TestCase(2f)]
        [TestCase(8f)]
        public void MainlandStaysBelowSandAtTheEdgeThenRisesInland(float z)
        {
            var land = OpenMainland().GetComponentInChildren<TerrainCollider>();
            float previousHeight = float.NegativeInfinity;
            foreach (float x in new[] { -13.5f, -14f, -14.5f, -15f, -15.5f })
            {
                Assert.That(land.Raycast(new Ray(new Vector3(x, 100, z), Vector3.down), out var hit, 200), Is.True);
                if (x == -13.5f) Assert.That(hit.point.y, Is.LessThan(0.035f), "Keep the existing sand on top");
                Assert.That(hit.point.y, Is.GreaterThanOrEqualTo(previousHeight - 0.001f), "Land rises smoothly inland");
                previousHeight = hit.point.y;
            }
            Assert.That(previousHeight, Is.GreaterThan(0.1f), "Land clearly rises out of the water");
        }

        [TestCase(-15.5f, -4f)]
        [TestCase(-15.5f, 2f)]
        [TestCase(-15.5f, 8f)]
        [TestCase(-8f, -10f)]
        [TestCase(-8f, 14f)]
        public void JustInlandOfDrySandDownwardRayHitsMainlandInsteadOfWater(float x, float z)
        {
            var root = OpenMainland();
            var ray = new Ray(new Vector3(x, 100, z), Vector3.down);
            var land = root.GetComponentInChildren<TerrainCollider>();
            Assert.That(land.Raycast(ray, out var hit, 200), Is.True);
            Assert.That(hit.point.y, Is.GreaterThan(0.035f));
            Assert.That(Physics.Raycast(ray, out var first, 200, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(first.collider.GetComponentsInParent<Transform>(true).Any(t => t.name.StartsWith("Water (")), Is.False);
            var walk = UnityEngine.Object.FindAnyObjectByType<ShoreWalkArea>();
            Assert.That(walk.TryGround(new Vector3(x, 0, z), out _), Is.False, "Mainland must not extend the walk area");
            Assert.That(walk.TryGround(walk.Clamp(new Vector3(x, 0, z)), out _), Is.True);
        }

        [Test]
        public void CoastConnectsBeachToFarHillsAndLandContinuesBehindPlayer()
        {
            var root = OpenMainland();
            var land = root.GetComponentInChildren<TerrainCollider>();
            for (int z = -12; z <= 100; z += 2)
                AssertLand(-18, z);
            foreach (float x in new[] { -25f, -80f, -200f, -400f, -700f }) AssertLand(x, 2);
            foreach (var point in new[] { new Vector2(18, 70), new Vector2(21, 95), new Vector2(55, 82) })
                AssertLand(point.x, point.y);
            // Keep the boat and front lake open.
            Assert.That(land.Raycast(new Ray(new Vector3(3.5f, 100, 6.2f), Vector3.down), out var waterHit, 200) && waterHit.point.y > 0.035f, Is.False);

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
            var land = root.GetComponentInChildren<TerrainCollider>();
            foreach (var motion in UnityEngine.Object.FindObjectsByType<ShorePathMotion>())
                foreach (var point in motion.path)
                {
                    Assert.That(land.Raycast(new Ray(new Vector3(point.x, 100, point.z), Vector3.down), out var hit, 200), Is.True);
                    Assert.That(hit.point.y, Is.LessThanOrEqualTo(point.y + 0.05f), motion.name + " must remain above new terrain");
                }
        }

        [Test]
        public void ReopeningMainlandKeepsTerrainGuidAndOriginalSand()
        {
            var root = OpenMainland();
            var before = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(root.GetComponent<Terrain>().terrainData));
            var sand = UnityEngine.Object.FindAnyObjectByType<ShoreWalkArea>().sand.sharedMesh;
            var sandVertices = sand.vertices;
            var sandTriangles = sand.triangles;
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
            root = OpenMainland();
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(root.GetComponent<Terrain>().terrainData)), Is.EqualTo(before));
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

        [TestCase(23)]
        [TestCase(92)]
        [TestCase(213)]
        public void FieldStonesHaveIrregularOutwardFacingFacets(int seed)
        {
            var type = typeof(SceneBuilder).GetNestedType("MainlandMesh", BindingFlags.NonPublic);
            var mesh = Activator.CreateInstance(type, true);
            type.GetMethod("FieldStone").Invoke(mesh, new object[] {
                Vector3.zero, new Vector3(0.6f, 0.4f, 0.5f), Quaternion.identity, Color.white, new System.Random(seed) });
            var vertices = (List<Vector3>)type.GetField("vertices").GetValue(mesh);
            Assert.That(vertices.Count / 3, Is.EqualTo(28));
            for (int i = 0; i < vertices.Count; i += 3)
            {
                var a = vertices[i]; var b = vertices[i + 1]; var c = vertices[i + 2];
                Assert.That(Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3), Is.GreaterThan(0));
            }
            Assert.That(vertices.Select(p => p.y).Distinct().Count(), Is.GreaterThan(10), "Uneven rings must not form a regular prism");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BoundaryStonesVaryInSizeAndRotationWithDaylightBetweenShortClusters(bool west)
        {
            var type = typeof(SceneBuilder).GetNestedType("MainlandMesh", BindingFlags.NonPublic);
            var mesh = Activator.CreateInstance(type, true);
            var a = new Vector3(-13.5f, 0.08f, -5.8f);
            var b = west ? new Vector3(-13.5f, 0.08f, 10) : new Vector3(1.2f, 0.08f, -5.8f);
            Vector3 along = (b - a).normalized;
            Func<Vector3, Vector3?> surface = p => new Vector3(p.x, 0.115f, p.z); // Surface includes its 3.5 cm dressing offset.
            typeof(SceneBuilder).GetMethod("BoundaryStoneRow", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,
                new object[] { a, b, west ? Vector3.left : Vector3.back, mesh, surface, new System.Random(200123) });
            var vertices = (List<Vector3>)type.GetField("vertices").GetValue(mesh);
            var colors = (List<Color>)type.GetField("colors").GetValue(mesh);
            const int verticesPerStone = 28 * 3;
            Assert.That(vertices.Count % verticesPerStone, Is.Zero);
            Assert.That(vertices.Count / verticesPerStone, Is.GreaterThan(15));
            Assert.That(colors.All(c => c.a == 1f), Is.True);
            Assert.That(colors.Distinct().Count(), Is.GreaterThan(6));
            var widths = new HashSet<int>(); var rotations = new HashSet<Vector3Int>();
            float runStart = 0, runEnd = 0;
            int pairs = 0, gaps = 0;
            for (int i = 0; i < vertices.Count; i += verticesPerStone)
            {
                var stone = vertices.Skip(i).Take(verticesPerStone).ToArray();
                float low = stone.Min(p => Vector3.Dot(p - a, along)), high = stone.Max(p => Vector3.Dot(p - a, along));
                widths.Add(Mathf.RoundToInt((high - low) * 1000));
                rotations.Add(Vector3Int.RoundToInt(Vector3.Cross(stone[1] - stone[0], stone[2] - stone[0]).normalized * 100));
                Assert.That(high - low, Is.InRange(0.25f, 0.85f));
                Assert.That(stone.Min(p => p.y), Is.LessThan(0.08f), "Lower facets sink below the ground");
                Assert.That(stone.Max(p => p.y), Is.InRange(0.16f, 0.45f), "Low border, not a retaining wall");
                if (i == 0) { runStart = low; runEnd = high; }
                else if (low <= runEnd + 0.025f) { pairs++; runEnd = Mathf.Max(runEnd, high); }
                else
                {
                    Assert.That(low - runEnd, Is.InRange(0.15f, 0.36f));
                    Assert.That(runEnd - runStart, Is.LessThan(2f), "No continuous curb longer than two metres");
                    gaps++; runStart = low; runEnd = high;
                }
            }
            Assert.That(runEnd - runStart, Is.LessThan(2f));
            Assert.That(widths.Count, Is.GreaterThan(10));
            Assert.That(rotations.Count, Is.GreaterThan(10));
            Assert.That(pairs, Is.GreaterThan(1));
            Assert.That(gaps, Is.GreaterThan(10));
        }

        [Test]
        public void SavedMossMoundsHaveTerrainUnderTheirAnchors()
        {
            var land = OpenMainland().GetComponent<TerrainCollider>();
            var rocks = GameObject.Find("S0 Background").transform.Cast<Transform>()
                .Where(t => t.name.StartsWith("Rock_") || t.name.StartsWith("Stone_")).ToArray();
            Assert.That(rocks.Length, Is.GreaterThan(15));
            foreach (var rock in rocks)
                Assert.That(land.Raycast(new Ray(rock.position + Vector3.up * 100, Vector3.down), out _, 200),
                    Is.True, rock.name + " has no terrain beneath its anchor");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BoundaryStoneRowSkipsMissingLandAndUnsupportedFootprints(bool supportCentres)
        {
            var type = typeof(SceneBuilder).GetNestedType("MainlandMesh", BindingFlags.NonPublic);
            var data = Activator.CreateInstance(type, true);
            int samples = 0;
            // The strip supports every centre, but its edge cannot support a whole rock.
            Func<Vector3, Vector3?> surface = p =>
            {
                samples++;
                return supportCentres && Mathf.Abs(p.z + 6.11f) < 0.061f
                    ? new Vector3(p.x, 0.115f, p.z) : (Vector3?)null;
            };
            Assert.DoesNotThrow(() => typeof(SceneBuilder).GetMethod("BoundaryStoneRow", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { new Vector3(-13.5f, 0, -5.8f), new Vector3(1.2f, 0, -5.8f),
                    Vector3.back, data, surface, new System.Random(200123) }));
            Assert.That(samples, Is.GreaterThan(15), "Missing land must not stall the scatter cursor");
            Assert.That((List<Vector3>)type.GetField("vertices").GetValue(data), Is.Empty);
        }

        [TestCase(-13.5f, -4f, -1f, 0f)]
        [TestCase(-13.5f, 2f, -1f, 0f)]
        [TestCase(-13.5f, 8f, -1f, 0f)]
        [TestCase(-13f, -5.8f, 0f, -1f)]
        [TestCase(-13f, 10f, 0f, 1f)]
        public void MainlandSandSeamHasNoVerticalStep(float x, float z, float outX, float outZ)
        {
            var land = OpenMainland().GetComponentInChildren<TerrainCollider>();
            var edge = new Vector3(x, 0, z); var outward = new Vector3(outX, 0, outZ);
            float before = Height(-0.02f), after = Height(0.02f);
            Assert.That(Mathf.Abs(after - before), Is.LessThan(0.025f), "Continuous shallow terrain across the former curb");
            Assert.That(Height(0), Is.LessThan(0.035f), "Original sand covers the join");

            float Height(float distance)
            {
                var point = edge + outward * distance;
                Assert.That(land.Raycast(new Ray(point + Vector3.up * 100, Vector3.down), out var hit, 200), Is.True);
                return hit.point.y;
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
