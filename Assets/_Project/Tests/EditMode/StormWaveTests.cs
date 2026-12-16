using System;
using System.IO;
using System.Linq;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class StormWaveTests
    {
        [Serializable] private sealed class ExportedWave
        {
            public Vector3[] vertices;
            public Vector2[] uv;
            public Color[] colors;
            public int[] triangles;
            public int segments, ringSize, bodyVertexCount;
            public float judgedLength;
        }

        [TestCase("Storm Side Wave", 4f, 2f)]
        [TestCase("Storm Wave Wall", 12f, 4f)]
        [TestCase("Storm Decorative Wave", 10f, 4.4f)]
        public void WaveIsOneHillShapedSheetWithAnOverhangingLipAndEndsBelowTheSea(string name, float core, float height)
        {
            var data = JsonUtility.FromJson<ExportedWave>(File.ReadAllText(SceneBuilder.GeneratedFolder + "/Storm08c/" + name + ".json"));
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SceneBuilder.GeneratedFolder + "/" + name + ".asset");
            Assert.That(mesh, Is.Not.Null);
            // Also catches stale assets when the wave migration has not been run.
            var v = mesh.vertices;
            Assert.That(v.Length, Is.EqualTo(data.vertices.Length));
            Assert.That(v.Zip(data.vertices, Vector3.Distance).Max(), Is.LessThan(0.0005f));
            Assert.That(mesh.triangles, Is.EqualTo(data.triangles));
            Assert.That(mesh.triangles.Length / 3, Is.LessThan(6000));
            Assert.That(mesh.normals.All(n => Mathf.Abs(n.magnitude - 1f) < .001f), Is.True);
            Assert.That(v.Length, Is.EqualTo((data.segments + 1) * data.ringSize), "One sheet, no separate foam pieces");
            Assert.That(mesh.bounds.size.x, Is.EqualTo(core * 1.7f).Within(.001f));
            float[] ridge = Enumerable.Range(0, data.segments + 1)
                .Select(i => v.Skip(i * data.ringSize).Take(data.ringSize).Max(p => p.y)).ToArray();
            Assert.That(ridge.Max(), Is.InRange(height * .9f, height * 1.05f));
            Assert.That(ridge.First(), Is.LessThan(0f)); Assert.That(ridge.Last(), Is.LessThan(0f));
            // The outline falls gradually: no near-vertical slab end anywhere along the wave.
            float step = core * 1.7f / data.segments;
            for (int i = 2; i < data.segments - 1; i++)
                Assert.That(Mathf.Abs(ridge[i + 1] - ridge[i]) / step, Is.LessThan(2.2f), "Slab end at ring " + i);
            for (int i = 0; i <= data.segments; i++)
                if (Mathf.Abs(v[i * data.ringSize].x) <= core * .5f)
                    Assert.That(ridge[i], Is.GreaterThan(height * .5f), "The judged lane is visibly blocked");
            int peaks = Enumerable.Range(1, data.segments - 1).Count(i => ridge[i] > ridge[i - 1] && ridge[i] >= ridge[i + 1]);
            Assert.That(peaks, Is.InRange(3, 7), "Uneven crest");
            // Every section starts and ends below the sea, so the open base is never seen.
            for (int i = 0; i <= data.segments; i++)
            {
                Assert.That(v[i * data.ringSize].y, Is.LessThan(0f));
                Assert.That(v[(i + 1) * data.ringSize - 1].y, Is.LessThan(0f));
            }
            int middle = data.segments / 2 * data.ringSize;
            Vector3 At(float profile) => v[Enumerable.Range(middle, data.ringSize).OrderBy(i => Mathf.Abs(data.uv[i].y - profile)).First()];
            Vector3 crest = At(5f / 17f), tip = At(8f / 17f), face = At(12f / 17f);
            Assert.That(crest.y - tip.y, Is.GreaterThan(height * .2f), "Lip curls down");
            Assert.That(crest.z, Is.GreaterThan(tip.z), "Lip is thrown forward");
            Assert.That(face.z - tip.z, Is.GreaterThan(height * .4f), "Hollow face under the lip");
        }

        [Test]
        public void WaveUsesTheStormSeaPaletteWithoutFineDetailAtTheWaterline()
        {
            var wave = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + "/Storm Wave.mat");
            var sea = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + "/S2 Storm Sea.mat");
            foreach (string property in new[] { "_DeepColor", "_CrestColor", "_FoamColor" })
                Assert.That(((Vector4)(wave.GetColor(property) - sea.GetColor(property))).magnitude, Is.LessThan(.000001f), property);
            Assert.That(wave.GetFloat("_DetailStrength"), Is.Zero);
            Assert.That(sea.GetFloat("_DetailStrength"), Is.Zero);
        }

        [Test]
        public void WallDuckLaneBottomAndCrossingThicknessStayAt06eDimensions()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SceneBuilder.GeneratedFolder + "/Storm Wave Wall.asset");
            var vertices = mesh.vertices;
            // The body rises behind the lane. Its returning lip alone occupies the judged slab.
            var lane = vertices.Where(v => Mathf.Abs(v.x) <= 4.5f && v.z <= WaveWall.VisualThickness * .5f + .0001f).ToArray();
            Assert.That(lane.Min(v => v.y), Is.EqualTo(WaveWall.DefaultBottom).Within(0.0001f));
            Assert.That(lane.Min(v => v.z), Is.EqualTo(-WaveWall.VisualThickness*.5f).Within(0.0001f));
            Assert.That(vertices.Any(v=>Mathf.Abs(v.x)<=4.5f && v.z>WaveWall.VisualThickness*.5f && v.y>WaveWall.DefaultBottom),Is.True,
                "The continuous curl crosses the back of the judged slab; a vertex need not lie on its clipping plane");
            for (int i = 0; i < vertices.Length; i++)
                if (Mathf.Abs(vertices[i].x) <= 4.5f && vertices[i].z <= WaveWall.VisualThickness * .5f + .0001f)
                    Assert.That(mesh.colors[i].r, Is.Zero, "Sea following cannot shift the judged duck lane");
            Assert.That(vertices.Any(v => Mathf.Abs(v.x)<1 && v.y < -.05f && v.z > .4f), Is.True,
                "A barrel needs real water rising behind the crossing slab");
        }

        [Test]
        public void SceneUsesProceduralDecorAndBarrelWithoutPlanks()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[2]);
            Assert.That(GameObject.Find("Decor WaveWall").GetComponent<StormWave>(), Is.Not.Null);
            Assert.That(GameObject.Find("Decor Barrel"), Is.Not.Null);
            Assert.That(GameObject.Find("Decor Plank"), Is.Null);
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                Assert.That(AssetDatabase.GetAssetPath(filter.sharedMesh), Does.Not.EndWith("WaveWall.fbx"));
            var art = AssetDatabase.LoadAssetAtPath<ObstacleArt>("Assets/_Project/Resources/ObstacleArt.asset");
            Assert.That(art.waveWall, Is.Null);
            Assert.That(art.wallMesh, Is.Not.Null);
            Assert.That(art.sideWaveMesh, Is.Not.Null);
            var spawner = Object.FindAnyObjectByType<ObstacleSpawner>();
            var wave = ObstacleFactory.Create(ObstacleType.SideWave, spawner.player, ObstacleSide.Left);
            try
            {
                var surface = wave.GetComponentInChildren<StormWave>(true);
                Vector3 root = wave.transform.position;
                surface.ApplySurface();
                Assert.That(wave.transform.position, Is.EqualTo(root), "Following is visual only; crossing stays fixed");
                Assert.That(surface.transform.forward.x, Is.EqualTo(-1f).Within(0.001f));
            }
            finally { Object.DestroyImmediate(wave.gameObject); }
        }

        [Test]
        public void StormWaveShaderCompilesAndIsRetainedForPlayer()
        {
            var shader = Shader.Find("EyesOnTheLight/StormWave");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            Assert.That(AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + "/Storm Wave.mat").shader, Is.EqualTo(shader));
        }
    }
}
