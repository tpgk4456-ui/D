using System;
using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Scenery;
using EyesOnTheLight.Shore;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private const string IdyllicFolder = "Assets/Idyllic Fantasy Nature/";
        private const int IdyllicInstanceLimit = 350;
        private const float IdyllicInteractionClearance = 1.5f;
        private const float IdyllicTrunkClearance = 1.25f;

        // These are the original joined FBX's foliage and bark colours. A colour gate
        // preserves every sand/stone face, including sand above a tree's base on a slope.
        private static readonly Color[] BakedShoreTreeColors =
            { MainlandColor("618153"), MainlandColor("866144"), MainlandColor("88A866") };

        private static Transform[] ShoreTrunkAnchors(GameObject shoreModel)
        {
            var anchors = shoreModel.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("S0_Trunk_", StringComparison.Ordinal))
                .OrderBy(t => t.name, StringComparer.Ordinal).ToArray();
            if (anchors.Length != 8) throw new InvalidOperationException("Lakeshore requires its eight S0 trunk anchors.");
            return anchors;
        }

        private static void RemoveBakedShoreTrees(GameObject shoreModel)
        {
            var anchors = ShoreTrunkAnchors(shoreModel);
            var filter = shoreModel.GetComponentsInChildren<MeshFilter>(true).Single();
            using var read = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
            var data = read[0];
            using var points = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            using var normals = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            using var colors = new NativeArray<Color>(data.vertexCount, Allocator.Temp);
            data.GetVertices(points); data.GetNormals(normals); data.GetColors(colors);
            var verticesOut = new List<Vector3>();
            var normalsOut = new List<Vector3>();
            var colorsOut = new List<Color>();
            var indicesOut = new List<int>();
            var remap = new Dictionary<int, int>();
            var removed = new int[anchors.Length];
            for (int sub = 0; sub < data.subMeshCount; sub++)
            {
                using var indices = new NativeArray<int>(data.GetSubMesh(sub).indexCount, Allocator.Temp);
                data.GetIndices(indices, sub);
                for (int t = 0; t < indices.Length; t += 3)
                {
                    int a = indices[t], b = indices[t + 1], c = indices[t + 2];
                    bool treeColor = SandColor(colors[a], BakedShoreTreeColors)
                        && SandColor(colors[b], BakedShoreTreeColors) && SandColor(colors[c], BakedShoreTreeColors);
                    int tree = treeColor ? Array.FindIndex(anchors, anchor =>
                        XZDistance(filter.transform.TransformPoint(points[a]), anchor.position) <= 1.6f
                        && XZDistance(filter.transform.TransformPoint(points[b]), anchor.position) <= 1.6f
                        && XZDistance(filter.transform.TransformPoint(points[c]), anchor.position) <= 1.6f) : -1;
                    if (tree >= 0) { removed[tree]++; continue; }
                    indicesOut.Add(Vertex(a)); indicesOut.Add(Vertex(b)); indicesOut.Add(Vertex(c));
                }
            }
            if (removed.Any(count => count == 0))
                throw new InvalidOperationException("Could not identify all eight baked Lakeshore trees without removing sand.");
            EnsureFolder(GeneratedFolder + "/Idyllic");
            string path = GeneratedFolder + "/Idyllic/S0 Lakeshore Without Baked Trees.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear();
            mesh.name = "S0 Lakeshore Without Baked Trees";
            mesh.indexFormat = verticesOut.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verticesOut); mesh.SetNormals(normalsOut); mesh.SetColors(colorsOut);
            mesh.SetTriangles(indicesOut, 0); mesh.RecalculateBounds();
            SmoothIdyllicGroundNormals(mesh);
            EditorUtility.SetDirty(mesh);
            filter.sharedMesh = mesh; // Never change the FBX, gameplay sand mesh or its collider.

            int Vertex(int original)
            {
                if (remap.TryGetValue(original, out int index)) return index;
                index = verticesOut.Count;
                remap.Add(original, index);
                verticesOut.Add(points[original]); normalsOut.Add(normals[original]); colorsOut.Add(colors[original]);
                return index;
            }
        }

        // Change only render normals, never vertex/index/colour data or collision meshes.
        // Angle weighting avoids large horizon triangles overpowering the near-shore grid.
        private static void SmoothIdyllicGroundNormals(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var sums = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 point) => Vector3Int.RoundToInt(point * 10000f);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                Vector3 cross = Vector3.Cross(b - a, c - a);
                if (cross.sqrMagnitude < 1e-16f) continue;
                Vector3 normal = cross.normalized;
                Accumulate(a, b, c, normal);
                Accumulate(b, c, a, normal);
                Accumulate(c, a, b, normal);
            }
            mesh.normals = vertices.Select(p => sums.TryGetValue(Key(p), out var sum) && sum.sqrMagnitude > 1e-12f
                ? sum.normalized : Vector3.up).ToArray();

            void Accumulate(Vector3 p, Vector3 q, Vector3 r, Vector3 normal)
            {
                var key = Key(p);
                sums.TryGetValue(key, out var sum);
                sums[key] = sum + normal * Vector3.Angle(q - p, r - p);
            }
        }

        private static void SmoothIdyllicHills(GameObject hills)
        {
            EnsureFolder(GeneratedFolder + "/Idyllic");
            foreach (var filter in hills.GetComponentsInChildren<MeshFilter>(true))
            {
                // The imported FBX may be non-readable; acquire its unchanged positions,
                // colours and submeshes through the editor-only read API.
                using var read = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                var data = read[0];
                using var vertices = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                using var colors = new NativeArray<Color>(data.vertexCount, Allocator.Temp);
                data.GetVertices(vertices); data.GetColors(colors);
                string path = GeneratedFolder + "/Idyllic/S0 Hills " + filter.sharedMesh.name + " Smooth Ground.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
                mesh.Clear();
                mesh.name = "S0 Hills Smooth Ground";
                mesh.indexFormat = data.vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(vertices); mesh.SetColors(colors);
                mesh.subMeshCount = data.subMeshCount;
                for (int sub = 0; sub < data.subMeshCount; sub++)
                {
                    using var indices = new NativeArray<int>(data.GetSubMesh(sub).indexCount, Allocator.Temp);
                    data.GetIndices(indices, sub);
                    mesh.SetIndices(indices.ToArray(), MeshTopology.Triangles, sub);
                }
                SmoothIdyllicGroundNormals(mesh);
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                filter.sharedMesh = mesh;
            }
        }

        private static Material CreateIdyllicGroundMaterial(string name = "S0 Idyllic Ground", int surfaceMode = 0)
        {
            EnsureFolder(GeneratedFolder + "/Idyllic");
            string path = GeneratedFolder + "/Idyllic/" + name + ".mat";
            var shader = Shader.Find("EyesOnTheLight/IdyllicGroundTriplanar");
            if (shader == null) throw new InvalidOperationException("Missing IdyllicGroundTriplanar shader.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            material.SetColor("_Tint", Color.white);
            material.SetFloat("_TextureScale", 0.2f); // Five world metres per repeat; no UVs required.
            material.SetFloat("_NormalStrength", 0.6f);
            material.SetFloat("_SurfaceMode", surfaceMode); // Terrain=0, beach=1, rock=2, path dirt=3.
            material.SetFloat("_BlendNoiseScale", 0.035f);
            material.SetFloat("_FlatShadingStrength", surfaceMode == 2 ? 1f : 0.25f);
            material.SetFloat("_VertexTintStrength", 0.025f);
            foreach (string layer in new[] { "Sand", "Grass", "Forest", "Dirt", "Rock" })
            {
                SetTexture("_" + layer + "Albedo", layer + "/" + layer + (layer == "Dirt" ? "_01" : "") + "_Albedo.png");
                SetTexture("_" + layer + "Normal", layer + "/" + layer + "_Normal.png");
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;

            void SetTexture(string property, string relative)
            {
                string texturePath = IdyllicFolder + "Textures/Ground/" + relative;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (texture == null) throw new InvalidOperationException("Missing Idyllic ground texture: " + texturePath);
                material.SetTexture(property, texture);
            }
        }

        private static GameObject IdyllicPrefab(string name)
        {
            string path = IdyllicFolder + "Prefabs/" + name + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException("Missing Idyllic background prefab: " + path);
            return prefab;
        }

        private static Material IdyllicSkybox()
        {
            string path = IdyllicFolder + "Materials/Skybox/Skybox.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) throw new InvalidOperationException("Missing Idyllic skybox: " + path);
            return material;
        }

        private static Material IdyllicStormSkybox()
        {
            var source = IdyllicSkybox();
            // The package uses Unity's Skybox/Cubemap shader (_Tex, _Tint, _Exposure).
            // Preserve its cloud cubemap and rotation, tint it a muted blue-grey, then
            // lower exposure to match S1's (.10, .15, .24) storm fog.
            if (!source.HasProperty("_Tex") || !source.HasProperty("_Tint") || !source.HasProperty("_Exposure"))
                throw new InvalidOperationException("Idyllic skybox requires cubemap, tint and exposure properties.");
            EnsureFolder(GeneratedFolder + "/Idyllic");
            const string path = GeneratedFolder + "/Idyllic/S1 Idyllic Storm Skybox.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(source); AssetDatabase.CreateAsset(material, path); }
            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
            material.name = "S1 Idyllic Storm Skybox";
            material.SetColor("_Tint", new Color(0.25f, 0.29f, 0.35f, 1f));
            material.SetFloat("_Exposure", 0.38f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ConfigureIdyllicDaylight(Light sun)
        {
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.2f;
            // Keep the original sun orientation and title/menu composition.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.57f, 0.70f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.57f, 0.62f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.29f, 0.32f, 0.23f);
            RenderSettings.fogColor = new Color(0.77f, 0.85f, 0.78f);
            RenderSettings.fog = true;
            RenderSettings.fogDensity = 0.0035f;
        }

        private static Material IdyllicDawnSkybox()
        {
            var source = IdyllicSkybox();
            EnsureFolder(GeneratedFolder + "/Idyllic");
            const string path = GeneratedFolder + "/Idyllic/S3 Idyllic Dawn Skybox.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(source); AssetDatabase.CreateAsset(material, path); }
            material.shader = source.shader;
            material.CopyPropertiesFromMaterial(source);
            material.name = "S3 Idyllic Dawn Skybox";
            // Preserve the package cloud cubemap/rotation, with soft golden-pink dawn light.
            material.SetColor("_Tint", new Color(0.85f, 0.61f, 0.64f, 1f));
            material.SetFloat("_Exposure", 0.75f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ConfigureIdyllicDawn()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.61f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.85f, 0.70f, 0.59f);
            RenderSettings.ambientGroundColor = new Color(0.39f, 0.37f, 0.33f);
            RenderSettings.fogColor = new Color(0.88f, 0.75f, 0.69f);
            // Keep the existing dawn sun, fog mode/density and ending weather sequence.
        }

        // Own only the temporary sampling colliders. Never remove gameplay colliders or edit
        // package assets. Direct children of root are the counted, connected prefab instances.
        private sealed class IdyllicLayout : IDisposable
        {
            public readonly Transform root;
            public readonly Vector3 playerStart;
            public readonly System.Random random;
            public readonly List<MeshCollider> ground = new List<MeshCollider>();
            public readonly List<MeshCollider> temporary = new List<MeshCollider>();
            public readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
            public readonly string materialFolder;
            public readonly ShoreSceneController shore;
            public readonly Vector3 boatPosition;
            public readonly List<Bounds> approaches = new List<Bounds>();
            public readonly List<Vector3> lookTargets = new List<Vector3>();
            public readonly Dictionary<string, int> counts = new Dictionary<string, int>();
            // Scene-specific policies use all renderer bounds, including every LOD.
            public Func<Bounds, string, bool> boundsClear;

            public IdyllicLayout(int sceneIndex, Vector3 start, Vector3 boat, ShoreSceneController shoreScene = null)
            {
                root = new GameObject("Idyllic Background").transform;
                GameObjectUtility.SetStaticEditorFlags(root.gameObject, StaticEditorFlags.BatchingStatic);
                playerStart = start;
                boatPosition = boat;
                shore = shoreScene;
                random = new System.Random(200202 + sceneIndex);
                materialFolder = GeneratedFolder + "/Idyllic/S" + sceneIndex;
                EnsureFolder(materialFolder);
                if (shore == null) return;
                foreach (var item in SceneComponents<ShoreItem>())
                {
                    // Collider.bounds is empty for inactive Oar 2. Transform mesh bounds instead.
                    approaches.Add(WorldMeshBounds(item.gameObject));
                    approaches.Add(new Bounds(item.transform.position, Vector3.zero));
                    if (item == shore.net)
                    {
                        var movedNet = WorldMeshBounds(item.gameObject);
                        movedNet.center += new Vector3(-1.7f, 0f, -0.3f);
                        approaches.Add(movedNet);
                    }
                }
                approaches.AddRange(shore.sockets.Select(s => new Bounds(s.transform.position, Vector3.zero)));
                approaches.Add(new Bounds(shore.stake.position, Vector3.one * 0.22f));
                approaches.Add(new Bounds(shore.knot.AttachPoint, Vector3.one * 0.4f));
                approaches.Add(new Bounds(start, Vector3.one * 0.6f));
                approaches.AddRange(SceneComponents<ShoreDisciple>().Select(d => new Bounds(d.transform.position, Vector3.one * 0.6f)));
                lookTargets.AddRange(SceneComponents<ShorePathMotion>().SelectMany(m => m.path));
            }

            public void Sample(GameObject model, List<MeshCollider> destination)
            {
                int first = temporary.Count;
                AddSamplers(model, temporary);
                destination.AddRange(temporary.Skip(first));
                Physics.SyncTransforms();
            }

            public Material CopyMaterial(Material source)
            {
                if (source == null) return null;
                if (materials.TryGetValue(source, out var copy)) return copy;
                string sourcePath = AssetDatabase.GetAssetPath(source);
                if (!sourcePath.StartsWith(IdyllicFolder, StringComparison.Ordinal))
                    throw new InvalidOperationException("Unexpected Idyllic material outside the package: " + sourcePath);
                string path = materialFolder + "/" + AssetDatabase.AssetPathToGUID(sourcePath) + ".mat";
                copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (copy == null)
                {
                    copy = new Material(source);
                    AssetDatabase.CreateAsset(copy, path);
                }
                copy.shader = source.shader;
                copy.CopyPropertiesFromMaterial(source);
                copy.name = source.name + " (Idyllic Background)";
                copy.enableInstancing = true;
                materials.Add(source, copy);
                return copy;
            }

            public void Finish(Transform head)
            {
                if (root.childCount <= 40 || root.childCount > IdyllicInstanceLimit)
                    throw new InvalidOperationException("Idyllic background instance budget failed: " + root.childCount);
                // Demo.unity uses WindControl (strength .25, speed .14, variation 1, wave .5)
                // and VegetationBendControl. Their OnValidate writes package materials, and the
                // bend prefab has a stale _player field. Apply their shader contract to our own
                // material copies instead; no demo controller, camera or water is imported.
                var globals = new GameObject("Idyllic Vegetation Globals").AddComponent<IdyllicVegetation>();
                globals.bendOrigin = head;
                globals.materials = materials.Values.OrderBy(AssetDatabase.GetAssetPath).ToArray();
                globals.ApplySettings();
                foreach (var material in globals.materials) EditorUtility.SetDirty(material);
                Debug.Log("IDYLLIC_BACKGROUND " + materialFolder.Substring(materialFolder.LastIndexOf('/') + 1) + " instances=" + root.childCount
                    + " " + string.Join(", ", counts.Select(p => p.Key + "=" + p.Value)));
            }

            public void Dispose()
            {
                foreach (var collider in temporary) if (collider != null) Object.DestroyImmediate(collider);
            }
        }

        private static T[] SceneComponents<T>() where T : Component =>
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

        private static Bounds WorldMeshBounds(GameObject model)
        {
            Bounds local = LocalMeshBounds(model);
            var result = new Bounds(model.transform.TransformPoint(local.center), Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        result.Encapsulate(model.transform.TransformPoint(local.center +
                            Vector3.Scale(local.extents, new Vector3(x, y, z))));
            return result;
        }

        private static float XZDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private static float XZSegmentDistance(Vector3 point, Vector3 start, Vector3 end)
        {
            var p = new Vector2(point.x, point.z);
            var a = new Vector2(start.x, start.z);
            var delta = new Vector2(end.x - start.x, end.z - start.z);
            float t = delta.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, delta) / delta.sqrMagnitude) : 0;
            return Vector2.Distance(p, a + t * delta);
        }

        private static bool IdyllicShoreClear(IdyllicLayout layout, Vector3 position, float footprint, bool trunkAnchor)
        {
            foreach (var bounds in layout.approaches)
            {
                Vector3 nearest = bounds.ClosestPoint(new Vector3(position.x, bounds.center.y, position.z));
                if (XZDistance(position, nearest) < IdyllicInteractionClearance + footprint) return false;
            }
            // Preserve a three-metre-wide boarding/title sight lane in both directions.
            if (XZSegmentDistance(position, layout.playerStart, layout.boatPosition) < 1.5f + footprint) return false;
            // Only the explicitly retained tree anchors may be on the dry sand. All scatter
            // stays beyond its rectangular bounds, with clearance for the decoration's base.
            if (!trunkAnchor && position.x > -13.5f - footprint - 0.5f && position.x < 1.2f + footprint + 0.5f
                && position.z > -5.8f - footprint - 0.5f && position.z < 10f + footprint + 0.5f) return false;
            // Keep crowd/prayer paths and their viewing lines legible through the new belts.
            foreach (var target in layout.lookTargets)
                if (XZDistance(position, target) < 5f + footprint
                    || (!trunkAnchor && XZSegmentDistance(position, layout.playerStart, target) < 2f + footprint)) return false;
            return true;
        }

        private static bool IdyllicRevealClear(Bounds bounds, Vector3 boat)
        {
            // Conservatively reserve the whole 280 m-wide forward box through 140 m,
            // wider than the 120 -> 28 m light path. Check geometry extents, not only pivots.
            return bounds.max.z < boat.z || bounds.min.z > boat.z + 140f
                || bounds.max.x < boat.x - 140f || bounds.min.x > boat.x + 140f;
        }

        private static bool TryIdyllicGround(IList<MeshCollider> sources, Vector3 point, float ceiling, out Vector3 ground)
        {
            float height = float.NegativeInfinity;
            var ray = new Ray(new Vector3(point.x, ceiling, point.z), Vector3.down);
            foreach (var collider in sources)
                if (collider.Raycast(ray, out var hit, 400f) && hit.normal.y >= 0.35f)
                    height = Mathf.Max(height, hit.point.y);
            ground = new Vector3(point.x, height, point.z);
            return !float.IsNegativeInfinity(height);
        }

        private static GameObject PlaceIdyllic(IdyllicLayout layout, string name, Vector3 position, float yaw,
            float scale, IList<MeshCollider> ground, string group, float footprint = 0.25f,
            bool trunkAnchor = false, float groundOffset = 0f, float ceiling = 150f, bool authoredTrunk = false)
        {
            if (layout.root.childCount >= IdyllicInstanceLimit)
                throw new InvalidOperationException("Idyllic background exceeds " + IdyllicInstanceLimit + " instances.");
            // Authored gameplay trunks use their measured collider and the original approach
            // rule below. They must never pass through scatter/crowd/boarding rejection.
            if (layout.shore != null && !authoredTrunk && !IdyllicShoreClear(layout, position, footprint * scale, trunkAnchor)) return null;
            if (!TryIdyllicGround(ground, position, ceiling, out var surface)) return null;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(IdyllicPrefab(name), layout.root);
            instance.transform.SetPositionAndRotation(surface, Quaternion.Euler(0f, yaw, 0f));
            instance.transform.localScale = Vector3.one * scale;
            // These prefabs can contain bush triggers. Remove their scripts first so stripping
            // a required collider cannot leave a behaviour trying to access a destroyed one.
            foreach (var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(behaviour);
            foreach (var body in instance.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            var bounds = WorldMeshBounds(instance);
            instance.transform.position += Vector3.up * (surface.y - bounds.min.y + groundOffset);
            bounds = WorldMeshBounds(instance);
            bool clear = layout.boundsClear != null
                ? layout.boundsClear(RenderBounds(instance), group)
                : layout.shore != null || IdyllicRevealClear(bounds, layout.boatPosition);
            if (!clear)
            {
                Object.DestroyImmediate(instance);
                return null;
            }
            foreach (var child in instance.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            }
            bool distant = Vector3.Distance(instance.transform.position, layout.playerStart) > 40f;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(layout.CopyMaterial).ToArray();
                if (distant) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            layout.counts.TryGetValue(group, out int count);
            layout.counts[group] = count + 1;
            return instance;
        }

        private static float IdyllicRange(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        private static void ScatterIdyllic(IdyllicLayout layout, string[] prefabs, int count, Func<Vector3> candidate,
            float minScale, float maxScale, string group, IList<MeshCollider> ground = null,
            float footprint = 0.25f, float groundOffset = 0f)
        {
            // Retry rejected candidates, but never invent a height for unsupported ground.
            for (int placed = 0, attempt = 0; placed < count && attempt < count * 24; attempt++)
            {
                Vector3 position = candidate();
                string prefab = prefabs[layout.random.Next(prefabs.Length)];
                float yaw = IdyllicRange(layout.random, 0, 360);
                float scale = IdyllicRange(layout.random, minScale, maxScale);
                if (PlaceIdyllic(layout, prefab, position, yaw, scale, ground ?? layout.ground,
                    group, footprint, groundOffset: groundOffset) != null) placed++;
            }
        }

        private static void CreateShoreTrunks(IdyllicLayout layout, GameObject shoreModel)
        {
            var anchors = ShoreTrunkAnchors(shoreModel);
            // Only sample the actual shore, never mainland underneath it, a canopy, or water.
            var sand = new List<MeshCollider>();
            layout.Sample(shoreModel, sand);
            var approaches = OriginalTrunkApproaches(layout.shore);
            foreach (var anchor in anchors)
            {
                var tree = PlaceIdyllic(layout, "BroadleafTree_01_Green", anchor.position,
                    IdyllicRange(layout.random, 0, 360), 0.65f, sand, "shore trunks",
                    trunkAnchor: true, authoredTrunk: true);
                if (tree == null) throw new InvalidOperationException("No shore surface under Idyllic trunk anchor: " + anchor.name);
                tree.name = anchor.name + " - Idyllic Tree";
                float floor = WorldMeshBounds(tree).min.y;
                float radius = IdyllicTrunkBaseRadius(tree, floor);
                // Match or reduce the original gameplay footprint by scaling the visible tree,
                // rather than silently shrinking its collider inside a wider solid trunk.
                float originalRadius = 0.115f * Mathf.Abs(anchor.lossyScale.x);
                if (radius > originalRadius)
                {
                    tree.transform.localScale *= originalRadius / radius;
                    tree.transform.position += Vector3.up * (floor - WorldMeshBounds(tree).min.y);
                    radius = IdyllicTrunkBaseRadius(tree, floor);
                }
                var capsule = anchor.gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = radius / Mathf.Max(Mathf.Abs(anchor.lossyScale.x), Mathf.Abs(anchor.lossyScale.z));
                const float height = 1f;
                capsule.height = height / Mathf.Abs(anchor.lossyScale.y);
                capsule.center = anchor.InverseTransformPoint(new Vector3(anchor.position.x, floor + height * 0.5f, anchor.position.z));
                foreach (var approach in approaches)
                {
                    var nearest = approach.ClosestPoint(new Vector3(anchor.position.x, approach.center.y, anchor.position.z));
                    if (XZDistance(anchor.position, nearest) - radius < IdyllicTrunkClearance - 0.001f)
                        throw new InvalidOperationException("Idyllic trunk violates original 1.25 m quest clearance: " + anchor.name);
                }
            }
            // The oar remains at (-1, 0, .95). Add a small companion trunk on its inland side,
            // outside the same 1.5 m prop keepout, without relocating any original anchor.
            var companion = PlaceIdyllic(layout, "BroadleafTree_02_Green", new Vector3(-3.2f, 0, 2.05f),
                25f, 0.45f, sand, "oar companion", footprint: 0.22f, trunkAnchor: true);
            if (companion == null) throw new InvalidOperationException("Oar 1 companion tree requires safe dry ground.");
            companion.name = "Oar 1 Companion Tree";
        }

        private static float IdyllicTrunkBaseRadius(GameObject tree, float floor)
        {
            float radius = 0;
            foreach (var filter in tree.GetComponentsInChildren<MeshFilter>(true))
            {
                using var read = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var vertices = new NativeArray<Vector3>(read[0].vertexCount, Allocator.Temp);
                read[0].GetVertices(vertices);
                foreach (var vertex in vertices)
                {
                    Vector3 point = filter.transform.TransformPoint(vertex);
                    if (point.y <= floor + 0.35f)
                        radius = Mathf.Max(radius, XZDistance(point, tree.transform.position));
                }
            }
            if (radius <= 0.01f) throw new InvalidOperationException("Idyllic tree has no measurable trunk base: " + tree.name);
            return radius;
        }

        private static List<Bounds> OriginalTrunkApproaches(ShoreSceneController shore)
        {
            var approaches = new List<Bounds>();
            foreach (var item in SceneComponents<ShoreItem>())
            {
                var box = item.GetComponent<BoxCollider>();
                var bounds = new Bounds(box.transform.TransformPoint(box.center), Vector3.zero);
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                            bounds.Encapsulate(box.transform.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, new Vector3(x, y, z))));
                approaches.Add(bounds);
                if (item != shore.net) continue;
                bounds.center += new Vector3(-1.7f, 0, -0.3f);
                approaches.Add(bounds);
            }
            approaches.Add(new Bounds(shore.origin.position, Vector3.zero));
            approaches.Add(new Bounds(shore.knot.AttachPoint, Vector3.zero));
            approaches.Add(new Bounds(shore.walkArea.Clamp(shore.bow.position), Vector3.zero));
            approaches.AddRange(SceneComponents<ShoreDisciple>().Select(d => new Bounds(d.transform.position, Vector3.one * 0.6f)));
            return approaches;
        }

        private static void CreateIdyllicShore(GameObject shoreModel, GameObject hills, ShoreSceneController shore)
        {
            // Run after the original sand/mainland/gameplay construction so their authored
            // geometry and sampling stay unchanged. Only the Lakeshore render mesh is replaced.
            RemoveBakedShoreTrees(shoreModel);
            SmoothIdyllicHills(hills);
            using var layout = new IdyllicLayout(0, shore.origin.position, shore.boat.position, shore);
            layout.ground.Add(GameObject.Find("S0 Mainland Land").GetComponent<MeshCollider>());
            layout.ground.Add(shore.walkArea.sand);
            layout.Sample(shoreModel, layout.ground);
            layout.Sample(hills, layout.ground);
            CreateShoreTrunks(layout, shoreModel);
            var random = layout.random;
            Vector3 Inland(float near, float far, float zMin, float zMax)
            {
                float z = IdyllicRange(random, zMin, zMax);
                return new Vector3(MainlandCoast(z) - IdyllicRange(random, near, far), 0, z);
            }
            ScatterIdyllic(layout, new[] { "BroadleafTree_01_Green", "BroadleafTree_03_Green", "WillowTree_01_Green", "BlossomTree_02" },
                42, () => Inland(8, 65, -44, 56), 0.7f, 1.15f, "inland trees", footprint: 0.4f);
            ScatterIdyllic(layout, new[] { "Fir_01", "Fir_03", "BroadleafTree_04_Green" },
                32, () => Inland(22, 100, 64, 155), 1.0f, 1.8f, "hill trees", footprint: 0.45f);
            ScatterIdyllic(layout, new[] { "Cliff_01", "Cliff_03", "Cliff_05" },
                12, () => Inland(80, 190, 130, 260), 1.4f, 2.6f, "horizon cliffs", footprint: 5f, groundOffset: -0.8f);
            ScatterIdyllic(layout, new[] { "Bush_01_01", "Bush_02_01", "Rock_Medium_01", "Rock_Small_02", "Stones_01" },
                42, () => Inland(3, 36, -30, 65), 0.6f, 1.15f, "bushes and stones", footprint: 0.8f);
            ScatterIdyllic(layout, new[] { "Grass_01", "Plant_02", "Plant_05", "FlowerMeadow_White", "FlowerMeadow_BluePurple", "FlowerMeadow_Pink" },
                72, () => Inland(1.6f, 14, -22, 48), 0.5f, 1f, "inland meadows", footprint: 0.6f);
            ScatterIdyllic(layout, new[] { "Reeds_01", "Cattail_01", "Cattail_02" }, 24,
                () => { float z = IdyllicRange(random, 18, 44); return new Vector3(MainlandCoast(z) - IdyllicRange(random, 0.5f, 1.5f), 0, z); },
                0.65f, 1f, "waterline reeds", footprint: 0.5f);
            var lake = new List<MeshCollider>();
            layout.Sample(GameObject.Find("Water (" + WaterModels[0] + ")"), lake);
            ScatterIdyllic(layout, new[] { "LilyPads_01", "Waterlily_01", "FloatingLeafs_Green" }, 18,
                () => { float z = IdyllicRange(random, 19, 42); return new Vector3(MainlandCoast(z) + IdyllicRange(random, 2, 5), 0, z); },
                0.65f, 1.05f, "floating plants", lake, footprint: 0.6f, groundOffset: 0.025f);
            layout.Finish(shore.head);
        }

        private static void CreateIdyllicLake(Rig rig, Transform boat)
        {
            using var layout = new IdyllicLayout(1, rig.origin.transform.position, boat.position);
            var lake = new List<MeshCollider>();
            var water = GameObject.Find("Water (" + WaterModels[1] + ")");
            layout.Sample(water, lake);
            Bounds lakeBounds = WorldMeshBounds(water);
            Vector3 end = boat.position + Vector3.forward * BoatSpeedModel.DefaultRouteLength;
            layout.boundsClear = (bounds, group) =>
            {
                bool travelClear = bounds.max.z < boat.position.z || bounds.min.z > end.z + BoatSpeedModel.MaximumCoastDistance
                    || bounds.max.x <= boat.position.x - 8f || bounds.min.x >= boat.position.x + 8f;
                bool inLake = bounds.min.x >= lakeBounds.min.x && bounds.max.x <= lakeBounds.max.x
                    && bounds.min.z >= lakeBounds.min.z && bounds.max.z <= lakeBounds.max.z;
                // Include any overshoot/glide as well as the nominal route endpoint.
                bool revealClear = IdyllicRevealClear(bounds, end)
                    && IdyllicRevealClear(bounds, end + Vector3.forward * BoatSpeedModel.MaximumCoastDistance);
                if (!travelClear || !inLake || !revealClear) return false;
                if (group.StartsWith("passing", StringComparison.Ordinal))
                    return (bounds.min.x >= boat.position.x + 8f && bounds.max.x <= boat.position.x + 35f
                        || bounds.max.x <= boat.position.x - 8f && bounds.min.x >= boat.position.x - 35f)
                        && bounds.min.z >= boat.position.z && bounds.max.z < end.z;
                return true;
            };
            var random = layout.random;
            // A broken ring centred on the route midpoint, with a wide opening for the
            // reveal at the END of the route. Every cliff/tree extent stays on the lake.
            Vector3 centre = (boat.position + end) * 0.5f;
            for (int sector = 0; sector < 33; sector++)
            {
                float angle = 60f + sector * 7.5f;
                float radians = angle * Mathf.Deg2Rad;
                float radius = IdyllicRange(random, 200f, 208f);
                Vector3 point = centre + new Vector3(Mathf.Sin(radians), 0, Mathf.Cos(radians)) * radius;
                var cliff = PlaceIdyllic(layout, "Cliff_0" + (sector % 5 + 1), point,
                    angle + 180f, IdyllicRange(random, 1.8f, 2.2f), lake, "shoreline cliffs", groundOffset: -2.5f);
                if (cliff == null) throw new InvalidOperationException("S1 shoreline sector failed clearance: " + sector);
                var ledges = new List<MeshCollider>();
                layout.Sample(cliff, ledges);
                Bounds bounds = WorldMeshBounds(cliff);
                Vector3 Ledge() => new Vector3(IdyllicRange(random, bounds.center.x - bounds.extents.x * 0.55f,
                        bounds.center.x + bounds.extents.x * 0.55f), 0,
                    IdyllicRange(random, bounds.center.z - bounds.extents.z * 0.55f, bounds.center.z + bounds.extents.z * 0.55f));
                ScatterIdyllic(layout, new[] { "Fir_01", "Fir_03", "BroadleafTree_03_Green" },
                    3, Ledge, 1.6f, 2.4f, "shoreline trees", ledges, footprint: 0.5f);
            }
            // Nineteen paired stations at 8.5 m intervals cover the whole 160 m route.
            // Fixed station Z prevents random scatter from leaving long featureless stretches.
            for (int station = 0; station < 19; station++)
                foreach (int side in new[] { -1, 1 })
                {
                    float z = boat.position.z + 2f + station * 8.5f;
                    bool reed = station % 3 == 0;
                    PlacePassing(reed ? new[] { "Reeds_01", "Cattail_03" }
                        : new[] { "LilyPads_01", "LilyPads_03", "Waterlily_02" },
                        reed ? "passing reed patches" : "passing lily patches", side, z,
                        reed ? 0.55f : 0.6f, reed ? 0.8f : 1f, reed ? -0.03f : 0.025f);
                    if (station % 5 == 2)
                        PlacePassing(new[] { "Rock_Small_01", "Stones_01" }, "passing rocks", side,
                            z + 2f, 0.45f, 0.7f, -0.08f);
                }
            RequireCount("shoreline cliffs", 33); RequireCount("shoreline trees", 99);
            RequireCount("passing lily patches", 24); RequireCount("passing reed patches", 14); RequireCount("passing rocks", 8);
            layout.Finish(rig.head);

            void RequireCount(string group, int expected)
            {
                layout.counts.TryGetValue(group, out int actual);
                if (actual != expected) throw new InvalidOperationException("S1 " + group + ": expected " + expected + ", got " + actual);
            }
            void PlacePassing(string[] prefabs, string group, int side, float z, float minScale, float maxScale, float offset)
            {
                for (int attempt = 0; attempt < 48; attempt++)
                {
                    Vector3 point = new Vector3(boat.position.x + side * IdyllicRange(random, 12f, 30f), 0f, z);
                    string prefab = prefabs[random.Next(prefabs.Length)];
                    if (PlaceIdyllic(layout, prefab, point, IdyllicRange(random, 0f, 360f),
                        IdyllicRange(random, minScale, maxScale), lake, group, groundOffset: offset) != null) return;
                }
                throw new InvalidOperationException("S1 passing station could not be grounded/cleared: " + group + " z=" + z);
            }
        }

        private static bool IdyllicWalkingClear(Bounds bounds) =>
            bounds.max.x < -60f || bounds.min.x > 60f || bounds.max.z < -20f || bounds.min.z > 260f;

        private static float IdyllicNearestXZ(Bounds bounds, Vector3 point) =>
            XZDistance(bounds.ClosestPoint(new Vector3(point.x, bounds.center.y, point.z)), point);

        private static float IdyllicFarthestXZ(Bounds bounds, Vector3 point) =>
            new Vector2(Mathf.Max(Mathf.Abs(bounds.min.x - point.x), Mathf.Abs(bounds.max.x - point.x)),
                Mathf.Max(Mathf.Abs(bounds.min.z - point.z), Mathf.Abs(bounds.max.z - point.z))).magnitude;

        private static bool IdyllicSegmentClear(Bounds bounds, Vector3 start, Vector3 end)
        {
            if (bounds.Contains(start)) return false;
            Vector3 delta = end - start;
            return delta.sqrMagnitude < 0.000001f
                || !bounds.IntersectRay(new Ray(start, delta.normalized), out float distance)
                || distance > delta.magnitude;
        }

        private static bool IdyllicEndingClear(Bounds bounds, Vector3 head, Vector3 boat, IList<Vector3> sightPoints)
        {
            // Intersect the XZ bounds with z >= head.z - 5, then measure the nearest
            // point of that intersection to the head. This reserves the entire disk
            // portion, even when only a corner of an instance enters the region.
            if (bounds.max.z >= head.z - 5f)
            {
                float x = Mathf.Clamp(head.x, bounds.min.x, bounds.max.x);
                float z = Mathf.Clamp(head.z, Mathf.Max(bounds.min.z, head.z - 5f), bounds.max.z);
                if (XZDistance(new Vector3(x, head.y, z), head) <= 40f) return false;
            }
            if (IdyllicNearestXZ(bounds, boat) < 6f) return false;
            // Guard subject silhouettes and canvas corners, not just their pivots.
            bounds.Expand(1f);
            return sightPoints.All(point => IdyllicSegmentClear(bounds, head, point));
        }

        private static void AddIdyllicSightPoints(List<Vector3> points, GameObject subject)
        {
            foreach (var renderer in subject.GetComponentsInChildren<Renderer>(true))
            {
                Bounds bounds = renderer.bounds;
                points.Add(bounds.center);
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                            points.Add(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
            }
            foreach (var canvas in subject.GetComponentsInChildren<Canvas>(true))
            {
                var corners = new Vector3[4];
                ((RectTransform)canvas.transform).GetWorldCorners(corners);
                points.Add(canvas.transform.position);
                points.AddRange(corners);
            }
        }

        private static void CreateIdyllicRing(IdyllicLayout layout, IList<MeshCollider> lake, bool dawn)
        {
            var random = layout.random;
            int sectors = dawn ? 40 : 48;
            for (int sector = 0; sector < sectors; sector++)
            {
                float angle = sector * (360f / sectors);
                if (!dawn && Mathf.Abs(Mathf.DeltaAngle(0f, angle)) < 32f) continue;
                float radius = dawn ? IdyllicRange(random, 172f, 188f) : IdyllicRange(random, 215f, 228f);
                float radians = angle * Mathf.Deg2Rad;
                Vector3 point = layout.playerStart + new Vector3(Mathf.Sin(radians), 0, Mathf.Cos(radians)) * radius;
                var cliff = PlaceIdyllic(layout, "Cliff_0" + (sector % 5 + 1), point, angle + 180f,
                    dawn ? IdyllicRange(random, 1.7f, 2.2f) : IdyllicRange(random, 1.9f, 2.4f),
                    lake, "shoreline cliffs", groundOffset: dawn ? -1.2f : -2.5f);
                if (cliff == null) continue;
                var ledges = new List<MeshCollider>();
                layout.Sample(cliff, ledges);
                Bounds bounds = WorldMeshBounds(cliff);
                Vector3 Ledge() => new Vector3(
                    IdyllicRange(random, bounds.center.x - bounds.extents.x * 0.55f, bounds.center.x + bounds.extents.x * 0.55f), 0,
                    IdyllicRange(random, bounds.center.z - bounds.extents.z * 0.55f, bounds.center.z + bounds.extents.z * 0.55f));
                ScatterIdyllic(layout, dawn
                        ? new[] { "BlossomTree_01", "BlossomTree_02", "WillowTree_01_Green", "BroadleafTree_03_Green" }
                        : new[] { "Fir_01", "Fir_03", "BroadleafTree_03_Green" },
                    3, Ledge, dawn ? 0.95f : 1.6f, dawn ? 1.45f : 2.4f, "shoreline trees", ledges, footprint: 0.5f);
                if (dawn)
                    ScatterIdyllic(layout, new[] { "FlowerMeadow_White", "FlowerMeadow_Pink", "FlowerMeadow_BluePurple" },
                        2, Ledge, 1.2f, 1.9f, "clifftop meadows", ledges, footprint: 0.6f);
            }
        }

        private static void CreateIdyllicWalking(Rig rig, Transform target)
        {
            using var layout = new IdyllicLayout(2, rig.origin.transform.position,
                GameObject.Find("Boat_Storm").transform.position);
            layout.boundsClear = (bounds, group) =>
            {
                if (!IdyllicWalkingClear(bounds) || !IdyllicSegmentClear(bounds, rig.head.position, target.position)) return false;
                if (group == "shoreline cliffs" || group == "shoreline trees")
                    return IdyllicNearestXZ(bounds, layout.playerStart) >= 160f
                        && IdyllicFarthestXZ(bounds, layout.playerStart) <= 400f;
                return (bounds.min.x >= 14f || bounds.max.x <= -14f) && bounds.min.z >= -15f && bounds.max.z <= 120f;
            };
            var lake = new List<MeshCollider>();
            layout.Sample(GameObject.Find("Water (" + WaterModels[2] + ")"), lake);
            CreateIdyllicRing(layout, lake, false);
            var random = layout.random;
            // The full sight box also covers the near-plant Z range: plants therefore
            // stay beyond +/-60, satisfying both the box and the +/-14 dodge keepout.
            Vector3 Side() => new Vector3((random.Next(2) == 0 ? -1 : 1) * IdyllicRange(random, 70f, 84f),
                0, IdyllicRange(random, -10f, 115f));
            ScatterIdyllic(layout, new[] { "LilyPads_01", "LilyPads_03", "Waterlily_02" },
                24, Side, 0.6f, 1f, "route lily patches", lake, groundOffset: 0.025f);
            ScatterIdyllic(layout, new[] { "Reeds_01", "Cattail_03" },
                12, Side, 0.55f, 0.8f, "route reed patches", lake, groundOffset: -0.03f);
            layout.Finish(rig.head);
        }

        private static void CreateIdyllicEnding(Rig rig, Transform jesus)
        {
            var boat = GameObject.Find("Boat_Calm").transform;
            Vector3 head = rig.head.position;
            var sights = new List<Vector3> { jesus.position, boat.position };
            AddIdyllicSightPoints(sights, jesus.gameObject);
            AddIdyllicSightPoints(sights, boat.gameObject);
            AddIdyllicSightPoints(sights, GameObject.Find("ResultPanel"));
            AddIdyllicSightPoints(sights, GameObject.Find("Subtitle"));
            using var layout = new IdyllicLayout(3, rig.origin.transform.position, boat.position);
            layout.boundsClear = (bounds, group) =>
            {
                if (!IdyllicEndingClear(bounds, head, boat.position, sights)) return false;
                bool water = group == "ending lily patches";
                return IdyllicNearestXZ(bounds, head) >= (water ? 10f : 120f)
                    && IdyllicFarthestXZ(bounds, head) <= (water ? 30f : 250f);
            };
            var lake = new List<MeshCollider>();
            layout.Sample(GameObject.Find("Water (" + WaterModels[3] + ")"), lake);
            CreateIdyllicRing(layout, lake, true);
            var random = layout.random;
            Vector3 Behind()
            {
                float radians = IdyllicRange(random, 125f, 235f) * Mathf.Deg2Rad;
                return head + new Vector3(Mathf.Sin(radians), 0, Mathf.Cos(radians)) * IdyllicRange(random, 14f, 25f);
            }
            ScatterIdyllic(layout, new[] { "LilyPads_01", "LilyPads_03", "Waterlily_01", "Waterlily_02" },
                24, Behind, 0.65f, 1.05f, "ending lily patches", lake, groundOffset: 0.025f);
            layout.Finish(rig.head);
        }
    }
}
