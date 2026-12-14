using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Bright, saturated cartoon colours used everywhere in the game.</summary>
    public static class Palette
    {
        public static readonly Color Sky = new Color(0.42f, 0.78f, 1.00f);
        public static readonly Color Grass = new Color(0.44f, 0.83f, 0.36f);
        public static readonly Color GrassDark = new Color(0.30f, 0.66f, 0.26f);
        public static readonly Color Road = new Color(0.34f, 0.35f, 0.42f);
        public static readonly Color RoadEdge = new Color(0.98f, 0.98f, 1.00f);
        public static readonly Color Curb = new Color(0.95f, 0.25f, 0.28f);
        public static readonly Color Tyre = new Color(0.14f, 0.14f, 0.18f);
        public static readonly Color Rim = new Color(0.98f, 0.92f, 0.42f);
        public static readonly Color Glass = new Color(0.55f, 0.85f, 1.00f);
        public static readonly Color Headlight = new Color(1.00f, 0.97f, 0.75f);
        public static readonly Color Taillight = new Color(1.00f, 0.28f, 0.24f);
        public static readonly Color Chrome = new Color(0.85f, 0.87f, 0.92f);
        public static readonly Color Boost = new Color(0.35f, 0.85f, 1.00f);
        public static readonly Color Shield = new Color(0.45f, 0.90f, 1.00f);
        public static readonly Color Gold = new Color(1.00f, 0.82f, 0.20f);
        public static readonly Color Danger = new Color(1.00f, 0.35f, 0.20f);

        /// <summary>Body colours the player can pick between; index 0 is the default player car.</summary>
        public static readonly Color[] CarBody =
        {
            new Color(0.95f, 0.24f, 0.28f), // Rocket Red
            new Color(1.00f, 0.78f, 0.14f), // Banana Bolt
            new Color(0.25f, 0.62f, 0.98f), // Blue Comet
            new Color(0.42f, 0.85f, 0.35f), // Turbo Turtle
            new Color(0.78f, 0.38f, 0.95f), // Grape Gadget
            new Color(1.00f, 0.52f, 0.20f)  // Tangerine Tank
        };

        public static readonly string[] CarNames =
        {
            "Rocket Red",
            "Banana Bolt",
            "Blue Comet",
            "Turbo Turtle",
            "Grape Gadget",
            "Tangerine Tank"
        };

        public static Color BodyColor(int index)
        {
            if (CarBody.Length == 0) return Color.red;
            return CarBody[((index % CarBody.Length) + CarBody.Length) % CarBody.Length];
        }

        public static string CarName(int index)
        {
            if (CarNames.Length == 0) return "Racer";
            return CarNames[((index % CarNames.Length) + CarNames.Length) % CarNames.Length];
        }

        /// <summary>A slightly darker shade of the supplied colour, used for trim and shadows.</summary>
        public static Color Darker(Color c, float amount = 0.25f)
        {
            return new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount), c.a);
        }

        public static Color Lighter(Color c, float amount = 0.25f)
        {
            return new Color(
                Mathf.Lerp(c.r, 1f, amount),
                Mathf.Lerp(c.g, 1f, amount),
                Mathf.Lerp(c.b, 1f, amount),
                c.a);
        }
    }

    /// <summary>
    /// Creates and caches the runtime materials for the game. Everything in Cartoon Racer is built
    /// from primitives and procedural meshes, so there are no material assets to author by hand.
    /// </summary>
    public static class MatFactory
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader _lit;
        static Shader _unlit;
        static Shader _scenery;

        static Shader Lit
        {
            get
            {
                if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (_lit == null) _lit = Shader.Find("Standard");
                if (_lit == null) _lit = Shader.Find("Diffuse");
                return _lit;
            }
        }

        static Shader Unlit
        {
            get
            {
                if (_unlit == null) _unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (_unlit == null) _unlit = Shader.Find("Unlit/Color");
                if (_unlit == null) _unlit = Lit;
                return _unlit;
            }
        }

        static Shader SceneryShader
        {
            get
            {
                if (_scenery == null) _scenery = Shader.Find("CartoonRacer/SceneryLit");
                if (_scenery == null) _scenery = Lit;
                return _scenery;
            }
        }

        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_UnlitColor")) m.SetColor("_UnlitColor", c);
        }

        /// <summary>
        /// Clones a template material asset from Resources when one exists, falling back to the
        /// given shader. Device builds strip shader variants that no built material references, so
        /// runtime-created materials MUST start from these templates to render outside the editor.
        /// </summary>
        static Material FromTemplate(string templateName, Shader fallback)
        {
            var template = Resources.Load<Material>("CRMats/" + templateName);
            if (template != null) return new Material(template);
            return new Material(fallback);
        }

        /// <summary>Opaque, slightly glossy plastic look — the workhorse cartoon material.</summary>
        public static Material Solid(Color c, float smoothness = 0.35f, float metallic = 0f)
        {
            string key = string.Format("S|{0:F3}|{1:F3}|{2:F3}|{3:F2}|{4:F2}", c.r, c.g, c.b, smoothness, metallic);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Lit", Lit);
            m.name = "CR_Solid";
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Cache[key] = m;
            return m;
        }

        /// <summary>Emissive material for headlights, neon trim and power-up boxes.</summary>
        public static Material Glow(Color c, float intensity = 2.5f)
        {
            string key = string.Format("G|{0:F3}|{1:F3}|{2:F3}|{3:F2}", c.r, c.g, c.b, intensity);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Lit_Emissive", Lit);
            m.name = "CR_Glow";
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            Cache[key] = m;
            return m;
        }

        /// <summary>Transparent material for windows, shields and slow-zone puddles.</summary>
        public static Material Glass(Color c, float alpha = 0.45f)
        {
            string key = string.Format("T|{0:F3}|{1:F3}|{2:F3}|{3:F2}", c.r, c.g, c.b, alpha);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var col = new Color(c.r, c.g, c.b, alpha);
            var m = FromTemplate("CR_Lit_Transparent", Lit);
            m.name = "CR_Glass";
            SetColor(m, col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f);

            // URP transparent setup (harmless on the Standard fallback).
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 3f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Cache[key] = m;
            return m;
        }

        /// <summary>Flat colour that ignores lighting — used for particles and UI-ish world bits.</summary>
        public static Material Flat(Color c)
        {
            string key = string.Format("F|{0:F3}|{1:F3}|{2:F3}|{3:F3}", c.r, c.g, c.b, c.a);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Unlit", Unlit);
            m.name = "CR_Flat";
            SetColor(m, c);
            Cache[key] = m;
            return m;
        }

        /// <summary>Additive particle material for sparks, flames and confetti glints.</summary>
        public static Material Particle(Color c)
        {
            string key = string.Format("P|{0:F3}|{1:F3}|{2:F3}", c.r, c.g, c.b);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s == null) s = Unlit;

            var m = FromTemplate("CR_Particle", s);
            m.name = "CR_Particle";
            SetColor(m, c);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 1f); // additive
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Cache[key] = m;
            return m;
        }

        /// <summary>Opaque vertex-coloured scenery material (wrap diffuse, shadows, SSAO, instancing).</summary>
        public static Material Scenery(Color tint, float noise = 0f)
        {
            string key = string.Format("SC|{0:F3}|{1:F3}|{2:F3}|{3:F3}", tint.r, tint.g, tint.b, noise);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Scenery", SceneryShader);
            m.name = "CR_Scenery";
            m.enableInstancing = true;
            SetColor(m, tint);
            if (m.HasProperty("_NoiseStrength")) m.SetFloat("_NoiseStrength", noise);
            if (m.HasProperty("_NoiseScale")) m.SetFloat("_NoiseScale", 0.055f);
            Cache[key] = m;
            return m;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
