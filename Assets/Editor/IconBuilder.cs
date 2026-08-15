using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Draws the game's app icon in code and assigns it to the Android player settings — same rule
    /// as everything else in this project: zero imported art. Three images are produced:
    ///   AppIcon            the full square icon (legacy / round)
    ///   AppIcon_Background the flat backdrop for Android adaptive icons
    ///   AppIcon_Foreground the car, padded into the adaptive icon's safe circle
    /// The subject is a front-on cartoon racer whose headlights read as eyes at 48 px.
    /// </summary>
    public static class IconBuilder
    {
        const int Size = 512;
        const string Folder = "Assets/Icons";

        // Palette lifted from the in-game look so the icon matches the first screen you see.
        static readonly Color32 Sky = new Color32(84, 190, 255, 255);
        static readonly Color32 SkyDeep = new Color32(46, 156, 236, 255);
        static readonly Color32 Grass = new Color32(112, 212, 92, 255);
        static readonly Color32 GrassDark = new Color32(76, 168, 66, 255);
        static readonly Color32 Road = new Color32(74, 76, 92, 255);
        static readonly Color32 RoadDark = new Color32(56, 58, 72, 255);
        static readonly Color32 BodyRed = new Color32(242, 61, 71, 255);
        static readonly Color32 BodyDark = new Color32(196, 38, 52, 255);
        static readonly Color32 Glass = new Color32(150, 220, 255, 255);
        static readonly Color32 Tyre = new Color32(38, 38, 46, 255);
        static readonly Color32 Chrome = new Color32(226, 230, 238, 255);
        static readonly Color32 Gold = new Color32(255, 205, 52, 255);
        static readonly Color32 Ink = new Color32(28, 26, 40, 255);
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        [MenuItem("Cartoon Racer/Rebuild App Icon")]
        public static void RebuildMenu()
        {
            EnsureIcons(true);
            Debug.Log("[IconBuilder] icon rebuilt");
        }

        /// <summary>Generates the icon assets if missing and applies them to Android.</summary>
        public static void EnsureIcons(bool force = false)
        {
            Directory.CreateDirectory(Folder);

            string full = Folder + "/AppIcon.png";
            string back = Folder + "/AppIcon_Background.png";
            string fore = Folder + "/AppIcon_Foreground.png";

            if (force || !File.Exists(full)) Write(full, Compose(true, true, false));
            if (force || !File.Exists(back)) Write(back, Compose(true, false, false));
            if (force || !File.Exists(fore)) Write(fore, Compose(false, true, true));

            AssetDatabase.Refresh();
            var texFull = Import(full);
            var texBack = Import(back);
            var texFore = Import(fore);
            if (texFull == null) return;

            Apply(texFull, texBack, texFore);
        }

        // =============================================================================
        static void Apply(Texture2D full, Texture2D background, Texture2D foreground)
        {
            var target = NamedBuildTarget.Android;

            // The plain icon list is what every launcher falls back to, and it is the only icon
            // API guaranteed present across Unity versions. One texture per required size.
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
            int count = sizes != null && sizes.Length > 0 ? sizes.Length : 1;
            var list = new Texture2D[count];
            for (int i = 0; i < count; i++) list[i] = full;
            PlayerSettings.SetIcons(target, list, IconKind.Any);

            TryAdaptiveIcons(background, foreground);
        }

        /// <summary>
        /// Android 8+ adaptive icons are nicer (the launcher masks and parallaxes the two layers),
        /// but the kind enum lives in the Android editor extension, which is not referenced by
        /// this assembly. Reflection keeps the build working whether or not it is available.
        /// </summary>
        static void TryAdaptiveIcons(Texture2D background, Texture2D foreground)
        {
            if (background == null || foreground == null) return;

            try
            {
                var kindType = System.Type.GetType(
                    "UnityEditor.Android.AndroidPlatformIconKind, UnityEditor.Android.Extensions");
                if (kindType == null) return;

                var adaptive = kindType.GetProperty("Adaptive",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (adaptive == null) return;
                object kind = adaptive.GetValue(null);

                var get = typeof(PlayerSettings).GetMethod("GetPlatformIcons",
                    new[] { typeof(NamedBuildTarget), typeof(PlatformIconKind) });
                var set = typeof(PlayerSettings).GetMethod("SetPlatformIcons",
                    new[] { typeof(NamedBuildTarget), typeof(PlatformIconKind), typeof(PlatformIcon[]) });
                if (get == null || set == null) return;

                var icons = (PlatformIcon[])get.Invoke(null, new object[] { NamedBuildTarget.Android, kind });
                if (icons == null) return;

                for (int i = 0; i < icons.Length; i++)
                    icons[i].SetTextures(background, foreground);

                set.Invoke(null, new object[] { NamedBuildTarget.Android, kind, icons });
                Debug.Log("[IconBuilder] adaptive icons applied (" + icons.Length + " densities)");
            }
            catch (System.Exception e)
            {
                // Never fail a build over a nice-to-have icon variant.
                Debug.LogWarning("[IconBuilder] adaptive icons skipped: " + e.Message);
            }
        }

        static Texture2D Import(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = Size;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Write(string path, Color32[] pixels)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // =============================================================================
        /// <summary>
        /// Paints the icon. <paramref name="safeInset"/> shrinks the subject into the middle
        /// ~66% that Android adaptive icons are guaranteed not to crop.
        /// </summary>
        static Color32[] Compose(bool backdrop, bool subject, bool safeInset)
        {
            var b = new Color32[Size * Size];
            for (int i = 0; i < b.Length; i++) b[i] = Clear;

            if (backdrop) Backdrop(b);
            if (subject)
            {
                float scale = safeInset ? 0.66f : 1f;
                Car(b, scale);
            }
            return b;
        }

        static void Backdrop(Color32[] b)
        {
            // Sky with a soft vertical fade.
            for (int y = 0; y < Size; y++)
            {
                float t = y / (float)Size;
                Color32 c = Lerp(SkyDeep, Sky, Mathf.SmoothStep(0f, 1f, t));
                for (int x = 0; x < Size; x++) b[y * Size + x] = c;
            }

            // Sunburst rays behind the car — cheap energy, still legible when tiny.
            Rays(b, Size / 2, (int)(Size * 0.60f), 12, new Color32(255, 236, 170, 60));

            // Rolling ground, then the road the car sits on.
            Ellipse(b, Size / 2, (int)(Size * 0.10f), (int)(Size * 0.95f), (int)(Size * 0.42f), Grass);
            Ellipse(b, (int)(Size * 0.14f), (int)(Size * 0.30f), (int)(Size * 0.30f), (int)(Size * 0.16f), GrassDark);
            Ellipse(b, (int)(Size * 0.88f), (int)(Size * 0.32f), (int)(Size * 0.32f), (int)(Size * 0.17f), GrassDark);

            // Road wedge running to the horizon.
            Trapezoid(b, (int)(Size * 0.24f), (int)(Size * 0.76f), (int)(Size * 0.44f),
                      (int)(Size * 0.58f), 0, (int)(Size * 0.34f), Road);
            // Centre dashes.
            for (int d = 0; d < 3; d++)
            {
                int y0 = (int)(Size * (0.03f + d * 0.11f));
                int h = (int)(Size * (0.045f + d * 0.012f));
                int w = (int)(Size * (0.028f + d * 0.012f));
                RectFill(b, Size / 2 - w, y0, Size / 2 + w, y0 + h, White);
            }

            // Chequered strip along the very bottom.
            int band = (int)(Size * 0.075f);
            int cell = band / 2;
            for (int x = 0; x < Size; x += cell)
                for (int y = 0; y < band; y += cell)
                {
                    bool dark = ((x / cell) + (y / cell)) % 2 == 0;
                    RectFill(b, x, y, x + cell - 1, y + cell - 1, dark ? Ink : White);
                }

            RoundMask(b, (int)(Size * 0.16f));
        }

        /// <summary>Front-on cartoon racer: big grin of a grille, headlights for eyes.</summary>
        static void Car(Color32[] b, float scale)
        {
            int cx = Size / 2;
            int cy = (int)(Size * 0.44f);

            System.Func<float, int> S = f => Mathf.RoundToInt(f * Size * scale);

            // Shadow puddle.
            Ellipse(b, cx, cy - S(0.20f), S(0.62f), S(0.10f), new Color32(0, 0, 0, 70));

            // Wheels first, so the body overlaps them.
            RoundRect(b, cx - S(0.36f), cy - S(0.24f), cx - S(0.20f), cy + S(0.06f), S(0.05f), Tyre);
            RoundRect(b, cx + S(0.20f), cy - S(0.24f), cx + S(0.36f), cy + S(0.06f), S(0.05f), Tyre);

            // Cabin + windscreen.
            RoundRect(b, cx - S(0.20f), cy + S(0.10f), cx + S(0.20f), cy + S(0.30f), S(0.09f), BodyRed);
            RoundRect(b, cx - S(0.15f), cy + S(0.13f), cx + S(0.15f), cy + S(0.26f), S(0.06f), Glass);
            // A highlight streak across the glass sells the cartoon shine.
            Parallelogram(b, cx - S(0.13f), cy + S(0.14f), S(0.07f), S(0.11f), S(0.05f),
                          new Color32(255, 255, 255, 150));

            // Main body.
            RoundRect(b, cx - S(0.34f), cy - S(0.14f), cx + S(0.34f), cy + S(0.14f), S(0.10f), BodyRed);
            // Lower shade band for a hint of form.
            RoundRect(b, cx - S(0.33f), cy - S(0.14f), cx + S(0.33f), cy - S(0.04f), S(0.07f), BodyDark);

            // Headlight "eyes".
            Ellipse(b, cx - S(0.20f), cy + S(0.03f), S(0.11f), S(0.09f), White);
            Ellipse(b, cx + S(0.20f), cy + S(0.03f), S(0.11f), S(0.09f), White);
            Ellipse(b, cx - S(0.19f), cy + S(0.02f), S(0.055f), S(0.05f), Ink);
            Ellipse(b, cx + S(0.21f), cy + S(0.02f), S(0.055f), S(0.05f), Ink);
            Ellipse(b, cx - S(0.215f), cy + S(0.045f), S(0.022f), S(0.02f), White);
            Ellipse(b, cx + S(0.185f), cy + S(0.045f), S(0.022f), S(0.02f), White);

            // Grille grin + bumper.
            RoundRect(b, cx - S(0.13f), cy - S(0.10f), cx + S(0.13f), cy - S(0.02f), S(0.035f), Ink);
            RoundRect(b, cx - S(0.30f), cy - S(0.18f), cx + S(0.30f), cy - S(0.11f), S(0.03f), Chrome);

            // Racing number roundel on the roof.
            Ellipse(b, cx, cy + S(0.235f), S(0.055f), S(0.05f), Gold);

            // Bold outline pass keeps it readable at launcher size.
            Outline(b, S(0.012f));
        }

        // =============================================================================
        //  raster helpers — all operate on the flat Color32 buffer
        // =============================================================================
        static void Plot(Color32[] b, int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            if (c.a == 255) { b[y * Size + x] = c; return; }
            if (c.a == 0) return;
            b[y * Size + x] = Blend(b[y * Size + x], c);
        }

        static Color32 Blend(Color32 dst, Color32 src)
        {
            float a = src.a / 255f;
            return new Color32(
                (byte)(dst.r * (1f - a) + src.r * a),
                (byte)(dst.g * (1f - a) + src.g * a),
                (byte)(dst.b * (1f - a) + src.b * a),
                (byte)Mathf.Max(dst.a, src.a));
        }

        static Color32 Lerp(Color32 a, Color32 c, float t)
        {
            return new Color32(
                (byte)Mathf.Lerp(a.r, c.r, t),
                (byte)Mathf.Lerp(a.g, c.g, t),
                (byte)Mathf.Lerp(a.b, c.b, t),
                255);
        }

        static void RectFill(Color32[] b, int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                    Plot(b, x, y, c);
        }

        static void RoundRect(Color32[] b, int x0, int y0, int x1, int y1, int r, Color32 c)
        {
            r = Mathf.Max(0, Mathf.Min(r, Mathf.Min(x1 - x0, y1 - y0) / 2));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int dx = x < x0 + r ? x0 + r - x : (x > x1 - r ? x - (x1 - r) : 0);
                    int dy = y < y0 + r ? y0 + r - y : (y > y1 - r ? y - (y1 - r) : 0);
                    if (dx * dx + dy * dy <= r * r) Plot(b, x, y, c);
                }
        }

        static void Ellipse(Color32[] b, int cx, int cy, int rx, int ry, Color32 c)
        {
            if (rx <= 0 || ry <= 0) return;
            for (int y = cy - ry; y <= cy + ry; y++)
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    float nx = (x - cx) / (float)rx;
                    float ny = (y - cy) / (float)ry;
                    if (nx * nx + ny * ny <= 1f) Plot(b, x, y, c);
                }
        }

        /// <summary>A road-shaped wedge: narrow at the top, wide at the bottom.</summary>
        static void Trapezoid(Color32[] b, int topX0, int topX1, int botX0, int botX1,
                              int yBottom, int yTop, Color32 c)
        {
            for (int y = yBottom; y <= yTop; y++)
            {
                float t = (y - yBottom) / (float)Mathf.Max(1, yTop - yBottom);
                int x0 = Mathf.RoundToInt(Mathf.Lerp(botX0, topX0, t));
                int x1 = Mathf.RoundToInt(Mathf.Lerp(botX1, topX1, t));
                for (int x = x0; x <= x1; x++) Plot(b, x, y, c);
            }
        }

        static void Parallelogram(Color32[] b, int x, int y, int w, int h, int skew, Color32 c)
        {
            for (int j = 0; j < h; j++)
            {
                int off = Mathf.RoundToInt(skew * (j / (float)Mathf.Max(1, h)));
                for (int i = 0; i < w; i++) Plot(b, x + i + off, y + j, c);
            }
        }

        /// <summary>
        /// Sunburst behind the car. Each ray is a solid triangle from the centre — plotting in
        /// polar steps instead left visible gaps and moire at this resolution.
        /// </summary>
        static void Rays(Color32[] b, int cx, int cy, int count, Color32 c)
        {
            float reach = Size * 1.6f;
            float half = Mathf.PI / count * 0.42f;      // ray half-width in radians
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * Mathf.PI * 2f;
                Triangle(b, cx, cy,
                    cx + Mathf.Cos(a - half) * reach, cy + Mathf.Sin(a - half) * reach,
                    cx + Mathf.Cos(a + half) * reach, cy + Mathf.Sin(a + half) * reach, c);
            }
        }

        static void Triangle(Color32[] b, float ax, float ay, float bx, float by, float cx2, float cy2, Color32 c)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx2))));
            int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx2))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy2))));
            int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy2))));

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d1 = Edge(ax, ay, bx, by, px, py);
                    float d2 = Edge(bx, by, cx2, cy2, px, py);
                    float d3 = Edge(cx2, cy2, ax, ay, px, py);
                    bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
                    bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
                    if (!(neg && pos)) Plot(b, x, y, c);
                }
        }

        static float Edge(float x0, float y0, float x1, float y1, float px, float py)
        {
            return (px - x0) * (y1 - y0) - (py - y0) * (x1 - x0);
        }

        /// <summary>Rounds the square off so the icon looks right in launchers that do not mask.</summary>
        static void RoundMask(Color32[] b, int radius)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int dx = x < radius ? radius - x : (x > Size - 1 - radius ? x - (Size - 1 - radius) : 0);
                    int dy = y < radius ? radius - y : (y > Size - 1 - radius ? y - (Size - 1 - radius) : 0);
                    if (dx * dx + dy * dy > radius * radius) b[y * Size + x] = Clear;
                }
        }

        /// <summary>Dark keyline around every opaque shape — the cartoon look, and it reads small.</summary>
        static void Outline(Color32[] b, int thickness)
        {
            if (thickness < 1) thickness = 1;
            var copy = (Color32[])b.Clone();
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (copy[y * Size + x].a < 8) continue;
                    bool edge = false;
                    for (int k = 1; k <= thickness && !edge; k++)
                    {
                        edge = Alpha(copy, x + k, y) < 8 || Alpha(copy, x - k, y) < 8
                            || Alpha(copy, x, y + k) < 8 || Alpha(copy, x, y - k) < 8;
                    }
                    if (edge) b[y * Size + x] = Ink;
                }
        }

        static byte Alpha(Color32[] b, int x, int y)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return 0;
            return b[y * Size + x].a;
        }
    }
}
