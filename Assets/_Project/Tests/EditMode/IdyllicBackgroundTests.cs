using System;
using System.Linq;
using System.Reflection;
using EyesOnTheLight.Boat;
using EyesOnTheLight.EditorTools;
using EyesOnTheLight.Ending;
using EyesOnTheLight.Scenery;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Shore;
using NUnit.Framework;
using Unity.Collections;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.Tests
{
    public sealed class IdyllicBackgroundTests
    {
        private SceneSetup[] previous;

        [SetUp]
        public void RememberScenes() => previous = EditorSceneManager.GetSceneManagerSetup();

        [TearDown]
        public void RestoreScenes()
        {
            if (previous != null && previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static T[] All<T>() where T : Component => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static Transform Open(int index)
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[index], OpenSceneMode.Single);
            Physics.SyncTransforms();
            return SceneManager.GetActiveScene().GetRootGameObjects().Single(r => r.name == "Idyllic Background").transform;
        }

        private static Transform[] Instances(Transform root) => root.Cast<Transform>().ToArray();
        private static float DistanceXZ(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SavedBackgroundHasConnectedPackagePrefabsWithinBudgetAndNoPhysics(int index)
        {
            var root = Open(index);
            var instances = Instances(root);
            Assert.That(instances.Length, Is.InRange(41, 350));
            if (index <= 1) Assert.That(instances.Length, Is.EqualTo(index == 0 ? 251 : 178), "S0 unchanged; S1 route scenery budget");
            Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(root.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
            foreach (var instance in instances)
            {
                Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(instance.gameObject), Is.True, instance.name);
                var source = PrefabUtility.GetCorrespondingObjectFromSource(instance.gameObject);
                Assert.That(source, Is.Not.Null, instance.name);
                Assert.That(AssetDatabase.GetAssetPath(source), Does.StartWith("Assets/Idyllic Fantasy Nature/Prefabs/"));
                Assert.That(instance.GetComponentsInChildren<Renderer>(true), Is.Not.Empty, instance.name);
                Assert.That(instance.localScale.x, Is.GreaterThan(0));
                Assert.That(instance.localScale.y, Is.EqualTo(instance.localScale.x));
                Assert.That(instance.localScale.z, Is.EqualTo(instance.localScale.x));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SavedBackgroundUsesStaticBatchingAndDisablesDistantShadows(int index)
        {
            var root = Open(index);
            var playerStart = All<XROrigin>().Single().transform.position;
            int distant = 0;
            foreach (var instance in Instances(root))
            {
                foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                    Assert.That(GameObjectUtility.GetStaticEditorFlags(child.gameObject) & StaticEditorFlags.BatchingStatic,
                        Is.EqualTo(StaticEditorFlags.BatchingStatic), child.name);
                if (Vector3.Distance(instance.position, playerStart) <= 40f) continue;
                distant++;
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), instance.name);
            }
            Assert.That(distant, Is.GreaterThan(20));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SavedSkyboxUsesDayStormOrDawnVariantAndVegetationUsesPrivateMaterialCopies(int index)
        {
            var root = Open(index);
            var skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Idyllic Fantasy Nature/Materials/Skybox/Skybox.mat");
            Assert.That(skybox, Is.Not.Null);
            if (index == 0) Assert.That(RenderSettings.skybox, Is.SameAs(skybox));
            else if (index == 1 || index == 2)
            {
                var storm = RenderSettings.skybox;
                Assert.That(storm, Is.Not.Null);
                Assert.That(storm, Is.Not.SameAs(skybox));
                Assert.That(AssetDatabase.GetAssetPath(storm), Is.EqualTo(
                    SceneBuilder.GeneratedFolder + "/Idyllic/S1 Idyllic Storm Skybox.mat"));
                Assert.That(storm.shader, Is.SameAs(skybox.shader));
                Assert.That(storm.GetTexture("_Tex"), Is.Not.Null);
                Assert.That(storm.GetTexture("_Tex"), Is.SameAs(skybox.GetTexture("_Tex")), "Keep the package cloud shapes");
                Assert.That(storm.GetFloat("_Rotation"), Is.EqualTo(skybox.GetFloat("_Rotation")));
                Assert.That(storm.GetFloat("_Exposure"), Is.EqualTo(0.38f).Within(0.0001f));
                Assert.That(storm.GetFloat("_Exposure"), Is.LessThan(skybox.GetFloat("_Exposure")));
                // Serialized colours round-trip with float error; compare within a small tolerance.
                Assert.That(Vector4.Distance(storm.GetColor("_Tint"), new Color(0.25f, 0.29f, 0.35f, 1f)), Is.LessThan(0.002f));
            }
            else
            {
                var dawn = RenderSettings.skybox;
                Assert.That(dawn, Is.Not.Null);
                Assert.That(dawn, Is.Not.SameAs(skybox));
                Assert.That(AssetDatabase.GetAssetPath(dawn), Is.EqualTo(
                    SceneBuilder.GeneratedFolder + "/Idyllic/S3 Idyllic Dawn Skybox.mat"));
                Assert.That(dawn.shader, Is.SameAs(skybox.shader));
                Assert.That(dawn.GetTexture("_Tex"), Is.Not.Null);
                Assert.That(dawn.GetTexture("_Tex"), Is.SameAs(skybox.GetTexture("_Tex")));
                Assert.That(dawn.GetFloat("_Rotation"), Is.EqualTo(skybox.GetFloat("_Rotation")));
                Assert.That(dawn.GetFloat("_Exposure"), Is.EqualTo(0.75f).Within(0.0001f));
                Assert.That(Vector4.Distance(dawn.GetColor("_Tint"), new Color(0.85f, 0.61f, 0.64f, 1f)), Is.LessThan(0.002f));
            }
            var globals = All<IdyllicVegetation>().Single();
            Assert.That(globals.bendOrigin, Is.SameAs(All<XROrigin>().Single().Camera.transform));
            Assert.That(globals.materials, Is.Not.Empty);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.That(material, Is.Not.Null);
                    Assert.That(AssetDatabase.GetAssetPath(material),
                        Does.StartWith(SceneBuilder.GeneratedFolder + "/Idyllic/S" + index + "/"));
                    Assert.That(globals.materials, Does.Contain(material));
                    if (!material.HasProperty("_Wind_Strength")) continue;
                    Assert.That(material.GetFloat("_Wind_Strength"), Is.EqualTo(0.25f).Within(0.0001f));
                    Assert.That(material.GetFloat("_Wind_Speed"), Is.EqualTo(0.14f).Within(0.0001f));
                    Assert.That(material.GetFloat("_Wave_Scale"), Is.EqualTo(0.5f).Within(0.0001f));
                }
            if (index == 0)
            {
                Assert.That(RenderSettings.sun.intensity, Is.InRange(1.1f, 1.3f));
                Assert.That(All<WeatherController>().Single().calmLightIntensity, Is.EqualTo(RenderSettings.sun.intensity));
                Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Trilight));
            }
            else if (index == 1 || index == 2)
            {
                var weather = All<WeatherController>().Single();
                Assert.That(weather.stormOnStart, Is.True);
                Assert.That(weather.stormLightIntensity, Is.EqualTo(0.25f));
                Assert.That(RenderSettings.fog, Is.True);
                Assert.That(RenderSettings.fogDensity, Is.EqualTo(index == 1 ? 0.0075f : 0.0045f).Within(0.00001f));
                Assert.That(Vector4.Distance(RenderSettings.fogColor, new Color(0.10f, 0.15f, 0.24f)), Is.LessThan(0.002f));
            }
            else
            {
                Assert.That(All<WeatherController>().Single().stormOnStart, Is.False);
                Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Trilight));
                Assert.That(Vector4.Distance(RenderSettings.ambientSkyColor, new Color(0.68f, 0.61f, 0.72f)), Is.LessThan(0.002f));
                Assert.That(Vector4.Distance(RenderSettings.ambientEquatorColor, new Color(0.85f, 0.70f, 0.59f)), Is.LessThan(0.002f));
                Assert.That(Vector4.Distance(RenderSettings.ambientGroundColor, new Color(0.39f, 0.37f, 0.33f)), Is.LessThan(0.002f));
                Assert.That(RenderSettings.fog, Is.True);
                Assert.That(RenderSettings.fogMode, Is.EqualTo(FogMode.ExponentialSquared));
                Assert.That(RenderSettings.fogDensity, Is.EqualTo(0.0035f).Within(0.00001f));
                Assert.That(Vector4.Distance(RenderSettings.fogColor, new Color(0.88f, 0.75f, 0.69f)), Is.LessThan(0.002f));
                Assert.That(Vector4.Distance(RenderSettings.sun.color, new Color(1f, 0.7f, 0.42f)), Is.LessThan(0.002f));
                Assert.That(RenderSettings.sun.intensity, Is.EqualTo(1f));
                Assert.That(Mathf.DeltaAngle(RenderSettings.sun.transform.eulerAngles.x, 10f), Is.EqualTo(0f).Within(0.001f));
            }
        }

        [Test]
        public void ShoreDecorationsClearEveryItemSocketKnotStakeAndBoardingLine()
        {
            var root = Open(0);
            var shore = All<ShoreSceneController>().Single();
            var protectedPoints = All<ShoreItem>().Select(i => i.transform.position)
                .Concat(All<ShoreSocket>().Select(s => s.transform.position))
                .Concat(All<ShoreKnot>().Select(k => k.transform.position))
                .Append(shore.knot.AttachPoint).Append(shore.stake.position).ToArray();
            foreach (var instance in Instances(root))
            {
                bool authoredTrunk = instance.name.StartsWith("S0_Trunk_", StringComparison.Ordinal);
                foreach (var point in protectedPoints)
                    Assert.That(DistanceXZ(instance.position, point), Is.GreaterThanOrEqualTo(authoredTrunk ? 1.25f : 1.5f), instance.name + " near " + point);
                Vector3 delta = shore.boat.position - shore.origin.position;
                delta.y = 0;
                Vector3 relative = instance.position - shore.origin.position;
                relative.y = 0;
                float t = Mathf.Clamp01(Vector3.Dot(relative, delta) / delta.sqrMagnitude);
                Assert.That((relative - delta * t).magnitude, Is.GreaterThanOrEqualTo(1.5f), instance.name + " blocks boarding view");
                bool anchor = instance.name.StartsWith("S0_Trunk_", StringComparison.Ordinal)
                    || instance.name == "Oar 1 Companion Tree";
                if (!anchor) Assert.That(shore.walkArea.TryGround(instance.position, out _), Is.False, instance.name + " is on walkable sand");
            }
            var companion = root.Find("Oar 1 Companion Tree");
            Assert.That(companion, Is.Not.Null);
            Assert.That(DistanceXZ(companion.position, shore.firstOar.transform.position), Is.InRange(1.5f, 4f));
        }

        private static (Vector3[] vertices, Color[] colors, int[] triangles) ReadMesh(Mesh mesh)
        {
            using var read = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var data = read[0];
            using var vertices = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            using var colors = new NativeArray<Color>(data.vertexCount, Allocator.Temp);
            data.GetVertices(vertices); data.GetColors(colors);
            var triangles = new System.Collections.Generic.List<int>();
            for (int sub = 0; sub < data.subMeshCount; sub++)
            {
                using var indices = new NativeArray<int>(data.GetSubMesh(sub).indexCount, Allocator.Temp);
                data.GetIndices(indices, sub);
                triangles.AddRange(indices.ToArray());
            }
            return (vertices.ToArray(), colors.ToArray(), triangles.ToArray());
        }

        private static bool SandColor(Color color) => new[] { "D9B27A", "E3BC83", "CCA36B", "DDB67B", "CBA36F" }.Any(hex =>
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var sand);
            bool Near(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)) < 0.025f;
            return Near(color, sand) || Near(color, sand.linear);
        });

        [Test]
        public void DerivedLakeshoreRemovesBakedTreesAndPreservesEverySandTriangle()
        {
            Open(0);
            var lakeshore = GameObject.Find("Lakeshore");
            var filter = lakeshore.GetComponentInChildren<MeshFilter>();
            Assert.That(AssetDatabase.GetAssetPath(filter.sharedMesh), Is.EqualTo(
                SceneBuilder.GeneratedFolder + "/Idyllic/S0 Lakeshore Without Baked Trees.asset"));
            Assert.That(lakeshore.GetComponentsInChildren<MeshRenderer>(), Has.Length.EqualTo(1));
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.ArtFolder + "/Models/Lakeshore.fbx")
                .GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(filter.sharedMesh, Is.Not.SameAs(source));
            var original = ReadMesh(source);
            var derived = ReadMesh(filter.sharedMesh);
            Assert.That(derived.triangles.Length, Is.LessThan(original.triangles.Length));
            Assert.That(derived.triangles.Distinct().Count(), Is.EqualTo(derived.vertices.Length), "Remove unused canopy vertices too");
            var originalSand = SandFaces(original);
            Assert.That(originalSand.Length, Is.GreaterThan(100));
            Assert.That(SandFaces(derived), Is.EquivalentTo(originalSand), "Preserve original sand geometry, winding and colour");

            foreach (var anchor in lakeshore.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("S0_Trunk_")))
            {
                float anchorSand = SandHeight(anchor.position);
                Assert.That(float.IsNegativeInfinity(anchorSand), Is.False, anchor.name + " needs original sand support");
                var tree = GameObject.Find("Idyllic Background").transform.Find(anchor.name + " - Idyllic Tree");
                Assert.That(tree.GetComponentsInChildren<Renderer>(true).Min(r => r.bounds.min.y),
                    Is.EqualTo(anchorSand).Within(0.005f), anchor.name + " replacement sits on sand, not the old trunk base");
                foreach (var local in derived.vertices)
                {
                    Vector3 vertex = filter.transform.TransformPoint(local);
                    if (DistanceXZ(vertex, anchor.position) > 1.2f) continue;
                    float sandHeight = SandHeight(vertex);
                    Assert.That(float.IsNegativeInfinity(sandHeight), Is.False, anchor.name + " reference sand under " + vertex);
                    Assert.That(vertex.y - sandHeight, Is.LessThanOrEqualTo(0.3f), anchor.name + " retains baked tree vertex " + vertex);
                }
                // Some original sand triangles span the entire 1.2 m footprint with no
                // vertex inside it. The exact sand-face comparison above still protects them.
                Assert.That(original.vertices.Any(v => DistanceXZ(filter.transform.TransformPoint(v), anchor.position) < 1.2f),
                    Is.True, anchor.name + " originally had tree geometry in the checked footprint");
            }

            float SandHeight(Vector3 point)
            {
                float height = float.NegativeInfinity;
                foreach (var face in originalSand)
                {
                    var a = filter.transform.TransformPoint(face.a);
                    var b = filter.transform.TransformPoint(face.b);
                    var c = filter.transform.TransformPoint(face.c);
                    float det = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(det) < 0.0000001f) continue;
                    float u = ((b.z - c.z) * (point.x - c.x) + (c.x - b.x) * (point.z - c.z)) / det;
                    float v = ((c.z - a.z) * (point.x - c.x) + (a.x - c.x) * (point.z - c.z)) / det;
                    float w = 1 - u - v;
                    if (Mathf.Min(u, v, w) >= -0.001f)
                        height = Mathf.Max(height, u * a.y + v * b.y + w * c.y);
                }
                return height;
            }

            (Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)[] SandFaces(
                (Vector3[] vertices, Color[] colors, int[] triangles) mesh) =>
                Enumerable.Range(0, mesh.triangles.Length / 3).Select(i =>
                {
                    int a = mesh.triangles[i * 3], b = mesh.triangles[i * 3 + 1], c = mesh.triangles[i * 3 + 2];
                    return (a: mesh.vertices[a], b: mesh.vertices[b], c: mesh.vertices[c], ca: mesh.colors[a], cb: mesh.colors[b], cc: mesh.colors[c]);
                }).Where(face => SandColor(face.ca) && SandColor(face.cb) && SandColor(face.cc)).ToArray();
        }

        [Test]
        public void ShoreGroundUsesIdyllicTriplanarTexturesAndBuildIncludesItsShader()
        {
            Open(0);
            var ground = new[] { "Lakeshore", "S0 Mainland Land", "S0 Mainland Dressing", "Hills" }
                .SelectMany(name => GameObject.Find(name).GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            var materials = ground.SelectMany(r => r.sharedMaterials).Distinct().ToArray();
            var material = materials[0];
            Assert.That(material.shader.name, Is.EqualTo("EyesOnTheLight/IdyllicGroundTriplanar"));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False,
                string.Join("\n", ShaderUtil.GetShaderMessages(material.shader).Select(m => m.message)));
            Assert.That(materials, Has.Length.EqualTo(4), "Separate terrain, beach, dirt path and rocks");
            foreach (var surface in materials)
            {
                Assert.That(surface.shader, Is.SameAs(material.shader));
                Assert.That(AssetDatabase.GetAssetPath(surface), Does.StartWith(SceneBuilder.GeneratedFolder + "/Idyllic/"));
                Assert.That(surface.GetColor("_Tint"), Is.EqualTo(Color.white));
                Assert.That(1f / surface.GetFloat("_TextureScale"), Is.InRange(4f, 6f));
                Assert.That(1f / surface.GetFloat("_BlendNoiseScale"), Is.InRange(20f, 40f));
                Assert.That(surface.GetFloat("_VertexTintStrength"), Is.InRange(0f, 0.05f));
                foreach (string layer in new[] { "Sand", "Grass", "Forest", "Dirt", "Rock" })
                    foreach (string map in new[] { "Albedo", "Normal" })
                    {
                        var texture = surface.GetTexture("_" + layer + map);
                        Assert.That(texture, Is.Not.Null, layer + map);
                        Assert.That(AssetDatabase.GetAssetPath(texture), Does.StartWith("Assets/Idyllic Fantasy Nature/Textures/Ground/" + layer + "/"));
                    }
            }
            foreach (var pair in new[] { ("Lakeshore", 1f), ("S0 Mainland Land", 0f), ("Hills", 0f) })
            {
                var surface = GameObject.Find(pair.Item1).GetComponentInChildren<MeshRenderer>().sharedMaterial;
                Assert.That(surface.GetFloat("_SurfaceMode"), Is.EqualTo(pair.Item2), pair.Item1);
                Assert.That(surface.GetFloat("_FlatShadingStrength"), Is.EqualTo(0.25f), pair.Item1);
            }
            var dressing = GameObject.Find("S0 Mainland Dressing").GetComponent<MeshRenderer>().sharedMaterials;
            Assert.That(dressing.Select(m => m.GetFloat("_SurfaceMode")), Is.EqualTo(new[] { 3f, 2f }));
            // Material.FindPass resolves against the fallback under -nographics; read the authored passes instead.
            var subshader = ShaderUtil.GetShaderData(material.shader).GetSerializedSubshader(0);
            var passNames = Enumerable.Range(0, subshader.PassCount).Select(i => subshader.GetPass(i).Name).ToArray();
            foreach (string pass in new[] { "ForwardLit", "ShadowCaster", "DepthOnly", "DepthNormals" })
                Assert.That(passNames, Has.Some.EqualTo(pass).IgnoreCase, pass);
            var settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            var included = settings.FindProperty("m_AlwaysIncludedShaders");
            Assert.That(Enumerable.Range(0, included.arraySize).Any(i => included.GetArrayElementAtIndex(i).objectReferenceValue == material.shader), Is.True);
        }

        [Test]
        public void GroundRenderNormalsJoinSplitVerticesAndHillsKeepOriginalGeometry()
        {
            Open(0);
            foreach (string name in new[] { "Lakeshore", "S0 Mainland Land", "Hills" })
            {
                var mesh = GameObject.Find(name).GetComponentInChildren<MeshFilter>().sharedMesh;
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                Assert.That(normals, Has.Length.EqualTo(vertices.Length));
                var shared = Enumerable.Range(0, vertices.Length)
                    .GroupBy(i => Vector3Int.RoundToInt(vertices[i] * 10000f)).Where(g => g.Count() > 1).ToArray();
                Assert.That(shared, Is.Not.Empty, name + " has split render vertices");
                foreach (var group in shared)
                    foreach (int i in group)
                        Assert.That(Vector3.Dot(normals[i], normals[group.First()]), Is.GreaterThan(0.9999f), name);
            }
            var hills = GameObject.Find("Hills").GetComponentInChildren<MeshFilter>().sharedMesh;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.ArtFolder + "/Models/Hills.fbx")
                .GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(AssetDatabase.GetAssetPath(hills), Does.StartWith(SceneBuilder.GeneratedFolder + "/Idyllic/"));
            var original = ReadMesh(source);
            var derived = ReadMesh(hills);
            Assert.That(derived.vertices, Is.EqualTo(original.vertices));
            Assert.That(derived.triangles, Is.EqualTo(original.triangles));
            Assert.That(derived.colors, Is.EqualTo(original.colors));
        }

        [Test]
        public void LakeSceneryClearsTravelAndFinalRevealAndPassesBothSidesEveryStation()
        {
            var root = Open(1);
            Vector3 boat = GameObject.Find("Boat Root").transform.position;
            Vector3 end = boat + Vector3.forward * BoatSpeedModel.DefaultRouteLength;
            var lakeRenderers = GameObject.Find("Water (Water_Storm_Boat)").GetComponentsInChildren<Renderer>();
            var lake = lakeRenderers[0].bounds;
            foreach (var renderer in lakeRenderers.Skip(1)) lake.Encapsulate(renderer.bounds);
            int cliffs = 0, trees = 0, lilies = 0, reeds = 0, rocks = 0;
            var stations = new System.Collections.Generic.List<Vector3>();
            foreach (var instance in Instances(root))
            {
                string source = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(instance.gameObject));
                Assert.That(source, Does.Not.Contain("FloatingLeafs_"), "Particle bounds can grow into the reveal");
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                bool travel = bounds.max.z >= boat.z && bounds.min.z <= end.z + BoatSpeedModel.MaximumCoastDistance
                    && bounds.max.x > boat.x - 8f && bounds.min.x < boat.x + 8f;
                Assert.That(travel, Is.False, instance.name + " enters the travel corridor");
                bool reveal = bounds.max.z >= end.z && bounds.min.z <= end.z + 140f + BoatSpeedModel.MaximumCoastDistance
                    && bounds.max.x >= end.x - 140f && bounds.min.x <= end.x + 140f;
                Assert.That(reveal, Is.False, instance.name + " enters the final reveal corridor");
                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(lake.min.x));
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(lake.max.x));
                Assert.That(bounds.min.z, Is.GreaterThanOrEqualTo(lake.min.z));
                Assert.That(bounds.max.z, Is.LessThanOrEqualTo(lake.max.z));
                if (source.Contains("Cliff_")) cliffs++;
                else if (source.Contains("Fir_") || source.Contains("Tree_")) trees++;
                else
                {
                    Assert.That(bounds.min.z, Is.GreaterThanOrEqualTo(boat.z));
                    Assert.That(bounds.max.z, Is.LessThan(end.z));
                    Assert.That(bounds.min.x >= boat.x + 8f && bounds.max.x <= boat.x + 35f
                        || bounds.max.x <= boat.x - 8f && bounds.min.x >= boat.x - 35f, Is.True, instance.name);
                    if (source.Contains("LilyPads_") || source.Contains("Waterlily_")) { lilies++; stations.Add(instance.position); }
                    else if (source.Contains("Reeds_") || source.Contains("Cattail_")) { reeds++; stations.Add(instance.position); }
                    else { Assert.That(source.Contains("Rock_Small_") || source.Contains("Stones_"), Is.True, source); rocks++; }
                }
            }
            Assert.That(cliffs, Is.EqualTo(33)); Assert.That(trees, Is.EqualTo(99));
            Assert.That(lilies, Is.EqualTo(24)); Assert.That(reeds, Is.EqualTo(14)); Assert.That(rocks, Is.EqualTo(8));
            foreach (int side in new[] { -1, 1 })
            {
                var passing = stations.Where(p => (p.x - boat.x) * side > 0f).OrderBy(p => p.z).ToArray();
                Assert.That(passing.Length, Is.EqualTo(19));
                Assert.That(passing[0].z - boat.z, Is.LessThan(6f));
                Assert.That(end.z - passing.Last().z, Is.LessThan(6f));
                for (int i = 1; i < passing.Length; i++) Assert.That(passing[i].z - passing[i - 1].z, Is.InRange(6f, 12f));
            }
        }

        [Test]
        public void GroundSamplerRejectsMissingGroundInsteadOfInventingAHeight()
        {
            var method = typeof(SceneBuilder).GetMethod("TryIdyllicGround", BindingFlags.Static | BindingFlags.NonPublic);
            var surface = new GameObject("Idyllic test ground");
            try
            {
                var collider = surface.AddComponent<MeshCollider>();
                var mesh = new Mesh
                {
                    vertices = new[] { new Vector3(-2, 3, -2), new Vector3(-2, 3, 2), new Vector3(2, 3, -2) },
                    triangles = new[] { 0, 1, 2 }
                };
                collider.sharedMesh = mesh;
                Physics.SyncTransforms();
                try
                {
                    object[] hit = { new[] { collider }, new Vector3(-1, 0, -1), 150f, Vector3.zero };
                    Assert.That((bool)method.Invoke(null, hit), Is.True);
                    Assert.That(((Vector3)hit[3]).y, Is.EqualTo(3f).Within(0.001f));
                    object[] miss = { new[] { collider }, new Vector3(20, 0, 20), 150f, Vector3.zero };
                    Assert.That((bool)method.Invoke(null, miss), Is.False);
                    object[] belowSurface = { new[] { collider }, new Vector3(-1, 0, -1), 2.9f, Vector3.zero };
                    Assert.That((bool)method.Invoke(null, belowSurface), Is.False, "A ray starting below the sand cannot snap a trunk");
                }
                finally { Object.DestroyImmediate(mesh); }
            }
            finally { Object.DestroyImmediate(surface); }
        }

        [Test]
        public void RebuildKeepsAllBackgroundPlacementsAndPrefabSourcesIdentical()
        {
            Open(0);
            var lakeshore = GameObject.Find("Lakeshore").GetComponentInChildren<MeshFilter>().sharedMesh;
            string groundGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(lakeshore));
            var meshBefore = ReadMesh(lakeshore);
            var before = Enumerable.Range(0, 4).Select(index =>
            {
                var instances = Instances(Open(index));
                return new
                {
                    names = instances.Select(t => t.name).ToArray(),
                    transforms = instances.Select(t => t.localToWorldMatrix).ToArray(),
                    sources = instances.Select(t => AssetDatabase.GetAssetPath(
                        PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject))).ToArray()
                };
            }).ToArray();
            SceneBuilder.Build();
            Open(0);
            var rebuiltMesh = GameObject.Find("Lakeshore").GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(rebuiltMesh)), Is.EqualTo(groundGuid));
            var meshAfter = ReadMesh(rebuiltMesh);
            Assert.That(meshAfter.vertices, Is.EqualTo(meshBefore.vertices));
            Assert.That(meshAfter.colors, Is.EqualTo(meshBefore.colors));
            Assert.That(meshAfter.triangles, Is.EqualTo(meshBefore.triangles));
            for (int index = 0; index < 4; index++)
            {
                var instances = Instances(Open(index));
                Assert.That(instances.Select(t => t.name), Is.EqualTo(before[index].names));
                Assert.That(instances.Select(t => t.localToWorldMatrix), Is.EqualTo(before[index].transforms));
                Assert.That(instances.Select(t => AssetDatabase.GetAssetPath(
                    PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject))), Is.EqualTo(before[index].sources));
            }
        }

        [Test]
        public void MissingPrefabReportsTheExactPackagePath()
        {
            var method = typeof(SceneBuilder).GetMethod("IdyllicPrefab", BindingFlags.Static | BindingFlags.NonPublic);
            var exception = Assert.Throws<TargetInvocationException>(() => method.Invoke(null, new object[] { "Missing_Task02_Prefab" }));
            Assert.That(exception.InnerException, Is.InstanceOf<InvalidOperationException>());
            Assert.That(exception.InnerException.Message,
                Does.Contain("Assets/Idyllic Fantasy Nature/Prefabs/Missing_Task02_Prefab.prefab"));
        }

        private static Bounds RendererBounds(Transform instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static string PrefabName(Transform instance) => PrefabUtility.GetCorrespondingObjectFromSource(instance.gameObject).name;
        private static bool WaterPlant(string name) => name.StartsWith("LilyPads_", StringComparison.Ordinal)
            || name.StartsWith("Waterlily_", StringComparison.Ordinal) || name.StartsWith("Reeds_", StringComparison.Ordinal)
            || name.StartsWith("Cattail_", StringComparison.Ordinal);

        [Test]
        public void WalkingShorelineAndWaterPlantsClearTheEntireRouteAndBeacon()
        {
            var instances = Instances(Open(2));
            int cliffs = 0, trees = 0, lilies = 0, reeds = 0;
            foreach (var instance in instances)
            {
                string name = PrefabName(instance);
                var bounds = RendererBounds(instance);
                Assert.That(name, Does.Not.Contain("FloatingLeafs"));
                bool intersects = bounds.max.x >= -60f && bounds.min.x <= 60f
                    && bounds.max.z >= -20f && bounds.min.z <= 260f;
                Assert.That(intersects, Is.False, name + " enters the full walking/beacon corridor");
                if (WaterPlant(name))
                {
                    Assert.That(Mathf.Abs(instance.position.x), Is.GreaterThanOrEqualTo(14f), name);
                    Assert.That(bounds.min.x >= 14f || bounds.max.x <= -14f, Is.True, name + " enters dodge area");
                    Assert.That(bounds.min.z, Is.GreaterThanOrEqualTo(-15f));
                    Assert.That(bounds.max.z, Is.LessThanOrEqualTo(120f));
                    if (name.StartsWith("Reeds_", StringComparison.Ordinal) || name.StartsWith("Cattail_", StringComparison.Ordinal)) reeds++;
                    else lilies++;
                }
                else
                {
                    Assert.That(DistanceXZ(instance.position, Vector3.zero), Is.InRange(160f, 400f), name);
                    if (name.StartsWith("Cliff_", StringComparison.Ordinal)) cliffs++;
                    else { Assert.That(name.StartsWith("Fir_", StringComparison.Ordinal) || name.StartsWith("BroadleafTree_", StringComparison.Ordinal), Is.True, name); trees++; }
                }
            }
            Assert.That(cliffs, Is.GreaterThan(20));
            Assert.That(trees, Is.GreaterThan(40));
            Assert.That(lilies, Is.EqualTo(24));
            Assert.That(reeds, Is.EqualTo(12));
        }

        [Test]
        public void EndingShorelineAndLiliesKeepForwardRegionAndWitnessBoatClear()
        {
            var instances = Instances(Open(3));
            var head = All<XROrigin>().Single().Camera.transform.position;
            var boat = GameObject.Find("Boat_Calm").transform.position;
            var names = instances.Select(PrefabName).ToArray();
            Assert.That(names.Count(n => n.StartsWith("Cliff_", StringComparison.Ordinal)), Is.GreaterThan(20));
            Assert.That(names.Any(n => n.StartsWith("BlossomTree_", StringComparison.Ordinal)), Is.True);
            Assert.That(names.Any(n => n.StartsWith("WillowTree_", StringComparison.Ordinal)), Is.True);
            Assert.That(names.Any(n => n.StartsWith("BroadleafTree_", StringComparison.Ordinal)), Is.True);
            Assert.That(names.Count(n => n.StartsWith("FlowerMeadow_", StringComparison.Ordinal)), Is.GreaterThan(20));
            int lilies = 0;
            foreach (var instance in instances)
            {
                string name = PrefabName(instance);
                var bounds = RendererBounds(instance);
                if (bounds.max.z >= head.z - 5f)
                {
                    float dx = Mathf.Max(bounds.min.x - head.x, 0f, head.x - bounds.max.x);
                    float dz = Mathf.Max(bounds.min.z - head.z, 0f, head.z - bounds.max.z);
                    Assert.That(dx * dx + dz * dz, Is.GreaterThan(40f * 40f), name + " enters the forward clear region");
                }
                Vector3 closestBoat = bounds.ClosestPoint(new Vector3(boat.x, bounds.center.y, boat.z));
                Assert.That(DistanceXZ(closestBoat, boat), Is.GreaterThanOrEqualTo(6f), name + " near witness boat");
                if (WaterPlant(name))
                {
                    Assert.That(name.StartsWith("LilyPads_", StringComparison.Ordinal) || name.StartsWith("Waterlily_", StringComparison.Ordinal), Is.True, name);
                    Assert.That(DistanceXZ(instance.position, head), Is.InRange(10f, 30f));
                    lilies++;
                }
                else Assert.That(DistanceXZ(instance.position, head), Is.InRange(120f, 250f), name);
            }
            Assert.That(lilies, Is.EqualTo(24));
        }

        [Test]
        public void EndingJesusBoatResultPanelAndSubtitleSightSegmentsHitNoIdyllicBounds()
        {
            var root = Open(3);
            Vector3 head = All<XROrigin>().Single().Camera.transform.position;
            var panel = All<ResultPanel>().Single();
            var subjects = new[] { GameObject.Find("Jesus Light Target"), GameObject.Find("Boat_Calm"),
                panel.PanelCanvas.gameObject, All<Subtitle>().Single().gameObject };
            foreach (var subject in subjects)
            {
                var points = new System.Collections.Generic.List<Vector3> { subject.transform.position };
                foreach (var renderer in subject.GetComponentsInChildren<Renderer>(true))
                {
                    var bounds = renderer.bounds;
                    points.Add(bounds.center);
                    foreach (int x in new[] { -1, 1 })
                        foreach (int y in new[] { -1, 1 })
                            foreach (int z in new[] { -1, 1 })
                                points.Add(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
                }
                foreach (var canvas in subject.GetComponentsInChildren<Canvas>(true))
                {
                    var corners = new Vector3[4];
                    ((RectTransform)canvas.transform).GetWorldCorners(corners);
                    points.AddRange(corners);
                }
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    foreach (Vector3 point in points)
                    {
                        Vector3 delta = point - head;
                        bool hit = renderer.bounds.Contains(head) || (delta.sqrMagnitude > 0.000001f
                            && renderer.bounds.IntersectRay(new Ray(head, delta.normalized), out float distance)
                            && distance <= delta.magnitude);
                        Assert.That(hit, Is.False, renderer.name + " occludes " + subject.name);
                    }
            }
        }
    }
}
