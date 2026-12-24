using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Idempotently configures texture importers under <c>Assets/Resources/CRReal/</c> and creates
    /// the pinned <c>Assets/Resources/CRMats/CR_SceneryReal.mat</c> template material so device
    /// builds keep <c>CartoonRacer/SceneryReal</c> and load photo arrays/sky with the right settings.
    /// </summary>
    public static class RealLookSetup
    {
        internal const string RealDir = "Assets/Resources/CRReal";
        const string MatsDir = "Assets/Resources/CRMats";
        const string SceneryRealMatPath = MatsDir + "/CR_SceneryReal.mat";
        const string SceneryRealShaderName = "CartoonRacer/SceneryReal";

        [MenuItem("Cartoon Racer/Ensure Real Look Assets", false, 15)]
        public static void Ensure()
        {
            bool savedAny = EnsureMaterialTemplate();

            if (AssetDatabase.IsValidFolder(RealDir))
            {
                string[] guids = AssetDatabase.FindAssets("", new[] { RealDir });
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
            }

            if (savedAny)
                AssetDatabase.SaveAssets();
        }

        static bool EnsureMaterialTemplate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(MatsDir))
                AssetDatabase.CreateFolder("Assets/Resources", "CRMats");

            Shader shader = Shader.Find(SceneryRealShaderName);
            if (shader == null)
            {
                Debug.LogWarning("[RealLookSetup] Shader not found: " + SceneryRealShaderName);
                return false;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(SceneryRealMatPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "CR_SceneryReal" };
                mat.enableInstancing = true;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_RoadMode")) mat.SetFloat("_RoadMode", 0f);
                if (mat.HasProperty("_WorldLayer")) mat.SetFloat("_WorldLayer", 0f);
                if (mat.HasProperty("_WorldTile")) mat.SetFloat("_WorldTile", 3f);
                if (mat.HasProperty("_NormalStrength")) mat.SetFloat("_NormalStrength", 1f);
                if (mat.HasProperty("_MacroStrength")) mat.SetFloat("_MacroStrength", 1f);
                AssetDatabase.CreateAsset(mat, SceneryRealMatPath);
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

            string stem = Path.GetFileNameWithoutExtension(assetPath);
            if (string.IsNullOrEmpty(stem))
                return false;

            if (string.Equals(stem, "RealSurfaces_Color", StringComparison.OrdinalIgnoreCase))
                return ConfigureSurfaceArray(importer, sRGB: true);

            if (string.Equals(stem, "RealSurfaces_Detail", StringComparison.OrdinalIgnoreCase))
                return ConfigureSurfaceArray(importer, sRGB: false);

            if (string.Equals(stem, "RealSky_Afternoon", StringComparison.OrdinalIgnoreCase))
                return ConfigureSkyTexture(importer);

            if (stem.EndsWith("_SkinN", StringComparison.OrdinalIgnoreCase))
                return ConfigureSkinDetailTexture(importer);

            if (stem.EndsWith("_Skin", StringComparison.OrdinalIgnoreCase))
                return ConfigureSkinTexture(importer);

            return false;
        }

        static bool ConfigureSurfaceArray(TextureImporter importer, bool sRGB)
        {
            bool dirty = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.textureShape != TextureImporterShape.Texture2DArray
                || settings.flipbookColumns != 4
                || settings.flipbookRows != 4)
            {
                settings.textureShape = TextureImporterShape.Texture2DArray;
                settings.flipbookColumns = 4;
                settings.flipbookRows = 4;
                importer.SetTextureSettings(settings);
                dirty = true;
            }

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.sRGBTexture != sRGB) { importer.sRGBTexture = sRGB; dirty = true; }
            if (importer.maxTextureSize != 4096) { importer.maxTextureSize = 4096; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter) { importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter; dirty = true; }
            if (importer.wrapModeU != TextureWrapMode.Repeat) { importer.wrapModeU = TextureWrapMode.Repeat; dirty = true; }
            if (importer.wrapModeV != TextureWrapMode.Repeat) { importer.wrapModeV = TextureWrapMode.Repeat; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 4096, TextureImporterFormat.ASTC_6x6)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 4096, TextureImporterFormat.BC7)) dirty = true;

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

            if (EnsurePlatform(importer, "Android", 4096, TextureImporterFormat.ASTC_6x6)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 4096, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool ConfigureSkinDetailTexture(TextureImporter importer)
        {
            bool dirty = false;

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (importer.sRGBTexture) { importer.sRGBTexture = false; dirty = true; }
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 2048, TextureImporterFormat.ASTC_6x6)) dirty = true;
            if (EnsurePlatform(importer, "Standalone", 2048, TextureImporterFormat.BC7)) dirty = true;

            return dirty;
        }

        static bool ConfigureSkinTexture(TextureImporter importer)
        {
            bool dirty = false;

            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
            if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (importer.isReadable) { importer.isReadable = false; dirty = true; }

            if (EnsurePlatform(importer, "Android", 2048, TextureImporterFormat.ASTC_6x6)) dirty = true;

            return dirty;
        }

        static bool EnsurePlatform(TextureImporter importer, string platform, int maxSize, TextureImporterFormat format)
        {
            TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platform);
            bool changed = false;
            if (ps.name != platform) { ps.name = platform; changed = true; }
            if (!ps.overridden) { ps.overridden = true; changed = true; }
            if (ps.maxTextureSize != maxSize) { ps.maxTextureSize = maxSize; changed = true; }
            if (ps.format != format) { ps.format = format; changed = true; }
            if (changed) importer.SetPlatformTextureSettings(ps);
            return changed;
        }
    }

    /// <summary>
    /// Applies real-look texture import settings on first import for assets under
    /// <c>Assets/Resources/CRReal/</c> so fresh imports are right the first time.
    /// </summary>
    sealed class RealLookTexturePostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith(RealLookSetup.RealDir + "/", StringComparison.OrdinalIgnoreCase))
                return;

            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            RealLookSetup.ConfigureTextureImporter(importer, normalized);
        }
    }
}
