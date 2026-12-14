using System;
using System.Collections.Generic;
using System.Linq;
using EyesOnTheLight.Shore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        public const string S0TerrainPath = ArtFolder + "/Terrain/S0_TerrainData.asset";
        public const string S0BackgroundPath = ArtFolder + "/Backgrounds/S0_Background.prefab";
        private static readonly Vector3 S0TerrainOrigin = new Vector3(-768, -24, -128);
        private static readonly Vector3 S0TerrainSize = new Vector3(1024, 160, 512);

        [MenuItem("Eyes on the Light/S0 배경 편집 (프리팹 열기)")]
        public static void OpenS0Background()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(S0BackgroundPath) == null)
            {
                EditorUtility.DisplayDialog("S0 배경", "S0_Background 프리팹을 찾을 수 없어요. 프로젝트 파일을 확인하세요.", "확인");
                return;
            }
            PrefabStageUtility.OpenPrefab(S0BackgroundPath);
        }

        // Retained only to give callers of the old API a clear, non-destructive error.
        public static void RegenerateS0Background() => throw new InvalidOperationException(
            "S0 background and terrain are editor-owned. Open S0 배경 편집 (프리팹 열기) to edit them.");

        private static GameObject CreateS0Terrain(GameObject shore, ShoreWalkArea walk, Palette palette)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(S0BackgroundPath);
            // The hand-owned branch deliberately does not dirty, save, repaint or reconfigure either asset.
            if (prefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = "S0 Background";
                return instance;
            }
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(S0TerrainPath) != null)
                throw new InvalidOperationException("S0 TerrainData exists without its background. Restore the prefab or use S0 배경 코드로 다시 생성.");

            EnsureFolder(ArtFolder + "/Terrain");
            EnsureFolder(ArtFolder + "/Backgrounds");
            var hills = Model("Hills", null, new Vector3(2, 0, -2), Vector3.zero, 1, palette);
            CreateShoreMainland(shore, hills, walk, palette);
            var mainland = GameObject.Find("S0 Mainland Terrain");
            var hillSamples = new List<MeshCollider>();
            AddSamplers(hills, hillSamples);
            var landSamples = new List<MeshCollider> { mainland.GetComponentInChildren<MeshCollider>() };
            Physics.SyncTransforms();
            var data = new TerrainData { name = "S0 hand sculptable terrain", heightmapResolution = 2049,
                alphamapResolution = 1024, baseMapResolution = 1024, size = S0TerrainSize };
            try
            {
                int n = data.heightmapResolution;
                var heights = new float[n, n];
                for (int z = 0; z < n; z++)
                    for (int x = 0; x < n; x++)
                    {
                        float wx = S0TerrainOrigin.x + x * S0TerrainSize.x / (n - 1);
                        float wz = S0TerrainOrigin.z + z * S0TerrainSize.z / (n - 1);
                        bool hill = SampleLand(hillSamples, wx, wz, out float hy);
                        bool land = SampleLand(landSamples, wx, wz, out float ly);
                        float y = hill ? hy : land ? ly : -3f;
                        float bank = Mathf.Max(0, -13.5f - wx, -5.8f - wz, wz - 10f);
                        if (!hill && land)
                        {
                            // Little domes rather than a flat lawn. Keep the original beach seam untouched.
                            float mound = 0.65f * Mathf.PerlinNoise(wx * 0.13f + 4, wz * 0.13f + 71);
                            y += mound * Mathf.SmoothStep(0, 1, (bank - 2) / 6);
                        }
                        // A full cell guard band prevents interpolation from clipping any sand triangle.
                        if (wx <= 1.8f && bank < 4f)
                            y = Mathf.Min(y, -0.04f + 0.22f * Mathf.Pow(Mathf.Max(0, bank - 0.65f), 2));
                        if (wx > MainlandCoast(wz) + 0.5f && !hill) y = -3f;
                        heights[z, x] = Mathf.Clamp01((y - S0TerrainOrigin.y) / S0TerrainSize.y);
                    }
                SmoothS0HillSeams(heights);
                data.SetHeights(0, 0, heights);
                data.terrainLayers = new[] { "Grass", "Forest", "Dirt", "Sand", "Rock" }
                    .Select(name => AssetDatabase.LoadAssetAtPath<TerrainLayer>(IdyllicFolder + "Terrain Layer/" + name + "_Layer.terrainlayer")).ToArray();
                AssetDatabase.CreateAsset(data, S0TerrainPath);
                var root = new GameObject("S0 Background");
                var terrainObject = Terrain.CreateTerrainGameObject(data);
                terrainObject.name = "S0 Terrain";
                terrainObject.transform.SetParent(root.transform, false);
                terrainObject.transform.position = S0TerrainOrigin;
                var terrain = terrainObject.GetComponent<Terrain>();
                terrain.drawInstanced = true;
                terrain.heightmapPixelError = 4;
                terrain.basemapDistance = 250;
                terrain.detailObjectDistance = 72;
                terrain.detailObjectDensity = 1;
                terrain.treeDistance = 180;
                terrain.materialTemplate = S0TerrainMaterial();
                GameObjectUtility.SetStaticEditorFlags(terrainObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                PaintS0Details(terrain);
                // Paint after native Terrain/detail initialization, which can initialize default splats.
                PaintS0Terrain(data);
                data.SetBaseMapDirty();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                return root;
            }
            finally
            {
                foreach (var c in hillSamples) Object.DestroyImmediate(c);
                Object.DestroyImmediate(hills);
                Object.DestroyImmediate(mainland);
            }
        }

        private static void SmoothS0HillSeams(float[,] heights)
        {
            // The source consists of overlapping separate meshes. Blend their outer cliffs into
            // the mainland without moving either authored nine-point character path.
            int n = heights.GetLength(0);
            var original = (float[,])heights.Clone();
            for (int pass = 0; pass < 16; pass++)
            {
                var next = (float[,])heights.Clone();
                for (int z = 1; z < n - 1; z++)
                {
                    float wz = S0TerrainOrigin.z + z * S0TerrainSize.z / (n - 1);
                    if (wz < 42 || wz > 185) continue;
                    for (int x = 1; x < n - 1; x++)
                    {
                        float wx = S0TerrainOrigin.x + x * S0TerrainSize.x / (n - 1);
                        if (wx < -90 || wx > 230) continue;
                        var p = new Vector3(wx, 0, wz);
                        float pathDistance = Mathf.Min(XZSegmentDistance(p, new Vector3(-13, 0, 56.5f), new Vector3(-5, 0, 57.5f)),
                            XZSegmentDistance(p, new Vector3(18, 0, 90), new Vector3(21, 0, 95)));
                        float blend = Mathf.SmoothStep(0, 1, (pathDistance - 4) / 6);
                        float average = (heights[z, x] * 4 + heights[z - 1, x] + heights[z + 1, x]
                            + heights[z, x - 1] + heights[z, x + 1]) / 8;
                        next[z, x] = Mathf.Lerp(original[z, x], average, blend);
                    }
                }
                Array.Copy(next, heights, next.Length);
            }
        }

        private static float S0PathDistance(Vector3 point)
        {
            float distance = float.PositiveInfinity;
            for (int i = 0; i < 48; i++) distance = Mathf.Min(distance,
                XZSegmentDistance(point, PathPoint(i / 48f), PathPoint((i + 1) / 48f)));
            return distance;
        }

        private static void PaintS0Terrain(TerrainData data)
        {
            int n = data.alphamapResolution;
            var map = new float[n, n, 5];
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)(n - 1), v = z / (float)(n - 1);
                    var p = S0TerrainOrigin + new Vector3(u * data.size.x, 0, v * data.size.z);
                    float slope = data.GetSteepness(u, v);
                    float dirt = 1 - Mathf.SmoothStep(0, 1, (S0PathDistance(p) - 1.3f) / 0.7f);
                    float sand = (1 - Mathf.SmoothStep(0, 1, (MainlandCoast(p.z) - p.x) / 2.3f)) * (1 - dirt);
                    float rock = Mathf.SmoothStep(0, 1, (slope - 28) / 28) * (1 - dirt) * (1 - sand);
                    float forest = Mathf.SmoothStep(0, 0.38f, Mathf.PerlinNoise(p.x * 0.045f + 17, p.z * 0.05f) - 0.34f);
                    float grass = Mathf.Max(0, 1 - dirt - sand - rock);
                    map[z, x, 0] = grass * (1 - forest);
                    map[z, x, 1] = grass * forest;
                    map[z, x, 2] = dirt;
                    map[z, x, 3] = sand;
                    map[z, x, 4] = rock;
                }
            data.SetAlphamaps(0, 0, map);
        }

        private static Material S0TerrainMaterial()
        {
            const string path = GeneratedFolder + "/Idyllic/S0 Terrain Lit.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")) { name = "S0 Terrain Lit" };
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static GameObject S0DetailPrefab(string name)
        {
            string path = GeneratedFolder + "/Idyllic/S0/Detail " + name + ".prefab";
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (saved != null) return saved;
            // Terrain instancing needs one MeshRenderer and a private material, never a wind controller
            // pointing into the package. Reference the original mesh; do not duplicate package art.
            var source = IdyllicPrefab(name).GetComponentInChildren<MeshFilter>();
            var root = new GameObject("S0 Detail " + name);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                using var materials = new IdyllicLayout(0, Vector3.zero, Vector3.zero);
                root.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<Renderer>().sharedMaterials.Select(materials.CopyMaterial).ToArray();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(materials.root.gameObject);
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void PaintS0Details(Terrain terrain)
        {
            var data = terrain.terrainData;
            data.SetDetailResolution(1024, 16);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            string[] names = { "Grass_01", "Grass_02", "Flower_Pink" };
            data.detailPrototypes = names.Select((name, i) => new DetailPrototype
            {
                prototype = S0DetailPrefab(name), usePrototypeMesh = true, useInstancing = true,
                renderMode = DetailRenderMode.VertexLit, minWidth = i == 2 ? 0.35f : 0.55f,
                maxWidth = i == 2 ? 0.6f : 0.85f, minHeight = 0.55f, maxHeight = 0.9f,
                noiseSpread = 0.3f, healthyColor = Color.white, dryColor = Color.white,
                alignToGround = 0.8f, positionJitter = 1f, noiseSeed = 600 + i
            }).ToArray();
            int n = data.detailResolution;
            int[] totals = new int[names.Length];
            for (int layer = 0; layer < names.Length; layer++)
            {
                var density = new int[n, n];
                for (int z = 0; z < n; z++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n, v = (z + 0.5f) / n;
                        var p = terrain.transform.position + new Vector3(u * data.size.x, 0, v * data.size.z);
                        float coast = MainlandCoast(p.z) - p.x;
                        // Reserve the entire sand with a cell margin, and the readable brown path.
                        if (coast < 1.8f || coast > 80 || p.z < -60 || p.z > 115
                            || (p.x > -15 && p.x < 3 && p.z > -7.5f && p.z < 12)
                            || S0PathDistance(p) < 1.75f || data.GetSteepness(u, v) > 35) continue;
                        if (ShoreHeight(terrain.gameObject, p) < 0.04f) continue;
                        if (XZSegmentDistance(p, new Vector3(-13, 0, 56.5f), new Vector3(-5, 0, 57.5f)) < 5
                            || XZSegmentDistance(p, new Vector3(18, 0, 90), new Vector3(21, 0, 95)) < 5) continue;
                        float fade = 1 - Mathf.SmoothStep(0, 1, (new Vector2(p.x, p.z).magnitude - 38) / 60);
                        float noise = Mathf.PerlinNoise(p.x * 0.38f + layer * 23, p.z * 0.4f + 6);
                        int count = layer == 0 ? Mathf.RoundToInt(3 * fade)
                            : layer == 1 ? Mathf.RoundToInt(2 * fade * noise)
                            : noise > 0.68f ? Mathf.RoundToInt(fade) : 0;
                        density[z, x] = count;
                        totals[layer] += count;
                    }
                data.SetDetailLayer(0, 0, layer, density);
            }
            Debug.Log("S0_TERRAIN_DETAILS resolution=" + n + " patch=16 distance=72 density=1 instances="
                + string.Join(",", names.Select((name, i) => name + ":" + totals[i])) + " total=" + totals.Sum());
        }

        private static void CompleteS0Background(GameObject shoreModel, GameObject background, ShoreSceneController shore)
        {
            RemoveBakedShoreTrees(shoreModel);
            bool generated = !PrefabUtility.IsPartOfPrefabInstance(background);
            var terrain = background.GetComponentInChildren<Terrain>();
            if (terrain == null) throw new InvalidOperationException("S0 Background needs a Terrain.");
            using var layout = new IdyllicLayout(0, shore.origin.position, shore.boat.position, shore, background.transform);
            layout.terrain = terrain;
            if (generated)
            {
                layout.keepPackageMaterials = true;
                CreateShoreTrunks(layout, shoreModel);
                PopulateS0Garden(layout);
                AssetDatabase.SaveAssets();
                var prefab = PrefabUtility.SaveAsPrefabAsset(background, S0BackgroundPath);
                Object.DestroyImmediate(background);
                background = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                background.name = "S0 Background";
            }
            else
            {
                var approaches = OriginalTrunkApproaches(shore);
                foreach (var anchor in ShoreTrunkAnchors(shoreModel))
                {
                    var tree = background.transform.Find(anchor.name + " - Idyllic Tree");
                    if (tree == null) throw new InvalidOperationException("S0 background is missing gameplay tree " + anchor.name);
                    FitShoreTrunk(tree.gameObject, anchor, approaches);
                }
            }
            terrain = background.GetComponentInChildren<Terrain>();
            // Scene overrides only. The prefab keeps original package material references so new
            // hand-placed package props are handled the same way on the next Build All Scenes.
            using var remap = new IdyllicLayout(0, shore.origin.position, shore.boat.position, shore, background.transform);
            foreach (var renderer in background.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                    AssetDatabase.GetAssetPath(m).StartsWith(IdyllicFolder, StringComparison.Ordinal) ? remap.CopyMaterial(m) : m).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            foreach (var prototype in terrain.terrainData.detailPrototypes)
                foreach (var material in prototype.prototype.GetComponent<Renderer>().sharedMaterials)
                    if (!remap.materials.ContainsValue(material)) remap.materials.Add(material, material);
            remap.Finish(shore.head);
            Debug.Log("S0_TERRAIN handOwned=" + !generated + " heightmap=" + terrain.terrainData.heightmapResolution
                + " size=" + terrain.terrainData.size + " props=" + (background.transform.childCount - 1));
        }

        private static void PopulateS0Garden(IdyllicLayout layout)
        {
            var random = layout.random;
            Vector3 Inland(float near, float far, float zMin, float zMax)
            {
                float z = IdyllicRange(random, zMin, zMax);
                return new Vector3(MainlandCoast(z) - IdyllicRange(random, near, far), 0, z);
            }
            layout.boundsClear = (bounds, group) =>
            {
                if (S0PathDistance(bounds.center) < 2.2f + Mathf.Min(bounds.extents.x, bounds.extents.z)) return false;
                return true;
            };
            // Broad, low moss shelves sit in overlapping groups alongside the winding path.
            foreach (var p in new[] { new Vector3(-21, 0, -5), new Vector3(-27, 0, 8),
                new Vector3(-33, 0, -17), new Vector3(-45, 0, -6), new Vector3(-58, 0, -27) })
                for (int i = 0; i < 3; i++)
                    PlaceIdyllic(layout, i % 2 == 0 ? "Rock_Big_01" : "Stone_Big_02",
                        p + new Vector3(i * 2.4f, 0, i % 2 * 2), i * 83, 0.5f + i * 0.1f,
                        layout.ground, "moss mounds", 2.5f, groundOffset: -0.5f);
            foreach (var p in new[] { new Vector3(-16, 0, -12), new Vector3(-18, 0, 17), new Vector3(-37, 0, 9), new Vector3(-48, 0, -29) })
                PlaceIdyllic(layout, "WillowTree_01_Green", p, IdyllicRange(random, 0, 360), 0.85f,
                    layout.ground, "framing willows", 1.1f);
            ScatterIdyllic(layout, new[] { "WillowTree_02_Green", "BroadleafTree_01_Green", "BlossomTree_02" },
                30, () => Inland(12, 65, -48, 56), 0.65f, 1.1f, "garden trees", footprint: 1.1f);
            ScatterIdyllic(layout, new[] { "Fir_01", "Fir_03" },
                34, () => Inland(8, 82, -50, 120), 0.7f, 1.25f, "slim firs", footprint: 0.8f);
            ScatterIdyllic(layout, new[] { "Fir_01", "BroadleafTree_04_Green" },
                66, () => Inland(12, 100, 42, 155), 1f, 1.8f, "hill trees", footprint: 1f);
            ScatterIdyllic(layout, new[] { "Cliff_01", "Cliff_03", "Cliff_05" },
                12, () => Inland(80, 190, 130, 260), 1.4f, 2.6f, "horizon cliffs", footprint: 5, groundOffset: -0.8f);
            ScatterIdyllic(layout, new[] { "Rock_Big_02", "Stone_Big_03", "Rock_Medium_01" },
                24, () => Inland(5, 48, -40, 65), 0.5f, 1f, "moss rocks", footprint: 2f, groundOffset: -0.15f);
            ScatterIdyllic(layout, new[] { "Bush_01_01", "Bush_02_01", "Bush_01_02", "FlowerMeadow_Pink", "FlowerMeadow_BluePurple" },
                82, () => Inland(3, 42, -40, 65), 0.65f, 1.2f, "flower bushes", footprint: 0.8f);
            ScatterIdyllic(layout, new[] { "Flower_Red", "Flower_Pink", "FlowerMeadow_Pink", "Plant_05" },
                56, () => Inland(2, 22, -25, 42), 0.45f, 0.85f, "flower borders", footprint: 0.5f);
        }

        private static VolumeProfile S0EnvironmentProfile()
        {
            var profile = Profile("S0 Warm Garden");
            var bloom = Override<Bloom>(profile);
            bloom.intensity.Override(0.65f); bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.72f); bloom.clamp.Override(8);
            var color = Override<ColorAdjustments>(profile);
            color.saturation.Override(12); color.contrast.Override(12); color.postExposure.Override(0.08f);
            var white = Override<WhiteBalance>(profile); white.temperature.Override(12);
            return profile;
        }
    }
}
