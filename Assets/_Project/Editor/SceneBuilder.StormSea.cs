using System.Collections.Generic;
using EyesOnTheLight.Boat;
using EyesOnTheLight.Flow;
using EyesOnTheLight.Scenery;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void CreateStormSea(int index, Rig rig)
        {
            if (index != 1 && index != 2) return;
            var oldWater = GameObject.Find("Water (" + WaterModels[index] + ")");
            Bounds extent = WorldMeshBounds(oldWater);
            // Retain the imported meshes for every existing layout/grounding/raycast consumer.
            foreach (var renderer in oldWater.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            foreach (var filter in oldWater.GetComponentsInChildren<MeshFilter>())
            {
                var collider = filter.GetComponent<MeshCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
            }

            float start = index == 1 ? BoatStartPosition.z : rig.origin.transform.position.z;
            float end = index == 1 ? start + BoatSpeedModel.DefaultRouteLength + BoatSpeedModel.MaximumCoastDistance
                + LightRevealModel.StartDistance : WalkOnWaterDirector.DefaultLightDistance;
            var xs = SeaGridAxis(extent.min.x, extent.max.x, -28f, 28f);
            var zs = SeaGridAxis(extent.min.z, extent.max.z, start - 28f, end + 28f);
            var vertices = new Vector3[xs.Count * zs.Count];
            var normals = new Vector3[vertices.Length];
            float level = oldWater.transform.position.y;
            for (int z = 0; z < zs.Count; z++)
                for (int x = 0; x < xs.Count; x++)
                {
                    int i = z * xs.Count + x;
                    vertices[i] = new Vector3(xs[x], 0f, zs[z]);
                    normals[i] = Vector3.up;
                }
            var indices = new int[(xs.Count - 1) * (zs.Count - 1) * 6];
            int cursor = 0;
            for (int z = 0; z < zs.Count - 1; z++)
                for (int x = 0; x < xs.Count - 1; x++)
                {
                    int a = z * xs.Count + x, b = a + xs.Count;
                    indices[cursor++] = a; indices[cursor++] = b; indices[cursor++] = a + 1;
                    indices[cursor++] = a + 1; indices[cursor++] = b; indices[cursor++] = b + 1;
                }
            string prefix = "S" + index + " Storm Sea";
            string path = GeneratedFolder + "/" + prefix + " Grid.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = prefix + " Grid" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = indices;
            // Includes maximum horizontal displacement and several metres of vertical swell.
            mesh.bounds = new Bounds(new Vector3(extent.center.x, 0f, extent.center.z),
                new Vector3(extent.size.x + 12f, 16f, extent.size.z + 12f));
            EditorUtility.SetDirty(mesh);
            var root = new GameObject("Storm Sea");
            root.transform.position = Vector3.up * level;
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var seaRenderer = root.AddComponent<MeshRenderer>();
            seaRenderer.shadowCastingMode = ShadowCastingMode.Off;
            seaRenderer.receiveShadows = false;
            seaRenderer.lightProbeUsage = LightProbeUsage.Off;
            var material = Material(prefix, "EyesOnTheLight/StormSea", Color.white);
            const string textures = "Assets/Idyllic Fantasy Nature/Textures/Water/";
            material.SetTexture("_DetailNormalA", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Water_Normal_01.png"));
            material.SetTexture("_DetailNormalB", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Water_Normal_02.png"));
            seaRenderer.sharedMaterial = material;
            var sea = root.AddComponent<StormSea>();
            sea.surface = seaRenderer;
            if (index == 2)
            {
                sea.walkingController = rig.origin.GetComponent<CharacterController>();
                sea.samplingColliders = oldWater.GetComponentsInChildren<MeshCollider>();
            }
            sea.intensity = index == 1 ? 1f : 0.8f;
            sea.calmRadius = StormSea.CalmInnerRadius;
            sea.calmOuterRadius = StormSea.CalmOuterRadius;
            // Shelter belongs to the S1 boat. S2 has no hull and retains the full sea spectrum.
            sea.calmCenter = index == 1 ? GameObject.Find("Boat Root").transform : null;
            sea.ApplySettings();
            EditorUtility.SetDirty(material);
            if (index == 1)
            {
                var boat = sea.calmCenter;
                var rocker = boat.GetComponent<BoatRocker>();
                rocker.waveDriven = true;
                rocker.rollAmplitude = BoatRocker.MaximumRoll;
                rocker.pitchAmplitude = BoatRocker.MaximumPitch;
                ConfigureBoatHullMask(boat);
            }
        }

        // Tensor grid: <= 0.5 m across the route and a 28 m margin. Gradually widen outer cells
        // to 10 m, avoiding cracks/T junctions while retaining the imported lake's horizon extent.
        private static List<float> SeaGridAxis(float min, float max, float fineMin, float fineMax)
        {
            fineMin = Mathf.Clamp(fineMin, min, max);
            fineMax = Mathf.Clamp(fineMax, fineMin, max);
            var values = new List<float>();
            for (float p = fineMin; p < fineMax; p += 0.5f) values.Add(p);
            values.Add(fineMax);
            float edge = fineMin, step = 0.5f;
            while (edge > min)
            {
                edge = Mathf.Max(min, edge - step);
                values.Add(edge);
                step = Mathf.Min(10f, step * 1.12f);
            }
            edge = fineMax; step = 0.5f;
            while (edge < max)
            {
                edge = Mathf.Min(max, edge + step);
                values.Add(edge);
                step = Mathf.Min(10f, step * 1.12f);
            }
            values.Sort();
            return values;
        }
    }
}
