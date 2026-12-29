using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Procedural 64x64 particle and tyre-mark textures generated once at runtime and cached.
    /// Every shape fades cleanly to zero alpha before the texture border so quads never show
    /// hard square edges.
    /// </summary>
    public static class FXTextures
    {
        const int Size = 64;

        static Texture2D _softPuff;
        static Texture2D _sparkStreak;
        static Texture2D _droplet;
        static Texture2D _leafFlake;
        static Texture2D _softRing;
        static Texture2D _skidMark;
        static Texture2D _wakeFoam;
        static Texture2D _waterRippleNormal;
        static Texture2D _hexGrid;
        static Texture2D _fresnelRim;
        static Texture2D _sparkleStar;
        static Texture2D _realGlint;
        static Texture2D _oilSlick;
        static Texture2D _scorchMark;
        static Texture2D _portalSwirl;
        static Texture2D _vortexRing;
        static Texture2D _realDustSheet;
        static Texture2D _realWaterDrop;
        static Texture2D _realSplashFan;
        static Texture2D _realLensDrop;
        static Texture2D _realSliver;
        static Texture2D _flame;
        static Texture2D _softLine;
        static Texture2D _realPuffs;
        static bool _realPuffsLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _softPuff = null;
            _sparkStreak = null;
            _droplet = null;
            _leafFlake = null;
            _softRing = null;
            _skidMark = null;
            _wakeFoam = null;
            _waterRippleNormal = null;
            _hexGrid = null;
            _fresnelRim = null;
            _sparkleStar = null;
            _realGlint = null;
            _oilSlick = null;
            _scorchMark = null;
            _portalSwirl = null;
            _vortexRing = null;
            _realDustSheet = null;
            _realWaterDrop = null;
            _realSplashFan = null;
            _realLensDrop = null;
            _realSliver = null;
            _realPuffs = null;
            _realPuffsLoaded = false;
        }

        /// <summary>Destroys the generated textures while the graphics device is still alive.</summary>
        internal static void ReleaseAll()
        {
            Release(ref _softPuff); Release(ref _sparkStreak); Release(ref _droplet);
            Release(ref _leafFlake); Release(ref _softRing); Release(ref _skidMark);
            Release(ref _wakeFoam); Release(ref _waterRippleNormal);
            Release(ref _hexGrid); Release(ref _fresnelRim); Release(ref _sparkleStar); Release(ref _realGlint);
            Release(ref _oilSlick); Release(ref _scorchMark); Release(ref _portalSwirl);
            Release(ref _vortexRing);
            Release(ref _realDustSheet); Release(ref _realWaterDrop);
            Release(ref _realSplashFan); Release(ref _realLensDrop);
            Release(ref _realSliver); Release(ref _flame); Release(ref _softLine);
            // RealPuffs is a Resources asset, never DestroyImmediate it.
            _realPuffs = null;
            _realPuffsLoaded = false;
        }

        static void Release(ref Texture2D tex)
        {
            if (tex != null) Object.DestroyImmediate(tex);
            tex = null;
        }

        /// <summary>The two shapes of an exhaust flame side by side: a soft ball, and a tongue that starts at the bottom.</summary>
        public static Texture2D Flame
        {
            get
            {
                if (_flame == null) _flame = BuildFlame();
                return _flame;
            }
        }

        /// <summary>A line that is full in the middle and soft at both edges, for trails.</summary>
        public static Texture2D SoftLine
        {
            get
            {
                if (_softLine == null) _softLine = BuildSoftLine();
                return _softLine;
            }
        }

        static Texture2D BuildFlame()
        {
            const int res = 128, half = res / 2;
            var pixels = new Color32[res * res];
            for (int y = 0; y < res; y++)
            {
                float v = (y + .5f) / res;
                for (int x = 0; x < res; x++)
                {
                    float u = ((x % half) + .5f) / half * 2f - 1f;
                    float a;
                    if (x < half)
                    {
                        float d = Mathf.Sqrt(u * u + (v * 2f - 1f) * (v * 2f - 1f));
                        a = 1f - SmoothStep(.08f, .92f, d);
                        a *= a * 1.15f;
                    }
                    else
                    {
                        // Round at the pipe, widest at a fifth of the length, then thinner and thinner.
                        float wide = v < .2f ? Mathf.Sqrt(Mathf.Clamp01(1f - (1f - v / .2f) * (1f - v / .2f))) : Mathf.Pow(1f - (v - .2f) / .8f, .8f);
                        float d = Mathf.Abs(u) / Mathf.Max(.02f, wide * .84f);
                        a = (1f - SmoothStep(.25f, 1f, d)) * (1f - SmoothStep(.62f, .98f, v)) * SmoothStep(0f, .05f, v);
                    }
                    a *= 1f - SmoothStep(.90f, .99f, Mathf.Abs(u)); // nothing of one half in the other
                    pixels[y * res + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }
            return MakeSizedTexture("FX_Flame", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildSoftLine()
        {
            const int res = 32;
            var pixels = new Color32[res * res];
            for (int y = 0; y < res; y++)
            {
                float d = Mathf.Abs((y + .5f) / res * 2f - 1f);
                var c = new Color32(255, 255, 255, (byte)((1f - SmoothStep(.15f, .95f, d)) * 255f));
                for (int x = 0; x < res; x++) pixels[y * res + x] = c;
            }
            return MakeSizedTexture("FX_SoftLine", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        /// <summary>Soft round cloud puff with gentle noise-perturbed edges for dust, smoke and powder.</summary>
        public static Texture2D SoftPuff
        {
            get
            {
                if (_softPuff == null) _softPuff = BuildSoftPuff();
                return _softPuff;
            }
        }

        /// <summary>Horizontal luminous streak for stretched-billboard sparks and boost flame cores.</summary>
        public static Texture2D SparkStreak
        {
            get
            {
                if (_sparkStreak == null) _sparkStreak = BuildSparkStreak();
                return _sparkStreak;
            }
        }

        /// <summary>Compact soft-edged droplet/clump for mud, sand grains, grit, spray and sparkles.</summary>
        public static Texture2D Droplet
        {
            get
            {
                if (_droplet == null) _droplet = BuildDroplet();
                return _droplet;
            }
        }

        /// <summary>Pointed leaf/flake silhouette for grass bits, ash flakes, snow crystals and confetti.</summary>
        public static Texture2D LeafFlake
        {
            get
            {
                if (_leafFlake == null) _leafFlake = BuildLeafFlake();
                return _leafFlake;
            }
        }

        /// <summary>Soft organic ring for ground-hugging landing dust and shockwaves.</summary>
        public static Texture2D SoftRing
        {
            get
            {
                if (_softRing == null) _softRing = BuildSoftRing();
                return _softRing;
            }
        }

        /// <summary>Soft-edged continuous streak texture (darker in the middle, fading to zero at the sides) for pooled tyre marks.</summary>
        public static Texture2D SkidMark
        {
            get
            {
                if (_skidMark == null) _skidMark = BuildSkidMark();
                return _skidMark;
            }
        }

        /// <summary>Frothy bubbly white foam ribbon texture (clamped across U, seamless repeat along V) for boat wakes.</summary>
        public static Texture2D WakeFoam
        {
            get
            {
                if (_wakeFoam == null) _wakeFoam = BuildWakeFoam();
                return _wakeFoam;
            }
        }

        /// <summary>Tileable 128x128 procedural water ripple normal map (linear RGBA32) for CartoonRacer/Water.</summary>
        public static Texture2D WaterRippleNormal
        {
            get
            {
                if (_waterRippleNormal == null) _waterRippleNormal = BuildWaterRippleNormal();
                return _waterRippleNormal;
            }
        }

        /// <summary>Seamless tileable 128x128 hexagon energy grid with crisp bright lines and faint cells.</summary>
        public static Texture2D HexGrid
        {
            get
            {
                if (_hexGrid == null) _hexGrid = BuildHexGrid();
                return _hexGrid;
            }
        }

        /// <summary>Clamped 128x128 circular Fresnel rim glow (clear center, bright rim, soft outer edge).</summary>
        public static Texture2D FresnelRim
        {
            get
            {
                if (_fresnelRim == null) _fresnelRim = BuildFresnelRim();
                return _fresnelRim;
            }
        }

        /// <summary>Clamped 64x64 four-point cartoon sparkle star for item pops, frost and teleport bursts.</summary>
        public static Texture2D SparkleStar
        {
            get
            {
                if (_sparkleStar == null) _sparkleStar = BuildSparkleStar();
                return _sparkleStar;
            }
        }

        /// <summary>Clamped 128x128 glossy dark oil puddle with swirling rainbow sheen and soft edge.</summary>
        public static Texture2D OilSlick
        {
            get
            {
                if (_oilSlick == null) _oilSlick = BuildOilSlick();
                return _oilSlick;
            }
        }

        /// <summary>Clamped 128x128 charred blast scorch ring with feathered soot edges.</summary>
        public static Texture2D ScorchMark
        {
            get
            {
                if (_scorchMark == null) _scorchMark = BuildScorchMark();
                return _scorchMark;
            }
        }

        /// <summary>Clamped 128x128 swirling spiral energy vortex disc for teleport portals.</summary>
        public static Texture2D PortalSwirl
        {
            get
            {
                if (_portalSwirl == null) _portalSwirl = BuildPortalSwirl();
                return _portalSwirl;
            }
        }

        /// <summary>Clamped 128x128 soft streaky swirled wind ring for tornado funnel layers.</summary>
        public static Texture2D VortexRing
        {
            get
            {
                if (_vortexRing == null) _vortexRing = BuildVortexRing();
                return _vortexRing;
            }
        }

        /// <summary>
        /// 4x4 atlas of 128 px soft, irregular street-dust/smoke frames built from layered turbulent
        /// noise (512x512, straight alpha) with sunlit upper billows and darker undersides.
        /// </summary>
        public static Texture2D RealDustSheet
        {
            get
            {
                if (_realDustSheet == null) _realDustSheet = BuildRealDustSheet();
                return _realDustSheet;
            }
        }

        /// <summary>Stretched water droplet with a bright refractive core and darker contrasting rim.</summary>
        public static Texture2D RealWaterDrop
        {
            get
            {
                if (_realWaterDrop == null) _realWaterDrop = BuildRealWaterDrop();
                return _realWaterDrop;
            }
        }

        /// <summary>128x128 opening fan splash sheet breaking into irregular fingers and stray drops.</summary>
        public static Texture2D RealSplashFan
        {
            get
            {
                if (_realSplashFan == null) _realSplashFan = BuildRealSplashFan();
                return _realSplashFan;
            }
        }

        /// <summary>64x64 tiny refractive water bead for Best-tier camera lens splashes.</summary>
        public static Texture2D RealLensDrop
        {
            get
            {
                if (_realLensDrop == null) _realLensDrop = BuildRealLensDrop();
                return _realLensDrop;
            }
        }

        static Texture2D BuildSoftPuff()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);

                    // Two octaves of smooth value noise give organic cloud lobes without harsh edges.
                    float n1 = SmoothNoise(nx * 2.4f + 7.3f, ny * 2.4f + 13.1f) - 0.5f;
                    float n2 = SmoothNoise(nx * 5.2f + 29.7f, ny * 5.2f + 3.9f) - 0.5f;
                    float edgeNoise = n1 * 0.24f + n2 * 0.11f;

                    float perturbed = dist + edgeNoise * Mathf.Clamp01(dist * 1.15f);
                    float body = 1f - SmoothStep(0.18f, 0.92f, perturbed);

                    // Strict border falloff guarantees zero alpha on every boundary pixel.
                    float borderMask = 1f - SmoothStep(0.84f, 0.99f, dist);
                    float alpha = Mathf.Clamp01(body * borderMask);
                    alpha = alpha * alpha * (3f - 2f * alpha);

                    // Subtle top-lit volumetric billow shading in RGB while keeping tint faithful.
                    float billow = 0.91f + 0.09f * Mathf.Clamp01(0.55f + ny * 0.35f + n1 * 0.4f);
                    byte rgb = ToByte(billow);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha * 0.95f));
                }
            }

            return MakeTexture("FX_Tex_SoftPuff", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildSparkStreak()
        {
            // Unity's ParticleSystemRenderMode.Stretch aligns the U (X) axis with particle velocity.
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                float ay = Mathf.Abs(ny);

                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float ax = Mathf.Abs(nx);

                    // Tapered needle along X, tight hot core plus soft glow halo across Y.
                    float along = 1f - SmoothStep(0.08f, 0.96f, ax);
                    float coreWidth = Mathf.Lerp(0.24f, 0.04f, ax);
                    float haloWidth = Mathf.Lerp(0.88f, 0.16f, ax);

                    float core = (1f - SmoothStep(0f, coreWidth, ay)) * along;
                    float halo = (1f - SmoothStep(0f, haloWidth, ay)) * along * 0.55f;
                    float borderX = 1f - SmoothStep(0.86f, 0.99f, ax);
                    float borderY = 1f - SmoothStep(0.84f, 0.99f, ay);

                    float alpha = Mathf.Clamp01((core + halo) * borderX * borderY);
                    float shade = Mathf.Clamp01(0.72f + 0.28f * core);
                    byte rgb = ToByte(shade);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeTexture("FX_Tex_SparkStreak", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildDroplet()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);

                    // Subtle organic irregularity so mud clumps and water drops feel natural.
                    float wobble = (SmoothNoise(nx * 3.1f + 17.2f, ny * 3.1f + 5.4f) - 0.5f) * 0.14f;
                    float r = dist + wobble;

                    float alpha = 1f - SmoothStep(0.46f, 0.84f, r);
                    float borderMask = 1f - SmoothStep(0.84f, 0.99f, dist);
                    alpha = Mathf.Clamp01(alpha * borderMask);

                    // Crisp cartoon specular highlight toward upper-left so droplets pop.
                    float hlDx = nx + 0.18f;
                    float hlDy = ny - 0.20f;
                    float hl = 1f - SmoothStep(0.06f, 0.45f, Mathf.Sqrt(hlDx * hlDx + hlDy * hlDy));
                    float shade = Mathf.Clamp01(0.82f + 0.12f * (0.5f + ny * 0.5f) + 0.14f * hl);
                    byte rgb = ToByte(shade);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeTexture("FX_Tex_Droplet", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildLeafFlake()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);
            const float cos45 = 0.70710678f;
            const float sin45 = 0.70710678f;

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;

                    // Rotate 45 degrees so the pointed silhouette sits nicely inside the square.
                    float major = nx * cos45 + ny * sin45;
                    float minor = -nx * sin45 + ny * cos45;

                    float absMajor = Mathf.Abs(major);
                    float absMinor = Mathf.Abs(minor);

                    float t = Mathf.Clamp01(1f - absMajor / 0.86f);
                    // Pointed leaf / grass-blade profile: wide through the middle, tapered to tips.
                    float halfWidth = 0.34f * Mathf.Pow(t, 0.72f);

                    float edgeDist = halfWidth > 0.001f ? absMinor / halfWidth : 2f;
                    float shapeAlpha = (1f - SmoothStep(0.72f, 1.04f, edgeDist))
                                     * (1f - SmoothStep(0.78f, 0.90f, absMajor));

                    float edgeBox = (1f - SmoothStep(0.86f, 0.99f, Mathf.Abs(nx)))
                                  * (1f - SmoothStep(0.86f, 0.99f, Mathf.Abs(ny)));
                    float alpha = Mathf.Clamp01(shapeAlpha * edgeBox);

                    // Subtle central midrib crease for crisp cartoon detail.
                    float midrib = 1f - SmoothStep(0f, 0.08f, absMinor);
                    float shade = Mathf.Clamp01(0.88f + 0.08f * midrib + 0.05f * major);
                    byte rgb = ToByte(shade);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeTexture("FX_Tex_LeafFlake", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildSoftRing()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);

                    float noise = (SmoothNoise(nx * 3.8f + 11.4f, ny * 3.8f + 23.8f) - 0.5f) * 0.10f;
                    float r = dist + noise;

                    float inner = SmoothStep(0.32f, 0.64f, r);
                    float outer = 1f - SmoothStep(0.68f, 0.95f, r);
                    float borderMask = 1f - SmoothStep(0.88f, 0.99f, dist);

                    float alpha = Mathf.Clamp01(inner * outer * borderMask);
                    float shade = 0.94f + 0.06f * SmoothStep(0.45f, 0.72f, r);
                    byte rgb = ToByte(shade);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha * 0.90f));
                }
            }

            return MakeTexture("FX_Tex_SoftRing", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildSkidMark()
        {
            // U runs across the tyre width (clamped: darkest and densest in the middle, fading smoothly to zero at both sides).
            // V runs continuously along the strip length (seamless repeat with very subtle organic grain, no tread dashes).
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size; // 0..1 periodic for seamless tiling along V
                float vAngle = v * Mathf.PI * 2f;
                float vc = Mathf.Cos(vAngle);
                float vs = Mathf.Sin(vAngle);

                for (int x = 0; x < Size; x++)
                {
                    float u = x * inv;
                    float distFromCenter = Mathf.Abs(u * 2f - 1f);

                    // Soft bell cross-section: strongest in the center and fading smoothly to zero before the edges.
                    float sideFade = 1f - SmoothStep(0.16f, 0.96f, distFromCenter);
                    float coreWeight = 0.72f + 0.28f * (1f - SmoothStep(0.0f, 0.68f, distFromCenter));

                    // Very subtle continuous longitudinal rubber grain (periodic along V so tiling never seams or bands).
                    float streak = SmoothNoise(u * 10.5f + 3.7f, vc * 1.2f + vs * 1.2f + 9.1f);
                    float grainMod = 0.93f + 0.07f * streak;

                    float alpha = Mathf.Clamp01(sideFade * coreWeight * grainMod);
                    float shade = Mathf.Lerp(0.84f, 1.00f, SmoothStep(0.0f, 0.85f, distFromCenter));
                    byte rgb = ToByte(shade);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeTexture("FX_Tex_SkidMark", pixels, TextureWrapMode.Clamp, TextureWrapMode.Repeat, 4);
        }

        static Texture2D BuildWakeFoam()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                float vAng = v * Mathf.PI * 2f;
                float vc = Mathf.Cos(vAng);
                float vs = Mathf.Sin(vAng);
                float vc2 = Mathf.Cos(vAng * 2f);
                float vs2 = Mathf.Sin(vAng * 2f);

                for (int x = 0; x < Size; x++)
                {
                    float u = x * inv;
                    float distFromCenter = Mathf.Abs(u * 2f - 1f);

                    // Periodic multi-frequency bubbly foam breakup along V so wake strips look frothy and seamless.
                    float nLow = SmoothNoise(u * 5.2f + 4.1f + vc * 0.9f, vs * 1.4f + vc * 1.4f + 11.3f);
                    float nMid = SmoothNoise(u * 10.5f + 17.7f + vs2 * 0.8f, vc2 * 1.8f - vs2 * 1.8f + 5.7f);
                    float froth = nLow * 0.62f + nMid * 0.38f;

                    // Crisp foam core with organic ruffled margins fading strictly to zero at U = 0 and U = 1.
                    float perturbed = distFromCenter + (froth - 0.5f) * 0.36f;
                    float body = 1f - SmoothStep(0.18f, 0.92f, perturbed);
                    float edgeGuard = 1f - SmoothStep(0.84f, 0.99f, distFromCenter);
                    float lace = 0.70f + 0.30f * SmoothStep(0.28f, 0.72f, froth);

                    float alpha = Mathf.Clamp01(body * edgeGuard * lace);
                    float shade = Mathf.Lerp(0.92f, 1.00f, froth);
                    byte rgb = ToByte(shade);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeTexture("FX_Tex_WakeFoam", pixels, TextureWrapMode.Clamp, TextureWrapMode.Repeat, 4);
        }

        static Texture2D BuildWaterRippleNormal()
        {
            const int res = 128;
            var heights = new float[res * res];
            float inv = 1f / res;
            float tau = Mathf.PI * 2f;

            // Tileable multi-directional ripple heightfield (integer harmonic counts guarantee exact periodic wrapping).
            for (int y = 0; y < res; y++)
            {
                float v = y * inv * tau;
                for (int x = 0; x < res; x++)
                {
                    float u = x * inv * tau;
                    float h = 0f;
                    h += Mathf.Sin(u * 2f + v * 1f + 0.4f) * 0.30f;
                    h += Mathf.Sin(u * 1f - v * 3f + 1.9f) * 0.24f;
                    h += Mathf.Sin(u * 4f + v * 3f + 0.7f) * 0.16f;
                    h += Mathf.Sin(-u * 3f + v * 5f + 2.6f) * 0.12f;
                    h += Mathf.Sin(u * 6f - v * 4f + 1.1f) * 0.08f;
                    h += Mathf.Sin(u * 7f + v * 6f + 3.4f) * 0.06f;
                    h += Mathf.Cos(u * 5f + v * 8f - 0.8f) * 0.04f;
                    heights[y * res + x] = h;
                }
            }

            var pixels = new Color32[res * res];
            const float slopeScale = 2.65f;
            for (int y = 0; y < res; y++)
            {
                int ym = (y - 1 + res) % res;
                int yp = (y + 1) % res;
                for (int x = 0; x < res; x++)
                {
                    int xm = (x - 1 + res) % res;
                    int xp = (x + 1) % res;

                    float dx = (heights[y * res + xp] - heights[y * res + xm]) * slopeScale;
                    float dy = (heights[yp * res + x] - heights[ym * res + x]) * slopeScale;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;

                    byte rx = ToByte(n.x * 0.5f + 0.5f);
                    byte ry = ToByte(n.y * 0.5f + 0.5f);
                    byte rz = ToByte(n.z * 0.5f + 0.5f);
                    // Store X in both R and A so procedural .rg decoding and standard normal tools agree cleanly.
                    pixels[y * res + x] = new Color32(rx, ry, rz, rx);
                }
            }

            var tex = new Texture2D(res, res, TextureFormat.RGBA32, true, true);
            tex.name = "FX_Tex_WaterRippleNormal";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        static Texture2D BuildHexGrid()
        {
            const int res = 128;
            const int cols = 5;
            const int rows = 6; // even so staggered hex rows wrap seamlessly
            const float yScale = 0.8660254f;

            var pixels = new Color32[res * res];
            float inv = 1f / res;

            for (int y = 0; y < res; y++)
            {
                float gy = y * inv * rows;
                int baseR = Mathf.FloorToInt(gy);

                for (int x = 0; x < res; x++)
                {
                    float gx = x * inv * cols;
                    int baseC = Mathf.FloorToInt(gx);

                    float d1 = 99f;
                    float d2 = 99f;
                    int bestC = 0;
                    int bestR = 0;

                    for (int dr = -1; dr <= 1; dr++)
                    {
                        int r = baseR + dr;
                        int rMod = ((r % rows) + rows) % rows;
                        float rowOffset = (rMod & 1) != 0 ? 0.5f : 0f;

                        for (int dc = -1; dc <= 1; dc++)
                        {
                            int c = baseC + dc;
                            float cx = c + rowOffset;
                            float cy = r;
                            float dx = gx - cx;
                            float dy = (gy - cy) * yScale;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);

                            if (dist < d1)
                            {
                                d2 = d1;
                                d1 = dist;
                                bestC = ((c % cols) + cols) % cols;
                                bestR = rMod;
                            }
                            else if (dist < d2)
                            {
                                d2 = dist;
                            }
                        }
                    }

                    // Voronoi half-difference vanishes cleanly on every hexagonal edge and corner.
                    float edge = d2 - d1;
                    float line = 1f - SmoothStep(0.032f, 0.088f, edge);
                    float softHalo = (1f - SmoothStep(0.07f, 0.22f, edge)) * 0.22f;
                    float cellShade = Hash2D(bestC + 13, bestR + 29);
                    float interior = 0.04f + cellShade * 0.05f;

                    float alpha = Mathf.Clamp01(interior + softHalo + line * 0.86f);
                    float lum = Mathf.Clamp01(0.72f + 0.28f * line + 0.08f * cellShade);
                    byte rgb = ToByte(lum);
                    pixels[y * res + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeSizedTexture("FX_Tex_HexGrid", res, pixels, TextureWrapMode.Repeat, TextureWrapMode.Repeat, 4);
        }

        static Texture2D BuildFresnelRim()
        {
            const int res = 128;
            var pixels = new Color32[res * res];
            float inv = 1f / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    // Physically inspired sphere Fresnel: crystal-clear middle, glowing rim, soft fade at silhouette.
                    float innerGlow = SmoothStep(0.42f, 0.94f, r);
                    float rim = Mathf.Pow(innerGlow, 2.6f);
                    float coreSpec = SmoothStep(0.78f, 0.94f, r);
                    float outerMask = 1f - SmoothStep(0.92f, 0.995f, r);

                    float alpha = Mathf.Clamp01((rim * 0.88f + coreSpec * 0.45f) * outerMask);
                    float whiteHot = Mathf.Clamp01(0.78f + 0.22f * coreSpec);
                    byte rgb = ToByte(whiteHot);
                    pixels[y * res + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeSizedTexture("FX_Tex_FresnelRim", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        /// <summary>Small glowing spark with a soft halo: what the real look shows instead of the cartoon star.</summary>
        public static Texture2D RealGlint
        {
            get
            {
                if (_realGlint != null) return _realGlint;
                var pixels = new Color32[Size * Size];
                float inv = 1f / (Size - 1);
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        float nx = x * inv * 2f - 1f, ny = y * inv * 2f - 1f;
                        float d2 = nx * nx + ny * ny;
                        float a = Mathf.Exp(-d2 / 0.012f) + 0.22f * Mathf.Exp(-d2 / 0.075f);
                        pixels[y * Size + x] = new Color32(255, 255, 255, ToByte(Mathf.Clamp01(a * (1f - SmoothStep(0.70f, 0.98f, Mathf.Sqrt(d2))))));
                    }
                }
                _realGlint = MakeTexture("FX_Tex_RealGlint", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
                return _realGlint;
            }
        }

        /// <summary>Spark picture for item pops: a glint in the real look, the cartoon star otherwise.</summary>
        public static Texture2D Spark { get { return RealLook.Active ? RealGlint : SparkleStar; } }

        static Texture2D BuildSparkleStar()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                float ay = Mathf.Abs(ny);
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);

                    // Crisp 4-point sparkle spikes plus a bright soft center core.
                    float horiz = (1f - SmoothStep(0f, Mathf.Lerp(0.18f, 0.02f, ax), ay)) * (1f - SmoothStep(0.15f, 0.94f, ax));
                    float vert = (1f - SmoothStep(0f, Mathf.Lerp(0.18f, 0.02f, ay), ax)) * (1f - SmoothStep(0.15f, 0.94f, ay));
                    float core = 1f - SmoothStep(0.05f, 0.34f, dist);
                    float border = 1f - SmoothStep(0.86f, 0.99f, Mathf.Max(ax, ay));

                    float alpha = Mathf.Clamp01((Mathf.Max(horiz, vert) * 0.92f + core * 0.85f) * border);
                    float shade = Mathf.Clamp01(0.82f + 0.18f * core);
                    byte rgb = ToByte(shade);
                    pixels[y * Size + x] = new Color32(rgb, rgb, rgb, ToByte(alpha));
                }
            }

            return MakeTexture("FX_Tex_SparkleStar", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildOilSlick()
        {
            const int res = 128;
            var pixels = new Color32[res * res];
            float inv = 1f / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float angle = Mathf.Atan2(ny, nx);

                    // Organic wavy puddle contour plus an offset lobe so it reads as spilled liquid.
                    float lobeWave = Mathf.Sin(angle * 3f + 0.7f) * 0.09f
                                   + Mathf.Cos(angle * 5f - 1.3f) * 0.05f;
                    float nEdge = (SmoothNoise(nx * 2.8f + 5.1f, ny * 2.8f + 11.4f) - 0.5f) * 0.14f;
                    float mainDist = dist + lobeWave + nEdge;

                    float dropDx = (nx - 0.54f) * 2.7f;
                    float dropDy = (ny + 0.40f) * 2.9f;
                    float dropDist = Mathf.Sqrt(dropDx * dropDx + dropDy * dropDy);

                    float mainMask = 1f - SmoothStep(0.60f, 0.86f, mainDist);
                    float dropMask = 1f - SmoothStep(0.45f, 0.82f, dropDist);
                    float borderMask = 1f - SmoothStep(0.88f, 0.99f, dist);
                    float alpha = Mathf.Clamp01(Mathf.Max(mainMask, dropMask * 0.92f) * borderMask);

                    // Iridescent thin-film rainbow sheen swirled through deep glossy near-black oil.
                    float warp = SmoothNoise(nx * 2.6f + 19.2f, ny * 2.6f + 7.8f) * 2.6f
                               + SmoothNoise(nx * 5.2f + 2.3f, ny * 5.2f + 24.5f) * 1.1f;
                    float phase = (dist * 3.8f + warp) * Mathf.PI * 2f;
                    float band = SmoothStep(0.22f, 0.78f, SmoothNoise(nx * 2.1f + 31.0f, ny * 2.1f + 14.0f));
                    float sheenStrength = (0.14f + 0.26f * band) * (1f - SmoothStep(0.48f, 0.84f, mainDist));

                    float iridR = 0.5f + 0.5f * Mathf.Cos(phase);
                    float iridG = 0.5f + 0.5f * Mathf.Cos(phase + 2.094f);
                    float iridB = 0.5f + 0.5f * Mathf.Cos(phase + 4.188f);

                    // Crisp glossy cartoon specular pool on the upper-left side of the slick.
                    float hlDx = (nx + 0.24f) * 1.8f;
                    float hlDy = (ny - 0.22f) * 2.6f;
                    float gloss = (1f - SmoothStep(0.15f, 0.65f, Mathf.Sqrt(hlDx * hlDx + hlDy * hlDy))) * 0.24f;

                    float rCol = Mathf.Clamp01(0.055f + iridR * sheenStrength + gloss * 0.85f);
                    float gCol = Mathf.Clamp01(0.052f + iridG * sheenStrength + gloss * 0.92f);
                    float bCol = Mathf.Clamp01(0.080f + iridB * sheenStrength + gloss);

                    pixels[y * res + x] = new Color32(ToByte(rCol), ToByte(gCol), ToByte(bCol), ToByte(alpha * 0.94f));
                }
            }

            return MakeSizedTexture("FX_Tex_OilSlick", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 4);
        }

        static Texture2D BuildScorchMark()
        {
            const int res = 128;
            var pixels = new Color32[res * res];
            float inv = 1f / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float angle = Mathf.Atan2(ny, nx);

                    // Radial blast streaks plus charred soot ring fading smoothly to zero at border.
                    float rays = SmoothNoise(Mathf.Cos(angle) * 3.5f + 10f, Mathf.Sin(angle) * 3.5f + 10f);
                    float grain = SmoothNoise(nx * 5.0f + 7.2f, ny * 5.0f + 18.6f);
                    float rPerturbed = dist - (rays - 0.5f) * 0.22f * Mathf.Clamp01(dist);

                    float core = 1f - SmoothStep(0.10f, 0.62f, rPerturbed);
                    float sootRing = SmoothStep(0.32f, 0.56f, rPerturbed) * (1f - SmoothStep(0.58f, 0.92f, rPerturbed));
                    float borderMask = 1f - SmoothStep(0.86f, 0.99f, dist);

                    float alpha = Mathf.Clamp01((core * 0.82f + sootRing * 0.62f) * (0.78f + 0.22f * grain) * borderMask);
                    float ember = (1f - SmoothStep(0.02f, 0.34f, dist)) * 0.14f;
                    float rCol = Mathf.Clamp01(0.08f + ember * 1.4f + grain * 0.04f);
                    float gCol = Mathf.Clamp01(0.07f + ember * 0.5f + grain * 0.03f);
                    float bCol = Mathf.Clamp01(0.07f + grain * 0.03f);

                    pixels[y * res + x] = new Color32(ToByte(rCol), ToByte(gCol), ToByte(bCol), ToByte(alpha * 0.88f));
                }
            }

            return MakeSizedTexture("FX_Tex_ScorchMark", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 4);
        }

        static Texture2D BuildPortalSwirl()
        {
            const int res = 128;
            var pixels = new Color32[res * res];
            float inv = 1f / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    // Four logarithmic spiral energy arms plus a glowing circular portal rim.
                    float swirlA = 0.5f + 0.5f * Mathf.Sin(ang * 4f + r * 9.5f);
                    float swirlB = 0.5f + 0.5f * Mathf.Sin(ang * 2f - r * 5.2f + 1.1f);
                    float arms = Mathf.Pow(swirlA, 1.8f) * 0.72f + swirlB * 0.28f;

                    float rim = SmoothStep(0.62f, 0.84f, r) * (1f - SmoothStep(0.86f, 0.98f, r));
                    float centerCore = 1f - SmoothStep(0.04f, 0.36f, r);
                    float diskFade = 1f - SmoothStep(0.76f, 0.97f, r);
                    float borderMask = 1f - SmoothStep(0.90f, 0.995f, r);

                    float alpha = Mathf.Clamp01((arms * 0.65f * diskFade + rim * 0.92f + centerCore * 0.55f) * borderMask);
                    float tintMix = Mathf.Clamp01(rim * 0.6f + centerCore * 0.8f + arms * 0.35f);
                    float rCol = Mathf.Lerp(0.55f, 1.00f, tintMix);
                    float gCol = Mathf.Lerp(0.82f, 1.00f, tintMix);
                    float bCol = 1.00f;

                    pixels[y * res + x] = new Color32(ToByte(rCol), ToByte(gCol), ToByte(bCol), ToByte(alpha));
                }
            }

            return MakeSizedTexture("FX_Tex_PortalSwirl", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildVortexRing()
        {
            const int res = 128;
            var pixels = new Color32[res * res];
            float inv = 1f / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    // Wispy streaked wind-ring with swirled motion bands and soft edges.
                    float streak = 0.5f + 0.5f * Mathf.Sin(ang * 3f + r * 6.5f);
                    float wispy = SmoothNoise(nx * 4.2f + 12.1f, ny * 4.2f + 4.7f);
                    float radialBand = SmoothStep(0.18f, 0.56f, r) * (1f - SmoothStep(0.64f, 0.95f, r));
                    float softFill = (1f - SmoothStep(0.10f, 0.88f, r)) * 0.34f;
                    float borderMask = 1f - SmoothStep(0.88f, 0.995f, r);

                    float alpha = Mathf.Clamp01((radialBand * (0.55f + 0.45f * streak) + softFill) * (0.70f + 0.30f * wispy) * borderMask);
                    float shade = Mathf.Clamp01(0.84f + 0.16f * streak);
                    byte rgb = ToByte(shade);
                    pixels[y * res + x] = new Color32(rgb, rgb, rgb, ToByte(alpha * 0.86f));
                }
            }

            return MakeSizedTexture("FX_Tex_VortexRing", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildRealDustSheet()
        {
            const int tiles = 4;
            const int cell = 128;
            const int atlasRes = tiles * cell; // 512x512
            var pixels = new Color32[atlasRes * atlasRes];
            float invCell = 1f / (cell - 1);

            for (int ty = 0; ty < tiles; ty++)
            {
                for (int tx = 0; tx < tiles; tx++)
                {
                    int frame = ty * tiles + tx;
                    float seedX = 17.3f + Hash2D(frame * 7 + 3, 19) * 140f;
                    float seedY = 31.7f + Hash2D(frame * 11 + 5, 43) * 140f;
                    float stretchX = Mathf.Lerp(0.86f, 1.18f, Hash2D(frame, 61));
                    float stretchY = Mathf.Lerp(0.86f, 1.16f, Hash2D(frame, 83));
                    float shiftX = (Hash2D(frame, 101) - 0.5f) * 0.16f;
                    float shiftY = (Hash2D(frame, 127) - 0.5f) * 0.12f;
                    float rot = (Hash2D(frame, 149) - 0.5f) * 1.2f;
                    float cr = Mathf.Cos(rot);
                    float sr = Mathf.Sin(rot);

                    int baseX = tx * cell;
                    int baseY = ty * cell;

                    for (int ly = 0; ly < cell; ly++)
                    {
                        float ny = ly * invCell * 2f - 1f;
                        int py = baseY + ly;
                        int row = py * atlasRes;

                        for (int lx = 0; lx < cell; lx++)
                        {
                            float nx = lx * invCell * 2f - 1f;
                            float qx = (nx - shiftX) * stretchX;
                            float qy = (ny - shiftY) * stretchY;
                            float rx = qx * cr - qy * sr;
                            float ry = qx * sr + qy * cr;

                            // Domain-warped 4-octave layered turbulent noise for wispy irregular dust.
                            float warpX = SmoothNoise(rx * 2.2f + seedX, ry * 2.2f + seedY) - 0.5f;
                            float warpY = SmoothNoise(rx * 2.2f + seedX + 23.4f, ry * 2.2f + seedY + 11.8f) - 0.5f;
                            float wx = rx + warpX * 0.48f;
                            float wy = ry + warpY * 0.48f;

                            float n1 = SmoothNoise(wx * 2.1f + seedX + 4.1f, wy * 2.1f + seedY + 7.9f);
                            float n2 = SmoothNoise(wx * 4.3f + seedX + 19.3f, wy * 4.3f + seedY + 2.7f);
                            float n3 = SmoothNoise(wx * 8.6f + seedX + 37.5f, wy * 8.6f + seedY + 15.2f);
                            float n4 = SmoothNoise(wx * 16.5f + seedX + 53.1f, wy * 16.5f + seedY + 41.3f);
                            float fbm = n1 * 0.46f + n2 * 0.28f + n3 * 0.16f + n4 * 0.10f;

                            // Turbulent ridge variation breaks up circular symmetry into organic smoke lobes.
                            float turb = 1f - Mathf.Abs(n2 * 2f - 1f);
                            float rad = Mathf.Sqrt(rx * rx + ry * ry);
                            float perturbed = rad + (0.52f - fbm) * 0.62f + (0.45f - turb) * 0.18f;

                            float body = 1f - SmoothStep(0.14f, 0.86f, perturbed);
                            float wispy = Mathf.Lerp(0.55f, 1.0f, SmoothStep(0.24f, 0.78f, fbm));

                            // Generous zero-alpha guard inside every 128 px tile prevents atlas bleeding across mips.
                            float cellEdge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                            float borderGuard = 1f - SmoothStep(0.76f, 0.90f, cellEdge);
                            float radialGuard = 1f - SmoothStep(0.78f, 0.94f, Mathf.Sqrt(nx * nx + ny * ny));
                            float alpha = Mathf.Clamp01(body * wispy * borderGuard * radialGuard);
                            alpha = alpha * alpha * (3f - 2f * alpha);

                            // Straight-alpha directional shading: bright sunlit upper lobes, darker lower side.
                            float topGrad = Mathf.Clamp01(0.5f + ny * 0.55f);
                            float billow = Mathf.Clamp01((n1 - n2) * 0.65f + 0.5f);
                            float shade = Mathf.Lerp(0.56f, 1.00f, topGrad * 0.72f + billow * 0.28f);
                            // Subtle warm sunlit top vs slightly cooler-shadowed underside (kept neutral enough for tinting).
                            float rCol = Mathf.Clamp01(shade * Mathf.Lerp(0.95f, 1.04f, topGrad));
                            float gCol = Mathf.Clamp01(shade * Mathf.Lerp(0.94f, 1.01f, topGrad));
                            float bCol = Mathf.Clamp01(shade * Mathf.Lerp(0.93f, 0.97f, topGrad));

                            pixels[row + baseX + lx] = new Color32(ToByte(rCol), ToByte(gCol), ToByte(bCol), ToByte(alpha));
                        }
                    }
                }
            }

            return MakeSizedTexture("FX_Tex_RealDustSheet", atlasRes, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildRealWaterDrop()
        {
            // Stretched billboard aligns U (X) with velocity; fake refractive look via bright core + dark rim.
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                float ay = Mathf.Abs(ny);
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float ax = Mathf.Abs(nx);

                    // Teardrop-stretched outline: wider toward +X head, tapering smoothly to -X tail.
                    float headT = Mathf.Clamp01((nx + 0.92f) / 1.84f);
                    float halfWidth = Mathf.Lerp(0.08f, 0.54f, Mathf.Pow(headT, 0.65f))
                                    * (1f - SmoothStep(0.55f, 0.96f, nx));
                    float wobble = (SmoothNoise(nx * 4.5f + 9.1f, ny * 4.5f + 3.7f) - 0.5f) * 0.08f;
                    float yNorm = halfWidth > 0.005f ? (ay + wobble) / halfWidth : 4f;

                    float shape = (1f - SmoothStep(0.68f, 1.02f, yNorm))
                                * SmoothStep(-0.95f, -0.72f, nx)
                                * (1f - SmoothStep(0.76f, 0.95f, nx));
                    float border = (1f - SmoothStep(0.84f, 0.98f, ax)) * (1f - SmoothStep(0.84f, 0.98f, ay));
                    float alpha = Mathf.Clamp01(shape * border);

                    // Bright refractive highlight core with a crisp darker silhouette rim.
                    float core = 1f - SmoothStep(0.18f, 0.68f, yNorm);
                    float rim = SmoothStep(0.54f, 0.88f, yNorm);
                    float lum = Mathf.Clamp01(0.98f * core + 0.30f * (1f - core) - 0.14f * rim);
                    float rCol = Mathf.Clamp01(lum * 0.92f + 0.06f * core);
                    float gCol = Mathf.Clamp01(lum * 0.96f + 0.04f * core);
                    float bCol = Mathf.Clamp01(lum * 1.00f + 0.02f * core);

                    pixels[y * Size + x] = new Color32(ToByte(rCol), ToByte(gCol), ToByte(bCol), ToByte(alpha * 0.92f));
                }
            }

            return MakeTexture("FX_Tex_RealWaterDrop", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildRealSplashFan()
        {
            // Opening fan sheet of breaking water ribbons and stray drops (base near bottom-center, arcs upward).
            const int res = 128;
            var pixels = new Color32[res * res];
            float inv = 1f / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < res; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    float dx = nx;
                    float dy = ny + 0.84f; // fan pivot near bottom-center
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dx, Mathf.Max(0.001f, dy)); // 0 straight up, +-1 rad sideways

                    // Fan sector +-62 deg from +Y with organic wavy edges.
                    float angNoise = (SmoothNoise(ang * 5.2f + 4.3f, r * 2.4f + 8.1f) - 0.5f) * 0.24f;
                    float sector = 1f - SmoothStep(0.76f, 1.08f, Mathf.Abs(ang) + angNoise);

                    // Radial water fingers & lacy holes that break apart cleanly toward the outer arc.
                    float streaks = SmoothNoise(ang * 14.0f + 12.7f, r * 3.2f + 1.9f);
                    float fine = SmoothNoise(nx * 10.5f + 29.1f, ny * 10.5f + 17.4f);
                    float outerReach = 1.48f + (streaks - 0.5f) * 0.42f + (fine - 0.5f) * 0.20f;

                    float radialIn = SmoothStep(0.06f, 0.28f, r);
                    float radialOut = 1f - SmoothStep(outerReach * 0.58f, outerReach, r);
                    float sheetDensity = SmoothStep(0.24f + r * 0.22f, 0.78f, streaks * 0.65f + fine * 0.35f);

                    // Detached spray droplets along the breaking fan crest.
                    float crestBand = SmoothStep(0.72f, 1.05f, r) * (1f - SmoothStep(1.22f, 1.68f, r));
                    float specks = SmoothStep(0.68f, 0.84f, fine) * crestBand * sector;

                    float edgeGuard = (1f - SmoothStep(0.84f, 0.98f, Mathf.Abs(nx)))
                                    * (1f - SmoothStep(0.84f, 0.98f, Mathf.Abs(ny)));
                    float body = sector * radialIn * radialOut * (0.28f + 0.72f * sheetDensity);
                    float alpha = Mathf.Clamp01((body + specks * 0.85f) * edgeGuard);

                    // Bright sunlit spray core with darker refractive edges on water fingers.
                    float coreMask = SmoothStep(0.32f, 0.76f, body + specks * 0.6f);
                    float rimDark = SmoothStep(0.08f, 0.35f, alpha) * (1f - coreMask);
                    float lum = Mathf.Clamp01(Mathf.Lerp(0.42f, 0.98f, coreMask) - rimDark * 0.18f);
                    float rCol = Mathf.Clamp01(lum * 0.93f);
                    float gCol = Mathf.Clamp01(lum * 0.97f);
                    float bCol = Mathf.Clamp01(lum * 1.00f);

                    pixels[y * res + x] = new Color32(ToByte(rCol), ToByte(gCol), ToByte(bCol), ToByte(alpha * 0.82f));
                }
            }

            return MakeSizedTexture("FX_Tex_RealSplashFan", res, pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D BuildRealLensDrop()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);

            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    // Subtle gravity-weighted bead profile.
                    float rx = nx * (1.0f + Mathf.Max(0f, ny) * 0.16f);
                    float r = Mathf.Sqrt(rx * rx + ny * ny);

                    float inside = 1f - SmoothStep(0.74f, 0.92f, r);
                    float outerRim = SmoothStep(0.58f, 0.80f, r) * inside;
                    float specDist = Mathf.Sqrt((nx + 0.26f) * (nx + 0.26f) + (ny - 0.28f) * (ny - 0.28f));
                    float spec = 1f - SmoothStep(0.06f, 0.30f, specDist);
                    float causticDist = Mathf.Sqrt(nx * nx + (ny + 0.44f) * (ny + 0.44f));
                    float caustic = (1f - SmoothStep(0.04f, 0.44f, causticDist)) * inside;

                    float border = 1f - SmoothStep(0.86f, 0.98f, Mathf.Sqrt(nx * nx + ny * ny));
                    float alpha = Mathf.Clamp01((inside * 0.14f + outerRim * 0.48f + spec * 0.78f + caustic * 0.42f) * border);

                    // Dark refractive rim with crisp white specular glint and warm lower caustic.
                    float bright = Mathf.Clamp01(spec * 1.0f + caustic * 0.75f);
                    float baseLum = Mathf.Lerp(0.32f, 0.98f, bright);
                    float rCol = Mathf.Clamp01(baseLum * 0.94f + caustic * 0.06f);
                    float gCol = Mathf.Clamp01(baseLum * 0.97f + caustic * 0.03f);
                    float bCol = Mathf.Clamp01(baseLum * 1.00f);

                    pixels[y * Size + x] = new Color32(ToByte(rCol), ToByte(gCol), ToByte(bCol), ToByte(alpha));
                }
            }

            return MakeTexture("FX_Tex_RealLensDrop", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        /// <summary>
        /// 1024x1024 4x4 real-look particle atlas loaded once from <c>Resources/CRReal/RealPuffs</c>:
        /// rows 0-1 (tiles 0..7) lumpy dust/smoke puffs, row 2 (tiles 8..11) upward water splashes
        /// with foot 6% above tile bottom, row 3 (tiles 12..15) loose drop bursts.
        /// Null-safe: falls back to <see cref="SoftPuff"/> if the asset is missing.
        /// </summary>
        public static Texture2D RealPuffs
        {
            get
            {
                EnsureRealPuffsLoaded();
                return _realPuffs != null ? _realPuffs : SoftPuff;
            }
        }

        /// <summary>True when the 4x4 <c>CRReal/RealPuffs</c> atlas loaded (false if using 1x1 fallback).</summary>
        internal static bool HasRealPuffs
        {
            get
            {
                EnsureRealPuffsLoaded();
                return _realPuffs != null;
            }
        }

        static void EnsureRealPuffsLoaded()
        {
            if (_realPuffsLoaded) return;
            _realPuffsLoaded = true;
            _realPuffs = Resources.Load<Texture2D>("CRReal/RealPuffs");
        }

        /// <summary>Soft narrow pine-needle / straw sliver for real-look Forest and Farm ambience.</summary>
        public static Texture2D RealSliver
        {
            get
            {
                if (_realSliver == null) _realSliver = BuildRealSliver();
                return _realSliver;
            }
        }

        static Texture2D BuildRealSliver()
        {
            var pixels = new Color32[Size * Size];
            float inv = 1f / (Size - 1);
            for (int y = 0; y < Size; y++)
            {
                float ny = y * inv * 2f - 1f;
                for (int x = 0; x < Size; x++)
                {
                    float nx = x * inv * 2f - 1f;
                    // Gently curved slender needle/straw silhouette along X with soft tapered ends.
                    float curveY = ny - nx * nx * 0.14f;
                    float taper = Mathf.Clamp01(1f - Mathf.Abs(nx) * 0.92f);
                    float halfW = 0.06f + taper * 0.11f;
                    float widthMask = 1f - SmoothStep(halfW * 0.35f, halfW, Mathf.Abs(curveY));
                    float lenMask = 1f - SmoothStep(0.76f, 0.95f, Mathf.Abs(nx));
                    float shade = 0.80f + 0.20f * (1f - Mathf.Clamp01(Mathf.Abs(curveY) / Mathf.Max(0.01f, halfW)));
                    byte col = ToByte(shade);
                    pixels[y * Size + x] = new Color32(col, col, col, ToByte(widthMask * lenMask));
                }
            }
            return MakeTexture("FX_Tex_RealSliver", pixels, TextureWrapMode.Clamp, TextureWrapMode.Clamp, 1);
        }

        static Texture2D MakeSizedTexture(string name, int res, Color32[] pixels, TextureWrapMode wrapU, TextureWrapMode wrapV, int aniso)
        {
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, true, false);
            tex.name = name;
            tex.wrapModeU = wrapU;
            tex.wrapModeV = wrapV;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = aniso;
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        static Texture2D MakeTexture(string name, Color32[] pixels, TextureWrapMode wrapU, TextureWrapMode wrapV, int aniso)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false);
            tex.name = name;
            tex.wrapModeU = wrapU;
            tex.wrapModeV = wrapV;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = aniso;
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(1e-5f, b - a));
            return t * t * (3f - 2f * t);
        }

        static float Hash2D(int ix, int iy)
        {
            int n = ix * 374761393 + iy * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= n >> 16;
            return (n & 0x7fffffff) / (float)0x7fffffff;
        }

        static float SmoothNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            float v00 = Hash2D(ix, iy);
            float v10 = Hash2D(ix + 1, iy);
            float v01 = Hash2D(ix, iy + 1);
            float v11 = Hash2D(ix + 1, iy + 1);

            float vx0 = Mathf.Lerp(v00, v10, ux);
            float vx1 = Mathf.Lerp(v01, v11, ux);
            return Mathf.Lerp(vx0, vx1, uy);
        }

        static byte ToByte(float v)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
        }
    }
}
