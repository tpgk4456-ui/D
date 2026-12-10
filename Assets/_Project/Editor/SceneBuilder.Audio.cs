using System;
using System.IO;
using System.Linq;
using EyesOnTheLight.Flow;
using UnityEditor;
using UnityEngine;

namespace EyesOnTheLight.EditorTools
{
    public static partial class SceneBuilder
    {
        private static void CreateAudioCatalog()
        {
            const string path = "Assets/_Project/Resources/GameAudio.asset";
            EnsureFolder("Assets/_Project/Resources");
            AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GameAudioCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }
            catalog.clips = Directory.GetFiles("Assets/_Project/Audio", "*.wav").OrderBy(p => p).Select(p =>
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p.Replace('\\', '/'));
                if (clip == null) throw new InvalidOperationException("Audio not imported: " + p);
                return new GameAudioCatalog.Entry { id = Path.GetFileNameWithoutExtension(p), clip = clip };
            }).ToArray();
            if (catalog.clips.Length != 21) throw new InvalidOperationException("Run lowpoly_reels/make_sfx.py first (21 clips required).");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }
    }
}
