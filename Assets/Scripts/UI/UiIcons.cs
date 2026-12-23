using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Flat cartoon UI chrome drawn at runtime: crisp rounded rectangles, 4-unit ink outlines,
    /// solid circles and radial arcs with no gradients, no glass and no glow.
    /// </summary>
    public static class UiSprites
    {
        const int S = 64;
        static Sprite _panel;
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _panel = null;
            _hudPlateFill = null;
            _hudPlateRim = null;
            _hudSoftShadow = null;
            _hudPillFill = null;
            _circleFilled = null;
            _circleSoftShadow = null;
            _ringRim = null;
            _ringGlow = null;
            _arcRingThick = null;
            _arcRingThin = null;
            _arcRingThinGlow = null;
        }

        public static Sprite RoundedPanel()
        {
            if (_panel != null) return _panel;

            var px = new Color32[S * S];
            var white = new Color32(255, 255, 255, 255);
            var outline = new Color32(20, 24, 33, 255);
            const float radius = 17f;
            const float outlineWidth = 4.0f;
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

        /// <summary>Flat pure-white 9-sliced rounded rectangle fill for HUD plates (no gradient).</summary>
        public static Sprite HudPlateFill()
        {
            if (_hudPlateFill != null) return _hudPlateFill;

            const int size = 128;
            const float radius = 20f;
            const float inset = 1f;
            const float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sd = RoundedRectSdf(x - half, y - half, half - inset, half - inset, radius);
                    float alpha = Mathf.Clamp01(0.5f - sd);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            _hudPlateFill = MakeSlicedSprite("HudPlateFill", px, size, new Vector4(26f, 26f, 26f, 26f));
            return _hudPlateFill;
        }

        /// <summary>Crisp 9-sliced 4-unit solid outline ring (tint with UiKit.Ink).</summary>
        public static Sprite HudPlateRim()
        {
            if (_hudPlateRim != null) return _hudPlateRim;

            const int size = 128;
            const float radius = 20f;
            const float inset = 1f;
            const float rimThickness = 4.0f;
            const float half = (size - 1) * 0.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sd = RoundedRectSdf(x - half, y - half, half - inset, half - inset, radius);
                    float cov = Mathf.Clamp01(0.5f - sd) * Mathf.Clamp01(sd + rimThickness + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cov * 255f));
                }

            _hudPlateRim = MakeSlicedSprite("HudPlateRim", px, size, new Vector4(26f, 26f, 26f, 26f));
            return _hudPlateRim;
        }

        /// <summary>Crisp hard-edged 9-sliced shadow plate matching HudPlateFill.</summary>
        public static Sprite HudSoftShadow()
        {
            if (_hudSoftShadow != null) return _hudSoftShadow;
            _hudSoftShadow = HudPlateFill();
            return _hudSoftShadow;
        }

        /// <summary>Compact 9-sliced capsule fill for small pills, lap pips and progress bars.</summary>
        public static Sprite HudPillFill()
        {
            if (_hudPillFill != null) return _hudPillFill;

            const int size = 64;
            const float radius = 14f;
            const float inset = 1f;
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

        /// <summary>Flat anti-aliased solid white disc for round HUD slots, dials and minimap dots.</summary>
        public static Sprite CircleFilled()
        {
            if (_circleFilled != null) return _circleFilled;

            const int size = 128;
            const float half = (size - 1) * 0.5f;
            const float radius = half - 1.5f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float alpha = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            _circleFilled = MakeSprite("HudCircleFilled", px, size);
            return _circleFilled;
        }

        /// <summary>Hard-edged disc used for the 6-unit ink drop shadow behind circular widgets.</summary>
        public static Sprite CircleSoftShadow()
        {
            if (_circleSoftShadow != null) return _circleSoftShadow;
            _circleSoftShadow = CircleFilled();
            return _circleSoftShadow;
        }

        /// <summary>Crisp 4-unit solid circular ink outline for round slots, dials and buttons.</summary>
        public static Sprite RingRim()
        {
            if (_ringRim != null) return _ringRim;

            const int size = 128;
            const float half = (size - 1) * 0.5f;
            const float outerR = half - 1.5f;
            const float innerR = outerR - 4.2f;
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float cov = Mathf.Clamp01(outerR - d + 0.5f) * Mathf.Clamp01(d - innerR + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cov * 255f));
                }

            _ringRim = MakeSprite("HudRingRim", px, size);
            return _ringRim;
        }

        /// <summary>Crisp outer accent ring kept for compatibility (no fuzzy glow).</summary>
        public static Sprite RingGlow()
        {
            if (_ringGlow != null) return _ringGlow;
            _ringGlow = RingRim();
            return _ringGlow;
        }

        /// <summary>Thick flat anti-aliased annulus (256px) for radial speedometer and boost rings.</summary>
        public static Sprite ArcRingThick()
        {
            if (_arcRingThick != null) return _arcRingThick;
            _arcRingThick = MakeAnnulus("HudArcRingThick", 256, 98f, 118f);
            return _arcRingThick;
        }

        /// <summary>Thinner concentric flat annulus (256px) for inner boost/reload arc.</summary>
        public static Sprite ArcRingThin()
        {
            if (_arcRingThin != null) return _arcRingThin;
            _arcRingThin = MakeAnnulus("HudArcRingThin", 256, 78f, 91f);
            return _arcRingThin;
        }

        /// <summary>Kept for API compatibility; returns crisp thin annulus with no blur.</summary>
        public static Sprite ArcRingThinGlow()
        {
            if (_arcRingThinGlow != null) return _arcRingThinGlow;
            _arcRingThinGlow = ArcRingThin();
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
                    float alpha = Mathf.Clamp01(outerR - d + 0.65f) * Mathf.Clamp01(d - innerR + 0.65f);
                    if (alpha <= 0.002f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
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
    /// Runtime-drawn glyphs for the touch controls and HUD buttons: flat white silhouettes on
    /// transparent, tinted by the UI (plus the flat yellow/ink coin glyph).
    /// </summary>
    public static class UiIcons
    {
        const int Size = 64;
        static readonly Color32 On = new Color32(255, 255, 255, 255);
        static readonly Color32 Off = new Color32(0, 0, 0, 0);

        static Sprite _gas, _down, _brake, _drift, _cannon, _restart, _pause, _play, _coin, _flame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _gas = null;
            _down = null;
            _brake = null;
            _drift = null;
            _cannon = null;
            _restart = null;
            _pause = null;
            _play = null;
            _coin = null;
            _flame = null;
        }

        /// <summary>Flat cartoon gold coin matching UiKit.Coin (#FFD028 face, #D99A00 ring, ink edge).</summary>
        public static Sprite Coin()
        {
            if (_coin != null) return _coin;

            const float half = (Size - 1) * 0.5f;
            var buffer = new Color32[Size * Size];
            var ink = new Color32(0x14, 0x18, 0x21, 255);
            var rim = new Color32(0xD9, 0x9A, 0x00, 255);
            var face = new Color32(0xFF, 0xD0, 0x28, 255);

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(29.5f - r);
                    if (alpha <= 0.002f) continue;

                    Color32 c = r > 25.5f ? ink : (r > 19.5f ? rim : face);
                    c.a = (byte)Mathf.RoundToInt(alpha * 255f);
                    buffer[y * Size + x] = c;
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

        /// <summary>Double chevron up for GAS / UP.</summary>
        public static Sprite Gas()
        {
            if (_gas != null) return _gas;
            return _gas = Make(b =>
            {
                Tri(b, 32, 60, 10, 36, 54, 36);
                Tri(b, 32, 34, 10, 10, 54, 10);
            });
        }

        /// <summary>Double chevron down for dive.</summary>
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
                RectFill(b, 0, 40, 63, 63, false);
                Tri(b, 60, 46, 44, 42, 52, 24);
                RectFill(b, 8, 50, 20, 55);
                RectFill(b, 16, 58, 28, 62);
            });
        }

        /// <summary>Tank barrel with a muzzle blast for the FIRE pedal.</summary>
        public static Sprite Cannon()
        {
            if (_cannon != null) return _cannon;
            return _cannon = Make(b =>
            {
                RectFill(b, 6, 24, 34, 40);
                RectFill(b, 34, 28, 48, 36);
                Tri(b, 62, 32, 48, 18, 48, 46);
                RectFill(b, 12, 29, 20, 35, false);
            });
        }

        /// <summary>Circular arrow for restart.</summary>
        public static Sprite Restart()
        {
            if (_restart != null) return _restart;
            return _restart = Make(b =>
            {
                Ring(b, 32, 32, 24, 15);
                Tri(b, 32, 32, 64, 32, 64, 64, false);
                Tri(b, 60, 44, 42, 52, 48, 30);
            });
        }

        /// <summary>Two solid vertical bars for pause.</summary>
        public static Sprite Pause()
        {
            if (_pause != null) return _pause;
            return _pause = Make(b =>
            {
                RectFill(b, 15, 12, 27, 52);
                RectFill(b, 37, 12, 49, 52);
            });
        }

        /// <summary>Right-pointing play triangle.</summary>
        public static Sprite Play()
        {
            if (_play != null) return _play;
            return _play = Make(b =>
            {
                Tri(b, 18, 12, 18, 52, 52, 32);
            });
        }

        /// <summary>Chunky flat lightning/boost bolt for inside the speed dial.</summary>
        public static Sprite Flame()
        {
            if (_flame != null) return _flame;
            return _flame = Make(b =>
            {
                // Clean twin-triangle bolt pointing down-left to top-right.
                Tri(b, 38, 60, 14, 30, 34, 30);
                Tri(b, 26, 4, 50, 34, 30, 34);
                RectFill(b, 26, 28, 38, 36);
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
