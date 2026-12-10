using UnityEditor;

namespace EyesOnTheLight.EditorTools
{
    /// <summary>Import settings for the Blender exports in Assets/_Project/Art (see lowpoly_reels/export_unity_assets.py).</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private const string Models = "Assets/_Project/Art/Models/";
        private const string Sky = "Assets/_Project/Art/Sky/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Audio/")) return;
            var audio = (AudioImporter)assetImporter;
            bool ambience = assetPath.Contains("_loop");
            bool loop = ambience || assetPath.EndsWith("barrel_roll.wav");
            audio.forceToMono = true;
            // Preserve the synthesized -3 dBFS headroom; Unity's mono normalization must stay off.
            var serialized = new SerializedObject(audio);
            var normalize = serialized.FindProperty("m_Normalize");
            if (normalize != null) { normalize.boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            var settings = audio.defaultSampleSettings;
            settings.loadType = ambience ? UnityEngine.AudioClipLoadType.Streaming :
                loop ? UnityEngine.AudioClipLoadType.CompressedInMemory : UnityEngine.AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = loop ? UnityEngine.AudioCompressionFormat.Vorbis : UnityEngine.AudioCompressionFormat.PCM;
            settings.quality = 1f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            audio.defaultSampleSettings = settings;
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Models)) return;
            var model = (ModelImporter)assetImporter;
            model.materialImportMode = ModelImporterMaterialImportMode.None; // SceneBuilder assigns the vertex-colour material
            model.importCameras = false;
            model.importLights = false;
            model.importAnimation = false;
            model.animationType = ModelImporterAnimationType.None;
            model.importBlendShapes = false;
            model.importNormals = ModelImporterNormals.Import; // flat facets come from Blender's face smoothing
            model.importTangents = ModelImporterTangents.None;
            model.globalScale = 1f;
            model.useFileScale = true;
            model.addCollider = false;
            model.isReadable = false;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Sky)) return;
            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Default;
            texture.textureShape = TextureImporterShape.Texture2D;
            texture.sRGBTexture = true;
            texture.mipmapEnabled = false;
            texture.wrapModeU = UnityEngine.TextureWrapMode.Repeat;
            texture.wrapModeV = UnityEngine.TextureWrapMode.Clamp;
            texture.maxTextureSize = 4096;
            texture.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
