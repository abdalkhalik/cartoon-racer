using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Deterministic noise, PRNG and colour-baking utilities shared across the scenery kit.
    /// Never touches <see cref="UnityEngine.Random"/> so mesh generation never perturbs track scatter.
    /// </summary>
    public static class SceneryNoise
    {
        public static float Hash(int x, int y, int seed = 0)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return (h & 0x00FFFFFFu) * (1f / 16777216f);
        }

        public static float Hash(int x, int y, int z, int seed = 0)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return (h & 0x00FFFFFFu) * (1f / 16777216f);
        }

        public static float Value2D(float x, float y, int seed = 0)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            float a = Hash(ix, iy, seed);
            float b = Hash(ix + 1, iy, seed);
            float c = Hash(ix, iy + 1, seed);
            float d = Hash(ix + 1, iy + 1, seed);

            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        public static float Value3D(float x, float y, float z, int seed = 0)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            int iz = Mathf.FloorToInt(z);
            float fx = x - ix;
            float fy = y - iy;
            float fz = z - iz;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);
            float uz = fz * fz * (3f - 2f * fz);

            float c000 = Hash(ix, iy, iz, seed);
            float c100 = Hash(ix + 1, iy, iz, seed);
            float c010 = Hash(ix, iy + 1, iz, seed);
            float c110 = Hash(ix + 1, iy + 1, iz, seed);
            float c001 = Hash(ix, iy, iz + 1, seed);
            float c101 = Hash(ix + 1, iy, iz + 1, seed);
            float c011 = Hash(ix, iy + 1, iz + 1, seed);
            float c111 = Hash(ix + 1, iy + 1, iz + 1, seed);

            float x00 = Mathf.Lerp(c000, c100, ux);
            float x10 = Mathf.Lerp(c010, c110, ux);
            float x01 = Mathf.Lerp(c001, c101, ux);
            float x11 = Mathf.Lerp(c011, c111, ux);

            return Mathf.Lerp(Mathf.Lerp(x00, x10, uy), Mathf.Lerp(x01, x11, uy), uz);
        }

        public static float Fbm2D(float x, float y, int octaves = 3, int seed = 0)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            float px = x;
            float py = y;

            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Value2D(px, py, seed + o * 97);
                norm += amp;
                // Mild domain rotation prevents grid-aligned ridges.
                float nx = 0.80f * px - 0.60f * py;
                float ny = 0.60f * px + 0.80f * py;
                px = nx * 2.03f + 13.7f;
                py = ny * 2.03f + 29.1f;
                amp *= 0.5f;
            }
            return norm > 0f ? sum / norm : 0f;
        }

        public static float Ridged2D(float x, float y, int octaves = 3, int seed = 0)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            float px = x;
            float py = y;

            for (int o = 0; o < octaves; o++)
            {
                float n = Value2D(px, py, seed + o * 131);
                float r = 1f - Mathf.Abs(n * 2f - 1f);
                sum += amp * r * r;
                norm += amp;
                float nx = 0.80f * px - 0.60f * py;
                float ny = 0.60f * px + 0.80f * py;
                px = nx * 2.02f + 17.3f;
                py = ny * 2.02f + 41.9f;
                amp *= 0.5f;
            }
            return norm > 0f ? sum / norm : 0f;
        }

        public static float Fbm3D(float x, float y, float z, int octaves = 3, int seed = 0)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            float freq = 1f;

            for (int o = 0; o < octaves; o++)
            {
                sum += amp * Value3D(x * freq + o * 11.3f, y * freq + o * 23.7f, z * freq + o * 37.1f, seed + o * 59);
                norm += amp;
                freq *= 2.05f;
                amp *= 0.5f;
            }
            return norm > 0f ? sum / norm : 0f;
        }

        public static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        public static float SmootherStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        public static Color ShadeColor(Color baseCol, float ao, float topHighlight, float jitter)
        {
            float mul = Mathf.Clamp(ao * (1f + topHighlight + jitter), 0.25f, 1.35f);
            return new Color(
                Mathf.Clamp01(baseCol.r * mul),
                Mathf.Clamp01(baseCol.g * mul),
                Mathf.Clamp01(baseCol.b * mul),
                1f);
        }

        public static Color JitterColor(Color c, float amount, System.Random rng)
        {
            float dr = ((float)rng.NextDouble() * 2f - 1f) * amount;
            float dg = ((float)rng.NextDouble() * 2f - 1f) * amount * 0.85f;
            float db = ((float)rng.NextDouble() * 2f - 1f) * amount * 0.7f;
            return new Color(
                Mathf.Clamp01(c.r + dr),
                Mathf.Clamp01(c.g + dg),
                Mathf.Clamp01(c.b + db),
                1f);
        }

        public static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }

    /// <summary>
    /// Lightweight vertex-coloured mesh accumulator supporting both flat-faceted chunks (rocks, mesas)
    /// and smooth-shaded organic pieces (cacti, dead trees, shrubs) in a single baked Mesh.
    /// </summary>
    public sealed class SceneryMeshBuilder
    {
        public static bool BakeSurfaces;     // off by default. Off = output is byte for byte what it is today, no UV0 at all
        public int Surface;                  // RealLook layer used by the following Add calls; 0 = none
        public float SurfaceTint = 0.55f;    // 0 = keep the vertex colour, 1 = take the photo's own average colour (brightness of the vertex colour is kept)
        public bool SurfaceTurn;             // turns the photo a quarter turn (vertical boards)
        public float SurfaceShade;           // added to w

        readonly List<Vector3> _verts = new List<Vector3>(256);
        readonly List<Vector3> _norms = new List<Vector3>(256);
        readonly List<Color32> _colors = new List<Color32>(256);
        readonly List<Vector4> _uvs = BakeSurfaces ? new List<Vector4>(256) : null;
        readonly List<int> _tris = new List<int>(512);
        List<int> _leafTris;

        public int VertexCount => _verts.Count;
        public int TriangleCount => (_tris.Count + (_leafTris != null ? _leafTris.Count : 0)) / 3;

        Color BakeColor(Color c)
        {
            if (_uvs == null || Surface <= 0 || SurfaceTint <= 0f)
                return c;
            Color mean = RealLook.PhotoMean(Surface);
            float lC = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            float lM = Mathf.Max(0.001f, 0.2126f * mean.r + 0.7152f * mean.g + 0.0722f * mean.b);
            float ratio = Mathf.Clamp(lC / lM, 0.65f, 1.5f);
            float t = Mathf.Clamp01(SurfaceTint);
            return new Color(
                Mathf.Clamp01(Mathf.Lerp(c.r, mean.r * ratio, t)),
                Mathf.Clamp01(Mathf.Lerp(c.g, mean.g * ratio, t)),
                Mathf.Clamp01(Mathf.Lerp(c.b, mean.b * ratio, t)),
                c.a);
        }

        Vector4 MakePlanarUV(float u, float v, float invTile, float layer, float shade)
        {
            if (SurfaceTurn)
                return new Vector4(v * invTile, -u * invTile, layer, shade);
            return new Vector4(u * invTile, v * invTile, layer, shade);
        }

        Vector4 MakeCustomUV(Vector2 uvMetres)
        {
            float w = Mathf.Clamp01(SurfaceShade);
            if (Surface <= 0)
                return new Vector4(0f, 0f, 0f, w);
            float invTile = 1f / Mathf.Max(0.01f, RealLook.TileMetres(Surface));
            return MakePlanarUV(uvMetres.x, uvMetres.y, invTile, Surface, w);
        }

        void AppendProjectedUVs(Vector3 a, Vector3 b, Vector3 c, Vector3 geomNormal)
        {
            float w = Mathf.Clamp01(SurfaceShade);
            if (Surface <= 0)
            {
                Vector4 zero = new Vector4(0f, 0f, 0f, w);
                _uvs.Add(zero); _uvs.Add(zero); _uvs.Add(zero);
                return;
            }

            float invTile = 1f / Mathf.Max(0.01f, RealLook.TileMetres(Surface));
            float z = Surface;
            if (Mathf.Abs(geomNormal.y) > 0.75f)
            {
                _uvs.Add(MakePlanarUV(a.x, a.z, invTile, z, w));
                _uvs.Add(MakePlanarUV(b.x, b.z, invTile, z, w));
                _uvs.Add(MakePlanarUV(c.x, c.z, invTile, z, w));
            }
            else
            {
                Vector3 t = Vector3.Cross(Vector3.up, geomNormal);
                t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector3.right;
                _uvs.Add(MakePlanarUV(Vector3.Dot(a, t), a.y, invTile, z, w));
                _uvs.Add(MakePlanarUV(Vector3.Dot(b, t), b.y, invTile, z, w));
                _uvs.Add(MakePlanarUV(Vector3.Dot(c, t), c.y, invTile, z, w));
            }
        }

        void AddSmoothTriangleProjected(Vector3 a, Vector3 b, Vector3 c,
                                        Vector3 na, Vector3 nb, Vector3 nc,
                                        Color ca, Color cb, Color cc)
        {
            Vector3 gn = Vector3.Cross(b - a, c - a);
            float mag = gn.magnitude;
            gn = mag > 1e-7f ? gn / mag : Vector3.up;

            int idx = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _norms.Add(na); _norms.Add(nb); _norms.Add(nc);
            AppendBakedColors(ca, cb, cc);
            AppendProjectedUVs(a, b, c, gn);
            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
        }

        static bool SameColor(in Color a, in Color b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        /// <summary>Baked colours of a triangle. The corners mostly share one colour, which is then worked out only once.</summary>
        void AppendBakedColors(Color ca, Color cb, Color cc)
        {
            Color32 a = BakeColor(ca);
            Color32 b = SameColor(ca, cb) ? a : (Color32)BakeColor(cb);
            _colors.Add(a);
            _colors.Add(b);
            _colors.Add(SameColor(cb, cc) ? b : (Color32)BakeColor(cc));
        }

        public void AddFlatTriangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc,
                                    float normalUpBias = 0f)
        {
            Vector3 gn = Vector3.Cross(b - a, c - a);
            float mag = gn.magnitude;
            gn = mag > 1e-7f ? gn / mag : Vector3.up;
            Vector3 n = normalUpBias > 0f ? Vector3.Lerp(gn, Vector3.up, normalUpBias).normalized : gn;

            int idx = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _norms.Add(n); _norms.Add(n); _norms.Add(n);
            if (_uvs != null)
            {
                AppendBakedColors(ca, cb, cc);
                AppendProjectedUVs(a, b, c, gn);
            }
            else
            {
                _colors.Add(ca); _colors.Add(cb); _colors.Add(cc);
            }
            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
        }

        public void AddFlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                                Color ca, Color cb, Color cc, Color cd,
                                float normalUpBias = 0f)
        {
            AddFlatTriangle(a, b, c, ca, cb, cc, normalUpBias);
            AddFlatTriangle(a, c, d, ca, cc, cd, normalUpBias);
        }

        /// <summary>
        /// Appends an alpha-cut leaf or grass card into submesh 1 (UV0.z = 100 + card).
        /// With <paramref name="bloom"/> the card is in flower: the same clump drawn as pale petals in the colour of the tint.
        /// Does nothing when <see cref="BakeSurfaces"/> is off so Classic/non-real meshes stay identical.
        /// </summary>
        public void AddLeafCard(Vector3 foot, Vector3 up, Vector3 side, int card, Color tint,
                                Vector3 normalCentre, float swayFoot, float swayTop, float shade = 0f, int bend = 0, float bloom = 0f)
        {
            if (!BakeSurfaces || _uvs == null) return;

            if (_leafTris == null)
                _leafTris = new List<int>(256);

            int rows = Mathf.Max(1, bend + 1);
            float cardZ = 100f + Mathf.Clamp(card, 0, 15) + 0.25f * Mathf.Clamp01(bloom);
            float w = Mathf.Clamp01(shade + SurfaceShade);

            Vector3 halfSide = side * 0.5f;
            Vector3 bendDir = Vector3.Cross(side, up);
            if (bendDir.sqrMagnitude > 1e-10f)
            {
                bendDir.Normalize();
                Vector3 away = (foot + up * 0.5f) - normalCentre;
                if (away.sqrMagnitude > 1e-8f && Vector3.Dot(bendDir, away) < 0f)
                    bendDir = -bendDir;
            }
            else
            {
                bendDir = Vector3.zero;
            }
            float bendAmp = bend > 0 ? up.magnitude * 0.20f : 0f;

            // The photo of long grass is bleached: make it greener and darker at the foot, straw only at the tips.
            // Dry grass is straw all over, only a little darker at the root.
            Color footTint = tint;
            if (card == RealPlants.CardLongGrass || card == RealPlants.CardDryGrass)
            {
                bool dry = card == RealPlants.CardDryGrass;
                footTint = new Color(tint.r * (dry ? 0.70f : 0.40f), tint.g * (dry ? 0.72f : 0.56f), tint.b * (dry ? 0.68f : 0.30f));
                tint = new Color(tint.r * (dry ? 0.92f : 0.68f), tint.g * (dry ? 0.97f : 0.80f), tint.b * (dry ? 1.02f : 0.54f));
            }
            int baseIdx = _verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float sway = Mathf.Lerp(swayFoot, swayTop, v);
                float alpha = 0.90f - Mathf.Clamp01(sway) * 0.85f;
                Color rowTint = Color.Lerp(footTint, tint, v);
                Color32 c32 = new Color(rowTint.r, rowTint.g, rowTint.b, alpha);

                float arch = v * v * bendAmp;
                Vector3 rowCenter = foot + up * v + bendDir * arch - Vector3.up * (arch * 0.25f);
                Vector3 pL = rowCenter - halfSide;
                Vector3 pR = rowCenter + halfSide;

                Vector3 nL = pL - normalCentre;
                nL = nL.sqrMagnitude > 1e-8f ? nL.normalized : Vector3.up;
                Vector3 nR = pR - normalCentre;
                nR = nR.sqrMagnitude > 1e-8f ? nR.normalized : Vector3.up;

                _verts.Add(pL);
                _verts.Add(pR);
                _norms.Add(nL);
                _norms.Add(nR);
                _colors.Add(c32);
                _colors.Add(c32);
                _uvs.Add(new Vector4(0f, v, cardZ, w));
                _uvs.Add(new Vector4(1f, v, cardZ, w));
            }

            for (int r = 0; r < rows; r++)
            {
                int i00 = baseIdx + r * 2;
                int i01 = i00 + 1;
                int i10 = i00 + 2;
                int i11 = i00 + 3;
                _leafTris.Add(i00); _leafTris.Add(i10); _leafTris.Add(i11);
                _leafTris.Add(i00); _leafTris.Add(i11); _leafTris.Add(i01);
            }
        }

        /// <summary>
        /// Appends a flat-shaded quad using caller-supplied photo coordinates in metres
        /// (e.g. wrap-around cylinder UV0) when <see cref="BakeSurfaces"/> is on.
        /// </summary>
        public void AddQuadWithUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                                  Color ca, Color cb, Color cc, Color cd,
                                  Vector2 uva, Vector2 uvb, Vector2 uvc, Vector2 uvd)
        {
            if (_uvs == null)
            {
                AddFlatQuad(a, b, c, d, ca, cb, cc, cd);
                return;
            }

            Vector3 n0 = Vector3.Cross(b - a, c - a);
            float m0 = n0.magnitude;
            n0 = m0 > 1e-7f ? n0 / m0 : Vector3.up;

            Vector3 n1 = Vector3.Cross(c - a, d - a);
            float m1 = n1.magnitude;
            n1 = m1 > 1e-7f ? n1 / m1 : Vector3.up;

            Color bca = BakeColor(ca);
            Color bcb = BakeColor(cb);
            Color bcc = BakeColor(cc);
            Color bcd = BakeColor(cd);
            Vector4 ua = MakeCustomUV(uva);
            Vector4 ub = MakeCustomUV(uvb);
            Vector4 uc = MakeCustomUV(uvc);
            Vector4 ud = MakeCustomUV(uvd);

            int idx = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _norms.Add(n0); _norms.Add(n0); _norms.Add(n0);
            _colors.Add(bca); _colors.Add(bcb); _colors.Add(bcc);
            _uvs.Add(ua); _uvs.Add(ub); _uvs.Add(uc);
            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);

            idx = _verts.Count;
            _verts.Add(a); _verts.Add(c); _verts.Add(d);
            _norms.Add(n1); _norms.Add(n1); _norms.Add(n1);
            _colors.Add(bca); _colors.Add(bcc); _colors.Add(bcd);
            _uvs.Add(ua); _uvs.Add(uc); _uvs.Add(ud);
            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
        }

        /// <summary>
        /// Appends a smooth-shaded quad with explicit per-vertex normals and photo coordinates in metres
        /// (used for wrap-around palm trunks and smooth pots when <see cref="BakeSurfaces"/> is on).
        /// </summary>
        public void AddSmoothQuadWithUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                                        Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd,
                                        Color ca, Color cb, Color cc, Color cd,
                                        Vector2 uva, Vector2 uvb, Vector2 uvc, Vector2 uvd)
        {
            Vector3 n0 = na.sqrMagnitude > 1e-10f ? na.normalized : Vector3.up;
            Vector3 n1 = nb.sqrMagnitude > 1e-10f ? nb.normalized : Vector3.up;
            Vector3 n2 = nc.sqrMagnitude > 1e-10f ? nc.normalized : Vector3.up;
            Vector3 n3 = nd.sqrMagnitude > 1e-10f ? nd.normalized : Vector3.up;

            int idx = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
            _norms.Add(n0); _norms.Add(n1); _norms.Add(n2); _norms.Add(n3);
            if (_uvs != null)
            {
                _colors.Add(BakeColor(ca)); _colors.Add(BakeColor(cb));
                _colors.Add(BakeColor(cc)); _colors.Add(BakeColor(cd));
                _uvs.Add(MakeCustomUV(uva)); _uvs.Add(MakeCustomUV(uvb));
                _uvs.Add(MakeCustomUV(uvc)); _uvs.Add(MakeCustomUV(uvd));
            }
            else
            {
                _colors.Add(ca); _colors.Add(cb); _colors.Add(cc); _colors.Add(cd);
            }
            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
            _tris.Add(idx); _tris.Add(idx + 2); _tris.Add(idx + 3);
        }

        /// <summary>
        /// Appends an indexed smooth-shaded sub-mesh, automatically computing area-weighted smooth
        /// normals and optionally blending them upward (useful for stylized foliage/shrubs).
        /// </summary>
        public void AddSmoothIndexed(Vector3[] verts, Color[] colors, int[] tris, float normalUpBias = 0f)
        {
            int count = verts.Length;
            var norms = new Vector3[count];
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];
                Vector3 cross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += cross;
                norms[i1] += cross;
                norms[i2] += cross;
            }

            for (int i = 0; i < count; i++)
            {
                Vector3 n = norms[i].sqrMagnitude > 1e-10f ? norms[i].normalized : Vector3.up;
                if (normalUpBias > 0f)
                    n = Vector3.Lerp(n, Vector3.up, normalUpBias).normalized;
                norms[i] = n;
            }

            if (_uvs != null && Surface > 0)
            {
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int i0 = tris[i];
                    int i1 = tris[i + 1];
                    int i2 = tris[i + 2];
                    AddSmoothTriangleProjected(
                        verts[i0], verts[i1], verts[i2],
                        norms[i0], norms[i1], norms[i2],
                        colors[i0], colors[i1], colors[i2]);
                }
                return;
            }

            int baseIdx = _verts.Count;
            Vector4 zeroUv = new Vector4(0f, 0f, 0f, Mathf.Clamp01(SurfaceShade));
            for (int i = 0; i < count; i++)
            {
                _verts.Add(verts[i]);
                _norms.Add(norms[i]);
                _colors.Add(colors[i]);
                if (_uvs != null) _uvs.Add(zeroUv);
            }

            for (int i = 0; i < tris.Length; i++)
                _tris.Add(baseIdx + tris[i]);
        }

        /// <summary>
        /// Appends an indexed smooth-shaded sub-mesh using caller-supplied per-vertex normals
        /// (e.g. crown-centred blended normals for stylized foliage). Preserves vertex alpha.
        /// </summary>
        public void AddSmoothWithNormals(Vector3[] verts, Vector3[] norms, Color[] colors, int[] tris)
        {
            int count = verts.Length;
            if (_uvs != null && Surface > 0)
            {
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int i0 = tris[i];
                    int i1 = tris[i + 1];
                    int i2 = tris[i + 2];
                    Vector3 n0 = norms[i0].sqrMagnitude > 1e-10f ? norms[i0].normalized : Vector3.up;
                    Vector3 n1 = norms[i1].sqrMagnitude > 1e-10f ? norms[i1].normalized : Vector3.up;
                    Vector3 n2 = norms[i2].sqrMagnitude > 1e-10f ? norms[i2].normalized : Vector3.up;
                    AddSmoothTriangleProjected(
                        verts[i0], verts[i1], verts[i2],
                        n0, n1, n2,
                        colors[i0], colors[i1], colors[i2]);
                }
                return;
            }

            int baseIdx = _verts.Count;
            Vector4 zeroUv = new Vector4(0f, 0f, 0f, Mathf.Clamp01(SurfaceShade));
            for (int i = 0; i < count; i++)
            {
                Vector3 n = norms[i].sqrMagnitude > 1e-10f ? norms[i].normalized : Vector3.up;
                _verts.Add(verts[i]);
                _norms.Add(n);
                _colors.Add(colors[i]);
                if (_uvs != null) _uvs.Add(zeroUv);
            }

            for (int i = 0; i < tris.Length; i++)
                _tris.Add(baseIdx + tris[i]);
        }

        /// <summary>
        /// Appends a pre-built mesh transformed by (pos, rot, scale) while preserving authored
        /// smooth/flat vertex normals, shared vertices, and vertex-colour alpha (foliage sway).
        /// Falls back to flat triangles only when source normals are absent.
        /// </summary>
        public void AddTransformedMesh(Vector3[] srcVerts, Vector3[] srcNorms, Color32[] srcColors, int[] srcTris,
                                       Vector3 pos, Quaternion rot, Vector3 scale, float fallbackUpBias = 0f,
                                       Vector4[] srcUvs = null)
        {
            if (srcVerts == null || srcTris == null || srcTris.Length == 0) return;

            int vCount = srcVerts.Length;
            bool hasCols = srcColors != null && srcColors.Length == vCount;
            bool hasNorms = srcNorms != null && srcNorms.Length == vCount;
            bool hasSrcUvs = _uvs != null && srcUvs != null && srcUvs.Length == vCount;

            if (!hasNorms)
            {
                for (int t = 0; t < srcTris.Length; t += 3)
                {
                    int i0 = srcTris[t];
                    int i1 = srcTris[t + 1];
                    int i2 = srcTris[t + 2];
                    Vector3 v0 = pos + rot * Vector3.Scale(srcVerts[i0], scale);
                    Vector3 v1 = pos + rot * Vector3.Scale(srcVerts[i1], scale);
                    Vector3 v2 = pos + rot * Vector3.Scale(srcVerts[i2], scale);
                    Color c0 = hasCols ? (Color)srcColors[i0] : Color.white;
                    Color c1 = hasCols ? (Color)srcColors[i1] : Color.white;
                    Color c2 = hasCols ? (Color)srcColors[i2] : Color.white;
                    if (hasSrcUvs)
                    {
                        Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
                        float mag = n.magnitude;
                        n = mag > 1e-7f ? n / mag : Vector3.up;
                        if (fallbackUpBias > 0f)
                            n = Vector3.Lerp(n, Vector3.up, fallbackUpBias).normalized;
                        int idx = _verts.Count;
                        _verts.Add(v0); _verts.Add(v1); _verts.Add(v2);
                        _norms.Add(n); _norms.Add(n); _norms.Add(n);
                        _colors.Add(c0); _colors.Add(c1); _colors.Add(c2);
                        Vector4 u0 = srcUvs[i0];
                        Vector4 u1 = srcUvs[i1];
                        Vector4 u2 = srcUvs[i2];
                        if (SurfaceShade > 0f)
                        {
                            u0.w = Mathf.Clamp01(u0.w + SurfaceShade);
                            u1.w = Mathf.Clamp01(u1.w + SurfaceShade);
                            u2.w = Mathf.Clamp01(u2.w + SurfaceShade);
                        }
                        _uvs.Add(u0); _uvs.Add(u1); _uvs.Add(u2);
                        if (u0.z >= 99.5f)
                        {
                            if (_leafTris == null) _leafTris = new List<int>(256);
                            _leafTris.Add(idx); _leafTris.Add(idx + 1); _leafTris.Add(idx + 2);
                        }
                        else
                        {
                            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
                        }
                    }
                    else
                    {
                        AddFlatTriangle(v0, v1, v2, c0, c1, c2, fallbackUpBias);
                    }
                }
                return;
            }

            float invSx = Mathf.Abs(scale.x) > 1e-5f ? (1f / scale.x) : 1f;
            float invSy = Mathf.Abs(scale.y) > 1e-5f ? (1f / scale.y) : 1f;
            float invSz = Mathf.Abs(scale.z) > 1e-5f ? (1f / scale.z) : 1f;
            Vector3 invScale = new Vector3(invSx, invSy, invSz);
            bool flipWinding = (scale.x * scale.y * scale.z) < 0f;

            if (_uvs != null && !hasSrcUvs && Surface > 0)
            {
                var xVerts = new Vector3[vCount];
                var xNorms = new Vector3[vCount];
                for (int i = 0; i < vCount; i++)
                {
                    xVerts[i] = pos + rot * Vector3.Scale(srcVerts[i], scale);
                    Vector3 n = rot * Vector3.Scale(srcNorms[i], invScale);
                    xNorms[i] = n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up;
                }
                for (int t = 0; t < srcTris.Length; t += 3)
                {
                    int i0 = srcTris[t];
                    int i1 = flipWinding ? srcTris[t + 2] : srcTris[t + 1];
                    int i2 = flipWinding ? srcTris[t + 1] : srcTris[t + 2];
                    Color c0 = hasCols ? (Color)srcColors[i0] : Color.white;
                    Color c1 = hasCols ? (Color)srcColors[i1] : Color.white;
                    Color c2 = hasCols ? (Color)srcColors[i2] : Color.white;
                    AddSmoothTriangleProjected(
                        xVerts[i0], xVerts[i1], xVerts[i2],
                        xNorms[i0], xNorms[i1], xNorms[i2],
                        c0, c1, c2);
                }
                return;
            }

            int baseIdx = _verts.Count;
            Color32 white32 = new Color32(255, 255, 255, 255);
            Vector4 zeroUv = new Vector4(0f, 0f, 0f, Mathf.Clamp01(SurfaceShade));
            for (int i = 0; i < vCount; i++)
            {
                _verts.Add(pos + rot * Vector3.Scale(srcVerts[i], scale));
                Vector3 n = rot * Vector3.Scale(srcNorms[i], invScale);
                _norms.Add(n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up);
                _colors.Add(hasCols ? srcColors[i] : white32);
                if (_uvs != null)
                {
                    if (hasSrcUvs)
                    {
                        Vector4 u = srcUvs[i];
                        if (SurfaceShade > 0f) u.w = Mathf.Clamp01(u.w + SurfaceShade);
                        _uvs.Add(u);
                    }
                    else
                    {
                        _uvs.Add(zeroUv);
                    }
                }
            }

            if (!flipWinding)
            {
                if (hasSrcUvs)
                {
                    for (int i = 0; i < srcTris.Length; i += 3)
                    {
                        int t0 = srcTris[i];
                        int t1 = srcTris[i + 1];
                        int t2 = srcTris[i + 2];
                        if (srcUvs[t0].z >= 99.5f)
                        {
                            if (_leafTris == null) _leafTris = new List<int>(256);
                            _leafTris.Add(baseIdx + t0);
                            _leafTris.Add(baseIdx + t1);
                            _leafTris.Add(baseIdx + t2);
                        }
                        else
                        {
                            _tris.Add(baseIdx + t0);
                            _tris.Add(baseIdx + t1);
                            _tris.Add(baseIdx + t2);
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < srcTris.Length; i++)
                        _tris.Add(baseIdx + srcTris[i]);
                }
            }
            else
            {
                for (int i = 0; i < srcTris.Length; i += 3)
                {
                    int t0 = srcTris[i];
                    int t1 = srcTris[i + 2];
                    int t2 = srcTris[i + 1];
                    if (hasSrcUvs && srcUvs[t0].z >= 99.5f)
                    {
                        if (_leafTris == null) _leafTris = new List<int>(256);
                        _leafTris.Add(baseIdx + t0);
                        _leafTris.Add(baseIdx + t1);
                        _leafTris.Add(baseIdx + t2);
                    }
                    else
                    {
                        _tris.Add(baseIdx + t0);
                        _tris.Add(baseIdx + t1);
                        _tris.Add(baseIdx + t2);
                    }
                }
            }
        }

        /// <summary>
        /// Appends a pre-built indexed sub-mesh as crisp flat-shaded triangles with per-facet shading
        /// (top highlight + optional per-facet luminance jitter).
        /// </summary>
        public void AddFlatIndexed(Vector3[] verts, Color[] colors, int[] tris,
                                   float topHighlight = 0.10f, float facetJitter = 0.05f,
                                   int seed = 0, float normalUpBias = 0f)
        {
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i];
                int i1 = tris[i + 1];
                int i2 = tris[i + 2];

                Vector3 a = verts[i0];
                Vector3 b = verts[i1];
                Vector3 c = verts[i2];

                Vector3 gn = Vector3.Cross(b - a, c - a);
                float mag = gn.magnitude;
                gn = mag > 1e-7f ? gn / mag : Vector3.up;

                float topBoost = Mathf.Max(0f, gn.y) * topHighlight;
                float underDark = Mathf.Min(0f, gn.y) * 0.22f;
                float jitter = (SceneryNoise.Hash(i, i0 + i1 * 7, seed) * 2f - 1f) * facetJitter;
                float mul = Mathf.Clamp(1f + topBoost + underDark + jitter, 0.55f, 1.30f);

                Vector3 n = normalUpBias > 0f ? Vector3.Lerp(gn, Vector3.up, normalUpBias).normalized : gn;

                Color ca = ScaleRgb(colors[i0], mul);
                Color cb = ScaleRgb(colors[i1], mul);
                Color cc = ScaleRgb(colors[i2], mul);

                int idx = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _norms.Add(n); _norms.Add(n); _norms.Add(n);
                if (_uvs != null)
                {
                    _colors.Add(BakeColor(ca)); _colors.Add(BakeColor(cb)); _colors.Add(BakeColor(cc));
                    AppendProjectedUVs(a, b, c, gn);
                }
                else
                {
                    _colors.Add(ca); _colors.Add(cb); _colors.Add(cc);
                }
                _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
            }
        }

        static Color ScaleRgb(Color c, float mul)
        {
            return new Color(Mathf.Clamp01(c.r * mul), Mathf.Clamp01(c.g * mul), Mathf.Clamp01(c.b * mul), 1f);
        }

        /// <summary>
        /// Appends a closed vertical ring loft (rings x segs, counter-clockwise around +Y) with
        /// smooth horizontal normals, automatic sharp creases at ledges/overhangs, and per-strip
        /// bottom/top colours so geological strata bands stay razor-sharp without triangle-checker facets.
        /// </summary>
        public void AddStratifiedLoft(Vector3[] ringVerts, int rings, int segs,
                                      Color[] stripBotCols, Color[] stripTopCols,
                                      bool capTop, Vector3 capCenter, Color capCenterCol, Color capEdgeCol,
                                      float creaseCos = 0.78f)
        {
            int strips = rings - 1;
            if (strips <= 0 || segs < 3) return;

            var stripNorms = new Vector3[strips * segs];
            for (int s = 0; s < strips; s++)
            {
                int r0 = s * segs;
                int r1 = (s + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jPrev = (j + segs - 1) % segs;
                    int jNext = (j + 1) % segs;

                    Vector3 p0 = ringVerts[r0 + j];
                    Vector3 p1 = ringVerts[r1 + j];
                    Vector3 tVert = p1 - p0;
                    Vector3 tHoriz = (ringVerts[r0 + jNext] - ringVerts[r0 + jPrev])
                                   + (ringVerts[r1 + jNext] - ringVerts[r1 + jPrev]);

                    Vector3 n = Vector3.Cross(tVert, tHoriz);
                    if (n.sqrMagnitude > 1e-10f)
                    {
                        n.Normalize();
                    }
                    else
                    {
                        Vector3 rad = new Vector3(p0.x, 0f, p0.z);
                        n = rad.sqrMagnitude > 1e-6f ? rad.normalized : Vector3.up;
                    }
                    stripNorms[s * segs + j] = n;
                }
            }

            if (_uvs != null && Surface > 0)
            {
                var nBots = new Vector3[segs];
                var nTops = new Vector3[segs];
                for (int s = 0; s < strips; s++)
                {
                    int r0 = s * segs;
                    int r1 = (s + 1) * segs;
                    for (int j = 0; j < segs; j++)
                    {
                        Vector3 nCur = stripNorms[s * segs + j];
                        Vector3 nBot = nCur;
                        if (s > 0)
                        {
                            Vector3 nPrev = stripNorms[(s - 1) * segs + j];
                            if (Vector3.Dot(nPrev, nCur) > creaseCos)
                                nBot = (nPrev + nCur).normalized;
                        }
                        Vector3 nTop = nCur;
                        if (s < strips - 1)
                        {
                            Vector3 nNext = stripNorms[(s + 1) * segs + j];
                            if (Vector3.Dot(nCur, nNext) > creaseCos)
                                nTop = (nCur + nNext).normalized;
                        }
                        nBots[j] = nBot;
                        nTops[j] = nTop;
                    }

                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        Vector3 v00 = ringVerts[r0 + j];
                        Vector3 v01 = ringVerts[r0 + jNext];
                        Vector3 v10 = ringVerts[r1 + j];
                        Vector3 v11 = ringVerts[r1 + jNext];
                        Color c00 = stripBotCols[s * segs + j];
                        Color c01 = stripBotCols[s * segs + jNext];
                        Color c10 = stripTopCols[s * segs + j];
                        Color c11 = stripTopCols[s * segs + jNext];

                        AddSmoothTriangleProjected(v00, v10, v11, nBots[j], nTops[j], nTops[jNext], c00, c10, c11);
                        AddSmoothTriangleProjected(v00, v11, v01, nBots[j], nTops[jNext], nBots[jNext], c00, c11, c01);
                    }
                }

                if (capTop)
                {
                    int topRow = (rings - 1) * segs;
                    var edgeNorms = new Vector3[segs];
                    for (int j = 0; j < segs; j++)
                    {
                        int jPrev = (j + segs - 1) % segs;
                        int jNext = (j + 1) % segs;
                        Vector3 p = ringVerts[topRow + j];
                        Vector3 eA = ringVerts[topRow + jNext] - capCenter;
                        Vector3 eB = p - capCenter;
                        Vector3 eC = ringVerts[topRow + jPrev] - capCenter;
                        Vector3 n = Vector3.Cross(eA, eB) + Vector3.Cross(eB, eC);
                        edgeNorms[j] = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
                    }
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        AddSmoothTriangleProjected(
                            capCenter, ringVerts[topRow + jNext], ringVerts[topRow + j],
                            Vector3.up, edgeNorms[jNext], edgeNorms[j],
                            capCenterCol, capEdgeCol, capEdgeCol);
                    }
                }
                return;
            }

            Vector4 zeroUv = new Vector4(0f, 0f, 0f, Mathf.Clamp01(SurfaceShade));
            for (int s = 0; s < strips; s++)
            {
                int r0 = s * segs;
                int r1 = (s + 1) * segs;
                int rowBot = _verts.Count;
                int rowTop = rowBot + segs;

                for (int j = 0; j < segs; j++)
                {
                    Vector3 nCur = stripNorms[s * segs + j];
                    Vector3 nBot = nCur;
                    if (s > 0)
                    {
                        Vector3 nPrev = stripNorms[(s - 1) * segs + j];
                        if (Vector3.Dot(nPrev, nCur) > creaseCos)
                            nBot = (nPrev + nCur).normalized;
                    }
                    _verts.Add(ringVerts[r0 + j]);
                    _norms.Add(nBot);
                    _colors.Add(stripBotCols[s * segs + j]);
                    if (_uvs != null) _uvs.Add(zeroUv);
                }

                for (int j = 0; j < segs; j++)
                {
                    Vector3 nCur = stripNorms[s * segs + j];
                    Vector3 nTop = nCur;
                    if (s < strips - 1)
                    {
                        Vector3 nNext = stripNorms[(s + 1) * segs + j];
                        if (Vector3.Dot(nCur, nNext) > creaseCos)
                            nTop = (nCur + nNext).normalized;
                    }
                    _verts.Add(ringVerts[r1 + j]);
                    _norms.Add(nTop);
                    _colors.Add(stripTopCols[s * segs + j]);
                    if (_uvs != null) _uvs.Add(zeroUv);
                }

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    int p00 = rowBot + j;
                    int p01 = rowBot + jNext;
                    int p10 = rowTop + j;
                    int p11 = rowTop + jNext;

                    _tris.Add(p00); _tris.Add(p10); _tris.Add(p11);
                    _tris.Add(p00); _tris.Add(p11); _tris.Add(p01);
                }
            }

            if (capTop)
            {
                int topRow = (rings - 1) * segs;
                int centerIdx = _verts.Count;
                _verts.Add(capCenter);
                _norms.Add(Vector3.up);
                _colors.Add(capCenterCol);
                if (_uvs != null) _uvs.Add(zeroUv);

                int edgeBase = _verts.Count;
                for (int j = 0; j < segs; j++)
                {
                    int jPrev = (j + segs - 1) % segs;
                    int jNext = (j + 1) % segs;
                    Vector3 p = ringVerts[topRow + j];
                    Vector3 eA = ringVerts[topRow + jNext] - capCenter;
                    Vector3 eB = p - capCenter;
                    Vector3 eC = ringVerts[topRow + jPrev] - capCenter;
                    Vector3 n = Vector3.Cross(eA, eB) + Vector3.Cross(eB, eC);
                    n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;

                    _verts.Add(p);
                    _norms.Add(n);
                    _colors.Add(capEdgeCol);
                    if (_uvs != null) _uvs.Add(zeroUv);
                }

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    _tris.Add(centerIdx);
                    _tris.Add(edgeBase + jNext);
                    _tris.Add(edgeBase + j);
                }
            }
        }

        /// <summary>
        /// Appends a chunky 5-face (no bottom) tapered sandstone block aligned with <paramref name="fwd"/>.
        /// Uses baked base-AO darkening and a sunlit top face so stacked masonry courses read clearly.
        /// With <paramref name="uprightEnds"/> only the two long sides lean in, so blocks in a row meet without a
        /// V-shaped gap (cast concrete barriers).
        /// </summary>
        public void AddStoneBlock(Vector3 baseCenter, Vector3 fwd,
                                  float halfWidth, float height, float halfLength, float topTaper,
                                  Color sideCol, Color topCol, Color baseAOCol, bool uprightEnds = false)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            Vector3 u = Vector3.up * height;

            float tw = halfWidth * topTaper;
            float tl = uprightEnds ? halfLength : halfLength * topTaper;

            Vector3 b00 = baseCenter - r * halfWidth - f * halfLength;
            Vector3 b10 = baseCenter + r * halfWidth - f * halfLength;
            Vector3 b11 = baseCenter + r * halfWidth + f * halfLength;
            Vector3 b01 = baseCenter - r * halfWidth + f * halfLength;

            Vector3 t00 = baseCenter + u - r * tw - f * tl;
            Vector3 t10 = baseCenter + u + r * tw - f * tl;
            Vector3 t11 = baseCenter + u + r * tw + f * tl;
            Vector3 t01 = baseCenter + u - r * tw + f * tl;

            // Top (+Y)
            AddFlatQuad(t00, t01, t11, t10, topCol, topCol, topCol, topCol);
            // Right (+X) and Left (-X)
            AddFlatQuad(b10, t10, t11, b11, baseAOCol, sideCol, sideCol, baseAOCol);
            AddFlatQuad(b01, t01, t00, b00, baseAOCol, sideCol, sideCol, baseAOCol);
            // Front (+Z) and Back (-Z)
            AddFlatQuad(b11, t11, t01, b01, baseAOCol, sideCol, sideCol, baseAOCol);
            AddFlatQuad(b00, t00, t10, b10, baseAOCol, sideCol, sideCol, baseAOCol);
        }

        /// <summary>
        /// Appends a low irregular 5-sided sandstone edging stone (15 tris, no bottom face) for
        /// roadside rock edging along open fence stretches.
        /// </summary>
        public void AddEdgingStone(Vector3 baseCenter, Vector3 fwd,
                                   float rx, float height, float rz,
                                   Color baseCol, Color topCol, Color shadowCol, int seed)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;

            const int sides = 5;
            var bot = new Vector3[sides];
            var top = new Vector3[sides];
            float phase = SceneryNoise.Hash(seed, 3, 7) * 6.283f;

            for (int j = 0; j < sides; j++)
            {
                float a = phase + (j / (float)sides) * (Mathf.PI * 2f);
                float jr = 0.80f + 0.36f * SceneryNoise.Hash(seed, j, 19);
                float ca = Mathf.Cos(a) * rx * jr;
                float sa = Mathf.Sin(a) * rz * jr;
                bot[j] = baseCenter + r * ca + f * sa;

                float topShrink = 0.62f + 0.20f * SceneryNoise.Hash(seed, j, 37);
                float hJitter = height * (0.68f + 0.24f * SceneryNoise.Hash(seed, j, 53));
                top[j] = baseCenter + r * (ca * topShrink) + f * (sa * topShrink) + Vector3.up * hJitter;
            }

            Vector3 cap = baseCenter
                        + r * ((SceneryNoise.Hash(seed, 11, 29) - 0.5f) * rx * 0.25f)
                        + f * ((SceneryNoise.Hash(seed, 13, 41) - 0.5f) * rz * 0.25f)
                        + Vector3.up * height;

            for (int j = 0; j < sides; j++)
            {
                int jNext = (j + 1) % sides;
                AddFlatQuad(bot[j], top[j], top[jNext], bot[jNext], shadowCol, baseCol, baseCol, shadowCol);
                AddFlatTriangle(cap, top[jNext], top[j], topCol, topCol, topCol);
            }
        }

        readonly struct WeldKey : System.IEquatable<WeldKey>
        {
            readonly int _px, _py, _pz;
            readonly int _nx, _ny, _nz;
            readonly uint _col;
            readonly int _ux, _uy, _uz, _uw;
            readonly int _hash;

            public WeldKey(Vector3 p, Vector3 n, Color32 c, Vector4 uv)
            {
                _px = Mathf.RoundToInt(p.x * 2000f);
                _py = Mathf.RoundToInt(p.y * 2000f);
                _pz = Mathf.RoundToInt(p.z * 2000f);
                _nx = Mathf.RoundToInt(n.x * 512f);
                _ny = Mathf.RoundToInt(n.y * 512f);
                _nz = Mathf.RoundToInt(n.z * 512f);
                _col = (uint)c.r | ((uint)c.g << 8) | ((uint)c.b << 16) | ((uint)c.a << 24);
                _ux = Mathf.RoundToInt(uv.x * 1024f);
                _uy = Mathf.RoundToInt(uv.y * 1024f);
                _uz = Mathf.RoundToInt(uv.z);
                _uw = Mathf.RoundToInt(uv.w * 255f);

                unchecked
                {
                    int h = _px * 73856093 ^ _py * 19349663 ^ _pz * 83492791;
                    h = (h * 397) ^ (_nx * 265443576 ^ _ny * 224682251 ^ _nz * 326648991);
                    h = (h * 397) ^ (int)_col;
                    h = (h * 397) ^ (_ux * 668265263 ^ _uy * 374761393 ^ (_uz << 16) ^ _uw);
                    _hash = h;
                }
            }

            public int Hash => _hash;

            public bool Same(in WeldKey other)
            {
                return _hash == other._hash
                    && _px == other._px && _py == other._py && _pz == other._pz
                    && _nx == other._nx && _ny == other._ny && _nz == other._nz
                    && _col == other._col
                    && _ux == other._ux && _uy == other._uy && _uz == other._uz && _uw == other._uw;
            }

            public bool Equals(WeldKey other)
            {
                return _px == other._px && _py == other._py && _pz == other._pz
                    && _nx == other._nx && _ny == other._ny && _nz == other._nz
                    && _col == other._col
                    && _ux == other._ux && _uy == other._uy && _uz == other._uz && _uw == other._uw;
            }

            public override bool Equals(object obj) => obj is WeldKey other && Equals(other);
            public override int GetHashCode() => _hash;
        }

        // Memory of the welding step. It is used again for every mesh of a level (main thread only) and given
        // back by ReleaseWeldMemory, so that building a level does not leave heaps of rubbish behind.
        static int[] _weldHead, _weldNext, _weldRemap, _weldTris;
        static WeldKey[] _weldKeys;
        static Vector3[] _weldVerts, _weldNorms;
        static Color32[] _weldCols;
        static Vector4[] _weldUvs;

        /// <summary>Gives the memory of the welding step back once a level is built.</summary>
        public static void ReleaseWeldMemory()
        {
            _weldHead = _weldNext = _weldRemap = _weldTris = null;
            _weldKeys = null;
            _weldVerts = _weldNorms = null;
            _weldCols = null;
            _weldUvs = null;
        }

        /// <summary>
        /// Keeps one vertex of every group with equal place, normal, colour and photo coordinate (the first one, in
        /// the order of adding) and notes the new number of every vertex. Returns how many vertices are left.
        /// </summary>
        int WeldVertices()
        {
            int count = _verts.Count;
            int bits = 4;
            while ((1 << bits) < count) bits++;
            int buckets = 1 << bits;
            if (_weldHead == null || _weldHead.Length < buckets) _weldHead = new int[buckets];
            else System.Array.Clear(_weldHead, 0, buckets);
            if (_weldNext == null || _weldNext.Length < count)
            {
                _weldNext = new int[buckets];
                _weldRemap = new int[buckets];
                _weldKeys = new WeldKey[buckets];
                _weldVerts = new Vector3[buckets];
                _weldNorms = new Vector3[buckets];
                _weldCols = new Color32[buckets];
                _weldUvs = new Vector4[buckets];
            }

            int shift = 32 - bits;
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = _verts[i];
                Vector3 n = _norms[i];
                Color32 c = _colors[i];
                Vector4 uv = _uvs[i];
                var key = new WeldKey(p, n, c, uv);
                int slot = (int)(unchecked((uint)key.Hash * 2654435769u) >> shift);
                int k = _weldHead[slot] - 1;   // 0 = empty, so numbers are stored one higher
                while (k >= 0 && !_weldKeys[k].Same(in key)) k = _weldNext[k];
                if (k < 0)
                {
                    k = kept++;
                    _weldKeys[k] = key;
                    _weldVerts[k] = p;
                    _weldNorms[k] = n;
                    _weldCols[k] = c;
                    _weldUvs[k] = uv;
                    _weldNext[k] = _weldHead[slot] - 1;
                    _weldHead[slot] = k + 1;
                }
                _weldRemap[i] = k;
            }
            return kept;
        }

        /// <summary>Writes the triangles with the new vertex numbers to _weldTris, without collapsed ones. Returns the index count.</summary>
        int WeldTriangles(List<int> source)
        {
            int count = source.Count;
            if (_weldTris == null || _weldTris.Length < count) _weldTris = new int[Mathf.NextPowerOfTwo(Mathf.Max(count, 16))];
            int o = 0;
            for (int t = 0; t < count; t += 3)
            {
                int i0 = _weldRemap[source[t]];
                int i1 = _weldRemap[source[t + 1]];
                int i2 = _weldRemap[source[t + 2]];
                if (i0 == i1 || i1 == i2 || i2 == i0) continue;
                _weldTris[o++] = i0;
                _weldTris[o++] = i1;
                _weldTris[o++] = i2;
            }
            return o;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            bool hasLeaves = _leafTris != null && _leafTris.Count >= 3;

            if (_uvs != null && _verts.Count > 3 && (_tris.Count >= 3 || hasLeaves))
            {
                int kept = WeldVertices();
                mesh.indexFormat = kept > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(_weldVerts, 0, kept);
                mesh.SetNormals(_weldNorms, 0, kept);
                mesh.SetColors(_weldCols, 0, kept);
                mesh.SetUVs(0, _weldUvs, 0, kept);

                int solid = WeldTriangles(_tris);
                mesh.SetTriangles(_weldTris, 0, solid, 0);
                int leaves = hasLeaves ? WeldTriangles(_leafTris) : 0;
                if (leaves >= 3)
                {
                    mesh.subMeshCount = 2;
                    mesh.SetTriangles(_weldTris, 0, leaves, 1);
                }
                mesh.RecalculateBounds();
                return mesh;
            }

            mesh.indexFormat = _verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_verts);
            mesh.SetNormals(_norms);
            mesh.SetColors(_colors);
            if (_uvs != null)
                mesh.SetUVs(0, _uvs);
            if (hasLeaves)
            {
                mesh.subMeshCount = 2;
                mesh.SetTriangles(_tris, 0);
                mesh.SetTriangles(_leafTris, 1);
            }
            else
            {
                mesh.SetTriangles(_tris, 0);
            }
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
