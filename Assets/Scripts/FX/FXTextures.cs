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
        }

        /// <summary>Destroys the generated textures while the graphics device is still alive.</summary>
        internal static void ReleaseAll()
        {
            Release(ref _softPuff); Release(ref _sparkStreak); Release(ref _droplet);
            Release(ref _leafFlake); Release(ref _softRing); Release(ref _skidMark);
            Release(ref _wakeFoam); Release(ref _waterRippleNormal);
        }

        static void Release(ref Texture2D tex)
        {
            if (tex != null) Object.DestroyImmediate(tex);
            tex = null;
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
