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
        /// <summary>Destroys every cached runtime material while the graphics device is still alive.</summary>
        internal static void ReleaseCachedMaterials()
        {
            foreach (var m in Cache.Values)
                if (m != null) Object.DestroyImmediate(m);
            Cache.Clear();
        }
        static Shader _lit;
        static Shader _unlit;
        static Shader _scenery;
        static Shader _particle;
        static Shader _crafted;
        static Shader _trackSurface;
        static Shader _groundReal;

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

        static Shader ParticleShader
        {
            get
            {
                if (_particle == null) _particle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (_particle == null) _particle = Shader.Find("Particles/Standard Unlit");
                if (_particle == null) _particle = Unlit;
                return _particle;
            }
        }

        static Shader CraftedShader
        {
            get
            {
                if (_crafted == null) _crafted = Shader.Find("CartoonRacer/Crafted");
                if (_crafted == null) _crafted = Lit;
                return _crafted;
            }
        }

        static Shader TrackSurfaceShader
        {
            get
            {
                if (_trackSurface == null) _trackSurface = Shader.Find("CartoonRacer/TrackSurface");
                if (_trackSurface == null) _trackSurface = Lit;
                return _trackSurface;
            }
        }

        static Shader GroundRealShader
        {
            get
            {
                if (_groundReal == null) _groundReal = Shader.Find("CartoonRacer/GroundReal");
                if (_groundReal == null) _groundReal = TrackSurfaceShader;
                return _groundReal;
            }
        }

        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_UnlitColor")) m.SetColor("_UnlitColor", c);
        }

        static void SetTexture(Material m, Texture2D tex)
        {
            if (tex == null) return;
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetTextureOffset("_BaseMap", Vector2.zero);
            }
            if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", tex);
                m.SetTextureScale("_MainTex", Vector2.one);
                m.SetTextureOffset("_MainTex", Vector2.zero);
            }
            m.mainTexture = tex;
        }

        static void ConfigureParticleMaterial(Material m, Texture2D tex, Color tint, bool additive, bool doubleSided, int queueOffset, bool enableFading,
                                              float camNear = 1.0f, float camFar = 3.5f, int cullOverride = -1)
        {
            SetColor(m, tint);
            SetTexture(m, tex);

            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", additive ? 2f : 0f);
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", additive ? 4f : 2f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)(additive
                ? UnityEngine.Rendering.BlendMode.One
                : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)(additive
                ? UnityEngine.Rendering.BlendMode.One
                : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull"))
            {
                if (cullOverride >= 0) m.SetFloat("_Cull", (float)cullOverride);
                else if (doubleSided) m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            }

            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHAMODULATE_ON");
            m.DisableKeyword("_COLOROVERLAY_ON");
            m.DisableKeyword("_COLORCOLOR_ON");
            m.DisableKeyword("_COLORADDSUBDIFF_ON");
            m.DisableKeyword("_DISTORTION_ON");

            if (enableFading)
            {
                const float softNear = 0.0f;
                const float softFar = 0.6f;
                float fadeSpan = Mathf.Max(0.1f, camFar - camNear);

                if (m.HasProperty("_CameraFadingEnabled")) m.SetFloat("_CameraFadingEnabled", 1f);
                if (m.HasProperty("_CameraNearFadeDistance")) m.SetFloat("_CameraNearFadeDistance", camNear);
                if (m.HasProperty("_CameraFarFadeDistance")) m.SetFloat("_CameraFarFadeDistance", camFar);
                if (m.HasProperty("_CameraFadeParams"))
                    m.SetVector("_CameraFadeParams", new Vector4(camNear, 1f / fadeSpan, 0f, 0f));
                m.EnableKeyword("_FADING_ON");

                if (m.HasProperty("_SoftParticlesEnabled"))
                {
                    m.SetFloat("_SoftParticlesEnabled", 1f);
                    if (m.HasProperty("_SoftParticlesNearFadeDistance")) m.SetFloat("_SoftParticlesNearFadeDistance", softNear);
                    if (m.HasProperty("_SoftParticlesFarFadeDistance")) m.SetFloat("_SoftParticlesFarFadeDistance", softFar);
                    if (m.HasProperty("_SoftParticleFadeParams"))
                        m.SetVector("_SoftParticleFadeParams", new Vector4(softNear, 1f / (softFar - softNear), 0f, 0f));
                    m.EnableKeyword("_SOFTPARTICLES_ON");
                }
                else
                {
                    m.DisableKeyword("_SOFTPARTICLES_ON");
                }
            }
            else
            {
                if (m.HasProperty("_CameraFadingEnabled")) m.SetFloat("_CameraFadingEnabled", 0f);
                if (m.HasProperty("_SoftParticlesEnabled")) m.SetFloat("_SoftParticlesEnabled", 0f);
                m.DisableKeyword("_FADING_ON");
                m.DisableKeyword("_SOFTPARTICLES_ON");
            }

            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + queueOffset;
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
        public static Material Glass(Color c, float alpha = 0.45f, float smoothness = 0.85f)
        {
            string key = string.Format("T|{0:F3}|{1:F3}|{2:F3}|{3:F2}|{4:F2}", c.r, c.g, c.b, alpha, smoothness);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var col = new Color(c.r, c.g, c.b, alpha);
            var m = FromTemplate("CR_Lit_Transparent", Lit);
            m.name = "CR_Glass";
            SetColor(m, col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);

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

            var m = FromTemplate("CR_Particle", ParticleShader);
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

        /// <summary>Alpha-blended soft particle material for dust, smoke, powder, mud and flakes.</summary>
        public static Material ParticleAlpha(Texture2D texture)
        {
            return ParticleAlpha(texture, Color.white, 0);
        }

        /// <summary>Alpha-blended soft particle material with custom tint, queue offset and culling mode.</summary>
        public static Material ParticleAlpha(Texture2D texture, Color tint, int queueOffset = 0, bool doubleSided = false)
        {
            string texId = texture != null ? texture.GetEntityId().ToString() : "0";
            string key = string.Format("PA|{0}|{1:F3}|{2:F3}|{3:F3}|{4:F3}|{5}|{6}",
                texId, tint.r, tint.g, tint.b, tint.a, queueOffset, doubleSided ? 1 : 0);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Particle", ParticleShader);
            m.name = "CR_ParticleAlpha";
            ConfigureParticleMaterial(m, texture, tint, false, doubleSided, queueOffset, true);
            Cache[key] = m;
            return m;
        }

        /// <summary>Additive textured particle material for sparks, boost flames and sparkles.</summary>
        public static Material ParticleAdditive(Texture2D texture)
        {
            return ParticleAdditive(texture, Color.white, 5);
        }

        /// <summary>Additive textured particle material with custom tint, queue offset and culling mode.</summary>
        public static Material ParticleAdditive(Texture2D texture, Color tint, int queueOffset = 5, bool doubleSided = false)
        {
            string texId = texture != null ? texture.GetEntityId().ToString() : "0";
            string key = string.Format("PAdd|{0}|{1:F3}|{2:F3}|{3:F3}|{4:F3}|{5}|{6}",
                texId, tint.r, tint.g, tint.b, tint.a, queueOffset, doubleSided ? 1 : 0);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Particle", ParticleShader);
            m.name = "CR_ParticleAdditive";
            ConfigureParticleMaterial(m, texture, tint, true, doubleSided, queueOffset, true);
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Camera-faded transparent surface material built on the safe particle template so power-up
        /// rings, shields, portals, slicks and afterimages never wash the screen at close range.
        /// </summary>
        public static Material TransparentSurface(Texture2D texture, Color tint, bool additive = false,
                                                  bool doubleSided = false, int queueOffset = 0,
                                                  float camNear = 1.8f, float camFar = 3.5f,
                                                  UnityEngine.Rendering.CullMode cullMode = UnityEngine.Rendering.CullMode.Back)
        {
            Texture2D tex = texture != null ? texture : Texture2D.whiteTexture;
            int cull = doubleSided ? (int)UnityEngine.Rendering.CullMode.Off : (int)cullMode;
            string texId = tex.GetEntityId().ToString();
            string key = string.Format("TS|{0}|{1:F3}|{2:F3}|{3:F3}|{4:F3}|{5}|{6}|{7}|{8:F2}|{9:F2}",
                texId, tint.r, tint.g, tint.b, tint.a, additive ? 1 : 0, cull, queueOffset, camNear, camFar);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Particle", ParticleShader);
            m.name = additive ? "CR_TransparentAdd" : "CR_TransparentAlpha";
            ConfigureParticleMaterial(m, tex, tint, additive, doubleSided, queueOffset, true, camNear, camFar, cull);
            Cache[key] = m;
            return m;
        }

        /// <summary>Soft spectral translucent body material for Ghost mode in Balanced and Best.</summary>
        public static Material GhostBody(Color bodyColor)
        {
            Color spectral = Color.Lerp(bodyColor, new Color(0.72f, 0.95f, 1.00f), 0.42f);
            return Glass(spectral, 0.34f);
        }

        /// <summary>Alpha-blended unlit vertex-coloured material for pooled tyre skid marks.</summary>
        public static Material SkidMark(Texture2D texture)
        {
            string texId = texture != null ? texture.GetEntityId().ToString() : "0";
            string key = "SKID|" + texId;
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Particle", ParticleShader);
            m.name = "CR_SkidMark";
            ConfigureParticleMaterial(m, texture, Color.white, false, true, -10, false);
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Opaque vertex-coloured scenery material (wrap diffuse, shadows, SSAO, instancing).
        /// Returns <see cref="RealLook.Surface"/> for white tint while <see cref="SceneryMeshBuilder.BakeSurfaces"/>
        /// is active, keeping real and classic cache entries strictly separate.
        /// </summary>
        public static Material Scenery(Color tint, float noise = 0f)
        {
            bool realBake = SceneryMeshBuilder.BakeSurfaces && RealLook.Enabled && LookSettings.Current != LookTier.Classic;
            if (realBake && tint.r >= 0.99f && tint.g >= 0.99f && tint.b >= 0.99f)
                return RealLook.Surface();

            string key = string.Format("SC|{0}|{1:F3}|{2:F3}|{3:F3}|{4:F3}",
                realBake ? "R" : "C", tint.r, tint.g, tint.b, noise);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            if (realBake)
            {
                Material baseReal = RealLook.Surface();
                var rm = baseReal != null ? new Material(baseReal) : FromTemplate("CR_SceneryReal", SceneryShader);
                rm.name = "CR_SceneryReal_Tint";
                rm.enableInstancing = true;
                SetColor(rm, tint);
                Cache[key] = rm;
                return rm;
            }

            var m = FromTemplate("CR_Scenery", SceneryShader);
            m.name = "CR_Scenery";
            m.enableInstancing = true;
            SetColor(m, tint);
            if (m.HasProperty("_NoiseStrength")) m.SetFloat("_NoiseStrength", noise);
            if (m.HasProperty("_NoiseScale")) m.SetFloat("_NoiseScale", 0.055f);
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Opaque crafted mesh material (vertex-colour albedo, smoothness/metallic/AO, paint-mask tint).
        /// Cloned from <c>CRMats/CR_Crafted</c> and cached by paint colour.
        /// </summary>
        public static Material Crafted(Color paint)
        {
            string key = string.Format("CR|{0:F3}|{1:F3}|{2:F3}", paint.r, paint.g, paint.b);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Crafted", CraftedShader);
            m.name = "CR_Crafted";
            if (m.HasProperty("_PaintColor")) m.SetColor("_PaintColor", paint);
            if (m.HasProperty("_IsGlass")) m.SetFloat("_IsGlass", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_CRAFTED_GLASS");
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Opaque crafted mesh material for a specific <see cref="CraftedAsset"/>.
        /// Version 1 assets reuse <see cref="Crafted(Color)"/> unchanged; version 2 assets enable
        /// real-look surface detail and bind <c>Resources/CRReal/&lt;baseName&gt;_Skin</c> when present.
        /// </summary>
        public static Material Crafted(Color paint, CraftedAsset asset)
        {
            if (asset == null || asset.Version < 2)
                return Crafted(paint);

            string baseName = asset.Name ?? string.Empty;
            if (baseName.EndsWith("_hi", System.StringComparison.OrdinalIgnoreCase) ||
                baseName.EndsWith("_lo", System.StringComparison.OrdinalIgnoreCase))
                baseName = baseName.Substring(0, baseName.Length - 3);

            string skinPath = string.IsNullOrEmpty(baseName) ? string.Empty : ("CRReal/" + baseName + "_Skin");
            string key = string.Format("CR2|{0:F3}|{1:F3}|{2:F3}|{3}", paint.r, paint.g, paint.b, skinPath);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_Crafted", CraftedShader);
            m.name = "CR_Crafted_Real";
            if (m.HasProperty("_PaintColor")) m.SetColor("_PaintColor", paint);
            if (m.HasProperty("_IsGlass")) m.SetFloat("_IsGlass", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_CRAFTED_GLASS");

            if (m.HasProperty("_RealDetail")) m.SetFloat("_RealDetail", 1f);
            if (!string.IsNullOrEmpty(skinPath) && m.HasProperty("_SkinTex"))
            {
                Texture2D skin = Resources.Load<Texture2D>(skinPath);
                if (skin != null) m.SetTexture("_SkinTex", skin);
            }
            if (m.HasProperty("_SkinNTex"))
            {
                Texture2D skinN = !string.IsNullOrEmpty(skinPath) ? Resources.Load<Texture2D>(skinPath + "N") : null;
                m.SetTexture("_SkinNTex", skinN != null ? skinN : Texture2D.linearGrayTexture);
            }

            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Transparent crafted glass material (dark tint, strong Fresnel reflection) for visors,
        /// goggles and canopies. Cloned from <c>CRMats/CR_CraftedGlass</c> and cached.
        /// </summary>
        public static Material CraftedGlass()
        {
            const string key = "CRG";
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_CraftedGlass", CraftedShader);
            m.name = "CR_CraftedGlass";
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
            Cache[key] = m;
            return m;
        }

        /// <summary>Procedural road and ground surface flavours supported by <c>CartoonRacer/TrackSurface</c>.</summary>
        public enum TrackSurfaceKind
        {
            Asphalt = 0,
            CityAsphalt = 1,
            Dirt = 2,
            Sand = 3,
            Snow = 4,
            Ice = 5,
            Grass = 6,
            Cloud = 7,
            Rock = 8,
            Paint = 9
        }

        /// <summary>Selects the TrackSurface kind for a track's driving road ribbon.</summary>
        public static TrackSurfaceKind RoadKindFor(TrackDefinition def)
        {
            if (def == null) return TrackSurfaceKind.Asphalt;
            if (def.Vehicle == VehicleType.Plane || def.Surface == SurfaceType.Cloud)
                return TrackSurfaceKind.Cloud;

            switch (def.Surface)
            {
                case SurfaceType.Ice:
                    return TrackSurfaceKind.Ice;
                case SurfaceType.Snow:
                    return TrackSurfaceKind.Snow;
                case SurfaceType.Sand:
                    return TrackSurfaceKind.Sand;
                case SurfaceType.Grass:
                    return TrackSurfaceKind.Grass;
                case SurfaceType.Rock:
                    return TrackSurfaceKind.Rock;
                case SurfaceType.Dirt:
                case SurfaceType.Mud:
                case SurfaceType.Gravel:
                    return TrackSurfaceKind.Dirt;
                case SurfaceType.Metal:
                    return TrackSurfaceKind.CityAsphalt;
                default:
                    if (def.Theme == TrackTheme.NeonCity || def.Theme == TrackTheme.RobotFactory)
                        return TrackSurfaceKind.CityAsphalt;
                    return TrackSurfaceKind.Asphalt;
            }
        }

        /// <summary>Selects the TrackSurface kind for a track's surrounding ground or shoulders.</summary>
        public static TrackSurfaceKind GroundKindFor(TrackDefinition def)
        {
            if (def == null) return TrackSurfaceKind.Grass;
            if (def.Vehicle == VehicleType.Plane) return TrackSurfaceKind.Cloud;

            switch (def.Theme)
            {
                case TrackTheme.Glacier:
                    return TrackSurfaceKind.Snow;
                case TrackTheme.Dunes:
                case TrackTheme.Beach:
                    return TrackSurfaceKind.Sand;
                case TrackTheme.Volcano:
                case TrackTheme.Mine:
                case TrackTheme.Mesa:
                    return TrackSurfaceKind.Rock;
                case TrackTheme.NeonCity:
                case TrackTheme.RobotFactory:
                    return TrackSurfaceKind.CityAsphalt;
                case TrackTheme.CandyCanyon:
                case TrackTheme.Riverside:
                    return TrackSurfaceKind.Dirt;
                default:
                    return TrackSurfaceKind.Grass;
            }
        }

        static float DefaultSurfaceSmoothness(TrackSurfaceKind kind)
        {
            switch (kind)
            {
                case TrackSurfaceKind.CityAsphalt: return 0.32f;
                case TrackSurfaceKind.Dirt:        return 0.12f;
                case TrackSurfaceKind.Sand:        return 0.10f;
                case TrackSurfaceKind.Snow:        return 0.26f;
                case TrackSurfaceKind.Ice:         return 0.86f;
                case TrackSurfaceKind.Grass:       return 0.14f;
                case TrackSurfaceKind.Cloud:       return 0.06f;
                case TrackSurfaceKind.Rock:        return 0.16f;
                case TrackSurfaceKind.Paint:       return 0.26f;
                default:                           return 0.24f;
            }
        }

        /// <summary>
        /// Procedural texture-free surface material backed by <c>CRMats/CR_TrackSurface</c>
        /// (<c>CartoonRacer/TrackSurface</c>). Colours come from the track palette so every world
        /// keeps its own character while gaining grain, tyre wear, puddles and snow cover.
        /// </summary>
        public static Material TrackSurface(TrackSurfaceKind kind, Color baseColor, Color secondaryColor,
                                            Color accentColor, bool hasRoadUV = true,
                                            float smoothness = -1f, float metallic = 0f,
                                            float wetResponse = 1f, float snowResponse = 1f)
        {
            float sm = smoothness >= 0f ? smoothness : DefaultSurfaceSmoothness(kind);
            string key = string.Format("TSF|{0}|{1:F3},{2:F3},{3:F3}|{4:F3},{5:F3},{6:F3}|{7:F3},{8:F3},{9:F3}|{10}|{11:F2}|{12:F2}|{13:F2}|{14:F2}",
                (int)kind,
                baseColor.r, baseColor.g, baseColor.b,
                secondaryColor.r, secondaryColor.g, secondaryColor.b,
                accentColor.r, accentColor.g, accentColor.b,
                hasRoadUV ? 1 : 0, sm, metallic, wetResponse, snowResponse);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_TrackSurface", TrackSurfaceShader);
            m.name = "CR_TrackSurface_" + kind;
            m.enableInstancing = true;
            SetColor(m, baseColor);
            if (m.HasProperty("_SecondaryColor")) m.SetColor("_SecondaryColor", secondaryColor);
            if (m.HasProperty("_AccentColor")) m.SetColor("_AccentColor", accentColor);
            if (m.HasProperty("_SurfaceKind")) m.SetFloat("_SurfaceKind", (float)kind);
            if (m.HasProperty("_HasRoadUV")) m.SetFloat("_HasRoadUV", hasRoadUV ? 1f : 0f);
            if (m.HasProperty("_UseVertexColor")) m.SetFloat("_UseVertexColor", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_WetResponse")) m.SetFloat("_WetResponse", wetResponse);
            if (m.HasProperty("_SnowResponse")) m.SetFloat("_SnowResponse", snowResponse);
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Builds the road material for a track definition: <c>CartoonRacer/GroundReal</c> (or
        /// <see cref="RealLook.Road"/> for Riverside) on ready land worlds, and
        /// <c>CartoonRacer/TrackSurface</c> otherwise.
        /// </summary>
        public static Material TrackRoad(TrackDefinition def)
        {
            if (def == null) return Solid(Palette.Road, 0.18f);
            bool sky = def.Vehicle == VehicleType.Plane;

            if (!sky && !def.Vehicle.IsWater() && RealLook.ActiveFor(def))
            {
                if (def.Theme == TrackTheme.Riverside)
                    return RealLook.Road();

                string key = string.Format("TRD|R|{0}|{1}|{2}", (int)def.Theme, (int)def.Surface, def.Name ?? string.Empty);
                Material cached;
                if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

                var m = FromTemplate("CR_GroundReal", GroundRealShader);
                m.name = "CR_GroundReal_Road_" + def.Theme;
                m.enableInstancing = true;
                RealRoad.ApplyRoadMaterialProps(m, def);
                Cache[key] = m;
                return m;
            }

            TrackSurfaceKind kind = RoadKindFor(def);
            Color baseCol = sky ? new Color(0.96f, 0.97f, 1f) : def.Road;
            Color edgeCol = sky ? new Color(0.90f, 0.94f, 1f) : def.Ground;
            Color accentCol = def.DecorB;
            float metallic = def.Surface == SurfaceType.Metal ? 0.24f : 0f;
            float wetResp = kind == TrackSurfaceKind.Cloud ? 0f
                          : def.Theme == TrackTheme.Mine ? 0.25f
                          : kind == TrackSurfaceKind.Ice ? 0.45f : 1f;
            float snowResp = (kind == TrackSurfaceKind.Cloud || def.Theme == TrackTheme.Mine || def.Theme == TrackTheme.Volcano)
                           ? 0f
                           : (kind == TrackSurfaceKind.Ice ? 0.35f : 1f);

            return TrackSurface(kind, baseCol, edgeCol, accentCol, true, -1f, metallic, wetResp, snowResp);
        }

        /// <summary>
        /// Builds the ground/shoulder surface material for a track definition: real terrain material
        /// for ready land worlds, and <c>CartoonRacer/TrackSurface</c> otherwise.
        /// </summary>
        public static Material TrackGround(TrackDefinition def)
        {
            if (def == null) return Solid(Palette.Grass, 0.1f);
            bool sky = def.Vehicle == VehicleType.Plane;
            bool water = def.Vehicle.IsWater();
            if (water)
                return Solid(Palette.Darker(def.Road, 0.15f), 0.65f);

            if (!sky && RealLook.ActiveFor(def))
                return TrackTerrainSurface(def);

            TrackSurfaceKind kind = GroundKindFor(def);
            Color baseCol = sky ? new Color(0.94f, 0.96f, 1f) : def.Ground;
            Color secCol = sky ? new Color(0.86f, 0.91f, 0.98f) : def.GroundAlt;
            Color accentCol = def.DecorA;
            float wetResp = kind == TrackSurfaceKind.Cloud ? 0f : (def.Theme == TrackTheme.Mine ? 0.25f : 1f);
            float snowResp = (kind == TrackSurfaceKind.Cloud || def.Theme == TrackTheme.Mine || def.Theme == TrackTheme.Volcano) ? 0f : 1f;

            return TrackSurface(kind, baseCol, secCol, accentCol, false, -1f, 0f, wetResp, snowResp);
        }

        /// <summary>
        /// Painted road markings (edge lines, centre dashes) and curbs via <c>CartoonRacer/TrackSurface</c>
        /// (clean solid white/curb paint under <c>_CR_LIGHT</c> on Light tier, weathered chipped paint in real look).
        /// </summary>
        public static Material TrackPaint(TrackDefinition def, Color paintColor, bool isCurb = false)
        {
            float classicSmooth = isCurb ? 0.25f : 0.3f;
            if (def == null || def.Vehicle == VehicleType.Plane || def.Vehicle.IsWater())
                return Solid(paintColor, classicSmooth);

            bool real = RealLook.ActiveFor(def);
            Color col = paintColor;
            Color underCol = isCurb ? Palette.Darker(def.Road, 0.12f) : def.Road;
            float wetResp = def.Theme == TrackTheme.Mine ? 0.25f : 1f;
            float snowResp = (def.Theme == TrackTheme.Mine || def.Theme == TrackTheme.Volcano) ? 0f : 1f;
            float wear = isCurb ? 0.95f : 0.62f;
            float sm = isCurb ? 0.22f : 0.28f;
            float detailScale = 1.15f;
            float detailStr = 0.95f;

            if (real)
            {
                // Worn, sun-faded, chipped road markings over weathered asphalt/concrete.
                float luma = 0.299f * col.r + 0.587f * col.g + 0.114f * col.b;
                col = new Color(
                    Mathf.Clamp01(Mathf.Lerp(col.r, luma, 0.14f) * 0.88f),
                    Mathf.Clamp01(Mathf.Lerp(col.g, luma, 0.14f) * 0.88f),
                    Mathf.Clamp01(Mathf.Lerp(col.b, luma, 0.14f) * 0.86f), 1f);
                underCol = Palette.Darker(def.Road, isCurb ? 0.22f : 0.14f);
                wear = isCurb ? 1.18f : 0.94f;
                sm = isCurb ? 0.16f : 0.18f;
                detailScale = 1.48f;
                detailStr = 1.15f;
            }

            string key = string.Format("TPT|{0}|{1:F3},{2:F3},{3:F3}|{4:F3},{5:F3},{6:F3}|{7}|{8:F2}|{9:F2}",
                real ? "R" : "C",
                col.r, col.g, col.b,
                underCol.r, underCol.g, underCol.b,
                isCurb ? 1 : 0, wetResp, snowResp);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_TrackSurface", TrackSurfaceShader);
            m.name = real
                ? (isCurb ? "CR_TrackCurb_Real" : "CR_TrackLine_Real")
                : (isCurb ? "CR_TrackCurb" : "CR_TrackLine");
            m.enableInstancing = true;
            SetColor(m, col);
            if (m.HasProperty("_SecondaryColor")) m.SetColor("_SecondaryColor", underCol);
            if (m.HasProperty("_AccentColor")) m.SetColor("_AccentColor", def.Ground);
            if (m.HasProperty("_SurfaceKind")) m.SetFloat("_SurfaceKind", (float)TrackSurfaceKind.Paint);
            if (m.HasProperty("_HasRoadUV")) m.SetFloat("_HasRoadUV", 0f);
            if (m.HasProperty("_UseVertexColor")) m.SetFloat("_UseVertexColor", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", sm);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_DetailScale")) m.SetFloat("_DetailScale", detailScale);
            if (m.HasProperty("_DetailStrength")) m.SetFloat("_DetailStrength", detailStr);
            if (m.HasProperty("_WearStrength")) m.SetFloat("_WearStrength", wear);
            if (m.HasProperty("_WetResponse")) m.SetFloat("_WetResponse", wetResp);
            if (m.HasProperty("_SnowResponse")) m.SetFloat("_SnowResponse", snowResp);
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Ground material for <see cref="TrackTerrain"/> chunks: returns <c>CartoonRacer/GroundReal</c>
        /// terrain material (or <see cref="RealLook.Surface"/> SandyGround for Riverside) on ready land
        /// worlds, and the procedural <c>CartoonRacer/TrackSurface</c> terrain material otherwise.
        /// </summary>
        public static Material TrackTerrainSurface(TrackDefinition def)
        {
            if (def == null) return Scenery(Color.white, 0.072f);

            if (def.Vehicle != VehicleType.Plane && !def.Vehicle.IsWater() && RealLook.ActiveFor(def))
            {
                if (def.Theme == TrackTheme.Riverside)
                    return RealLook.Surface(RealLook.SandyGround);

                string realKey = string.Format("TTR|R|{0}|{1}", (int)def.Theme, def.Name ?? string.Empty);
                Material cachedReal;
                if (Cache.TryGetValue(realKey, out cachedReal) && cachedReal != null) return cachedReal;

                var rm = FromTemplate("CR_GroundReal", GroundRealShader);
                rm.name = "CR_GroundReal_Terrain_" + def.Theme;
                rm.enableInstancing = true;
                RealRoad.ApplyTerrainMaterialProps(rm, def);
                Cache[realKey] = rm;
                return rm;
            }

            TrackSurfaceKind kind = GroundKindFor(def);
            Color secTint = new Color(0.84f, 0.88f, 0.80f, 1f);
            Color accentCol = new Color(0.98f, 0.86f, 0.26f, 0f); // alpha gates meadow flower/clover density
            float detailStr = 1.0f;
            float smooth = DefaultSurfaceSmoothness(kind);
            float wetResp = def.Theme == TrackTheme.Mine ? 0.25f : 1f;
            float snowResp = (def.Theme == TrackTheme.Mine || def.Theme == TrackTheme.Volcano) ? 0f : 1f;

            switch (def.Theme)
            {
                case TrackTheme.SunnyMeadow:
                    accentCol = new Color(0.98f, 0.84f, 0.24f, 1.0f);
                    detailStr = 1.08f;
                    smooth = 0.14f;
                    break;
                case TrackTheme.Farm:
                    accentCol = new Color(0.98f, 0.88f, 0.34f, 0.28f);
                    detailStr = 0.98f;
                    smooth = 0.14f;
                    break;
                case TrackTheme.Forest:
                case TrackTheme.Swamp:
                    accentCol = new Color(0.96f, 0.94f, 0.84f, 0.0f);
                    detailStr = 0.95f;
                    smooth = def.Theme == TrackTheme.Swamp ? 0.22f : 0.14f;
                    break;
                case TrackTheme.Dunes:
                case TrackTheme.Beach:
                    secTint = new Color(0.88f, 0.84f, 0.78f, 1f);
                    detailStr = 1.05f;
                    smooth = def.Theme == TrackTheme.Beach ? 0.14f : 0.11f;
                    break;
                case TrackTheme.Glacier:
                    secTint = new Color(0.88f, 0.93f, 1.00f, 1f);
                    detailStr = 1.02f;
                    smooth = 0.28f;
                    break;
                case TrackTheme.Mesa:
                case TrackTheme.Volcano:
                case TrackTheme.Mine:
                    secTint = new Color(0.84f, 0.84f, 0.86f, 1f);
                    detailStr = 0.98f;
                    smooth = 0.15f;
                    break;
                case TrackTheme.CandyCanyon:
                    secTint = new Color(0.95f, 0.94f, 0.96f, 1f);
                    detailStr = 0.42f;
                    smooth = 0.16f;
                    break;
                case TrackTheme.Riverside:
                    secTint = new Color(0.88f, 0.84f, 0.78f, 1f);
                    detailStr = 0.88f;
                    smooth = 0.12f;
                    break;
                case TrackTheme.NeonCity:
                case TrackTheme.RobotFactory:
                    secTint = new Color(0.86f, 0.88f, 0.92f, 1f);
                    detailStr = 0.92f;
                    smooth = def.Theme == TrackTheme.NeonCity ? 0.32f : 0.25f;
                    break;
            }

            string key = string.Format("TTR|C|{0}|{1}", (int)def.Theme, (int)kind);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var m = FromTemplate("CR_TrackSurface", TrackSurfaceShader);
            m.name = "CR_Terrain_" + def.Theme;
            m.enableInstancing = true;
            SetColor(m, Color.white);
            if (m.HasProperty("_SecondaryColor")) m.SetColor("_SecondaryColor", secTint);
            if (m.HasProperty("_AccentColor")) m.SetColor("_AccentColor", accentCol);
            if (m.HasProperty("_SurfaceKind")) m.SetFloat("_SurfaceKind", (float)kind);
            if (m.HasProperty("_HasRoadUV")) m.SetFloat("_HasRoadUV", 0f);
            if (m.HasProperty("_UseVertexColor")) m.SetFloat("_UseVertexColor", 1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_DetailScale")) m.SetFloat("_DetailScale", 1.0f);
            if (m.HasProperty("_DetailStrength")) m.SetFloat("_DetailStrength", detailStr);
            if (m.HasProperty("_WearStrength")) m.SetFloat("_WearStrength", 0f);
            if (m.HasProperty("_WetResponse")) m.SetFloat("_WetResponse", wetResp);
            if (m.HasProperty("_SnowResponse")) m.SetFloat("_SnowResponse", snowResp);
            Cache[key] = m;
            return m;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
