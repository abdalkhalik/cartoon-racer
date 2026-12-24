using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural real-look meshes and materials for road hazards, ramps, boost pads,
    /// coins, corner signs, road monster and dropped mines when <see cref="RealLook.Active"/>
    /// is true (Tigris Riverside / old Baghdad).
    /// All photo-textured meshes bake planar coordinates via <see cref="SceneryMeshBuilder.BakeSurfaces"/>
    /// and share <see cref="RealLook.Surface"/>; mirror-smooth standing water and stamped brass coins
    /// share a single cached <c>CR_Crafted</c> material with <c>_RealDetail = 1</c>.
    /// Never calls <see cref="UnityEngine.Random"/> so race audit sequences stay identical.
    /// </summary>
    public static class RealHazardMeshes
    {
        // Retro-reflective sign face alpha in SceneryReal ([0.952, 0.985], >= 0.95 => zero foliage sway).
        const float SignFaceAlpha = 246f / 255f;

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static Material _realCraftedMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Cache.Clear();
            _realCraftedMat = null;
        }

        public static void ClearCache()
        {
            foreach (var kv in Cache)
            {
                if (kv.Value != null)
                    Build.SafeDestroy(kv.Value);
            }
            Cache.Clear();
            if (_realCraftedMat != null)
            {
                Build.SafeDestroy(_realCraftedMat);
                _realCraftedMat = null;
            }
        }

        /// <summary>
        /// Shared <c>CR_Crafted</c> material with <c>_RealDetail = 1</c> so mirror-smooth standing
        /// water and stamped brass coins sample the real afternoon sky <c>_CRRealSky</c> and photo detail.
        /// Cloned from <see cref="MatFactory.Crafted(Color)"/> so device builds keep the template shader.
        /// </summary>
        public static Material RealCraftedMat()
        {
            if (_realCraftedMat != null) return _realCraftedMat;
            _realCraftedMat = new Material(MatFactory.Crafted(Color.white));
            _realCraftedMat.name = "CR_Crafted_RealHazard";
            _realCraftedMat.enableInstancing = true;
            if (_realCraftedMat.HasProperty("_RealDetail"))
                _realCraftedMat.SetFloat("_RealDetail", 1f);
            if (_realCraftedMat.HasProperty("_RimStrength"))
                _realCraftedMat.SetFloat("_RimStrength", 0f);
            return _realCraftedMat;
        }

        static Mesh GetOrCreate(string key, Func<Mesh> builder)
        {
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;
            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "RealHazard_" + key;
                Cache[key] = mesh;
            }
            return mesh;
        }

        static Mesh BuildRealMesh(string name, Action<SceneryMeshBuilder> populate)
        {
            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                var b = new SceneryMeshBuilder();
                populate(b);
                return b.ToMesh(name);
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        static float SmoothStep01(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(1e-5f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        // =====================================================================================
        //  LOW-LEVEL ORIENTED GEOMETRY HELPERS FOR SceneryMeshBuilder
        // =====================================================================================

        static void AddOrientedTri(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2,
                                   Color c0, Color c1, Color c2, Vector3 outwardHint)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, outwardHint) >= 0f)
                b.AddFlatTriangle(p0, p1, p2, c0, c1, c2);
            else
                b.AddFlatTriangle(p0, p2, p1, c0, c2, c1);
        }

        static void AddOrientedQuad(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                                    Color c0, Color c1, Color c2, Color c3, Vector3 outwardHint)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(p2 - p0, p3 - p0);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, outwardHint) >= 0f)
                b.AddFlatQuad(p0, p1, p2, p3, c0, c1, c2, c3);
            else
                b.AddFlatQuad(p0, p3, p2, p1, c0, c3, c2, c1);
        }

        static void AddBox(SceneryMeshBuilder b, Vector3 center, Vector3 size, Quaternion rot,
                           Color baseCol, float shadeContrast = 0.14f, Color? topOverride = null,
                           Color? botOverride = null)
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

            Color topCol = topOverride.HasValue ? topOverride.Value : Palette.Lighter(baseCol, shadeContrast * 0.55f);
            Color botCol = botOverride.HasValue ? botOverride.Value : Palette.Darker(baseCol, shadeContrast * 1.35f);
            Color sideA = baseCol;
            Color sideB = Palette.Darker(baseCol, shadeContrast * 0.45f);
            Color sideABot = botOverride.HasValue ? botOverride.Value : Palette.Darker(sideA, shadeContrast * 0.85f);
            Color sideBBot = botOverride.HasValue ? botOverride.Value : Palette.Darker(sideB, shadeContrast * 0.85f);

            AddOrientedQuad(b, c010, c011, c111, c110, topCol, topCol, topCol, topCol, rot * Vector3.up);
            AddOrientedQuad(b, c000, c100, c101, c001, botCol, botCol, botCol, botCol, rot * Vector3.down);
            AddOrientedQuad(b, c101, c111, c011, c001, sideABot, sideA, sideA, sideABot, rot * Vector3.forward);
            AddOrientedQuad(b, c000, c010, c110, c100, sideABot, sideA, sideA, sideABot, rot * Vector3.back);
            AddOrientedQuad(b, c100, c110, c111, c101, sideBBot, sideB, sideB, sideBBot, rot * Vector3.right);
            AddOrientedQuad(b, c001, c011, c010, c000, sideBBot, sideB, sideB, sideBBot, rot * Vector3.left);
        }

        static void AddBox(SceneryMeshBuilder b, Vector3 center, Vector3 size, Color baseCol,
                           float shadeContrast = 0.14f, Color? topOverride = null, Color? botOverride = null)
        {
            AddBox(b, center, size, Quaternion.identity, baseCol, shadeContrast, topOverride, botOverride);
        }

        static void AddBevelBox(SceneryMeshBuilder b, Vector3 center, Vector3 size, float bevel,
                                Color baseCol, float shadeContrast = 0.14f, Color? topOverride = null)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            float hz = size.z * 0.5f;
            float bv = Mathf.Clamp(bevel, 0.008f, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.44f);

            float ix = hx - bv;
            float iz = hz - bv;
            float topY = center.y + hy;
            float midTopY = center.y + hy - bv;
            float midBotY = center.y - hy + bv;
            float botY = center.y - hy;

            Vector3[] r0 = Ring4(center.x, botY, center.z, ix, iz);
            Vector3[] r1 = Ring4(center.x, midBotY, center.z, hx, hz);
            Vector3[] r2 = Ring4(center.x, midTopY, center.z, hx, hz);
            Vector3[] r3 = Ring4(center.x, topY, center.z, ix, iz);

            Color topCol = topOverride.HasValue ? topOverride.Value : Palette.Lighter(baseCol, shadeContrast * 0.6f);
            Color bevelTopCol = Color.Lerp(baseCol, topCol, 0.55f);
            Color botCol = Palette.Darker(baseCol, shadeContrast * 1.35f);
            Color bevelBotCol = Palette.Darker(baseCol, shadeContrast * 0.85f);

            AddOrientedQuad(b, r3[0], r3[1], r3[2], r3[3], topCol, topCol, topCol, topCol, Vector3.up);
            AddOrientedQuad(b, r0[0], r0[3], r0[2], r0[1], botCol, botCol, botCol, botCol, Vector3.down);

            for (int s = 0; s < 4; s++)
            {
                int sn = (s + 1) & 3;
                Vector3 midOut = ((r1[s] + r1[sn]) * 0.5f) - new Vector3(center.x, midBotY, center.z);
                Color sideCol = (s & 1) == 0 ? baseCol : Palette.Darker(baseCol, shadeContrast * 0.42f);

                AddOrientedQuad(b, r0[s], r1[s], r1[sn], r0[sn], bevelBotCol, sideCol, sideCol, bevelBotCol, midOut + Vector3.down * 0.5f);
                AddOrientedQuad(b, r1[s], r2[s], r2[sn], r1[sn], sideCol, sideCol, sideCol, sideCol, midOut);
                AddOrientedQuad(b, r2[s], r3[s], r3[sn], r2[sn], sideCol, bevelTopCol, bevelTopCol, sideCol, midOut + Vector3.up * 0.5f);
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

        static void AddBeam(SceneryMeshBuilder b, Vector3 start, Vector3 end, float width, float depth,
                            Color col, float shadeContrast = 0.14f)
        {
            Vector3 delta = end - start;
            float len = delta.magnitude;
            if (len < 1e-4f) return;
            Vector3 fwd = delta / len;
            Vector3 upHint = Mathf.Abs(fwd.y) < 0.92f ? Vector3.up : Vector3.right;
            Quaternion rot = Quaternion.LookRotation(fwd, upHint);
            AddBox(b, (start + end) * 0.5f, new Vector3(width, depth, len), rot, col, shadeContrast);
        }

        static void AddCylinder(SceneryMeshBuilder b, Vector3 center, float radiusA, float radiusB,
                                float length, int segs, int axis, Color col, Color? endCapCol = null)
        {
            float halfLen = length * 0.5f;
            Color capCol = endCapCol.HasValue ? endCapCol.Value : Palette.Lighter(col, 0.08f);

            Vector3 axDir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
            Vector3 uDir = axis == 0 ? Vector3.up : Vector3.right;
            Vector3 vDir = axis == 2 ? Vector3.up : Vector3.forward;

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
                    ? Palette.Lighter(col, topLight * 0.10f)
                    : Palette.Darker(col, -topLight * 0.18f);

                Vector3 pA0 = endA + rad0 * radiusA;
                Vector3 pA1 = endA + rad1 * radiusA;
                Vector3 pB0 = endB + rad0 * radiusB;
                Vector3 pB1 = endB + rad1 * radiusB;

                AddOrientedQuad(b, pA0, pB0, pB1, pA1, sideCol, sideCol, sideCol, sideCol, outHint);
                if (radiusA > 1e-4f)
                    AddOrientedTri(b, endA, pA1, pA0, capCol, capCol, capCol, -axDir);
                if (radiusB > 1e-4f)
                    AddOrientedTri(b, endB, pB0, pB1, capCol, capCol, capCol, axDir);
            }
        }

        static void AddLatheY(SceneryMeshBuilder b, Vector3 offset, Vector2[] profile, Color[] ringColors,
                              int segs, bool capBottom = true, bool capTop = true)
        {
            int rings = profile.Length;
            if (rings < 2 || segs < 3) return;

            for (int r = 0; r < rings - 1; r++)
            {
                float r0 = profile[r].x, y0 = profile[r].y;
                float r1 = profile[r + 1].x, y1 = profile[r + 1].y;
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
                        AddOrientedTri(b, p00, p10, p11, c0, c1, c1, outHint);
                    else if (r1 <= 1e-4f)
                        AddOrientedTri(b, p00, p10, p01, c0, c1, c0, outHint);
                    else
                        AddOrientedQuad(b, p00, p10, p11, p01, c0, c1, c1, c0, outHint);
                }
            }

            if (capBottom && profile[0].x > 1e-4f)
            {
                float rb = profile[0].x, yb = profile[0].y;
                Vector3 centerB = offset + new Vector3(0f, yb, 0f);
                Color cb = Palette.Darker(ringColors[0], 0.2f);
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    AddOrientedTri(b, centerB,
                        offset + new Vector3(Mathf.Cos(a0) * rb, yb, Mathf.Sin(a0) * rb),
                        offset + new Vector3(Mathf.Cos(a1) * rb, yb, Mathf.Sin(a1) * rb),
                        cb, cb, cb, Vector3.down);
                }
            }

            if (capTop && profile[rings - 1].x > 1e-4f)
            {
                float rt = profile[rings - 1].x, yt = profile[rings - 1].y;
                Vector3 centerT = offset + new Vector3(0f, yt, 0f);
                Color ct = Palette.Lighter(ringColors[Mathf.Min(rings - 1, ringColors.Length - 1)], 0.08f);
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    AddOrientedTri(b, centerT,
                        offset + new Vector3(Mathf.Cos(a1) * rt, yt, Mathf.Sin(a1) * rt),
                        offset + new Vector3(Mathf.Cos(a0) * rt, yt, Mathf.Sin(a0) * rt),
                        ct, ct, ct, Vector3.up);
                }
            }
        }

        static void AddUvEllipsoid(SceneryMeshBuilder b, Vector3 center, Vector3 radii, Quaternion rot,
                                   int lon, int lat, Color midCol, Color botCol, Color topCol)
        {
            int ringVerts = (lat - 1) * lon;
            int totalVerts = 2 + ringVerts;
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            int botIdx = 0;
            int topIdx = totalVerts - 1;
            verts[botIdx] = center + rot * new Vector3(0f, -radii.y, 0f);
            cols[botIdx] = botCol;
            verts[topIdx] = center + rot * new Vector3(0f, radii.y, 0f);
            cols[topIdx] = topCol;

            for (int r = 1; r < lat; r++)
            {
                float v = r / (float)lat;
                float phi = (v - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);
                int rowStart = 1 + (r - 1) * lon;
                Color ringC = v < 0.5f
                    ? Color.Lerp(botCol, midCol, v * 2f)
                    : Color.Lerp(midCol, topCol, (v - 0.5f) * 2f);

                for (int j = 0; j < lon; j++)
                {
                    float theta = (j / (float)lon) * Mathf.PI * 2f;
                    Vector3 lp = new Vector3(cp * Mathf.Cos(theta) * radii.x, sp * radii.y, cp * Mathf.Sin(theta) * radii.z);
                    verts[rowStart + j] = center + rot * lp;
                    cols[rowStart + j] = ringC;
                }
            }

            int triCount = lon * 2 + (lat - 2) * lon * 2;
            var tris = new int[triCount * 3];
            int t = 0;

            for (int j = 0; j < lon; j++)
            {
                int jn = (j + 1) % lon;
                tris[t++] = botIdx; tris[t++] = 1 + j; tris[t++] = 1 + jn;
            }
            for (int r = 0; r < lat - 2; r++)
            {
                int r0 = 1 + r * lon;
                int r1 = r0 + lon;
                for (int j = 0; j < lon; j++)
                {
                    int jn = (j + 1) % lon;
                    tris[t++] = r0 + j; tris[t++] = r1 + j; tris[t++] = r1 + jn;
                    tris[t++] = r0 + j; tris[t++] = r1 + jn; tris[t++] = r0 + jn;
                }
            }
            int lastRow = 1 + (lat - 2) * lon;
            for (int j = 0; j < lon; j++)
            {
                int jn = (j + 1) % lon;
                tris[t++] = topIdx; tris[t++] = lastRow + jn; tris[t++] = lastRow + j;
            }

            b.AddSmoothIndexed(verts, cols, tris);
        }

        // =====================================================================================
        //  1. SLIPPERY PUDDLE — DARK WET RIVER MUD RIM WITH TYRE PRINTS, BROWN-GREY STANDING
        //     WATER (SMOOTHNESS 0.95, ALBEDO 0.10/0.085/0.06), ROADSIDE STAKES & RED CLOTH
        // =====================================================================================

        static float PuddleLobe(float theta, int variant)
        {
            float p0 = variant * 1.73f + 0.35f;
            float p1 = variant * 2.81f + 1.15f;
            float p2 = variant * 4.19f + 0.25f;
            return 1.0f
                 + 0.14f * Mathf.Sin(theta * 2f + p0)
                 + 0.09f * Mathf.Cos(theta * 3f + p1)
                 + 0.055f * Mathf.Sin(theta * 5f + p2);
        }

        /// <summary>
        /// Irregular 0.4 m wide raised (1..2 cm) dark river-mud rim with parallel car tyre prints
        /// cut across entry/exit sides. Oriented with local +Z along road forward.
        /// Uses <see cref="RealLook.SandyGround"/> (Dirt photo), darkened — never blue, no white rim.
        /// </summary>
        public static Mesh PuddleMudRim(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("PuddleMudRim_" + v, () => BuildRealMesh("Real_PuddleMudRim_" + v, b =>
            {
                b.Surface = RealLook.SandyGround;
                b.SurfaceTint = 0.22f;
                b.SurfaceTurn = false;

                const int segs = 40;
                const float outerRx = 3.06f;
                const float outerRz = 2.40f;

                // 5 concentric rings (inward -> outward): basin bed, inner waterline, inner ridge, outer ridge, outer toe.
                // Width from inner waterline to outer toe is ~0.42 m; crest rises 1.3..2.0 cm above road.
                // Note: SlipperyPuddle root sits at center.y + 0.04 m (road stone top ~ center.y + 0.032 m).
                float[] insetM   = { 0.62f, 0.42f, 0.26f, 0.11f, 0.00f };
                float[] baseYs   = { -0.005f, 0.004f, 0.015f, 0.013f, -0.006f };

                Color mudDryOuter = new Color(0.24f, 0.185f, 0.130f);
                Color mudCrest    = new Color(0.20f, 0.152f, 0.105f);
                Color mudWetBank  = new Color(0.14f, 0.106f, 0.074f);
                Color mudRutDark  = new Color(0.11f, 0.084f, 0.058f);
                Color mudBasin    = new Color(0.10f, 0.080f, 0.056f);

                int rings = insetM.Length;
                var pts = new Vector3[rings, segs];
                var cols = new Color[rings, segs];
                var shades = new float[rings, segs];

                for (int r = 0; r < rings; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        float a = (s / (float)segs) * Mathf.PI * 2f;
                        float ca = Mathf.Cos(a);
                        float sa = Mathf.Sin(a);
                        float lobe = PuddleLobe(a, v);
                        float clodNoise = 0.035f * Mathf.Sin(a * 7f + v * 1.9f) + 0.020f * Mathf.Cos(a * 11f - v);

                        float radX = Mathf.Max(0.4f, outerRx * lobe - insetM[r] + (r == 4 ? clodNoise * 2.2f : clodNoise));
                        float radZ = Mathf.Max(0.4f, outerRz * lobe - insetM[r] + (r == 4 ? clodNoise * 2.2f : clodNoise));
                        float x = ca * radX;
                        float z = sa * radZ;

                        // Subtle organic mud bump height (+1..2 cm across crest rings).
                        float y = baseYs[r];
                        if (r == 2 || r == 3)
                            y += 0.0035f * Mathf.Sin(a * 6f + v * 2.1f) + 0.0020f * Mathf.Cos(a * 10f);

                        // Carve two parallel wheel tyre ruts (at x = -0.88 m and x = +0.88 m) crossing the mud rim.
                        float rutL = Mathf.Abs(x + 0.88f);
                        float rutR = Mathf.Abs(x - 0.88f);
                        float rutD = Mathf.Min(rutL, rutR);
                        float alongMask = SmoothStep01(0.32f, 0.65f, Mathf.Abs(sa)); // entry & exit rims along Z
                        float rutTrough = (1f - SmoothStep01(0.06f, 0.17f, rutD)) * alongMask;
                        float rutShoulder = (1f - SmoothStep01(0.16f, 0.30f, rutD)) * (1f - rutTrough) * alongMask;

                        if (r >= 1 && r <= 3)
                        {
                            y -= rutTrough * 0.011f;
                            y += rutShoulder * 0.0045f;
                        }

                        Color col = r == 0 ? mudBasin
                                  : (r == 1 ? mudWetBank
                                  : (r == 2 ? mudCrest
                                  : (r == 3 ? Color.Lerp(mudCrest, mudDryOuter, 0.55f) : mudDryOuter)));
                        // Subtle dark/light earth mottle around perimeter.
                        float mottle = 0.90f + 0.18f * SceneryNoise.Hash(v * 97 + r * 31, s, 17);
                        col = new Color(col.r * mottle, col.g * mottle, col.b * mottle, 1f);
                        if (rutTrough > 0.05f)
                            col = Color.Lerp(col, mudRutDark, rutTrough * 0.85f);

                        pts[r, s] = new Vector3(x, y, z);
                        cols[r, s] = col;
                        shades[r, s] = r <= 1 ? 0.36f : (rutTrough > 0.25f ? 0.42f : (r == 4 ? 0.16f : 0.26f));
                    }
                }

                for (int r = 0; r < rings - 1; r++)
                {
                    for (int s = 0; s < segs; s++)
                    {
                        int sn = (s + 1) % segs;
                        b.SurfaceShade = (shades[r, s] + shades[r + 1, s]) * 0.5f;
                        AddOrientedQuad(b, pts[r, s], pts[r, sn], pts[r + 1, sn], pts[r + 1, s],
                            cols[r, s], cols[r, sn], cols[r + 1, sn], cols[r + 1, s], Vector3.up);
                    }
                }

                // Scattered small dried-mud clods & splashes along the outer road rim for organic breakup.
                b.SurfaceShade = 0.24f;
                for (int k = 0; k < 10; k++)
                {
                    float a = (k / 10f) * Mathf.PI * 2f + v * 0.7f + SceneryNoise.Hash(v, k, 41) * 0.4f;
                    float lobe = PuddleLobe(a, v);
                    float dist = 1.01f + SceneryNoise.Hash(v, k, 53) * 0.06f;
                    Vector3 cp = new Vector3(Mathf.Cos(a) * outerRx * lobe * dist, 0.002f, Mathf.Sin(a) * outerRz * lobe * dist);
                    float sx = 0.18f + SceneryNoise.Hash(v, k, 61) * 0.22f;
                    float sz = 0.14f + SceneryNoise.Hash(v, k, 71) * 0.18f;
                    AddBox(b, cp, new Vector3(sx, 0.015f, sz), Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f),
                        mudDryOuter, 0.10f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        /// <summary>
        /// Standing brown-grey muddy water pool nestled inside <see cref="PuddleMudRim"/>.
        /// Built for <see cref="RealCraftedMat"/>: exact albedo (0.10, 0.085, 0.06) and smoothness 0.95
        /// so Schlick Fresnel mirrors the afternoon sky at grazing angles and reads dark mud steeply.
        /// </summary>
        public static Mesh PuddleWater(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("PuddleWater_" + v, () =>
            {
                const int segs = 40;
                const float outerRx = 3.06f;
                const float outerRz = 2.40f;
                const float waterInset = 0.34f; // tucks cleanly into the inner mud bank slope
                const float waterY = 0.007f;    // sits 6..10 mm below the 1.4..2.0 cm raised mud rim

                // Exact sRGB albedo (0.10, 0.085, 0.06) and linear smoothness 0.95 packed in Color32.
                Color32 waterCol = new Color32(
                    (byte)Mathf.RoundToInt(0.10f * 255f),
                    (byte)Mathf.RoundToInt(0.085f * 255f),
                    (byte)Mathf.RoundToInt(0.06f * 255f),
                    (byte)Mathf.RoundToInt(0.95f * 255f));
                // Slightly shallower edge still brown-grey, smoothness 0.95.
                Color32 edgeCol = new Color32(
                    (byte)Mathf.RoundToInt(0.11f * 255f),
                    (byte)Mathf.RoundToInt(0.092f * 255f),
                    (byte)Mathf.RoundToInt(0.064f * 255f),
                    (byte)Mathf.RoundToInt(0.95f * 255f));

                int vertCount = 1 + segs * 2;
                var verts = new Vector3[vertCount];
                var norms = new Vector3[vertCount];
                var cols = new Color32[vertCount];
                var extras = new Vector4[vertCount];
                var surfUvs = new Vector4[vertCount];
                var tris = new int[segs * 9];

                // TEXCOORD0 = (metallic=0, paintMask=0, vertAO=1, glow=0); TEXCOORD1 = zero (pure mirror water).
                Vector4 waterExtra = new Vector4(0f, 0f, 1f, 0f);

                verts[0] = new Vector3(0f, waterY + 0.0015f, 0f);
                norms[0] = Vector3.up;
                cols[0] = waterCol;
                extras[0] = waterExtra;
                surfUvs[0] = Vector4.zero;

                int innerStart = 1;
                int outerStart = 1 + segs;

                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float lobe = PuddleLobe(a, v);
                    float rx = Mathf.Max(0.4f, outerRx * lobe - waterInset);
                    float rz = Mathf.Max(0.4f, outerRz * lobe - waterInset);

                    // Very subtle calm surface ripple normal tilt so specular reflections look alive.
                    float ripX = 0.008f * Mathf.Sin(a * 4f + v * 1.4f);
                    float ripZ = 0.008f * Mathf.Cos(a * 3f - v * 1.1f);

                    verts[innerStart + s] = new Vector3(ca * rx * 0.62f, waterY + 0.001f, sa * rz * 0.62f);
                    norms[innerStart + s] = new Vector3(ripX, 1f, ripZ).normalized;
                    cols[innerStart + s] = waterCol;
                    extras[innerStart + s] = waterExtra;
                    surfUvs[innerStart + s] = Vector4.zero;

                    verts[outerStart + s] = new Vector3(ca * rx, waterY - 0.002f, sa * rz);
                    norms[outerStart + s] = new Vector3(ca * 0.08f + ripX, 1f, sa * 0.08f + ripZ).normalized;
                    cols[outerStart + s] = edgeCol;
                    extras[outerStart + s] = waterExtra;
                    surfUvs[outerStart + s] = Vector4.zero;
                }

                int t = 0;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    // Outward +Y winding (CCW around +Y: center -> sn -> s).
                    tris[t++] = 0; tris[t++] = innerStart + sn; tris[t++] = innerStart + s;

                    tris[t++] = innerStart + s; tris[t++] = innerStart + sn; tris[t++] = outerStart + sn;
                    tris[t++] = innerStart + s; tris[t++] = outerStart + sn; tris[t++] = outerStart + s;
                }

                var mesh = new Mesh { name = "Real_PuddleWater_" + v };
                mesh.vertices = verts;
                mesh.normals = norms;
                mesh.colors32 = cols;
                mesh.SetUVs(0, extras);
                mesh.SetUVs(1, surfUvs);
                mesh.triangles = tris;
                mesh.RecalculateBounds();
                return mesh;
            });
        }

        /// <summary>
        /// Two short rough-hewn wooden stakes with a faded brick-red cloth warning strip strung between
        /// them at the roadside edge (visual hazard marker readable from 40 m; no collider).
        /// </summary>
        public static Mesh PuddleMarkerStakes()
        {
            return GetOrCreate("PuddleMarkerStakes", () => BuildRealMesh("Real_PuddleMarkerStakes", b =>
            {
                Color woodMid = new Color(0.46f, 0.35f, 0.23f);
                Color woodBot = new Color(0.32f, 0.25f, 0.17f);
                Color woodTop = new Color(0.54f, 0.43f, 0.29f);

                // Two rough timber stakes spaced 1.38 m along local Z, rooted -0.14 m underground.
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.45f;
                b.SurfaceTurn = true;
                b.SurfaceShade = 0.28f;

                Vector3 stakeABot = new Vector3(-0.02f, -0.14f, -0.69f);
                Vector3 stakeATop = new Vector3( 0.02f,  0.86f, -0.66f);
                AddBeam(b, stakeABot, stakeATop, 0.072f, 0.072f, woodMid, 0.16f);
                // Slightly tapered weathered stake cap.
                b.SurfaceShade = 0.08f;
                AddBox(b, stakeATop + Vector3.up * 0.02f, new Vector3(0.056f, 0.045f, 0.056f), woodTop, 0.12f);

                b.SurfaceShade = 0.28f;
                Vector3 stakeBBot = new Vector3( 0.03f, -0.14f,  0.69f);
                Vector3 stakeBTop = new Vector3(-0.01f,  0.79f,  0.72f);
                AddBeam(b, stakeBBot, stakeBTop, 0.068f, 0.068f, woodBot, 0.16f);
                b.SurfaceShade = 0.08f;
                AddBox(b, stakeBTop + Vector3.up * 0.02f, new Vector3(0.052f, 0.045f, 0.052f), woodTop, 0.12f);

                // Faded brick-red cloth strip tied between the two stakes (double-sided sagging ribbon + hanging tails).
                b.Surface = RealLook.Linen;
                b.SurfaceTint = 0.0f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.08f;

                Color redMain = new Color(0.60f, 0.21f, 0.18f);
                Color redFold = new Color(0.44f, 0.15f, 0.13f);
                Color redSun  = new Color(0.67f, 0.27f, 0.23f);

                Vector3 pA = Vector3.Lerp(stakeABot, stakeATop, 0.80f);
                Vector3 pB = Vector3.Lerp(stakeBBot, stakeBTop, 0.78f);

                // Tied knot wraps around both stakes.
                AddBox(b, pA, new Vector3(0.105f, 0.095f, 0.105f), redFold, 0.12f);
                AddBox(b, pB, new Vector3(0.100f, 0.095f, 0.100f), redFold, 0.12f);

                const int segs = 7;
                const float stripHalfH = 0.062f;
                for (int s = 0; s < segs; s++)
                {
                    float u0 = s / (float)segs;
                    float u1 = (s + 1) / (float)segs;
                    float sag0 = Mathf.Sin(u0 * Mathf.PI) * 0.14f;
                    float sag1 = Mathf.Sin(u1 * Mathf.PI) * 0.14f;
                    float sway0 = Mathf.Sin(u0 * Mathf.PI * 2f) * 0.028f;
                    float sway1 = Mathf.Sin(u1 * Mathf.PI * 2f) * 0.028f;

                    Vector3 m0 = Vector3.Lerp(pA, pB, u0) + new Vector3(sway0, -sag0, 0f);
                    Vector3 m1 = Vector3.Lerp(pA, pB, u1) + new Vector3(sway1, -sag1, 0f);

                    Vector3 t0 = m0 + Vector3.up * stripHalfH;
                    Vector3 b0 = m0 - Vector3.up * stripHalfH;
                    Vector3 t1 = m1 + Vector3.up * stripHalfH;
                    Vector3 b1 = m1 - Vector3.up * stripHalfH;

                    Color cTop = (s & 1) == 0 ? redSun : redMain;
                    Color cBot = redFold;

                    // Double-sided cloth facing both road (-X) and verge (+X).
                    AddOrientedQuad(b, b0, t0, t1, b1, cBot, cTop, cTop, cBot, Vector3.left);
                    AddOrientedQuad(b, b1, t1, t0, b0, cBot, cTop, cTop, cBot, Vector3.right);
                }

                // Short frayed hanging cloth tail at each stake.
                AddClothTail(b, pA + new Vector3(-0.04f, -0.02f, -0.05f), 0.24f, 0.085f, -0.05f, redMain, redFold);
                AddClothTail(b, pB + new Vector3(-0.04f, -0.02f,  0.05f), 0.20f, 0.080f,  0.06f, redMain, redFold);

                b.SurfaceShade = 0f;
            }));
        }

        static void AddClothTail(SceneryMeshBuilder b, Vector3 top, float dropH, float width, float zDrift,
                                 Color topCol, Color botCol)
        {
            float hw = width * 0.5f;
            Vector3 tL = top + new Vector3(0f, 0f, -hw);
            Vector3 tR = top + new Vector3(0f, 0f,  hw);
            Vector3 bL = top + new Vector3(-0.04f, -dropH, -hw * 0.72f + zDrift);
            Vector3 bR = top + new Vector3(-0.04f, -dropH * 0.88f, hw * 0.72f + zDrift);
            AddOrientedQuad(b, bL, tL, tR, bR, botCol, topCol, topCol, botCol, Vector3.left);
            AddOrientedQuad(b, bR, tR, tL, bL, botCol, topCol, topCol, botCol, Vector3.right);
        }

        // =====================================================================================
        //  2. JUMP RAMP — HEAVY WEATHERED PLANKS ON OPEN TIMBER FRAME (POSTS, BEAMS, X-BRACES),
        //     NAIL HEADS, 40%-WORN HAND-PAINTED OFF-WHITE ARROWS, CHIPPED FADED BRICK-RED &
        //     LIME-WHITE SIDE RAILS (BUILT IN RAMP ROOT SPACE, EXACT MATCH TO SLAB COLLIDER)
        // =====================================================================================

        public static Mesh JumpRamp(float rampWidth)
        {
            int wb = Mathf.Max(8, Mathf.RoundToInt(rampWidth * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("JumpRamp_" + wb, () => BuildRealMesh("Real_JumpRamp_" + wb, b =>
            {
                float hw = w * 0.5f;
                const float len = 7.0f;
                const float hz = len * 0.5f;
                Quaternion qSlab = Quaternion.Euler(-16f, 0f, 0f);
                Vector3 slabOrigin = new Vector3(0f, 0.25f, 0f);

                Func<Vector3, Vector3> toGo = p => slabOrigin + qSlab * p;

                Color plankWorn   = new Color(0.64f, 0.54f, 0.39f);
                Color plankDark   = new Color(0.41f, 0.31f, 0.20f);
                Color beamTimber  = new Color(0.43f, 0.32f, 0.21f);
                Color beamDusty   = new Color(0.48f, 0.40f, 0.29f);
                Color ironNail    = new Color(0.24f, 0.22f, 0.20f);
                Color paintWhite  = new Color(0.83f, 0.79f, 0.70f);
                Color railRed     = new Color(0.55f, 0.24f, 0.21f);
                Color railWhite   = new Color(0.76f, 0.73f, 0.65f);
                Color chipWood    = new Color(0.46f, 0.35f, 0.23f);

                // ---- A. Heavy weathered crosswise deck planks (22 thick planks, top flush at y_slab = +0.60) ----
                const int plankCount = 22;
                float plankPitch = len / plankCount;
                float plankDepth = plankPitch - 0.018f;
                float deckW = w - 0.14f;

                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.46f;
                b.SurfaceTurn = false;

                for (int p = 0; p < plankCount; p++)
                {
                    float zc = -hz + plankPitch * (p + 0.5f);
                    float hTone = SceneryNoise.Hash(wb * 13, p, 7);
                    Color pc = Color.Lerp(plankDark, plankWorn, 0.28f + hTone * 0.62f);
                    // Slight dusty sand wash near the road approach entry.
                    float entryDust = 1f - SmoothStep01(-3.5f, -1.6f, zc);
                    pc = Color.Lerp(pc, beamDusty, entryDust * 0.42f);
                    b.SurfaceShade = entryDust * 0.28f;

                    float pwJitter = (SceneryNoise.Hash(wb, p, 19) - 0.5f) * 0.06f;
                    float thick = 0.105f;
                    Vector3 centerGo = toGo(new Vector3(0f, 0.60f - thick * 0.5f, zc));
                    AddBox(b, centerGo, new Vector3(deckW + pwJitter, thick, plankDepth), qSlab,
                        pc, 0.14f, Color.Lerp(pc, plankWorn, 0.22f), Palette.Darker(pc, 0.26f));
                }

                // Subtle worn chamfered wheel-track plank highlights (sun-bleached dry wood wear).
                b.SurfaceShade = 0.04f;
                float trackOff = Mathf.Clamp(w * 0.22f, 0.85f, 1.55f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 wtCenter = toGo(new Vector3(side * trackOff, 0.6015f, 0.05f));
                    AddBox(b, wtCenter, new Vector3(0.55f, 0.004f, len - 0.65f), qSlab,
                        new Color(0.63f, 0.54f, 0.40f), 0.04f);
                }

                // ---- B. Open visible timber support frame: 4 sloped stringers + vertical posts + cross-beams + X-bracing ----
                float outerStrX = hw - 0.28f;
                float innerStrX = hw * 0.34f;
                float[] strXs = { -outerStrX, -innerStrX, innerStrX, outerStrX };

                // Sloped main stringer beams directly under the planks (clearly visible from both sides & underneath).
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.42f;
                b.SurfaceTurn = true;
                b.SurfaceShade = 0.18f;
                for (int i = 0; i < strXs.Length; i++)
                {
                    Vector3 sStart = toGo(new Vector3(strXs[i], 0.38f, -2.85f));
                    Vector3 sEnd   = toGo(new Vector3(strXs[i], 0.38f,  3.42f));
                    AddBeam(b, sStart, sEnd, 0.17f, 0.24f, beamTimber, 0.16f);
                }

                // Vertical timber posts planted straight down to the road (y_go = -0.10 m) at 3 Z stations.
                float[] postZSlabs = { -0.65f, 1.30f, 3.22f };
                var postTops = new Vector3[postZSlabs.Length, strXs.Length];
                var postBots = new Vector3[postZSlabs.Length, strXs.Length];

                for (int s = 0; s < postZSlabs.Length; s++)
                {
                    for (int i = 0; i < strXs.Length; i++)
                    {
                        Vector3 topP = toGo(new Vector3(strXs[i], 0.42f, postZSlabs[s]));
                        Vector3 botP = new Vector3(topP.x, -0.10f, topP.z);
                        postTops[s, i] = topP;
                        postBots[s, i] = botP;

                        float postH = topP.y - botP.y;
                        if (postH < 0.22f) continue;

                        b.SurfaceTurn = true;
                        b.SurfaceShade = 0.32f;
                        AddBox(b, new Vector3(topP.x, (topP.y + botP.y) * 0.5f, topP.z),
                            new Vector3(0.18f, postH, 0.18f), beamTimber, 0.16f, beamTimber, beamDusty);
                    }
                }

                // Ground timber mud-sill beams connecting the outer posts along the road on both sides.
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.38f;
                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    int colIdx = sideIdx == 0 ? 0 : 3;
                    Vector3 sillA = new Vector3(postBots[0, colIdx].x, 0.05f, postBots[0, colIdx].z - 0.90f);
                    Vector3 sillB = new Vector3(postBots[2, colIdx].x, 0.05f, postBots[2, colIdx].z + 0.12f);
                    AddBeam(b, sillA, sillB, 0.20f, 0.12f, beamDusty, 0.14f);
                }

                // Horizontal cross-beams & X-bracing across the open back and underside (NEVER a solid black box!).
                b.SurfaceShade = 0.22f;
                // Back cross-beams (lower + upper transom).
                Vector3 backL = new Vector3(postBots[2, 0].x, 0f, postBots[2, 0].z);
                Vector3 backR = new Vector3(postBots[2, 3].x, 0f, postBots[2, 3].z);
                float backTopY = postTops[2, 0].y - 0.14f;
                AddBeam(b, backL + Vector3.up * 0.22f, backR + Vector3.up * 0.22f, 0.15f, 0.15f, beamTimber, 0.16f);
                AddBeam(b, backL + Vector3.up * backTopY, backR + Vector3.up * backTopY, 0.16f, 0.18f, beamTimber, 0.16f);

                // Mid station cross-beam tying the 4 posts together underneath.
                Vector3 midL = new Vector3(postBots[1, 0].x, 0.52f, postBots[1, 0].z);
                Vector3 midR = new Vector3(postBots[1, 3].x, 0.52f, postBots[1, 3].z);
                AddBeam(b, midL, midR, 0.14f, 0.15f, beamTimber, 0.16f);

                // Side diagonal timber braces (visible from left & right sides!).
                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    int c = sideIdx == 0 ? 0 : 3;
                    AddBeam(b, postBots[0, c] + Vector3.up * 0.18f, postTops[1, c] - Vector3.up * 0.10f, 0.11f, 0.11f, beamTimber, 0.14f);
                    AddBeam(b, postBots[1, c] + Vector3.up * 0.18f, postTops[2, c] - Vector3.up * 0.12f, 0.11f, 0.11f, beamTimber, 0.14f);
                    AddBeam(b, postTops[1, c] - Vector3.up * 0.12f, postBots[2, c] + Vector3.up * 0.22f, 0.10f, 0.10f, plankDark, 0.14f);
                }

                // Open back X-braces across the 3 bays so the back reads as real carpentry trusses.
                for (int bay = 0; bay < 3; bay++)
                {
                    Vector3 bA = new Vector3(postBots[2, bay].x,     0.22f,    postBots[2, bay].z);
                    Vector3 bB = new Vector3(postBots[2, bay + 1].x, 0.22f,    postBots[2, bay + 1].z);
                    Vector3 tA = new Vector3(postTops[2, bay].x,     backTopY, postTops[2, bay].z);
                    Vector3 tB = new Vector3(postTops[2, bay + 1].x, backTopY, postTops[2, bay + 1].z);
                    AddBeam(b, bA, tB, 0.10f, 0.10f, plankDark, 0.14f);
                    AddBeam(b, bB, tA, 0.10f, 0.10f, beamTimber, 0.14f);
                }

                // ---- C. Iron nail heads along stringer lines + corner iron brackets ----
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.18f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.14f;

                for (int p = 0; p < plankCount; p += 2)
                {
                    float zc = -hz + plankPitch * (p + 0.5f);
                    for (int i = 0; i < strXs.Length; i++)
                    {
                        float xN = strXs[i];
                        Vector3 n1 = toGo(new Vector3(xN - 0.04f, 0.606f, zc - 0.055f));
                        Vector3 n2 = toGo(new Vector3(xN + 0.04f, 0.606f, zc + 0.055f));
                        AddBox(b, n1, new Vector3(0.036f, 0.012f, 0.036f), qSlab, ironNail, 0.10f);
                        AddBox(b, n2, new Vector3(0.036f, 0.012f, 0.036f), qSlab, ironNail, 0.10f);
                    }
                }

                // Iron reinforcement brackets at the takeoff lip corners & rear timber joints.
                for (int side = -1; side <= 1; side += 2)
                {
                    int c = side < 0 ? 0 : 3;
                    AddBox(b, postTops[2, c] + new Vector3(side * 0.06f, -0.06f, 0.04f),
                        new Vector3(0.08f, 0.26f, 0.24f), ironNail, 0.12f);
                    AddBox(b, toGo(new Vector3(side * (hw - 0.14f), 0.55f, hz - 0.12f)),
                        new Vector3(0.24f, 0.14f, 0.20f), qSlab, ironNail, 0.12f);
                }

                // ---- D. Old hand-painted off-white arrows (~40% worn/chipped away on the planks!) ----
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.14f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.04f;

                float chevW = Mathf.Clamp(w * 0.58f, 2.2f, 4.7f);
                float[] chevZs = { -1.55f, 0.15f, 1.85f };
                for (int cIdx = 0; cIdx < chevZs.Length; cIdx++)
                {
                    AddWornPaintedChevron(b, toGo, qSlab, chevZs[cIdx], chevW, 1.32f, 0.42f, paintWhite, cIdx * 37 + wb);
                }

                // ---- E. Chipped side rails painted in faded brick red & lime white, low saturation ----
                const float railW = 0.22f;
                const int railSegs = 6;
                float segLen = len / railSegs;

                for (int s = 0; s < railSegs; s++)
                {
                    float zc = -hz + segLen * (s + 0.5f);
                    bool isRed = (s & 1) == 0;
                    float railH = s == 0 ? 0.13f : 0.21f;
                    float liftY = s == 0 ? 0.00f : 0.045f; // slight timber riser block gap underneath!

                    for (int side = -1; side <= 1; side += 2)
                    {
                        float rx = side * (hw - railW * 0.5f);
                        // Timber riser block anchoring rail to the deck edge.
                        if (s > 0)
                        {
                            b.Surface = RealLook.Planks;
                            b.SurfaceTint = 0.45f;
                            b.SurfaceShade = 0.24f;
                            AddBox(b, toGo(new Vector3(rx, 0.60f + liftY * 0.5f, zc)),
                                new Vector3(railW * 0.84f, liftY + 0.01f, 0.22f), qSlab, beamTimber, 0.14f);
                        }

                        // Painted rail timber segment.
                        b.Surface = isRed ? RealLook.Planks : RealLook.WornPlaster;
                        b.SurfaceTint = 0.22f;
                        b.SurfaceShade = s == 0 ? 0.26f : 0.10f;
                        Color rc = isRed ? railRed : railWhite;
                        Vector3 railCenter = toGo(new Vector3(rx, 0.60f + liftY + railH * 0.5f, zc));
                        AddBox(b, railCenter, new Vector3(railW, railH, segLen - 0.045f), qSlab, rc, 0.14f);

                        // Chipped bare-wood patches exposed on the worn top/inner edges of each painted segment.
                        b.Surface = RealLook.Planks;
                        b.SurfaceTint = 0.45f;
                        b.SurfaceShade = 0.14f;
                        float chipOff = (SceneryNoise.Hash(s * 17 + side + 3, wb, 29) - 0.5f) * (segLen * 0.48f);
                        float chipLen = 0.18f + SceneryNoise.Hash(s * 23, side + 5, 43) * 0.22f;
                        Vector3 chipPos = toGo(new Vector3(
                            rx - side * (railW * 0.28f),
                            0.60f + liftY + railH - 0.025f,
                            zc + chipOff));
                        AddBox(b, chipPos, new Vector3(railW * 0.52f, 0.06f, chipLen), qSlab, chipWood, 0.12f);
                    }
                }

                b.SurfaceShade = 0f;
            }));
        }

        static void AddWornPaintedChevron(SceneryMeshBuilder b, Func<Vector3, Vector3> toGo, Quaternion qSlab,
                                          float centerZ, float width, float depth, float stroke, Color paintCol, int seed)
        {
            float hw = width * 0.5f;
            float apexZ = centerZ + depth * 0.5f;
            float tailZ = centerZ - depth * 0.5f;
            const int patches = 7;

            for (int arm = -1; arm <= 1; arm += 2)
            {
                Vector2 pStart = new Vector2(0f, apexZ - stroke * 0.45f);
                Vector2 pEnd   = new Vector2(arm * hw, tailZ + stroke * 0.25f);
                Vector2 dir = (pEnd - pStart).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x);
                float armLen = Vector2.Distance(pStart, pEnd);

                for (int k = 0; k < patches; k++)
                {
                    float u0 = k / (float)patches;
                    float u1 = (k + 1) / (float)patches;
                    float uMid = (u0 + u1) * 0.5f;

                    // ~40% of the paint area is worn away (heaviest along wheel tracks u ~ 0.35..0.68).
                    float hWear = SceneryNoise.Hash(seed + arm * 19, k, 13);
                    bool inTyreZone = uMid > 0.28f && uMid < 0.72f;
                    float dropChance = inTyreZone ? 0.50f : 0.26f;
                    if (hWear < dropChance) continue;

                    // Hand-painted chipped stroke width & ragged ends.
                    float halfStroke = stroke * (0.34f + 0.16f * SceneryNoise.Hash(seed + arm * 7, k, 31));
                    float insetA = 0.015f + 0.025f * SceneryNoise.Hash(seed, k * 5 + arm, 41);
                    float insetB = 0.015f + 0.025f * SceneryNoise.Hash(seed, k * 7 - arm, 53);
                    float d0 = Mathf.Min(armLen, u0 * armLen + insetA);
                    float d1 = Mathf.Max(d0 + 0.08f, u1 * armLen - insetB);

                    Vector2 c0 = pStart + dir * d0;
                    Vector2 c1 = pStart + dir * d1;
                    float jitterW = (SceneryNoise.Hash(seed + k, arm + 4, 67) - 0.5f) * 0.06f;

                    Vector3 v0 = toGo(new Vector3(c0.x - perp.x * halfStroke, 0.604f, c0.y - perp.y * halfStroke));
                    Vector3 v1 = toGo(new Vector3(c0.x + perp.x * (halfStroke + jitterW), 0.604f, c0.y + perp.y * (halfStroke + jitterW)));
                    Vector3 v2 = toGo(new Vector3(c1.x + perp.x * (halfStroke - jitterW), 0.604f, c1.y + perp.y * (halfStroke - jitterW)));
                    Vector3 v3 = toGo(new Vector3(c1.x - perp.x * halfStroke, 0.604f, c1.y - perp.y * halfStroke));

                    float fade = 0.86f + 0.14f * SceneryNoise.Hash(seed, k, 79);
                    Color pc = new Color(paintCol.r * fade, paintCol.g * fade, paintCol.b * fade, 1f);
                    AddOrientedQuad(b, v0, v1, v2, v3, pc, pc, pc, pc, qSlab * Vector3.up);
                }
            }
        }

        // =====================================================================================
        //  3. BOOST PAD (SPEED RAMP) — BOLTED PAINTED IRON & TIMBER BED, DESATURATED SLATE-TEAL
        //     SIDE RAILS, DUSTY FOOT FLANGE (SOFTER GLOW CHEVRONS DRIVEN BY BoostRampPulse)
        // =====================================================================================

        public static Mesh BoostFrame()
        {
            return GetOrCreate("BoostFrame", () => BuildRealMesh("Real_BoostFrame", b =>
            {
                Color bedIron   = new Color(0.24f, 0.25f, 0.26f);
                Color bedTimber = new Color(0.45f, 0.36f, 0.25f);
                Color railSlate = new Color(0.27f, 0.36f, 0.38f); // desaturated slate-teal iron
                Color railWorn  = new Color(0.36f, 0.42f, 0.42f);
                Color boltIron  = new Color(0.20f, 0.19f, 0.18f);
                Color dustFoot  = new Color(0.56f, 0.48f, 0.36f);

                // Dusty sand-rimmed perimeter base flange grounding the boost pad into the stone road.
                b.Surface = RealLook.SandyGround;
                b.SurfaceTint = 0.50f;
                b.SurfaceShade = 0.28f;
                AddBevelBox(b, new Vector3(0f, -0.045f, 0f), new Vector3(7.35f, 0.055f, 5.38f), 0.025f, dustFoot, 0.10f);

                // Heavy riveted iron deck plate (6.8 x 0.11 x 4.9 m).
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.28f;
                b.SurfaceShade = 0.16f;
                AddBevelBox(b, new Vector3(0f, 0.00f, 0f), new Vector3(6.82f, 0.11f, 4.92f), 0.035f, bedIron, 0.14f);

                // Inlaid heavy weathered timber traction planks between the chevron channels.
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.45f;
                b.SurfaceShade = 0.12f;
                float[] plankZs = { -2.05f, -0.70f, 0.70f, 2.05f };
                for (int i = 0; i < plankZs.Length; i++)
                    AddBox(b, new Vector3(0f, 0.058f, plankZs[i]), new Vector3(5.90f, 0.018f, 0.34f), bedTimber, 0.12f);

                // Raised bolted painted-iron side guide rails (left & right).
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.22f;
                b.SurfaceShade = 0.14f;
                AddBevelBox(b, new Vector3(-3.32f, 0.10f, 0f), new Vector3(0.44f, 0.22f, 5.05f), 0.045f, railSlate, 0.14f, railWorn);
                AddBevelBox(b, new Vector3( 3.32f, 0.10f, 0f), new Vector3(0.44f, 0.22f, 5.05f), 0.045f, railSlate, 0.14f, railWorn);

                // Bevelled iron entry & launch lips.
                AddBevelBox(b, new Vector3(0f, 0.035f, -2.44f), new Vector3(6.30f, 0.09f, 0.28f), 0.03f, bedIron, 0.12f);
                AddBevelBox(b, new Vector3(0f, 0.060f,  2.44f), new Vector3(6.55f, 0.12f, 0.30f), 0.035f, railSlate, 0.12f, railWorn);

                // Heavy bolt studs along both side rails.
                b.SurfaceShade = 0.10f;
                for (int k = 0; k < 5; k++)
                {
                    float z = Mathf.Lerp(-2.0f, 2.0f, k / 4f);
                    AddBox(b, new Vector3(-3.32f, 0.215f, z), new Vector3(0.08f, 0.025f, 0.08f), boltIron, 0.10f);
                    AddBox(b, new Vector3( 3.32f, 0.215f, z), new Vector3(0.08f, 0.025f, 0.08f), boltIron, 0.10f);
                }

                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  4. TRAFFIC CONE — WEATHERED RUBBER BASE WITH DUSTY FOOT, DESATURATED TERRACOTTA-ORANGE
        //     BODY (PULLED DOWN 35%+), SCUFFED CHALKY OFF-WHITE REFLECTIVE COLLARS
        // =====================================================================================

        public static Mesh TrafficCone()
        {
            return GetOrCreate("TrafficCone", () => BuildRealMesh("Real_TrafficCone", b =>
            {
                Color rubberBase  = new Color(0.19f, 0.18f, 0.17f);
                Color dustyFoot   = new Color(0.38f, 0.33f, 0.26f);
                Color bodyOrange  = new Color(0.66f, 0.36f, 0.21f); // toy orange desaturated >35%
                Color bodyWorn    = new Color(0.58f, 0.32f, 0.19f);
                Color collarWhite = new Color(0.76f, 0.73f, 0.66f); // scuffed off-white

                // Weighted rubber square base (local y = -0.55..-0.43) with dusty ground contact.
                b.Surface = RealLook.Leather;
                b.SurfaceTint = 0.22f;
                b.SurfaceShade = 0.34f;
                AddBevelBox(b, new Vector3(0f, -0.49f, 0f), new Vector3(0.84f, 0.12f, 0.84f), 0.04f, rubberBase, 0.14f);
                // Subtle dusty sand rim clinging around the base perimeter.
                b.Surface = RealLook.SandyGround;
                b.SurfaceTint = 0.45f;
                b.SurfaceShade = 0.28f;
                AddBox(b, new Vector3(0f, -0.535f, 0f), new Vector3(0.86f, 0.032f, 0.86f), dustyFoot, 0.08f);

                // Tapered weathered rubber cone with 2 chalky scuffed collar bands & hollow top bore.
                b.Surface = RealLook.WornPlaster;
                b.SurfaceTint = 0.16f;
                b.SurfaceShade = 0.10f;

                Vector2[] prof =
                {
                    new Vector2(0.32f, -0.44f),
                    new Vector2(0.30f, -0.39f),
                    new Vector2(0.245f, -0.11f),
                    new Vector2(0.247f, -0.10f),
                    new Vector2(0.214f,  0.05f),
                    new Vector2(0.212f,  0.06f),
                    new Vector2(0.178f,  0.20f),
                    new Vector2(0.180f,  0.21f),
                    new Vector2(0.148f,  0.35f),
                    new Vector2(0.146f,  0.36f),
                    new Vector2(0.095f,  0.58f),
                    new Vector2(0.085f,  0.61f),
                    new Vector2(0.060f,  0.61f),
                    new Vector2(0.052f,  0.54f),
                    new Vector2(0.000f,  0.54f)
                };
                Color darkTop = Palette.Darker(bodyWorn, 0.55f);
                Color[] cols =
                {
                    dustyFoot, bodyWorn, bodyOrange, collarWhite, collarWhite, bodyOrange,
                    bodyWorn, collarWhite, collarWhite, bodyOrange, bodyWorn,
                    Palette.Lighter(bodyOrange, 0.08f), darkTop, darkTop, darkTop
                };
                AddLatheY(b, Vector3.zero, prof, cols, 14, capBottom: true, capTop: false);
                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  5. ROLLING BOULDER (BALLS) — WEATHERED BAGHDAD LIMESTONE / SANDSTONE ROCK WITH
        //     PHOTO STONE GRAIN, CLEAVED FACETS & DARK CREVICES (~2.0 m RADIUS)
        // =====================================================================================

        public static Mesh Boulder(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("Boulder_" + v, () => BuildRealMesh("Real_Boulder_" + v, b =>
            {
                List<Vector3> unitVerts;
                List<int> rawTris;
                BuildIcosphere(2, out unitVerts, out rawTris);

                float seed = v * 2.41f + 0.72f;
                Quaternion vRot = v == 0 ? Quaternion.identity : Quaternion.Euler(20f, 118f, -18f);

                // 4 natural flat cleavage planes so the boulder looks quarried/fractured, not a toy ball.
                Vector3[] chipDirs =
                {
                    (vRot * new Vector3( 0.80f, -0.32f, -0.50f)).normalized,
                    (vRot * new Vector3(-0.82f, -0.18f,  0.54f)).normalized,
                    (vRot * new Vector3( 0.14f, -0.56f,  0.81f)).normalized,
                    (vRot * new Vector3(-0.26f,  0.74f, -0.62f)).normalized
                };
                float[] chipLimits = { 1.80f, 1.79f, 1.82f, 1.81f };

                int vc = unitVerts.Count;
                var pos = new Vector3[vc];
                var cracks = new float[vc];

                for (int i = 0; i < vc; i++)
                {
                    Vector3 d = unitVerts[i];
                    float lump = Mathf.Sin(d.x * 3.1f + seed) * Mathf.Cos(d.y * 2.8f - seed * 0.6f) * 0.055f
                               + Mathf.Sin(d.y * 4.6f + d.z * 3.7f + seed * 1.3f) * 0.032f;

                    float w1 = Mathf.Abs(Vector3.Dot(d, new Vector3(0.75f, 0.48f, 0.45f).normalized) + 0.13f * Mathf.Sin(d.y * 5.0f + seed));
                    float w2 = Mathf.Abs(Vector3.Dot(d, new Vector3(-0.46f, 0.77f, 0.44f).normalized) + 0.11f * Mathf.Cos(d.x * 5.4f - seed));
                    float w3 = Mathf.Abs(Vector3.Dot(d, new Vector3(0.30f, -0.45f, 0.84f).normalized) + 0.10f * Mathf.Sin(d.z * 5.8f + seed * 0.8f));
                    float crack = 1f - SmoothStep01(0.018f, 0.11f, Mathf.Min(w1, Mathf.Min(w2, w3)));
                    cracks[i] = crack;

                    float r = 1.98f + lump * 1.05f - crack * 0.09f;
                    Vector3 p = d * r;
                    for (int k = 0; k < chipDirs.Length; k++)
                    {
                        float proj = Vector3.Dot(p, chipDirs[k]);
                        if (proj > chipLimits[k])
                            p -= chipDirs[k] * (proj - chipLimits[k]);
                    }
                    pos[i] = p;
                }

                // Muted dusty Mesopotamian limestone/sandstone palette (desaturated, realistic).
                Color stoneLight = new Color(0.64f, 0.58f, 0.47f);
                Color stoneMid   = new Color(0.54f, 0.47f, 0.37f);
                Color stoneDark  = new Color(0.43f, 0.37f, 0.29f);
                Color crackCol   = new Color(0.24f, 0.20f, 0.15f);

                Vector3 strataAxis = (vRot * new Vector3(0.26f, 0.90f, 0.34f)).normalized;

                b.Surface = RealLook.StoneBlock;
                b.SurfaceTint = 0.44f;
                b.SurfaceTurn = false;

                for (int i = 0; i < rawTris.Count; i += 3)
                {
                    int i0 = rawTris[i], i1 = rawTris[i + 1], i2 = rawTris[i + 2];
                    Vector3 p0 = pos[i0], p1 = pos[i1], p2 = pos[i2];
                    Vector3 fDir = (unitVerts[i0] + unitVerts[i1] + unitVerts[i2]).normalized;
                    float band = Mathf.Sin(Vector3.Dot(fDir, strataAxis) * 6.8f + seed) * 0.5f + 0.5f;
                    float jitter = (SceneryNoise.Hash(v * 53 + i0, i1 + i2 * 3, 19) - 0.5f) * 0.08f;

                    Color baseC = band > 0.62f
                        ? Color.Lerp(stoneMid, stoneLight, (band - 0.62f) / 0.38f)
                        : Color.Lerp(stoneDark, stoneMid, band / 0.62f);
                    baseC = new Color(
                        Mathf.Clamp01(baseC.r + jitter),
                        Mathf.Clamp01(baseC.g + jitter),
                        Mathf.Clamp01(baseC.b + jitter), 1f);

                    float avgCrack = (cracks[i0] + cracks[i1] + cracks[i2]) * (1f / 3f);
                    b.SurfaceShade = 0.08f + avgCrack * 0.34f;

                    Color c0 = Color.Lerp(baseC, crackCol, cracks[i0] * 0.85f);
                    Color c1 = Color.Lerp(baseC, crackCol, cracks[i1] * 0.85f);
                    Color c2 = Color.Lerp(baseC, crackCol, cracks[i2] * 0.85f);
                    AddOrientedTri(b, p0, p1, p2, c0, c1, c2, fDir);
                }

                b.SurfaceShade = 0f;
            }));
        }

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
                    int v0 = tris[i], v1 = tris[i + 1], v2 = tris[i + 2];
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
            idx = verts.Count;
            verts.Add((verts[i0] + verts[i1]).normalized);
            cache[key] = idx;
            return idx;
        }

        // =====================================================================================
        //  6. FALLING CRATE (2.8 x 2.8 x 2.8) — HEAVY WEATHERED PLANKS & RUSTED IRON CORNERS
        // =====================================================================================

        public static Mesh FallingCrate()
        {
            return GetOrCreate("FallingCrate", () => BuildRealMesh("Real_FallingCrate", b =>
            {
                Color woodMid   = new Color(0.54f, 0.43f, 0.30f);
                Color woodDark  = new Color(0.42f, 0.32f, 0.21f);
                Color woodSeam  = new Color(0.24f, 0.18f, 0.12f);
                Color woodDusty = new Color(0.56f, 0.48f, 0.36f);
                Color ironRust  = new Color(0.28f, 0.24f, 0.21f);

                // Recessed dark core visible through plank gaps.
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.48f;
                b.SurfaceShade = 0.32f;
                AddBox(b, Vector3.zero, new Vector3(2.44f, 2.44f, 2.44f), woodSeam, 0.12f);

                // 5 weathered plank slats per face on all 6 faces.
                const int planks = 5;
                float span = 2.24f;
                float pw = span / planks;
                for (int p = 0; p < planks; p++)
                {
                    float off = -span * 0.5f + pw * (p + 0.5f);
                    float h = SceneryNoise.Hash(47, p, 11);
                    Color pc = Color.Lerp(woodDark, woodMid, 0.35f + h * 0.65f);
                    if (p == 0) pc = Color.Lerp(pc, woodDusty, 0.32f);
                    b.SurfaceShade = p == 0 ? 0.28f : 0.10f;

                    AddBox(b, new Vector3(0f, off,  1.26f), new Vector3(2.26f, pw - 0.045f, 0.08f), pc, 0.10f);
                    AddBox(b, new Vector3(0f, off, -1.26f), new Vector3(2.26f, pw - 0.045f, 0.08f), pc, 0.10f);
                    AddBox(b, new Vector3( 1.26f, off, 0f), new Vector3(0.08f, pw - 0.045f, 2.26f), pc, 0.10f);
                    AddBox(b, new Vector3(-1.26f, off, 0f), new Vector3(0.08f, pw - 0.045f, 2.26f), pc, 0.10f);
                    b.SurfaceShade = 0.08f;
                    AddBox(b, new Vector3(off,  1.26f, 0f), new Vector3(pw - 0.045f, 0.08f, 2.26f), pc, 0.08f);
                    b.SurfaceShade = 0.30f;
                    AddBox(b, new Vector3(off, -1.26f, 0f), new Vector3(pw - 0.045f, 0.08f, 2.26f), woodDusty, 0.08f);
                }

                // Heavy timber perimeter frame beams & diagonal cross-braces.
                b.SurfaceShade = 0.14f;
                const float r = 0.24f;
                const float e = 1.37f - r * 0.5f;
                for (int a = -1; a <= 1; a += 2)
                {
                    for (int k = -1; k <= 1; k += 2)
                    {
                        b.SurfaceShade = a < 0 ? 0.30f : 0.12f;
                        AddBox(b, new Vector3(0f, a * e, k * e), new Vector3(2.74f, r, r), woodDark, 0.14f);
                        b.SurfaceShade = 0.16f;
                        AddBox(b, new Vector3(a * e, 0f, k * e), new Vector3(r, 2.74f, r), woodDark, 0.14f);
                        b.SurfaceShade = k < 0 ? 0.28f : 0.12f;
                        AddBox(b, new Vector3(a * e, k * e, 0f), new Vector3(r, r, 2.74f), woodDark, 0.14f);
                    }
                }

                b.SurfaceShade = 0.12f;
                Quaternion diagZ = Quaternion.Euler(0f, 0f, 45f);
                Quaternion diagX = Quaternion.Euler(45f, 0f, 0f);
                Quaternion diagY = Quaternion.Euler(0f, 45f, 0f);
                AddBox(b, new Vector3(0f, 0f,  1.32f), new Vector3(2.94f, 0.24f, 0.10f), diagZ, woodDark, 0.12f);
                AddBox(b, new Vector3(0f, 0f, -1.32f), new Vector3(2.94f, 0.24f, 0.10f), diagZ, woodDark, 0.12f);
                AddBox(b, new Vector3( 1.32f, 0f, 0f), new Vector3(0.10f, 0.24f, 2.94f), diagX, woodDark, 0.12f);
                AddBox(b, new Vector3(-1.32f, 0f, 0f), new Vector3(0.10f, 0.24f, 2.94f), diagX, woodDark, 0.12f);
                AddBox(b, new Vector3(0f,  1.32f, 0f), new Vector3(2.94f, 0.10f, 0.24f), diagY, woodDark, 0.10f);

                // Hammered rusted iron corner L-brackets & bolt heads capping all 8 corners.
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.16f;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            AddBox(b, new Vector3(sx * 1.24f, sy * 1.24f, sz * 1.24f), new Vector3(0.36f, 0.36f, 0.36f), ironRust, 0.12f);
                            AddBox(b, new Vector3(sx * 1.06f, sy * 1.27f, sz * 1.27f), new Vector3(0.56f, 0.26f, 0.26f), ironRust, 0.12f);
                            AddBox(b, new Vector3(sx * 1.27f, sy * 1.06f, sz * 1.27f), new Vector3(0.26f, 0.56f, 0.26f), ironRust, 0.12f);
                            AddBox(b, new Vector3(sx * 1.27f, sy * 1.27f, sz * 1.06f), new Vector3(0.26f, 0.26f, 0.56f), ironRust, 0.12f);
                        }
                    }
                }
                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  7. BREAKABLE BARRIER FENCE — ROUGH TIMBER POSTS & PLANKS, RUSTED NAILS, CHIPPED
        //     FADED BRICK-RED & LIME-WHITE WARNING STRIPES, DUSTY FOOT
        // =====================================================================================

        public static Mesh BarrierFence(float width)
        {
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("BarrierFence_" + wb, () => BuildRealMesh("Real_BarrierFence_" + wb, b =>
            {
                Color woodMid   = new Color(0.52f, 0.41f, 0.28f);
                Color woodPost  = new Color(0.39f, 0.30f, 0.20f);
                Color woodDusty = new Color(0.50f, 0.43f, 0.32f);
                Color warnRed   = new Color(0.55f, 0.24f, 0.21f);
                Color warnWhite = new Color(0.75f, 0.72f, 0.64f);
                Color ironNail  = new Color(0.24f, 0.22f, 0.20f);

                // Rough-hewn vertical end posts planted down to ground (y = -1.0f) with dusty foot.
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.46f;
                b.SurfaceTurn = true;
                b.SurfaceShade = 0.30f;
                float postX = w * 0.5f - 0.16f;
                AddBox(b, new Vector3(-postX, -0.07f, 0f), new Vector3(0.24f, 1.86f, 0.26f), woodPost, 0.16f, woodMid, woodDusty);
                AddBox(b, new Vector3( postX, -0.07f, 0f), new Vector3(0.24f, 1.86f, 0.26f), woodPost, 0.16f, woodMid, woodDusty);

                // 3 spaced horizontal rough-sawn planks on front & back.
                b.SurfaceTurn = false;
                float[] plankYs = { -0.48f, 0.04f, 0.56f };
                for (int p = 0; p < 3; p++)
                {
                    b.SurfaceShade = p == 0 ? 0.26f : 0.10f;
                    Color pc = p == 1 ? Palette.Darker(woodMid, 0.10f) : woodMid;
                    AddBox(b, new Vector3(0f, plankYs[p],  0.07f), new Vector3(w - 0.06f, 0.35f, 0.13f), pc, 0.14f);
                    AddBox(b, new Vector3(0f, plankYs[p], -0.07f), new Vector3(w - 0.06f, 0.35f, 0.13f), pc, 0.14f);
                }

                // Chipped faded brick-red & lime-white warning paint blocks on upper plank.
                int blocks = Mathf.Max(4, Mathf.RoundToInt(w * 1.6f));
                float bw = (w - 0.30f) / blocks;
                for (int k = 0; k < blocks; k++)
                {
                    bool isRed = (k & 1) == 0;
                    float cx = -(w - 0.30f) * 0.5f + bw * (k + 0.5f);
                    b.Surface = isRed ? RealLook.Planks : RealLook.WornPlaster;
                    b.SurfaceTint = 0.22f;
                    b.SurfaceShade = 0.10f;
                    AddBox(b, new Vector3(cx, 0.56f, 0f), new Vector3(bw - 0.03f, 0.27f, 0.29f),
                        isRed ? warnRed : warnWhite, 0.10f);
                }

                // Mid reinforcement vertical timber battens & rusted iron bolt heads.
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.46f;
                b.SurfaceTurn = true;
                b.SurfaceShade = 0.18f;
                if (w > 3.2f)
                {
                    AddBox(b, new Vector3(-w * 0.16f, 0.04f, 0f), new Vector3(0.16f, 1.44f, 0.24f), woodPost, 0.14f);
                    AddBox(b, new Vector3( w * 0.16f, 0.04f, 0f), new Vector3(0.16f, 1.44f, 0.24f), woodPost, 0.14f);
                }

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.20f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.12f;
                for (int p = 0; p < 3; p++)
                {
                    AddBox(b, new Vector3(-postX, plankYs[p],  0.14f), new Vector3(0.05f, 0.05f, 0.025f), ironNail, 0.10f);
                    AddBox(b, new Vector3( postX, plankYs[p],  0.14f), new Vector3(0.05f, 0.05f, 0.025f), ironNail, 0.10f);
                    AddBox(b, new Vector3(-postX, plankYs[p], -0.14f), new Vector3(0.05f, 0.05f, 0.025f), ironNail, 0.10f);
                    AddBox(b, new Vector3( postX, plankYs[p], -0.14f), new Vector3(0.05f, 0.05f, 0.025f), ironNail, 0.10f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  8. MOVING WALL — STACKED WEATHERED CARGO CRATES, LASHED BURLAP BALES, IRON STRAPS &
        //     CHIPPED FADED BRICK-RED WARNING PLANK (width x 2.2 x 1.0)
        // =====================================================================================

        public static Mesh MovingWall(float width)
        {
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("MovingWall_" + wb, () => BuildRealMesh("Real_MovingWall_" + wb, b =>
            {
                Color woodLight = new Color(0.55f, 0.44f, 0.30f);
                Color woodDark  = new Color(0.40f, 0.31f, 0.20f);
                Color woodDusty = new Color(0.54f, 0.46f, 0.34f);
                Color burlap    = new Color(0.62f, 0.55f, 0.43f);
                Color warnRed   = new Color(0.54f, 0.24f, 0.20f);
                Color ironRust  = new Color(0.25f, 0.22f, 0.20f);

                // Bottom row of stout weathered crates with dusty ground contact.
                int crates = Mathf.Max(2, Mathf.RoundToInt(w / 1.35f));
                float cw = (w - 0.08f * (crates - 1)) / crates;
                for (int i = 0; i < crates; i++)
                {
                    float cx = -w * 0.5f + cw * 0.5f + i * (cw + 0.08f);
                    AddFramedCargoCrate(b, new Vector3(cx, -0.52f, 0f), new Vector3(cw, 1.14f, 0.94f),
                        woodLight, woodDark, woodDusty, ironRust, dustyFoot: true);
                }

                // Upper row mixing weathered crate & lashed burlap cargo bale.
                int topUnits = Mathf.Max(1, crates - 1);
                float tcw = Mathf.Min(1.38f, (w * 0.86f) / topUnits);
                for (int i = 0; i < topUnits; i++)
                {
                    float cx = topUnits == 1 ? 0f : Mathf.Lerp(-w * 0.28f, w * 0.28f, i / (float)(topUnits - 1));
                    if ((i & 1) == 1)
                    {
                        b.Surface = RealLook.Linen;
                        b.SurfaceTint = 0.0f;
                        b.SurfaceShade = 0.12f;
                        AddBevelBox(b, new Vector3(cx, 0.55f, 0f), new Vector3(tcw * 0.92f, 0.98f, 0.86f), 0.12f, burlap, 0.14f);
                        // Rope bindings around the bale.
                        b.Surface = RealLook.Planks;
                        b.SurfaceTint = 0.25f;
                        AddBox(b, new Vector3(cx - tcw * 0.22f, 0.55f, 0f), new Vector3(0.06f, 1.01f, 0.90f), woodDark, 0.10f);
                        AddBox(b, new Vector3(cx + tcw * 0.22f, 0.55f, 0f), new Vector3(0.06f, 1.01f, 0.90f), woodDark, 0.10f);
                    }
                    else
                    {
                        AddFramedCargoCrate(b, new Vector3(cx, 0.56f, 0f), new Vector3(tcw * 0.92f, 1.02f, 0.88f),
                            Palette.Lighter(woodLight, 0.05f), woodDark, woodDark, ironRust, dustyFoot: false);
                    }
                }

                // Nailed horizontal weathered planks across front & back (faded brick-red top warning plank).
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.22f;
                b.SurfaceShade = 0.10f;
                AddBox(b, new Vector3(0f, 0.72f,  0.46f), new Vector3(w * 0.98f, 0.27f, 0.10f), warnRed, 0.12f);
                AddBox(b, new Vector3(0f, 0.72f, -0.46f), new Vector3(w * 0.98f, 0.27f, 0.10f), warnRed, 0.12f);

                b.SurfaceTint = 0.46f;
                AddBox(b, new Vector3(0f, 0.20f,  0.46f), new Vector3(w * 0.94f, 0.23f, 0.10f), woodLight, 0.14f);
                AddBox(b, new Vector3(0f, 0.20f, -0.46f), new Vector3(w * 0.94f, 0.23f, 0.10f), woodLight, 0.14f);
                b.SurfaceShade = 0f;
            }));
        }

        static void AddFramedCargoCrate(SceneryMeshBuilder b, Vector3 center, Vector3 size,
                                        Color plankCol, Color frameCol, Color botCol, Color ironCol, bool dustyFoot)
        {
            b.Surface = RealLook.Planks;
            b.SurfaceTint = 0.46f;
            b.SurfaceTurn = false;
            b.SurfaceShade = dustyFoot ? 0.26f : 0.12f;
            AddBox(b, center, new Vector3(size.x - 0.12f, size.y - 0.12f, size.z - 0.12f), plankCol, 0.14f, null, botCol);

            float r = 0.10f;
            float hx = size.x * 0.5f - r * 0.5f;
            float hy = size.y * 0.5f - r * 0.5f;
            float hz = size.z * 0.5f - r * 0.5f;
            b.SurfaceShade = 0.14f;
            AddBox(b, center + new Vector3(0f,  hy,  hz), new Vector3(size.x, r, r), frameCol, 0.12f);
            AddBox(b, center + new Vector3(0f,  hy, -hz), new Vector3(size.x, r, r), frameCol, 0.12f);
            b.SurfaceShade = dustyFoot ? 0.34f : 0.18f;
            AddBox(b, center + new Vector3(0f, -hy,  hz), new Vector3(size.x, r, r), dustyFoot ? botCol : frameCol, 0.12f);
            AddBox(b, center + new Vector3(0f, -hy, -hz), new Vector3(size.x, r, r), dustyFoot ? botCol : frameCol, 0.12f);
            b.SurfaceShade = 0.18f;
            AddBox(b, center + new Vector3(-hx, 0f,  hz), new Vector3(r, size.y, r), frameCol, 0.12f);
            AddBox(b, center + new Vector3( hx, 0f,  hz), new Vector3(r, size.y, r), frameCol, 0.12f);
            AddBox(b, center + new Vector3(-hx, 0f, -hz), new Vector3(r, size.y, r), frameCol, 0.12f);
            AddBox(b, center + new Vector3( hx, 0f, -hz), new Vector3(r, size.y, r), frameCol, 0.12f);

            b.Surface = RealLook.RustMetal;
            b.SurfaceTint = 0.22f;
            b.SurfaceShade = 0.14f;
            AddBox(b, center + new Vector3(-hx,  hy,  hz), new Vector3(0.15f, 0.15f, 0.15f), ironCol, 0.10f);
            AddBox(b, center + new Vector3( hx,  hy,  hz), new Vector3(0.15f, 0.15f, 0.15f), ironCol, 0.10f);
            AddBox(b, center + new Vector3(-hx,  hy, -hz), new Vector3(0.15f, 0.15f, 0.15f), ironCol, 0.10f);
            AddBox(b, center + new Vector3( hx,  hy, -hz), new Vector3(0.15f, 0.15f, 0.15f), ironCol, 0.10f);
        }

        // =====================================================================================
        //  9. SPINNING HAMMER — STONE PLINTH + RIVETED IRON POST, OAK BEAM ARM, IRON-BANDED
        //     HARDWOOD BATTERING BARREL HEAD WITH FADED BRICK-RED BAND
        // =====================================================================================

        public static Mesh HammerPost()
        {
            return GetOrCreate("HammerPost", () => BuildRealMesh("Real_HammerPost", b =>
            {
                Color stoneBase = new Color(0.56f, 0.49f, 0.38f);
                Color stoneDust = new Color(0.48f, 0.41f, 0.31f);
                Color ironCol   = new Color(0.29f, 0.27f, 0.25f);
                Color ironCap   = new Color(0.38f, 0.35f, 0.31f);

                // Weathered stone masonry plinth anchored to road (y = -3.40..-2.60) with dusty foot.
                b.Surface = RealLook.StoneBlock;
                b.SurfaceTint = 0.50f;
                b.SurfaceShade = 0.36f;
                Vector2[] plinth =
                {
                    new Vector2(0.76f, -3.40f),
                    new Vector2(0.76f, -3.02f),
                    new Vector2(0.62f, -2.86f),
                    new Vector2(0.56f, -2.56f),
                    new Vector2(0.46f, -2.50f)
                };
                Color[] pCols = { stoneDust, stoneDust, stoneBase, stoneBase, Palette.Lighter(stoneBase, 0.08f) };
                AddLatheY(b, Vector3.zero, plinth, pCols, 10, capBottom: true, capTop: true);

                // Heavy cast-iron axle column & pivot housing up to +0.50.
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.14f;
                Vector2[] shaft =
                {
                    new Vector2(0.45f, -2.52f),
                    new Vector2(0.42f, -0.44f),
                    new Vector2(0.58f, -0.34f),
                    new Vector2(0.58f,  0.34f),
                    new Vector2(0.42f,  0.48f),
                    new Vector2(0.00f,  0.50f)
                };
                Color[] sCols = { ironCol, ironCol, ironCap, ironCap, Palette.Lighter(ironCap, 0.08f), Palette.Lighter(ironCap, 0.12f) };
                AddLatheY(b, Vector3.zero, shaft, sCols, 12, capBottom: false, capTop: false);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh HammerArm(float armLen, float sideSign)
        {
            int lb = Mathf.Max(6, Mathf.RoundToInt(armLen * 2f));
            float len = lb * 0.5f;
            int sTag = sideSign >= 0f ? 1 : 0;
            return GetOrCreate("HammerArm_" + lb + "_" + sTag, () => BuildRealMesh("Real_HammerArm_" + lb + "_" + sTag, b =>
            {
                Color oakBeam  = new Color(0.48f, 0.37f, 0.25f);
                Color ironBand = new Color(0.26f, 0.24f, 0.22f);
                float dirX = sideSign >= 0f ? -1f : 1f;

                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.45f;
                b.SurfaceShade = 0.12f;
                AddBevelBox(b, new Vector3(dirX * len * 0.5f, 0f, 0f), new Vector3(len, 0.44f, 0.44f), 0.06f, oakBeam, 0.14f);

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.14f;
                AddBox(b, new Vector3(dirX * len * 0.20f, 0f, 0f), new Vector3(0.24f, 0.52f, 0.52f), ironBand, 0.12f);
                AddBox(b, new Vector3(dirX * len * 0.52f, 0f, 0f), new Vector3(0.20f, 0.51f, 0.51f), ironBand, 0.12f);
                AddBox(b, new Vector3(dirX * len * 0.80f, 0f, 0f), new Vector3(0.24f, 0.52f, 0.52f), ironBand, 0.12f);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh HammerHead()
        {
            return GetOrCreate("HammerHead", () => BuildRealMesh("Real_HammerHead", b =>
            {
                Color oakStave   = new Color(0.50f, 0.39f, 0.26f);
                Color oakEnd     = new Color(0.58f, 0.47f, 0.33f);
                Color ironHoop   = new Color(0.26f, 0.24f, 0.22f);
                Color forgedCap  = new Color(0.36f, 0.34f, 0.32f);
                Color fadedRed   = new Color(0.54f, 0.24f, 0.20f);

                // Heavy weathered hardwood battering barrel oriented along Z.
                b.Surface = RealLook.Planks;
                b.SurfaceTint = 0.46f;
                b.SurfaceShade = 0.12f;
                AddCylinder(b, Vector3.zero, 1.06f, 1.06f, 2.24f, 14, 2, oakStave, oakEnd);

                // Faded brick-red central warning stripe on belly.
                b.SurfaceTint = 0.20f;
                AddCylinder(b, Vector3.zero, 1.14f, 1.14f, 0.72f, 14, 2, fadedRed, fadedRed);

                // Thick riveted rusted-iron hoop bands & forged iron striking face plates on +Z and -Z.
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.14f;
                AddCylinder(b, new Vector3(0f, 0f,  0.76f), 1.13f, 1.13f, 0.26f, 14, 2, ironHoop, ironHoop);
                AddCylinder(b, new Vector3(0f, 0f, -0.76f), 1.13f, 1.13f, 0.26f, 14, 2, ironHoop, ironHoop);
                AddCylinder(b, new Vector3(0f, 0f,  1.16f), 0.94f, 0.84f, 0.18f, 14, 2, forgedCap, forgedCap);
                AddCylinder(b, new Vector3(0f, 0f, -1.16f), 0.84f, 0.94f, 0.18f, 14, 2, forgedCap, forgedCap);
                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  10. ROADSIDE WIND FAN — WEATHERED OLIVE-SLATE PAINTED IRON DUCT, FADED OCHRE HAZARD
        //      RIM, DUSTY STEEL SKID LEGS, TARNISHED STAMPED-IRON PROPELLER BLADES
        // =====================================================================================

        public static Mesh FanHousing()
        {
            return GetOrCreate("FanHousing", () => BuildRealMesh("Real_FanHousing", b =>
            {
                Color shroudCol  = new Color(0.36f, 0.39f, 0.37f); // weathered olive-slate painted iron
                Color innerRust  = new Color(0.24f, 0.22f, 0.20f);
                Color hazardOch  = new Color(0.64f, 0.50f, 0.24f); // faded ochre (desaturated >35%)
                Color dustySteel = new Color(0.38f, 0.35f, 0.29f);

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.12f;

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

                    AddOrientedQuad(b, d0 * rOut - Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                        d1 * rOut + Vector3.forward * hz, d1 * rOut - Vector3.forward * hz,
                        shroudCol, shroudCol, shroudCol, shroudCol, outH);
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rIn + Vector3.forward * hz,
                        innerRust, innerRust, innerRust, innerRust, -outH);

                    Color frontCol = (s & 1) == 0 ? hazardOch : innerRust;
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                        d1 * rOut + Vector3.forward * hz, d1 * rIn + Vector3.forward * hz,
                        frontCol, frontCol, frontCol, frontCol, Vector3.forward);
                    AddOrientedQuad(b, d0 * rOut - Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rOut - Vector3.forward * hz,
                        innerRust, innerRust, innerRust, innerRust, Vector3.back);
                }

                // Rear motor hub & 4 bolted cross struts.
                b.SurfaceShade = 0.18f;
                AddCylinder(b, new Vector3(0f, 0f, -0.34f), 0.48f, 0.48f, 0.42f, 12, 2, innerRust);
                AddBox(b, new Vector3(0f, 0f, -0.44f), new Vector3(3.70f, 0.18f, 0.14f), innerRust, 0.10f);
                AddBox(b, new Vector3(0f, 0f, -0.44f), new Vector3(0.18f, 3.70f, 0.14f), innerRust, 0.10f);

                // Ground mounting legs & dusty steel skid plate (y = -2.2).
                b.SurfaceShade = 0.34f;
                AddBox(b, new Vector3(-1.15f, -1.90f, 0f), new Vector3(0.32f, 1.05f, 0.85f), innerRust, 0.14f, innerRust, dustySteel);
                AddBox(b, new Vector3( 1.15f, -1.90f, 0f), new Vector3(0.32f, 1.05f, 0.85f), innerRust, 0.14f, innerRust, dustySteel);
                AddBevelBox(b, new Vector3(0f, -2.18f, 0f), new Vector3(2.90f, 0.24f, 1.15f), 0.04f, dustySteel, 0.12f);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh FanBlades()
        {
            return GetOrCreate("FanBlades", () => BuildRealMesh("Real_FanBlades", b =>
            {
                Color bladeSteel = new Color(0.49f, 0.50f, 0.48f);
                Color hubIron    = new Color(0.32f, 0.31f, 0.29f);

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.08f;

                AddCylinder(b, new Vector3(0f, 0f, 0.14f), 0.38f, 0.06f, 0.48f, 12, 2, hubIron);

                for (int k = 0; k < 4; k++)
                {
                    Quaternion zRot = Quaternion.Euler(0f, 0f, k * 90f);
                    Quaternion pitch = zRot * Quaternion.Euler(24f, 0f, 0f);
                    Vector3 center = zRot * new Vector3(1.04f, 0f, 0.04f);
                    AddBox(b, center, new Vector3(1.42f, 0.56f, 0.08f), pitch, bladeSteel, 0.10f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  11. ROAD MONSTER — SAME SILHOUETTE AS MonsterBuilder, WEATHERED PAINTED CLAY/PLASTER
        //      & LINEN EFFIGY, MUTED PLUM-TERRACOTTA (DESATURATED >35%), TARNISHED BRASS HORNS
        // =====================================================================================

        public static Mesh RoadMonster()
        {
            return GetOrCreate("RoadMonster", () => BuildRealMesh("Real_RoadMonster", b =>
            {
                Color bodyClay   = new Color(0.48f, 0.38f, 0.44f); // muted dusty plum-clay (desaturated >35%)
                Color bodyDark   = new Color(0.34f, 0.27f, 0.31f);
                Color bodyDust   = new Color(0.48f, 0.42f, 0.34f);
                Color bellyLinen = new Color(0.68f, 0.62f, 0.53f);
                Color eyeCream   = new Color(0.80f, 0.77f, 0.70f);
                Color pupilIron  = new Color(0.14f, 0.13f, 0.14f);
                Color hornBrass  = new Color(0.60f, 0.48f, 0.26f);

                // Torso (y=2.1, radii 2.2 x 2.0 x 1.9).
                b.Surface = RealLook.WornPlaster;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.12f;
                AddUvEllipsoid(b, new Vector3(0f, 2.1f, 0f), new Vector3(2.2f, 2.0f, 1.9f), Quaternion.identity,
                    14, 8, bodyClay, bodyDark, Palette.Lighter(bodyClay, 0.08f));

                // Stitched linen belly patch.
                b.Surface = RealLook.Linen;
                b.SurfaceTint = 0.0f;
                b.SurfaceShade = 0.08f;
                AddUvEllipsoid(b, new Vector3(0f, 1.7f, 1.35f), new Vector3(1.4f, 1.3f, 0.8f), Quaternion.identity,
                    12, 6, bellyLinen, Palette.Darker(bellyLinen, 0.16f), Palette.Lighter(bellyLinen, 0.06f));

                // Stubby arms & dusty feet.
                b.Surface = RealLook.WornPlaster;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.14f;
                AddUvEllipsoid(b, new Vector3(-2.15f, 2.0f, 0.6f), new Vector3(0.42f, 0.85f, 0.42f),
                    Quaternion.Euler(0f, 0f, 35f), 10, 5, bodyClay, bodyDark, bodyClay);
                AddUvEllipsoid(b, new Vector3( 2.15f, 2.0f, 0.6f), new Vector3(0.42f, 0.85f, 0.42f),
                    Quaternion.Euler(0f, 0f, -35f), 10, 5, bodyClay, bodyDark, bodyClay);

                b.SurfaceShade = 0.36f;
                AddUvEllipsoid(b, new Vector3(-1.0f, 0.4f, 0.4f), new Vector3(0.65f, 0.40f, 0.75f),
                    Quaternion.identity, 10, 5, bodyDust, bodyDark, bodyClay);
                AddUvEllipsoid(b, new Vector3( 1.0f, 0.4f, 0.4f), new Vector3(0.65f, 0.40f, 0.75f),
                    Quaternion.identity, 10, 5, bodyDust, bodyDark, bodyClay);

                // Matte ceramic eyes & dark charcoal pupils.
                b.Surface = RealLook.Plaster;
                b.SurfaceTint = 0.10f;
                b.SurfaceShade = 0.04f;
                for (int s = -1; s <= 1; s += 2)
                {
                    AddUvEllipsoid(b, new Vector3(s * 0.85f, 3.30f, 1.55f), new Vector3(0.525f, 0.525f, 0.35f),
                        Quaternion.identity, 10, 5, eyeCream, Palette.Darker(eyeCream, 0.12f), eyeCream);
                    AddUvEllipsoid(b, new Vector3(s * 0.85f, 3.28f, 1.95f), new Vector3(0.225f, 0.225f, 0.15f),
                        Quaternion.identity, 8, 4, pupilIron, pupilIron, pupilIron);
                }

                // Tarnished hammered brass horns (no neon glow).
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.25f;
                b.SurfaceShade = 0.06f;
                AddUvEllipsoid(b, new Vector3(-1.1f, 4.15f, 0f), new Vector3(0.30f, 0.42f, 0.30f),
                    Quaternion.Euler(0f, 0f, 14f), 10, 5, hornBrass, Palette.Darker(hornBrass, 0.20f), Palette.Lighter(hornBrass, 0.10f));
                AddUvEllipsoid(b, new Vector3( 1.1f, 4.15f, 0f), new Vector3(0.30f, 0.42f, 0.30f),
                    Quaternion.Euler(0f, 0f, -14f), 10, 5, hornBrass, Palette.Darker(hornBrass, 0.20f), Palette.Lighter(hornBrass, 0.10f));
                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  12. SIGNS — WEATHERED ENAMEL SHEET-IRON CORNER SIGN (DESATURATED OCHRE YELLOW,
        //      CHIPPED IRON RIM, RUSTED POST WITH DUSTY FOOT) + LEGACY WARNING SIGN
        // =====================================================================================

        public static Mesh CornerSign(bool turnRight)
        {
            return GetOrCreate(turnRight ? "CornerSign_R" : "CornerSign_L", () =>
                BuildRealMesh(turnRight ? "Real_CornerSign_R" : "Real_CornerSign_L", b =>
            {
                const float cy = 2.75f;
                const float R = 1.18f;
                const float zFront = 0.055f;
                const float zBack = -0.055f;

                // Desaturated sun-faded ochre-yellow enamel (toy safety yellow pulled down ~35%) with retro sign alpha.
                Color yellowBot = new Color(0.71f, 0.56f, 0.21f, SignFaceAlpha);
                Color yellowMid = new Color(0.76f, 0.62f, 0.24f, SignFaceAlpha);
                Color yellowTop = new Color(0.80f, 0.66f, 0.28f, SignFaceAlpha);

                Color arrowInk  = new Color(0.10f, 0.10f, 0.11f, SignFaceAlpha);
                Color arrowSide = new Color(0.07f, 0.07f, 0.08f, SignFaceAlpha);

                Color ironBack  = new Color(0.38f, 0.37f, 0.35f, 1f);
                Color ironRim   = new Color(0.28f, 0.25f, 0.22f, 1f);
                Color postCol   = new Color(0.36f, 0.35f, 0.33f, 1f);
                Color postDust  = new Color(0.46f, 0.41f, 0.33f, 1f);
                Color rustChip  = new Color(0.32f, 0.21f, 0.15f, SignFaceAlpha);

                // 1. Rusted galvanized iron post & rear clamp brackets strictly behind zBack.
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.32f;
                AddCylinder(b, new Vector3(0f, 0.76f, -0.145f), 0.090f, 0.080f, 4.72f, 8, 1, postCol, postDust);
                b.SurfaceShade = 0.18f;
                AddBox(b, new Vector3(0f, 2.18f, -0.105f), new Vector3(0.24f, 0.11f, 0.105f), ironRim, 0.12f);
                AddBox(b, new Vector3(0f, 2.94f, -0.105f), new Vector3(0.24f, 0.11f, 0.105f), ironRim, 0.12f);

                // 2. Diamond sheet-iron plate: weathered yellow enamel front, rusted steel back & rim.
                Vector3 fTop = new Vector3(0f, cy + R, zFront);
                Vector3 fPosX = new Vector3(R, cy, zFront);
                Vector3 fBot = new Vector3(0f, cy - R, zFront);
                Vector3 fNegX = new Vector3(-R, cy, zFront);

                Vector3 bTop = new Vector3(0f, cy + R, zBack);
                Vector3 bPosX = new Vector3(R, cy, zBack);
                Vector3 bBot = new Vector3(0f, cy - R, zBack);
                Vector3 bNegX = new Vector3(-R, cy, zBack);

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.12f;
                b.SurfaceShade = 0.04f;
                AddOrientedQuad(b, fBot, fPosX, fTop, fNegX, yellowBot, yellowMid, yellowTop, yellowMid, Vector3.forward);

                b.SurfaceTint = 0.28f;
                b.SurfaceShade = 0.18f;
                AddOrientedQuad(b, bBot, bNegX, bTop, bPosX, ironBack, ironBack, Palette.Lighter(ironBack, 0.06f), ironBack, Vector3.back);
                AddOrientedQuad(b, fTop, fPosX, bPosX, bTop, ironRim, ironRim, ironRim, ironRim, new Vector3(1f, 1f, 0f));
                AddOrientedQuad(b, fPosX, fBot, bBot, bPosX, ironRim, ironRim, ironRim, ironRim, new Vector3(1f, -1f, 0f));
                AddOrientedQuad(b, fBot, fNegX, bNegX, bBot, ironRim, ironRim, ironRim, ironRim, new Vector3(-1f, -1f, 0f));
                AddOrientedQuad(b, fNegX, fTop, bTop, bNegX, ironRim, ironRim, ironRim, ironRim, new Vector3(-1f, 1f, 0f));

                // Small weathered rust chips near the diamond tips so the sign reads as real old enamel.
                b.SurfaceTint = 0.22f;
                b.SurfaceShade = 0.08f;
                float zChip = zFront + 0.006f;
                AddOrientedTri(b,
                    new Vector3(0f, cy - R + 0.02f, zChip),
                    new Vector3(0.16f, cy - R + 0.18f, zChip),
                    new Vector3(-0.14f, cy - R + 0.16f, zChip),
                    rustChip, rustChip, rustChip, Vector3.forward);
                AddOrientedTri(b,
                    new Vector3(R - 0.02f, cy, zChip),
                    new Vector3(R - 0.15f, cy + 0.13f, zChip),
                    new Vector3(R - 0.15f, cy - 0.12f, zChip),
                    rustChip, rustChip, rustChip, Vector3.forward);

                // 3. Raised weathered charcoal inset diamond border.
                b.Surface = RealLook.None;
                b.SurfaceShade = 0f;
                const float rOut = 1.07f;
                const float rIn = 0.96f;
                const float zBorder = zFront + 0.013f;
                Vector2[] outRing =
                {
                    new Vector2(0f, cy + rOut), new Vector2(rOut, cy),
                    new Vector2(0f, cy - rOut), new Vector2(-rOut, cy)
                };
                Vector2[] inRing =
                {
                    new Vector2(0f, cy + rIn), new Vector2(rIn, cy),
                    new Vector2(0f, cy - rIn), new Vector2(-rIn, cy)
                };
                for (int e = 0; e < 4; e++)
                {
                    int en = (e + 1) % 4;
                    AddRaisedFrontQuad(b, outRing[e], outRing[en], inRing[en], inRing[e], zFront, zBorder, arrowInk, arrowSide);
                }

                // 4. Raised bent corner arrow matching CornerSigns convention (+X = left, -X = right).
                float s = turnRight ? -1f : 1f;
                const float zArrow = zFront + 0.023f;
                AddRaisedFrontQuad(b,
                    new Vector2(-0.30f * s, cy - 0.52f), new Vector2(-0.06f * s, cy - 0.52f),
                    new Vector2(-0.06f * s, cy + 0.06f), new Vector2(-0.30f * s, cy + 0.06f),
                    zFront, zArrow, arrowInk, arrowSide);

                Vector2 pivot = new Vector2(-0.06f * s, cy + 0.06f);
                Vector2[] arc =
                {
                    new Vector2(-0.300f * s, cy + 0.060f),
                    new Vector2(-0.282f * s, cy + 0.152f),
                    new Vector2(-0.230f * s, cy + 0.230f),
                    new Vector2(-0.152f * s, cy + 0.282f),
                    new Vector2(-0.060f * s, cy + 0.300f)
                };
                for (int k = 0; k < arc.Length - 1; k++)
                    AddRaisedFrontTri(b, pivot, arc[k], arc[k + 1], zFront, zArrow, arrowInk, arrowSide);

                AddRaisedFrontQuad(b,
                    new Vector2(-0.06f * s, cy + 0.06f), new Vector2(0.22f * s, cy + 0.06f),
                    new Vector2( 0.22f * s, cy + 0.30f), new Vector2(-0.06f * s, cy + 0.30f),
                    zFront, zArrow, arrowInk, arrowSide);

                AddRaisedFrontTri(b,
                    new Vector2(0.18f * s, cy - 0.12f), new Vector2(0.68f * s, cy + 0.18f),
                    new Vector2(0.18f * s, cy + 0.48f), zFront, zArrow, arrowInk, arrowSide);
            }));
        }

        public static Mesh WarningSign(bool friendly)
        {
            return GetOrCreate(friendly ? "WarningSign_Boost" : "WarningSign_Hazard", () =>
                BuildRealMesh(friendly ? "Real_WarningSign_Boost" : "Real_WarningSign_Hazard", b =>
            {
                Color faceCol = friendly
                    ? new Color(0.36f, 0.56f, 0.60f, SignFaceAlpha)
                    : new Color(0.74f, 0.60f, 0.24f, SignFaceAlpha);
                Color postCol = new Color(0.36f, 0.35f, 0.33f);
                Color inkCol  = new Color(0.11f, 0.10f, 0.10f, SignFaceAlpha);

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.30f;
                AddCylinder(b, new Vector3(0f, 1.2f, 0.08f), 0.10f, 0.09f, 2.4f, 8, 1, postCol);

                b.SurfaceTint = 0.14f;
                b.SurfaceShade = 0.06f;
                AddBox(b, new Vector3(0f, 2.6f, 0f), new Vector3(2.35f, 2.35f, 0.12f),
                    Quaternion.Euler(0f, 0f, 45f), faceCol, 0.08f);

                b.Surface = RealLook.None;
                b.SurfaceShade = 0f;
                AddBox(b, new Vector3(0f, 2.80f, -0.09f), new Vector3(0.28f, 1.00f, 0.06f), inkCol, 0.04f);
                AddBox(b, new Vector3(0f, 2.00f, -0.09f), new Vector3(0.28f, 0.28f, 0.06f), inkCol, 0.04f);
            }));
        }

        static void AddRaisedFrontQuad(SceneryMeshBuilder b, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3,
                                       float zBase, float zTop, Color faceCol, Color sideCol)
        {
            AddOrientedQuad(b,
                new Vector3(p0.x, p0.y, zTop), new Vector3(p1.x, p1.y, zTop),
                new Vector3(p2.x, p2.y, zTop), new Vector3(p3.x, p3.y, zTop),
                faceCol, faceCol, faceCol, faceCol, Vector3.forward);

            Vector2[] loop = { p0, p1, p2, p3 };
            Vector2 cent = (p0 + p1 + p2 + p3) * 0.25f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = loop[i], c = loop[(i + 1) % 4];
                Vector2 mid = (a + c) * 0.5f;
                Vector3 outN = new Vector3(mid.x - cent.x, mid.y - cent.y, 0f);
                if (outN.sqrMagnitude < 1e-6f) outN = Vector3.up;
                AddOrientedQuad(b,
                    new Vector3(a.x, a.y, zBase), new Vector3(c.x, c.y, zBase),
                    new Vector3(c.x, c.y, zTop), new Vector3(a.x, a.y, zTop),
                    sideCol, sideCol, sideCol, sideCol, outN);
            }
        }

        static void AddRaisedFrontTri(SceneryMeshBuilder b, Vector2 p0, Vector2 p1, Vector2 p2,
                                      float zBase, float zTop, Color faceCol, Color sideCol)
        {
            AddOrientedTri(b,
                new Vector3(p0.x, p0.y, zTop), new Vector3(p1.x, p1.y, zTop), new Vector3(p2.x, p2.y, zTop),
                faceCol, faceCol, faceCol, Vector3.forward);

            Vector2[] loop = { p0, p1, p2 };
            Vector2 cent = (p0 + p1 + p2) * (1f / 3f);
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = loop[i], c = loop[(i + 1) % 3];
                Vector2 mid = (a + c) * 0.5f;
                Vector3 outN = new Vector3(mid.x - cent.x, mid.y - cent.y, 0f);
                if (outN.sqrMagnitude < 1e-6f) outN = Vector3.up;
                AddOrientedQuad(b,
                    new Vector3(a.x, a.y, zBase), new Vector3(c.x, c.y, zBase),
                    new Vector3(c.x, c.y, zTop), new Vector3(a.x, a.y, zTop),
                    sideCol, sideCol, sideCol, sideCol, outN);
            }
        }

        // =====================================================================================
        //  13. SPIKY MINE ("BLACK SPIKY THING") — WEATHERED CAST-IRON DOME WITH BOLTED FLANGE,
        //      FADED BRICK-RED BAND, WORN STEEL CONTACT HORNS & DUSTY IRON FEET
        // =====================================================================================

        public static Mesh SpikyMine()
        {
            return GetOrCreate("SpikyMine", () => BuildRealMesh("Real_SpikyMine", b =>
            {
                Color castIron   = new Color(0.24f, 0.23f, 0.22f);
                Color rustFlange = new Color(0.32f, 0.24f, 0.19f);
                Color fadedRed   = new Color(0.56f, 0.23f, 0.19f); // desaturated >35%
                Color hornSteel  = new Color(0.39f, 0.38f, 0.36f);
                Color hornTip    = new Color(0.54f, 0.52f, 0.49f);
                Color dustyFoot  = new Color(0.34f, 0.30f, 0.25f);

                // Cast-iron bolted dome (revolved upright around Y matching MineVisual).
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.16f;
                Vector2[] prof =
                {
                    new Vector2(0.00f, -0.44f),
                    new Vector2(0.24f, -0.44f),
                    new Vector2(0.38f, -0.34f),
                    new Vector2(0.47f, -0.14f),
                    new Vector2(0.53f, -0.04f), // equatorial bolted rim flange
                    new Vector2(0.53f,  0.04f),
                    new Vector2(0.47f,  0.12f),
                    new Vector2(0.475f, 0.14f), // faded brick-red collar bottom
                    new Vector2(0.425f, 0.27f), // faded brick-red collar top
                    new Vector2(0.39f,  0.30f),
                    new Vector2(0.24f,  0.43f),
                    new Vector2(0.16f,  0.48f),
                    new Vector2(0.00f,  0.48f)
                };
                Color[] cols =
                {
                    dustyFoot, dustyFoot, castIron, castIron, rustFlange, rustFlange,
                    castIron, fadedRed, fadedRed, castIron, castIron, rustFlange, rustFlange
                };
                AddLatheY(b, Vector3.zero, prof, cols, 18, capBottom: false, capTop: false);

                // Equatorial flange bolts.
                for (int k = 0; k < 10; k++)
                {
                    float a = (k / 10f) * Mathf.PI * 2f;
                    Vector3 bp = new Vector3(Mathf.Cos(a) * 0.515f, 0.045f, Mathf.Sin(a) * 0.515f);
                    AddBox(b, bp, new Vector3(0.045f, 0.028f, 0.045f), hornSteel, 0.08f);
                }

                // 6 tapered weathered-steel contact horns with worn lighter tips.
                b.SurfaceShade = 0.08f;
                const int horns = 6;
                for (int h = 0; h < horns; h++)
                {
                    float az = (h / (float)horns) * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Cos(az) * 0.82f, 0.57f, Mathf.Sin(az) * 0.82f).normalized;
                    Vector3 pBase = dir * 0.41f;
                    Vector3 pMid = dir * 0.59f;
                    Vector3 pTip = dir * 0.66f;
                    AddBeam(b, pBase, pMid, 0.12f, 0.12f, hornSteel, 0.12f);
                    AddBeam(b, pMid, pTip, 0.075f, 0.075f, hornTip, 0.08f);
                }

                // 4 splayed cast-iron feet resting at y = -0.52 with dusty pads.
                b.SurfaceShade = 0.34f;
                for (int f = 0; f < 4; f++)
                {
                    float az = (f / 4f) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                    Vector3 rad = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                    Vector3 hip = rad * 0.26f + Vector3.up * -0.30f;
                    Vector3 ankle = rad * 0.44f + Vector3.up * -0.46f;
                    AddBeam(b, hip, ankle, 0.085f, 0.085f, castIron, 0.12f);

                    Vector3 padC = rad * 0.48f + Vector3.up * -0.48f;
                    Quaternion padRot = Quaternion.LookRotation(rad, Vector3.up);
                    AddBox(b, padC, new Vector3(0.18f, 0.08f, 0.24f), padRot, dustyFoot, 0.12f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        // =====================================================================================
        //  14. REAL BRASS COIN — STAMPED RAISED RIM, MILLED EDGE, RECESSED TARNISHED FIELD &
        //      EMBOSSED 8-POINT BAGHDADI STAR MEDALLION ON BOTH FACES (NO WHITE-PLATE GLOW)
        // =====================================================================================

        /// <summary>
        /// Real stamped brass coin mesh revolved around local Y (matching <c>Coin</c>'s upright spin).
        /// Rendered with <see cref="RealCraftedMat"/>: burnished raised brass rim &amp; star
        /// (metallic 0.84, smoothness 0.80) contrasting against a recessed antique tarnished bronze-brass
        /// field (metallic 0.62, smoothness 0.46). Clearly readable at speed without white bloom.
        /// </summary>
        public static Mesh BrassCoin()
        {
            return GetOrCreate("BrassCoin", BuildBrassCoinMesh);
        }

        static Mesh BuildBrassCoinMesh()
        {
            var verts = new List<Vector3>(512);
            var norms = new List<Vector3>(512);
            var cols = new List<Color32>(512);
            var extras = new List<Vector4>(512);
            var surfUvs = new List<Vector4>(512);
            var tris = new List<int>(1024);

            // Keep metallic <= 0.84 (< 0.88) so Crafted.shader stays warm gold-brass instead of chrome silver!
            Color32 brassBright = new Color32(214, 162, 58, 206); // albedo ~(0.84, 0.64, 0.23), smooth 0.81
            Color32 brassRim    = new Color32(198, 146, 48, 194); // albedo ~(0.78, 0.57, 0.19), smooth 0.76
            Color32 brassEdge   = new Color32(174, 126, 40, 178); // milled edge catch-light
            Color32 brassField  = new Color32(118,  84, 30, 120); // recessed antique tarnished patina, smooth 0.47

            Vector4 extraBright = new Vector4(0.84f, 0f, 1.00f, 0f);
            Vector4 extraRim    = new Vector4(0.82f, 0f, 0.96f, 0f);
            Vector4 extraField  = new Vector4(0.62f, 0f, 0.78f, 0f);

            const int segs = 24;
            const float outerR = 0.39f;
            const float rimMidR = 0.345f;
            const float rimInR = 0.305f;
            const float halfThick = 0.056f;
            const float fieldY = 0.036f;

            // 1. Milled / reeded outer edge around perimeter (subtle alternating radius catch-lights).
            for (int s = 0; s < segs; s++)
            {
                float a0 = (s / (float)segs) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                float r0 = outerR + ((s & 1) == 0 ? 0.005f : -0.004f);
                float r1 = outerR + (((s + 1) & 1) == 0 ? 0.005f : -0.004f);

                Vector3 b0 = new Vector3(Mathf.Cos(a0) * r0, -halfThick + 0.008f, Mathf.Sin(a0) * r0);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * r0,  halfThick - 0.008f, Mathf.Sin(a0) * r0);
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * r1,  halfThick - 0.008f, Mathf.Sin(a1) * r1);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * r1, -halfThick + 0.008f, Mathf.Sin(a1) * r1);

                Vector3 outH = new Vector3(Mathf.Cos((a0 + a1) * 0.5f), 0f, Mathf.Sin((a0 + a1) * 0.5f));
                Color32 ec = (s & 1) == 0 ? brassRim : brassEdge;
                AddCraftedQuad(verts, norms, cols, extras, surfUvs, tris,
                    b0, t0, t1, b1, outH, ec, extraRim, RealLook.RustMetal, 0.14f);
            }

            // 2. Build BOTH faces (+1 = top, -1 = bottom): bevelled outer shoulder, raised stamped rim,
            //    inner bevelled step, recessed tarnished field, raised beaded inner ring & 8-point star boss!
            for (int f = -1; f <= 1; f += 2)
            {
                float sy = f;
                Vector3 faceN = new Vector3(0f, sy, 0f);
                float yEdge   = sy * (halfThick - 0.008f);
                float yRimTop = sy * halfThick;
                float yField  = sy * fieldY;
                float yEmboss = sy * (fieldY + 0.017f);
                float yBoss   = sy * (fieldY + 0.022f);

                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    float ca0 = Mathf.Cos(a0), sa0 = Mathf.Sin(a0);
                    float ca1 = Mathf.Cos(a1), sa1 = Mathf.Sin(a1);
                    float midA = (a0 + a1) * 0.5f;
                    Vector3 rad = new Vector3(Mathf.Cos(midA), 0f, Mathf.Sin(midA));

                    float r0 = outerR + ((s & 1) == 0 ? 0.005f : -0.004f);
                    float r1 = outerR + (((s + 1) & 1) == 0 ? 0.005f : -0.004f);

                    // Outer chamfer into raised rim.
                    AddCraftedQuad(verts, norms, cols, extras, surfUvs, tris,
                        new Vector3(ca0 * r0, yEdge, sa0 * r0),
                        new Vector3(ca0 * (outerR - 0.012f), yRimTop, sa0 * (outerR - 0.012f)),
                        new Vector3(ca1 * (outerR - 0.012f), yRimTop, sa1 * (outerR - 0.012f)),
                        new Vector3(ca1 * r1, yEdge, sa1 * r1),
                        (faceN + rad * 0.65f).normalized, brassBright, extraBright, RealLook.RustMetal, 0.12f);

                    // Raised stamped flat outer rim crown.
                    AddCraftedQuad(verts, norms, cols, extras, surfUvs, tris,
                        new Vector3(ca0 * (outerR - 0.012f), yRimTop, sa0 * (outerR - 0.012f)),
                        new Vector3(ca0 * rimMidR, yRimTop, sa0 * rimMidR),
                        new Vector3(ca1 * rimMidR, yRimTop, sa1 * rimMidR),
                        new Vector3(ca1 * (outerR - 0.012f), yRimTop, sa1 * (outerR - 0.012f)),
                        faceN, brassBright, extraBright, RealLook.RustMetal, 0.14f);

                    // Inner stamped step sloping down into recessed coin field.
                    AddCraftedQuad(verts, norms, cols, extras, surfUvs, tris,
                        new Vector3(ca0 * rimMidR, yRimTop, sa0 * rimMidR),
                        new Vector3(ca0 * rimInR, yField, sa0 * rimInR),
                        new Vector3(ca1 * rimInR, yField, sa1 * rimInR),
                        new Vector3(ca1 * rimMidR, yRimTop, sa1 * rimMidR),
                        (faceN - rad * 0.70f).normalized, brassRim, extraRim, RealLook.RustMetal, 0.16f);

                    // Recessed darker antique brass coin field disc.
                    AddCraftedTri(verts, norms, cols, extras, surfUvs, tris,
                        new Vector3(0f, yField, 0f),
                        new Vector3(ca1 * rimInR, yField, sa1 * rimInR),
                        new Vector3(ca0 * rimInR, yField, sa0 * rimInR),
                        faceN, brassField, extraField, RealLook.RustMetal, 0.22f);
                }

                // Raised embossed 8-pointed Baghdadi star medallion stamped in the recessed field!
                const int pts = 16;
                Vector3 starApex = new Vector3(0f, yBoss, 0f);
                for (int k = 0; k < pts; k++)
                {
                    float a0 = (k / (float)pts) * Mathf.PI * 2f;
                    float a1 = ((k + 1) / (float)pts) * Mathf.PI * 2f;
                    float r0 = (k & 1) == 0 ? 0.235f : 0.118f;
                    float r1 = ((k + 1) & 1) == 0 ? 0.235f : 0.118f;

                    Vector3 p0Top = new Vector3(Mathf.Cos(a0) * r0, yEmboss, Mathf.Sin(a0) * r0);
                    Vector3 p1Top = new Vector3(Mathf.Cos(a1) * r1, yEmboss, Mathf.Sin(a1) * r1);
                    Vector3 p0Bot = new Vector3(Mathf.Cos(a0) * (r0 + 0.012f), yField, Mathf.Sin(a0) * (r0 + 0.012f));
                    Vector3 p1Bot = new Vector3(Mathf.Cos(a1) * (r1 + 0.012f), yField, Mathf.Sin(a1) * (r1 + 0.012f));

                    // Faceted star roof catching sunlight as the coin spins.
                    AddCraftedTri(verts, norms, cols, extras, surfUvs, tris,
                        starApex, p1Top, p0Top, faceN, brassBright, extraBright, RealLook.RustMetal, 0.12f);

                    // Stamped side wall of the star relief.
                    Vector3 edgeOut = new Vector3(p0Top.x + p1Top.x, 0f, p0Top.z + p1Top.z);
                    if (edgeOut.sqrMagnitude < 1e-6f) edgeOut = Vector3.right;
                    AddCraftedQuad(verts, norms, cols, extras, surfUvs, tris,
                        p0Bot, p0Top, p1Top, p1Bot, (edgeOut.normalized + faceN * 0.35f).normalized,
                        brassRim, extraRim, RealLook.RustMetal, 0.14f);
                }
            }

            var mesh = new Mesh { name = "Real_BrassCoin" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetUVs(0, extras);
            mesh.SetUVs(1, surfUvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddCraftedTri(List<Vector3> verts, List<Vector3> norms, List<Color32> cols,
                                  List<Vector4> extras, List<Vector4> surfUvs, List<int> tris,
                                  Vector3 p0, Vector3 p1, Vector3 p2, Vector3 outwardHint,
                                  Color32 col, Vector4 extra, int photoId, float photoStr)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, outwardHint) < 0f)
            {
                Vector3 tmp = p1; p1 = p2; p2 = tmp;
                n = -n;
            }
            n.Normalize();

            Vector3 refAx = Mathf.Abs(n.y) > 0.85f ? Vector3.right : Vector3.up;
            Vector3 uAx = Vector3.Cross(refAx, n).normalized;
            Vector3 vAx = Vector3.Cross(n, uAx).normalized;

            int idx = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(p2);
            norms.Add(n); norms.Add(n); norms.Add(n);
            cols.Add(col); cols.Add(col); cols.Add(col);
            extras.Add(extra); extras.Add(extra); extras.Add(extra);
            surfUvs.Add(new Vector4(Vector3.Dot(p0, uAx) * 2.2f, Vector3.Dot(p0, vAx) * 2.2f, photoId, photoStr));
            surfUvs.Add(new Vector4(Vector3.Dot(p1, uAx) * 2.2f, Vector3.Dot(p1, vAx) * 2.2f, photoId, photoStr));
            surfUvs.Add(new Vector4(Vector3.Dot(p2, uAx) * 2.2f, Vector3.Dot(p2, vAx) * 2.2f, photoId, photoStr));
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
        }

        static void AddCraftedQuad(List<Vector3> verts, List<Vector3> norms, List<Color32> cols,
                                   List<Vector4> extras, List<Vector4> surfUvs, List<int> tris,
                                   Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outwardHint,
                                   Color32 col, Vector4 extra, int photoId, float photoStr)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(p2 - p0, p3 - p0);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, outwardHint) < 0f)
            {
                Vector3 tmp = p1; p1 = p3; p3 = tmp;
                n = -n;
            }
            n.Normalize();

            Vector3 refAx = Mathf.Abs(n.y) > 0.85f ? Vector3.right : Vector3.up;
            Vector3 uAx = Vector3.Cross(refAx, n).normalized;
            Vector3 vAx = Vector3.Cross(n, uAx).normalized;

            int idx = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(p2); verts.Add(p3);
            norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
            cols.Add(col); cols.Add(col); cols.Add(col); cols.Add(col);
            extras.Add(extra); extras.Add(extra); extras.Add(extra); extras.Add(extra);
            surfUvs.Add(new Vector4(Vector3.Dot(p0, uAx) * 2.2f, Vector3.Dot(p0, vAx) * 2.2f, photoId, photoStr));
            surfUvs.Add(new Vector4(Vector3.Dot(p1, uAx) * 2.2f, Vector3.Dot(p1, vAx) * 2.2f, photoId, photoStr));
            surfUvs.Add(new Vector4(Vector3.Dot(p2, uAx) * 2.2f, Vector3.Dot(p2, vAx) * 2.2f, photoId, photoStr));
            surfUvs.Add(new Vector4(Vector3.Dot(p3, uAx) * 2.2f, Vector3.Dot(p3, vAx) * 2.2f, photoId, photoStr));
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }
    }
}
