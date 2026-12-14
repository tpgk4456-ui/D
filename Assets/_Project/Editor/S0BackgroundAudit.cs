using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    // Read-only terrain report for comparing our independent terrain to the package's example.
    public static class S0BackgroundAudit
    {
        public static void Run()
        {
            var report = new StringBuilder();
            void Describe(string path)
            {
                var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
                report.AppendLine(path + " size=" + data.size + " heightmap=" + data.heightmapResolution
                    + " alphamap=" + data.alphamapResolution + " detail=" + data.detailResolution + " patch=" + data.detailResolutionPerPatch
                    + " scatter=" + data.detailScatterMode);
                report.AppendLine("layers=" + string.Join(",", data.terrainLayers.Select(l => l.name)));
                for (int i = 0; i < data.detailPrototypes.Length; i++)
                {
                    var p = data.detailPrototypes[i];
                    var map = data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, i);
                    long count = 0;
                    foreach (int v in map) count += v;
                    var mesh = p.prototype != null ? p.prototype.GetComponentInChildren<MeshFilter>().sharedMesh : null;
                    report.AppendLine("detail " + i + " " + (p.prototype != null ? p.prototype.name : p.prototypeTexture.name)
                        + " count=" + count + " width=" + p.minWidth + ".." + p.maxWidth + " height=" + p.minHeight + ".." + p.maxHeight
                        + " instancing=" + p.useInstancing + " meshBounds=" + (mesh != null ? mesh.bounds.ToString() : "texture")
                        + " vertices=" + (mesh != null ? mesh.vertexCount : 0));
                }
            }
            Describe("Assets/Idyllic Fantasy Nature/Demo/Settings/Land_Terrain.asset");
            Describe(SceneBuilder.S0TerrainPath);
            EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[0]);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            report.AppendLine("S0 terrain position=" + terrain.transform.position + " detailDistance=" + terrain.detailObjectDistance
                + " density=" + terrain.detailObjectDensity + " props=" + (terrain.transform.parent.childCount - 1));
            foreach (var p in new[] { new Vector3(-18, 0, 0), new Vector3(-30, 0, -4), new Vector3(-45, 0, -13) })
            {
                var data = terrain.terrainData;
                var local = p - terrain.transform.position;
                var alpha = data.GetAlphamaps(Mathf.Clamp((int)(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1),
                    Mathf.Clamp((int)(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1), 1, 1);
                report.AppendLine("path sample " + p + " layers=" + string.Join(",", Enumerable.Range(0, 5).Select(i => alpha[0, 0, i].ToString("F3"))));
            }
            foreach (var motion in Object.FindObjectsByType<EyesOnTheLight.Shore.ShorePathMotion>(FindObjectsSortMode.None))
                report.AppendLine(motion.name + " path=" + string.Join(";", motion.path.Select(p => p.ToString("F3"))));
            File.WriteAllText(".orchestra/06l-terrain-audit.log", report.ToString());
            Debug.Log(report.ToString());
        }
    }
}
