using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cartoon UI chrome drawn at runtime. The rounded, dark-outlined panel is 9-sliced, so one
    /// 64px sprite skins every button and card in the game — flat squares read as programmer art.
    /// </summary>
    public static class UiSprites
    {
        const int S = 64;
        static Sprite _panel;

        public static Sprite RoundedPanel()
        {
            if (_panel != null) return _panel;

            var px = new Color32[S * S];
            var white = new Color32(255, 255, 255, 255);
            var outline = new Color32(35, 32, 52, 255);
            const float radius = 17f;
            const float outlineWidth = 4.5f;
            const float half = (S - 1) * 0.5f;

            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x - half) - (half - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y - half) - (half - radius), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > radius) px[y * S + x] = new Color32(0, 0, 0, 0);
                    else if (d > radius - outlineWidth) px[y * S + x] = outline;
                    else px[y * S + x] = white;
                }

            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(px);
            tex.Apply();

            _panel = Sprite.Create(tex, new Rect(0f, 0f, S, S), new Vector2(0.5f, 0.5f),
                64f, 0, SpriteMeshType.FullRect, new Vector4(22f, 22f, 22f, 22f));
            return _panel;
        }

        /// <summary>Skins an Image with the rounded cartoon panel (tint via Image.color).</summary>
        public static void Round(UnityEngine.UI.Image image)
        {
            if (image == null) return;
            image.sprite = RoundedPanel();
            image.type = UnityEngine.UI.Image.Type.Sliced;
        }

        // ---- HUD procedural sprites (generated once at runtime) ---------------------------
        static Sprite _hudPlateFill;
        static Sprite _hudPlateRim;
        static Sprite _hudSoftShadow;
        static Sprite _hudPillFill;
        static Sprite _circleFilled;
        static Sprite _circleSoftShadow;
        static Sprite _ringRim;
        static Sprite _ringGlow;
        static Sprite _arcRingThick;
        static Sprite _arcRingThin;
        static Sprite _arcRingThinGlow;

        /// <summary>
        /// 9-sliced anti-aliased rounded rectangle fill for HUD plates, with a gentle top-to-bottom
        /// cartoon shading gradient so tinted dark or coloured plates have depth.
        /// </summary>
        public static Sprite HudPlateFill()
        {
            if (_hudPlateFill != null) return _hudPlateFill;

            const int size = 128;
            const float radius = 22f;
            const float inset = 2f;
            const float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                byte lum = (byte)Mathf.RoundToInt(Mathf.Lerp(218f, 255f, v));
                for (int x = 0; x < size; x++)
                {
                    float sd = RoundedRectSdf(x - half, y - half, half - inset, half - inset, radius);
                    float alpha = Mathf.Clamp01(0.5f - sd);
                    px[y * size + x] = new Color32(lum, lum, lum, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            _hudPlateFill = MakeSlicedSprite("HudPlateFill", px, size, new Vector4(28f, 28f, 28f, 28f));
            return _hudPlateFill;
        }

        /// <summary>
        /// 9-sliced 3.5px light rim with a crisp 1.5px dark outer hairline so HUD plates stay sharp
        /// against both white snow/clouds and dark night levels.
        /// </summary>
        public static Sprite HudPlateRim()
        {
            if (_hudPlateRim != null) return _hudPlateRim;

            const int size = 128;
            const float radius = 22f;
            const float inset = 2f;
            const float rimThickness = 3.6f;
            const float darkOuter = 1.6f;
            const float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sd = RoundedRectSdf(x - half, y - half, half - inset, half - inset, radius);
                    // Light rim lives in [-rimThickness, 0]; dark hairline sits just outside in [0, darkOuter].
                    float lightCov = Mathf.Clamp01(0.5f - sd) * Mathf.Clamp01(sd + rimThickness + 0.5f);
                    float outerCov = Mathf.Clamp01(darkOuter + 0.5f - sd) * Mathf.Clamp01(sd + 0.5f);

                    float totalA = Mathf.Clamp01(lightCov + outerCov * 0.72f);
                    if (totalA <= 0.002f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Blend crisp white rim over dark slate outer edge.
                    float lightShare = lightCov / totalA;
                    byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(18f, 255f, lightShare));
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(20f, 255f, lightShare));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(34f, 255f, lightShare));
                    px[y * size + x] = new Color32(r, g, b, (byte)Mathf.RoundToInt(totalA * 255f));
                }

            _hudPlateRim = MakeSlicedSprite("HudPlateRim", px, size, new Vector4(28f, 28f, 28f, 28f));
            return _hudPlateRim;
        }

        /// <summary>9-sliced soft blurred rounded shadow placed slightly behind and below HUD plates.</summary>
        public static Sprite HudSoftShadow()
        {
            if (_hudSoftShadow != null) return _hudSoftShadow;

            const int size = 128;
            const float radius = 22f;
            const float blur = 14f;
            const float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sd = RoundedRectSdf(x - half, y - half, half - blur, half - blur, radius);
                    float t = Mathf.Clamp01(1f - Mathf.Max(0f, sd) / blur);
                    float alpha = t * t * (3f - 2f * t);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }

            _hudSoftShadow = MakeSlicedSprite("HudSoftShadow", px, size, new Vector4(36f, 36f, 36f, 36f));
            return _hudSoftShadow;
        }

        /// <summary>Compact 9-sliced capsule fill for small pills, accent bars and lap pips.</summary>
        public static Sprite HudPillFill()
        {
            if (_hudPillFill != null) return _hudPillFill;

            const int size = 64;
            const float radius = 14f;
            const float inset = 1.5f;
            const float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sd = RoundedRectSdf(x - half, y - half, half - inset, half - inset, radius);
                    float alpha = Mathf.Clamp01(0.5f - sd);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }

            _hudPillFill = MakeSlicedSprite("HudPillFill", px, size, new Vector4(18f, 18f, 18f, 18f));
            return _hudPillFill;
        }

        /// <summary>Anti-aliased solid disc for round HUD slots, buttons, pips and minimap dots.</summary>
        public static Sprite CircleFilled()
        {
            if (_circleFilled != null) return _circleFilled;

            const int size = 128;
            const float half = (size - 1) * 0.5f;
            const float radius = half - 2.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                byte lum = (byte)Mathf.RoundToInt(Mathf.Lerp(226f, 255f, v));
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float alpha = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(lum, lum, lum, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            _circleFilled = MakeSprite("HudCircleFilled", px, size);
            return _circleFilled;
        }

        /// <summary>Soft radial drop shadow for circular HUD dials, slots and buttons.</summary>
        public static Sprite CircleSoftShadow()
        {
            if (_circleSoftShadow != null) return _circleSoftShadow;

            const int size = 128;
            const float half = (size - 1) * 0.5f;
            const float innerR = half - 16f;
            const float blur = 15f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float t = Mathf.Clamp01(1f - Mathf.Max(0f, d - innerR) / blur);
                    float alpha = t * t * (3f - 2f * t);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }

            _circleSoftShadow = MakeSprite("HudCircleSoftShadow", px, size);
            return _circleSoftShadow;
        }

        /// <summary>Crisp circular light rim with a dark outer hairline for round plates and dials.</summary>
        public static Sprite RingRim()
        {
            if (_ringRim != null) return _ringRim;

            const int size = 128;
            const float half = (size - 1) * 0.5f;
            const float outerR = half - 2.5f;
            const float innerR = outerR - 3.6f;
            const float darkOuter = outerR + 1.6f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float lightCov = Mathf.Clamp01(outerR - d + 0.5f) * Mathf.Clamp01(d - innerR + 0.5f);
                    float outerCov = Mathf.Clamp01(darkOuter - d + 0.5f) * Mathf.Clamp01(d - outerR + 0.5f);
                    float totalA = Mathf.Clamp01(lightCov + outerCov * 0.72f);
                    if (totalA <= 0.002f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float lightShare = lightCov / totalA;
                    byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(18f, 255f, lightShare));
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(20f, 255f, lightShare));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(34f, 255f, lightShare));
                    px[y * size + x] = new Color32(r, g, b, (byte)Mathf.RoundToInt(totalA * 255f));
                }

            _ringRim = MakeSprite("HudRingRim", px, size);
            return _ringRim;
        }

        /// <summary>Soft luminous ring halo used for the held power-up pulse and countdown burst.</summary>
        public static Sprite RingGlow()
        {
            if (_ringGlow != null) return _ringGlow;

            const int size = 128;
            const float half = (size - 1) * 0.5f;
            const float peakR = half * 0.78f;
            const float spread = half * 0.21f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float dist = Mathf.Abs(d - peakR) / spread;
                    float t = Mathf.Clamp01(1f - dist);
                    float alpha = t * t;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }

            _ringGlow = MakeSprite("HudRingGlow", px, size);
            return _ringGlow;
        }

        /// <summary>Thick anti-aliased ring sprite (256px) for the radial-filled speedometer arc.</summary>
        public static Sprite ArcRingThick()
        {
            if (_arcRingThick != null) return _arcRingThick;
            _arcRingThick = MakeAnnulus("HudArcRingThick", 256, 97f, 115f);
            return _arcRingThick;
        }

        /// <summary>Thinner concentric ring sprite (256px) for the radial-filled boost/reload arc.</summary>
        public static Sprite ArcRingThin()
        {
            if (_arcRingThin != null) return _arcRingThin;
            _arcRingThin = MakeAnnulus("HudArcRingThin", 256, 79f, 90f);
            return _arcRingThin;
        }

        /// <summary>Soft glow halo matched to ArcRingThin so the boost arc glows brightly when full.</summary>
        public static Sprite ArcRingThinGlow()
        {
            if (_arcRingThinGlow != null) return _arcRingThinGlow;

            const int size = 256;
            const float half = (size - 1) * 0.5f;
            const float peakR = 84.5f;
            const float spread = 16.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float t = Mathf.Clamp01(1f - Mathf.Abs(d - peakR) / spread);
                    float alpha = t * t;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }

            _arcRingThinGlow = MakeSprite("HudArcRingThinGlow", px, size);
            return _arcRingThinGlow;
        }

        static Sprite MakeAnnulus(string spriteName, int size, float innerR, float outerR)
        {
            float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float alpha = Mathf.Clamp01(outerR - d + 0.75f) * Mathf.Clamp01(d - innerR + 0.75f);
                    if (alpha <= 0.002f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    // Subtle radial sheen across the arc thickness so it feels dimensional.
                    float across = Mathf.Clamp01((d - innerR) / Mathf.Max(1f, outerR - innerR));
                    byte lum = (byte)Mathf.RoundToInt(Mathf.Lerp(232f, 255f, across));
                    px[y * size + x] = new Color32(lum, lum, lum, (byte)Mathf.RoundToInt(alpha * 255f));
                }

            return MakeSprite(spriteName, px, size);
        }

        static float RoundedRectSdf(float px, float py, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px) - (halfW - radius);
            float qy = Mathf.Abs(py) - (halfH - radius);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        static Sprite MakeSprite(string spriteName, Color32[] pixels, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = spriteName
            };
            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = spriteName;
            return sprite;
        }

        static Sprite MakeSlicedSprite(string spriteName, Color32[] pixels, int size, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = spriteName
            };
            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = spriteName;
            return sprite;
        }
    }

    /// <summary>
    /// Runtime-drawn glyphs for the touch controls and HUD buttons — same rasteriser approach as
    /// PowerUpIcons: white silhouettes on transparent, tinted by the UI.
    /// </summary>
    public static class UiIcons
    {
        const int Size = 64;
        static readonly Color32 On = new Color32(255, 255, 255, 255);
        static readonly Color32 Off = new Color32(0, 0, 0, 0);

        static Sprite _gas, _brake, _drift, _restart, _coin;

        /// <summary>Cartoon gold coin with dark outline, beveled inner ring and specular highlight.</summary>
        public static Sprite Coin()
        {
            if (_coin != null) return _coin;

            const float half = (Size - 1) * 0.5f;
            var buffer = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    // Slightly oval coin (wider vertically) for classic arcade character.
                    float rx = dx / 25.5f;
                    float ry = dy / 28.0f;
                    float r = Mathf.Sqrt(rx * rx + ry * ry);

                    float outerAlpha = Mathf.Clamp01((1.05f - r) * 14f);
                    if (outerAlpha <= 0.002f) continue;

                    Color c;
                    if (r > 0.90f)
                    {
                        // Dark espresso-gold outline so the coin pops over bright snow & dark nights.
                        c = new Color(0.28f, 0.16f, 0.03f, 1f);
                    }
                    else if (r > 0.74f)
                    {
                        // Bright outer bevel rim with subtle top-left lighting.
                        float rimLit = Mathf.Clamp01(0.55f + (dy - dx * 0.5f) / 48f);
                        c = Color.Lerp(new Color(0.88f, 0.56f, 0.06f, 1f), new Color(1f, 0.89f, 0.30f, 1f), rimLit);
                    }
                    else if (r > 0.65f)
                    {
                        // Recessed bevel groove.
                        c = new Color(0.74f, 0.43f, 0.05f, 1f);
                    }
                    else
                    {
                        // Main coin face with warm gradient.
                        float faceLit = Mathf.Clamp01(0.5f + dy / 40f);
                        c = Color.Lerp(new Color(0.95f, 0.66f, 0.09f, 1f), new Color(1f, 0.86f, 0.24f, 1f), faceLit);

                        // Tall central emboss bar (classic racing coin detail).
                        if (Mathf.Abs(dx) < 3.6f && Mathf.Abs(dy) < 11.5f)
                        {
                            c = dx < 0f
                                ? new Color(1f, 0.95f, 0.58f, 1f)
                                : new Color(0.82f, 0.50f, 0.06f, 1f);
                        }
                    }

                    // Specular gleam dot upper-left.
                    float gx = dx + 7.5f;
                    float gy = dy - 10.5f;
                    float gd = Mathf.Sqrt(gx * gx + gy * gy);
                    if (gd < 4.5f && r < 0.86f)
                    {
                        float gleam = Mathf.Clamp01(1f - gd / 4.5f) * 0.75f;
                        c = Color.Lerp(c, Color.white, gleam);
                    }

                    buffer[y * Size + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(outerAlpha * 255f));
                }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Icon_Coin"
            };
            tex.SetPixels32(buffer);
            tex.Apply();
            _coin = Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
            _coin.name = "Icon_Coin";
            return _coin;
        }

        /// <summary>Double chevron up — "floor it".</summary>
        public static Sprite Gas()
        {
            if (_gas != null) return _gas;
            return _gas = Make(b =>
            {
                Tri(b, 32, 60, 10, 36, 54, 36);
                Tri(b, 32, 34, 10, 10, 54, 10);
            });
        }

        static Sprite _down;

        /// <summary>Double chevron down — dive.</summary>
        public static Sprite Down()
        {
            if (_down != null) return _down;
            return _down = Make(b =>
            {
                Tri(b, 32, 4, 10, 28, 54, 28);
                Tri(b, 32, 30, 10, 54, 54, 54);
            });
        }

        /// <summary>Stop-sign octagon with a slot.</summary>
        public static Sprite Brake()
        {
            if (_brake != null) return _brake;
            return _brake = Make(b =>
            {
                RectFill(b, 10, 22, 54, 42);
                RectFill(b, 22, 10, 42, 54);
                Tri(b, 10, 42, 22, 54, 22, 42);
                Tri(b, 42, 54, 54, 42, 42, 42);
                Tri(b, 10, 22, 22, 10, 22, 22);
                Tri(b, 42, 10, 54, 22, 42, 22);
                RectFill(b, 18, 29, 46, 35, false);
            });
        }

        /// <summary>Skidding arc with an arrowhead and tyre-mark dashes.</summary>
        public static Sprite Drift()
        {
            if (_drift != null) return _drift;
            return _drift = Make(b =>
            {
                Ring(b, 32, 40, 26, 17);
                RectFill(b, 0, 40, 63, 63, false);   // keep only the lower sweep
                Tri(b, 60, 46, 44, 42, 52, 24);      // arrowhead at the right tip
                RectFill(b, 8, 50, 20, 55);          // skid dashes
                RectFill(b, 16, 58, 28, 62);
            });
        }

        /// <summary>Tank barrel with a muzzle blast — the FIRE pedal.</summary>
        public static Sprite Cannon()
        {
            if (_cannon != null) return _cannon;
            return _cannon = Make(b =>
            {
                RectFill(b, 6, 24, 34, 40);          // breech
                RectFill(b, 34, 28, 48, 36);         // barrel
                Tri(b, 62, 32, 48, 18, 48, 46);      // muzzle blast
                RectFill(b, 12, 29, 20, 35, false);  // breech detail
            });
        }
        static Sprite _cannon;

        /// <summary>Circular arrow — restart.</summary>
        public static Sprite Restart()
        {
            if (_restart != null) return _restart;
            return _restart = Make(b =>
            {
                Ring(b, 32, 32, 24, 15);
                Tri(b, 32, 32, 64, 32, 64, 64, false);   // open the top-right quarter
                Tri(b, 60, 44, 42, 52, 48, 30);          // arrowhead into the gap
            });
        }

        // ---- rasteriser -------------------------------------------------------------------
        static Sprite Make(System.Action<Color32[]> draw)
        {
            var buffer = new Color32[Size * Size];
            draw(buffer);

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(buffer);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        static void Plot(Color32[] b, int x, int y, bool on)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            b[y * Size + x] = on ? On : Off;
        }

        static void RectFill(Color32[] b, int x0, int y0, int x1, int y1, bool on = true)
        {
            for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                    Plot(b, x, y, on);
        }

        static void Ring(Color32[] b, int cx, int cy, int outer, int inner, bool on = true)
        {
            for (int y = cy - outer; y <= cy + outer; y++)
                for (int x = cx - outer; x <= cx + outer; x++)
                {
                    int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (d2 <= outer * outer && d2 >= inner * inner)
                        Plot(b, x, y, on);
                }
        }

        static void Tri(Color32[] b, float ax, float ay, float bx, float by, float cx, float cy, bool on = true)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx))));
            int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy))));
            int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy))));

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d1 = Edge(ax, ay, bx, by, px, py);
                    float d2 = Edge(bx, by, cx, cy, px, py);
                    float d3 = Edge(cx, cy, ax, ay, px, py);
                    bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
                    bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
                    if (!(hasNeg && hasPos)) Plot(b, x, y, on);
                }
        }

        static float Edge(float x0, float y0, float x1, float y1, float px, float py)
        {
            return (px - x0) * (y1 - y0) - (py - y0) * (x1 - x0);
        }
    }
}
