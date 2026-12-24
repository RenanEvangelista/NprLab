using System.IO;
using UnityEditor;
using UnityEngine;

namespace NprLab.EditorTools
{
    /// <summary>Import rules for anything baked into Assets/NprLab/Art, so no asset needs hand-set options.</summary>
    public sealed class LabImport : AssetPostprocessor
    {
        const string Root = "Assets/NprLab/Art/", Heroine = Root + "Heroine/";
        public override uint GetVersion() => 3;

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
            int size = assetPath.Contains("/Neon/") && assetPath.EndsWith("machado.png") ? 2048 : 4096;      // the axe is small on the screen
            if (stroke) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                { name = "Standalone", overridden = true, maxTextureSize = size, format = TextureImporterFormat.BC7, compressionQuality = 50 });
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
            bool heroine = assetPath.StartsWith(Heroine), axe = heroine && assetPath.EndsWith("/machado.fbx");
            bool character = assetPath.Contains("/Hero/") || heroine && !axe;
            if (heroine) m.preserveHierarchy = true;             // the rig keeps its node, so the paths in the clips and in the model agree
            if (heroine && !axe) m.animationCompression = ModelImporterAnimationCompression.Off;       // the contact frame is exact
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
                if (assetPath.StartsWith(Heroine + "Clips/")) { c.name = System.IO.Path.GetFileNameWithoutExtension(assetPath); c.loopTime = false; continue; }      // ClipFighter owns the time
                bool loop = c.name.Contains("Idle") || c.name.Contains("Walk") || c.name.Contains("Run");
                c.loopTime = loop;
            }
            m.clipAnimations = clips;
        }
    }
}
