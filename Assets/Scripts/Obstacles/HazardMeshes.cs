using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural crafted meshes for every track hazard on Balanced and Best tiers.
    /// Most meshes carry baked vertex shading (AO, crevices, strata, stripes) so they share
    /// the instanced SceneryLit material, with small accent meshes for glow, metal and glass.
    /// </summary>
    public static class HazardMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static Texture2D _whiteTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Cache.Clear();
            _whiteTex = null;
        }

        public static void ClearCache()
        {
            foreach (var kv in Cache)
            {
                if (kv.Value != null)
                    Build.SafeDestroy(kv.Value);
            }
            Cache.Clear();
            if (_whiteTex != null)
            {
                Build.SafeDestroy(_whiteTex);
                _whiteTex = null;
            }
            RealHazardMeshes.ClearCache();
        }

        /// <summary>Tiny cached 4x4 opaque white texture for vertex-alpha feathered meshes (puddle rim, foam).</summary>
        public static Texture2D WhiteTex
        {
            get
            {
                if (_whiteTex != null) return _whiteTex;
                _whiteTex = new Texture2D(4, 4, TextureFormat.RGBA32, false, false);
                _whiteTex.name = "Hazard_White4x4";
                _whiteTex.wrapMode = TextureWrapMode.Clamp;
                _whiteTex.filterMode = FilterMode.Bilinear;
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                _whiteTex.SetPixels32(px);
                _whiteTex.Apply(false, true);
                return _whiteTex;
            }
        }

        static Mesh GetOrCreate(string key, Func<Mesh> builder)
        {
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;
            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "Hazard_" + key;
                Cache[key] = mesh;
            }
            return mesh;
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(1e-5f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        // =====================================================================================
        //  COMPACT VERTEX-COLOURED MESH BUILDER
        // =====================================================================================

        sealed class VMesh
        {
            readonly List<Vector3> _verts = new List<Vector3>(256);
            readonly List<Vector3> _norms = new List<Vector3>(256);
            readonly List<Vector2> _uvs = new List<Vector2>(256);
            readonly List<Color32> _cols = new List<Color32>(256);
            readonly List<int> _tris = new List<int>(384);

            public int AddVertex(Vector3 p, Vector3 n, Color c, Vector2 uv)
            {
                int idx = _verts.Count;
                _verts.Add(p);
                _norms.Add(n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up);
                _uvs.Add(uv);
                _cols.Add((Color32)c);
                return idx;
            }

            public void AddRawTri(int i0, int i1, int i2)
            {
                _tris.Add(i0);
                _tris.Add(i1);
                _tris.Add(i2);
            }

            /// <summary>Adds a flat-shaded triangle whose winding is automatically oriented outward along outwardHint.</summary>
            public void AddFlatTri(Vector3 a, Vector3 b, Vector3 c, Color colA, Color colB, Color colC, Vector3 outwardHint)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(n, outwardHint) < 0f)
                {
                    Vector3 tmpP = b; b = c; c = tmpP;
                    Color tmpC = colB; colB = colC; colC = tmpC;
                    n = -n;
                }
                n.Normalize();
                int idx = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _norms.Add(n); _norms.Add(n); _norms.Add(n);
                _uvs.Add(Vector2.zero); _uvs.Add(Vector2.right); _uvs.Add(Vector2.up);
                _cols.Add((Color32)colA); _cols.Add((Color32)colB); _cols.Add((Color32)colC);
                _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
            }

            /// <summary>Adds a flat-shaded quad oriented outward along outwardHint (corners ordered around perimeter).</summary>
            public void AddFlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, Vector3 outwardHint)
            {
                AddFlatQuad(a, b, c, d, col, col, col, col, outwardHint);
            }

            public void AddFlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                                    Color ca, Color cb, Color cc, Color cd, Vector3 outwardHint)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
                if (n.sqrMagnitude < 1e-10f) return;
                if (Vector3.Dot(n, outwardHint) < 0f)
                {
                    Vector3 tb = b; b = d; d = tb;
                    Color tcb = cb; cb = cd; cd = tcb;
                    n = -n;
                }
                n.Normalize();
                int idx = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
                _norms.Add(n); _norms.Add(n); _norms.Add(n); _norms.Add(n);
                _uvs.Add(new Vector2(0f, 0f)); _uvs.Add(new Vector2(0f, 1f));
                _uvs.Add(new Vector2(1f, 1f)); _uvs.Add(new Vector2(1f, 0f));
                _cols.Add((Color32)ca); _cols.Add((Color32)cb); _cols.Add((Color32)cc); _cols.Add((Color32)cd);
                _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
                _tris.Add(idx); _tris.Add(idx + 2); _tris.Add(idx + 3);
            }

            /// <summary>Adds a shaded axis-aligned or rotated box with baked top highlight and bottom AO.</summary>
            public void AddBox(Vector3 center, Vector3 size, Color baseColor, float shadeContrast = 0.14f)
            {
                AddBox(center, size, Quaternion.identity, baseColor, shadeContrast);
            }

            public void AddBox(Vector3 center, Vector3 size, Quaternion rot, Color baseColor, float shadeContrast = 0.14f)
            {
                float hx = size.x * 0.5f;
                float hy = size.y * 0.5f;
                float hz = size.z * 0.5f;

                Vector3 c000 = center + rot * new Vector3(-hx, -hy, -hz);
                Vector3 c100 = center + rot * new Vector3( hx, -hy, -hz);
                Vector3 c110 = center + rot * new Vector3( hx,  hy, -hz);
                Vector3 c010 = center + rot * new Vector3(-hx,  hy, -hz);
                Vector3 c001 = center + rot * new Vector3(-hx, -hy,  hz);
                Vector3 c101 = center + rot * new Vector3( hx, -hy,  hz);
                Vector3 c111 = center + rot * new Vector3( hx,  hy,  hz);
                Vector3 c011 = center + rot * new Vector3(-hx,  hy,  hz);

                Color topCol = Palette.Lighter(baseColor, shadeContrast * 0.65f);
                Color botCol = Palette.Darker(baseColor, shadeContrast * 1.35f);
                Color sideA = baseColor;
                Color sideB = Palette.Darker(baseColor, shadeContrast * 0.5f);

                AddFlatQuad(c010, c011, c111, c110, topCol, rot * Vector3.up);
                AddFlatQuad(c000, c100, c101, c001, botCol, rot * Vector3.down);
                AddFlatQuad(c101, c111, c011, c001, sideA, rot * Vector3.forward);
                AddFlatQuad(c000, c010, c110, c100, sideA, rot * Vector3.back);
                AddFlatQuad(c100, c110, c111, c101, sideB, rot * Vector3.right);
                AddFlatQuad(c001, c011, c010, c000, sideB, rot * Vector3.left);
            }

            /// <summary>Adds a chamfered/bevelled box (wider mid-section, bevelled top & bottom caps) for crafted blocks.</summary>
            public void AddBevelBox(Vector3 center, Vector3 size, float bevel, Color baseColor,
                                    Color? topOverride = null, float shadeContrast = 0.14f)
            {
                float hx = size.x * 0.5f;
                float hy = size.y * 0.5f;
                float hz = size.z * 0.5f;
                float bv = Mathf.Clamp(bevel, 0.01f, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.45f);

                float ix = hx - bv;
                float iz = hz - bv;
                float topY = center.y + hy;
                float midTopY = center.y + hy - bv;
                float midBotY = center.y - hy + bv;
                float botY = center.y - hy;

                // 4 rings around Y: bot cap, lower mid, upper mid, top cap (each 4 corners: -x-z, -x+z, +x+z, +x-z)
                Vector3[] r0 = Ring4(center.x, botY, center.z, ix, iz);
                Vector3[] r1 = Ring4(center.x, midBotY, center.z, hx, hz);
                Vector3[] r2 = Ring4(center.x, midTopY, center.z, hx, hz);
                Vector3[] r3 = Ring4(center.x, topY, center.z, ix, iz);

                Color topCol = topOverride.HasValue ? topOverride.Value : Palette.Lighter(baseColor, shadeContrast * 0.7f);
                Color bevelTopCol = Color.Lerp(baseColor, topCol, 0.55f);
                Color botCol = Palette.Darker(baseColor, shadeContrast * 1.4f);
                Color bevelBotCol = Palette.Darker(baseColor, shadeContrast * 0.85f);

                // Top & bottom flat caps
                AddFlatQuad(r3[0], r3[1], r3[2], r3[3], topCol, Vector3.up);
                AddFlatQuad(r0[0], r0[3], r0[2], r0[1], botCol, Vector3.down);

                for (int s = 0; s < 4; s++)
                {
                    int sn = (s + 1) & 3;
                    Vector3 midOut = ((r1[s] + r1[sn]) * 0.5f) - new Vector3(center.x, midBotY, center.z);
                    Color sideCol = (s & 1) == 0 ? baseColor : Palette.Darker(baseColor, shadeContrast * 0.45f);

                    AddFlatQuad(r0[s], r1[s], r1[sn], r0[sn], bevelBotCol, midOut + Vector3.down * 0.5f);
                    AddFlatQuad(r1[s], r2[s], r2[sn], r1[sn], sideCol, midOut);
                    AddFlatQuad(r2[s], r3[s], r3[sn], r2[sn], bevelTopCol, midOut + Vector3.up * 0.5f);
                }
            }

            static Vector3[] Ring4(float cx, float y, float cz, float hx, float hz)
            {
                return new[]
                {
                    new Vector3(cx - hx, y, cz - hz),
                    new Vector3(cx - hx, y, cz + hz),
                    new Vector3(cx + hx, y, cz + hz),
                    new Vector3(cx + hx, y, cz - hz)
                };
            }

            /// <summary>Adds a vertical revolved lathe profile around Y: profile points are (radius, y) bottom-to-top.</summary>
            public void AddLatheY(Vector3 offset, Vector2[] profile, Color[] ringColors, int segs, bool capBottom = true, bool capTop = true)
            {
                int rings = profile.Length;
                if (rings < 2 || segs < 3) return;

                for (int r = 0; r < rings - 1; r++)
                {
                    float r0 = profile[r].x;
                    float y0 = profile[r].y;
                    float r1 = profile[r + 1].x;
                    float y1 = profile[r + 1].y;
                    if (Mathf.Abs(r1 - r0) < 1e-5f && Mathf.Abs(y1 - y0) < 1e-5f) continue;

                    Color c0 = ringColors[Mathf.Min(r, ringColors.Length - 1)];
                    Color c1 = ringColors[Mathf.Min(r + 1, ringColors.Length - 1)];

                    for (int s = 0; s < segs; s++)
                    {
                        float a0 = (s / (float)segs) * Mathf.PI * 2f;
                        float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                        float ca0 = Mathf.Cos(a0), sa0 = Mathf.Sin(a0);
                        float ca1 = Mathf.Cos(a1), sa1 = Mathf.Sin(a1);
                        float midA = (a0 + a1) * 0.5f;
                        Vector3 radial = new Vector3(Mathf.Cos(midA), 0f, Mathf.Sin(midA));
                        float dy = y1 - y0;
                        float dr = r1 - r0;
                        Vector3 outHint = radial * dy - Vector3.up * dr;
                        if (outHint.sqrMagnitude < 1e-6f) outHint = radial;

                        Vector3 p00 = offset + new Vector3(ca0 * r0, y0, sa0 * r0);
                        Vector3 p01 = offset + new Vector3(ca1 * r0, y0, sa1 * r0);
                        Vector3 p10 = offset + new Vector3(ca0 * r1, y1, sa0 * r1);
                        Vector3 p11 = offset + new Vector3(ca1 * r1, y1, sa1 * r1);

                        if (r0 <= 1e-4f)
                            AddFlatTri(p00, p10, p11, c0, c1, c1, outHint);
                        else if (r1 <= 1e-4f)
                            AddFlatTri(p00, p10, p01, c0, c1, c0, outHint);
                        else
                            AddFlatQuad(p00, p10, p11, p01, c0, c1, c1, c0, outHint);
                    }
                }

                if (capBottom && profile[0].x > 1e-4f)
                {
                    float rb = profile[0].x;
                    float yb = profile[0].y;
                    Vector3 centerB = offset + new Vector3(0f, yb, 0f);
                    Color cb = Palette.Darker(ringColors[0], 0.2f);
                    for (int s = 0; s < segs; s++)
                    {
                        float a0 = (s / (float)segs) * Mathf.PI * 2f;
                        float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                        AddFlatTri(centerB,
                            offset + new Vector3(Mathf.Cos(a0) * rb, yb, Mathf.Sin(a0) * rb),
                            offset + new Vector3(Mathf.Cos(a1) * rb, yb, Mathf.Sin(a1) * rb),
                            cb, cb, cb, Vector3.down);
                    }
                }

                if (capTop && profile[rings - 1].x > 1e-4f)
                {
                    float rt = profile[rings - 1].x;
                    float yt = profile[rings - 1].y;
                    Vector3 centerT = offset + new Vector3(0f, yt, 0f);
                    Color ct = Palette.Lighter(ringColors[Mathf.Min(rings - 1, ringColors.Length - 1)], 0.1f);
                    for (int s = 0; s < segs; s++)
                    {
                        float a0 = (s / (float)segs) * Mathf.PI * 2f;
                        float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                        AddFlatTri(centerT,
                            offset + new Vector3(Mathf.Cos(a1) * rt, yt, Mathf.Sin(a1) * rt),
                            offset + new Vector3(Mathf.Cos(a0) * rt, yt, Mathf.Sin(a0) * rt),
                            ct, ct, ct, Vector3.up);
                    }
                }
            }

            /// <summary>Adds a cylinder oriented along the specified axis (0=X, 1=Y, 2=Z).</summary>
            public void AddCylinder(Vector3 center, float radiusA, float radiusB, float length, int segs, int axis,
                                    Color col, Color? endCapCol = null)
            {
                float halfLen = length * 0.5f;
                Color capCol = endCapCol.HasValue ? endCapCol.Value : Palette.Lighter(col, 0.08f);

                Vector3 axDir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
                Vector3 uDir = axis == 0 ? Vector3.up : (axis == 1 ? Vector3.right : Vector3.right);
                Vector3 vDir = axis == 0 ? Vector3.forward : (axis == 1 ? Vector3.forward : Vector3.up);

                Vector3 endA = center - axDir * halfLen;
                Vector3 endB = center + axDir * halfLen;

                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 rad0 = uDir * Mathf.Cos(a0) + vDir * Mathf.Sin(a0);
                    Vector3 rad1 = uDir * Mathf.Cos(a1) + vDir * Mathf.Sin(a1);
                    Vector3 outHint = (rad0 + rad1) * 0.5f;

                    float topLight = Mathf.Clamp(outHint.y, -1f, 1f);
                    Color sideCol = topLight > 0f
                        ? Palette.Lighter(col, topLight * 0.12f)
                        : Palette.Darker(col, -topLight * 0.18f);

                    Vector3 pA0 = endA + rad0 * radiusA;
                    Vector3 pA1 = endA + rad1 * radiusA;
                    Vector3 pB0 = endB + rad0 * radiusB;
                    Vector3 pB1 = endB + rad1 * radiusB;

                    AddFlatQuad(pA0, pB0, pB1, pA1, sideCol, outHint);
                    if (radiusA > 1e-4f)
                        AddFlatTri(endA, pA1, pA0, capCol, capCol, capCol, -axDir);
                    if (radiusB > 1e-4f)
                        AddFlatTri(endB, pB0, pB1, capCol, capCol, capCol, axDir);
                }
            }

            /// <summary>Adds a crisp forward-pointing V-shaped chevron arrow lying flat in XZ at local y.</summary>
            public void AddChevron(Vector3 center, float width, float depth, float stroke, float thickness, Color col)
            {
                float hw = width * 0.5f;
                float apexZ = center.z + depth * 0.5f;
                float tailZ = center.z - depth * 0.5f;
                float yBot = center.y;
                float yTop = center.y + thickness;

                // Left & right arms meet cleanly at apex (x=0, z=apexZ)
                Vector3 apexFrontTop = new Vector3(center.x, yTop, apexZ);
                Vector3 apexBackTop  = new Vector3(center.x, yTop, apexZ - stroke);
                Vector3 leftOutTop   = new Vector3(center.x - hw, yTop, tailZ + stroke * 0.45f);
                Vector3 leftInTop    = new Vector3(center.x - hw + stroke * 0.72f, yTop, tailZ);
                Vector3 rightOutTop  = new Vector3(center.x + hw, yTop, tailZ + stroke * 0.45f);
                Vector3 rightInTop   = new Vector3(center.x + hw - stroke * 0.72f, yTop, tailZ);

                Vector3 apexFrontBot = new Vector3(apexFrontTop.x, yBot, apexFrontTop.z);
                Vector3 apexBackBot  = new Vector3(apexBackTop.x,  yBot, apexBackTop.z);
                Vector3 leftOutBot   = new Vector3(leftOutTop.x,   yBot, leftOutTop.z);
                Vector3 leftInBot    = new Vector3(leftInTop.x,    yBot, leftInTop.z);
                Vector3 rightOutBot  = new Vector3(rightOutTop.x,  yBot, rightOutTop.z);
                Vector3 rightInBot   = new Vector3(rightInTop.x,   yBot, rightInTop.z);

                Color sideCol = Palette.Darker(col, 0.22f);

                // Top faces
                AddFlatQuad(leftOutTop, apexFrontTop, apexBackTop, leftInTop, col, Vector3.up);
                AddFlatQuad(apexFrontTop, rightOutTop, rightInTop, apexBackTop, col, Vector3.up);

                // Perimeter bevelled walls
                AddFlatQuad(leftOutBot, leftOutTop, apexFrontTop, apexFrontBot, sideCol, new Vector3(-0.6f, 0f, 0.8f));
                AddFlatQuad(apexFrontBot, apexFrontTop, rightOutTop, rightOutBot, sideCol, new Vector3(0.6f, 0f, 0.8f));
                AddFlatQuad(rightOutBot, rightOutTop, rightInTop, rightInBot, sideCol, new Vector3(0.7f, 0f, -0.7f));
                AddFlatQuad(rightInBot, rightInTop, apexBackTop, apexBackBot, sideCol, new Vector3(-0.5f, 0f, -0.8f));
                AddFlatQuad(apexBackBot, apexBackTop, leftInTop, leftInBot, sideCol, new Vector3(0.5f, 0f, -0.8f));
                AddFlatQuad(leftInBot, leftInTop, leftOutTop, leftOutBot, sideCol, new Vector3(-0.7f, 0f, -0.7f));
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.vertices = _verts.ToArray();
                mesh.normals = _norms.ToArray();
                mesh.uv = _uvs.ToArray();
                mesh.colors32 = _cols.ToArray();
                mesh.triangles = _tris.ToArray();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // =====================================================================================
        //  1. ROCKS (ROLLING BOULDER — 2.0 m radius, themed for all 14 worlds)
        // =====================================================================================

        static void BuildIcosphere(int subdiv, out List<Vector3> verts, out List<int> tris)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            verts = new List<Vector3>
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            tris = new List<int>
            {
                0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
                1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
                3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
                4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
            };

            var midCache = new Dictionary<long, int>();
            for (int s = 0; s < subdiv; s++)
            {
                midCache.Clear();
                var nextTris = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int v0 = tris[i];
                    int v1 = tris[i + 1];
                    int v2 = tris[i + 2];
                    int a = MidPoint(v0, v1, verts, midCache);
                    int b = MidPoint(v1, v2, verts, midCache);
                    int c = MidPoint(v2, v0, verts, midCache);
                    nextTris.Add(v0); nextTris.Add(a); nextTris.Add(c);
                    nextTris.Add(v1); nextTris.Add(b); nextTris.Add(a);
                    nextTris.Add(v2); nextTris.Add(c); nextTris.Add(b);
                    nextTris.Add(a);  nextTris.Add(b); nextTris.Add(c);
                }
                tris = nextTris;
            }
        }

        static int MidPoint(int i0, int i1, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long lo = i0 < i1 ? i0 : i1;
            long hi = i0 < i1 ? i1 : i0;
            long key = (lo << 32) | hi;
            int idx;
            if (cache.TryGetValue(key, out idx)) return idx;
            Vector3 mid = (verts[i0] + verts[i1]).normalized;
            idx = verts.Count;
            verts.Add(mid);
            cache[key] = idx;
            return idx;
        }

        static float BoulderCrackFactor(Vector3 d, float seed)
        {
            // Three skewed wandering fault seams wrapping the rock.
            float w1 = Mathf.Abs(Vector3.Dot(d, new Vector3(0.76f, 0.48f, 0.43f)) + 0.14f * Mathf.Sin(d.y * 5.2f + seed));
            float w2 = Mathf.Abs(Vector3.Dot(d, new Vector3(-0.45f, 0.78f, 0.44f)) + 0.12f * Mathf.Cos(d.x * 5.7f - seed * 1.3f));
            float w3 = Mathf.Abs(Vector3.Dot(d, new Vector3(0.32f, -0.44f, 0.84f)) + 0.11f * Mathf.Sin(d.z * 6.1f + seed * 0.7f));
            float minW = Mathf.Min(w1, Mathf.Min(w2, w3));
            return 1f - SmoothStep01(0.02f, 0.13f, minW);
        }

        static float BoulderLump(Vector3 d, float seed)
        {
            float n1 = Mathf.Sin(d.x * 3.1f + seed) * Mathf.Cos(d.y * 2.9f - seed * 0.6f);
            float n2 = Mathf.Sin(d.y * 4.7f + d.z * 3.8f + seed * 1.4f);
            float n3 = Mathf.Cos(d.z * 6.1f - d.x * 5.2f);
            return n1 * 0.055f + n2 * 0.036f + n3 * 0.020f;
        }

        public static Mesh BoulderRock(TrackTheme theme, int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("Boulder_" + theme + "_" + v, () => BuildBoulderRock(theme, v));
        }

        static Mesh BuildBoulderRock(TrackTheme theme, int variant)
        {
            if (theme == TrackTheme.CandyCanyon)
                return BuildGumballSphere(1.98f);
            if (theme == TrackTheme.NeonCity)
                return BuildSmoothSphere(1.96f, 2);

            List<Vector3> unitVerts;
            List<int> rawTris;
            BuildIcosphere(2, out unitVerts, out rawTris);

            float seed = variant * 2.37f + 0.8f;
            bool isVolcano = theme == TrackTheme.Volcano;
            bool isMine = theme == TrackTheme.Mine;
            bool isRobot = theme == TrackTheme.RobotFactory;
            bool isGlacier = theme == TrackTheme.Glacier;
            bool isSandstone = theme == TrackTheme.Dunes || theme == TrackTheme.Mesa || theme == TrackTheme.Riverside;

            // Geode pockets for Mine (3 recessed crystal cavities).
            Vector3[] pockets =
            {
                new Vector3(0.75f, 0.45f, 0.48f).normalized,
                new Vector3(-0.68f, -0.35f, 0.64f).normalized,
                new Vector3(0.15f, -0.62f, -0.77f).normalized
            };

            var displaced = new Vector3[unitVerts.Count];
            var cracks = new float[unitVerts.Count];
            var pocketMask = new float[unitVerts.Count];

            for (int i = 0; i < unitVerts.Count; i++)
            {
                Vector3 d = unitVerts[i];
                float crack = BoulderCrackFactor(d, seed);
                cracks[i] = crack;
                float lump = BoulderLump(d, seed);

                float r;
                if (isRobot)
                {
                    // Panelled scrap ball: crisp subtle panel bevel seams, roughly round.
                    float seam = Mathf.Abs(d.x) < 0.07f || Mathf.Abs(d.y) < 0.07f || Mathf.Abs(d.z) < 0.07f ? 1f : 0f;
                    cracks[i] = seam;
                    r = 1.98f + lump * 0.25f - seam * 0.06f;
                }
                else if (isVolcano)
                {
                    // Outside cracks >= 1.93m; deep crack grooves dip to 1.80m so the 1.86m lava core peeks through ONLY in cracks.
                    r = 1.98f + lump * 0.85f;
                    r = Mathf.Max(r, 1.93f) - crack * 0.14f;
                }
                else if (isMine)
                {
                    float pm = 0f;
                    for (int p = 0; p < pockets.Length; p++)
                    {
                        float dot = Vector3.Dot(d, pockets[p]);
                        if (dot > 0.78f)
                            pm = Mathf.Max(pm, SmoothStep01(0.78f, 0.94f, dot));
                    }
                    pocketMask[i] = pm;
                    r = 1.99f + lump * 0.95f - crack * 0.07f - pm * 0.26f;
                }
                else
                {
                    r = 1.98f + lump * 1.1f - crack * 0.09f;
                }

                displaced[i] = d * r;
            }

            var vm = new VMesh();
            for (int i = 0; i < rawTris.Count; i += 3)
            {
                int i0 = rawTris[i];
                int i1 = rawTris[i + 1];
                int i2 = rawTris[i + 2];

                Vector3 p0 = displaced[i0];
                Vector3 p1 = displaced[i1];
                Vector3 p2 = displaced[i2];
                Vector3 faceDir = (unitVerts[i0] + unitVerts[i1] + unitVerts[i2]).normalized;
                float faceCrack = (cracks[i0] + cracks[i1] + cracks[i2]) / 3f;
                float facePocket = (pocketMask[i0] + pocketMask[i1] + pocketMask[i2]) / 3f;
                float facetJitter = Mathf.Sin(faceDir.x * 19.3f + faceDir.y * 23.7f + faceDir.z * 17.1f) * 0.05f;

                Color baseCol = SampleBoulderColor(theme, faceDir, faceCrack, facePocket, facetJitter, isSandstone, isVolcano, isGlacier, isRobot, isMine);
                Color c0 = ShadeBoulderVert(baseCol, cracks[i0], theme);
                Color c1 = ShadeBoulderVert(baseCol, cracks[i1], theme);
                Color c2 = ShadeBoulderVert(baseCol, cracks[i2], theme);

                vm.AddFlatTri(p0, p1, p2, c0, c1, c2, faceDir);
            }

            return vm.ToMesh();
        }

        static Color SampleBoulderColor(TrackTheme theme, Vector3 d, float crack, float pocket, float jitter,
                                        bool isSandstone, bool isVolcano, bool isGlacier, bool isRobot, bool isMine)
        {
            Color col;
            if (isSandstone)
            {
                float band = Mathf.Sin(d.y * 7.5f + d.x * 2.2f);
                Color deep = theme == TrackTheme.Mesa ? new Color(0.62f, 0.27f, 0.17f) : new Color(0.76f, 0.50f, 0.28f);
                Color light = theme == TrackTheme.Mesa ? new Color(0.84f, 0.62f, 0.42f) : new Color(0.88f, 0.74f, 0.50f);
                col = Color.Lerp(deep, light, band * 0.5f + 0.5f);
            }
            else if (isVolcano)
            {
                col = Color.Lerp(new Color(0.16f, 0.15f, 0.19f), new Color(0.28f, 0.25f, 0.29f), jitter + 0.5f);
                if (crack > 0.35f)
                    col = Color.Lerp(col, new Color(0.55f, 0.18f, 0.06f), (crack - 0.35f) * 1.1f);
            }
            else if (isGlacier)
            {
                float snowPatch = Mathf.Sin(d.x * 3.4f + d.z * 2.8f) * 0.5f + 0.5f;
                Color ice = new Color(0.56f, 0.78f, 0.94f);
                Color snow = new Color(0.90f, 0.94f, 0.98f);
                col = Color.Lerp(ice, snow, SmoothStep01(0.32f, 0.72f, snowPatch));
            }
            else if (isRobot)
            {
                int oct = (d.x > 0f ? 1 : 0) + (d.y > 0f ? 2 : 0) + (d.z > 0f ? 4 : 0);
                if (oct == 1 || oct == 6) col = new Color(0.58f, 0.40f, 0.24f);      // rusted scrap plate
                else if (oct == 3)        col = new Color(0.84f, 0.66f, 0.18f);      // caution-yellow scrap plate
                else if (oct == 0 || oct == 5) col = new Color(0.40f, 0.44f, 0.50f); // gunmetal plate
                else                      col = new Color(0.56f, 0.60f, 0.66f);      // brushed steel plate
            }
            else if (isMine)
            {
                col = Color.Lerp(new Color(0.26f, 0.25f, 0.33f), new Color(0.38f, 0.36f, 0.46f), jitter + 0.5f);
                if (pocket > 0.15f)
                    col = Color.Lerp(col, new Color(0.24f, 0.14f, 0.36f), pocket);
            }
            else
            {
                // Mossy rock (SunnyMeadow, Forest, Farm, Swamp, Beach)
                Color stone = theme == TrackTheme.Beach
                    ? new Color(0.56f, 0.55f, 0.50f)
                    : new Color(0.46f, 0.47f, 0.49f);
                Color moss = theme == TrackTheme.Swamp
                    ? new Color(0.28f, 0.42f, 0.20f)
                    : (theme == TrackTheme.Beach ? new Color(0.32f, 0.54f, 0.34f) : new Color(0.32f, 0.56f, 0.24f));
                float mossNoise = Mathf.Sin(d.x * 3.8f + d.y * 2.5f) * Mathf.Cos(d.z * 3.3f - d.y * 2.1f);
                float mossAmt = SmoothStep01(0.12f, 0.48f, mossNoise);
                col = Color.Lerp(stone, moss, mossAmt);
            }

            col.r = Mathf.Clamp01(col.r + jitter);
            col.g = Mathf.Clamp01(col.g + jitter);
            col.b = Mathf.Clamp01(col.b + jitter);
            return col;
        }

        static Color ShadeBoulderVert(Color baseCol, float crack, TrackTheme theme)
        {
            if (crack <= 0.05f) return baseCol;
            if (theme == TrackTheme.Volcano)
                return Color.Lerp(baseCol, new Color(0.85f, 0.30f, 0.06f), crack * 0.7f);
            if (theme == TrackTheme.Glacier)
                return Color.Lerp(baseCol, new Color(0.34f, 0.58f, 0.80f), crack * 0.7f);
            return Palette.Darker(baseCol, crack * 0.58f);
        }

        static Mesh BuildSmoothSphere(float radius, int subdiv)
        {
            List<Vector3> unitVerts;
            List<int> tris;
            BuildIcosphere(subdiv, out unitVerts, out tris);
            var verts = new Vector3[unitVerts.Count];
            var norms = new Vector3[unitVerts.Count];
            var uvs = new Vector2[unitVerts.Count];
            for (int i = 0; i < unitVerts.Count; i++)
            {
                verts[i] = unitVerts[i] * radius;
                norms[i] = unitVerts[i];
                uvs[i] = new Vector2(Mathf.Atan2(unitVerts[i].z, unitVerts[i].x) / (Mathf.PI * 2f) + 0.5f,
                                     unitVerts[i].y * 0.5f + 0.5f);
            }
            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildGumballSphere(float radius)
        {
            // Glossy-looking striped gumball with swirling candy bands baked into vertex colours.
            List<Vector3> unitVerts;
            List<int> rawTris;
            BuildIcosphere(2, out unitVerts, out rawTris);

            Color strawberry = new Color(0.96f, 0.34f, 0.56f);
            Color cream = new Color(0.98f, 0.94f, 0.88f);
            Color mint = new Color(0.38f, 0.86f, 0.78f);
            Color lemon = new Color(0.98f, 0.84f, 0.34f);

            var verts = new Vector3[rawTris.Count];
            var norms = new Vector3[rawTris.Count];
            var uvs = new Vector2[rawTris.Count];
            var cols = new Color32[rawTris.Count];
            var tris = new int[rawTris.Count];

            for (int i = 0; i < rawTris.Count; i += 3)
            {
                Vector3 d0 = unitVerts[rawTris[i]];
                Vector3 d1 = unitVerts[rawTris[i + 1]];
                Vector3 d2 = unitVerts[rawTris[i + 2]];
                Vector3 mid = (d0 + d1 + d2).normalized;
                float angle = Mathf.Atan2(mid.z, mid.x) + mid.y * 2.2f;
                float stripe = Mathf.Repeat(angle / (Mathf.PI * 2f) * 3f + 3f, 1f);
                Color col;
                if (stripe < 0.32f)      col = strawberry;
                else if (stripe < 0.50f) col = cream;
                else if (stripe < 0.78f) col = mint;
                else if (stripe < 0.90f) col = cream;
                else                     col = lemon;

                for (int k = 0; k < 3; k++)
                {
                    Vector3 dk = k == 0 ? d0 : (k == 1 ? d1 : d2);
                    int idx = i + k;
                    verts[idx] = dk * radius;
                    norms[idx] = dk; // smooth sphere normals so candy looks glossy & round
                    uvs[idx] = Vector2.zero;
                    cols[idx] = (Color32)col;
                    tris[idx] = idx;
                }
            }

            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors32 = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BoulderVolcanoCore()
        {
            return GetOrCreate("Boulder_VolcanoCore", () => BuildSmoothSphere(1.86f, 2));
        }

        public static Mesh BoulderNeonBands(bool cyanBand)
        {
            return GetOrCreate(cyanBand ? "Boulder_NeonCyan" : "Boulder_NeonMagenta", () =>
            {
                var vm = new VMesh();
                Color col = cyanBand ? new Color(0.15f, 0.94f, 1.0f) : new Color(1.0f, 0.22f, 0.76f);
                const int segs = 28;
                float rInner = 1.94f;
                float rOuter = 2.02f;
                float halfW = 0.14f;

                // Two orthogonal glowing meridian/equatorial bands.
                Quaternion rot = cyanBand ? Quaternion.identity : Quaternion.Euler(90f, 0f, 45f);
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    Vector3 outH = rot * ((d0 + d1) * 0.5f);

                    Vector3 o0B = rot * (d0 * rOuter - Vector3.up * halfW);
                    Vector3 o0T = rot * (d0 * rOuter + Vector3.up * halfW);
                    Vector3 o1T = rot * (d1 * rOuter + Vector3.up * halfW);
                    Vector3 o1B = rot * (d1 * rOuter - Vector3.up * halfW);

                    Vector3 i0B = rot * (d0 * rInner - Vector3.up * halfW);
                    Vector3 i0T = rot * (d0 * rInner + Vector3.up * halfW);
                    Vector3 i1T = rot * (d1 * rInner + Vector3.up * halfW);
                    Vector3 i1B = rot * (d1 * rInner - Vector3.up * halfW);

                    vm.AddFlatQuad(o0B, o0T, o1T, o1B, col, outH);
                    vm.AddFlatQuad(i0T, o0T, o1T, i1T, col, rot * Vector3.up);
                    vm.AddFlatQuad(o0B, i0B, i1B, o1B, col, rot * Vector3.down);
                }
                return vm.ToMesh();
            });
        }

        public static Mesh BoulderRobotRivets()
        {
            return GetOrCreate("Boulder_RobotRivets", () =>
            {
                var vm = new VMesh();
                Color steel = new Color(0.70f, 0.74f, 0.80f);
                // Equatorial and meridian rivet studs around the 3 seam rings.
                for (int ring = 0; ring < 3; ring++)
                {
                    Quaternion rot = ring == 0 ? Quaternion.identity
                                   : (ring == 1 ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(0f, 0f, 90f));
                    const int count = 12;
                    for (int k = 0; k < count; k++)
                    {
                        float a = (k / (float)count) * Mathf.PI * 2f + 0.15f;
                        Vector3 dir = rot * new Vector3(Mathf.Cos(a), 0.14f, Mathf.Sin(a)).normalized;
                        Quaternion q = Quaternion.FromToRotation(Vector3.up, dir);
                        vm.AddBox(dir * 1.98f, new Vector3(0.16f, 0.10f, 0.16f), q, steel, 0.1f);
                    }
                }
                return vm.ToMesh();
            });
        }

        public static Mesh BoulderGeodeCrystals()
        {
            return GetOrCreate("Boulder_GeodeCrystals", () =>
            {
                var vm = new VMesh();
                Vector3[] pockets =
                {
                    new Vector3(0.75f, 0.45f, 0.48f).normalized,
                    new Vector3(-0.68f, -0.35f, 0.64f).normalized,
                    new Vector3(0.15f, -0.62f, -0.77f).normalized
                };
                Color[] shardCols =
                {
                    new Color(0.45f, 0.92f, 1.00f),
                    new Color(0.78f, 0.46f, 1.00f),
                    new Color(0.55f, 0.85f, 1.00f)
                };

                for (int p = 0; p < pockets.Length; p++)
                {
                    Vector3 axis = pockets[p];
                    Vector3 perpA = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.8f ? Vector3.up : Vector3.right).normalized;
                    Vector3 perpB = Vector3.Cross(axis, perpA).normalized;

                    for (int s = 0; s < 5; s++)
                    {
                        float a = s * 1.2566f + p * 0.7f;
                        float spread = s == 0 ? 0f : 0.22f;
                        Vector3 dir = (axis + (perpA * Mathf.Cos(a) + perpB * Mathf.Sin(a)) * spread).normalized;
                        Vector3 basePos = dir * 1.66f;
                        float len = s == 0 ? 0.44f : 0.34f;
                        float rad = s == 0 ? 0.15f : 0.11f;
                        AddCrystalPrism(vm, basePos, dir, rad, len, shardCols[(p + s) % shardCols.Length]);
                    }
                }
                return vm.ToMesh();
            });
        }

        static void AddCrystalPrism(VMesh vm, Vector3 basePos, Vector3 dir, float radius, float length, Color col)
        {
            Vector3 u = Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.85f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(dir, u).normalized;
            Vector3 tip = basePos + dir * length;
            Vector3 mid = basePos + dir * (length * 0.68f);
            const int sides = 5;
            Color tipCol = Palette.Lighter(col, 0.35f);

            for (int s = 0; s < sides; s++)
            {
                float a0 = (s / (float)sides) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 r0 = (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * radius;
                Vector3 r1 = (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * radius;
                Vector3 outH = (r0 + r1) * 0.5f;

                vm.AddFlatQuad(basePos + r0, mid + r0 * 0.88f, mid + r1 * 0.88f, basePos + r1, col, outH);
                vm.AddFlatTri(mid + r0 * 0.88f, tip, mid + r1 * 0.88f, col, tipCol, col, outH + dir * 0.5f);
            }
        }

        // =====================================================================================
        //  2. SLIP (PUDDLE — organic irregular wet rim, glossy liquid pool, theme details)
        // =====================================================================================

        static float PuddleRadius(float theta, int variant)
        {
            float p0 = variant * 1.7f + 0.4f;
            float p1 = variant * 2.9f + 1.1f;
            float p2 = variant * 4.1f + 0.2f;
            return 1.0f
                 + 0.13f * Mathf.Sin(theta * 2f + p0)
                 + 0.09f * Mathf.Cos(theta * 3f + p1)
                 + 0.05f * Mathf.Sin(theta * 5f + p2);
        }

        /// <summary>Irregular multi-lobe darker wet rim with smooth radial vertex-alpha feathering.</summary>
        public static Mesh PuddleWetRim(int variant, Color rimColor)
        {
            int v = Mod(variant, 3);
            string key = string.Format("PuddleRim_{0}_{1:F2}_{2:F2}_{3:F2}", v, rimColor.r, rimColor.g, rimColor.b);
            return GetOrCreate(key, () =>
            {
                const int segs = 32;
                const float rx = 2.88f;
                const float rz = 2.22f;

                var vm = new VMesh();
                Color cInner = new Color(rimColor.r, rimColor.g, rimColor.b, rimColor.a);
                Color cMid   = new Color(rimColor.r, rimColor.g, rimColor.b, rimColor.a * 0.78f);
                Color cOuter = new Color(rimColor.r, rimColor.g, rimColor.b, 0f);

                int centerIdx = vm.AddVertex(Vector3.zero, Vector3.up, cInner, new Vector2(0.5f, 0.5f));
                int ring0Start = 1;
                int ring1Start = ring0Start + segs;
                int ring2Start = ring1Start + segs;

                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float rad = PuddleRadius(a, v);
                    float x = Mathf.Cos(a) * rx * rad;
                    float z = Mathf.Sin(a) * rz * rad;
                    vm.AddVertex(new Vector3(x * 0.80f, 0f, z * 0.80f), Vector3.up, cInner, Vector2.zero);
                }
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float rad = PuddleRadius(a, v);
                    float x = Mathf.Cos(a) * rx * rad;
                    float z = Mathf.Sin(a) * rz * rad;
                    vm.AddVertex(new Vector3(x * 1.03f, 0f, z * 1.03f), Vector3.up, cMid, Vector2.zero);
                }
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float rad = PuddleRadius(a, v);
                    float x = Mathf.Cos(a) * rx * rad;
                    float z = Mathf.Sin(a) * rz * rad;
                    vm.AddVertex(new Vector3(x * 1.22f, 0f, z * 1.22f), Vector3.up, cOuter, Vector2.zero);
                }

                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    // Outward +Y winding: (center, sn, s) since angle goes +X -> +Z (counter-clockwise from above)
                    vm.AddRawTri(centerIdx, ring0Start + sn, ring0Start + s);

                    vm.AddRawTri(ring0Start + s, ring0Start + sn, ring1Start + sn);
                    vm.AddRawTri(ring0Start + s, ring1Start + sn, ring1Start + s);

                    vm.AddRawTri(ring1Start + s, ring1Start + sn, ring2Start + sn);
                    vm.AddRawTri(ring1Start + s, ring2Start + sn, ring2Start + s);
                }

                return vm.ToMesh();
            });
        }

        /// <summary>Irregular glossy liquid surface with gently curved meniscus edge normals.</summary>
        public static Mesh PuddleLiquid(int variant, float radiusScale)
        {
            int v = Mod(variant, 3);
            int sKey = Mathf.RoundToInt(radiusScale * 100f);
            return GetOrCreate("PuddleLiq_" + v + "_" + sKey, () =>
            {
                const int segs = 32;
                float rx = 2.80f * radiusScale;
                float rz = 2.15f * radiusScale;

                var vm = new VMesh();
                int centerIdx = vm.AddVertex(new Vector3(0f, 0.014f, 0f), Vector3.up, Color.white, new Vector2(0.5f, 0.5f));
                int innerStart = 1;
                int outerStart = innerStart + segs;

                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float rad = PuddleRadius(a, v);
                    float x = Mathf.Cos(a) * rx * rad;
                    float z = Mathf.Sin(a) * rz * rad;
                    Vector3 outN = new Vector3(Mathf.Cos(a) * 0.08f, 1f, Mathf.Sin(a) * 0.08f).normalized;
                    vm.AddVertex(new Vector3(x * 0.82f, 0.012f, z * 0.82f), outN, Color.white,
                        new Vector2(0.5f + Mathf.Cos(a) * 0.4f, 0.5f + Mathf.Sin(a) * 0.4f));
                }
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float rad = PuddleRadius(a, v);
                    float x = Mathf.Cos(a) * rx * rad;
                    float z = Mathf.Sin(a) * rz * rad;
                    Vector3 meniscusN = new Vector3(Mathf.Cos(a) * 0.38f, 0.92f, Mathf.Sin(a) * 0.38f).normalized;
                    vm.AddVertex(new Vector3(x, 0.000f, z), meniscusN, Color.white,
                        new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                }

                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    vm.AddRawTri(centerIdx, innerStart + sn, innerStart + s);
                    vm.AddRawTri(innerStart + s, innerStart + sn, outerStart + sn);
                    vm.AddRawTri(innerStart + s, outerStart + sn, outerStart + s);
                }

                return vm.ToMesh();
            });
        }

        /// <summary>Theme-specific surface detail overlay (oil rainbow sheen, chocolate swirl, ice cracks, water glints).</summary>
        public static Mesh PuddleDetail(int variant, TrackTheme theme)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("PuddleDetail_" + theme + "_" + v, () =>
            {
                var vm = new VMesh();
                if (theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity)
                {
                    // Iridescent oil-sheen crescent ribbons (cyan, violet, emerald, amber) fading cleanly to 0 alpha.
                    Color[] sheenCols =
                    {
                        new Color(0.18f, 0.85f, 0.96f, 0.46f),
                        new Color(0.84f, 0.28f, 0.92f, 0.42f),
                        new Color(0.28f, 0.92f, 0.52f, 0.38f)
                    };
                    for (int b = 0; b < 3; b++)
                    {
                        float startA = v * 1.1f + b * 2.05f;
                        float rad = 0.72f + b * 0.42f;
                        AddFlatArcRibbon(vm, Vector3.zero, rad * 1.18f, rad * 0.92f, startA, startA + 1.85f,
                            0.36f, sheenCols[b], 12);
                    }
                }
                else if (theme == TrackTheme.CandyCanyon)
                {
                    // Creamy milk-chocolate swirl ribbons inside melted chocolate puddle.
                    Color swirl = new Color(0.58f, 0.34f, 0.18f, 0.62f);
                    AddFlatArcRibbon(vm, Vector3.zero, 1.45f, 1.10f, v * 0.9f, v * 0.9f + 2.6f, 0.34f, swirl, 14);
                    AddFlatArcRibbon(vm, Vector3.zero, 0.72f, 0.56f, v * 0.9f + 2.2f, v * 0.9f + 4.4f, 0.24f, swirl, 10);
                }
                else if (theme == TrackTheme.Glacier)
                {
                    // Pale white crystalline fracture lines across thin ice.
                    Color crackCol = new Color(0.92f, 0.97f, 1.00f, 0.72f);
                    Color crackFade = new Color(0.92f, 0.97f, 1.00f, 0f);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = v * 0.8f + k * 1.25f;
                        Vector3 p0 = new Vector3(Mathf.Cos(a + 0.4f) * 0.25f, 0f, Mathf.Sin(a + 0.4f) * 0.20f);
                        Vector3 p1 = new Vector3(Mathf.Cos(a + 0.1f) * 1.15f, 0f, Mathf.Sin(a + 0.1f) * 0.90f);
                        Vector3 p2 = new Vector3(Mathf.Cos(a - 0.1f) * 2.15f, 0f, Mathf.Sin(a - 0.1f) * 1.65f);
                        AddThinLineXZ(vm, p0, p1, 0.045f, crackCol, crackCol);
                        AddThinLineXZ(vm, p1, p2, 0.030f, crackCol, crackFade);
                    }
                }
                else
                {
                    // Crisp soft water-reflection sheen crescent + tiny satellite droplet rim specks.
                    Color sheen = theme == TrackTheme.Swamp
                        ? new Color(0.66f, 0.78f, 0.64f, 0.32f)
                        : new Color(0.84f, 0.95f, 1.00f, 0.40f);
                    AddFlatArcRibbon(vm, new Vector3(0.35f, 0f, 0.25f), 1.35f, 0.95f, 0.2f + v * 0.6f, 1.9f + v * 0.6f,
                        0.32f, sheen, 10);
                    AddFlatArcRibbon(vm, new Vector3(-0.55f, 0f, -0.35f), 0.90f, 0.68f, 3.2f + v * 0.6f, 4.7f + v * 0.6f,
                        0.22f, sheen, 8);
                }
                return vm.ToMesh();
            });
        }

        static void AddFlatArcRibbon(VMesh vm, Vector3 offset, float rx, float rz, float aStart, float aEnd,
                                     float width, Color col, int segs)
        {
            Color fade = new Color(col.r, col.g, col.b, 0f);
            float hw = width * 0.5f;
            for (int s = 0; s < segs; s++)
            {
                float t0 = s / (float)segs;
                float t1 = (s + 1) / (float)segs;
                float a0 = Mathf.Lerp(aStart, aEnd, t0);
                float a1 = Mathf.Lerp(aStart, aEnd, t1);
                float env0 = Mathf.Sin(t0 * Mathf.PI);
                float env1 = Mathf.Sin(t1 * Mathf.PI);
                Color c0 = new Color(col.r, col.g, col.b, col.a * env0);
                Color c1 = new Color(col.r, col.g, col.b, col.a * env1);

                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 p0 = offset + new Vector3(d0.x * rx, 0f, d0.z * rz);
                Vector3 p1 = offset + new Vector3(d1.x * rx, 0f, d1.z * rz);

                // Inner half & outer half feather to 0 alpha on both edges of the ribbon
                vm.AddFlatQuad(p0 - d0 * hw, p0, p1, p1 - d1 * hw, fade, c0, c1, fade, Vector3.up);
                vm.AddFlatQuad(p0, p0 + d0 * hw, p1 + d1 * hw, p1, c0, fade, fade, c1, Vector3.up);
            }
        }

        static void AddThinLineXZ(VMesh vm, Vector3 a, Vector3 b, float halfWidth, Color ca, Color cb)
        {
            Vector3 d = b - a;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return;
            Vector3 perp = new Vector3(-d.z, 0f, d.x).normalized * halfWidth;
            vm.AddFlatQuad(a - perp, a + perp, b + perp, b - perp, ca, ca, cb, cb, Vector3.up);
        }

        // =====================================================================================
        //  3. WALL (MOVING WALL — width x 2.2 x 1.0, themed per world)
        // =====================================================================================

        public static Mesh MovingWallBody(TrackTheme theme, float width)
        {
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("Wall_" + theme + "_" + wb, () => BuildMovingWall(theme, w));
        }

        static Mesh BuildMovingWall(TrackTheme theme, float width)
        {
            var vm = new VMesh();
            switch (theme)
            {
                case TrackTheme.Farm:
                    BuildHayBaleWall(vm, width);
                    break;
                case TrackTheme.Dunes:
                case TrackTheme.Mesa:
                    BuildSandstoneWall(vm, width, theme == TrackTheme.Mesa);
                    break;
                case TrackTheme.Glacier:
                    BuildIceBlockWall(vm, width);
                    break;
                case TrackTheme.CandyCanyon:
                    BuildCakeSlabWall(vm, width);
                    break;
                case TrackTheme.RobotFactory:
                    BuildSteelShutterWall(vm, width);
                    break;
                case TrackTheme.NeonCity:
                    BuildNeonConcreteWall(vm, width);
                    break;
                case TrackTheme.Mine:
                    BuildTimberRockWall(vm, width);
                    break;
                default:
                    BuildStackedCratesWall(vm, width, theme);
                    break;
            }
            return vm.ToMesh();
        }

        static void BuildHayBaleWall(VMesh vm, float width)
        {
            Color strawA = new Color(0.88f, 0.72f, 0.28f);
            Color strawB = new Color(0.82f, 0.64f, 0.24f);
            Color twine = new Color(0.46f, 0.30f, 0.14f);

            int cols = Mathf.Max(2, Mathf.RoundToInt(width / 1.55f));
            float baleW = (width - 0.08f * (cols - 1)) / cols;

            for (int row = 0; row < 2; row++)
            {
                float cy = row == 0 ? -0.54f : 0.54f;
                float shift = row == 1 ? 0.08f : -0.06f;
                for (int c = 0; c < cols; c++)
                {
                    float cx = -width * 0.5f + baleW * 0.5f + c * (baleW + 0.08f) + shift * ((c & 1) == 0 ? 1f : -1f) * 0.4f;
                    cx = Mathf.Clamp(cx, -width * 0.5f + baleW * 0.5f, width * 0.5f - baleW * 0.5f);
                    Color col = ((row + c) & 1) == 0 ? strawA : strawB;
                    vm.AddBevelBox(new Vector3(cx, cy, 0f), new Vector3(baleW, 1.04f, 0.98f), 0.12f, col, null, 0.16f);

                    // Twin dark twine ties wrapping each hay bale
                    float tOff = baleW * 0.26f;
                    vm.AddBox(new Vector3(cx - tOff, cy, 0f), new Vector3(0.06f, 1.07f, 1.01f), twine, 0.1f);
                    vm.AddBox(new Vector3(cx + tOff, cy, 0f), new Vector3(0.06f, 1.07f, 1.01f), twine, 0.1f);
                }
            }
        }

        static void BuildSandstoneWall(VMesh vm, float width, bool isMesa)
        {
            Color deep = isMesa ? new Color(0.64f, 0.29f, 0.18f) : new Color(0.76f, 0.52f, 0.30f);
            Color mid = isMesa ? new Color(0.78f, 0.44f, 0.26f) : new Color(0.84f, 0.64f, 0.40f);
            Color cream = isMesa ? new Color(0.86f, 0.72f, 0.52f) : new Color(0.90f, 0.78f, 0.56f);
            Color mortar = Palette.Darker(deep, 0.45f);

            // Recessed dark mortar core
            vm.AddBox(Vector3.zero, new Vector3(width - 0.14f, 2.08f, 0.86f), mortar, 0.12f);

            int rows = 3;
            float rowH = 2.18f / rows;
            for (int r = 0; r < rows; r++)
            {
                float cy = -1.09f + rowH * (r + 0.5f);
                int cols = r == 1 ? Mathf.Max(2, Mathf.RoundToInt(width / 1.25f) + 1) : Mathf.Max(2, Mathf.RoundToInt(width / 1.45f));
                float bw = (width - 0.06f * (cols - 1)) / cols;
                Color rowCol = r == 0 ? deep : (r == 1 ? cream : mid);

                for (int c = 0; c < cols; c++)
                {
                    float cx = -width * 0.5f + bw * 0.5f + c * (bw + 0.06f);
                    Color blockCol = ((c + r) & 1) == 0 ? rowCol : Palette.Darker(rowCol, 0.08f);
                    vm.AddBevelBox(new Vector3(cx, cy, 0f), new Vector3(bw, rowH - 0.05f, 0.98f), 0.08f, blockCol, null, 0.15f);
                }
            }
        }

        static void BuildIceBlockWall(VMesh vm, float width)
        {
            Color iceCore = new Color(0.46f, 0.76f, 0.94f);
            Color iceBright = new Color(0.68f, 0.89f, 0.98f);
            Color snowCap = new Color(0.92f, 0.96f, 1.00f);

            // Carved glacier-ice monolith in 2-3 faceted vertical slabs
            int slabs = Mathf.Max(2, Mathf.RoundToInt(width / 1.6f));
            float sw = (width - 0.04f * (slabs - 1)) / slabs;
            for (int i = 0; i < slabs; i++)
            {
                float cx = -width * 0.5f + sw * 0.5f + i * (sw + 0.04f);
                Color c = (i & 1) == 0 ? iceCore : iceBright;
                vm.AddBevelBox(new Vector3(cx, -0.06f, 0f), new Vector3(sw, 2.02f, 0.96f), 0.12f, c, snowCap, 0.12f);
            }
            // Sculpted snow cap perched across the top edge
            vm.AddBevelBox(new Vector3(0f, 0.98f, 0f), new Vector3(width + 0.06f, 0.28f, 1.04f), 0.10f, snowCap, snowCap, 0.06f);
        }

        static void BuildCakeSlabWall(VMesh vm, float width)
        {
            Color sponge = new Color(0.95f, 0.82f, 0.54f);
            Color jam = new Color(0.94f, 0.44f, 0.62f);
            Color frosting = new Color(0.99f, 0.91f, 0.94f);

            // Lower sponge, strawberry cream filling, upper sponge
            vm.AddBevelBox(new Vector3(0f, -0.62f, 0f), new Vector3(width, 0.92f, 0.96f), 0.07f, sponge, null, 0.12f);
            vm.AddBox(new Vector3(0f, -0.04f, 0f), new Vector3(width * 0.99f, 0.26f, 0.98f), jam, 0.10f);
            vm.AddBevelBox(new Vector3(0f, 0.50f, 0f), new Vector3(width, 0.84f, 0.96f), 0.07f, sponge, null, 0.12f);

            // Thick frosting roof cap
            vm.AddBevelBox(new Vector3(0f, 0.96f, 0f), new Vector3(width + 0.08f, 0.30f, 1.06f), 0.11f, frosting, frosting, 0.06f);

            // Frosting drips along both front (+Z) and back (-Z) faces
            int drips = Mathf.Max(4, Mathf.RoundToInt(width * 1.8f));
            for (int d = 0; d < drips; d++)
            {
                float tx = (d + 0.5f) / drips;
                float x = Mathf.Lerp(-width * 0.45f, width * 0.45f, tx);
                float dripLen = 0.28f + ((d * 37) % 5) * 0.08f;
                vm.AddBevelBox(new Vector3(x, 0.84f - dripLen * 0.5f,  0.49f), new Vector3(0.24f, dripLen, 0.10f), 0.04f, frosting, null, 0.06f);
                vm.AddBevelBox(new Vector3(x, 0.84f - dripLen * 0.5f, -0.49f), new Vector3(0.24f, dripLen, 0.10f), 0.04f, frosting, null, 0.06f);
            }

            // Colourful sprinkles on top
            Color[] sprinkles =
            {
                new Color(0.98f, 0.32f, 0.52f),
                new Color(0.32f, 0.86f, 0.78f),
                new Color(0.98f, 0.82f, 0.24f),
                new Color(0.68f, 0.48f, 0.96f)
            };
            int sprCount = Mathf.Max(6, Mathf.RoundToInt(width * 2.5f));
            for (int s = 0; s < sprCount; s++)
            {
                float sx = Mathf.Lerp(-width * 0.44f, width * 0.44f, (s + 0.5f) / sprCount);
                float sz = ((s % 3) - 1) * 0.26f;
                Quaternion rot = Quaternion.Euler(0f, s * 53f, 0f);
                vm.AddBox(new Vector3(sx, 1.13f, sz), new Vector3(0.22f, 0.06f, 0.08f), rot, sprinkles[s % sprinkles.Length], 0.08f);
            }
        }

        static void BuildSteelShutterWall(VMesh vm, float width)
        {
            Color frameDark = new Color(0.24f, 0.27f, 0.32f);
            Color slatA = new Color(0.46f, 0.50f, 0.56f);
            Color slatB = new Color(0.38f, 0.42f, 0.48f);
            Color yellow = new Color(0.96f, 0.76f, 0.12f);
            Color black = new Color(0.14f, 0.15f, 0.18f);

            // Outer structural steel frame
            float frameW = 0.22f;
            vm.AddBevelBox(new Vector3(-width * 0.5f + frameW * 0.5f, 0f, 0f), new Vector3(frameW, 2.20f, 1.02f), 0.04f, frameDark, null, 0.14f);
            vm.AddBevelBox(new Vector3( width * 0.5f - frameW * 0.5f, 0f, 0f), new Vector3(frameW, 2.20f, 1.02f), 0.04f, frameDark, null, 0.14f);

            // Horizontal ribbed steel shutter slats
            float innerW = Mathf.Max(0.6f, width - frameW * 2f);
            const int slats = 6;
            float slatH = 1.48f / slats;
            for (int i = 0; i < slats; i++)
            {
                float cy = -0.74f + slatH * (i + 0.5f);
                vm.AddBevelBox(new Vector3(0f, cy, 0f), new Vector3(innerW, slatH - 0.02f, 0.86f), 0.03f,
                    (i & 1) == 0 ? slatA : slatB, null, 0.14f);
            }

            // Top and bottom hazard-striped bumper bars (alternating yellow & black blocks)
            int stripes = Mathf.Max(4, Mathf.RoundToInt(width * 2.0f));
            float sw = width / stripes;
            for (int s = 0; s < stripes; s++)
            {
                float cx = -width * 0.5f + sw * (s + 0.5f);
                Color colTop = (s & 1) == 0 ? yellow : black;
                Color colBot = (s & 1) == 1 ? yellow : black;
                vm.AddBevelBox(new Vector3(cx,  0.94f, 0f), new Vector3(sw, 0.34f, 1.04f), 0.03f, colTop, null, 0.10f);
                vm.AddBevelBox(new Vector3(cx, -0.94f, 0f), new Vector3(sw, 0.32f, 1.04f), 0.03f, colBot, null, 0.10f);
            }
        }

        static void BuildNeonConcreteWall(VMesh vm, float width)
        {
            Color concreteDark = new Color(0.18f, 0.20f, 0.26f);
            Color concreteMid = new Color(0.26f, 0.29f, 0.36f);
            Color trim = new Color(0.12f, 0.14f, 0.20f);

            // Flared security concrete base + chamfered upper wall slab
            vm.AddBevelBox(new Vector3(0f, -0.82f, 0f), new Vector3(width, 0.56f, 1.02f), 0.08f, concreteDark, null, 0.14f);
            vm.AddBevelBox(new Vector3(0f,  0.22f, 0f), new Vector3(width * 0.96f, 1.62f, 0.84f), 0.10f, concreteMid, null, 0.14f);

            // Recessed architectural vertical ribs
            int ribs = Mathf.Max(2, Mathf.RoundToInt(width / 1.1f));
            for (int r = 0; r < ribs; r++)
            {
                float rx = Mathf.Lerp(-width * 0.38f, width * 0.38f, ribs == 1 ? 0.5f : r / (float)(ribs - 1));
                vm.AddBox(new Vector3(rx, 0.22f, 0f), new Vector3(0.16f, 1.54f, 0.90f), trim, 0.12f);
            }
        }

        static void BuildTimberRockWall(VMesh vm, float width)
        {
            Color rockA = new Color(0.32f, 0.31f, 0.38f);
            Color rockB = new Color(0.42f, 0.40f, 0.48f);
            Color timber = new Color(0.46f, 0.30f, 0.16f);
            Color iron = new Color(0.22f, 0.24f, 0.28f);

            // Stacked dark cavern rock chunks inside
            int cols = Mathf.Max(2, Mathf.RoundToInt(width / 1.15f));
            float cw = (width - 0.36f) / cols;
            for (int r = 0; r < 2; r++)
            {
                float cy = r == 0 ? -0.45f : 0.42f;
                for (int c = 0; c < cols; c++)
                {
                    float cx = -(width - 0.36f) * 0.5f + cw * (c + 0.5f);
                    vm.AddBevelBox(new Vector3(cx, cy, 0f), new Vector3(cw * 0.96f, 0.84f, 0.86f), 0.14f,
                        ((r + c) & 1) == 0 ? rockA : rockB, null, 0.18f);
                }
            }

            // Heavy mine timber frame: left/right posts, top/bottom beams & iron corner straps
            vm.AddBevelBox(new Vector3(-width * 0.5f + 0.14f, 0f, 0f), new Vector3(0.26f, 2.20f, 1.02f), 0.04f, timber, null, 0.16f);
            vm.AddBevelBox(new Vector3( width * 0.5f - 0.14f, 0f, 0f), new Vector3(0.26f, 2.20f, 1.02f), 0.04f, timber, null, 0.16f);
            vm.AddBevelBox(new Vector3(0f,  0.96f, 0f), new Vector3(width + 0.04f, 0.26f, 1.02f), 0.04f, timber, null, 0.16f);
            vm.AddBevelBox(new Vector3(0f, -0.96f, 0f), new Vector3(width + 0.04f, 0.26f, 1.02f), 0.04f, timber, null, 0.16f);
            vm.AddBox(new Vector3(0f, 0.0f, 0f), new Vector3(width - 0.16f, 0.18f, 1.00f), timber, 0.14f);

            // Iron straps at corners
            vm.AddBox(new Vector3(-width * 0.5f + 0.14f,  0.96f, 0f), new Vector3(0.30f, 0.30f, 1.06f), iron, 0.12f);
            vm.AddBox(new Vector3( width * 0.5f - 0.14f,  0.96f, 0f), new Vector3(0.30f, 0.30f, 1.06f), iron, 0.12f);
            vm.AddBox(new Vector3(-width * 0.5f + 0.14f, -0.96f, 0f), new Vector3(0.30f, 0.30f, 1.06f), iron, 0.12f);
            vm.AddBox(new Vector3( width * 0.5f - 0.14f, -0.96f, 0f), new Vector3(0.30f, 0.30f, 1.06f), iron, 0.12f);
        }

        static void BuildStackedCratesWall(VMesh vm, float width, TrackTheme theme)
        {
            Color woodLight;
            Color woodDark;
            Color plankAccent;
            if (theme == TrackTheme.Swamp)
            {
                woodLight = new Color(0.50f, 0.44f, 0.28f);
                woodDark = new Color(0.34f, 0.32f, 0.18f);
                plankAccent = new Color(0.36f, 0.48f, 0.24f);
            }
            else if (theme == TrackTheme.Beach)
            {
                woodLight = new Color(0.80f, 0.68f, 0.48f);
                woodDark = new Color(0.60f, 0.48f, 0.32f);
                plankAccent = new Color(0.22f, 0.68f, 0.76f);
            }
            else if (theme == TrackTheme.Volcano)
            {
                woodLight = new Color(0.38f, 0.26f, 0.20f);
                woodDark = new Color(0.24f, 0.16f, 0.14f);
                plankAccent = new Color(0.86f, 0.34f, 0.14f);
            }
            else
            {
                woodLight = new Color(0.76f, 0.56f, 0.32f);
                woodDark = new Color(0.56f, 0.38f, 0.20f);
                plankAccent = new Color(0.88f, 0.30f, 0.22f);
            }

            // Bottom row of stout framed crates
            int crates = Mathf.Max(2, Mathf.RoundToInt(width / 1.35f));
            float cw = (width - 0.08f * (crates - 1)) / crates;
            for (int i = 0; i < crates; i++)
            {
                float cx = -width * 0.5f + cw * 0.5f + i * (cw + 0.08f);
                AddMiniCrate(vm, new Vector3(cx, -0.52f, 0f), new Vector3(cw, 1.14f, 0.94f), woodLight, woodDark);
            }

            // Upper stacked smaller crate + horizontal nailed planks spanning the top half
            int topCrates = Mathf.Max(1, crates - 1);
            float tcw = Mathf.Min(1.35f, (width * 0.84f) / topCrates);
            for (int i = 0; i < topCrates; i++)
            {
                float cx = topCrates == 1 ? 0f : Mathf.Lerp(-width * 0.28f, width * 0.28f, i / (float)(topCrates - 1));
                AddMiniCrate(vm, new Vector3(cx, 0.56f, 0f), new Vector3(tcw * 0.92f, 1.02f, 0.88f),
                    Palette.Lighter(woodLight, 0.06f), woodDark);
            }

            // Nailed horizontal planks bridging front & back for unified barricade silhouette
            vm.AddBevelBox(new Vector3(0f, 0.72f,  0.46f), new Vector3(width * 0.98f, 0.28f, 0.10f), 0.02f, plankAccent, null, 0.12f);
            vm.AddBevelBox(new Vector3(0f, 0.72f, -0.46f), new Vector3(width * 0.98f, 0.28f, 0.10f), 0.02f, plankAccent, null, 0.12f);
            vm.AddBevelBox(new Vector3(0f, 0.20f,  0.46f), new Vector3(width * 0.94f, 0.24f, 0.10f), 0.02f, woodLight, null, 0.14f);
            vm.AddBevelBox(new Vector3(0f, 0.20f, -0.46f), new Vector3(width * 0.94f, 0.24f, 0.10f), 0.02f, woodLight, null, 0.14f);
        }

        static void AddMiniCrate(VMesh vm, Vector3 center, Vector3 size, Color plankCol, Color frameCol)
        {
            // Recessed plank core
            vm.AddBox(center, new Vector3(size.x - 0.12f, size.y - 0.12f, size.z - 0.12f), plankCol, 0.14f);
            // Perimeter framing rails on front/back/sides
            float r = 0.10f;
            float hx = size.x * 0.5f - r * 0.5f;
            float hy = size.y * 0.5f - r * 0.5f;
            float hz = size.z * 0.5f - r * 0.5f;
            vm.AddBox(center + new Vector3(0f,  hy,  hz), new Vector3(size.x, r, r), frameCol, 0.12f);
            vm.AddBox(center + new Vector3(0f, -hy,  hz), new Vector3(size.x, r, r), frameCol, 0.12f);
            vm.AddBox(center + new Vector3(0f,  hy, -hz), new Vector3(size.x, r, r), frameCol, 0.12f);
            vm.AddBox(center + new Vector3(0f, -hy, -hz), new Vector3(size.x, r, r), frameCol, 0.12f);
            vm.AddBox(center + new Vector3(-hx, 0f,  hz), new Vector3(r, size.y, r), frameCol, 0.12f);
            vm.AddBox(center + new Vector3( hx, 0f,  hz), new Vector3(r, size.y, r), frameCol, 0.12f);
            vm.AddBox(center + new Vector3(-hx, 0f, -hz), new Vector3(r, size.y, r), frameCol, 0.12f);
            vm.AddBox(center + new Vector3( hx, 0f, -hz), new Vector3(r, size.y, r), frameCol, 0.12f);
        }

        public static Mesh MovingWallGlow(TrackTheme theme, float width)
        {
            if (theme != TrackTheme.NeonCity) return null;
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("WallGlow_" + theme + "_" + wb, () =>
            {
                var vm = new VMesh();
                Color cyan = new Color(0.15f, 0.94f, 1.0f);
                // Top and side neon edge bars hugging the concrete block
                vm.AddBox(new Vector3(0f, 1.04f,  0.43f), new Vector3(w * 0.96f, 0.09f, 0.07f), cyan, 0.02f);
                vm.AddBox(new Vector3(0f, 1.04f, -0.43f), new Vector3(w * 0.96f, 0.09f, 0.07f), cyan, 0.02f);
                vm.AddBox(new Vector3(-w * 0.48f, 0.22f,  0.43f), new Vector3(0.09f, 1.62f, 0.07f), cyan, 0.02f);
                vm.AddBox(new Vector3( w * 0.48f, 0.22f,  0.43f), new Vector3(0.09f, 1.62f, 0.07f), cyan, 0.02f);
                vm.AddBox(new Vector3(-w * 0.48f, 0.22f, -0.43f), new Vector3(0.09f, 1.62f, 0.07f), cyan, 0.02f);
                vm.AddBox(new Vector3( w * 0.48f, 0.22f, -0.43f), new Vector3(0.09f, 1.62f, 0.07f), cyan, 0.02f);
                return vm.ToMesh();
            });
        }

        // =====================================================================================
        //  4. SMASH — HAMMER (Post, Arm, Mallet/Piston Head, themed per world)
        // =====================================================================================

        public static Mesh HammerPost(TrackTheme theme)
        {
            return GetOrCreate("HammerPost_" + theme, () =>
            {
                var vm = new VMesh();
                Color postCol, trimCol;
                HammerPalette(theme, out postCol, out trimCol, out _, out _);

                Vector2[] prof =
                {
                    new Vector2(0.72f, -3.40f),
                    new Vector2(0.72f, -3.10f),
                    new Vector2(0.50f, -2.92f),
                    new Vector2(0.44f, -0.42f),
                    new Vector2(0.58f, -0.32f),
                    new Vector2(0.58f,  0.34f),
                    new Vector2(0.42f,  0.48f),
                    new Vector2(0.00f,  0.50f)
                };
                Color[] cols =
                {
                    trimCol, trimCol, postCol, postCol, trimCol, trimCol, Palette.Lighter(trimCol, 0.12f), Palette.Lighter(trimCol, 0.18f)
                };
                vm.AddLatheY(Vector3.zero, prof, cols, 12, true, false);
                return vm.ToMesh();
            });
        }

        public static Mesh HammerArm(TrackTheme theme, float armLen, float sideSign)
        {
            int lb = Mathf.Max(6, Mathf.RoundToInt(armLen * 2f));
            float len = lb * 0.5f;
            int sTag = sideSign >= 0f ? 1 : 0;
            return GetOrCreate("HammerArm_" + theme + "_" + lb + "_" + sTag, () =>
            {
                var vm = new VMesh();
                Color postCol, trimCol, headCol, accentCol;
                HammerPalette(theme, out postCol, out trimCol, out headCol, out accentCol);
                float dirX = sideSign >= 0f ? -1f : 1f;
                bool isPiston = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;

                if (isPiston)
                {
                    // Telescoping hydraulic piston sleeve + chrome inner shaft + collar rings
                    float sleeveLen = len * 0.48f;
                    vm.AddCylinder(new Vector3(dirX * sleeveLen * 0.5f, 0f, 0f), 0.34f, 0.34f, sleeveLen, 12, 0, trimCol);
                    vm.AddCylinder(new Vector3(dirX * sleeveLen, 0f, 0f), 0.40f, 0.40f, 0.18f, 12, 0, accentCol);
                    vm.AddCylinder(new Vector3(dirX * len * 0.52f, 0f, 0f), 0.20f, 0.20f, len * 0.96f, 12, 0, Palette.Chrome);
                }
                else if (theme == TrackTheme.CandyCanyon)
                {
                    // Striped peppermint handle
                    int segs = Mathf.Max(4, Mathf.RoundToInt(len * 1.4f));
                    float sl = len / segs;
                    for (int i = 0; i < segs; i++)
                    {
                        float cx = dirX * (sl * (i + 0.5f));
                        Color c = (i & 1) == 0 ? new Color(0.96f, 0.94f, 0.94f) : new Color(0.96f, 0.30f, 0.46f);
                        vm.AddCylinder(new Vector3(cx, 0f, 0f), 0.24f, 0.24f, sl + 0.02f, 10, 0, c);
                    }
                }
                else
                {
                    // Stout wooden/stone mallet handle with iron reinforcement collar bands
                    vm.AddBevelBox(new Vector3(dirX * len * 0.5f, 0f, 0f), new Vector3(len, 0.44f, 0.44f), 0.07f, postCol, null, 0.14f);
                    vm.AddBox(new Vector3(dirX * len * 0.22f, 0f, 0f), new Vector3(0.22f, 0.52f, 0.52f), trimCol, 0.12f);
                    vm.AddBox(new Vector3(dirX * len * 0.72f, 0f, 0f), new Vector3(0.22f, 0.52f, 0.52f), trimCol, 0.12f);
                }
                return vm.ToMesh();
            });
        }

        public static Mesh HammerHead(TrackTheme theme)
        {
            return GetOrCreate("HammerHead_" + theme, () =>
            {
                var vm = new VMesh();
                Color postCol, trimCol, headCol, accentCol;
                HammerPalette(theme, out postCol, out trimCol, out headCol, out accentCol);
                bool isPiston = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;

                if (isPiston)
                {
                    // Heavy industrial/cyber hydraulic ram piston head (striking faces along +Z and -Z)
                    vm.AddBevelBox(Vector3.zero, new Vector3(2.15f, 2.25f, 1.90f), 0.18f, headCol, null, 0.16f);
                    // Twin heavy impact bumper plates on +Z and -Z
                    vm.AddBevelBox(new Vector3(0f, 0f,  1.06f), new Vector3(1.96f, 2.06f, 0.28f), 0.08f, accentCol, null, 0.12f);
                    vm.AddBevelBox(new Vector3(0f, 0f, -1.06f), new Vector3(1.96f, 2.06f, 0.28f), 0.08f, accentCol, null, 0.12f);
                    // Top & bottom hydraulic clamp ribs
                    vm.AddBox(new Vector3(0f,  1.15f, 0f), new Vector3(1.60f, 0.16f, 1.60f), trimCol, 0.14f);
                    vm.AddBox(new Vector3(0f, -1.15f, 0f), new Vector3(1.60f, 0.16f, 1.60f), trimCol, 0.14f);
                }
                else
                {
                    // Crafted barrel-shaped mallet head oriented along Z (flat faces smash cars on swing!)
                    Color faceCol = Palette.Lighter(headCol, 0.14f);
                    vm.AddCylinder(Vector3.zero, 1.06f, 1.06f, 2.24f, 14, 2, headCol, faceCol);
                    // Central wider belly ring & twin iron/frosting hoop bands
                    vm.AddCylinder(Vector3.zero, 1.15f, 1.15f, 0.86f, 14, 2, Palette.Darker(headCol, 0.06f), headCol);
                    vm.AddCylinder(new Vector3(0f, 0f,  0.76f), 1.13f, 1.13f, 0.26f, 14, 2, trimCol, trimCol);
                    vm.AddCylinder(new Vector3(0f, 0f, -0.76f), 1.13f, 1.13f, 0.26f, 14, 2, trimCol, trimCol);
                    // Proud bevelled striking caps on +Z and -Z
                    vm.AddCylinder(new Vector3(0f, 0f,  1.16f), 0.94f, 0.84f, 0.18f, 14, 2, accentCol, accentCol);
                    vm.AddCylinder(new Vector3(0f, 0f, -1.16f), 0.84f, 0.94f, 0.18f, 14, 2, accentCol, accentCol);
                }

                return vm.ToMesh();
            });
        }

        public static Mesh HammerHeadGlow(TrackTheme theme)
        {
            if (theme != TrackTheme.NeonCity && theme != TrackTheme.Volcano && theme != TrackTheme.Mine)
                return null;
            return GetOrCreate("HammerGlow_" + theme, () =>
            {
                var vm = new VMesh();
                Color c = theme == TrackTheme.Volcano
                    ? new Color(1.0f, 0.38f, 0.10f)
                    : (theme == TrackTheme.Mine ? new Color(0.45f, 0.92f, 1.0f) : new Color(0.18f, 0.95f, 1.0f));

                if (theme == TrackTheme.NeonCity)
                {
                    vm.AddBox(new Vector3(0f,  0.88f,  1.22f), new Vector3(1.88f, 0.12f, 0.08f), c, 0.02f);
                    vm.AddBox(new Vector3(0f, -0.88f,  1.22f), new Vector3(1.88f, 0.12f, 0.08f), c, 0.02f);
                    vm.AddBox(new Vector3(0f,  0.88f, -1.22f), new Vector3(1.88f, 0.12f, 0.08f), c, 0.02f);
                    vm.AddBox(new Vector3(0f, -0.88f, -1.22f), new Vector3(1.88f, 0.12f, 0.08f), c, 0.02f);
                }
                else
                {
                    // Glowing core band wrapping the forged/crystal mallet belly
                    vm.AddCylinder(Vector3.zero, 1.18f, 1.18f, 0.16f, 14, 2, c, c);
                }
                return vm.ToMesh();
            });
        }

        static void HammerPalette(TrackTheme theme, out Color postCol, out Color trimCol, out Color headCol, out Color accentCol)
        {
            switch (theme)
            {
                case TrackTheme.RobotFactory:
                    postCol = new Color(0.36f, 0.40f, 0.46f);
                    trimCol = new Color(0.24f, 0.27f, 0.32f);
                    headCol = new Color(0.44f, 0.48f, 0.54f);
                    accentCol = new Color(0.95f, 0.74f, 0.14f);
                    break;
                case TrackTheme.NeonCity:
                    postCol = new Color(0.20f, 0.22f, 0.30f);
                    trimCol = new Color(0.14f, 0.16f, 0.24f);
                    headCol = new Color(0.24f, 0.26f, 0.36f);
                    accentCol = new Color(0.92f, 0.24f, 0.68f);
                    break;
                case TrackTheme.CandyCanyon:
                    postCol = new Color(0.95f, 0.56f, 0.72f);
                    trimCol = new Color(0.98f, 0.92f, 0.94f);
                    headCol = new Color(0.98f, 0.72f, 0.82f);
                    accentCol = new Color(0.44f, 0.88f, 0.80f);
                    break;
                case TrackTheme.Glacier:
                    postCol = new Color(0.50f, 0.42f, 0.34f);
                    trimCol = new Color(0.88f, 0.94f, 0.98f);
                    headCol = new Color(0.56f, 0.80f, 0.95f);
                    accentCol = new Color(0.92f, 0.96f, 1.00f);
                    break;
                case TrackTheme.Volcano:
                    postCol = new Color(0.24f, 0.22f, 0.26f);
                    trimCol = new Color(0.16f, 0.15f, 0.18f);
                    headCol = new Color(0.26f, 0.24f, 0.28f);
                    accentCol = new Color(0.74f, 0.28f, 0.14f);
                    break;
                case TrackTheme.Dunes:
                case TrackTheme.Mesa:
                case TrackTheme.Riverside:
                    postCol = new Color(0.68f, 0.46f, 0.28f);
                    trimCol = new Color(0.58f, 0.44f, 0.22f);
                    headCol = new Color(0.76f, 0.48f, 0.28f);
                    accentCol = new Color(0.86f, 0.70f, 0.44f);
                    break;
                case TrackTheme.Mine:
                    postCol = new Color(0.46f, 0.32f, 0.18f);
                    trimCol = new Color(0.26f, 0.28f, 0.34f);
                    headCol = new Color(0.36f, 0.35f, 0.44f);
                    accentCol = new Color(0.54f, 0.44f, 0.78f);
                    break;
                default:
                    postCol = new Color(0.58f, 0.40f, 0.22f);
                    trimCol = new Color(0.28f, 0.30f, 0.34f);
                    headCol = new Color(0.72f, 0.50f, 0.26f);
                    accentCol = new Color(0.88f, 0.32f, 0.22f);
                    break;
            }
        }

        // =====================================================================================
        //  5. SMASH — BREAKABLE BARRIER (Plank or Panel Fence) & DEBRIS SHARDS
        // =====================================================================================

        public static Mesh BarrierFence(TrackTheme theme, float width)
        {
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("Barrier_" + theme + "_" + wb, () => BuildBarrierFence(theme, w));
        }

        static Mesh BuildBarrierFence(TrackTheme theme, float width)
        {
            var vm = new VMesh();
            Color wood, accent;
            BarrierColors(theme, out wood, out accent);
            Color postCol = Palette.Darker(wood, 0.24f);

            // End posts planted down to ground (local y = -1.0f, top at +0.86f)
            float postX = width * 0.5f - 0.16f;
            vm.AddBevelBox(new Vector3(-postX, -0.07f, 0f), new Vector3(0.24f, 1.86f, 0.28f), 0.03f, postCol, null, 0.15f);
            vm.AddBevelBox(new Vector3( postX, -0.07f, 0f), new Vector3(0.24f, 1.86f, 0.28f), 0.03f, postCol, null, 0.15f);

            if (theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity)
            {
                // Industrial / Cyber panel fence
                Color panelCol = theme == TrackTheme.NeonCity ? new Color(0.20f, 0.22f, 0.30f) : new Color(0.42f, 0.46f, 0.52f);
                vm.AddBevelBox(new Vector3(0f, 0.05f, 0f), new Vector3(width - 0.36f, 1.38f, 0.16f), 0.03f, panelCol, null, 0.14f);

                // Upper and lower steel rail bars
                vm.AddBox(new Vector3(0f,  0.66f, 0f), new Vector3(width, 0.16f, 0.32f), postCol, 0.14f);
                vm.AddBox(new Vector3(0f, -0.56f, 0f), new Vector3(width, 0.16f, 0.32f), postCol, 0.14f);

                // Alternating warning stripe blocks across the centre band
                int segs = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
                float segW = (width - 0.42f) / segs;
                Color stripeB = theme == TrackTheme.NeonCity ? new Color(0.14f, 0.16f, 0.24f) : new Color(0.15f, 0.16f, 0.18f);
                for (int s = 0; s < segs; s++)
                {
                    float cx = -(width - 0.42f) * 0.5f + segW * (s + 0.5f);
                    vm.AddBox(new Vector3(cx, 0.28f, 0f), new Vector3(segW - 0.01f, 0.32f, 0.24f),
                        (s & 1) == 0 ? accent : stripeB, 0.10f);
                }
            }
            else
            {
                // Crafted plank fence: 3 spaced horizontal planks + vertical battens + warning accent stripe on top plank
                float[] plankYs = { -0.48f, 0.04f, 0.56f };
                for (int p = 0; p < 3; p++)
                {
                    Color pc = p == 1 ? Palette.Darker(wood, 0.08f) : wood;
                    vm.AddBevelBox(new Vector3(0f, plankYs[p], 0.07f), new Vector3(width - 0.06f, 0.36f, 0.14f), 0.02f, pc, null, 0.14f);
                    vm.AddBevelBox(new Vector3(0f, plankYs[p], -0.07f), new Vector3(width - 0.06f, 0.36f, 0.14f), 0.02f, pc, null, 0.14f);
                }

                // Bold alternating warning blocks on the upper plank (shapes only, crisp visibility)
                int blocks = Mathf.Max(4, Mathf.RoundToInt(width * 1.6f));
                float bw = (width - 0.30f) / blocks;
                Color stripeLight = new Color(0.95f, 0.94f, 0.90f);
                for (int b = 0; b < blocks; b++)
                {
                    float cx = -(width - 0.30f) * 0.5f + bw * (b + 0.5f);
                    Color bc = (b & 1) == 0 ? accent : stripeLight;
                    vm.AddBox(new Vector3(cx, 0.56f, 0f), new Vector3(bw - 0.02f, 0.28f, 0.30f), bc, 0.10f);
                }

                // Mid reinforcement vertical battens
                if (width > 3.2f)
                {
                    vm.AddBox(new Vector3(-width * 0.16f, 0.04f, 0f), new Vector3(0.16f, 1.44f, 0.24f), postCol, 0.14f);
                    vm.AddBox(new Vector3( width * 0.16f, 0.04f, 0f), new Vector3(0.16f, 1.44f, 0.24f), postCol, 0.14f);
                }
            }

            return vm.ToMesh();
        }

        public static Mesh BarrierGlow(TrackTheme theme, float width)
        {
            if (theme != TrackTheme.NeonCity) return null;
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("BarrierGlow_" + wb, () =>
            {
                var vm = new VMesh();
                Color pink = new Color(1.0f, 0.22f, 0.72f);
                vm.AddBox(new Vector3(0f,  0.68f, 0f), new Vector3(w - 0.18f, 0.08f, 0.34f), pink, 0.02f);
                vm.AddBox(new Vector3(0f, -0.56f, 0f), new Vector3(w - 0.18f, 0.08f, 0.34f), pink, 0.02f);
                return vm.ToMesh();
            });
        }

        public static void BarrierColors(TrackTheme theme, out Color primary, out Color accent)
        {
            switch (theme)
            {
                case TrackTheme.RobotFactory:
                    primary = new Color(0.46f, 0.50f, 0.56f);
                    accent = new Color(0.96f, 0.76f, 0.14f);
                    break;
                case TrackTheme.NeonCity:
                    primary = new Color(0.24f, 0.26f, 0.36f);
                    accent = new Color(0.18f, 0.92f, 1.00f);
                    break;
                case TrackTheme.CandyCanyon:
                    primary = new Color(0.92f, 0.74f, 0.52f);
                    accent = new Color(0.96f, 0.38f, 0.62f);
                    break;
                case TrackTheme.Glacier:
                    primary = new Color(0.68f, 0.84f, 0.94f);
                    accent = new Color(0.90f, 0.30f, 0.24f);
                    break;
                case TrackTheme.Volcano:
                    primary = new Color(0.36f, 0.26f, 0.22f);
                    accent = new Color(0.96f, 0.42f, 0.14f);
                    break;
                case TrackTheme.Swamp:
                    primary = new Color(0.56f, 0.48f, 0.30f);
                    accent = new Color(0.84f, 0.36f, 0.20f);
                    break;
                case TrackTheme.Dunes:
                case TrackTheme.Mesa:
                    primary = new Color(0.78f, 0.58f, 0.36f);
                    accent = new Color(0.86f, 0.32f, 0.20f);
                    break;
                case TrackTheme.Mine:
                    primary = new Color(0.52f, 0.36f, 0.20f);
                    accent = new Color(0.94f, 0.72f, 0.20f);
                    break;
                default:
                    primary = new Color(0.84f, 0.62f, 0.34f);
                    accent = new Color(0.90f, 0.26f, 0.22f);
                    break;
            }
        }

        /// <summary>Crafted tumbling wooden plank / panel debris shard for BreakableBarrier.</summary>
        public static Mesh DebrisPlank(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("DebrisPlank_" + v, () =>
            {
                var vm = new VMesh();
                float len = v == 0 ? 1.05f : (v == 1 ? 0.82f : 0.64f);
                float h = v == 2 ? 0.28f : 0.32f;
                float d = 0.12f;
                // Slightly tapered splintered plank shape
                vm.AddBevelBox(Vector3.zero, new Vector3(len, h, d), 0.02f, Color.white, null, 0.12f);
                return vm.ToMesh();
            });
        }

        /// <summary>Tapered wooden splinter shard kicked up on FallingCrate impact.</summary>
        public static Mesh DebrisSplinter(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("DebrisSplinter_" + v, () =>
            {
                var vm = new VMesh();
                float len = v == 0 ? 0.58f : 0.42f;
                vm.AddBevelBox(Vector3.zero, new Vector3(len, 0.09f, 0.07f), 0.015f, Color.white, null, 0.12f);
                return vm.ToMesh();
            });
        }

        // =====================================================================================
        //  6. CONES (Traffic cone with weighted base, stripes, hollow top & soft shadow quad)
        // =====================================================================================

        public static Mesh TrafficCone(TrackTheme theme)
        {
            return GetOrCreate("Cone_" + theme, () =>
            {
                var vm = new VMesh();
                Color baseCol = new Color(0.16f, 0.16f, 0.20f);
                Color bodyCol;
                Color stripeCol = new Color(0.94f, 0.95f, 0.96f);

                if (theme == TrackTheme.CandyCanyon)
                    bodyCol = new Color(1.00f, 0.42f, 0.56f);
                else if (theme == TrackTheme.RobotFactory)
                    bodyCol = new Color(0.98f, 0.58f, 0.10f);
                else if (theme == TrackTheme.NeonCity)
                {
                    bodyCol = new Color(1.00f, 0.34f, 0.24f);
                    stripeCol = new Color(0.72f, 0.98f, 1.00f);
                }
                else
                    bodyCol = new Color(0.98f, 0.42f, 0.10f);

                // Heavy chamfered square weighted rubber base sitting at local y = -0.55..-0.43
                vm.AddBevelBox(new Vector3(0f, -0.49f, 0f), new Vector3(0.84f, 0.12f, 0.84f), 0.04f, baseCol, null, 0.16f);

                // Tapered hollow-top traffic cone with 2 crisp reflective collar stripes
                Vector2[] prof =
                {
                    new Vector2(0.32f, -0.44f),
                    new Vector2(0.30f, -0.40f),
                    new Vector2(0.245f, -0.11f),
                    new Vector2(0.247f, -0.10f), // lower stripe bottom
                    new Vector2(0.214f,  0.05f), // lower stripe top
                    new Vector2(0.212f,  0.06f),
                    new Vector2(0.178f,  0.20f),
                    new Vector2(0.180f,  0.21f), // upper stripe bottom
                    new Vector2(0.148f,  0.35f), // upper stripe top
                    new Vector2(0.146f,  0.36f),
                    new Vector2(0.095f,  0.58f),
                    new Vector2(0.085f,  0.61f), // rounded lip outer
                    new Vector2(0.060f,  0.61f), // rounded lip inner
                    new Vector2(0.052f,  0.54f), // recessed bore
                    new Vector2(0.000f,  0.54f)
                };
                Color darkTop = Palette.Darker(bodyCol, 0.55f);
                Color[] cols =
                {
                    baseCol, bodyCol, bodyCol, stripeCol, stripeCol, bodyCol,
                    bodyCol, stripeCol, stripeCol, bodyCol, bodyCol,
                    Palette.Lighter(bodyCol, 0.12f), darkTop, darkTop, darkTop
                };
                vm.AddLatheY(Vector3.zero, prof, cols, 14, true, false);
                return vm.ToMesh();
            });
        }

        public static Mesh ConeShadowQuad()
        {
            return GetOrCreate("ConeShadowQuad", () =>
            {
                var mesh = new Mesh();
                const float h = 0.62f;
                mesh.vertices = new[]
                {
                    new Vector3(-h, 0f, -h),
                    new Vector3(-h, 0f,  h),
                    new Vector3( h, 0f,  h),
                    new Vector3( h, 0f, -h)
                };
                mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                mesh.uv = new[]
                {
                    new Vector2(0f, 0f), new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(1f, 0f)
                };
                var col = new Color32(10, 12, 18, 128);
                mesh.colors32 = new[] { col, col, col, col };
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                mesh.RecalculateBounds();
                return mesh;
            });
        }

        // =====================================================================================
        //  7. FALL (FALLING CRATE — 2.8 x 2.8 x 2.8 wooden planks + metallic corner trim)
        // =====================================================================================

        public static Mesh CrateWood(TrackTheme theme)
        {
            return GetOrCreate("CrateWood_" + theme, () =>
            {
                var vm = new VMesh();
                Color woodBase = CrateWoodColor(theme);
                Color woodFrame = Palette.Darker(woodBase, 0.18f);
                Color woodSeam = Palette.Darker(woodBase, 0.42f);

                // Recessed inner core with subtle plank shading
                vm.AddBox(Vector3.zero, new Vector3(2.44f, 2.44f, 2.44f), woodSeam, 0.14f);

                // 5 wooden plank slats per face (all 6 faces) for genuine planked crate detail
                const int planks = 5;
                float span = 2.24f;
                float pw = span / planks;
                for (int p = 0; p < planks; p++)
                {
                    float off = -span * 0.5f + pw * (p + 0.5f);
                    Color pc = (p & 1) == 0 ? woodBase : Palette.Darker(woodBase, 0.08f);
                    // Front (+Z) & Back (-Z) horizontal planks
                    vm.AddBox(new Vector3(0f, off,  1.26f), new Vector3(2.26f, pw - 0.04f, 0.08f), pc, 0.10f);
                    vm.AddBox(new Vector3(0f, off, -1.26f), new Vector3(2.26f, pw - 0.04f, 0.08f), pc, 0.10f);
                    // Left (-X) & Right (+X) horizontal planks
                    vm.AddBox(new Vector3( 1.26f, off, 0f), new Vector3(0.08f, pw - 0.04f, 2.26f), pc, 0.10f);
                    vm.AddBox(new Vector3(-1.26f, off, 0f), new Vector3(0.08f, pw - 0.04f, 2.26f), pc, 0.10f);
                    // Top (+Y) & Bottom (-Y) planks
                    vm.AddBox(new Vector3(off,  1.26f, 0f), new Vector3(pw - 0.04f, 0.08f, 2.26f), pc, 0.08f);
                    vm.AddBox(new Vector3(off, -1.26f, 0f), new Vector3(pw - 0.04f, 0.08f, 2.26f), pc, 0.08f);
                }

                // Proud perimeter timber frame beams along all 12 cube edges (extends to 2.74)
                const float r = 0.24f;
                const float e = 1.37f - r * 0.5f;
                for (int a = -1; a <= 1; a += 2)
                {
                    for (int b = -1; b <= 1; b += 2)
                    {
                        vm.AddBox(new Vector3(0f, a * e, b * e), new Vector3(2.74f, r, r), woodFrame, 0.14f);
                        vm.AddBox(new Vector3(a * e, 0f, b * e), new Vector3(r, 2.74f, r), woodFrame, 0.14f);
                        vm.AddBox(new Vector3(a * e, b * e, 0f), new Vector3(r, r, 2.74f), woodFrame, 0.14f);
                    }
                }

                // Diagonal cross-brace timber plank on the 4 vertical faces + top face
                Quaternion diagZ = Quaternion.Euler(0f, 0f, 45f);
                Quaternion diagX = Quaternion.Euler(45f, 0f, 0f);
                Quaternion diagY = Quaternion.Euler(0f, 45f, 0f);
                vm.AddBox(new Vector3(0f, 0f,  1.32f), new Vector3(2.96f, 0.24f, 0.10f), diagZ, woodFrame, 0.12f);
                vm.AddBox(new Vector3(0f, 0f, -1.32f), new Vector3(2.96f, 0.24f, 0.10f), diagZ, woodFrame, 0.12f);
                vm.AddBox(new Vector3( 1.32f, 0f, 0f), new Vector3(0.10f, 0.24f, 2.96f), diagX, woodFrame, 0.12f);
                vm.AddBox(new Vector3(-1.32f, 0f, 0f), new Vector3(0.10f, 0.24f, 2.96f), diagX, woodFrame, 0.12f);
                vm.AddBox(new Vector3(0f,  1.32f, 0f), new Vector3(2.96f, 0.10f, 0.24f), diagY, woodFrame, 0.10f);

                return vm.ToMesh();
            });
        }

        public static Mesh CrateMetalTrim()
        {
            return GetOrCreate("CrateMetalTrim", () =>
            {
                var vm = new VMesh();
                Color metal = Color.white;
                // Heavy riveted metal corner L-brackets capping all 8 corners (extends cleanly to 2.82)
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            // Corner cube cap
                            vm.AddBox(new Vector3(sx * 1.24f, sy * 1.24f, sz * 1.24f), new Vector3(0.36f, 0.36f, 0.36f), metal, 0.08f);
                            // 3 bracket arms wrapping along X, Y and Z edges
                            vm.AddBox(new Vector3(sx * 1.06f, sy * 1.27f, sz * 1.27f), new Vector3(0.56f, 0.28f, 0.28f), metal, 0.08f);
                            vm.AddBox(new Vector3(sx * 1.27f, sy * 1.06f, sz * 1.27f), new Vector3(0.28f, 0.56f, 0.28f), metal, 0.08f);
                            vm.AddBox(new Vector3(sx * 1.27f, sy * 1.27f, sz * 1.06f), new Vector3(0.28f, 0.28f, 0.56f), metal, 0.08f);
                        }
                    }
                }
                return vm.ToMesh();
            });
        }

        public static Color CrateWoodColor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.Volcano:      return new Color(0.52f, 0.36f, 0.24f);
                case TrackTheme.Glacier:      return new Color(0.76f, 0.66f, 0.52f);
                case TrackTheme.Swamp:        return new Color(0.58f, 0.48f, 0.28f);
                case TrackTheme.CandyCanyon:  return new Color(0.88f, 0.68f, 0.44f);
                case TrackTheme.Mine:         return new Color(0.60f, 0.42f, 0.24f);
                case TrackTheme.NeonCity:     return new Color(0.52f, 0.46f, 0.44f);
                default:                      return new Color(0.78f, 0.57f, 0.31f);
            }
        }

        // =====================================================================================
        //  8. JUMP & BOOST RAMPS (side rails, launch lip, shape-only arrow chevrons)
        // =====================================================================================

        public static Mesh JumpRampDeck(TrackTheme theme, float rampWidth)
        {
            int wb = Mathf.Max(8, Mathf.RoundToInt(rampWidth * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("JumpRampDeck_" + theme + "_" + wb, () =>
            {
                var vm = new VMesh();
                Color deckCol, railA, railB, lipCol, underCol;
                RampPalette(theme, out deckCol, out railA, out railB, out lipCol, out underCol);

                float hw = w * 0.5f;
                const float len = 7.0f;
                const float hz = len * 0.5f;

                // Main sloped structural ramp slab (top aligns exactly at local y = +0.60, matching BoxCollider)
                vm.AddBox(new Vector3(0f, -0.04f, 0f), new Vector3(w - 0.16f, 1.12f, len - 0.06f), underCol, 0.18f);
                // Top drivable textured deck plate flush at y = +0.52..+0.60
                vm.AddBox(new Vector3(0f, 0.56f, 0f), new Vector3(w - 0.44f, 0.08f, len - 0.24f), deckCol, 0.10f);

                // Subtle lateral grip ribs across the deck (gives craft detail without affecting physics)
                for (int i = 0; i < 6; i++)
                {
                    float z = Mathf.Lerp(-2.9f, 2.5f, i / 5f);
                    vm.AddBox(new Vector3(0f, 0.602f, z), new Vector3(w - 0.62f, 0.015f, 0.14f),
                        Palette.Darker(deckCol, 0.14f), 0.06f);
                }

                // Raised side guard rails (left & right) with alternating high-contrast stripe blocks
                const float railW = 0.28f;
                const int railSegs = 6;
                float segLen = len / railSegs;
                for (int s = 0; s < railSegs; s++)
                {
                    float zc = -hz + segLen * (s + 0.5f);
                    // Taper rail height cleanly at the rear entry so cars roll smoothly onto the ramp
                    float railH = s == 0 ? 0.14f : 0.26f;
                    Color rc = (s & 1) == 0 ? railA : railB;
                    vm.AddBevelBox(new Vector3(-hw + railW * 0.5f, 0.56f + railH * 0.5f, zc),
                        new Vector3(railW, railH, segLen - 0.03f), 0.03f, rc, null, 0.12f);
                    vm.AddBevelBox(new Vector3( hw - railW * 0.5f, 0.56f + railH * 0.5f, zc),
                        new Vector3(railW, railH, segLen - 0.03f), 0.03f, rc, null, 0.12f);
                }

                // Reinforced chamfered takeoff launch lip along the far edge (+Z)
                vm.AddBevelBox(new Vector3(0f, 0.58f, hz - 0.16f), new Vector3(w + 0.06f, 0.14f, 0.36f), 0.04f, lipCol, null, 0.10f);
                // Subtle tapered approach apron lip along rear edge (-Z)
                vm.AddBevelBox(new Vector3(0f, 0.56f, -hz + 0.14f), new Vector3(w - 0.10f, 0.08f, 0.28f), 0.02f, railB, null, 0.10f);

                return vm.ToMesh();
            });
        }

        public static Mesh JumpRampChevrons(float rampWidth)
        {
            int wb = Mathf.Max(8, Mathf.RoundToInt(rampWidth * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("JumpRampChevrons_" + wb, () =>
            {
                var vm = new VMesh();
                float chevW = Mathf.Clamp(w * 0.62f, 2.4f, 5.2f);
                // 3 crisp forward-pointing V-shaped arrow chevrons (shapes only)
                vm.AddChevron(new Vector3(0f, 0.606f, -1.65f), chevW, 1.35f, 0.44f, 0.035f, Color.white);
                vm.AddChevron(new Vector3(0f, 0.606f,  0.10f), chevW, 1.35f, 0.44f, 0.035f, Color.white);
                vm.AddChevron(new Vector3(0f, 0.606f,  1.85f), chevW, 1.35f, 0.44f, 0.035f, Color.white);
                return vm.ToMesh();
            });
        }

        static void RampPalette(TrackTheme theme, out Color deck, out Color railA, out Color railB, out Color lip, out Color under)
        {
            switch (theme)
            {
                case TrackTheme.Dunes:
                case TrackTheme.Mesa:
                case TrackTheme.Riverside:
                    deck = new Color(0.68f, 0.48f, 0.30f);
                    railA = new Color(0.92f, 0.34f, 0.20f);
                    railB = new Color(0.94f, 0.88f, 0.72f);
                    lip = new Color(0.98f, 0.76f, 0.18f);
                    under = new Color(0.46f, 0.30f, 0.18f);
                    break;
                case TrackTheme.Glacier:
                    deck = new Color(0.52f, 0.72f, 0.86f);
                    railA = new Color(0.92f, 0.28f, 0.24f);
                    railB = new Color(0.94f, 0.97f, 1.00f);
                    lip = new Color(0.98f, 0.80f, 0.20f);
                    under = new Color(0.32f, 0.46f, 0.62f);
                    break;
                case TrackTheme.CandyCanyon:
                    deck = new Color(0.94f, 0.74f, 0.56f);
                    railA = new Color(0.96f, 0.34f, 0.58f);
                    railB = new Color(0.98f, 0.94f, 0.94f);
                    lip = new Color(0.36f, 0.88f, 0.80f);
                    under = new Color(0.66f, 0.46f, 0.34f);
                    break;
                case TrackTheme.RobotFactory:
                    deck = new Color(0.36f, 0.40f, 0.46f);
                    railA = new Color(0.96f, 0.74f, 0.12f);
                    railB = new Color(0.18f, 0.20f, 0.24f);
                    lip = new Color(0.98f, 0.54f, 0.14f);
                    under = new Color(0.24f, 0.26f, 0.32f);
                    break;
                case TrackTheme.NeonCity:
                    deck = new Color(0.20f, 0.22f, 0.30f);
                    railA = new Color(0.18f, 0.90f, 0.98f);
                    railB = new Color(0.14f, 0.16f, 0.24f);
                    lip = new Color(0.98f, 0.26f, 0.74f);
                    under = new Color(0.14f, 0.15f, 0.22f);
                    break;
                case TrackTheme.Volcano:
                    deck = new Color(0.30f, 0.28f, 0.32f);
                    railA = new Color(0.96f, 0.44f, 0.12f);
                    railB = new Color(0.20f, 0.18f, 0.22f);
                    lip = new Color(1.00f, 0.72f, 0.18f);
                    under = new Color(0.18f, 0.16f, 0.20f);
                    break;
                default:
                    deck = new Color(0.62f, 0.48f, 0.32f);
                    railA = new Color(0.92f, 0.26f, 0.24f);
                    railB = new Color(0.95f, 0.95f, 0.94f);
                    lip = new Color(0.98f, 0.80f, 0.18f);
                    under = new Color(0.42f, 0.32f, 0.20f);
                    break;
            }
        }

        public static Mesh BoostRampFrame(TrackTheme theme)
        {
            return GetOrCreate("BoostFrame_" + theme, () =>
            {
                var vm = new VMesh();
                Color bed = new Color(0.12f, 0.18f, 0.28f);
                Color housing = theme == TrackTheme.CandyCanyon
                    ? new Color(0.92f, 0.46f, 0.68f)
                    : (theme == TrackTheme.NeonCity ? new Color(0.16f, 0.18f, 0.28f) : new Color(0.24f, 0.28f, 0.36f));
                Color lipCol = new Color(0.24f, 0.74f, 0.96f);

                // Low bevelled deck bed (7.0 x 0.12 x 5.0)
                vm.AddBevelBox(new Vector3(0f, 0.00f, 0f), new Vector3(6.8f, 0.12f, 4.9f), 0.04f, bed, null, 0.12f);

                // Raised chamfered side guide rails (left & right)
                vm.AddBevelBox(new Vector3(-3.32f, 0.11f, 0f), new Vector3(0.44f, 0.24f, 5.05f), 0.05f, housing, null, 0.14f);
                vm.AddBevelBox(new Vector3( 3.32f, 0.11f, 0f), new Vector3(0.44f, 0.24f, 5.05f), 0.05f, housing, null, 0.14f);

                // Bevelled entry & launch lips
                vm.AddBevelBox(new Vector3(0f, 0.04f, -2.44f), new Vector3(6.3f, 0.10f, 0.26f), 0.03f, housing, null, 0.12f);
                vm.AddBevelBox(new Vector3(0f, 0.07f,  2.44f), new Vector3(6.6f, 0.14f, 0.30f), 0.04f, lipCol, null, 0.10f);

                return vm.ToMesh();
            });
        }

        public static Mesh BoostChevron()
        {
            return GetOrCreate("BoostChevron", () =>
            {
                var vm = new VMesh();
                vm.AddChevron(Vector3.zero, 4.7f, 1.32f, 0.46f, 0.05f, Color.white);
                return vm.ToMesh();
            });
        }

        public static Mesh BoostSideGlow()
        {
            return GetOrCreate("BoostSideGlow", () =>
            {
                var vm = new VMesh();
                vm.AddBox(new Vector3(-3.32f, 0.24f, 0f), new Vector3(0.14f, 0.05f, 4.70f), Color.white, 0.02f);
                vm.AddBox(new Vector3( 3.32f, 0.24f, 0f), new Vector3(0.14f, 0.05f, 4.70f), Color.white, 0.02f);
                vm.AddBox(new Vector3(0f, 0.15f, 2.44f), new Vector3(6.20f, 0.05f, 0.12f), Color.white, 0.02f);
                return vm.ToMesh();
            });
        }

        // =====================================================================================
        //  9. WATER & AIRBORNE HAZARDS (Buoy, FloatingLog, Whirlpool, BoostRing, Balloon, Fan)
        // =====================================================================================

        public static Mesh BuoyBody()
        {
            return GetOrCreate("BuoyBody", () =>
            {
                var vm = new VMesh();
                Color fender = new Color(0.18f, 0.20f, 0.24f);
                Color red = new Color(0.92f, 0.24f, 0.20f);
                Color white = new Color(0.94f, 0.95f, 0.96f);
                Color steel = new Color(0.46f, 0.50f, 0.56f);

                // Maritime channel buoy hull with dark waterline bumper and crisp red/white bands
                Vector2[] prof =
                {
                    new Vector2(0.00f, -0.58f),
                    new Vector2(0.44f, -0.50f),
                    new Vector2(0.64f, -0.26f),
                    new Vector2(0.68f, -0.18f), // dark fender bottom
                    new Vector2(0.68f, -0.02f), // dark fender top
                    new Vector2(0.62f,  0.00f),
                    new Vector2(0.60f,  0.04f), // white band bottom
                    new Vector2(0.56f,  0.24f), // white band top
                    new Vector2(0.54f,  0.26f),
                    new Vector2(0.42f,  0.42f), // red upper shoulder
                    new Vector2(0.24f,  0.48f), // steel collar
                    new Vector2(0.22f,  0.54f),
                    new Vector2(0.00f,  0.55f)
                };
                Color[] cols =
                {
                    red, red, red, fender, fender, red,
                    white, white, red, red, steel, steel, steel
                };
                vm.AddLatheY(Vector3.zero, prof, cols, 14, false, false);

                // 4 small lantern guard struts supporting the top beacon lamp
                for (int s = 0; s < 4; s++)
                {
                    float a = s * (Mathf.PI * 0.5f) + Mathf.PI * 0.25f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 0.17f, 0.62f, Mathf.Sin(a) * 0.17f);
                    vm.AddBox(p, new Vector3(0.05f, 0.24f, 0.05f), steel, 0.10f);
                }
                vm.AddCylinder(new Vector3(0f, 0.71f, 0f), 0.22f, 0.22f, 0.06f, 10, 1, steel);
                return vm.ToMesh();
            });
        }

        public static Mesh BuoyLamp()
        {
            return GetOrCreate("BuoyLamp", () => BuildSmoothSphere(0.18f, 1));
        }

        public static Mesh FloatingLog(float length)
        {
            int lb = Mathf.Max(4, Mathf.RoundToInt(length * 2f));
            float len = lb * 0.5f;
            return GetOrCreate("FloatingLog_" + lb, () =>
            {
                var vm = new VMesh();
                const int segs = 14;
                const int rings = 7;
                float halfL = len * 0.5f;

                Color barkMid = new Color(0.42f, 0.28f, 0.16f);
                Color barkDark = new Color(0.26f, 0.17f, 0.10f);
                Color moss = new Color(0.30f, 0.50f, 0.22f);
                Color woodCore = new Color(0.84f, 0.70f, 0.48f);
                Color woodRing = new Color(0.64f, 0.46f, 0.26f);

                // Precompute bark ring positions (along X axis, matching FloatingLog's BoxCollider)
                var ringPts = new Vector3[rings, segs];
                var ringCols = new Color[rings, segs];
                for (int r = 0; r < rings; r++)
                {
                    float u = r / (float)(rings - 1);
                    float x = Mathf.Lerp(-halfL, halfL, u);
                    float bendY = Mathf.Sin(u * Mathf.PI) * 0.05f;
                    float bendZ = Mathf.Sin(u * Mathf.PI * 2.0f) * 0.05f;

                    for (int s = 0; s < segs; s++)
                    {
                        float a = (s / (float)segs) * Mathf.PI * 2f;
                        // Longitudinal bark ridges + subtle organic taper
                        float ridge = Mathf.Sin(a * 7f + u * 2.1f) * 0.036f + Mathf.Cos(a * 11f - u * 1.7f) * 0.018f;
                        float rad = 0.52f + ridge;
                        float cy = Mathf.Cos(a);
                        float cz = Mathf.Sin(a);
                        ringPts[r, s] = new Vector3(x, bendY + cy * rad, bendZ + cz * rad);

                        Color col = ridge < -0.012f ? barkDark : barkMid;
                        // Subtle river moss along the upper back of the floating log
                        if (cy > 0.45f && Mathf.Sin(u * 9.5f + a * 2f) > 0.25f)
                            col = Color.Lerp(col, moss, 0.65f);
                        else if (cy < -0.25f)
                            col = Palette.Darker(col, 0.22f); // wet darkened underside
                        ringCols[r, s] = col;
                    }
                }

                for (int r = 0; r < rings - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int sn = (s + 1) % segs;
                        Vector3 p00 = ringPts[r, s];
                        Vector3 p01 = ringPts[r, sn];
                        Vector3 p10 = ringPts[r + 1, s];
                        Vector3 p11 = ringPts[r + 1, sn];
                        Vector3 outH = new Vector3(0f, p00.y + p01.y, p00.z + p01.z);
                        vm.AddFlatQuad(p00, p01, p11, p10, ringCols[r, s], ringCols[r, sn], ringCols[r + 1, sn], ringCols[r + 1, s], outH);
                    }
                }

                // Sawn end caps with concentric lighter heartwood & darker growth rings!
                AddLogGrowthRingCap(vm, -halfL, Vector3.left, segs, woodCore, woodRing, barkDark);
                AddLogGrowthRingCap(vm,  halfL, Vector3.right, segs, woodCore, woodRing, barkDark);

                // Two small sawn branch stubs for genuine timber silhouette
                vm.AddCylinder(new Vector3(-halfL * 0.35f, 0.44f, 0.22f), 0.14f, 0.11f, 0.28f, 8, 1, barkMid, woodCore);
                vm.AddCylinder(new Vector3( halfL * 0.30f, 0.40f, -0.24f), 0.13f, 0.10f, 0.24f, 8, 1, barkMid, woodCore);

                return vm.ToMesh();
            });
        }

        static void AddLogGrowthRingCap(VMesh vm, float x, Vector3 normal, int segs, Color light, Color dark, Color barkEdge)
        {
            float[] radii = { 0.0f, 0.14f, 0.24f, 0.34f, 0.43f, 0.51f };
            Color[] cols = { dark, light, dark, light, dark, barkEdge };
            Vector3 center = new Vector3(x, 0f, 0f);

            for (int r = 0; r < radii.Length - 1; r++)
            {
                float r0 = radii[r];
                float r1 = radii[r + 1];
                Color c0 = cols[r];
                Color c1 = cols[r + 1];
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(0f, Mathf.Cos(a0), Mathf.Sin(a0));
                    Vector3 d1 = new Vector3(0f, Mathf.Cos(a1), Mathf.Sin(a1));
                    if (r0 <= 1e-4f)
                        vm.AddFlatTri(center, center + d0 * r1, center + d1 * r1, c0, c1, c1, normal);
                    else
                        vm.AddFlatQuad(center + d0 * r0, center + d0 * r1, center + d1 * r1, center + d1 * r0, c0, c1, c1, c0, normal);
                }
            }
        }

        public static Mesh WhirlpoolSurface()
        {
            return GetOrCreate("WhirlpoolSurface", () =>
            {
                const int segs = 28;
                float[] radii = { 0.00f, 0.55f, 1.15f, 1.85f, 2.45f, 2.85f };
                float[] ys    = { -0.02f, 0.00f, 0.02f, 0.04f, 0.04f, 0.02f };
                Color[] cols  =
                {
                    new Color(0.04f, 0.10f, 0.24f, 0.96f),
                    new Color(0.08f, 0.20f, 0.42f, 0.94f),
                    new Color(0.12f, 0.34f, 0.58f, 0.90f),
                    new Color(0.18f, 0.48f, 0.72f, 0.82f),
                    new Color(0.28f, 0.62f, 0.82f, 0.52f),
                    new Color(0.36f, 0.70f, 0.88f, 0.00f)
                };

                var vm = new VMesh();
                int centerIdx = vm.AddVertex(new Vector3(0f, ys[0], 0f), Vector3.up, cols[0], new Vector2(0.5f, 0.5f));
                var starts = new int[radii.Length];
                starts[0] = centerIdx;
                for (int r = 1; r < radii.Length; r++)
                {
                    starts[r] = 1 + (r - 1) * segs;
                    for (int s = 0; s < segs; s++)
                    {
                        float a = (s / (float)segs) * Mathf.PI * 2f;
                        vm.AddVertex(new Vector3(Mathf.Cos(a) * radii[r], ys[r], Mathf.Sin(a) * radii[r]),
                            Vector3.up, cols[r], Vector2.zero);
                    }
                }

                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    vm.AddRawTri(centerIdx, starts[1] + sn, starts[1] + s);
                    for (int r = 1; r < radii.Length - 1; r++)
                    {
                        int r0 = starts[r];
                        int r1 = starts[r + 1];
                        vm.AddRawTri(r0 + s, r0 + sn, r1 + sn);
                        vm.AddRawTri(r0 + s, r1 + sn, r1 + s);
                    }
                }
                return vm.ToMesh();
            });
        }

        public static Mesh WhirlpoolFoam()
        {
            return GetOrCreate("WhirlpoolFoam", () =>
            {
                var vm = new VMesh();
                Color foamBright = new Color(0.92f, 0.98f, 1.00f, 0.88f);
                Color foamSoft = new Color(0.82f, 0.94f, 1.00f, 0.00f);

                // 4 graceful logarithmic spiral foam arms spinning inward into the vortex
                const int arms = 4;
                const int steps = 16;
                for (int arm = 0; arm < arms; arm++)
                {
                    float baseA = arm * (Mathf.PI * 2f / arms);
                    for (int k = 0; k < steps; k++)
                    {
                        float t0 = k / (float)steps;
                        float t1 = (k + 1) / (float)steps;
                        float r0 = Mathf.Lerp(0.32f, 2.55f, t0);
                        float r1 = Mathf.Lerp(0.32f, 2.55f, t1);
                        float a0 = baseA + t0 * 2.45f;
                        float a1 = baseA + t1 * 2.45f;

                        float env0 = Mathf.Sin(t0 * Mathf.PI);
                        float env1 = Mathf.Sin(t1 * Mathf.PI);
                        float w0 = Mathf.Lerp(0.08f, 0.28f, env0);
                        float w1 = Mathf.Lerp(0.08f, 0.28f, env1);

                        Color c0 = new Color(foamBright.r, foamBright.g, foamBright.b, foamBright.a * env0);
                        Color c1 = new Color(foamBright.r, foamBright.g, foamBright.b, foamBright.a * env1);

                        Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                        Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                        Vector3 p0 = d0 * r0;
                        Vector3 p1 = d1 * r1;

                        vm.AddFlatQuad(p0 - d0 * w0, p0, p1, p1 - d1 * w1, foamSoft, c0, c1, foamSoft, Vector3.up);
                        vm.AddFlatQuad(p0, p0 + d0 * w0, p1 + d1 * w1, p1, c0, foamSoft, foamSoft, c1, Vector3.up);
                    }
                }
                return vm.ToMesh();
            });
        }

        public static Mesh BoostRingGlow()
        {
            return GetOrCreate("BoostRingGlow", () =>
            {
                const int majorSegs = 28;
                const int minorSegs = 10;
                const float majorR = 2.50f;
                const float minorR = 0.23f;

                var verts = new Vector3[majorSegs * minorSegs];
                var norms = new Vector3[verts.Length];
                var uvs = new Vector2[verts.Length];
                var tris = new int[majorSegs * minorSegs * 6];

                for (int i = 0; i < majorSegs; i++)
                {
                    float u = (i / (float)majorSegs) * Mathf.PI * 2f;
                    Vector3 radDir = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                    Vector3 center = radDir * majorR;
                    for (int j = 0; j < minorSegs; j++)
                    {
                        float v = (j / (float)minorSegs) * Mathf.PI * 2f;
                        Vector3 outN = radDir * Mathf.Cos(v) + Vector3.forward * Mathf.Sin(v);
                        int idx = i * minorSegs + j;
                        verts[idx] = center + outN * minorR;
                        norms[idx] = outN;
                        uvs[idx] = new Vector2(i / (float)majorSegs, j / (float)minorSegs);
                    }
                }

                int t = 0;
                for (int i = 0; i < majorSegs; i++)
                {
                    int inext = (i + 1) % majorSegs;
                    for (int j = 0; j < minorSegs; j++)
                    {
                        int jnext = (j + 1) % minorSegs;
                        int a = i * minorSegs + j;
                        int b = inext * minorSegs + j;
                        int c = inext * minorSegs + jnext;
                        int d = i * minorSegs + jnext;
                        tris[t++] = a; tris[t++] = b; tris[t++] = c;
                        tris[t++] = a; tris[t++] = c; tris[t++] = d;
                    }
                }

                var mesh = new Mesh();
                mesh.vertices = verts;
                mesh.normals = norms;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateBounds();
                return mesh;
            });
        }

        public static Mesh BoostRingFrame()
        {
            return GetOrCreate("BoostRingFrame", () =>
            {
                var vm = new VMesh();
                Color housing = new Color(0.24f, 0.28f, 0.36f);
                Color accent = new Color(0.92f, 0.95f, 0.98f);
                // 4 sleek aerodynamic clamp brackets at cardinal points around the glowing ring
                for (int q = 0; q < 4; q++)
                {
                    float a = q * (Mathf.PI * 0.5f);
                    Vector3 pos = new Vector3(Mathf.Cos(a) * 2.52f, Mathf.Sin(a) * 2.52f, 0f);
                    Quaternion rot = Quaternion.Euler(0f, 0f, q * 90f);
                    vm.AddBox(pos, new Vector3(0.64f, 0.42f, 0.68f), rot, housing, 0.14f);
                    vm.AddBox(pos + new Vector3(Mathf.Cos(a) * 0.36f, Mathf.Sin(a) * 0.36f, 0f),
                        new Vector3(0.26f, 0.18f, 0.78f), rot, accent, 0.10f);
                }
                return vm.ToMesh();
            });
        }

        public static Mesh BalloonBody(bool pinkVariant)
        {
            return GetOrCreate(pinkVariant ? "Balloon_Pink" : "Balloon_Blue", () =>
            {
                var vm = new VMesh();
                Color colA = pinkVariant ? new Color(0.98f, 0.38f, 0.52f) : new Color(0.32f, 0.70f, 0.98f);
                Color colB = new Color(0.98f, 0.94f, 0.86f);
                Color trim = Palette.Darker(colA, 0.35f);
                Color basket = new Color(0.62f, 0.44f, 0.24f);

                // Teardrop hot-air / carnival balloon envelope with 12 alternating inflated gores
                const int gores = 12;
                Vector2[] prof =
                {
                    new Vector2(0.18f, -1.42f),
                    new Vector2(0.46f, -1.05f),
                    new Vector2(0.88f, -0.52f),
                    new Vector2(1.18f,  0.08f),
                    new Vector2(1.14f,  0.65f),
                    new Vector2(0.84f,  1.12f),
                    new Vector2(0.40f,  1.38f),
                    new Vector2(0.00f,  1.45f)
                };

                for (int r = 0; r < prof.Length - 1; r++)
                {
                    float r0 = prof[r].x, y0 = prof[r].y;
                    float r1 = prof[r + 1].x, y1 = prof[r + 1].y;
                    for (int s = 0; s < gores; s++)
                    {
                        float a0 = (s / (float)gores) * Mathf.PI * 2f;
                        float a1 = ((s + 1) / (float)gores) * Mathf.PI * 2f;
                        float midA = (a0 + a1) * 0.5f;
                        Color c = (s & 1) == 0 ? colA : colB;
                        if (r >= 5) c = Palette.Lighter(c, 0.12f);
                        else if (r <= 1) c = Palette.Darker(c, 0.16f);

                        Vector3 outH = new Vector3(Mathf.Cos(midA), (r >= 5 ? 0.6f : (r <= 1 ? -0.5f : 0f)), Mathf.Sin(midA));
                        Vector3 p00 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                        Vector3 p01 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                        Vector3 p10 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                        Vector3 p11 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);

                        if (r1 <= 1e-4f)
                            vm.AddFlatTri(p00, p10, p01, c, c, c, outH);
                        else
                            vm.AddFlatQuad(p00, p10, p11, p01, c, outH);
                    }
                }

                // Cinched neck collar & woven weight/gondola knot underneath
                vm.AddCylinder(new Vector3(0f, -1.46f, 0f), 0.24f, 0.24f, 0.16f, 10, 1, trim);
                vm.AddBevelBox(new Vector3(0f, -1.78f, 0f), new Vector3(0.42f, 0.34f, 0.42f), 0.05f, basket, null, 0.14f);
                return vm.ToMesh();
            });
        }

        public static Mesh FanHousing(TrackTheme theme)
        {
            return GetOrCreate("FanHousing_" + theme, () =>
            {
                var vm = new VMesh();
                Color shroud = theme == TrackTheme.NeonCity ? new Color(0.22f, 0.25f, 0.34f)
                             : (theme == TrackTheme.RobotFactory ? new Color(0.42f, 0.46f, 0.52f)
                             : new Color(0.46f, 0.48f, 0.54f));
                Color trim = new Color(0.24f, 0.26f, 0.30f);
                Color accent = theme == TrackTheme.NeonCity ? new Color(0.18f, 0.92f, 1.0f) : new Color(0.95f, 0.68f, 0.14f);

                // Open cylindrical turbine duct ring along local Z (rInner = 1.82, rOuter = 2.16, depth = 1.1)
                const int segs = 18;
                const float rIn = 1.82f;
                const float rOut = 2.16f;
                const float hz = 0.55f;

                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                    Vector3 outH = (d0 + d1) * 0.5f;

                    // Outer barrel
                    vm.AddFlatQuad(d0 * rOut - Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                                   d1 * rOut + Vector3.forward * hz, d1 * rOut - Vector3.forward * hz, shroud, outH);
                    // Inner tunnel wall
                    vm.AddFlatQuad(d0 * rIn + Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                                   d1 * rIn - Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, trim, -outH);
                    // Front & back lip rings
                    Color frontCol = (s & 1) == 0 ? accent : trim;
                    vm.AddFlatQuad(d0 * rIn + Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                                   d1 * rOut + Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, frontCol, Vector3.forward);
                    vm.AddFlatQuad(d0 * rOut - Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                                   d1 * rIn - Vector3.forward * hz, d1 * rOut - Vector3.forward * hz, trim, Vector3.back);
                }

                // Rear motor hub & 4 cross struts
                vm.AddCylinder(new Vector3(0f, 0f, -0.34f), 0.48f, 0.48f, 0.42f, 12, 2, trim);
                vm.AddBox(new Vector3(0f, 0f, -0.44f), new Vector3(3.7f, 0.18f, 0.14f), trim, 0.10f);
                vm.AddBox(new Vector3(0f, 0f, -0.44f), new Vector3(0.18f, 3.7f, 0.14f), trim, 0.10f);

                // Ground mounting legs anchored down to road level (y = -2.2)
                vm.AddBox(new Vector3(-1.15f, -1.90f, 0f), new Vector3(0.32f, 1.05f, 0.85f), trim, 0.14f);
                vm.AddBox(new Vector3( 1.15f, -1.90f, 0f), new Vector3(0.32f, 1.05f, 0.85f), trim, 0.14f);
                vm.AddBevelBox(new Vector3(0f, -2.18f, 0f), new Vector3(2.90f, 0.24f, 1.15f), 0.04f, trim, null, 0.14f);

                return vm.ToMesh();
            });
        }

        public static Mesh FanBlades()
        {
            return GetOrCreate("FanBlades", () =>
            {
                var vm = new VMesh();
                Color chrome = Color.white;
                // Sleek central spinner nosecone pointing +Z
                vm.AddCylinder(new Vector3(0f, 0f, 0.14f), 0.38f, 0.06f, 0.48f, 12, 2, chrome);

                // 4 pitched, tapered turbine propeller blades
                for (int b = 0; b < 4; b++)
                {
                    Quaternion zRot = Quaternion.Euler(0f, 0f, b * 90f);
                    Quaternion pitch = zRot * Quaternion.Euler(24f, 0f, 0f);
                    Vector3 center = zRot * new Vector3(1.04f, 0f, 0.04f);
                    vm.AddBox(center, new Vector3(1.42f, 0.56f, 0.08f), pitch, chrome, 0.08f);
                }
                return vm.ToMesh();
            });
        }
    }
}
