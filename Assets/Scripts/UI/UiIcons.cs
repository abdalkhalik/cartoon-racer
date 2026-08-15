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

        static Sprite _gas, _brake, _drift, _restart;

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
