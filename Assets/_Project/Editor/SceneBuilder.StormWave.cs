using EyesOnTheLight.Obstacles;
using EyesOnTheLight.Scenery;
using UnityEditor;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void SaveStormWaveArt(ObstacleArt art)
        {
            art.waveWall = null; // Retain the source FBX on disk; no generated scene uses it.
            art.wallMesh = Save("Storm Wave Wall", 12f, 4f, 0.65f, WaveWall.VisualThickness, WaveWall.DefaultBottom);
            art.sideWaveMesh = Save("Storm Side Wave", 4f, 2f, 0.7f, 5.8f, -1.1f);
            art.decorativeWaveMesh = Save("Storm Decorative Wave", 17f, 4.4f, 0.9f, 12.1f, -1.1f);
            art.waveMaterial = Material("Storm Wave", "EyesOnTheLight/StormWave", Color.white);
            var sea = AssetDatabase.LoadAssetAtPath<Material>(GeneratedFolder + "/S2 Storm Sea.mat");
            bool previewSea = sea == null;
            if (previewSea) sea = new Material(Shader.Find("EyesOnTheLight/StormSea"));
            art.waveMaterial.SetColor("_DeepColor", sea.GetColor("_DeepColor"));
            art.waveMaterial.SetColor("_CrestColor", sea.GetColor("_CrestColor"));
            art.waveMaterial.SetColor("_FoamColor", sea.GetColor("_FoamColor"));
            art.waveMaterial.SetFloat("_DetailStrength", sea.GetFloat("_DetailStrength"));
            art.waveMaterial.SetFloat("_StormSeaIntensity", sea.GetFloat("_StormSeaIntensity"));
            for (int i = 0; i < StormSea.WaveCount; i++)
                art.waveMaterial.SetVector("_StormSeaWave" + i, sea.GetVector("_StormSeaWave" + i));
            if (previewSea) Object.DestroyImmediate(sea);
            art.waveMaterial.SetFloat("_FoamAmount", 1f);
            const string textures = "Assets/Idyllic Fantasy Nature/Textures/Water/";
            art.waveMaterial.SetTexture("_DetailNormalA", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Water_Normal_01.png"));
            art.waveMaterial.SetTexture("_DetailNormalB", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Water_Normal_02.png"));
            EditorUtility.SetDirty(art.waveMaterial);

            Mesh Save(string name, float length, float height, float curl, float thickness, float bottom)
            {
                string path = GeneratedFolder + "/" + name + ".asset";
                Mesh generated = StormWaveMesh.Create(name, length, height, curl, thickness, bottom);
                Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (saved == null) { AssetDatabase.CreateAsset(generated, path); return generated; }
                EditorUtility.CopySerialized(generated, saved);
                Object.DestroyImmediate(generated);
                EditorUtility.SetDirty(saved);
                return saved;
            }
        }

        private static void CreateDecorativeStormWave(Transform parent)
        {
            var art = AssetDatabase.LoadAssetAtPath<ObstacleArt>("Assets/_Project/Resources/ObstacleArt.asset");
            var wave = new GameObject("Decor WaveWall");
            wave.transform.SetParent(parent, false);
            wave.transform.localPosition = new Vector3(-9f, 0f, 18f);
            wave.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            wave.AddComponent<MeshFilter>().sharedMesh = art.decorativeWaveMesh;
            wave.AddComponent<MeshRenderer>().sharedMaterial = art.waveMaterial;
            wave.AddComponent<StormWave>().length = 17f;
        }
    }
}
