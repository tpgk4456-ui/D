using System.Linq;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Scenery;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EyesOnTheLight.Tests
{
    public sealed class StormWaveTests
    {
        [TestCase("Storm Wave Wall", 12f, 4f, 10.4f)]
        [TestCase("Storm Side Wave", 4f, 2f, 5.8f)]
        [TestCase("Storm Decorative Wave", 17f, 4.4f, 12.1f)]
        public void GeneratedCurlHasSharedSmoothNormalsSkirtAndBudget(string name, float length, float height, float thickness)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SceneBuilder.GeneratedFolder + "/" + name + ".asset");
            Assert.That(mesh, Is.Not.Null);
            Assert.That(mesh.triangles.Length / 3, Is.LessThan(10000));
            Assert.That(mesh.vertexCount, Is.EqualTo(49 * StormWaveMesh.RingSize + 2 + StormWaveMesh.SprayCount * 6));
            Assert.That(mesh.vertices.Distinct().Count(), Is.EqualTo(mesh.vertexCount), "No duplicated-position flat normal seams");
            Assert.That(mesh.bounds.size.x, Is.EqualTo(length).Within(0.001f));
            Assert.That(mesh.bounds.size.z, Is.EqualTo(thickness).Within(0.001f));
            Assert.That(mesh.bounds.max.y, Is.EqualTo(height).Within(0.001f));
            Assert.That(mesh.bounds.min.y, Is.LessThanOrEqualTo(-1f));
            if (name != "Storm Wave Wall")
                Assert.That(mesh.vertices.Where(v => Mathf.Abs(v.x) < length * 0.25f).Min(v => v.y), Is.LessThanOrEqualTo(-1f),
                    "The entire base has a submerged skirt, including the middle of the curl");
            Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
            var normals = mesh.normals;
            Assert.That(normals.All(n => Mathf.Abs(n.magnitude - 1f) < 0.001f), Is.True);
            // Along the sweep there must be smooth shared normals, including the tapered shoulders.
            for (int i = 0; i < 48; i++)
                for (int j = 0; j < StormWaveMesh.RingSize; j++)
                    if (mesh.vertices[i * StormWaveMesh.RingSize + j].y > 0f && mesh.vertices[(i + 1) * StormWaveMesh.RingSize + j].y > 0f)
                    Assert.That(Vector3.Dot(normals[i * StormWaveMesh.RingSize + j], normals[(i + 1) * StormWaveMesh.RingSize + j]),
                        Is.GreaterThan(0.5f));
        }

        [Test]
        public void SharedProfileHasLongBackRecessedFaceReturningThinTipAndSubmergedEnds()
        {
            foreach (string name in new[] { "Storm Wave Wall", "Storm Side Wave", "Storm Decorative Wave" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SceneBuilder.GeneratedFolder + "/" + name + ".asset");
                var v = mesh.vertices;
                int middle = 24 * StormWaveMesh.RingSize;
                float height = v[middle + 24].y;
                Assert.That(v[middle].z - v[middle + 24].z, Is.GreaterThan(height * 2), name + " back slope");
                Assert.That(v[middle + 66].z - v[middle + 36].z, Is.GreaterThan(height * .3f), name + " hollow front");
                Assert.That(v[middle + 48].z - v[middle + 36].z, Is.GreaterThan(height * .1f), name + " lip returns downward");
                Assert.That(v[middle + 36].y - v[middle + 48].y, Is.GreaterThan(height * .1f));
                Assert.That(Vector3.Distance(v[middle + 47], v[middle + 49]), Is.LessThan(height * .05f), name + " thin tip");
                Assert.That(v.Take(StormWaveMesh.RingSize).Max(p => p.y), Is.LessThan(-1f));
                Assert.That(v.Skip(48 * StormWaveMesh.RingSize).Take(StormWaveMesh.RingSize).Max(p => p.y), Is.LessThan(-1f));
                Assert.That(v[8 * StormWaveMesh.RingSize + 24].y, Is.LessThan(height * .9f), name + " gradual shoulders");
                Assert.That(v[18 * StormWaveMesh.RingSize + 24].y, Is.LessThan(height * .96f), name + " uneven ridge");
                for(int j=0;j<StormWaveMesh.RingSize;j++)
                    if(v[middle+j].y<0)
                        Assert.That(mesh.colors[middle+j].r, Is.EqualTo(1), name + " skirt follows the sea fully");
            }
        }

        [Test]
        public void CrestVariationsKeepEverySweptProfileFreeOfSelfIntersections()
        {
            foreach(string name in new[] { "Storm Wave Wall", "Storm Side Wave", "Storm Decorative Wave" })
            {
                var v=AssetDatabase.LoadAssetAtPath<Mesh>(SceneBuilder.GeneratedFolder + "/" + name + ".asset").vertices;
                for(int ring=1;ring<StormWaveMesh.LengthSegments;ring++)
                    for(int a=0;a<StormWaveMesh.RingSize;a++)
                        for(int b=a+2;b<StormWaveMesh.RingSize;b++)
                        {
                            if(a==0 && b==StormWaveMesh.RingSize-1) continue;
                            int start=ring*StormWaveMesh.RingSize;
                            Vector3 p=v[start+a],q=v[start+(a+1)%StormWaveMesh.RingSize];
                            Vector3 r=v[start+b],s=v[start+(b+1)%StormWaveMesh.RingSize];
                            if(Orientation(p,q,r)*Orientation(p,q,s)<-1e-15f && Orientation(r,s,p)*Orientation(r,s,q)<-1e-15f)
                                Assert.Fail($"{name}: folded profile at ring {ring}, edges {a}/{b}");
                        }
            }
            float Orientation(Vector3 a,Vector3 b,Vector3 c)=>(b.z-a.z)*(c.y-a.y)-(b.y-a.y)*(c.z-a.z);
        }

        [Test]
        public void WaveUsesTheStormSeaPaletteAndDetailAtTheWaterline()
        {
            var wave = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + "/Storm Wave.mat");
            var sea = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.GeneratedFolder + "/S2 Storm Sea.mat");
            foreach (string property in new[] { "_DeepColor", "_CrestColor", "_FoamColor" })
                Assert.That(((Vector4)(wave.GetColor(property) - sea.GetColor(property))).magnitude, Is.LessThan(.000001f), property);
            Assert.That(wave.GetFloat("_DetailStrength"), Is.EqualTo(sea.GetFloat("_DetailStrength")));
        }

        [Test]
        public void WallDuckLaneBottomAndCrossingThicknessStayAt06eDimensions()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SceneBuilder.GeneratedFolder + "/Storm Wave Wall.asset");
            var vertices = mesh.vertices;
            // The body rises behind the lane. Its returning lip alone occupies the judged slab.
            var lane = vertices.Where(v => Mathf.Abs(v.x) <= 4.5f && v.z <= WaveWall.VisualThickness * .5f + .0001f).ToArray();
            Assert.That(lane.Min(v => v.y), Is.EqualTo(WaveWall.DefaultBottom).Within(0.0001f));
            Assert.That(lane.Max(v => v.z) - lane.Min(v => v.z), Is.EqualTo(WaveWall.VisualThickness).Within(0.0001f));
            for (int i = 0; i < vertices.Length; i++)
                if (Mathf.Abs(vertices[i].x) <= 4.5f && vertices[i].z <= WaveWall.VisualThickness * .5f + .0001f)
                    Assert.That(mesh.colors[i].r, Is.Zero, "Sea following cannot shift the judged duck lane");
            Assert.That(vertices.Any(v => Mathf.Abs(v.x)<1 && v.y < -1 && v.z > .4f), Is.True,
                "A barrel needs real water rising behind the crossing slab");
        }

        [Test]
        public void SceneUsesProceduralDecorAndKeepsBarrelAndPlank()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[2]);
            Assert.That(GameObject.Find("Decor WaveWall").GetComponent<StormWave>(), Is.Not.Null);
            Assert.That(GameObject.Find("Decor Barrel"), Is.Not.Null);
            Assert.That(GameObject.Find("Decor Plank"), Is.Not.Null);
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
