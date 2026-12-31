using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Creates the template material assets MatFactory clones at runtime. The game builds every
    /// material in code, and Unity strips shader variants that no built material asset uses — on
    /// device that meant the world rendered nothing. These assets pin the variants into the build.
    /// </summary>
    public static class MaterialTemplates
    {
        const string Dir = "Assets/Resources/CRMats";

        [MenuItem("Cartoon Racer/Create Material Templates", false, 10)]
        public static void EnsureTemplates()
        {
            EnsureBaseTemplates();
            RealLookSetup.Ensure();
            AssetDatabase.SaveAssets();
        }

        // LookSetup.EnsureAssets also calls RealLookSetup.Ensure. Running both menu
        // commands back to back can reimport every surface and vehicle skin twice.
        internal static void PrepareForBuild()
        {
            EnsureBaseTemplates();
            LookSetup.EnsureAssets();
        }

        static void EnsureBaseTemplates()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Dir))
                AssetDatabase.CreateFolder("Assets/Resources", "CRMats");

            Shader lit = Find("Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Standard");
            Shader unlit = Find("Universal Render Pipeline/Unlit", "Unlit/Color");
            Shader particle = Find("Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit");
            Shader crafted = Find("CartoonRacer/Crafted", "Universal Render Pipeline/Lit", "Standard");
            Shader scenery = Find("CartoonRacer/SceneryLit", "Universal Render Pipeline/Lit", "Standard");
            Shader trackSurface = Find("CartoonRacer/TrackSurface", "Universal Render Pipeline/Lit", "Standard");

            Make("CR_Lit", lit, null);

            Make("CR_Lit_Emissive", lit, m =>
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });

            Make("CR_Lit_Transparent", lit, m =>
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            });

            Make("CR_Unlit", unlit, null);

            Make("CR_Particle", particle, m =>
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 1f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            });

            // Pins the variant that fades out right in front of the camera. Without it a shockwave ring
            // or a puff of smoke lies over the whole screen as a flat sheet.
            Make("CR_ParticleFade", particle, m =>
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 1f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                if (m.HasProperty("_CameraFadingEnabled")) m.SetFloat("_CameraFadingEnabled", 1f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_FADING_ON");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            });

            Make("CR_Crafted", crafted, m =>
            {
                if (m.HasProperty("_PaintColor")) m.SetColor("_PaintColor", Color.white);
                if (m.HasProperty("_IsGlass")) m.SetFloat("_IsGlass", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
                m.DisableKeyword("_CRAFTED_GLASS");
            });

            Make("CR_CraftedGlass", crafted, m =>
            {
                if (m.HasProperty("_IsGlass")) m.SetFloat("_IsGlass", 1f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_CRAFTED_GLASS");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("DepthNormals", false);
            });

            Make("CR_TrackSurface", trackSurface, m =>
            {
                m.enableInstancing = true;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.36f, 0.37f, 0.40f, 1f));
                if (m.HasProperty("_SecondaryColor")) m.SetColor("_SecondaryColor", new Color(0.45f, 0.44f, 0.38f, 1f));
                if (m.HasProperty("_SurfaceKind")) m.SetFloat("_SurfaceKind", 0f);
                if (m.HasProperty("_HasRoadUV")) m.SetFloat("_HasRoadUV", 1f);
                m.DisableKeyword("_CR_RICH");
            });

            // Pins the _CR_RICH shader keyword variant so device builds never strip Best-tier surface detail.
            Make("CR_TrackSurface_Rich", trackSurface, m =>
            {
                m.enableInstancing = true;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.36f, 0.37f, 0.40f, 1f));
                if (m.HasProperty("_SecondaryColor")) m.SetColor("_SecondaryColor", new Color(0.45f, 0.44f, 0.38f, 1f));
                if (m.HasProperty("_SurfaceKind")) m.SetFloat("_SurfaceKind", 0f);
                if (m.HasProperty("_HasRoadUV")) m.SetFloat("_HasRoadUV", 1f);
                m.EnableKeyword("_CR_RICH");
            });

            // Pins SceneryLit (base + _CR_RICH foliage variant) so device builds never strip Best-tier leaf detail.
            Make("CR_Scenery", scenery, m =>
            {
                m.enableInstancing = true;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_NoiseScale")) m.SetFloat("_NoiseScale", 0.055f);
                if (m.HasProperty("_NoiseStrength")) m.SetFloat("_NoiseStrength", 0f);
                m.DisableKeyword("_CR_RICH");
            });

            Make("CR_Scenery_Rich", scenery, m =>
            {
                m.enableInstancing = true;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_NoiseScale")) m.SetFloat("_NoiseScale", 0.055f);
                if (m.HasProperty("_NoiseStrength")) m.SetFloat("_NoiseStrength", 0f);
                m.EnableKeyword("_CR_RICH");
            });

            AssetDatabase.SaveAssets();
            Debug.Log("[MaterialTemplates] Templates ready in " + Dir);
        }

        static Shader Find(params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                var s = Shader.Find(names[i]);
                if (s != null) return s;
            }
            return null;
        }

        static void Make(string name, Shader shader, System.Action<Material> configure)
        {
            if (shader == null)
            {
                Debug.LogWarning("[MaterialTemplates] No shader for " + name);
                return;
            }

            string path = Dir + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var m = new Material(shader) { name = name };
            if (configure != null) configure(m);
            AssetDatabase.CreateAsset(m, path);
        }
    }
}
