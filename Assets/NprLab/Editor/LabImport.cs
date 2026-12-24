using System.IO;
using UnityEditor;
using UnityEngine;

namespace NprLab.EditorTools
{
    /// <summary>Import rules for anything baked into Assets/NprLab/Art, so no asset needs hand-set options.</summary>
    public sealed class LabImport : AssetPostprocessor
    {
        const string Root = "Assets/NprLab/Art/";
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            bool stroke = true;                      // both maps hold values the shader reads as they are, not linear colour
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = !stroke;
            t.alphaIsTransparency = false;
            t.mipmapEnabled = true;
            t.anisoLevel = stroke ? 4 : 2;
            t.wrapMode = stroke ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.maxTextureSize = 4096;
            t.textureCompression = stroke ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
            if (stroke) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                { name = "Standalone", overridden = true, maxTextureSize = 4096, format = TextureImporterFormat.BC7, compressionQuality = 50 });
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var m = (ModelImporter)assetImporter;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.Import;     // must match the basis the stroke map was encoded in
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.importCameras = false; m.importLights = false; m.importBlendShapes = false;
            bool character = assetPath.Contains("/Hero/");
            m.animationType = character ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (character) m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.optimizeGameObjects = false;                       // the smear reads the blade bones
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root)) return;
            var m = (ModelImporter)assetImporter;
            var clips = m.defaultClipAnimations;
            foreach (var c in clips)
            {
                bool loop = c.name.Contains("Idle") || c.name.Contains("Walk") || c.name.Contains("Run");
                c.loopTime = loop;
            }
            m.clipAnimations = clips;
        }
    }
}
