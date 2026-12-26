using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Idempotently configures texture importers under <c>Assets/Resources/CRReal/</c> (including
    /// <c>Surf/*_C</c>, <c>Surf/*_D</c>, <c>RealSky_*</c>, <c>RealLeaves</c>, <c>RealClouds</c>,
    /// <c>RealPuffs</c>, <c>*_Skin</c>, <c>*_SkinN</c>) plus <c>Assets/Resources/UI/Levels/</c>
    /// and <c>Assets/Resources/UI/Portraits/</c>, and creates the pinned template materials under
    /// <c>Assets/Resources/CRMats/</c>.
    /// </summary>
    public static class RealLookSetup
    {
        internal const string RealDir = "Assets/Resources/CRReal";
        internal const string UiLevelsDir = "Assets/Resources/UI/Levels";
        internal const string UiPortraitsDir = "Assets/Resources/UI/Portraits";

        const string RealDirPrefix = RealDir + "/";
        const string SurfDirPrefix = RealDir + "/Surf/";
        const string UiLevelsDirPrefix = UiLevelsDir + "/";
        const string UiPortraitsDirPrefix = UiPortraitsDir + "/";
        const string MatsDir = "Assets/Resources/CRMats";

        const string SceneryRealMatPath = MatsDir + "/CR_SceneryReal.mat";
        const string LeafRealMatPath = MatsDir + "/CR_LeafReal.mat";
        const string GroundRealMatPath = MatsDir + "/CR_GroundReal.mat";
        const string CloudRealMatPath = MatsDir + "/CR_CloudReal.mat";

        const string SceneryRealShaderName = "CartoonRacer/SceneryReal";
        const string LeafRealShaderName = "CartoonRacer/LeafReal";
        const string GroundRealShaderName = "CartoonRacer/GroundReal";
        const string CloudRealShaderName = "CartoonRacer/CloudReal";

        [MenuItem("Cartoon Racer/Ensure Real Look Assets", false, 15)]
        public static void Ensure()
        {
            bool savedAny = EnsureMaterialTemplates();

            if (EnsureTexturesInFolder(RealDir)) savedAny = true;
            if (EnsureTexturesInFolder(UiLevelsDir)) savedAny = true;
            if (EnsureTexturesInFolder(UiPortraitsDir)) savedAny = true;

            if (savedAny)
                AssetDatabase.SaveAssets();
        }

        static bool EnsureTexturesInFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return false;

            bool savedAny = false;
            string[] guids = AssetDatabase.FindAssets("", new[] { folder });
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path) || !seen.Add(path)) continue;

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                if (ConfigureTextureImporter(importer, path))
                {
                    importer.SaveAndReimport();
                    savedAny = true;
                }
            }
            return savedAny;
        }

        internal static bool IsManagedTexturePath(string normalizedPath)
        {
            if (string.IsNullOrEmpty(normalizedPath))
                return false;

            return normalizedPath.StartsWith(RealDirPrefix, StringComparison.OrdinalIgnoreCase)
                || normalizedPath.StartsWith(UiLevelsDirPrefix, StringComparison.OrdinalIgnoreCase)
                || normalizedPath.StartsWith(UiPortraitsDirPrefix, StringComparison.OrdinalIgnoreCase);
        }

        static bool EnsureMaterialTemplates()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(MatsDir))
                AssetDatabase.CreateFolder("Assets/Resources", "CRMats");

            bool dirty = false;

            if (EnsureMaterial(SceneryRealMatPath, "CR_SceneryReal", SceneryRealShaderName, required: true, m =>
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.clear);
                if (m.HasProperty("_RoadMode")) m.SetFloat("_RoadMode", 0f);
                if (m.HasProperty("_WorldLayer")) m.SetFloat("_WorldLayer", 0f);
                if (m.HasProperty("_WorldTile")) m.SetFloat("_WorldTile", 3f);
                if (m.HasProperty("_NormalStrength")) m.SetFloat("_NormalStrength", 1f);
                if (m.HasProperty("_MacroStrength")) m.SetFloat("_MacroStrength", 1f);
            }))
                dirty = true;

            if (EnsureMaterial(LeafRealMatPath, "CR_LeafReal", LeafRealShaderName, required: true, m =>
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.45f);
            }))
                dirty = true;

            // GroundReal.shader may be authored in parallel; skip cleanly if not yet present.
            if (EnsureMaterial(GroundRealMatPath, "CR_GroundReal", GroundRealShaderName, required: false, m =>
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            }))
                dirty = true;

            // CloudReal.shader may be authored in parallel; skip cleanly if not yet present.
            if (EnsureMaterial(CloudRealMatPath, "CR_CloudReal", CloudRealShaderName, required: false, m =>
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            }))
                dirty = true;

            if (EnsureMaterial(MatsDir + "/CR_NightGlow.mat", "CR_NightGlow", "CartoonRacer/NightGlow", required: true, null))
                dirty = true;

            return dirty;
        }

        static bool EnsureMaterial(string assetPath, string name, string shaderName, bool required, Action<Material> configure)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                if (required)
                    Debug.LogWarning("[RealLookSetup] Shader not found: " + shaderName);
                return false;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                mat.enableInstancing = true;
                if (configure != null) configure(mat);
                AssetDatabase.CreateAsset(mat, assetPath);
                return true;
            }

            bool dirty = false;
            if (mat.shader != shader) { mat.shader = shader; dirty = true; }
            if (!mat.enableInstancing) { mat.enableInstancing = true; dirty = true; }
            if (dirty) EditorUtility.SetDirty(mat);
            return dirty;
        }

        internal static bool ConfigureTextureImporter(TextureImporter importer, string assetPath)
        {
            if (importer == null || string.IsNullOrEmpty(assetPath))
                return false;

            string normalized = assetPath.Replace('\\', '/');
            string stem = Path.GetFileNameWithoutExtension(normalized);
            if (string.IsNullOrEmpty(stem))
                return false;

            if (normalized.StartsWith(UiLevelsDirPrefix, StringComparison.OrdinalIgnoreCase))
                return ConfigureUiTexture(importer, TextureImporterFormat.ASTC_5x5);

            if (normalized.StartsWith(UiPortraitsDirPrefix, StringComparison.OrdinalIgnoreCase))
                return ConfigureUiTexture(importer, TextureImporterFormat.ASTC_4x4);

            if (!normalized.StartsWith(RealDirPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            if (normalized.StartsWith(SurfDirPrefix, StringComparison.OrdinalIgnoreCase))
            {
                if (stem.EndsWith("_C", StringComparison.OrdinalIgnoreCase))
                    return ConfigureSurfTexture(importer, sRGB: true, androidFormat: TextureImporterFormat.ASTC_6x6);

                if (stem.EndsWith("_D", StringComparison.OrdinalIgnoreCase))
                    return ConfigureSurfTexture(importer, sRGB: false, androidFormat: TextureImporterFormat.ASTC_8x8);

                return false;
            }

            if (stem.StartsWith("RealBelow_", StringComparison.OrdinalIgnoreCase))
            {
                // Land seen from the air: tiles by mirroring, sharp at flat angles.
                bool dirty = false;
                if (importer.wrapMode != TextureWrapMode.Mirror) { importer.wrapMode = TextureWrapMode.Mirror; dirty = true; }
                if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
                if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
                if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
                if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
                if (importer.isReadable) { importer.isReadable = false; dirty = true; }
                if (EnsurePlatform(importer, "Android", 2048, SoftPicture)) dirty = true;
                if (EnsurePlatform(importer, "Standalone", 2048, TextureImporterFormat.BC7)) dirty = true;
                return dirty;
            }

            if (stem.StartsWith("RealSky_", StringComparison.OrdinalIgnoreCase))
                return ConfigureSkyTexture(importer);

            if (string.Equals(stem, "RealLeaves", StringComparison.OrdinalIgnoreCase))
                return ConfigureLeavesTexture(importer);

            if (string.Equals(stem, "RealClouds", StringComparison.OrdinalIgnoreCase))
                return ConfigureCloudsTexture(importer);

            if (string.Equals(stem, "RealPuffs", StringComparison.OrdinalIgnoreCase))
                return ConfigurePuffsTexture(importer);

            if (stem.EndsWith("_SkinN", StringComparison.OrdinalIgnoreCase))
                return ConfigureSkinDetailTexture(importer, stem);

            if (stem.EndsWith("_Skin", StringComparison.OrdinalIgnoreCase))
                return ConfigureSkinColorTexture(importer);

            return false;
        }

        static bool ConfigureUiTexture(TextureImporter importer, TextureImporterFormat androidFormat)
        {
            bool dirty = false;

            // Keep TextureImporterType.Default so UiKit's Resources.Load<Texture> keeps working,
            // disable NPOT resizing and mipmaps so thumbnails and portraits stay sharp at native aspect.
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.wrapModeU != TextureWrapMode.Clamp) { importer.wrapModeU = TextureWrapMode.Clamp; dirty = true; }
            if (importer.wrapModeV != TextureWrapMode.Clamp) { importer.wrapModeV = TextureWrapMode.Clamp; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.Compressed) { importer.textureCompression = TextureImporterCompression.Compressed; dirty = true; }

            if (EnsurePlatform(importer, "Android", 1024, androidFormat)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 1024, TextureImporterFormat.BC7)) dirty = true;
            if (EnsurePlatform(importer, "WebGL", 1024, TextureImporterFormat.Automatic, TextureImporterCompression.Compressed)) dirty = true;

            return dirty;
        }

        static bool ConfigureCloudsTexture(TextureImporter importer)
        {
            bool dirty = false;

            // Four linear data channels (R sun, G sky, B rim, A cover); keep raw RGB under low alpha.
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (importer.sRGBTexture) { importer.sRGBTexture = false; dirty = true; }
            if (importer.alphaSource != TextureImporterAlphaSource.FromInput) { importer.alphaSource = TextureImporterAlphaSource.FromInput; dirty = true; }
            if (importer.alphaIsTransparency) { importer.alphaIsTransparency = false; dirty = true; }
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.wrapModeU != TextureWrapMode.Clamp) { importer.wrapModeU = TextureWrapMode.Clamp; dirty = true; }
            if (importer.wrapModeV != TextureWrapMode.Clamp) { importer.wrapModeV = TextureWrapMode.Clamp; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 2048, TextureImporterFormat.ASTC_6x6)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 2048, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool ConfigurePuffsTexture(TextureImporter importer)
        {
            bool dirty = false;

            // Grey shade + alpha; colours under empty pixels are already pre-filled so alphaIsTransparency stays false.
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.alphaSource != TextureImporterAlphaSource.FromInput) { importer.alphaSource = TextureImporterAlphaSource.FromInput; dirty = true; }
            if (importer.alphaIsTransparency) { importer.alphaIsTransparency = false; dirty = true; }
            if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.wrapModeU != TextureWrapMode.Clamp) { importer.wrapModeU = TextureWrapMode.Clamp; dirty = true; }
            if (importer.wrapModeV != TextureWrapMode.Clamp) { importer.wrapModeV = TextureWrapMode.Clamp; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 1024, TextureImporterFormat.ASTC_5x5)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 1024, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool ConfigureSurfTexture(TextureImporter importer, bool sRGB, TextureImporterFormat androidFormat)
        {
            bool dirty = false;

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (importer.sRGBTexture != sRGB) { importer.sRGBTexture = sRGB; dirty = true; }
            if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter) { importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter; dirty = true; }
            if (importer.wrapModeU != TextureWrapMode.Repeat) { importer.wrapModeU = TextureWrapMode.Repeat; dirty = true; }
            if (importer.wrapModeV != TextureWrapMode.Repeat) { importer.wrapModeV = TextureWrapMode.Repeat; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (!importer.isReadable) { importer.isReadable = true; dirty = true; }

            if (EnsurePlatform(importer, "Android", 1024, androidFormat)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 1024, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool ConfigureSkyTexture(TextureImporter importer)
        {
            bool dirty = false;

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.maxTextureSize != 4096) { importer.maxTextureSize = 4096; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.wrapModeU != TextureWrapMode.Repeat) { importer.wrapModeU = TextureWrapMode.Repeat; dirty = true; }
            if (importer.wrapModeV != TextureWrapMode.Clamp) { importer.wrapModeV = TextureWrapMode.Clamp; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 4096, SoftPicture)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 4096, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool ConfigureLeavesTexture(TextureImporter importer)
        {
            bool dirty = false;

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.alphaSource != TextureImporterAlphaSource.FromInput) { importer.alphaSource = TextureImporterAlphaSource.FromInput; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (!importer.mipMapsPreserveCoverage) { importer.mipMapsPreserveCoverage = true; dirty = true; }
            if (Mathf.Abs(importer.alphaTestReferenceValue - 0.45f) > 0.001f) { importer.alphaTestReferenceValue = 0.45f; dirty = true; }
            if (importer.wrapModeU != TextureWrapMode.Clamp) { importer.wrapModeU = TextureWrapMode.Clamp; dirty = true; }
            if (importer.wrapModeV != TextureWrapMode.Clamp) { importer.wrapModeV = TextureWrapMode.Clamp; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 2) { importer.anisoLevel = 2; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 2048, TextureImporterFormat.ASTC_5x5)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 2048, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool ConfigureSkinDetailTexture(TextureImporter importer, string stem)
        {
            bool keep2048 = string.Equals(stem, "Machine_roadster_real_SkinN", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(stem, "Rider_layla_real_SkinN", StringComparison.OrdinalIgnoreCase);
            int maxSize = keep2048 ? 2048 : 1024;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (importer.sRGBTexture) { importer.sRGBTexture = false; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", maxSize, TextureImporterFormat.ASTC_6x6)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", maxSize, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        // Skies, land seen from the air and the paint of machines and riders have few fine details: on phones 8x8 looks the same
        // there as 6x6 (42 to 52 dB against the original, the land 37) and takes half the download. Ground and walls would get
        // visibly softer (27 to 32 dB), so the surface colours keep 6x6.
        const TextureImporterFormat SoftPicture = TextureImporterFormat.ASTC_8x8;

        static bool ConfigureSkinColorTexture(TextureImporter importer)
        {
            bool dirty = false;

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 2048, SoftPicture)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 2048, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool EnsurePlatform(TextureImporter importer, string platform, int maxSize, TextureImporterFormat format,
                                   TextureImporterCompression compression = TextureImporterCompression.Compressed)
        {
            TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platform);
            bool changed = false;
            if (ps.name != platform) { ps.name = platform; changed = true; }
            if (!ps.overridden) { ps.overridden = true; changed = true; }
            if (ps.maxTextureSize != maxSize) { ps.maxTextureSize = maxSize; changed = true; }
            if (ps.format != format) { ps.format = format; changed = true; }
            if (ps.textureCompression != compression) { ps.textureCompression = compression; changed = true; }
            if (changed) importer.SetPlatformTextureSettings(ps);
            // iPhones draw the same pictures as Android phones.
            if (platform == "Android" && EnsurePlatform(importer, "iPhone", maxSize, format, compression)) changed = true;
            return changed;
        }
    }

    /// <summary>
    /// Applies real-look and UI texture import settings on first import for assets under
    /// <c>Assets/Resources/CRReal/</c> (including <c>Surf/</c>), <c>Assets/Resources/UI/Levels/</c>
    /// and <c>Assets/Resources/UI/Portraits/</c> so fresh imports are right the first time.
    /// </summary>
    sealed class RealLookTexturePostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string normalized = assetPath.Replace('\\', '/');
            if (!RealLookSetup.IsManagedTexturePath(normalized))
                return;

            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            RealLookSetup.ConfigureTextureImporter(importer, normalized);
        }
    }
}
