using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Runtime-generated glyph icons for the power-ups. The project ships no image assets, so each
    /// icon is rasterised into a small texture with the shape helpers below and cached as a sprite.
    /// All glyphs are white on transparent — back them with the power's display colour in the UI.
    /// </summary>
    public static class PowerUpIcons
    {
        const int Size = 64;
        static readonly Color32 On = new Color32(255, 255, 255, 255);
        static readonly Color32 Off = new Color32(0, 0, 0, 0);
        static readonly Dictionary<PowerUpType, Sprite> Cache = new Dictionary<PowerUpType, Sprite>();

        public static Sprite Get(PowerUpType type)
        {
            if (type == PowerUpType.None) return null;

            Sprite sprite;
            // Unity's fake-null covers textures destroyed on play-mode exit, so stale cache
            // entries are simply redrawn on the next race.
            if (Cache.TryGetValue(type, out sprite) && sprite != null) return sprite;

            var buffer = new Color32[Size * Size];
            switch (type)
            {
                case PowerUpType.EMP: Ring(buffer,32,32,28,25); Turbo(buffer); break;
                case PowerUpType.Grapple:
                    Ring(buffer,32,22,16,9); Line(buffer,32,34,32,59,7); Line(buffer,18,55,46,55,6); break;
                case PowerUpType.Pulse: Magnet(buffer); Ring(buffer,32,32,31,29); break;
                case PowerUpType.Smoke:
                    for(int i=0;i<4;i++) Circle(buffer,18+7*i,15+10*i,9+i);
                    break;
                case PowerUpType.Gravity:
                    for(int i=6;i<31;i+=10) Ring(buffer,32,32,i,i-4);
                    break;
                case PowerUpType.Ignition:
                    Tri(buffer,12,20,36,60,52,20); Circle(buffer,32,22,20); Circle(buffer,32,19,9,false); break;
                case PowerUpType.WaterCannon:
                    for(int i=-1;i<=1;i++) Line(buffer,8,32+i*6,56,32+i*21,6); break;
                case PowerUpType.Theft:
                    Line(buffer,10,20,53,20,6); Line(buffer,10,44,53,44,6);
                    Tri(buffer,7,20,23,30,23,10); Tri(buffer,57,44,41,54,41,34); break;
                case PowerUpType.Turbo: Turbo(buffer); break;
                case PowerUpType.Shield: Shield(buffer); break;
                case PowerUpType.Rocket: Rocket(buffer); break;
                case PowerUpType.Banana: Banana(buffer); break;
                case PowerUpType.Oil: Oil(buffer); break;
                case PowerUpType.Whirlpool:
                    for (float a = 0; a < 16; a += 0.06f)
                        Circle(buffer, 32 + Mathf.RoundToInt(Mathf.Cos(a) * a * 1.6f),
                            32 + Mathf.RoundToInt(Mathf.Sin(a) * a * 1.6f), 3);
                    break;
                case PowerUpType.Thundercloud:
                    Circle(buffer, 18, 38, 11);
                    Circle(buffer, 33, 44, 14);
                    Circle(buffer, 46, 38, 11);
                    Tri(buffer, 26, 31, 42, 31, 19, 14);
                    Tri(buffer, 23, 19, 40, 19, 25, 4);
                    break;
                case PowerUpType.FoamWall:
                    for (int row = 0; row < 3; row++)
                        for (int col = 0; col < 4; col++) Circle(buffer, 12 + 13 * col, 16 + 14 * row, 6);
                    break;
                case PowerUpType.Shockwave: Shockwave(buffer); break;
                case PowerUpType.Freeze: Freeze(buffer); break;
                case PowerUpType.Magnet: Magnet(buffer); break;
                case PowerUpType.Giant: Giant(buffer); break;
                case PowerUpType.Teleport: Teleport(buffer); break;
                case PowerUpType.Mine: Mine(buffer); break;
                case PowerUpType.Tornado: Tornado(buffer); break;
                case PowerUpType.Ghost: Ghost(buffer); break;
                case PowerUpType.Bullets: Bullets(buffer); break;
                case PowerUpType.GuidedMissile: GuidedMissile(buffer); break;
                case PowerUpType.Arrow: Arrow(buffer); break;
                case PowerUpType.SwordGuard: SwordGuard(buffer); break;
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PowerIcon_" + type
            };
            tex.SetPixels32(buffer);
            tex.Apply();

            sprite = Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.name = "Icon_" + type;
            Cache[type] = sprite;
            return sprite;
        }

        // ---- glyphs (y = 0 is the bottom of the icon) -----------------------------------
        static void Turbo(Color32[] b)
        {
            // Lightning bolt.
            Tri(b, 40, 58, 16, 28, 33, 28);
            Tri(b, 27, 36, 48, 36, 22, 6);
        }

        static void Shield(Color32[] b)
        {
            RectFill(b, 16, 34, 48, 52);
            Tri(b, 16, 34, 48, 34, 32, 8);
        }

        static void Rocket(Color32[] b)
        {
            Tri(b, 22, 42, 42, 42, 32, 60);      // nose
            RectFill(b, 24, 22, 40, 44);          // body
            Tri(b, 24, 22, 24, 34, 12, 16);       // fin left
            Tri(b, 40, 22, 40, 34, 52, 16);       // fin right
            Tri(b, 26, 20, 38, 20, 32, 6);        // flame
        }

        static void Banana(Color32[] b)
        {
            // Crescent: a disc with a second disc bitten out of the top.
            Circle(b, 32, 30, 20);
            Circle(b, 32, 42, 20, false);
        }

        static void Oil(Color32[] b)
        {
            // Droplet, tip up.
            Circle(b, 32, 24, 14);
            Tri(b, 19, 32, 45, 32, 32, 58);
        }

        static void Shockwave(Color32[] b)
        {
            Ring(b, 32, 32, 27, 21);
            Ring(b, 32, 32, 17, 12);
            Circle(b, 32, 32, 6);
        }

        static void Freeze(Color32[] b)
        {
            // Six-spoke snowflake.
            Line(b, 32, 6, 32, 58, 5f);
            Line(b, 10, 20, 54, 44, 5f);
            Line(b, 10, 44, 54, 20, 5f);
            Circle(b, 32, 32, 5);
        }

        static void Magnet(Color32[] b)
        {
            // Horseshoe opening downward.
            Ring(b, 32, 38, 20, 10);
            RectFill(b, 0, 0, Size - 1, 37, false);
            RectFill(b, 12, 16, 22, 39);
            RectFill(b, 42, 16, 52, 39);
        }

        static void Giant(Color32[] b)
        {
            // Grow arrow.
            Tri(b, 12, 34, 52, 34, 32, 58);
            RectFill(b, 25, 8, 39, 34);
        }

        static void Teleport(Color32[] b)
        {
            // Warp chevrons.
            Tri(b, 14, 16, 14, 48, 34, 32);
            Tri(b, 32, 16, 32, 48, 52, 32);
        }

        static void Bullets(Color32[] b)
        {
            // Three slugs flying diagonally.
            for (int i = 0; i < 3; i++)
            {
                int ox = 10 + i * 14;
                int oy = 42 - i * 12;
                Circle(b, ox + 4, oy, 5);
                RectFill(b, ox + 4, oy - 5, ox + 16, oy + 5);
                Tri(b, ox + 16, oy - 5, ox + 16, oy + 5, ox + 22, oy);
            }
        }

        static void GuidedMissile(Color32[] b)
        {
            // Rocket in a targeting ring.
            Ring(b, 32, 32, 28, 24);
            Tri(b, 24, 40, 40, 40, 32, 54);       // nose
            RectFill(b, 26, 22, 38, 42);          // body
            Tri(b, 26, 22, 26, 32, 16, 16);       // fins
            Tri(b, 38, 22, 38, 32, 48, 16);
            Tri(b, 28, 20, 36, 20, 32, 8);        // flame
        }

        static void Mine(Color32[] b)
        {
            // Spiked ball with a lit fuse.
            Circle(b, 32, 28, 15);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                float dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                Line(b, 32 + dx * 14f, 28 + dy * 14f, 32 + dx * 22f, 28 + dy * 22f, 5f);
            }
            Line(b, 32, 42, 38, 52, 3f);          // fuse
            Circle(b, 40, 55, 4);                 // spark
        }

        static void Tornado(Color32[] b)
        {
            // Funnel of shrinking bars with a curl at the tip.
            RectFill(b, 8, 48, 56, 56);
            RectFill(b, 14, 38, 50, 44);
            RectFill(b, 20, 28, 44, 34);
            RectFill(b, 26, 18, 40, 24);
            RectFill(b, 30, 8, 38, 14);
        }

        static void Ghost(Color32[] b)
        {
            // Rounded sheet with a wavy hem and two punched-out eyes.
            Circle(b, 32, 40, 18);
            RectFill(b, 14, 14, 50, 40);
            for (int i = 0; i < 4; i++)
                Circle(b, 18 + i * 10, 13, 5);
            Circle(b, 25, 42, 4, false);          // eyes
            Circle(b, 39, 42, 4, false);
        }

        static void Arrow(Color32[] b)
        {
            Line(b, 14, 14, 46, 46, 5f);          // shaft
            Tri(b, 58, 58, 38, 50, 50, 38);       // head
            Line(b, 10, 22, 20, 12, 4f);          // fletching
            Line(b, 6, 16, 16, 6, 4f);
        }

        static void SwordGuard(Color32[] b)
        {
            // Crossed blades.
            Line(b, 14, 54, 50, 18, 6f);
            Line(b, 50, 54, 14, 18, 6f);
            RectFill(b, 10, 50, 22, 58, false);
            Line(b, 10, 14, 22, 26, 4f);          // hilts
            Line(b, 54, 14, 42, 26, 4f);
            Circle(b, 32, 36, 5);
        }

        // ---- rasterisers ----------------------------------------------------------------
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

        static void Circle(Color32[] b, int cx, int cy, int r, bool on = true)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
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

        static void Line(Color32[] b, float x0, float y0, float x1, float y1, float thickness, bool on = true)
        {
            float half = thickness * 0.5f;
            var a = new Vector2(x0, y0);
            var v = new Vector2(x1 - x0, y1 - y0);
            float len2 = v.sqrMagnitude;

            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1) - half));
            int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(x0, x1) + half));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - half));
            int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + half));

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, v) / len2) : 0f;
                    if ((p - (a + v * t)).sqrMagnitude <= half * half)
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
                    float d1 = EdgeFn(ax, ay, bx, by, px, py);
                    float d2 = EdgeFn(bx, by, cx, cy, px, py);
                    float d3 = EdgeFn(cx, cy, ax, ay, px, py);
                    bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
                    bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
                    if (!(hasNeg && hasPos)) Plot(b, x, y, on);
                }
        }

        static float EdgeFn(float x0, float y0, float x1, float y1, float px, float py)
        {
            return (px - x0) * (y1 - y0) - (py - y0) * (x1 - x0);
        }
    }
}
