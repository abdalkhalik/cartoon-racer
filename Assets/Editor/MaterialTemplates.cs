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
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Dir))
                AssetDatabase.CreateFolder("Assets/Resources", "CRMats");

            Shader lit = Find("Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Standard");
            Shader unlit = Find("Universal Render Pipeline/Unlit", "Unlit/Color");
            Shader particle = Find("Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit");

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
