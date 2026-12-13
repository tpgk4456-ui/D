using System.IO;
using EyesOnTheLight.Flow;
using UnityEditor;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void CreateFaithGaugeHud(Rig rig, WalkOnWaterDirector director)
        {
            var hud = new GameObject("Faith Gauge HUD").AddComponent<FaithGaugeHud>();
            hud.Configure(rig.gauge, rig.head, director, FaithSprite("Pill"), FaithSprite("Warm"),
                FaithSprite("Coral"), FaithSprite("Flame"), FaithSprite("Glow"));
        }

        private static Sprite FaithSprite(string kind)
        {
            string path = ArtFolder + "/UI/Faith" + kind + ".png";
            EnsureFolder(ArtFolder + "/UI");
            if (!File.Exists(path))
            {
                bool bar = kind == "Warm" || kind == "Coral";
                int width = bar ? 512 : 128, height = 128;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                try
                {
                    var pixels = new Color[width * height];
                    for (int y = 0; y < height; y++)
                        for (int x = 0; x < width; x++)
                        {
                            float u = (x + 0.5f) / width, v = (y + 0.5f) / height;
                            Color tint = Color.white;
                            float alpha;
                            if (kind == "Flame")
                            {
                                // A rounded belly tapering to a gently bent flame tip, with an ivory core.
                                float t = Mathf.Clamp01((v - 0.1f) / 0.82f);
                                float radius = 0.34f * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.7f) * (1f - 0.45f * t);
                                float centre = 0.5f + 0.13f * t * t;
                                alpha = v > 0.1f && v < 0.92f ? Mathf.Clamp01((radius - Mathf.Abs(u - centre)) * width) : 0f;
                                tint = Color.Lerp(new Color(1f, 0.56f, 0.22f), new Color(1f, 0.89f, 0.4f), t);
                                float core = new Vector2((u - 0.49f) / 0.13f, (v - 0.32f) / 0.2f).magnitude;
                                tint = Color.Lerp(tint, new Color(1f, 0.98f, 0.87f), Mathf.Clamp01((1f - core) * 5f));
                            }
                            else if (kind == "Glow")
                            {
                                float radius = Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f) * 2f;
                                alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2f);
                            }
                            else
                            {
                                float radius = height * 0.5f - 1f;
                                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - width * 0.5f) - (width * 0.5f - radius));
                                float dy = y + 0.5f - height * 0.5f;
                                alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                                if (bar)
                                {
                                    Color gold = new Color32(255, 219, 94, 255), orange = new Color32(255, 169, 91, 255);
                                    if (kind == "Coral") { gold = new Color32(255, 151, 126, 255); orange = new Color32(235, 93, 93, 255); }
                                    tint = Color.Lerp(gold, orange, u);
                                    tint = Color.Lerp(tint, Color.white, Mathf.Pow(v, 4f) * 0.22f);
                                }
                            }
                            tint.a = alpha; pixels[y * width + x] = tint;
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
            importer.spriteBorder = kind == "Pill" ? Vector4.one * 64f : Vector4.zero;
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
