using System.IO;
using EyesOnTheLight.Boat;
using UnityEditor;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void CreateRhythmRingHud(Transform boat, Rig rig, SwingRowing rowing)
        {
            var host = Child("Rhythm Ring HUD", boat, Vector3.zero);
            host.AddComponent<RhythmRingHud>().Configure(rowing, rig.head, CreateRhythmRingSprite());
        }

        private static Sprite CreateRhythmRingSprite()
        {
            const string path = ArtFolder + "/UI/RhythmRing.png";
            EnsureFolder(ArtFolder + "/UI");
            if (!File.Exists(path))
            {
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                try
                {
                    var pixels = new Color[size * size];
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            float radius = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude;
                            float alpha = Mathf.Clamp01(61f - radius) * Mathf.Clamp01(radius - 55f);
                            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                        }
                    texture.SetPixels(pixels); texture.Apply();
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(texture); }
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
