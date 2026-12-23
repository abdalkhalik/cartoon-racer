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
        readonly List<Vector3> _verts = new List<Vector3>(256);
        readonly List<Vector3> _norms = new List<Vector3>(256);
        readonly List<Color32> _colors = new List<Color32>(256);
        readonly List<int> _tris = new List<int>(512);

        public int VertexCount => _verts.Count;
        public int TriangleCount => _tris.Count / 3;

        public void AddFlatTriangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc,
                                    float normalUpBias = 0f)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float mag = n.magnitude;
            n = mag > 1e-7f ? n / mag : Vector3.up;
            if (normalUpBias > 0f)
                n = Vector3.Lerp(n, Vector3.up, normalUpBias).normalized;

            int idx = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _norms.Add(n); _norms.Add(n); _norms.Add(n);
            _colors.Add(ca); _colors.Add(cb); _colors.Add(cc);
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

            int baseIdx = _verts.Count;
            for (int i = 0; i < count; i++)
            {
                Vector3 n = norms[i].sqrMagnitude > 1e-10f ? norms[i].normalized : Vector3.up;
                if (normalUpBias > 0f)
                    n = Vector3.Lerp(n, Vector3.up, normalUpBias).normalized;
                _verts.Add(verts[i]);
                _norms.Add(n);
                _colors.Add(colors[i]);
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
            int baseIdx = _verts.Count;
            for (int i = 0; i < count; i++)
            {
                Vector3 n = norms[i].sqrMagnitude > 1e-10f ? norms[i].normalized : Vector3.up;
                _verts.Add(verts[i]);
                _norms.Add(n);
                _colors.Add(colors[i]);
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
                                       Vector3 pos, Quaternion rot, Vector3 scale, float fallbackUpBias = 0f)
        {
            if (srcVerts == null || srcTris == null || srcTris.Length == 0) return;

            int vCount = srcVerts.Length;
            bool hasCols = srcColors != null && srcColors.Length == vCount;
            bool hasNorms = srcNorms != null && srcNorms.Length == vCount;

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
                    AddFlatTriangle(v0, v1, v2, c0, c1, c2, fallbackUpBias);
                }
                return;
            }

            float invSx = Mathf.Abs(scale.x) > 1e-5f ? (1f / scale.x) : 1f;
            float invSy = Mathf.Abs(scale.y) > 1e-5f ? (1f / scale.y) : 1f;
            float invSz = Mathf.Abs(scale.z) > 1e-5f ? (1f / scale.z) : 1f;
            Vector3 invScale = new Vector3(invSx, invSy, invSz);

            int baseIdx = _verts.Count;
            Color32 white32 = new Color32(255, 255, 255, 255);
            for (int i = 0; i < vCount; i++)
            {
                _verts.Add(pos + rot * Vector3.Scale(srcVerts[i], scale));
                Vector3 n = rot * Vector3.Scale(srcNorms[i], invScale);
                _norms.Add(n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up);
                _colors.Add(hasCols ? srcColors[i] : white32);
            }

            bool flipWinding = (scale.x * scale.y * scale.z) < 0f;
            if (!flipWinding)
            {
                for (int i = 0; i < srcTris.Length; i++)
                    _tris.Add(baseIdx + srcTris[i]);
            }
            else
            {
                for (int i = 0; i < srcTris.Length; i += 3)
                {
                    _tris.Add(baseIdx + srcTris[i]);
                    _tris.Add(baseIdx + srcTris[i + 2]);
                    _tris.Add(baseIdx + srcTris[i + 1]);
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

                Vector3 n = Vector3.Cross(b - a, c - a);
                float mag = n.magnitude;
                n = mag > 1e-7f ? n / mag : Vector3.up;

                float topBoost = Mathf.Max(0f, n.y) * topHighlight;
                float underDark = Mathf.Min(0f, n.y) * 0.22f;
                float jitter = (SceneryNoise.Hash(i, i0 + i1 * 7, seed) * 2f - 1f) * facetJitter;
                float mul = Mathf.Clamp(1f + topBoost + underDark + jitter, 0.55f, 1.30f);

                if (normalUpBias > 0f)
                    n = Vector3.Lerp(n, Vector3.up, normalUpBias).normalized;

                Color ca = ScaleRgb(colors[i0], mul);
                Color cb = ScaleRgb(colors[i1], mul);
                Color cc = ScaleRgb(colors[i2], mul);

                int idx = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _norms.Add(n); _norms.Add(n); _norms.Add(n);
                _colors.Add(ca); _colors.Add(cb); _colors.Add(cc);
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
        /// </summary>
        public void AddStoneBlock(Vector3 baseCenter, Vector3 fwd,
                                  float halfWidth, float height, float halfLength, float topTaper,
                                  Color sideCol, Color topCol, Color baseAOCol)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            Vector3 u = Vector3.up * height;

            float tw = halfWidth * topTaper;
            float tl = halfLength * topTaper;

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

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.indexFormat = _verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_verts);
            mesh.SetNormals(_norms);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
