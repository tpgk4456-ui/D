using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using EyesOnTheLight.Shore;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        // +X is the lake/boat, -X is inland, +Z leads around the bay to Hills.fbx.
        // The dense near-shore rows overlap UNDER the original sand, without changing its mesh.
        private static void CreateShoreMainland(GameObject shore, GameObject hills, ShoreWalkArea walk, Palette palette)
        {
            var root = new GameObject("S0 Mainland Terrain");
            root.isStatic = true;
            var ground = new MainlandMesh();
            var collision = new MainlandMesh();
            var details = new MainlandMesh();
            var random = new System.Random(200120);
            float[] rows = { -1500, -900, -600, -420, -300, -210, -150, -105, -75, -55, -40, -28, -20, -15, -12,
                -10, -8.5f, -7, -5.8f, -4, -1, 2, 5, 8, 10, 11.5f, 13, 16, 20, 25, 31,
                38, 45, 51, 56, 62, 70, 82, 100, 125, 160, 210, 300, 420, 600, 900, 1500 };
            // Sample the inland sand edge (-13.5) and the first dry rise (-14.2) exactly.
            float[] depths = { 0, 0.6f, 0.7f, 1.3f, 1.8f, 3, 5, 8, 12, 17, 23, 31, 42, 55, 72, 95,
                125, 165, 220, 290, 380, 500, 650, 900, 1300, 1800 };
            var samples = new Vector3[rows.Length, depths.Length];
            // Sample the existing hills so the new land passes underneath them, including the
            // crowd/prayer paths. These temporary colliders are never saved or used by gameplay.
            var hillColliders = new List<MeshCollider>();
            var shoreColliders = new List<MeshCollider>();
            try
            {
                AddSamplers(hills, hillColliders);
                AddSamplers(shore, shoreColliders);
                Physics.SyncTransforms();
                for (int row = 0; row < rows.Length; row++)
                    for (int col = 0; col < depths.Length; col++)
                    {
                        float z = rows[row];
                        float x = MainlandCoast(z) - depths[col];
                        // Keep each row at a single Z. Independent Z jitter folds triangles
                        // where the coast turns sharply, producing downward-facing ground.
                        if (depths[col] > 3 && row > 0 && row < rows.Length - 1)
                            x += ((float)random.NextDouble() - 0.5f) * Mathf.Min(3, depths[col] * 0.08f);
                        float inland = MainlandCoast(z) - x;
                        float rise = Mathf.SmoothStep(0, 1, inland / 32f);
                        float rolling = 3.5f + 5f * Mathf.PerlinNoise(x * 0.017f + 37, z * 0.019f + 91)
                            + 7f * Mathf.PerlinNoise(x * 0.007f + 13, z * 0.008f + 53);
                        float y = Mathf.Lerp(-0.24f, 0.65f, Mathf.SmoothStep(0, 1, inland / 1.8f)) + rise * rolling;
                        float outsideSand = Mathf.Max(0, -13.5f - x, -5.8f - z, z - 10f);
                        // Stay under the .035 m sand at its edge, then rise smoothly inland.
                        // Exact edge samples prevent the steeper rise from clipping the sand.
                        y = Mathf.Min(y, 0.015f + 0.25f * outsideSand * outsideSand);
                        // The turning coast otherwise leaves a submerged trough at the two
                        // side joins. Fill it just below the original dry sand and ease the
                        // floor away over 1.2 m, so gaps between stones expose a gentle bank.
                        y = Mathf.Max(y, Mathf.Lerp(0.015f, -0.24f, Mathf.SmoothStep(0, 1, outsideSand / 1.2f)));
                        if (z >= 48 && SampleLand(hillColliders, x, z, out float hillY))
                            // Leave clearance for interpolation between the coarse hill samples;
                            // the original hill surface and its crowd/prayer paths stay on top.
                            y = Mathf.Min(y, Mathf.Max(0.12f, hillY - 1f));
                        samples[row, col] = new Vector3(x, y, z);
                    }
                for (int row = 0; row < rows.Length - 1; row++)
                    for (int col = 0; col < depths.Length - 1; col++)
                    {
                        var a = samples[row, col]; var b = samples[row, col + 1];
                        var c = samples[row + 1, col]; var d = samples[row + 1, col + 1];
                        if ((row + col) % 2 == 0) { TerrainFace(a, b, d); TerrainFace(a, d, c); }
                        else { TerrainFace(a, b, c); TerrainFace(b, d, c); }
                    }
                var land = SaveMainlandMesh(root.transform, "S0 Mainland Land", ground, palette.shoreLowPoly, collision);
                var landCollider = land.GetComponent<MeshCollider>();
                Physics.SyncTransforms();

                // A dirt path continues through the field-stone border toward a small fishing hamlet.
                for (int i = 0; i < 48; i++)
                {
                    Vector3 a = PathPoint(i / 48f), b = PathPoint((i + 1) / 48f);
                    Vector3 side = Vector3.Cross((b - a).normalized, Vector3.up) * 0.62f;
                    var p = Surface(a - side); var q = Surface(a + side);
                    var r = Surface(b - side); var s = Surface(b + side);
                    Color dirt = MainlandColor(i % 2 == 0 ? "B2A17A" : "A99572");
                    details.Face(p, q, r, dirt); details.Face(q, s, r, dirt);
                }
                InlandBoundaryStones(walk.sand.sharedMesh, details, TrySurface);
                // Consume the former tree scatter's three draws per anchor so the retained
                // field stones and houses keep their deterministic positions. Idyllic trees
                // supply all mainland foliage; never emit the old Box/Crown tree geometry.
                for (int i = 0; i < 22; i++)
                {
                    random.NextDouble(); random.NextDouble(); random.NextDouble();
                }
                for (int i = 0; i < 38; i++)
                {
                    float z = -24 + (float)random.NextDouble() * 76;
                    float x = MainlandCoast(z) - 3 - (float)random.NextDouble() * 36;
                    if (x > -14 && z > -6 && z < 11) continue;
                    var foot = Surface(new Vector3(x, 0, z));
                    float size = 0.4f + (float)random.NextDouble() * 0.8f;
                    details.Crown(foot + Vector3.up * size * 0.2f, new Vector3(size, size * 0.5f, size * 0.7f), MainlandColor("A49786"));
                }
                House(new Vector3(-51, 0, -17), 1f);
                House(new Vector3(-64, 0, -28), 0.85f);
                if (ground.TriangleCount + details.TriangleCount >= 25000)
                    throw new InvalidOperationException("Combined mainland geometry exceeds the Quest triangle budget.");
                var dressing = SaveMainlandMesh(root.transform, "S0 Mainland Dressing", details, palette.shoreRock);
                var dressingMesh = dressing.GetComponent<MeshFilter>().sharedMesh;
                // Keep the original combined vertex order: path first, boundary stones
                // second. Only material slots change, so all border gameplay checks apply.
                const int pathIndices = 48 * 6;
                dressingMesh.subMeshCount = 2;
                dressingMesh.SetTriangles(details.triangles.GetRange(0, pathIndices), 0);
                dressingMesh.SetTriangles(details.triangles.GetRange(pathIndices, details.triangles.Count - pathIndices), 1);
                dressing.GetComponent<MeshRenderer>().sharedMaterials = new[] { palette.shorePath, palette.shoreRock };
                EditorUtility.SetDirty(dressingMesh);
                // The rig already uses a 1200 m far plane. Warm, subtle haze softens the new
                // horizon while the shared lit shader continues to respond to Sunset().
                RenderSettings.fog = true;
                RenderSettings.fogDensity = 0.0035f;
                Debug.Log($"S0_MAINLAND_TRIANGLES terrain={ground.TriangleCount} dressing={details.TriangleCount} total={ground.TriangleCount + details.TriangleCount}");

                void TerrainFace(Vector3 a, Vector3 b, Vector3 c)
                {
                    float height = (a.y + b.y + c.y) / 3;
                    float slope = Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y);
                    string[] colors = height < 0.9f ? new[] { "D9B98A", "B2A17A", "A99572" }
                        : slope < 0.85f ? new[] { "9F947E", "A49786", "78815E" }
                        : new[] { "6C8051", "7D8C51", "9B985F", "78815E" };
                    ground.Face(a, b, c, MainlandColor(colors[random.Next(colors.Length)]));
                    // Keep the coarse horizon rendering, but never cook its huge triangles.
                    collision.ColliderFace(a, b, c);
                }
                Vector3 Surface(Vector3 point)
                {
                    return TrySurface(point) ?? throw new InvalidOperationException("Mainland dressing has no land beneath " + point);
                }
                Vector3? TrySurface(Vector3 point)
                {
                    if (!landCollider.Raycast(new Ray(new Vector3(point.x, 150, point.z), Vector3.down), out var hit, 300))
                        return null;
                    float y = hit.point.y;
                    if (SampleLand(shoreColliders, point.x, point.z, out float sandY)) y = Mathf.Max(y, sandY);
                    return new Vector3(point.x, y + 0.035f, point.z);
                }
                void House(Vector3 position, float size)
                {
                    var foot = Surface(position);
                    Color stone = MainlandColor("B7A994"), roof = MainlandColor("9F947E");
                    // The sloping ground needs a solid stone foundation under the whole house.
                    float low = foot.y, high = foot.y;
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            float y = Surface(position + new Vector3(x * 2.1f, 0, z * 1.9f) * size).y;
                            low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                        }
                    details.Box(new Vector3(foot.x, (low + high) * 0.5f - 0.12f * size, foot.z),
                        new Vector3(4.3f * size, high - low + 0.5f * size, 3.9f * size), roof);
                    foot.y = high;
                    details.Box(foot + Vector3.up * 1.1f * size, new Vector3(4.2f, 2.4f, 3.8f) * size, stone);
                    details.Box(foot + Vector3.up * 2.4f * size, new Vector3(4.5f, 0.32f, 4.1f) * size, roof);
                    // Dark recessed door on the lake-facing wall; no bright UI-like accents.
                    details.Box(foot + new Vector3(2.11f, 0.8f, 0) * size, new Vector3(0.025f, 1.6f, 0.85f) * size, MainlandColor("6B4434"));
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 wallFoot = Surface(position + new Vector3(3.4f, 0, -2.3f + i * 0.7f) * size);
                        details.Box(wallFoot + Vector3.up * 0.25f * size,
                            new Vector3(0.5f, 0.6f, 0.67f) * size, roof);
                    }
                }
            }
            finally
            {
                foreach (var sampler in hillColliders) UnityEngine.Object.DestroyImmediate(sampler);
                foreach (var sampler in shoreColliders) UnityEngine.Object.DestroyImmediate(sampler);
            }
        }

        private static Vector3 PathPoint(float t) => new Vector3(-13.8f - 49 * t, 0, 2 - 30 * t + 4 * Mathf.Sin(t * Mathf.PI));

        private static float MainlandCoast(float z)
        {
            // A continuous shoreline: southern mainland -> beach -> western bay -> far hills.
            Vector2[] coast = { new Vector2(-420, 180), new Vector2(-100, 50), new Vector2(-40, 8),
                new Vector2(-20, -2), new Vector2(-10, -5), new Vector2(-7, -7), new Vector2(-5.8f, -12.9f),
                new Vector2(10, -12.9f), new Vector2(11.5f, -5), new Vector2(16, -7), new Vector2(25, -13),
                new Vector2(38, -12), new Vector2(45, -5), new Vector2(51, 10), new Vector2(56, 25),
                new Vector2(62, 52), new Vector2(70, 150), new Vector2(100, 210), new Vector2(420, 320) };
            for (int i = 1; i < coast.Length; i++)
                if (z <= coast[i].x) return Mathf.Lerp(coast[i - 1].y, coast[i].y, Mathf.InverseLerp(coast[i - 1].x, coast[i].x, z));
            return coast[coast.Length - 1].y;
        }

        private static Color MainlandColor(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color; // VertexColorLowPoly explicitly converts sRGB to linear; alpha=1 is lit.
        }

        private static void AddSamplers(GameObject model, List<MeshCollider> colliders)
        {
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                colliders.Add(collider);
                collider.sharedMesh = filter.sharedMesh;
            }
        }

        private static bool SampleLand(List<MeshCollider> colliders, float x, float z, out float y)
        {
            y = float.NegativeInfinity;
            foreach (var collider in colliders)
                if (collider.Raycast(new Ray(new Vector3(x, 150, z), Vector3.down), out var hit, 300)) y = Mathf.Max(y, hit.point.y);
            return !float.IsNegativeInfinity(y);
        }

        private static Mesh SaveMainlandMeshAsset(string name, MainlandMesh data)
        {
            if (data.TriangleCount >= 25000) throw new InvalidOperationException("Mainland mesh exceeds the Quest triangle budget.");
            string path = GeneratedFolder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = name }; AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear();
            mesh.SetVertices(data.vertices); mesh.SetColors(data.colors); mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (name == "S0 Mainland Land") SmoothIdyllicGroundNormals(mesh);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static GameObject SaveMainlandMesh(Transform parent, string name, MainlandMesh data, Material material, MainlandMesh collision = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = SaveMainlandMeshAsset(name, data);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collision != null)
                go.AddComponent<MeshCollider>().sharedMesh = SaveMainlandMeshAsset(name + " Collision", collision);
            return go;
        }

        private static void InlandBoundaryStones(Mesh sand, MainlandMesh details, Func<Vector3, Vector3?> surface)
        {
            var vertices = sand.vertices; var triangles = sand.triangles;
            var edges = new Dictionary<(int, int), int>();
            var runs = new List<(Vector3 a, Vector3 b, Vector3 outward)>();
            for (int i = 0; i < triangles.Length; i += 3)
                for (int j = 0; j < 3; j++)
                {
                    int a = triangles[i + j], b = triangles[i + (j + 1) % 3];
                    var key = a < b ? (a, b) : (b, a);
                    edges.TryGetValue(key, out int count); edges[key] = count + 1;
                }
            foreach (var edge in edges)
            {
                if (edge.Value != 1) continue;
                var a = vertices[edge.Key.Item1]; var b = vertices[edge.Key.Item2];
                Vector3 outward;
                if (Mathf.Abs(a.x + 13.5f) < 0.002f && Mathf.Abs(b.x + 13.5f) < 0.002f) outward = Vector3.left;
                else if (Mathf.Abs(a.z + 5.8f) < 0.002f && Mathf.Abs(b.z + 5.8f) < 0.002f) outward = Vector3.back;
                else if (Mathf.Abs(a.z - 10) < 0.002f && Mathf.Abs(b.z - 10) < 0.002f) outward = Vector3.forward;
                else continue; // Lake-facing waterline stays clear of quests/boat.
                if (a.x + a.z > b.x + b.z) (a, b) = (b, a);
                runs.Add((a, b, outward));
            }
            runs.Sort((a, b) =>
            {
                int order = a.outward.x.CompareTo(b.outward.x);
                if (order == 0) order = a.outward.z.CompareTo(b.outward.z);
                return order != 0 ? order : (a.a.x + a.a.z).CompareTo(b.a.x + b.a.z);
            });
            // Weld adjacent sand-edge segments into runs before scattering. Starting a new
            // row on every clipped sand triangle would pile rocks up at those endpoints.
            var random = new System.Random(200123);
            for (int i = 0; i < runs.Count; i++)
            {
                var run = runs[i];
                while (i + 1 < runs.Count && runs[i + 1].outward == run.outward
                    && Vector3.Distance(run.b, runs[i + 1].a) < 0.003f)
                {
                    run.b = runs[++i].b;
                }
                BoundaryStoneRow(run.a, run.b, run.outward, details, surface, random);
            }
        }

        private static void BoundaryStoneRow(Vector3 a, Vector3 b, Vector3 outward, MainlandMesh details,
            Func<Vector3, Vector3?> surface, System.Random random)
        {
            Vector3 along = b - a; along.y = 0;
            float length = along.magnitude;
            along = along.normalized;
            float cursor = 0.08f;
            string[] colors = { "A49786", "B7A994", "B2A17A", "9F947E", "8C9271", "A4A180" };
            for (int i = 0; cursor < length - 0.3f; i++)
            {
                float Next() => (float)random.NextDouble();
                var size = new Vector3(0.32f + Next() * 0.38f, 0.30f + Next() * 0.20f, 0.32f + Next() * 0.38f);
                var rotation = Quaternion.Euler(-12 + Next() * 24, Next() * 360, -10 + Next() * 20);
                var stone = new MainlandMesh();
                stone.FieldStone(Vector3.zero, size, rotation, MainlandColor(colors[random.Next(colors.Length)]), random);
                float min = float.PositiveInfinity, max = float.NegativeInfinity;
                foreach (var point in stone.vertices)
                { float t = Vector3.Dot(point, along); min = Mathf.Min(min, t); max = Mathf.Max(max, t); }
                if (cursor + max - min > length - 0.08f) break;
                Vector3 center = a + along * (cursor - min) + outward * (0.25f + Next() * 0.12f);
                // Only every fifth gap overlaps, forming a clustered pair. All other
                // groups have 16-35 cm of daylight, rather than a continuous curb.
                // Advance even when a candidate is clipped, preserving the seeded scatter.
                cursor += max - min + (i % 5 == 1 ? -0.06f : 0.16f + Next() * 0.19f);
                var foot = surface(center);
                if (!foot.HasValue) continue;
                // The sand's side edges extend lakeward beyond the turning mainland coast.
                // Require land under the whole tilted rock, not just its centre. Checking
                // the footprint bounds also keeps facets from bridging a coastal corner.
                var low = center; var high = center;
                foreach (var vertex in stone.vertices)
                {
                    low = Vector3.Min(low, center + vertex);
                    high = Vector3.Max(high, center + vertex);
                }
                if (!surface(new Vector3(low.x, 0, low.z)).HasValue
                    || !surface(new Vector3(low.x, 0, high.z)).HasValue
                    || !surface(new Vector3(high.x, 0, low.z)).HasValue
                    || !surface(new Vector3(high.x, 0, high.z)).HasValue) continue;
                center = foot.Value + Vector3.up * (size.y * 0.14f - 0.035f);
                for (int v = 0; v < stone.vertices.Count; v += 3)
                    details.Face(center + stone.vertices[v], center + stone.vertices[v + 1], center + stone.vertices[v + 2], stone.colors[v]);
            }
        }

        // One face colour and three independent vertices give genuine flat normals. All static
        // dressing (trees, stones, path, houses) is emitted into one mesh using the terrain material.
        private sealed class MainlandMesh
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Color> colors = new List<Color>();
            public readonly List<int> triangles = new List<int>();
            public int TriangleCount => triangles.Count / 3;
            public void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(color); colors.Add(color); colors.Add(color);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }
            public void ColliderFace(Vector3 a, Vector3 b, Vector3 c)
            {
                // Split the longest edge until every edge is <=250 m, comfortably below
                // PhysX's 500 m warning. Midpoints preserve the rendered surface exactly.
                const float edgeLimitSquared = 250f * 250f;
                float ab = (b - a).sqrMagnitude, bc = (c - b).sqrMagnitude, ca = (a - c).sqrMagnitude;
                if (Mathf.Max(ab, bc, ca) <= edgeLimitSquared) { Face(a, b, c, Color.white); return; }
                if (ab >= bc && ab >= ca)
                {
                    var mid = (a + b) * 0.5f;
                    ColliderFace(a, mid, c); ColliderFace(mid, b, c);
                }
                else if (bc >= ca)
                {
                    var mid = (b + c) * 0.5f;
                    ColliderFace(a, b, mid); ColliderFace(a, mid, c);
                }
                else
                {
                    var mid = (c + a) * 0.5f;
                    ColliderFace(a, b, mid); ColliderFace(mid, b, c);
                }
            }
            public void Box(Vector3 center, Vector3 size, Color color)
            {
                Vector3 P(float x, float y, float z) => center + Vector3.Scale(size, new Vector3(x, y, z)) * 0.5f;
                var p = new[] { P(-1,-1,-1), P(1,-1,-1), P(1,-1,1), P(-1,-1,1),
                    P(-1,1,-1), P(1,1,-1), P(1,1,1), P(-1,1,1) };
                int[] faces = { 0,1,5, 0,5,4, 1,2,6, 1,6,5, 2,3,7, 2,7,6,
                    3,0,4, 3,4,7, 4,5,6, 4,6,7, 0,3,2, 0,2,1 };
                for (int i = 0; i < faces.Length; i += 3) Face(p[faces[i]], p[faces[i + 2]], p[faces[i + 1]], color);
            }
            public void Crown(Vector3 center, Vector3 size, Color color)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4, b = (i + 1) * Mathf.PI / 4;
                    Vector3 p = center + Vector3.Scale(size, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                    Vector3 q = center + Vector3.Scale(size, new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)));
                    Color facet = color * (1 - 0.035f * (i % 3)); facet.a = 1;
                    Face(p, center + Vector3.up * size.y, q, facet);
                    Face(q, center - Vector3.up * size.y, p, facet);
                }
            }
            public void FieldStone(Vector3 center, Vector3 size, Quaternion rotation, Color color, System.Random random)
            {
                const int sides = 7;
                var lower = new Vector3[sides]; var upper = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    float radius = 0.42f + (float)random.NextDouble() * 0.08f;
                    lower[i] = new Vector3(Mathf.Cos(angle) * radius, -0.22f - (float)random.NextDouble() * 0.06f, Mathf.Sin(angle) * radius);
                    radius = 0.23f + (float)random.NextDouble() * 0.11f;
                    upper[i] = new Vector3(Mathf.Cos(angle) * radius, 0.18f + (float)random.NextDouble() * 0.07f, Mathf.Sin(angle) * radius);
                }
                var top = new Vector3(0.05f, 0.43f, -0.05f);
                var bottom = new Vector3(0, -0.45f, 0);
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    Color facet = color * (0.90f + 0.04f * (i % 3)); facet.a = 1;
                    Emit(lower[i], upper[i], upper[next], facet);
                    Emit(lower[i], upper[next], lower[next], facet);
                    Emit(upper[i], top, upper[next], color);
                    Emit(lower[next], bottom, lower[i], facet);
                }
                void Emit(Vector3 a, Vector3 b, Vector3 c, Color facet) => Face(
                    center + rotation * Vector3.Scale(size, a), center + rotation * Vector3.Scale(size, b),
                    center + rotation * Vector3.Scale(size, c), facet);
            }
        }
    }
}
