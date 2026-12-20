using UnityEditor;
using UnityEngine;

namespace Abyss.Editor
{
    // Baked meshes and the node-only motion files must retain identical transforms.
    public sealed class AssetRules : AssetPostprocessor
    {
        internal static bool SetPCM(AudioImporter audio)
        {
            var sample=audio.defaultSampleSettings;
            if(sample.compressionFormat==AudioCompressionFormat.PCM && sample.preloadAudioData &&
               sample.sampleRateSetting==AudioSampleRateSetting.PreserveSampleRate &&
               sample.loadType==AudioClipLoadType.DecompressOnLoad && !audio.forceToMono)return false;
            sample.compressionFormat=AudioCompressionFormat.PCM;
            sample.preloadAudioData=true;
            sample.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            sample.loadType=AudioClipLoadType.DecompressOnLoad;
            audio.defaultSampleSettings=sample;
            audio.forceToMono=false;
            return true;
        }
        void OnPreprocessAudio()
        {
            if(assetPath.StartsWith("Assets/Resources/Sound/"))SetPCM((AudioImporter)assetImporter);
        }
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var model = (ModelImporter)assetImporter;
            model.importCameras = model.importLights = false;
            model.preserveHierarchy = true;
            model.importNormals = ModelImporterNormals.Import;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab;
            model.importAnimation = assetPath.Contains("/Animations/");
            model.animationType = ModelImporterAnimationType.Generic;
            model.animationCompression = ModelImporterAnimationCompression.Off;
            model.isReadable = true;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;
            var texture = (TextureImporter)assetImporter;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.filterMode = FilterMode.Point;
            texture.mipmapEnabled = assetPath.Contains("/Textures/");
            texture.wrapMode = texture.mipmapEnabled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            texture.sRGBTexture = !assetPath.Contains("/Emission/") && !assetPath.Contains("/Opacity/");
            texture.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
