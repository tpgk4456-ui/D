using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Scenery;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class S0TerrainTests
    {
        private SceneSetup[] previous;
        [SetUp] public void Open()
        {
            previous = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0]);
            Physics.SyncTransforms();
        }
        [TearDown] public void Restore()
        {
            if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        [Test] public void BackgroundIsHandOwnedPrefabAndTerrainUsesItsOwnDataAndCollider()
        {
            var root = GameObject.Find("S0 Background");
            Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(root), Is.True);
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root), Is.EqualTo(SceneBuilder.S0BackgroundPath));
            var terrain = root.GetComponentInChildren<Terrain>();
            Assert.That(AssetDatabase.GetAssetPath(terrain.terrainData), Is.EqualTo(SceneBuilder.S0TerrainPath));
            Assert.That(terrain.GetComponent<TerrainCollider>().terrainData, Is.SameAs(terrain.terrainData));
            Assert.That(GameObject.Find("Hills"), Is.Null);
            Assert.That(GameObject.Find("S0 Mainland Terrain"), Is.Null);
            Assert.That(terrain.terrainData.terrainLayers.Select(AssetDatabase.GetAssetPath),
                Is.All.StartsWith("Assets/Idyllic Fantasy Nature/Terrain Layer/"));
        }

        [Test] public void TerrainNeverPokesThroughSandAndHasNoGrassOnSandOrWater()
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var walk = Object.FindAnyObjectByType<ShoreWalkArea>();
            int sandSamples = 0;
            for (float x = -13.5f; x <= 1.2f; x += 0.2f)
                for (float z = -5.8f; z <= 10; z += 0.2f)
                {
                    var p = new Vector3(x, 0, z);
                    if (!walk.TryGround(p, out var surface)) continue;
                    Assert.That(terrain.SampleHeight(p) + terrain.transform.position.y, Is.LessThan(surface.y), "Terrain covers sand at " + p);
                    sandSamples++;
                }
            Assert.That(sandSamples, Is.GreaterThan(3000));
            var data = terrain.terrainData;
            int total = 0;
            for (int layer = 0; layer < data.detailPrototypes.Length; layer++)
            {
                var map = data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, layer);
                for (int z = 0; z < data.detailHeight; z++)
                    for (int x = 0; x < data.detailWidth; x++)
                    {
                        int count = map[z, x];
                        if (count == 0) continue;
                        total += count;
                        var p = terrain.transform.position + new Vector3((x + 0.5f) / data.detailWidth * data.size.x, 0,
                            (z + 0.5f) / data.detailHeight * data.size.z);
                        Assert.That(walk.TryGround(p, out _), Is.False, "Detail layer " + layer + " covers sand at " + p);
                        Assert.That(terrain.SampleHeight(p) + terrain.transform.position.y, Is.GreaterThan(0.035f), "Detail grass is underwater at " + p);
                    }
            }
            Assert.That(total, Is.InRange(20000, 65000), "Keep a dense, bounded VR grass carpet");
        }

        [Test] public void DirtPathAndForestVariationArePaintedIntoSavedAlphamaps()
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var data = terrain.terrainData;
            for (int i = 1; i < 9; i++)
            {
                float t = i / 10f;
                var p = new Vector3(-13.8f - 49 * t, 0, 2 - 30 * t + 4 * Mathf.Sin(t * Mathf.PI)) - terrain.transform.position;
                var alpha = data.GetAlphamaps((int)(p.x / data.size.x * data.alphamapWidth), (int)(p.z / data.size.z * data.alphamapHeight), 1, 1);
                Assert.That(alpha[0, 0, 2], Is.GreaterThan(0.65f), "Saved dirt path is missing at segment " + i);
            }
            var map = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            float forest = 0, rock = 0, sand = 0;
            for (int z = 0; z < data.alphamapHeight; z += 4)
                for (int x = 0; x < data.alphamapWidth; x += 4)
                { forest += map[z, x, 1]; sand += map[z, x, 3]; rock += map[z, x, 4]; }
            Assert.That(forest, Is.GreaterThan(100), "Forest variation was reset");
            Assert.That(sand, Is.GreaterThan(10), "Beach transition paint was reset");
            Assert.That(rock, Is.GreaterThan(10), "Slope rock paint was reset");
        }

        [Test] public void CrowdAndPrayerPathsFollowTerrainAndRetainOriginalHillHeights()
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.ArtFolder + "/Models/Hills.fbx");
            var hills = Object.Instantiate(source);
            hills.transform.SetPositionAndRotation(new Vector3(2, 0, -2), Quaternion.identity);
            hills.transform.localScale = Vector3.one;
            var colliders = hills.GetComponentsInChildren<MeshFilter>().Select(f =>
            {
                var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; return c;
            }).ToArray();
            Physics.SyncTransforms();
            try
            {
                foreach (var motion in Object.FindObjectsByType<ShorePathMotion>(FindObjectsSortMode.None))
                    foreach (var point in motion.path)
                    {
                        float ground = terrain.SampleHeight(point) + terrain.transform.position.y;
                        // Imported model pivots sit just above their lowest foot vertices.
                        float offset = motion.path[0].y - (terrain.SampleHeight(motion.path[0]) + terrain.transform.position.y);
                        Assert.That(Mathf.Abs(point.y - offset - ground), Is.LessThan(0.15f), motion.name + " floats above terrain at " + point);
                        var hits = colliders.Select(c => c.Raycast(new Ray(new Vector3(point.x, 150, point.z), Vector3.down), out var hit, 300)
                            ? hit.point.y : float.NegativeInfinity).ToArray();
                        Assert.That(Mathf.Abs(ground - hits.Max()), Is.LessThan(0.15f), motion.name + " changed original hill height at " + point);
                    }
            }
            finally { Object.DestroyImmediate(hills); }
        }

        [Test] public void VegetationWritesOnlyPrivateMaterialsIncludingTerrainDetailPrototypes()
        {
            var globals = Object.FindAnyObjectByType<IdyllicVegetation>();
            Assert.That(globals.materials, Is.Not.Empty);
            foreach (var material in globals.materials)
                Assert.That(AssetDatabase.GetAssetPath(material), Does.StartWith(SceneBuilder.GeneratedFolder + "/Idyllic/S0/"), material.name);
            foreach (var renderer in GameObject.Find("S0 Background").GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    Assert.That(AssetDatabase.GetAssetPath(material), Does.Not.StartWith("Assets/Idyllic Fantasy Nature/"), renderer.name + " uses writable package material");
            foreach (var detail in Object.FindAnyObjectByType<Terrain>().terrainData.detailPrototypes)
                foreach (var material in detail.prototype.GetComponent<Renderer>().sharedMaterials)
                    Assert.That(globals.materials, Does.Contain(material), detail.prototype.name + " is missing safe wind settings");
        }

        [Test] public void TwoReopensLeaveHandOwnedAssetsByteIdentical()
        {
            string Hash(string path)
            {
                using var sha = SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)));
            }
            var paths = new[] { SceneBuilder.S0TerrainPath, SceneBuilder.S0BackgroundPath };
            var before = paths.Select(Hash).ToArray();
            for (int run = 0; run < 2; run++)
            {
                EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0], OpenSceneMode.Single);
                Assert.That(paths.Select(Hash), Is.EqualTo(before), "Reopen " + (run + 1) + " overwrote a hand-owned S0 asset");
            }
        }
    }
}
