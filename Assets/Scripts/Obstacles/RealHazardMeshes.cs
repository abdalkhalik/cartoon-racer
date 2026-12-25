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
            Pools.Clear();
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

        /// <summary>TEXCOORD1 of still water: id 200 makes Crafted.shader mirror the sky in full.</summary>
        static readonly Vector4 WaterMirror = new Vector4(0f, 0f, 200f, 0f);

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
            string cacheKey = key.EndsWith("|R", StringComparison.Ordinal) ? key : (key + "|R");
            Mesh mesh;
            if (Cache.TryGetValue(cacheKey, out mesh) && mesh != null)
                return mesh;
            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "RealHazard_" + cacheKey;
                Cache[cacheKey] = mesh;
            }
            return mesh;
        }

        struct ThemeSurfaces
        {
            public int Rock;
            public int Wood;
            public int Metal;
            public int PaintMetal;
            public int Ground;
            public int Dirt;
            public int Wall;
            public int Accent;
            public bool UseWoodPost;
            public Color FootTint;
        }

        static ThemeSurfaces SurfacesFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.SunnyMeadow:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.MossyRock, Wood = RealLook.Bark, Metal = RealLook.RustMetal,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.Grass, Dirt = RealLook.DirtRoad,
                        Wall = RealLook.Plaster, Accent = RealLook.RedBrick, UseWoodPost = true,
                        FootTint = new Color(0.32f, 0.27f, 0.19f)
                    };
                case TrackTheme.Farm:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.MossyRock, Wood = RealLook.Bark, Metal = RealLook.Corrugated,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.Soil, Dirt = RealLook.DirtRoad,
                        Wall = RealLook.RedBrick, Accent = RealLook.Thatch, UseWoodPost = true,
                        FootTint = new Color(0.30f, 0.23f, 0.16f)
                    };
                case TrackTheme.Forest:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.MossyRock, Wood = RealLook.PineBark, Metal = RealLook.RustMetal,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.ForestFloor, Dirt = RealLook.Soil,
                        Wall = RealLook.Planks, Accent = RealLook.Bark, UseWoodPost = true,
                        FootTint = new Color(0.26f, 0.22f, 0.16f)
                    };
                case TrackTheme.Swamp:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.MossyRock, Wood = RealLook.Bark, Metal = RealLook.Corrugated,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.Mud, Dirt = RealLook.Mud,
                        Wall = RealLook.Planks, Accent = RealLook.ForestFloor, UseWoodPost = true,
                        FootTint = new Color(0.22f, 0.20f, 0.13f)
                    };
                case TrackTheme.Dunes:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.Sandstone, Wood = RealLook.PalmBark, Metal = RealLook.RustMetal,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.DuneSand, Dirt = RealLook.SandyGround,
                        Wall = RealLook.Plaster, Accent = RealLook.YellowBrick, UseWoodPost = true,
                        FootTint = new Color(0.58f, 0.49f, 0.34f)
                    };
                case TrackTheme.Beach:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.MossyRock, Wood = RealLook.PalmBark, Metal = RealLook.RustMetal,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.BeachSand, Dirt = RealLook.SandyGround,
                        Wall = RealLook.Plaster, Accent = RealLook.Thatch, UseWoodPost = true,
                        FootTint = new Color(0.56f, 0.51f, 0.38f)
                    };
                case TrackTheme.Mesa:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.RedRock, Wood = RealLook.Bark, Metal = RealLook.Corrugated,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.CrackedEarth, Dirt = RealLook.StonyDirt,
                        Wall = RealLook.Cliff, Accent = RealLook.Sandstone, UseWoodPost = true,
                        FootTint = new Color(0.49f, 0.32f, 0.22f)
                    };
                case TrackTheme.Volcano:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.Rock, Wood = RealLook.Bark, Metal = RealLook.TreadPlate,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.BurntGround, Dirt = RealLook.Rubble,
                        Wall = RealLook.Rock, Accent = RealLook.Cliff, UseWoodPost = false,
                        FootTint = new Color(0.20f, 0.18f, 0.18f)
                    };
                case TrackTheme.Glacier:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.Ice, Wood = RealLook.PineBark, Metal = RealLook.Corrugated,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.Snow, Dirt = RealLook.PatchySnow,
                        Wall = RealLook.Plaster, Accent = RealLook.Rock, UseWoodPost = true,
                        FootTint = new Color(0.68f, 0.74f, 0.80f)
                    };
                case TrackTheme.Mine:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.Rock, Wood = RealLook.Bark, Metal = RealLook.TreadPlate,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.Rubble, Dirt = RealLook.StonyDirt,
                        Wall = RealLook.Cliff, Accent = RealLook.ConcreteFloor, UseWoodPost = false,
                        FootTint = new Color(0.27f, 0.27f, 0.30f)
                    };
                case TrackTheme.RobotFactory:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.ConcreteFloor, Wood = RealLook.Planks, Metal = RealLook.TreadPlate,
                        PaintMetal = RealLook.PaintedSteel, Ground = RealLook.RubberTile, Dirt = RealLook.ConcreteFloor,
                        Wall = RealLook.Corrugated, Accent = RealLook.PaintedSteel, UseWoodPost = false,
                        FootTint = new Color(0.26f, 0.27f, 0.28f)
                    };
                case TrackTheme.NeonCity:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.ConcreteFloor, Wood = RealLook.Planks, Metal = RealLook.TreadPlate,
                        PaintMetal = RealLook.PaintedSteel, Ground = RealLook.SmoothAsphalt, Dirt = RealLook.ConcreteFloor,
                        Wall = RealLook.StainedWall, Accent = RealLook.PaintedSteel, UseWoodPost = false,
                        FootTint = new Color(0.20f, 0.22f, 0.26f)
                    };
                case TrackTheme.CandyCanyon:
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.Biscuit, Wood = RealLook.Wafer, Metal = RealLook.Chocolate,
                        PaintMetal = RealLook.Biscuit, Ground = RealLook.Sugar, Dirt = RealLook.Biscuit,
                        Wall = RealLook.Sponge, Accent = RealLook.Icing, UseWoodPost = true,
                        FootTint = new Color(0.46f, 0.34f, 0.22f)
                    };
                default: // Riverside
                    return new ThemeSurfaces
                    {
                        Rock = RealLook.StoneBlock, Wood = RealLook.Planks, Metal = RealLook.RustMetal,
                        PaintMetal = RealLook.RustMetal, Ground = RealLook.SandyGround, Dirt = RealLook.SandyGround,
                        Wall = RealLook.WornPlaster, Accent = RealLook.YellowBrick, UseWoodPost = false,
                        FootTint = new Color(0.46f, 0.41f, 0.33f)
                    };
            }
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

        /// <summary>True inside the outline of a puddle (rim included), in the puddle's own metres.</summary>
        internal static bool InsidePuddle(float x, float z, int variant)
        {
            float u = x / 3.06f, w = z / 2.40f;
            float lobe = PuddleLobe(Mathf.Atan2(w, u), Mod(variant, 3));
            return u * u + w * w < lobe * lobe;
        }

        struct Pool { public Vector3 At; public Quaternion Back; public int Variant; }
        static readonly List<Pool> Pools = new List<Pool>(16);

        /// <summary>Forgets the puddles of the last level.</summary>
        internal static void ClearPools() { Pools.Clear(); }

        /// <summary>Remembers where a puddle lies, for <see cref="OverPool"/>.</summary>
        internal static void AddPool(Vector3 at, Quaternion turn, int variant)
        {
            Pools.Add(new Pool { At = at, Back = Quaternion.Inverse(turn), Variant = variant });
        }

        /// <summary>True when a point of the road lies under a puddle: a tyre leaves no mark on water.</summary>
        public static bool OverPool(Vector3 p)
        {
            for (int i = 0; i < Pools.Count; i++)
            {
                Pool pool = Pools[i];
                float dx = p.x - pool.At.x, dz = p.z - pool.At.z;
                if (dx * dx + dz * dz > 16f || Mathf.Abs(p.y - pool.At.y) > 1.5f) continue;
                Vector3 l = pool.Back * new Vector3(dx, 0f, dz);
                if (InsidePuddle(l.x, l.z, pool.Variant)) return true;
            }
            return false;
        }

        /// <summary>Flat water with five rings, so <c>ObstacleManager.LayOnRoad</c> can lay it over a bend in the road.</summary>
        static Mesh WaterSheet(string name, int segs, int v, float outerRx, float outerRz, float inset, float waterY,
                               Color32 waterCol, Color32 edgeCol, float metal)
        {
            float[] ringAt = { 0.22f, 0.44f, 0.64f, 0.83f, 1.0f };
            int rings = ringAt.Length;
            int vertCount = 1 + segs * rings;
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var cols = new Color32[vertCount];
            var extras = new Vector4[vertCount];
            var surfUvs = new Vector4[vertCount];
            var tris = new int[segs * 3 + segs * 6 * (rings - 1)];

            // TEXCOORD0 = (metallic, paintMask, vertAO, glow); TEXCOORD1 = still water mirror.
            Vector4 waterExtra = new Vector4(metal, 0f, 1f, 0f);
            verts[0] = new Vector3(0f, waterY + 0.0015f, 0f);
            norms[0] = Vector3.up;
            cols[0] = waterCol;
            extras[0] = waterExtra;
            surfUvs[0] = WaterMirror;

            for (int s = 0; s < segs; s++)
            {
                float a = (s / (float)segs) * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                float lobe = PuddleLobe(a, v);
                float rx = Mathf.Max(0.4f, outerRx * lobe - inset);
                float rz = Mathf.Max(0.4f, outerRz * lobe - inset);
                // Very subtle calm surface ripple normal tilt so reflections look alive.
                float ripX = 0.008f * Mathf.Sin(a * 4f + v * 1.4f);
                float ripZ = 0.008f * Mathf.Cos(a * 3f - v * 1.1f);

                for (int r = 0; r < rings; r++)
                {
                    int i = 1 + r * segs + s;
                    float k = ringAt[r];
                    float rim = Mathf.Clamp01((k - 0.64f) / 0.36f);
                    verts[i] = new Vector3(ca * rx * k, waterY + 0.001f - 0.003f * rim, sa * rz * k);
                    norms[i] = new Vector3(ca * 0.08f * rim + ripX, 1f, sa * 0.08f * rim + ripZ).normalized;
                    cols[i] = Color32.Lerp(waterCol, edgeCol, rim);
                    extras[i] = waterExtra;
                    surfUvs[i] = WaterMirror;
                }
            }

            int t = 0;
            for (int s = 0; s < segs; s++)
            {
                int sn = (s + 1) % segs;
                tris[t++] = 0; tris[t++] = 1 + sn; tris[t++] = 1 + s;
                for (int r = 0; r < rings - 1; r++)
                {
                    int i0 = 1 + r * segs, i1 = i0 + segs;
                    tris[t++] = i0 + s; tris[t++] = i0 + sn; tris[t++] = i1 + sn;
                    tris[t++] = i0 + s; tris[t++] = i1 + sn; tris[t++] = i1 + s;
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors32 = cols;
            mesh.SetUVs(0, extras);
            mesh.SetUVs(1, surfUvs);
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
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

                Color mudDryOuter = new Color(0.56f, 0.470f, 0.350f);
                Color mudCrest    = new Color(0.46f, 0.380f, 0.280f);
                Color mudWetBank  = new Color(0.36f, 0.295f, 0.215f);
                Color mudRutDark  = new Color(0.31f, 0.250f, 0.180f);
                Color mudBasin    = new Color(0.29f, 0.235f, 0.170f);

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
                        shades[r, s] = r <= 1 ? 0.18f : (rutTrough > 0.25f ? 0.24f : (r == 4 ? 0.02f : 0.10f));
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
                b.SurfaceShade = 0.08f;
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

                // Wet mud seen through the water (sRGB) and linear smoothness 0.95 packed in Color32.
                Color32 waterCol = new Color32(
                    (byte)Mathf.RoundToInt(0.27f * 255f),
                    (byte)Mathf.RoundToInt(0.22f * 255f),
                    (byte)Mathf.RoundToInt(0.155f * 255f),
                    (byte)Mathf.RoundToInt(0.95f * 255f));
                // Slightly shallower edge still brown-grey, smoothness 0.95.
                Color32 edgeCol = new Color32(
                    (byte)Mathf.RoundToInt(0.30f * 255f),
                    (byte)Mathf.RoundToInt(0.245f * 255f),
                    (byte)Mathf.RoundToInt(0.175f * 255f),
                    (byte)Mathf.RoundToInt(0.95f * 255f));

                return WaterSheet("Real_PuddleWater_" + v, segs, v, outerRx, outerRz, waterInset, waterY, waterCol, edgeCol, 0f);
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
            // An arrow painted across the planks: every plank carries its own piece, broken only by the gaps,
            // thinner where the tyres run and with a few chips.
            float hw = width * 0.5f;
            float apexZ = centerZ + depth * 0.5f;
            float band = stroke * 1.55f;
            const float pitch = 7.0f / 18f;
            int first = Mathf.FloorToInt((centerZ - depth * 0.5f - band + 3.5f) / pitch);
            int last = Mathf.FloorToInt((apexZ + 3.5f) / pitch);
            for (int p = first; p <= last; p++)
            {
                float z0 = -3.5f + p * pitch + 0.014f, z1 = -3.5f + (p + 1) * pitch - 0.014f;
                for (int arm = -1; arm <= 1; arm += 2)
                {
                    const int pieces = 3;
                    for (int k = 0; k < pieces; k++)
                    {
                        float u0 = k / (float)pieces, u1 = (k + 1) / (float)pieces;
                        float chip = SceneryNoise.Hash(seed + arm * 19 + p * 5, k, 13);
                        float za = z0, zb = z1;
                        if (chip < 0.16f) za = Mathf.Lerp(z0, z1, 0.25f + chip * 1.5f);
                        else if (chip > 0.86f) zb = Mathf.Lerp(z0, z1, 0.45f);
                        float a0 = ArrowX(apexZ - band - za, hw, depth), a1 = ArrowX(apexZ - za, hw, depth);
                        float b0 = ArrowX(apexZ - band - zb, hw, depth), b1 = ArrowX(apexZ - zb, hw, depth);
                        float x0 = Mathf.Lerp(a0, a1, u0), x1 = Mathf.Lerp(a0, a1, u1);
                        float x2 = Mathf.Lerp(b0, b1, u1), x3 = Mathf.Lerp(b0, b1, u0);
                        if (x1 - x0 < 0.01f && x2 - x3 < 0.01f) continue;

                        float mid = (x0 + x1 + x2 + x3) * 0.25f;
                        float tyre = 1f - Mathf.Clamp01(Mathf.Abs(mid - 0.95f) / 0.55f);
                        float keep = 0.92f - 0.30f * tyre - 0.16f * SceneryNoise.Hash(seed, p * 3 + k, 79);
                        Color pc = Color.Lerp(new Color(0.42f, 0.37f, 0.30f), paintCol, keep);
                        AddOrientedQuad(b, toGo(new Vector3(arm * x0, 0.604f, za)), toGo(new Vector3(arm * x1, 0.604f, za)),
                            toGo(new Vector3(arm * x2, 0.604f, zb)), toGo(new Vector3(arm * x3, 0.604f, zb)), pc, pc, pc, pc, qSlab * Vector3.up);
                    }
                }
            }
        }

        static float ArrowX(float down, float halfWidth, float depth)
        {
            return Mathf.Clamp(down / depth * halfWidth, 0f, halfWidth);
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
                // Subtle dusty sand rim clinging around the base perimeter. It ends above the underside of the rubber,
                // which shows when the cone is knocked over.
                b.Surface = RealLook.SandyGround;
                b.SurfaceTint = 0.45f;
                b.SurfaceShade = 0.28f;
                AddBox(b, new Vector3(0f, -0.531f, 0f), new Vector3(0.86f, 0.024f, 0.86f), dustyFoot, 0.08f);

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
            return CornerSign(TrackTheme.Riverside, turnRight);
        }

        public static Mesh CornerSign(TrackTheme theme, bool turnRight, bool forceLitBox = false)
        {
            bool litBox = forceLitBox || theme == TrackTheme.NeonCity;
            string key = "CornerSign_" + theme + "_" + (litBox ? "Lit_" : "") + (turnRight ? "R" : "L");
            return GetOrCreate(key, () => BuildRealMesh("Real_" + key, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                const float cy = 2.75f;
                const float R = 1.18f;
                const float zFront = 0.055f;
                const float zBack = -0.055f;

                Color yellowBot = litBox
                    ? new Color(0.24f, 0.25f, 0.28f, SignFaceAlpha)
                    : (theme == TrackTheme.CandyCanyon
                        ? new Color(0.76f, 0.62f, 0.34f, SignFaceAlpha)
                        : new Color(0.71f, 0.56f, 0.21f, SignFaceAlpha));
                Color yellowMid = litBox
                    ? new Color(0.28f, 0.29f, 0.33f, SignFaceAlpha)
                    : (theme == TrackTheme.CandyCanyon
                        ? new Color(0.82f, 0.68f, 0.38f, SignFaceAlpha)
                        : new Color(0.76f, 0.62f, 0.24f, SignFaceAlpha));
                Color yellowTop = litBox
                    ? new Color(0.32f, 0.33f, 0.37f, SignFaceAlpha)
                    : (theme == TrackTheme.CandyCanyon
                        ? new Color(0.86f, 0.74f, 0.44f, SignFaceAlpha)
                        : new Color(0.80f, 0.66f, 0.28f, SignFaceAlpha));

                Color arrowInk  = new Color(0.10f, 0.10f, 0.11f, SignFaceAlpha);
                Color arrowSide = new Color(0.07f, 0.07f, 0.08f, SignFaceAlpha);
                Color ironBack  = new Color(0.36f, 0.36f, 0.35f, 1f);
                Color ironRim   = new Color(0.26f, 0.24f, 0.22f, 1f);
                Color boltSteel = new Color(0.44f, 0.43f, 0.41f, SignFaceAlpha);
                Color rustChip  = new Color(0.32f, 0.22f, 0.16f, SignFaceAlpha);
                Color postBase  = ts.UseWoodPost
                    ? (theme == TrackTheme.CandyCanyon ? new Color(0.56f, 0.42f, 0.26f) : new Color(0.42f, 0.33f, 0.22f))
                    : new Color(0.34f, 0.35f, 0.35f);
                Color footCol   = ts.FootTint;

                // 1. Theme-appropriate post (wooden timber for rural/natural worlds, steel for urban/industrial/riverside)
                //    with a visibly muddy/dusty/snowy lower foot & bolted rear mounting brackets.
                b.Surface = ts.UseWoodPost ? RealLook.Planks : ts.PaintMetal;
                b.SurfaceTint = ts.UseWoodPost ? 0.46f : 0.26f;
                b.SurfaceTurn = ts.UseWoodPost;
                b.SurfaceShade = 0.22f;
                if (ts.UseWoodPost)
                {
                    AddBox(b, new Vector3(0f, 1.56f, -0.150f), new Vector3(0.155f, 3.12f, 0.155f), postBase, 0.16f, postBase, footCol);
                    AddBox(b, new Vector3(0f, -0.78f, -0.150f), new Vector3(0.165f, 1.64f, 0.165f), footCol, 0.14f);
                }
                else
                {
                    AddCylinder(b, new Vector3(0f, 1.56f, -0.145f), 0.086f, 0.078f, 3.12f, 8, 1, postBase, postBase);
                    AddCylinder(b, new Vector3(0f, -0.78f, -0.145f), 0.094f, 0.088f, 1.64f, 8, 1, footCol, footCol);
                }

                // Muddy / dusty / snowy splash collar wrapping the base of the post (y = -0.05..0.52).
                b.Surface = ts.Dirt;
                b.SurfaceTint = 0.42f;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.36f;
                AddCylinder(b, new Vector3(0f, 0.22f, -0.148f), 0.135f, 0.096f, 0.56f, 8, 1, footCol, footCol);

                // Rear steel mounting brackets & U-bolt collars clamping post to plate.
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.18f;
                AddBox(b, new Vector3(0f, 2.18f, -0.105f), new Vector3(0.28f, 0.12f, 0.11f), ironRim, 0.12f);
                AddBox(b, new Vector3(0f, 2.94f, -0.105f), new Vector3(0.28f, 0.12f, 0.11f), ironRim, 0.12f);
                AddBox(b, new Vector3(0f, 2.18f, -0.155f), new Vector3(0.22f, 0.06f, 0.17f), ironBack, 0.10f);
                AddBox(b, new Vector3(0f, 2.94f, -0.155f), new Vector3(0.22f, 0.06f, 0.17f), ironBack, 0.10f);

                // 2. Diamond painted sheet-steel plate (or deep hooded lightbox housing for NeonCity).
                float zB = litBox ? -0.14f : zBack;
                Vector3 fTop  = new Vector3(0f, cy + R, zFront);
                Vector3 fPosX = new Vector3(R, cy, zFront);
                Vector3 fBot  = new Vector3(0f, cy - R, zFront);
                Vector3 fNegX = new Vector3(-R, cy, zFront);

                Vector3 bTop  = new Vector3(0f, cy + R, zB);
                Vector3 bPosX = new Vector3(R, cy, zB);
                Vector3 bBot  = new Vector3(0f, cy - R, zB);
                Vector3 bNegX = new Vector3(-R, cy, zB);

                b.Surface = ts.PaintMetal;
                b.SurfaceTint = litBox ? 0.24f : 0.14f;
                b.SurfaceShade = 0.05f;
                AddOrientedQuad(b, fBot, fPosX, fTop, fNegX, yellowBot, yellowMid, yellowTop, yellowMid, Vector3.forward);

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.28f;
                b.SurfaceShade = 0.18f;
                AddOrientedQuad(b, bBot, bNegX, bTop, bPosX, ironBack, ironBack, Palette.Lighter(ironBack, 0.06f), ironBack, Vector3.back);
                AddOrientedQuad(b, fTop, fPosX, bPosX, bTop, ironRim, ironRim, ironRim, ironRim, new Vector3(1f, 1f, 0f));
                AddOrientedQuad(b, fPosX, fBot, bBot, bPosX, ironRim, ironRim, ironRim, ironRim, new Vector3(1f, -1f, 0f));
                AddOrientedQuad(b, fBot, fNegX, bNegX, bBot, ironRim, ironRim, ironRim, ironRim, new Vector3(-1f, -1f, 0f));
                AddOrientedQuad(b, fNegX, fTop, bTop, bNegX, ironRim, ironRim, ironRim, ironRim, new Vector3(-1f, 1f, 0f));

                if (litBox)
                {
                    // Bolted steel visor hood framing the lit night panel so it reads like real roadworks hardware.
                    Vector3 hTop  = new Vector3(0f, cy + R + 0.04f, zFront + 0.15f);
                    Vector3 hPosX = new Vector3(R + 0.04f, cy, zFront + 0.13f);
                    Vector3 hNegX = new Vector3(-(R + 0.04f), cy, zFront + 0.13f);
                    AddOrientedQuad(b, fTop, fPosX, hPosX, hTop, ironRim, ironRim, ironRim, ironRim, new Vector3(1f, 1f, 0f));
                    AddOrientedQuad(b, fNegX, fTop, hTop, hNegX, ironRim, ironRim, ironRim, ironRim, new Vector3(-1f, 1f, 0f));
                }

                // Chipped paint patches exposing worn metal along diamond corners and lower edge.
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.08f;
                float zChip = zFront + 0.005f;
                AddOrientedTri(b,
                    new Vector3(0f, cy - R + 0.02f, zChip),
                    new Vector3(0.18f, cy - R + 0.20f, zChip),
                    new Vector3(-0.15f, cy - R + 0.17f, zChip),
                    rustChip, rustChip, rustChip, Vector3.forward);
                AddOrientedTri(b,
                    new Vector3(R - 0.02f, cy, zChip),
                    new Vector3(R - 0.16f, cy + 0.14f, zChip),
                    new Vector3(R - 0.16f, cy - 0.13f, zChip),
                    rustChip, rustChip, rustChip, Vector3.forward);
                AddOrientedTri(b,
                    new Vector3(-R + 0.03f, cy + 0.01f, zChip),
                    new Vector3(-R + 0.14f, cy - 0.11f, zChip),
                    new Vector3(-R + 0.15f, cy + 0.10f, zChip),
                    rustChip, rustChip, rustChip, Vector3.forward);

                // 4 visible hex bolts & screw-head washers fastening the steel sign plate to its brackets.
                Vector2[] boltPts =
                {
                    new Vector2( 0.00f, cy + 0.72f),
                    new Vector2( 0.00f, cy - 0.72f),
                    new Vector2(-0.56f, cy + 0.00f),
                    new Vector2( 0.56f, cy + 0.00f)
                };
                for (int bi = 0; bi < boltPts.Length; bi++)
                {
                    Vector3 bp = new Vector3(boltPts[bi].x, boltPts[bi].y, zFront + 0.016f);
                    AddCylinder(b, bp, 0.044f, 0.038f, 0.032f, 6, 2, boltSteel, boltSteel);
                }

                // 3. Raised charcoal inset diamond border.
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

                if (!litBox)
                {
                    // 4. Clear bent corner arrow + bold directional chevron accent on the painted steel face.
                    float s = turnRight ? -1f : 1f;
                    const float zArrow = zFront + 0.023f;
                    AddCornerArrowRelief(b, cy, s, zFront, zArrow, arrowInk, arrowSide);
                }
                b.SurfaceShade = 0f;
            }));
        }

        /// <summary>
        /// Backlit glowing chevron &amp; bent-arrow panel for NeonCity and Neon Moto GP night corner signs.
        /// Rendered with <see cref="RealLook.Glow(Color, float)"/>.
        /// </summary>
        public static Mesh CornerSignLitPanel(bool turnRight)
        {
            string key = turnRight ? "CornerSignLitPanel_R" : "CornerSignLitPanel_L";
            return GetOrCreate(key, () => BuildRealMesh("Real_" + key, b =>
            {
                b.Surface = RealLook.None;
                const float cy = 2.75f;
                const float zBase = 0.062f;
                const float zTop = 0.084f;
                float s = turnRight ? -1f : 1f;
                Color c = Color.white;
                AddCornerArrowRelief(b, cy, s, zBase, zTop, c, c);

                // Luminous thin inner diamond rim accent for long-range night readability.
                const float rA = 0.91f;
                const float rB = 0.85f;
                Vector2[] oR = { new Vector2(0f, cy + rA), new Vector2(rA, cy), new Vector2(0f, cy - rA), new Vector2(-rA, cy) };
                Vector2[] iR = { new Vector2(0f, cy + rB), new Vector2(rB, cy), new Vector2(0f, cy - rB), new Vector2(-rB, cy) };
                for (int e = 0; e < 4; e++)
                {
                    int en = (e + 1) % 4;
                    AddRaisedFrontQuad(b, oR[e], oR[en], iR[en], iR[e], zBase, zBase + 0.012f, c, c);
                }
            }));
        }

        static void AddCornerArrowRelief(SceneryMeshBuilder b, float cy, float s, float zBase, float zTop,
                                         Color faceCol, Color sideCol)
        {
            AddRaisedFrontQuad(b,
                new Vector2(-0.30f * s, cy - 0.52f), new Vector2(-0.06f * s, cy - 0.52f),
                new Vector2(-0.06f * s, cy + 0.06f), new Vector2(-0.30f * s, cy + 0.06f),
                zBase, zTop, faceCol, sideCol);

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
                AddRaisedFrontTri(b, pivot, arc[k], arc[k + 1], zBase, zTop, faceCol, sideCol);

            AddRaisedFrontQuad(b,
                new Vector2(-0.06f * s, cy + 0.06f), new Vector2(0.22f * s, cy + 0.06f),
                new Vector2( 0.22f * s, cy + 0.30f), new Vector2(-0.06f * s, cy + 0.30f),
                zBase, zTop, faceCol, sideCol);

            AddRaisedFrontTri(b,
                new Vector2(0.18f * s, cy - 0.12f), new Vector2(0.68f * s, cy + 0.18f),
                new Vector2(0.18f * s, cy + 0.48f), zBase, zTop, faceCol, sideCol);

            // Secondary sharp directional chevron tucked below the turn arm for quick high-speed reading.
            float chevX0 = 0.06f * s;
            float chevX1 = 0.24f * s;
            float chevTip = 0.48f * s;
            AddRaisedFrontQuad(b,
                new Vector2(chevX0, cy - 0.48f), new Vector2(chevX1, cy - 0.48f),
                new Vector2(chevTip, cy - 0.28f), new Vector2(chevTip - 0.18f * s, cy - 0.28f),
                zBase, zTop, faceCol, sideCol);
            AddRaisedFrontQuad(b,
                new Vector2(chevTip - 0.18f * s, cy - 0.28f), new Vector2(chevTip, cy - 0.28f),
                new Vector2(chevX1, cy - 0.08f), new Vector2(chevX0, cy - 0.08f),
                zBase, zTop, faceCol, sideCol);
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

        /// <summary>The same coin with a little light of its own, more of it in the dark worlds.</summary>
        public static Mesh BrassCoin(TrackTheme theme)
        {
            bool dark = theme == TrackTheme.Mine || theme == TrackTheme.NeonCity;
            return GetOrCreate(dark ? "BrassCoin_dark" : "BrassCoin_day", () =>
            {
                Mesh m = BuildBrassCoinMesh();
                var extra = new List<Vector4>();
                m.GetUVs(0, extra);
                for (int i = 0; i < extra.Count; i++)
                {
                    Vector4 v = extra[i];
                    v.w = dark ? 0.30f : 0.07f;
                    extra[i] = v;
                }
                m.SetUVs(0, extra);
                return m;
            });
        }

        /// <summary>Mystery box: yellow enamelled tin, brass straps and corners (the star is a separate glowing mesh).</summary>
        public static Mesh ItemBox()
        {
            return GetOrCreate("ItemBox", () => BuildRealMesh("Real_ItemBox", b =>
            {
                Color enamel = new Color(0.84f, 0.58f, 0.13f);
                Color strap = new Color(0.55f, 0.38f, 0.14f);
                Color corner = new Color(0.70f, 0.52f, 0.22f);
                b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.10f; b.SurfaceShade = 0.05f;
                AddBevelBox(b, Vector3.zero, new Vector3(1.30f, 1.30f, 1.30f), 0.05f, enamel, 0.10f);
                b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.14f; b.SurfaceShade = 0.08f;
                const float e = 0.625f;
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int t = -1; t <= 1; t += 2)
                    {
                        AddBox(b, new Vector3(0f, s * e, t * e), new Vector3(1.20f, 0.12f, 0.12f), strap, 0.12f);
                        AddBox(b, new Vector3(s * e, 0f, t * e), new Vector3(0.12f, 1.20f, 0.12f), strap, 0.12f);
                        AddBox(b, new Vector3(s * e, t * e, 0f), new Vector3(0.12f, 0.12f, 1.20f), strap, 0.12f);
                        for (int u = -1; u <= 1; u += 2)
                            AddBevelBox(b, new Vector3(s * 0.585f, t * 0.585f, u * 0.585f), new Vector3(0.25f, 0.25f, 0.25f), 0.035f, corner, 0.12f);
                    }
                }
                b.SurfaceShade = 0f;
            }));
        }

        /// <summary>
        /// What holds the hanging crate: a small patched balloon with four ropes, in the factory and the city a
        /// cargo drone. Origin is the middle of the crate. Only for the eye, no collider.
        /// </summary>
        public static Mesh CrateLifter(TrackTheme theme)
        {
            bool drone = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
            return GetOrCreate("CrateLifter_" + (drone ? "Drone" : theme == TrackTheme.CandyCanyon ? "Candy" : "Balloon"), () => BuildRealMesh("Real_CrateLifter", b =>
            {
                Color rope = new Color(0.50f, 0.41f, 0.28f);
                Color steel = new Color(0.26f, 0.28f, 0.31f);
                float knot = drone ? 3.25f : 3.55f;
                b.Surface = drone ? RealLook.RustMetal : RealLook.Thatch; b.SurfaceTint = 0.30f; b.SurfaceShade = 0.10f;
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        AddBeam(b, new Vector3(x * 1.24f, 1.36f, z * 1.24f), new Vector3(x * 0.16f, knot, z * 0.16f), 0.06f, 0.06f, drone ? steel : rope, 0.10f);

                if (drone)
                {
                    b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.18f;
                    AddBevelBox(b, new Vector3(0f, knot + 0.22f, 0f), new Vector3(1.10f, 0.42f, 1.50f), 0.10f, new Color(0.62f, 0.50f, 0.18f), 0.12f);
                    AddBevelBox(b, new Vector3(0f, knot + 0.48f, -0.10f), new Vector3(0.70f, 0.18f, 0.90f), 0.06f, steel, 0.12f);
                    for (int x = -1; x <= 1; x += 2)
                    {
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 hub = new Vector3(x * 1.45f, knot + 0.38f, z * 1.45f);
                            AddBeam(b, new Vector3(x * 0.40f, knot + 0.24f, z * 0.55f), hub, 0.13f, 0.11f, steel, 0.12f);
                            AddCylinder(b, hub, 0.12f, 0.10f, 0.26f, 10, 1, steel);
                            const int n = 18;
                            for (int k = 0; k < n; k++)
                            {
                                float a0 = k / (float)n * Mathf.PI * 2f, a1 = (k + 1) / (float)n * Mathf.PI * 2f;
                                AddBeam(b, hub + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 0.78f, hub + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * 0.78f, 0.05f, 0.17f, steel, 0.12f);
                            }
                            for (int k = 0; k < 3; k++)
                            {
                                float a = k / 3f * Mathf.PI * 2f + x + z * 0.4f;
                                AddBox(b, hub + new Vector3(Mathf.Cos(a), 0.10f / 0.36f, Mathf.Sin(a)) * 0.36f, new Vector3(0.70f, 0.015f, 0.09f),
                                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), new Color(0.12f, 0.12f, 0.13f), 0.05f);
                            }
                        }
                    }
                    b.SurfaceShade = 0f;
                    return;
                }

                // Balloon: ten cloth strips in two colours, bulging between the seams, one or two patches.
                bool candy = theme == TrackTheme.CandyCanyon;
                Color ca = candy ? new Color(0.88f, 0.52f, 0.60f) : new Color(0.60f, 0.21f, 0.16f);
                Color cb = candy ? new Color(0.90f, 0.86f, 0.80f) : new Color(0.80f, 0.73f, 0.58f);
                b.Surface = candy ? RealLook.Icing : RealLook.Plaster; b.SurfaceTint = 0.10f; b.SurfaceShade = 0.05f;
                AddCylinder(b, new Vector3(0f, knot + 0.08f, 0f), 0.24f, 0.20f, 0.18f, 10, 1, rope);
                const int gores = 10, across = 4, rings = 11;
                for (int g = 0; g < gores; g++)
                {
                    Color c = (g & 1) == 0 ? ca : cb;
                    var v = new Vector3[(across + 1) * (rings + 1)];
                    var col = new Color[v.Length];
                    var tri = new int[across * rings * 6];
                    for (int r = 0; r <= rings; r++)
                    {
                        float t = r / (float)rings;
                        // Drop shape: narrow mouth at the ropes, widest above the middle.
                        float ang = Mathf.Lerp(-1.32f, Mathf.PI * 0.5f, t);
                        float rad = 1.62f * Mathf.Cos(ang) * (ang < 0f ? Mathf.Lerp(0.80f, 1f, 1f + ang / 1.32f) : 1f);
                        float y = knot + 2.05f + 1.80f * Mathf.Sin(ang) * (ang < 0f ? 1.08f : 0.92f);
                        for (int k = 0; k <= across; k++)
                        {
                            float w = k / (float)across;
                            float a = (g + w) / gores * Mathf.PI * 2f;
                            float bulge = 1f + 0.045f * Mathf.Sin(w * Mathf.PI) * Mathf.Cos(ang);
                            int i = r * (across + 1) + k;
                            v[i] = new Vector3(Mathf.Cos(a) * rad * bulge, y, Mathf.Sin(a) * rad * bulge);
                            float worn = 0.90f + 0.12f * SceneryNoise.Hash(g * 7 + r, k, 19) - (w < 0.05f || w > 0.95f ? 0.16f : 0f) - (1f - t) * 0.12f;
                            col[i] = new Color(c.r * worn, c.g * worn, c.b * worn, 1f);
                        }
                    }
                    int q = 0;
                    for (int r = 0; r < rings; r++)
                    {
                        for (int k = 0; k < across; k++)
                        {
                            int i = r * (across + 1) + k;
                            tri[q++] = i; tri[q++] = i + across + 1; tri[q++] = i + across + 2;
                            tri[q++] = i; tri[q++] = i + across + 2; tri[q++] = i + 1;
                        }
                    }
                    b.AddSmoothIndexed(v, col, tri);
                }
                b.SurfaceShade = 0f;
            }));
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

            const int segs = 18;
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

                    // Raised rim, a little lower at its outer edge.
                    AddCraftedQuad(verts, norms, cols, extras, surfUvs, tris,
                        new Vector3(ca0 * r0, yEdge, sa0 * r0),
                        new Vector3(ca0 * rimMidR, yRimTop, sa0 * rimMidR),
                        new Vector3(ca1 * rimMidR, yRimTop, sa1 * rimMidR),
                        new Vector3(ca1 * r1, yEdge, sa1 * r1),
                        (faceN + rad * 0.2f).normalized, brassBright, extraBright, RealLook.RustMetal, 0.14f);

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

                    Vector3 p0Top = new Vector3(Mathf.Cos(a0) * r0, yField + sy * 0.002f, Mathf.Sin(a0) * r0);
                    Vector3 p1Top = new Vector3(Mathf.Cos(a1) * r1, yField + sy * 0.002f, Mathf.Sin(a1) * r1);
                    // Faceted star roof catching sunlight as the coin spins.
                    AddCraftedTri(verts, norms, cols, extras, surfUvs, tris,
                        starApex, p1Top, p0Top, faceN, brassBright, extraBright, RealLook.RustMetal, 0.12f);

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

        // =====================================================================================
        //  PART 2 — ALL-WORLD THEMED REAL HAZARDS (LAND, WATER, PLANE)
        //  Every surface id is strictly from RealLook.LayersFor(def) for its world.
        // =====================================================================================

        public static void PuddleColors(TrackTheme theme, out Color splashCol, out Color32 trackCol, out bool isIce)
        {
            isIce = false;
            switch (theme)
            {
                case TrackTheme.Glacier:
                    isIce = true;
                    splashCol = new Color(0.82f, 0.90f, 0.96f, 0.84f);
                    trackCol = new Color32(158, 178, 196, 150);
                    break;
                case TrackTheme.RobotFactory:
                case TrackTheme.NeonCity:
                    splashCol = new Color(0.14f, 0.16f, 0.20f, 0.90f);
                    trackCol = new Color32(16, 17, 20, 195);
                    break;
                case TrackTheme.CandyCanyon:
                    splashCol = new Color(0.28f, 0.15f, 0.08f, 0.92f);
                    trackCol = new Color32(52, 26, 13, 190);
                    break;
                case TrackTheme.Volcano:
                    splashCol = new Color(0.22f, 0.20f, 0.20f, 0.88f);
                    trackCol = new Color32(28, 25, 25, 190);
                    break;
                case TrackTheme.Swamp:
                    splashCol = new Color(0.30f, 0.28f, 0.19f, 0.90f);
                    trackCol = new Color32(36, 33, 21, 190);
                    break;
                default:
                    splashCol = new Color(0.32f, 0.25f, 0.18f, 0.88f);
                    trackCol = new Color32(42, 33, 24, 185);
                    break;
            }
        }

        /// <summary>Colour of the dry road around a puddle (the tints of <c>RealRoad.GetRoadConfig</c>).</summary>
        static Color PuddleRoadColor(TrackTheme theme, bool dirtRoad)
        {
            switch (theme)
            {
                case TrackTheme.CandyCanyon:  return new Color(0.74f, 0.55f, 0.33f);
                case TrackTheme.RobotFactory: return new Color(0.44f, 0.45f, 0.46f);
                case TrackTheme.NeonCity:     return new Color(0.26f, 0.27f, 0.30f);
                case TrackTheme.Volcano:      return new Color(0.28f, 0.25f, 0.245f);
                case TrackTheme.Mesa:         return new Color(0.66f, 0.475f, 0.345f);
                case TrackTheme.Swamp:        return new Color(0.37f, 0.31f, 0.235f);
                case TrackTheme.Farm:         return new Color(0.63f, 0.52f, 0.37f);
                case TrackTheme.Forest:       return new Color(0.51f, 0.40f, 0.285f);
                case TrackTheme.Dunes:        return new Color(0.77f, 0.65f, 0.45f);
                case TrackTheme.Beach:        return new Color(0.71f, 0.62f, 0.48f);
                case TrackTheme.Mine:         return new Color(0.39f, 0.37f, 0.40f);
                default:                      return dirtRoad ? new Color(0.60f, 0.49f, 0.36f) : new Color(0.44f, 0.405f, 0.35f);
            }
        }

        static Color PuddleTone(Color road, float f)
        {
            return new Color(road.r * f, road.g * f, road.b * f, 1f);
        }

        public static Mesh PuddleMudRim(TrackTheme theme, int variant, bool dirtRoad = true)
        {
            if (theme == TrackTheme.Riverside) return PuddleMudRim(variant);
            int v = Mod(variant, 3);
            string name = theme + (dirtRoad ? "_" : "_a") + v;
            return GetOrCreate("PuddleMudRim_" + name, () => BuildRealMesh("Real_PuddleRim_" + name, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                Color outerCol, crestCol, wetCol, rutCol, basinCol;
                int rimSurf = ts.Dirt;

                if (theme == TrackTheme.Glacier)
                {
                    rimSurf = RealLook.Snow;
                    outerCol = new Color(0.78f, 0.84f, 0.90f);
                    crestCol = new Color(0.72f, 0.79f, 0.86f);
                    wetCol   = new Color(0.46f, 0.56f, 0.66f);
                    rutCol   = new Color(0.36f, 0.45f, 0.56f);
                    basinCol = new Color(0.26f, 0.35f, 0.44f);
                }
                else
                {
                    if (theme == TrackTheme.CandyCanyon) rimSurf = RealLook.Biscuit;
                    else if (theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity) rimSurf = RealLook.ConcreteFloor;
                    else if (theme == TrackTheme.Volcano) rimSurf = RealLook.BurntGround;
                    else if (theme == TrackTheme.Mesa) rimSurf = RealLook.StonyDirt;
                    else if (theme == TrackTheme.Swamp) rimSurf = RealLook.Mud;

                    // Damp ground: the road itself, darker the wetter it gets. A near-black rim looked like a sticker.
                    Color road = PuddleRoadColor(theme, dirtRoad);
                    outerCol = PuddleTone(road, 0.93f);
                    crestCol = PuddleTone(road, 0.78f);
                    wetCol   = PuddleTone(road, 0.60f);
                    rutCol   = PuddleTone(road, 0.54f);
                    basinCol = PuddleTone(road, 0.50f);
                    if (theme == TrackTheme.CandyCanyon)
                    {
                        // Biscuit soaked with chocolate.
                        wetCol   = new Color(0.36f, 0.21f, 0.12f);
                        rutCol   = new Color(0.29f, 0.16f, 0.09f);
                        basinCol = new Color(0.24f, 0.13f, 0.07f);
                    }
                }

                b.Surface = rimSurf;
                b.SurfaceTint = 0.24f;
                b.SurfaceTurn = false;

                const int segs = 36;
                const float outerRx = 3.06f;
                const float outerRz = 2.40f;
                float[] insetM = { 0.62f, 0.42f, 0.26f, 0.11f, 0.00f };
                float[] baseYs = { -0.005f, 0.004f, 0.015f, 0.013f, -0.006f };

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
                        float clod = 0.032f * Mathf.Sin(a * 7f + v * 1.9f);

                        float radX = Mathf.Max(0.4f, outerRx * lobe - insetM[r] + (r == 4 ? clod * 2f : clod));
                        float radZ = Mathf.Max(0.4f, outerRz * lobe - insetM[r] + (r == 4 ? clod * 2f : clod));
                        float x = ca * radX;
                        float z = sa * radZ;
                        float y = baseYs[r];

                        float rutD = Mathf.Min(Mathf.Abs(x + 0.88f), Mathf.Abs(x - 0.88f));
                        float alongMask = SmoothStep01(0.32f, 0.65f, Mathf.Abs(sa));
                        float rutTrough = (1f - SmoothStep01(0.06f, 0.17f, rutD)) * alongMask;
                        if (r >= 1 && r <= 3) y -= rutTrough * 0.010f;

                        Color col = r == 0 ? basinCol : (r == 1 ? wetCol : (r == 2 ? crestCol : (r == 3 ? Color.Lerp(crestCol, outerCol, 0.55f) : outerCol)));
                        float mot = 0.90f + 0.18f * SceneryNoise.Hash(v * 97 + r * 31, s, 17);
                        col = new Color(col.r * mot, col.g * mot, col.b * mot, 1f);
                        if (rutTrough > 0.05f) col = Color.Lerp(col, rutCol, rutTrough * 0.85f);

                        pts[r, s] = new Vector3(x, y, z);
                        cols[r, s] = col;
                        shades[r, s] = r <= 1 ? 0.18f : (rutTrough > 0.25f ? 0.24f : (r == 4 ? 0.02f : 0.10f));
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
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh PuddleWater(TrackTheme theme, int variant)
        {
            if (theme == TrackTheme.Riverside) return PuddleWater(variant);
            int v = Mod(variant, 3);
            return GetOrCreate("PuddleWater_" + theme + "_" + v, () =>
            {
                const int segs = 36;
                const float outerRx = 3.06f;
                const float outerRz = 2.40f;
                const float waterInset = 0.34f;
                const float waterY = 0.007f;

                Color baseRgb;
                float smooth = 0.95f;
                float metal = 0f;
                switch (theme)
                {
                    case TrackTheme.Glacier:
                        baseRgb = new Color(0.24f, 0.34f, 0.43f);
                        smooth = 0.96f;
                        break;
                    case TrackTheme.CandyCanyon:
                        baseRgb = new Color(0.27f, 0.135f, 0.075f);
                        smooth = 0.93f;
                        break;
                    case TrackTheme.RobotFactory:
                    case TrackTheme.NeonCity:
                        baseRgb = new Color(0.15f, 0.16f, 0.18f);
                        smooth = 0.97f;
                        metal = 0.22f;
                        break;
                    case TrackTheme.Volcano:
                        baseRgb = new Color(0.17f, 0.145f, 0.13f);
                        smooth = 0.94f;
                        break;
                    case TrackTheme.Swamp:
                        baseRgb = new Color(0.20f, 0.205f, 0.13f);
                        break;
                    default:
                        baseRgb = new Color(0.28f, 0.225f, 0.16f);
                        break;
                }

                Color32 waterCol = new Color32(
                    (byte)Mathf.RoundToInt(baseRgb.r * 255f),
                    (byte)Mathf.RoundToInt(baseRgb.g * 255f),
                    (byte)Mathf.RoundToInt(baseRgb.b * 255f),
                    (byte)Mathf.RoundToInt(smooth * 255f));
                Color32 edgeCol = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(baseRgb.r * 1.12f) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(baseRgb.g * 1.12f) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(baseRgb.b * 1.12f) * 255f),
                    (byte)Mathf.RoundToInt(smooth * 255f));

                return WaterSheet("Real_PuddleWater_" + theme + "_" + v, segs, v, outerRx, outerRz, waterInset, waterY, waterCol, edgeCol, metal);
            });
        }

        public static Mesh PuddleMarkerStakes(TrackTheme theme)
        {
            if (theme == TrackTheme.Riverside) return PuddleMarkerStakes();
            if (theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity)
            {
                return GetOrCreate("PuddleMarkerStakes_Steel_" + theme, () => BuildRealMesh("Real_PuddleStakes_" + theme, b =>
                {
                    Color steelCol = new Color(0.26f, 0.27f, 0.30f);
                    Color warnCol = theme == TrackTheme.RobotFactory ? new Color(0.70f, 0.56f, 0.18f) : new Color(0.62f, 0.24f, 0.20f);
                    Color tapeWhite = new Color(0.76f, 0.75f, 0.70f);
                    b.Surface = RealLook.PaintedSteel;
                    b.SurfaceTint = 0.22f;
                    b.SurfaceShade = 0.24f;
                    AddCylinder(b, new Vector3(0f, 0.38f, -0.68f), 0.048f, 0.044f, 1.04f, 8, 1, steelCol);
                    AddCylinder(b, new Vector3(0f, 0.36f,  0.68f), 0.048f, 0.044f, 1.00f, 8, 1, steelCol);
                    AddBox(b, new Vector3(0f, 0.88f, -0.68f), new Vector3(0.11f, 0.10f, 0.11f), steelCol, 0.12f);
                    AddBox(b, new Vector3(0f, 0.84f,  0.68f), new Vector3(0.11f, 0.10f, 0.11f), steelCol, 0.12f);
                    b.Surface = RealLook.Linen;
                    b.SurfaceTint = 0f;
                    b.SurfaceShade = 0.08f;
                    for (int s = 0; s < 6; s++)
                    {
                        float u0 = s / 6f, u1 = (s + 1) / 6f;
                        float z0 = Mathf.Lerp(-0.68f, 0.68f, u0), z1 = Mathf.Lerp(-0.68f, 0.68f, u1);
                        float y0 = 0.72f - Mathf.Sin(u0 * Mathf.PI) * 0.10f;
                        float y1 = 0.72f - Mathf.Sin(u1 * Mathf.PI) * 0.10f;
                        Color c = (s & 1) == 0 ? warnCol : tapeWhite;
                        AddOrientedQuad(b, new Vector3(0f, y0 - 0.05f, z0), new Vector3(0f, y0 + 0.05f, z0),
                            new Vector3(0f, y1 + 0.05f, z1), new Vector3(0f, y1 - 0.05f, z1), c, c, c, c, Vector3.left);
                        AddOrientedQuad(b, new Vector3(0f, y1 - 0.05f, z1), new Vector3(0f, y1 + 0.05f, z1),
                            new Vector3(0f, y0 + 0.05f, z0), new Vector3(0f, y0 - 0.05f, z0), c, c, c, c, Vector3.right);
                    }
                    b.SurfaceShade = 0f;
                }));
            }
            if (theme == TrackTheme.CandyCanyon)
            {
                return GetOrCreate("PuddleMarkerStakes_Candy", () => BuildRealMesh("Real_PuddleStakes_Candy", b =>
                {
                    b.Surface = RealLook.Wafer;
                    b.SurfaceTint = 0.45f;
                    b.SurfaceShade = 0.22f;
                    Color wafer = new Color(0.68f, 0.52f, 0.32f);
                    Color choco = new Color(0.28f, 0.15f, 0.08f);
                    Color ribbon = new Color(0.64f, 0.24f, 0.28f);
                    AddCylinder(b, new Vector3(0f, 0.36f, -0.68f), 0.052f, 0.048f, 1.00f, 8, 1, wafer, choco);
                    AddCylinder(b, new Vector3(0f, 0.34f,  0.68f), 0.052f, 0.048f, 0.96f, 8, 1, wafer, choco);
                    b.Surface = RealLook.Icing;
                    b.SurfaceTint = 0.18f;
                    b.SurfaceShade = 0.06f;
                    for (int s = 0; s < 6; s++)
                    {
                        float u0 = s / 6f, u1 = (s + 1) / 6f;
                        float z0 = Mathf.Lerp(-0.68f, 0.68f, u0), z1 = Mathf.Lerp(-0.68f, 0.68f, u1);
                        float y0 = 0.70f - Mathf.Sin(u0 * Mathf.PI) * 0.11f;
                        float y1 = 0.70f - Mathf.Sin(u1 * Mathf.PI) * 0.11f;
                        AddOrientedQuad(b, new Vector3(0f, y0 - 0.05f, z0), new Vector3(0f, y0 + 0.05f, z0),
                            new Vector3(0f, y1 + 0.05f, z1), new Vector3(0f, y1 - 0.05f, z1), ribbon, ribbon, ribbon, ribbon, Vector3.left);
                        AddOrientedQuad(b, new Vector3(0f, y1 - 0.05f, z1), new Vector3(0f, y1 + 0.05f, z1),
                            new Vector3(0f, y0 + 0.05f, z0), new Vector3(0f, y0 - 0.05f, z0), ribbon, ribbon, ribbon, ribbon, Vector3.right);
                    }
                    b.SurfaceShade = 0f;
                }));
            }
            return PuddleMarkerStakes();
        }

        public static Mesh PuddleMarkerGlow(TrackTheme theme)
        {
            if (theme != TrackTheme.NeonCity) return null;
            return GetOrCreate("PuddleMarkerGlow_Neon", () => BuildRealMesh("Real_PuddleMarkerGlow", b =>
            {
                b.Surface = RealLook.None;
                AddBox(b, new Vector3(0f, 0.94f, -0.68f), new Vector3(0.085f, 0.085f, 0.085f), Color.white, 0.02f);
                AddBox(b, new Vector3(0f, 0.90f,  0.68f), new Vector3(0.085f, 0.085f, 0.085f), Color.white, 0.02f);
            }));
        }

        // ---- THEMED JUMP RAMP ----
        public static Mesh JumpRamp(TrackTheme theme, float rampWidth)
        {
            if (theme == TrackTheme.Riverside) return JumpRamp(rampWidth);
            int wb = Mathf.Max(8, Mathf.RoundToInt(rampWidth * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("JumpRamp_" + theme + "_" + wb, () => BuildRealMesh("Real_JumpRamp_" + theme + "_" + wb, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                float hw = w * 0.5f;
                const float len = 7.0f;
                const float hz = len * 0.5f;
                Quaternion qSlab = Quaternion.Euler(-16f, 0f, 0f);
                Vector3 slabOrigin = new Vector3(0f, 0.25f, 0f);
                Func<Vector3, Vector3> toGo = p => slabOrigin + qSlab * p;

                bool isSteel = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
                bool isCandy = theme == TrackTheme.CandyCanyon;
                bool isVolc  = theme == TrackTheme.Volcano;
                bool isGlac  = theme == TrackTheme.Glacier;

                int deckSurf  = isSteel ? RealLook.TreadPlate : (isCandy ? RealLook.Wafer : RealLook.Planks);
                int frameSurf = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Biscuit : (isVolc ? RealLook.RustMetal : RealLook.Planks));
                int railSurfA = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Chocolate : RealLook.Planks);
                int railSurfB = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Icing : RealLook.WornPlaster);

                Color deckLight = isSteel ? new Color(0.36f, 0.39f, 0.42f) : (isCandy ? new Color(0.72f, 0.56f, 0.34f) : (isVolc ? new Color(0.30f, 0.27f, 0.26f) : new Color(0.60f, 0.50f, 0.36f)));
                Color deckDark  = isSteel ? new Color(0.24f, 0.26f, 0.29f) : (isCandy ? new Color(0.54f, 0.38f, 0.22f) : (isVolc ? new Color(0.20f, 0.18f, 0.18f) : new Color(0.39f, 0.30f, 0.20f)));
                Color frameCol  = isSteel ? new Color(0.27f, 0.30f, 0.33f) : (isCandy ? new Color(0.34f, 0.19f, 0.10f) : (isVolc ? new Color(0.24f, 0.22f, 0.22f) : new Color(0.40f, 0.31f, 0.21f)));
                Color railColA  = isSteel
                    ? (theme == TrackTheme.RobotFactory ? new Color(0.68f, 0.54f, 0.18f) : new Color(0.58f, 0.23f, 0.20f))
                    : (isCandy ? new Color(0.58f, 0.24f, 0.28f) : new Color(0.55f, 0.24f, 0.21f));
                Color railColB  = isSteel
                    ? (theme == TrackTheme.RobotFactory ? new Color(0.20f, 0.21f, 0.23f) : new Color(0.74f, 0.73f, 0.68f))
                    : (isCandy ? new Color(0.84f, 0.80f, 0.72f) : new Color(0.76f, 0.73f, 0.66f));
                Color paintWhite = isCandy ? new Color(0.86f, 0.82f, 0.74f) : new Color(0.82f, 0.79f, 0.70f);
                Color boltCol = new Color(0.25f, 0.24f, 0.23f);

                // A. Deck plates / planks / wafer slabs.
                const int segCount = 18;
                float pitch = len / segCount;
                b.Surface = deckSurf;
                b.SurfaceTint = isSteel ? 0.30f : 0.44f;
                b.SurfaceTurn = false;
                for (int p = 0; p < segCount; p++)
                {
                    float zc = -hz + pitch * (p + 0.5f);
                    float h = SceneryNoise.Hash(wb * 17 + (int)theme * 31, p, 7);
                    Color pc = Color.Lerp(deckDark, deckLight, 0.30f + h * 0.60f);
                    float entryFoot = 1f - SmoothStep01(-3.5f, -1.6f, zc);
                    pc = Color.Lerp(pc, ts.FootTint, entryFoot * 0.38f);
                    b.SurfaceShade = entryFoot * 0.26f;
                    AddBox(b, toGo(new Vector3(0f, 0.548f, zc)), new Vector3(w - 0.14f, 0.105f, pitch - 0.018f), qSlab, pc, 0.14f);
                }

                // B. Open structural truss frame underneath (stringers, vertical posts, cross beams, X-braces).
                float outerX = hw - 0.28f;
                float innerX = hw * 0.34f;
                float[] strXs = { -outerX, -innerX, innerX, outerX };
                b.Surface = frameSurf;
                b.SurfaceTint = isSteel ? 0.26f : 0.42f;
                b.SurfaceTurn = !isSteel && !isCandy;
                b.SurfaceShade = 0.18f;
                for (int i = 0; i < strXs.Length; i++)
                    AddBeam(b, toGo(new Vector3(strXs[i], 0.38f, -2.85f)), toGo(new Vector3(strXs[i], 0.38f, 3.42f)), 0.17f, 0.24f, frameCol, 0.15f);

                float[] postZs = { -0.65f, 1.30f, 3.22f };
                var tops = new Vector3[3, 4];
                var bots = new Vector3[3, 4];
                for (int s = 0; s < 3; s++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 tp = toGo(new Vector3(strXs[i], 0.42f, postZs[s]));
                        Vector3 bp = new Vector3(tp.x, -0.10f, tp.z);
                        tops[s, i] = tp; bots[s, i] = bp;
                        float ph = tp.y - bp.y;
                        if (ph < 0.22f) continue;
                        b.SurfaceShade = 0.30f;
                        AddBox(b, new Vector3(tp.x, (tp.y + bp.y) * 0.5f, tp.z), new Vector3(0.18f, ph, 0.18f), frameCol, 0.15f, frameCol, ts.FootTint);
                    }
                }

                // Hydraulic lift struts + rubber hoses visible on Factory steel ramps!
                if (theme == TrackTheme.RobotFactory)
                {
                    Color pistonSteel = new Color(0.62f, 0.65f, 0.68f);
                    Color hoseBlack = new Color(0.15f, 0.15f, 0.16f);
                    for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                    {
                        int c = sideIdx == 0 ? 0 : 3;
                        float sx = sideIdx == 0 ? -0.12f : 0.12f;
                        Vector3 p0 = bots[1, c] + new Vector3(sx, 0.22f, 0f);
                        Vector3 p1 = tops[2, c] + new Vector3(sx, -0.14f, -0.18f);
                        Vector3 pMid = Vector3.Lerp(p0, p1, 0.55f);
                        b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.14f;
                        AddBeam(b, p0, pMid, 0.16f, 0.16f, railColA, 0.12f);
                        b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.12f; b.SurfaceShade = 0.06f;
                        AddBeam(b, pMid, p1, 0.085f, 0.085f, pistonSteel, 0.08f);
                        b.Surface = RealLook.RubberTile; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.22f;
                        AddBeam(b, p0 + Vector3.up * 0.10f, pMid + new Vector3(sx * 0.9f, -0.18f, 0f), 0.055f, 0.055f, hoseBlack, 0.08f);
                        AddBeam(b, pMid + new Vector3(sx * 0.9f, -0.18f, 0f), pMid + Vector3.up * 0.04f, 0.055f, 0.055f, hoseBlack, 0.08f);
                    }
                }

                b.Surface = frameSurf;
                b.SurfaceTurn = false;
                b.SurfaceShade = 0.22f;
                Vector3 backL = new Vector3(bots[2, 0].x, 0f, bots[2, 0].z);
                Vector3 backR = new Vector3(bots[2, 3].x, 0f, bots[2, 3].z);
                float backTopY = tops[2, 0].y - 0.14f;
                AddBeam(b, backL + Vector3.up * 0.22f, backR + Vector3.up * 0.22f, 0.15f, 0.15f, frameCol, 0.14f);
                AddBeam(b, backL + Vector3.up * backTopY, backR + Vector3.up * backTopY, 0.16f, 0.18f, frameCol, 0.14f);
                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    int c = sideIdx == 0 ? 0 : 3;
                    AddBeam(b, bots[0, c] + Vector3.up * 0.18f, tops[1, c] - Vector3.up * 0.10f, 0.11f, 0.11f, frameCol, 0.14f);
                    AddBeam(b, bots[1, c] + Vector3.up * 0.18f, tops[2, c] - Vector3.up * 0.12f, 0.11f, 0.11f, frameCol, 0.14f);
                }
                for (int bay = 0; bay < 3; bay++)
                {
                    Vector3 bA = new Vector3(bots[2, bay].x, 0.22f, bots[2, bay].z);
                    Vector3 bB = new Vector3(bots[2, bay + 1].x, 0.22f, bots[2, bay + 1].z);
                    Vector3 tA = new Vector3(tops[2, bay].x, backTopY, tops[2, bay].z);
                    Vector3 tB = new Vector3(tops[2, bay + 1].x, backTopY, tops[2, bay + 1].z);
                    AddBeam(b, bA, tB, 0.10f, 0.10f, deckDark, 0.14f);
                    AddBeam(b, bB, tA, 0.10f, 0.10f, frameCol, 0.14f);
                }

                // C. Bolts/rivets along deck stringers (skip metal nails on CandyCanyon; use chocolate studs).
                b.Surface = isCandy ? RealLook.Chocolate : RealLook.RustMetal;
                b.SurfaceTint = 0.20f;
                b.SurfaceShade = 0.14f;
                Color studCol = isCandy ? new Color(0.24f, 0.12f, 0.06f) : boltCol;
                for (int p = 0; p < segCount; p += 3)
                {
                    float zc = -hz + pitch * (p + 0.5f);
                    for (int i = 0; i < 4; i++)
                        AddBox(b, toGo(new Vector3(strXs[i], 0.606f, zc)), new Vector3(0.042f, 0.014f, 0.042f), qSlab, studCol, 0.08f);
                }

                // D. Worn hand-painted / piped chevrons.
                b.Surface = isCandy ? RealLook.Icing : deckSurf;
                b.SurfaceTint = 0.14f;
                b.SurfaceShade = 0.04f;
                float chevW = Mathf.Clamp(w * 0.58f, 2.2f, 4.7f);
                float[] chevZs = { -1.55f, 0.15f, 1.85f };
                for (int cIdx = 0; cIdx < chevZs.Length; cIdx++)
                    AddWornPaintedChevron(b, toGo, qSlab, chevZs[cIdx], chevW, 1.32f, 0.42f, paintWhite, cIdx * 37 + wb + (int)theme * 13);

                // E. Chipped side rails in faded warning stripes (+ snow drift lip on Glacier).
                const float railW = 0.22f;
                const int railSegs = 6;
                float segLen = len / railSegs;
                for (int s = 0; s < railSegs; s++)
                {
                    float zc = -hz + segLen * (s + 0.5f);
                    bool isA = (s & 1) == 0;
                    float railH = s == 0 ? 0.13f : 0.21f;
                    float liftY = s == 0 ? 0.00f : 0.045f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float rx = side * (hw - railW * 0.5f);
                        if (s > 0)
                        {
                            b.Surface = frameSurf; b.SurfaceTint = 0.35f; b.SurfaceShade = 0.22f;
                            AddBox(b, toGo(new Vector3(rx, 0.60f + liftY * 0.5f, zc)), new Vector3(railW * 0.84f, liftY + 0.01f, 0.22f), qSlab, frameCol, 0.14f);
                        }
                        b.Surface = isA ? railSurfA : railSurfB;
                        b.SurfaceTint = 0.22f;
                        b.SurfaceShade = s == 0 ? 0.24f : 0.10f;
                        AddBox(b, toGo(new Vector3(rx, 0.60f + liftY + railH * 0.5f, zc)), new Vector3(railW, railH, segLen - 0.045f), qSlab, isA ? railColA : railColB, 0.14f);
                        if (isGlac && s >= 2 && (s & 1) == 0)
                        {
                            b.Surface = RealLook.Snow; b.SurfaceTint = 0.40f; b.SurfaceShade = 0.05f;
                            AddBox(b, toGo(new Vector3(rx + side * 0.03f, 0.60f + liftY + railH + 0.025f, zc)),
                                new Vector3(railW * 0.72f, 0.05f, segLen * 0.55f), qSlab, new Color(0.84f, 0.89f, 0.94f), 0.08f);
                        }
                    }
                }
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh JumpRampGlow(TrackTheme theme, float rampWidth)
        {
            if (theme != TrackTheme.NeonCity && theme != TrackTheme.RobotFactory) return null;
            int wb = Mathf.Max(8, Mathf.RoundToInt(rampWidth * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("JumpRampGlow_" + theme + "_" + wb, () => BuildRealMesh("Real_JumpRampGlow_" + wb, b =>
            {
                b.Surface = RealLook.None;
                float hw = w * 0.5f - 0.11f;
                Quaternion qSlab = Quaternion.Euler(-16f, 0f, 0f);
                Vector3 slabOrigin = new Vector3(0f, 0.25f, 0f);
                float[] zs = { -2.4f, 0.0f, 2.6f };
                for (int i = 0; i < zs.Length; i++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 p = slabOrigin + qSlab * new Vector3(side * hw, 0.89f, zs[i]);
                        AddBox(b, p, new Vector3(0.11f, 0.09f, 0.16f), qSlab, Color.white, 0.02f);
                    }
                }
            }));
        }

        // ---- THEMED BOOST PAD ----
        public static Color BoostGlowColor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.CandyCanyon:  return new Color(0.86f, 0.66f, 0.34f);
                case TrackTheme.Volcano:      return new Color(0.92f, 0.52f, 0.22f);
                case TrackTheme.RobotFactory: return new Color(0.82f, 0.64f, 0.24f);
                case TrackTheme.NeonCity:     return new Color(0.32f, 0.78f, 0.88f);
                case TrackTheme.Glacier:      return new Color(0.46f, 0.74f, 0.86f);
                default:                      return new Color(0.42f, 0.68f, 0.70f);
            }
        }

        public static Mesh BoostFrame(TrackTheme theme)
        {
            if (theme == TrackTheme.Riverside) return BoostFrame();
            return GetOrCreate("BoostFrame_" + theme, () => BuildRealMesh("Real_BoostFrame_" + theme, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                bool isSteel = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
                bool isCandy = theme == TrackTheme.CandyCanyon;

                Color bedCol   = isCandy ? new Color(0.32f, 0.18f, 0.10f) : new Color(0.24f, 0.25f, 0.27f);
                Color slatCol  = isCandy ? new Color(0.68f, 0.52f, 0.32f) : (isSteel ? new Color(0.32f, 0.35f, 0.38f) : new Color(0.44f, 0.35f, 0.25f));
                Color railCol  = isCandy ? new Color(0.54f, 0.36f, 0.22f)
                               : (theme == TrackTheme.RobotFactory ? new Color(0.64f, 0.50f, 0.18f) : new Color(0.27f, 0.36f, 0.38f));
                Color railWorn = Palette.Lighter(railCol, 0.12f);

                b.Surface = ts.Dirt;
                b.SurfaceTint = 0.48f;
                b.SurfaceShade = 0.28f;
                AddBevelBox(b, new Vector3(0f, -0.045f, 0f), new Vector3(7.35f, 0.055f, 5.38f), 0.025f, ts.FootTint, 0.10f);

                b.Surface = isSteel ? RealLook.TreadPlate : (isCandy ? RealLook.Chocolate : RealLook.RustMetal);
                b.SurfaceTint = 0.28f;
                b.SurfaceShade = 0.16f;
                AddBevelBox(b, new Vector3(0f, 0.00f, 0f), new Vector3(6.82f, 0.11f, 4.92f), 0.035f, bedCol, 0.14f);

                b.Surface = isCandy ? RealLook.Wafer : (isSteel ? RealLook.PaintedSteel : RealLook.Planks);
                b.SurfaceTint = 0.42f;
                b.SurfaceShade = 0.12f;
                float[] plankZs = { -2.05f, -0.70f, 0.70f, 2.05f };
                for (int i = 0; i < plankZs.Length; i++)
                    AddBox(b, new Vector3(0f, 0.058f, plankZs[i]), new Vector3(5.90f, 0.018f, 0.34f), slatCol, 0.12f);

                b.Surface = isCandy ? RealLook.Biscuit : ts.PaintMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.14f;
                AddBevelBox(b, new Vector3(-3.32f, 0.10f, 0f), new Vector3(0.44f, 0.22f, 5.05f), 0.045f, railCol, 0.14f, railWorn);
                AddBevelBox(b, new Vector3( 3.32f, 0.10f, 0f), new Vector3(0.44f, 0.22f, 5.05f), 0.045f, railCol, 0.14f, railWorn);
                AddBevelBox(b, new Vector3(0f, 0.035f, -2.44f), new Vector3(6.30f, 0.09f, 0.28f), 0.03f, bedCol, 0.12f);
                AddBevelBox(b, new Vector3(0f, 0.060f,  2.44f), new Vector3(6.55f, 0.12f, 0.30f), 0.035f, railCol, 0.12f, railWorn);

                b.Surface = isCandy ? RealLook.Chocolate : RealLook.RustMetal;
                b.SurfaceShade = 0.10f;
                Color bolt = new Color(0.20f, 0.19f, 0.18f);
                for (int k = 0; k < 5; k++)
                {
                    float z = Mathf.Lerp(-2.0f, 2.0f, k / 4f);
                    AddBox(b, new Vector3(-3.32f, 0.215f, z), new Vector3(0.08f, 0.025f, 0.08f), bolt, 0.10f);
                    AddBox(b, new Vector3( 3.32f, 0.215f, z), new Vector3(0.08f, 0.025f, 0.08f), bolt, 0.10f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        // ---- THEMED TRAFFIC CONE ----
        public static Color ConePuffColor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.Glacier:     return new Color(0.84f, 0.90f, 0.95f, 0.56f);
                case TrackTheme.CandyCanyon: return new Color(0.84f, 0.76f, 0.64f, 0.50f);
                case TrackTheme.Volcano:     return new Color(0.32f, 0.29f, 0.29f, 0.52f);
                case TrackTheme.Swamp:       return new Color(0.38f, 0.34f, 0.24f, 0.52f);
                case TrackTheme.Mesa:        return new Color(0.72f, 0.48f, 0.34f, 0.52f);
                case TrackTheme.Dunes:
                case TrackTheme.Beach:       return new Color(0.82f, 0.72f, 0.50f, 0.52f);
                case TrackTheme.NeonCity:
                case TrackTheme.RobotFactory:
                case TrackTheme.Mine:        return new Color(0.50f, 0.51f, 0.54f, 0.46f);
                default:                     return new Color(0.66f, 0.58f, 0.46f, 0.50f);
            }
        }

        public static Mesh TrafficCone(TrackTheme theme)
        {
            if (theme == TrackTheme.Riverside) return TrafficCone();
            return GetOrCreate("TrafficCone_" + theme, () => BuildRealMesh("Real_TrafficCone_" + theme, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                if (theme == TrackTheme.CandyCanyon)
                {
                    // Pastry-chef crisp baked waffle cone dipped in dark chocolate base with piped cream bands.
                    Color chocBase  = new Color(0.24f, 0.12f, 0.06f);
                    Color waferCol  = new Color(0.74f, 0.56f, 0.33f);
                    Color waferDark = new Color(0.60f, 0.43f, 0.24f);
                    Color icingCol  = new Color(0.86f, 0.82f, 0.76f);
                    b.Surface = RealLook.Chocolate; b.SurfaceTint = 0.28f; b.SurfaceShade = 0.26f;
                    AddBevelBox(b, new Vector3(0f, -0.49f, 0f), new Vector3(0.84f, 0.12f, 0.84f), 0.04f, chocBase, 0.12f);
                    b.Surface = RealLook.Wafer; b.SurfaceTint = 0.38f; b.SurfaceShade = 0.10f;
                    Vector2[] prof =
                    {
                        new Vector2(0.32f, -0.44f), new Vector2(0.29f, -0.34f), new Vector2(0.24f, -0.10f),
                        new Vector2(0.245f, -0.09f), new Vector2(0.21f, 0.06f), new Vector2(0.205f, 0.07f),
                        new Vector2(0.175f, 0.21f), new Vector2(0.178f, 0.22f), new Vector2(0.145f, 0.36f),
                        new Vector2(0.142f, 0.37f), new Vector2(0.085f, 0.60f), new Vector2(0.00f, 0.60f)
                    };
                    Color[] cols =
                    {
                        chocBase, waferDark, waferCol, icingCol, icingCol, waferCol,
                        waferDark, icingCol, icingCol, waferCol, waferDark, waferDark
                    };
                    AddLatheY(b, Vector3.zero, prof, cols, 14, capBottom: true, capTop: false);
                    b.SurfaceShade = 0f;
                    return;
                }

                bool isSteel = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
                Color rubberBase  = new Color(0.19f, 0.18f, 0.18f);
                Color bodyOrange  = isSteel ? new Color(0.68f, 0.34f, 0.18f) : new Color(0.66f, 0.36f, 0.21f);
                Color bodyWorn    = Palette.Darker(bodyOrange, 0.12f);
                Color collarWhite = new Color(0.76f, 0.74f, 0.68f);

                b.Surface = isSteel ? RealLook.RubberTile : RealLook.Leather;
                b.SurfaceTint = 0.22f;
                b.SurfaceShade = 0.32f;
                AddBevelBox(b, new Vector3(0f, -0.49f, 0f), new Vector3(0.84f, 0.12f, 0.84f), 0.04f, rubberBase, 0.14f);

                b.Surface = ts.Dirt;
                b.SurfaceTint = 0.44f;
                b.SurfaceShade = 0.28f;
                // Dusty rim; it ends above the underside of the rubber, which shows when the cone is knocked over.
                AddBox(b, new Vector3(0f, -0.531f, 0f), new Vector3(0.86f, 0.024f, 0.86f), ts.FootTint, 0.08f);

                b.Surface = isSteel ? RealLook.PaintedSteel : RealLook.WornPlaster;
                b.SurfaceTint = 0.16f;
                b.SurfaceShade = 0.10f;
                Vector2[] cProf =
                {
                    new Vector2(0.32f, -0.44f), new Vector2(0.30f, -0.39f),
                    new Vector2(0.245f, -0.11f), new Vector2(0.247f, -0.10f),
                    new Vector2(0.214f,  0.05f), new Vector2(0.212f,  0.06f),
                    new Vector2(0.178f,  0.20f), new Vector2(0.180f,  0.21f),
                    new Vector2(0.148f,  0.35f), new Vector2(0.146f,  0.36f),
                    new Vector2(0.095f,  0.58f), new Vector2(0.085f,  0.61f),
                    new Vector2(0.060f,  0.61f), new Vector2(0.052f,  0.54f),
                    new Vector2(0.000f,  0.54f)
                };
                Color darkTop = Palette.Darker(bodyWorn, 0.55f);
                Color[] cCols =
                {
                    ts.FootTint, bodyWorn, bodyOrange, collarWhite, collarWhite, bodyOrange,
                    bodyWorn, collarWhite, collarWhite, bodyOrange, bodyWorn,
                    Palette.Lighter(bodyOrange, 0.08f), darkTop, darkTop, darkTop
                };
                AddLatheY(b, Vector3.zero, cProf, cCols, 14, capBottom: true, capTop: false);
                b.SurfaceShade = 0f;
            }));
        }

        // ---- THEMED BOULDER ----
        public static Mesh Boulder(TrackTheme theme, int variant)
        {
            if (theme == TrackTheme.Riverside) return Boulder(variant);
            int v = Mod(variant, 2);
            return GetOrCreate("Boulder_" + theme + "_" + v, () => BuildRealMesh("Real_Boulder_" + theme + "_" + v, b =>
            {
                if (theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity)
                {
                    BuildRealSteelDrumBoulder(b, theme, v);
                    return;
                }
                if (theme == TrackTheme.CandyCanyon)
                {
                    BuildRealPastryTruffleBoulder(b, v);
                    return;
                }

                ThemeSurfaces ts = SurfacesFor(theme);
                List<Vector3> unitVerts;
                List<int> rawTris;
                BuildIcosphere(2, out unitVerts, out rawTris);

                float seed = v * 2.41f + 0.72f + (int)theme * 0.37f;
                Quaternion vRot = v == 0 ? Quaternion.identity : Quaternion.Euler(20f, 118f, -18f);
                Vector3[] chipDirs =
                {
                    (vRot * new Vector3( 0.80f, -0.32f, -0.50f)).normalized,
                    (vRot * new Vector3(-0.82f, -0.18f,  0.54f)).normalized,
                    (vRot * new Vector3( 0.14f, -0.56f,  0.81f)).normalized,
                    (vRot * new Vector3(-0.26f,  0.74f, -0.62f)).normalized
                };
                float[] chipLimits = theme == TrackTheme.Glacier
                    ? new[] { 1.74f, 1.73f, 1.76f, 1.75f }
                    : new[] { 1.80f, 1.79f, 1.82f, 1.81f };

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
                    float r = 1.98f + lump * 1.05f - crack * 0.10f;
                    Vector3 p = d * r;
                    for (int k = 0; k < chipDirs.Length; k++)
                    {
                        float proj = Vector3.Dot(p, chipDirs[k]);
                        if (proj > chipLimits[k]) p -= chipDirs[k] * (proj - chipLimits[k]);
                    }
                    pos[i] = p;
                }

                Color cLight, cMid, cDark, cCrack;
                int mainSurf = ts.Rock;
                switch (theme)
                {
                    case TrackTheme.Volcano:
                        cLight = new Color(0.28f, 0.25f, 0.26f);
                        cMid   = new Color(0.18f, 0.16f, 0.18f);
                        cDark  = new Color(0.12f, 0.11f, 0.13f);
                        cCrack = new Color(0.62f, 0.22f, 0.08f);
                        break;
                    case TrackTheme.Glacier:
                        cLight = new Color(0.74f, 0.84f, 0.92f);
                        cMid   = new Color(0.52f, 0.68f, 0.82f);
                        cDark  = new Color(0.34f, 0.50f, 0.66f);
                        cCrack = new Color(0.22f, 0.36f, 0.52f);
                        break;
                    case TrackTheme.Mine:
                        cLight = new Color(0.42f, 0.42f, 0.46f);
                        cMid   = new Color(0.30f, 0.30f, 0.34f);
                        cDark  = new Color(0.20f, 0.20f, 0.24f);
                        cCrack = new Color(0.12f, 0.12f, 0.15f);
                        break;
                    case TrackTheme.Mesa:
                        cLight = new Color(0.66f, 0.41f, 0.29f);
                        cMid   = new Color(0.54f, 0.31f, 0.22f);
                        cDark  = new Color(0.38f, 0.22f, 0.16f);
                        cCrack = new Color(0.22f, 0.13f, 0.10f);
                        break;
                    case TrackTheme.Dunes:
                        cLight = new Color(0.72f, 0.61f, 0.43f);
                        cMid   = new Color(0.60f, 0.49f, 0.34f);
                        cDark  = new Color(0.45f, 0.36f, 0.25f);
                        cCrack = new Color(0.28f, 0.22f, 0.15f);
                        break;
                    default: // SunnyMeadow, Farm, Forest, Swamp, Beach
                        cLight = new Color(0.54f, 0.53f, 0.47f);
                        cMid   = new Color(0.43f, 0.43f, 0.38f);
                        cDark  = new Color(0.31f, 0.33f, 0.27f);
                        cCrack = new Color(0.18f, 0.21f, 0.15f);
                        break;
                }

                Vector3 strataAxis = (vRot * new Vector3(0.26f, 0.90f, 0.34f)).normalized;
                b.Surface = mainSurf;
                b.SurfaceTint = theme == TrackTheme.Glacier ? 0.36f : 0.44f;

                for (int i = 0; i < rawTris.Count; i += 3)
                {
                    int i0 = rawTris[i], i1 = rawTris[i + 1], i2 = rawTris[i + 2];
                    Vector3 fDir = (unitVerts[i0] + unitVerts[i1] + unitVerts[i2]).normalized;
                    bool snowPatch = theme == TrackTheme.Glacier && fDir.y > 0.55f;
                    b.Surface = snowPatch ? RealLook.Snow : mainSurf;

                    float band = Mathf.Sin(Vector3.Dot(fDir, strataAxis) * 6.8f + seed) * 0.5f + 0.5f;
                    float jitter = (SceneryNoise.Hash(v * 53 + i0, i1 + i2 * 3, 19) - 0.5f) * 0.08f;
                    Color baseC = snowPatch
                        ? new Color(0.86f, 0.91f, 0.96f)
                        : (band > 0.62f ? Color.Lerp(cMid, cLight, (band - 0.62f) / 0.38f) : Color.Lerp(cDark, cMid, band / 0.62f));
                    baseC = new Color(Mathf.Clamp01(baseC.r + jitter), Mathf.Clamp01(baseC.g + jitter), Mathf.Clamp01(baseC.b + jitter), 1f);

                    float avgCrack = (cracks[i0] + cracks[i1] + cracks[i2]) * (1f / 3f);
                    b.SurfaceShade = 0.08f + avgCrack * 0.32f;
                    AddOrientedTri(b, pos[i0], pos[i1], pos[i2],
                        Color.Lerp(baseC, cCrack, cracks[i0] * 0.85f),
                        Color.Lerp(baseC, cCrack, cracks[i1] * 0.85f),
                        Color.Lerp(baseC, cCrack, cracks[i2] * 0.85f), fDir);
                }
                b.SurfaceShade = 0f;
            }));
        }

        static void BuildRealSteelDrumBoulder(SceneryMeshBuilder b, TrackTheme theme, int variant)
        {
            bool isFactory = theme == TrackTheme.RobotFactory;
            Color hullCol  = isFactory ? new Color(0.36f, 0.39f, 0.42f) : new Color(0.28f, 0.30f, 0.35f);
            Color darkCol  = new Color(0.20f, 0.21f, 0.24f);
            Color warnCol  = isFactory ? new Color(0.68f, 0.54f, 0.18f) : new Color(0.60f, 0.24f, 0.20f);
            Color boltCol  = new Color(0.52f, 0.53f, 0.54f);

            b.Surface = RealLook.PaintedSteel;
            b.SurfaceTint = 0.28f;
            b.SurfaceShade = 0.14f;
            AddUvEllipsoid(b, Vector3.zero, new Vector3(1.92f, 1.92f, 1.92f), Quaternion.identity, 16, 10, hullCol, darkCol, Palette.Lighter(hullCol, 0.08f));

            // Riveted hoops, all parallel like on a harbour buoy: hoops at right angles read as a cross.
            b.Surface = RealLook.TreadPlate;
            b.SurfaceTint = 0.24f;
            b.SurfaceShade = 0.10f;
            AddCylinder(b, Vector3.zero, 1.99f, 1.99f, 0.46f, 16, 1, warnCol, warnCol);
            AddCylinder(b, new Vector3(0f, 1.02f, 0f), 1.80f, 1.58f, 0.32f, 16, 1, darkCol, darkCol);
            AddCylinder(b, new Vector3(0f, -1.02f, 0f), 1.58f, 1.80f, 0.32f, 16, 1, darkCol, darkCol);

            // Rivet bolt studs around equatorial ring and polar caps.
            b.Surface = RealLook.RustMetal;
            b.SurfaceTint = 0.20f;
            for (int k = 0; k < 12; k++)
            {
                float a = (k / 12f) * Mathf.PI * 2f + variant * 0.25f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                AddBox(b, d * 2.00f + Vector3.up * 0.16f, new Vector3(0.14f, 0.12f, 0.14f), boltCol, 0.10f);
                AddBox(b, d * 2.00f - Vector3.up * 0.16f, new Vector3(0.14f, 0.12f, 0.14f), boltCol, 0.10f);
                if ((k & 1) == 0)
                {
                    AddBox(b, d * 1.70f + Vector3.up * 1.02f, new Vector3(0.13f, 0.12f, 0.13f), boltCol, 0.10f);
                    AddBox(b, d * 1.70f - Vector3.up * 1.02f, new Vector3(0.13f, 0.12f, 0.13f), boltCol, 0.10f);
                }
            }
            // Round hatch on both poles, so that the ball is seen to roll.
            AddCylinder(b, new Vector3(0f, 1.88f, 0f), 0.62f, 0.50f, 0.14f, 14, 1, warnCol, boltCol);
            AddCylinder(b, new Vector3(0f, -1.88f, 0f), 0.50f, 0.62f, 0.14f, 14, 1, warnCol, boltCol);
            b.SurfaceShade = 0f;
        }

        static void BuildRealPastryTruffleBoulder(SceneryMeshBuilder b, int variant)
        {
            Color chocMid   = new Color(0.28f, 0.15f, 0.08f);
            Color chocDark  = new Color(0.18f, 0.09f, 0.05f);
            Color biscuit   = new Color(0.72f, 0.56f, 0.34f);
            Color icing     = new Color(0.88f, 0.84f, 0.78f);

            // Hand-rolled chocolate ganache truffle sphere with piped cream drizzle & crushed biscuit crust.
            b.Surface = RealLook.Chocolate;
            b.SurfaceTint = 0.34f;
            b.SurfaceShade = 0.10f;
            AddUvEllipsoid(b, Vector3.zero, new Vector3(1.94f, 1.90f, 1.94f), Quaternion.identity, 16, 10, chocMid, chocDark, Palette.Lighter(chocMid, 0.10f));

            // Baked biscuit wafer collar + piped cream icing drizzle rings.
            b.Surface = RealLook.Biscuit;
            b.SurfaceTint = 0.42f;
            AddCylinder(b, Vector3.zero, 1.97f, 1.97f, 0.42f, 16, 1, biscuit, biscuit);

            b.Surface = RealLook.Icing;
            b.SurfaceTint = 0.18f;
            b.SurfaceShade = 0.05f;
            AddCylinder(b, new Vector3(0f,  0.58f, 0f), 1.88f, 1.80f, 0.16f, 16, 1, icing, icing);
            AddCylinder(b, new Vector3(0f, -0.58f, 0f), 1.80f, 1.88f, 0.16f, 16, 1, icing, icing);

            // Crushed biscuit & cocoa nib bumps studded onto the chocolate crust.
            b.Surface = RealLook.Sugar;
            b.SurfaceTint = 0.30f;
            for (int k = 0; k < 14; k++)
            {
                float az = (k / 14f) * Mathf.PI * 2f + variant * 0.4f;
                float el = ((k % 3) - 1) * 0.52f;
                Vector3 d = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el));
                AddBox(b, d * 1.92f, new Vector3(0.28f, 0.18f, 0.24f), Quaternion.LookRotation(d, Vector3.up),
                    (k & 1) == 0 ? biscuit : icing, 0.10f);
            }
            b.SurfaceShade = 0f;
        }

        public static Mesh BoulderGlow(TrackTheme theme, int variant, out Color glowCol, out float glowStrength)
        {
            glowCol = Color.white;
            glowStrength = 1.6f;
            if (theme == TrackTheme.Volcano)
            {
                glowCol = new Color(1.00f, 0.34f, 0.07f);
                glowStrength = 1.90f;
                return GetOrCreate("BoulderGlow_Volcano", () => BuildRealMesh("Real_BoulderGlow_Volcano", b =>
                {
                    b.Surface = RealLook.None;
                    AddUvEllipsoid(b, Vector3.zero, new Vector3(1.89f, 1.89f, 1.89f), Quaternion.identity, 12, 8, Color.white, Color.white, Color.white);
                }));
            }
            if (theme == TrackTheme.Mine)
            {
                glowCol = new Color(0.52f, 0.84f, 0.94f);
                glowStrength = 1.55f;
                return GetOrCreate("BoulderGlow_Mine", () => BuildRealMesh("Real_BoulderGlow_Mine", b =>
                {
                    b.Surface = RealLook.None;
                    Vector3[] dirs =
                    {
                        new Vector3( 0.78f,  0.46f,  0.42f).normalized,
                        new Vector3(-0.62f, -0.50f,  0.60f).normalized,
                        new Vector3( 0.20f, -0.66f, -0.72f).normalized
                    };
                    for (int i = 0; i < dirs.Length; i++)
                        AddBeam(b, dirs[i] * 1.68f, dirs[i] * 2.08f, 0.24f, 0.24f, Color.white, 0.04f);
                }));
            }
            if (theme == TrackTheme.NeonCity)
            {
                glowCol = new Color(1.00f, 0.62f, 0.16f);
                glowStrength = 1.85f;
                return GetOrCreate("BoulderGlow_Neon", () => BuildRealMesh("Real_BoulderGlow_Neon", b =>
                {
                    b.Surface = RealLook.None;
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (k / 6f) * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        AddBox(b, d * 2.01f, new Vector3(0.20f, 0.18f, 0.20f), Color.white, 0.02f);
                    }
                }));
            }
            return null;
        }

        // ---- THEMED FALLING CRATE ----
        public static Color CrateWoodColor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.RobotFactory:
                case TrackTheme.NeonCity:    return new Color(0.38f, 0.40f, 0.43f);
                case TrackTheme.CandyCanyon: return new Color(0.68f, 0.52f, 0.34f);
                case TrackTheme.Glacier:     return new Color(0.56f, 0.54f, 0.50f);
                case TrackTheme.Volcano:
                case TrackTheme.Mine:        return new Color(0.36f, 0.31f, 0.27f);
                default:                     return new Color(0.50f, 0.39f, 0.27f);
            }
        }

        public static Mesh FallingCrate(TrackTheme theme)
        {
            if (theme == TrackTheme.Riverside) return FallingCrate();
            return GetOrCreate("FallingCrate_" + theme, () => BuildRealMesh("Real_FallingCrate_" + theme, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                bool isSteel = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
                bool isCandy = theme == TrackTheme.CandyCanyon;

                Color bodyCol  = isSteel ? new Color(0.35f, 0.38f, 0.42f) : (isCandy ? new Color(0.72f, 0.56f, 0.34f) : new Color(0.52f, 0.41f, 0.28f));
                Color frameCol = isSteel ? new Color(0.24f, 0.26f, 0.29f) : (isCandy ? new Color(0.30f, 0.16f, 0.09f) : new Color(0.38f, 0.29f, 0.20f));
                Color warnCol  = isSteel ? (theme == TrackTheme.RobotFactory ? new Color(0.68f, 0.54f, 0.18f) : new Color(0.60f, 0.24f, 0.20f))
                               : (isCandy ? new Color(0.86f, 0.82f, 0.75f) : new Color(0.56f, 0.25f, 0.20f));

                b.Surface = isSteel ? RealLook.Corrugated : (isCandy ? RealLook.Wafer : RealLook.Planks);
                b.SurfaceTint = isSteel ? 0.28f : 0.44f;
                b.SurfaceShade = 0.16f;
                AddBox(b, Vector3.zero, new Vector3(2.48f, 2.48f, 2.48f), bodyCol, 0.14f, null, ts.FootTint);

                // Heavy perimeter frame beams & diagonal braces.
                b.Surface = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Chocolate : RealLook.Planks);
                b.SurfaceTint = 0.34f;
                const float r = 0.24f;
                const float e = 1.37f - r * 0.5f;
                for (int a = -1; a <= 1; a += 2)
                {
                    for (int k = -1; k <= 1; k += 2)
                    {
                        b.SurfaceShade = a < 0 ? 0.30f : 0.12f;
                        AddBox(b, new Vector3(0f, a * e, k * e), new Vector3(2.74f, r, r), frameCol, 0.14f);
                        b.SurfaceShade = 0.16f;
                        AddBox(b, new Vector3(a * e, 0f, k * e), new Vector3(r, 2.74f, r), frameCol, 0.14f);
                        b.SurfaceShade = k < 0 ? 0.28f : 0.12f;
                        AddBox(b, new Vector3(a * e, k * e, 0f), new Vector3(r, r, 2.74f), frameCol, 0.14f);
                    }
                }

                // Chipped hazard stripe band around upper waist for early readability.
                b.Surface = isCandy ? RealLook.Icing : ts.PaintMetal;
                b.SurfaceTint = 0.18f;
                b.SurfaceShade = 0.08f;
                AddBox(b, new Vector3(0f, 0.55f, 0f), new Vector3(2.58f, 0.30f, 2.58f), warnCol, 0.10f);

                // Welded steel lifting shackles / corner brackets + snow cap on Glacier!
                b.Surface = isCandy ? RealLook.Chocolate : RealLook.RustMetal;
                b.SurfaceTint = 0.24f;
                b.SurfaceShade = 0.14f;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            AddBox(b, new Vector3(sx * 1.24f, sy * 1.24f, sz * 1.24f), new Vector3(0.36f, 0.36f, 0.36f), frameCol, 0.12f);

                if (!isCandy)
                {
                    // Lifting eye ring on top of falling cargo crate.
                    AddBox(b, new Vector3(-0.22f, 1.50f, 0f), new Vector3(0.10f, 0.26f, 0.10f), frameCol, 0.10f);
                    AddBox(b, new Vector3( 0.22f, 1.50f, 0f), new Vector3(0.10f, 0.26f, 0.10f), frameCol, 0.10f);
                    AddBox(b, new Vector3( 0.00f, 1.60f, 0f), new Vector3(0.54f, 0.10f, 0.10f), frameCol, 0.10f);
                }
                if (theme == TrackTheme.Glacier)
                {
                    b.Surface = RealLook.Snow; b.SurfaceTint = 0.42f; b.SurfaceShade = 0.04f;
                    AddBevelBox(b, new Vector3(0f, 1.42f, 0f), new Vector3(2.44f, 0.16f, 2.44f), 0.05f, new Color(0.86f, 0.91f, 0.96f), 0.08f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        // ---- THEMED BREAKABLE BARRIER FENCE ----
        public static void BarrierColors(TrackTheme theme, out Color primary, out Color accent)
        {
            switch (theme)
            {
                case TrackTheme.RobotFactory:
                    primary = new Color(0.36f, 0.39f, 0.42f);
                    accent  = new Color(0.68f, 0.54f, 0.18f);
                    break;
                case TrackTheme.NeonCity:
                    primary = new Color(0.30f, 0.32f, 0.36f);
                    accent  = new Color(0.62f, 0.24f, 0.20f);
                    break;
                case TrackTheme.CandyCanyon:
                    primary = new Color(0.70f, 0.54f, 0.34f);
                    accent  = new Color(0.86f, 0.82f, 0.76f);
                    break;
                case TrackTheme.Glacier:
                    primary = new Color(0.50f, 0.42f, 0.32f);
                    accent  = new Color(0.62f, 0.25f, 0.22f);
                    break;
                default:
                    primary = new Color(0.50f, 0.39f, 0.26f);
                    accent  = new Color(0.55f, 0.24f, 0.21f);
                    break;
            }
        }

        public static Mesh BarrierFence(TrackTheme theme, float width)
        {
            if (theme == TrackTheme.Riverside) return BarrierFence(width);
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("BarrierFence_" + theme + "_" + wb, () => BuildRealMesh("Real_BarrierFence_" + theme + "_" + wb, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                bool isSteel = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
                bool isCandy = theme == TrackTheme.CandyCanyon;

                Color postCol   = isSteel ? new Color(0.28f, 0.30f, 0.33f) : (isCandy ? new Color(0.34f, 0.18f, 0.10f) : new Color(0.39f, 0.30f, 0.20f));
                Color plankCol  = isSteel ? new Color(0.38f, 0.40f, 0.44f) : (isCandy ? new Color(0.72f, 0.56f, 0.34f) : new Color(0.52f, 0.41f, 0.28f));
                Color warnA     = theme == TrackTheme.RobotFactory ? new Color(0.68f, 0.54f, 0.18f) : (isCandy ? new Color(0.58f, 0.24f, 0.28f) : new Color(0.58f, 0.24f, 0.21f));
                Color warnB     = theme == TrackTheme.RobotFactory ? new Color(0.20f, 0.21f, 0.23f) : new Color(0.76f, 0.74f, 0.68f);
                Color ironBolt  = new Color(0.24f, 0.23f, 0.22f);

                float postX = w * 0.5f - 0.18f;
                b.Surface = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Chocolate : RealLook.Planks);
                b.SurfaceTint = isSteel ? 0.26f : 0.44f;
                b.SurfaceTurn = !isSteel && !isCandy;
                b.SurfaceShade = 0.28f;

                if (isSteel)
                {
                    // Bolted steel A-frame roadworks sawhorse legs + concrete/rubber foot blocks!
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float px = side * postX;
                        AddBeam(b, new Vector3(px, -0.96f,  0.28f), new Vector3(px, 0.80f, 0f), 0.13f, 0.13f, postCol, 0.14f);
                        AddBeam(b, new Vector3(px, -0.96f, -0.28f), new Vector3(px, 0.80f, 0f), 0.13f, 0.13f, postCol, 0.14f);
                        // Hinge block at apex + lamp bracket!
                        AddBox(b, new Vector3(px, 0.84f, 0f), new Vector3(0.22f, 0.16f, 0.22f), ironBolt, 0.12f);
                    }
                    b.Surface = RealLook.ConcreteFloor; b.SurfaceTint = 0.36f; b.SurfaceShade = 0.34f;
                    AddBevelBox(b, new Vector3(-postX, -0.90f, 0f), new Vector3(0.32f, 0.18f, 0.74f), 0.03f, ts.FootTint, 0.12f);
                    AddBevelBox(b, new Vector3( postX, -0.90f, 0f), new Vector3(0.32f, 0.18f, 0.74f), 0.03f, ts.FootTint, 0.12f);
                }
                else
                {
                    AddBox(b, new Vector3(-postX, -0.07f, 0f), new Vector3(0.24f, 1.86f, 0.26f), postCol, 0.16f, plankCol, ts.FootTint);
                    AddBox(b, new Vector3( postX, -0.07f, 0f), new Vector3(0.24f, 1.86f, 0.26f), postCol, 0.16f, plankCol, ts.FootTint);
                }

                // Horizontal planks / wafer boards / steel warning rails.
                b.Surface = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Wafer : RealLook.Planks);
                b.SurfaceTurn = false;
                float[] ys = { -0.44f, 0.06f, 0.56f };
                for (int p = 0; p < 3; p++)
                {
                    b.SurfaceShade = p == 0 ? 0.26f : 0.10f;
                    AddBox(b, new Vector3(0f, ys[p],  0.07f), new Vector3(w - 0.06f, 0.34f, 0.12f), plankCol, 0.14f);
                    AddBox(b, new Vector3(0f, ys[p], -0.07f), new Vector3(w - 0.06f, 0.34f, 0.12f), plankCol, 0.14f);
                }

                // High-contrast worn warning stripe blocks on top board (and mid board for NeonCity/Factory).
                int blocks = Mathf.Max(4, Mathf.RoundToInt(w * 1.6f));
                float bw = (w - 0.30f) / blocks;
                int stripeRows = isSteel ? 2 : 1;
                for (int row = 0; row < stripeRows; row++)
                {
                    float sy = row == 0 ? 0.56f : 0.06f;
                    for (int k = 0; k < blocks; k++)
                    {
                        bool isA = ((k + row) & 1) == 0;
                        float cx = -(w - 0.30f) * 0.5f + bw * (k + 0.5f);
                        b.Surface = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Icing : (isA ? RealLook.Planks : RealLook.WornPlaster));
                        b.SurfaceTint = 0.20f;
                        b.SurfaceShade = 0.10f;
                        AddBox(b, new Vector3(cx, sy, 0f), new Vector3(bw - 0.03f, 0.27f, 0.28f), isA ? warnA : warnB, 0.10f);
                    }
                }

                // Bolts/hinges (or piped chocolate rivets on CandyCanyon).
                b.Surface = isCandy ? RealLook.Chocolate : RealLook.RustMetal;
                b.SurfaceTint = 0.22f;
                b.SurfaceShade = 0.12f;
                for (int p = 0; p < 3; p++)
                {
                    AddBox(b, new Vector3(-postX, ys[p],  0.14f), new Vector3(0.06f, 0.06f, 0.03f), ironBolt, 0.10f);
                    AddBox(b, new Vector3( postX, ys[p],  0.14f), new Vector3(0.06f, 0.06f, 0.03f), ironBolt, 0.10f);
                    AddBox(b, new Vector3(-postX, ys[p], -0.14f), new Vector3(0.06f, 0.06f, 0.03f), ironBolt, 0.10f);
                    AddBox(b, new Vector3( postX, ys[p], -0.14f), new Vector3(0.06f, 0.06f, 0.03f), ironBolt, 0.10f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh BarrierGlow(TrackTheme theme, float width, out Color glowCol, out float glowStrength)
        {
            glowCol = new Color(1.00f, 0.62f, 0.14f);
            glowStrength = 2.15f;
            if (theme != TrackTheme.NeonCity && theme != TrackTheme.RobotFactory) return null;
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            float postX = w * 0.5f - 0.18f;
            return GetOrCreate("BarrierGlow_" + theme + "_" + wb, () => BuildRealMesh("Real_BarrierGlow_" + wb, b =>
            {
                b.Surface = RealLook.None;
                // Twin amber/red roadworks hazard lamps perched atop the steel barrier posts!
                AddBox(b, new Vector3(-postX, 0.99f, 0f), new Vector3(0.16f, 0.15f, 0.14f), Color.white, 0.02f);
                AddBox(b, new Vector3( postX, 0.99f, 0f), new Vector3(0.16f, 0.15f, 0.14f), Color.white, 0.02f);
            }));
        }

        // ---- THEMED MOVING WALL ----
        public static Mesh MovingWall(TrackTheme theme, float width)
        {
            if (theme == TrackTheme.Riverside) return MovingWall(width);
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            return GetOrCreate("MovingWall_" + theme + "_" + wb, () => BuildRealMesh("Real_MovingWall_" + theme + "_" + wb, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);

                if (theme == TrackTheme.RobotFactory)
                {
                    // Heavy hydraulic industrial sliding blast door with piston rods, rubber hoses, hinges & hazard stripes!
                    Color steelMid  = new Color(0.35f, 0.38f, 0.42f);
                    Color steelDark = new Color(0.22f, 0.24f, 0.27f);
                    Color piston    = new Color(0.64f, 0.67f, 0.70f);
                    Color hose      = new Color(0.14f, 0.14f, 0.16f);
                    Color warnYel   = new Color(0.68f, 0.54f, 0.18f);

                    b.Surface = RealLook.Corrugated; b.SurfaceTint = 0.30f; b.SurfaceShade = 0.16f;
                    AddBevelBox(b, new Vector3(0f, 0.02f, 0f), new Vector3(w - 0.18f, 1.96f, 0.78f), 0.04f, steelMid, 0.14f);

                    b.Surface = RealLook.TreadPlate; b.SurfaceTint = 0.28f; b.SurfaceShade = 0.24f;
                    AddBox(b, new Vector3(0f, -0.96f, 0f), new Vector3(w + 0.06f, 0.26f, 0.98f), steelDark, 0.14f);
                    AddBox(b, new Vector3(0f,  0.98f, 0f), new Vector3(w + 0.04f, 0.22f, 0.92f), steelDark, 0.14f);

                    // Chipped yellow-black hazard blocks along bottom bumper & top header.
                    int segs = Mathf.Max(4, Mathf.RoundToInt(w * 1.5f));
                    float sw = (w - 0.16f) / segs;
                    b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.18f; b.SurfaceShade = 0.10f;
                    for (int k = 0; k < segs; k++)
                    {
                        float cx = -(w - 0.16f) * 0.5f + sw * (k + 0.5f);
                        Color sc = (k & 1) == 0 ? warnYel : steelDark;
                        AddBox(b, new Vector3(cx, 0.76f, 0f), new Vector3(sw - 0.02f, 0.24f, 0.90f), sc, 0.10f);
                        AddBox(b, new Vector3(cx, -0.78f, 0f), new Vector3(sw - 0.02f, 0.22f, 0.94f), sc, 0.10f);
                    }

                    // Dual vertical hydraulic guide pistons + black rubber hoses + side hinges!
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float px = side * (w * 0.5f - 0.20f);
                        b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.16f;
                        AddCylinder(b, new Vector3(px, -0.35f, 0.44f), 0.12f, 0.12f, 0.95f, 8, 1, steelDark);
                        AddCylinder(b, new Vector3(px, -0.35f, -0.44f), 0.12f, 0.12f, 0.95f, 8, 1, steelDark);
                        b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.12f; b.SurfaceShade = 0.06f;
                        AddCylinder(b, new Vector3(px, 0.45f, 0.44f), 0.065f, 0.065f, 0.85f, 8, 1, piston);
                        AddCylinder(b, new Vector3(px, 0.45f, -0.44f), 0.065f, 0.065f, 0.85f, 8, 1, piston);
                        b.Surface = RealLook.RubberTile; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.20f;
                        AddBeam(b, new Vector3(px, 0.10f, 0.48f), new Vector3(px - side * 0.35f, -0.30f, 0.48f), 0.06f, 0.06f, hose, 0.08f);
                        AddBeam(b, new Vector3(px, 0.10f, -0.48f), new Vector3(px - side * 0.35f, -0.30f, -0.48f), 0.06f, 0.06f, hose, 0.08f);
                    }
                    b.SurfaceShade = 0f;
                    return;
                }

                if (theme == TrackTheme.NeonCity)
                {
                    // Real weathered concrete Jersey roadworks barricade + bolted steel red/white chevron board!
                    Color concMid  = new Color(0.34f, 0.36f, 0.39f);
                    Color concDark = new Color(0.22f, 0.23f, 0.26f);
                    Color steel    = new Color(0.26f, 0.28f, 0.31f);
                    Color warnRed  = new Color(0.62f, 0.23f, 0.20f);
                    Color warnWht  = new Color(0.78f, 0.77f, 0.72f);

                    b.Surface = RealLook.ConcreteFloor; b.SurfaceTint = 0.38f; b.SurfaceShade = 0.28f;
                    AddBevelBox(b, new Vector3(0f, -0.68f, 0f), new Vector3(w, 0.82f, 0.96f), 0.06f, concMid, 0.16f, concMid);
                    b.SurfaceShade = 0.18f;
                    AddBevelBox(b, new Vector3(0f, -0.08f, 0f), new Vector3(w - 0.08f, 0.48f, 0.62f), 0.05f, concMid, 0.14f);

                    // Bolted steel uprights + red/white striped roadworks chevron panel!
                    b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.14f;
                    for (int side = -1; side <= 1; side += 2)
                        AddBox(b, new Vector3(side * (w * 0.40f), 0.56f, 0f), new Vector3(0.14f, 1.05f, 0.16f), steel, 0.12f);

                    int segs = Mathf.Max(4, Mathf.RoundToInt(w * 1.6f));
                    float sw = (w - 0.14f) / segs;
                    for (int k = 0; k < segs; k++)
                    {
                        float cx = -(w - 0.14f) * 0.5f + sw * (k + 0.5f);
                        AddBox(b, new Vector3(cx, 0.72f, 0f), new Vector3(sw - 0.02f, 0.56f, 0.24f), (k & 1) == 0 ? warnRed : warnWht, 0.10f);
                    }
                    b.SurfaceShade = 0f;
                    return;
                }

                if (theme == TrackTheme.CandyCanyon)
                {
                    // Pastry-chef layered sponge & biscuit mille-feuille cake wall with chocolate glaze & piped icing!
                    Color sponge  = new Color(0.80f, 0.67f, 0.42f);
                    Color biscuit = new Color(0.68f, 0.50f, 0.30f);
                    Color choco   = new Color(0.24f, 0.12f, 0.06f);
                    Color icing   = new Color(0.88f, 0.84f, 0.78f);

                    b.Surface = RealLook.Biscuit; b.SurfaceTint = 0.42f; b.SurfaceShade = 0.24f;
                    AddBevelBox(b, new Vector3(0f, -0.74f, 0f), new Vector3(w, 0.68f, 0.96f), 0.05f, biscuit, 0.14f);
                    b.Surface = RealLook.Icing; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.08f;
                    AddBox(b, new Vector3(0f, -0.34f, 0f), new Vector3(w + 0.04f, 0.18f, 0.98f), icing, 0.08f);
                    b.Surface = RealLook.Sponge; b.SurfaceTint = 0.42f; b.SurfaceShade = 0.12f;
                    AddBevelBox(b, new Vector3(0f, 0.14f, 0f), new Vector3(w - 0.06f, 0.78f, 0.90f), 0.06f, sponge, 0.14f);
                    b.Surface = RealLook.Chocolate; b.SurfaceTint = 0.32f; b.SurfaceShade = 0.10f;
                    AddBevelBox(b, new Vector3(0f, 0.78f, 0f), new Vector3(w + 0.02f, 0.52f, 0.96f), 0.07f, choco, 0.14f);
                    // Piped cream icing scallops along top crest.
                    b.Surface = RealLook.Icing; b.SurfaceTint = 0.18f; b.SurfaceShade = 0.04f;
                    int pips = Mathf.Max(3, Mathf.RoundToInt(w * 1.4f));
                    for (int k = 0; k < pips; k++)
                    {
                        float px = Mathf.Lerp(-w * 0.42f, w * 0.42f, pips == 1 ? 0.5f : k / (float)(pips - 1));
                        AddUvEllipsoid(b, new Vector3(px, 1.06f, 0f), new Vector3(0.24f, 0.16f, 0.24f), Quaternion.identity, 8, 4, icing, icing, Palette.Lighter(icing, 0.06f));
                    }
                    b.SurfaceShade = 0f;
                    return;
                }

                if (theme == TrackTheme.Farm)
                {
                    // Timber cart bed stacked with rope-bound straw hay bales!
                    Color timber = new Color(0.46f, 0.35f, 0.23f);
                    Color straw  = new Color(0.72f, 0.60f, 0.33f);
                    Color twine  = new Color(0.42f, 0.34f, 0.22f);
                    b.Surface = RealLook.Planks; b.SurfaceTint = 0.46f; b.SurfaceShade = 0.28f;
                    AddBox(b, new Vector3(0f, -0.88f, 0f), new Vector3(w, 0.36f, 0.96f), timber, 0.14f, timber, ts.FootTint);
                    b.Surface = RealLook.Thatch; b.SurfaceTint = 0.42f; b.SurfaceShade = 0.14f;
                    int bales = Mathf.Max(2, Mathf.RoundToInt(w / 1.4f));
                    float bw = (w - 0.10f) / bales;
                    for (int i = 0; i < bales; i++)
                    {
                        float cx = -(w - 0.10f) * 0.5f + bw * (i + 0.5f);
                        AddBevelBox(b, new Vector3(cx, -0.22f, 0f), new Vector3(bw - 0.06f, 0.94f, 0.90f), 0.10f, straw, 0.16f);
                        AddBevelBox(b, new Vector3(cx * 0.84f, 0.64f, 0f), new Vector3((bw - 0.08f) * 0.90f, 0.78f, 0.84f), 0.10f, Palette.Lighter(straw, 0.05f), 0.14f);
                        b.Surface = RealLook.Linen; b.SurfaceTint = 0.20f;
                        AddBox(b, new Vector3(cx - bw * 0.20f, -0.22f, 0f), new Vector3(0.05f, 0.97f, 0.93f), twine, 0.08f);
                        AddBox(b, new Vector3(cx + bw * 0.20f, -0.22f, 0f), new Vector3(0.05f, 0.97f, 0.93f), twine, 0.08f);
                        b.Surface = RealLook.Thatch; b.SurfaceTint = 0.42f;
                    }
                    b.SurfaceShade = 0f;
                    return;
                }

                // Natural stone / ice / timber-crate wall matched to remaining worlds (Glacier, Volcano, Mine, Dunes, Mesa, Meadow, Forest, Swamp, Beach).
                Color blockMid = theme == TrackTheme.Glacier ? new Color(0.62f, 0.76f, 0.88f)
                               : (theme == TrackTheme.Volcano ? new Color(0.20f, 0.18f, 0.19f)
                               : (theme == TrackTheme.Mine ? new Color(0.32f, 0.32f, 0.36f)
                               : (theme == TrackTheme.Mesa ? new Color(0.58f, 0.35f, 0.24f)
                               : (theme == TrackTheme.Dunes ? new Color(0.68f, 0.57f, 0.40f)
                               : new Color(0.50f, 0.40f, 0.28f)))));
                Color frameWood = new Color(0.38f, 0.29f, 0.20f);
                Color warnRedC  = new Color(0.56f, 0.24f, 0.20f);
                Color ironStrp  = new Color(0.24f, 0.23f, 0.22f);

                bool masonry = theme == TrackTheme.Glacier || theme == TrackTheme.Volcano || theme == TrackTheme.Mine
                            || theme == TrackTheme.Dunes || theme == TrackTheme.Mesa;
                b.Surface = masonry ? ts.Rock : RealLook.Planks;
                b.SurfaceTint = 0.42f;
                b.SurfaceShade = 0.22f;

                int colsN = Mathf.Max(2, Mathf.RoundToInt(w / 1.35f));
                float cw = (w - 0.08f * (colsN - 1)) / colsN;
                for (int i = 0; i < colsN; i++)
                {
                    float cx = -w * 0.5f + cw * 0.5f + i * (cw + 0.08f);
                    AddBevelBox(b, new Vector3(cx, -0.52f, 0f), new Vector3(cw, 1.12f, 0.94f), 0.06f, blockMid, 0.15f);
                    AddBevelBox(b, new Vector3(cx,  0.54f, 0f), new Vector3(cw * 0.94f, 0.96f, 0.88f), 0.06f, Palette.Lighter(blockMid, 0.06f), 0.14f);
                }

                // Timber bracing & iron straps + chipped red warning rail across front & back.
                b.Surface = RealLook.Planks; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.10f;
                AddBox(b, new Vector3(0f, 0.72f,  0.47f), new Vector3(w * 0.98f, 0.26f, 0.10f), warnRedC, 0.12f);
                AddBox(b, new Vector3(0f, 0.72f, -0.47f), new Vector3(w * 0.98f, 0.26f, 0.10f), warnRedC, 0.12f);
                AddBox(b, new Vector3(0f, -0.96f, 0f), new Vector3(w + 0.06f, 0.22f, 0.98f), frameWood, 0.14f, frameWood, ts.FootTint);

                b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.14f;
                AddBox(b, new Vector3(-w * 0.44f, 0.04f, 0f), new Vector3(0.14f, 2.08f, 0.96f), ironStrp, 0.12f);
                AddBox(b, new Vector3( w * 0.44f, 0.04f, 0f), new Vector3(0.14f, 2.08f, 0.96f), ironStrp, 0.12f);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh MovingWallGlow(TrackTheme theme, float width, out Color glowCol, out float glowStrength)
        {
            glowCol = new Color(1.00f, 0.62f, 0.16f);
            glowStrength = 2.05f;
            if (theme != TrackTheme.NeonCity && theme != TrackTheme.RobotFactory && theme != TrackTheme.Volcano && theme != TrackTheme.Mine)
                return null;
            int wb = Mathf.Max(4, Mathf.RoundToInt(width * 2f));
            float w = wb * 0.5f;
            if (theme == TrackTheme.Volcano) { glowCol = new Color(1.00f, 0.34f, 0.07f); glowStrength = 1.95f; }
            else if (theme == TrackTheme.Mine) { glowCol = new Color(1.00f, 0.74f, 0.26f); glowStrength = 1.85f; }
            return GetOrCreate("MovingWallGlow_" + theme + "_" + wb, () => BuildRealMesh("Real_MovingWallGlow_" + theme + "_" + wb, b =>
            {
                b.Surface = RealLook.None;
                if (theme == TrackTheme.Volcano)
                {
                    AddBox(b, new Vector3(0f, 0.04f,  0.47f), new Vector3(w * 0.72f, 0.14f, 0.05f), Color.white, 0.02f);
                    AddBox(b, new Vector3(0f, 0.04f, -0.47f), new Vector3(w * 0.72f, 0.14f, 0.05f), Color.white, 0.02f);
                }
                else
                {
                    AddBox(b, new Vector3(-w * 0.38f, 1.16f, 0f), new Vector3(0.18f, 0.16f, 0.18f), Color.white, 0.02f);
                    AddBox(b, new Vector3( w * 0.38f, 1.16f, 0f), new Vector3(0.18f, 0.16f, 0.18f), Color.white, 0.02f);
                }
            }));
        }

        // ---- THEMED SPINNING HAMMER ----
        public static Mesh HammerPost(TrackTheme theme)
        {
            if (theme == TrackTheme.Riverside) return HammerPost();
            return GetOrCreate("HammerPost_" + theme, () => BuildRealMesh("Real_HammerPost_" + theme, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                bool isSteel = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
                bool isCandy = theme == TrackTheme.CandyCanyon;

                Color baseCol  = isSteel ? new Color(0.32f, 0.34f, 0.38f) : (isCandy ? new Color(0.68f, 0.52f, 0.32f) : new Color(0.46f, 0.42f, 0.36f));
                Color shaftCol = isSteel ? new Color(0.28f, 0.31f, 0.35f) : (isCandy ? new Color(0.30f, 0.16f, 0.09f) : new Color(0.28f, 0.27f, 0.26f));

                b.Surface = isSteel ? RealLook.ConcreteFloor : (isCandy ? RealLook.Biscuit : ts.Rock);
                b.SurfaceTint = 0.42f;
                b.SurfaceShade = 0.32f;
                Vector2[] plinth =
                {
                    new Vector2(0.76f, -3.40f), new Vector2(0.76f, -3.00f),
                    new Vector2(0.62f, -2.84f), new Vector2(0.56f, -2.54f), new Vector2(0.46f, -2.48f)
                };
                Color[] pCols = { ts.FootTint, ts.FootTint, baseCol, baseCol, Palette.Lighter(baseCol, 0.08f) };
                AddLatheY(b, Vector3.zero, plinth, pCols, 10, capBottom: true, capTop: true);

                b.Surface = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Chocolate : RealLook.RustMetal);
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.14f;
                Vector2[] shaft =
                {
                    new Vector2(0.45f, -2.50f), new Vector2(0.42f, -0.44f),
                    new Vector2(0.58f, -0.34f), new Vector2(0.58f,  0.34f),
                    new Vector2(0.42f,  0.48f), new Vector2(0.00f,  0.50f)
                };
                Color capCol = Palette.Lighter(shaftCol, 0.10f);
                AddLatheY(b, Vector3.zero, shaft, new[] { shaftCol, shaftCol, capCol, capCol, capCol, capCol }, 12, false, false);

                if (theme == TrackTheme.RobotFactory)
                {
                    // Side hydraulic valve manifold + rubber hoses on factory stanchion!
                    b.Surface = RealLook.TreadPlate; b.SurfaceShade = 0.18f;
                    AddBox(b, new Vector3(0.48f, -1.40f, 0f), new Vector3(0.34f, 0.72f, 0.44f), new Color(0.66f, 0.52f, 0.18f), 0.12f);
                    b.Surface = RealLook.RubberTile; b.SurfaceShade = 0.22f;
                    AddBeam(b, new Vector3(0.52f, -1.04f, 0.14f), new Vector3(0.46f, -0.25f, 0.24f), 0.08f, 0.08f, new Color(0.14f, 0.14f, 0.16f), 0.08f);
                    AddBeam(b, new Vector3(0.52f, -1.04f, -0.14f), new Vector3(0.46f, -0.25f, -0.24f), 0.08f, 0.08f, new Color(0.14f, 0.14f, 0.16f), 0.08f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh HammerArm(TrackTheme theme, float armLen, float sideSign)
        {
            if (theme == TrackTheme.Riverside) return HammerArm(armLen, sideSign);
            int lb = Mathf.Max(6, Mathf.RoundToInt(armLen * 2f));
            float len = lb * 0.5f;
            int sTag = sideSign >= 0f ? 1 : 0;
            return GetOrCreate("HammerArm_" + theme + "_" + lb + "_" + sTag, () => BuildRealMesh("Real_HammerArm_" + theme + "_" + lb + "_" + sTag, b =>
            {
                float dirX = sideSign >= 0f ? -1f : 1f;
                if (theme == TrackTheme.RobotFactory)
                {
                    // Hydraulic steel boom: painted steel cylinder sleeve + shiny piston rod + looped rubber hydraulic hose!
                    Color steel = new Color(0.32f, 0.35f, 0.39f);
                    Color warnY = new Color(0.68f, 0.54f, 0.18f);
                    Color rod   = new Color(0.66f, 0.69f, 0.72f);
                    Color hose  = new Color(0.14f, 0.14f, 0.16f);
                    b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.14f;
                    AddBevelBox(b, new Vector3(dirX * len * 0.30f, 0f, 0f), new Vector3(len * 0.60f, 0.46f, 0.46f), 0.05f, steel, 0.14f);
                    AddBox(b, new Vector3(dirX * len * 0.58f, 0f, 0f), new Vector3(0.28f, 0.54f, 0.54f), warnY, 0.10f);
                    b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.12f; b.SurfaceShade = 0.06f;
                    AddCylinder(b, new Vector3(dirX * len * 0.78f, 0f, 0f), 0.16f, 0.16f, len * 0.44f, 10, 0, rod, rod);
                    b.Surface = RealLook.RubberTile; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.20f;
                    AddBeam(b, new Vector3(dirX * len * 0.08f, 0.26f, 0.24f), new Vector3(dirX * len * 0.40f, 0.42f, 0.28f), 0.07f, 0.07f, hose, 0.08f);
                    AddBeam(b, new Vector3(dirX * len * 0.40f, 0.42f, 0.28f), new Vector3(dirX * len * 0.62f, 0.24f, 0.22f), 0.07f, 0.07f, hose, 0.08f);
                    b.SurfaceShade = 0f;
                    return;
                }
                if (theme == TrackTheme.NeonCity)
                {
                    // Striped urban roadworks steel boom arm!
                    Color red = new Color(0.62f, 0.23f, 0.20f);
                    Color wht = new Color(0.78f, 0.77f, 0.72f);
                    b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.12f;
                    int segs = 6;
                    float segL = len / segs;
                    for (int k = 0; k < segs; k++)
                        AddBox(b, new Vector3(dirX * segL * (k + 0.5f), 0f, 0f), new Vector3(segL - 0.02f, 0.40f, 0.36f), (k & 1) == 0 ? red : wht, 0.12f);
                    b.SurfaceShade = 0f;
                    return;
                }
                if (theme == TrackTheme.CandyCanyon)
                {
                    b.Surface = RealLook.Wafer; b.SurfaceTint = 0.42f; b.SurfaceShade = 0.10f;
                    AddCylinder(b, new Vector3(dirX * len * 0.5f, 0f, 0f), 0.22f, 0.22f, len, 10, 0, new Color(0.72f, 0.56f, 0.34f));
                    b.Surface = RealLook.Chocolate; b.SurfaceTint = 0.30f;
                    AddCylinder(b, new Vector3(dirX * len * 0.25f, 0f, 0f), 0.26f, 0.26f, 0.28f, 10, 0, new Color(0.26f, 0.13f, 0.07f));
                    AddCylinder(b, new Vector3(dirX * len * 0.75f, 0f, 0f), 0.26f, 0.26f, 0.28f, 10, 0, new Color(0.26f, 0.13f, 0.07f));
                    b.SurfaceShade = 0f;
                    return;
                }

                // Heavy bolted oak/iron beam arm for natural worlds.
                Color beam = (theme == TrackTheme.Volcano || theme == TrackTheme.Mine) ? new Color(0.30f, 0.28f, 0.28f) : new Color(0.48f, 0.37f, 0.25f);
                Color iron = new Color(0.26f, 0.24f, 0.22f);
                b.Surface = (theme == TrackTheme.Volcano || theme == TrackTheme.Mine) ? RealLook.RustMetal : RealLook.Planks;
                b.SurfaceTint = 0.42f; b.SurfaceShade = 0.12f;
                AddBevelBox(b, new Vector3(dirX * len * 0.5f, 0f, 0f), new Vector3(len, 0.44f, 0.44f), 0.06f, beam, 0.14f);
                b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.14f;
                AddBox(b, new Vector3(dirX * len * 0.22f, 0f, 0f), new Vector3(0.24f, 0.52f, 0.52f), iron, 0.12f);
                AddBox(b, new Vector3(dirX * len * 0.78f, 0f, 0f), new Vector3(0.24f, 0.52f, 0.52f), iron, 0.12f);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh HammerHead(TrackTheme theme)
        {
            if (theme == TrackTheme.Riverside) return HammerHead();
            return GetOrCreate("HammerHead_" + theme, () => BuildRealMesh("Real_HammerHead_" + theme, b =>
            {
                if (theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity)
                {
                    bool isFac = theme == TrackTheme.RobotFactory;
                    Color steel = new Color(0.32f, 0.35f, 0.39f);
                    Color dark  = new Color(0.20f, 0.22f, 0.25f);
                    Color warn  = isFac ? new Color(0.68f, 0.54f, 0.18f) : new Color(0.62f, 0.23f, 0.20f);
                    b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.26f; b.SurfaceShade = 0.14f;
                    AddBevelBox(b, Vector3.zero, new Vector3(2.04f, 2.16f, 2.24f), 0.12f, steel, 0.14f);
                    b.Surface = RealLook.TreadPlate; b.SurfaceTint = 0.26f;
                    AddBox(b, new Vector3(0f, 0f,  1.15f), new Vector3(1.86f, 1.92f, 0.16f), dark, 0.12f);
                    AddBox(b, new Vector3(0f, 0f, -1.15f), new Vector3(1.86f, 1.92f, 0.16f), dark, 0.12f);
                    b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.18f; b.SurfaceShade = 0.08f;
                    AddBox(b, new Vector3(0f, 0.52f, 0f), new Vector3(2.14f, 0.36f, 2.28f), warn, 0.10f);
                    AddBox(b, new Vector3(0f, -0.52f, 0f), new Vector3(2.14f, 0.36f, 2.28f), warn, 0.10f);
                    b.SurfaceShade = 0f;
                    return;
                }
                if (theme == TrackTheme.CandyCanyon)
                {
                    // Giant pastry-chef rolling pin / chocolate-dipped wafer mallet with piped icing rings!
                    Color wafer = new Color(0.74f, 0.58f, 0.36f);
                    Color choco = new Color(0.24f, 0.12f, 0.06f);
                    Color icing = new Color(0.88f, 0.84f, 0.78f);
                    b.Surface = RealLook.Wafer; b.SurfaceTint = 0.42f; b.SurfaceShade = 0.10f;
                    AddCylinder(b, Vector3.zero, 1.04f, 1.04f, 2.26f, 14, 2, wafer, wafer);
                    b.Surface = RealLook.Icing; b.SurfaceTint = 0.18f;
                    AddCylinder(b, Vector3.zero, 1.11f, 1.11f, 0.56f, 14, 2, icing, icing);
                    b.Surface = RealLook.Chocolate; b.SurfaceTint = 0.30f;
                    AddCylinder(b, new Vector3(0f, 0f,  1.06f), 1.06f, 0.88f, 0.36f, 14, 2, choco, choco);
                    AddCylinder(b, new Vector3(0f, 0f, -1.06f), 0.88f, 1.06f, 0.36f, 14, 2, choco, choco);
                    b.SurfaceShade = 0f;
                    return;
                }
                if (theme == TrackTheme.Glacier)
                {
                    // Iron-hooped glacial ice ram block with snow crest!
                    Color ice  = new Color(0.58f, 0.74f, 0.88f);
                    Color snow = new Color(0.86f, 0.91f, 0.96f);
                    Color iron = new Color(0.28f, 0.27f, 0.26f);
                    b.Surface = RealLook.Ice; b.SurfaceTint = 0.36f; b.SurfaceShade = 0.10f;
                    AddBevelBox(b, Vector3.zero, new Vector3(2.05f, 2.15f, 2.25f), 0.16f, ice, 0.14f, snow);
                    b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.24f;
                    AddBox(b, new Vector3(0f, 0f,  0.65f), new Vector3(2.14f, 2.22f, 0.22f), iron, 0.12f);
                    AddBox(b, new Vector3(0f, 0f, -0.65f), new Vector3(2.14f, 2.22f, 0.22f), iron, 0.12f);
                    b.SurfaceShade = 0f;
                    return;
                }
                if (theme == TrackTheme.Volcano || theme == TrackTheme.Mine)
                {
                    Color rock = theme == TrackTheme.Volcano ? new Color(0.20f, 0.18f, 0.19f) : new Color(0.32f, 0.32f, 0.36f);
                    Color iron = new Color(0.26f, 0.25f, 0.25f);
                    b.Surface = RealLook.Rock; b.SurfaceTint = 0.42f; b.SurfaceShade = 0.14f;
                    AddBevelBox(b, Vector3.zero, new Vector3(2.08f, 2.18f, 2.28f), 0.16f, rock, 0.16f);
                    b.Surface = RealLook.TreadPlate; b.SurfaceTint = 0.24f;
                    AddBox(b, new Vector3(0f, 0f,  1.12f), new Vector3(1.88f, 1.94f, 0.18f), iron, 0.12f);
                    AddBox(b, new Vector3(0f, 0f, -1.12f), new Vector3(1.88f, 1.94f, 0.18f), iron, 0.12f);
                    b.SurfaceShade = 0f;
                    return;
                }

                // Default natural themes reuse the iron-hooped hardwood battering barrel with faded warning paint!
                Color oak  = new Color(0.48f, 0.37f, 0.25f);
                Color ironB = new Color(0.26f, 0.24f, 0.22f);
                Color warnR = new Color(0.55f, 0.24f, 0.20f);
                b.Surface = RealLook.Planks; b.SurfaceTint = 0.46f; b.SurfaceShade = 0.12f;
                AddCylinder(b, Vector3.zero, 1.06f, 1.06f, 2.24f, 14, 2, oak, Palette.Lighter(oak, 0.08f));
                b.SurfaceTint = 0.20f;
                AddCylinder(b, Vector3.zero, 1.13f, 1.13f, 0.70f, 14, 2, warnR, warnR);
                b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.26f; b.SurfaceShade = 0.14f;
                AddCylinder(b, new Vector3(0f, 0f,  0.76f), 1.12f, 1.12f, 0.24f, 14, 2, ironB, ironB);
                AddCylinder(b, new Vector3(0f, 0f, -0.76f), 1.12f, 1.12f, 0.24f, 14, 2, ironB, ironB);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh HammerGlow(TrackTheme theme, out Color glowCol, out float glowStrength)
        {
            glowCol = new Color(1.00f, 0.62f, 0.16f);
            glowStrength = 2.0f;
            if (theme == TrackTheme.Volcano) { glowCol = new Color(1.00f, 0.34f, 0.07f); glowStrength = 1.95f; }
            else if (theme != TrackTheme.RobotFactory && theme != TrackTheme.NeonCity && theme != TrackTheme.Mine) return null;

            return GetOrCreate("HammerGlow_" + theme, () => BuildRealMesh("Real_HammerGlow_" + theme, b =>
            {
                b.Surface = RealLook.None;
                if (theme == TrackTheme.Volcano)
                    AddBox(b, Vector3.zero, new Vector3(2.14f, 0.24f, 1.50f), Color.white, 0.02f);
                else
                    AddCylinder(b, new Vector3(0f, 1.22f, 0f), 0.18f, 0.16f, 0.24f, 8, 1, Color.white, Color.white);
            }));
        }

        // ---- THEMED WIND FAN ----
        public static Mesh FanHousing(TrackTheme theme)
        {
            if (theme == TrackTheme.Riverside) return FanHousing();
            return GetOrCreate("FanHousing_" + theme, () => BuildRealMesh("Real_FanHousing_" + theme, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                bool isSteel = theme == TrackTheme.RobotFactory || theme == TrackTheme.NeonCity;
                bool isCandy = theme == TrackTheme.CandyCanyon;

                Color shroud = isCandy ? new Color(0.62f, 0.44f, 0.24f) : (isSteel ? new Color(0.32f, 0.35f, 0.39f) : new Color(0.36f, 0.39f, 0.37f));
                Color inner  = isCandy ? new Color(0.32f, 0.19f, 0.10f) : new Color(0.22f, 0.22f, 0.23f);
                Color warn   = theme == TrackTheme.RobotFactory ? new Color(0.68f, 0.54f, 0.18f)
                             : (theme == TrackTheme.NeonCity ? new Color(0.62f, 0.24f, 0.20f)
                             : (isCandy ? new Color(0.84f, 0.78f, 0.70f) : new Color(0.64f, 0.50f, 0.24f)));

                b.Surface = isSteel ? RealLook.PaintedSteel : (isCandy ? RealLook.Biscuit : RealLook.RustMetal);
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.12f;

                const int segs = 18;
                const float rIn = 1.82f, rOut = 2.16f, hz = 0.55f;
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                    Vector3 outH = (d0 + d1) * 0.5f;
                    AddOrientedQuad(b, d0 * rOut - Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                        d1 * rOut + Vector3.forward * hz, d1 * rOut - Vector3.forward * hz, shroud, shroud, shroud, shroud, outH);
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, inner, inner, inner, inner, -outH);
                    Color fc = (s & 1) == 0 ? warn : inner;
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                        d1 * rOut + Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, fc, fc, fc, fc, Vector3.forward);
                    AddOrientedQuad(b, d0 * rOut - Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rOut - Vector3.forward * hz, inner, inner, inner, inner, Vector3.back);
                }

                b.Surface = isCandy ? RealLook.Chocolate : RealLook.RustMetal;
                b.SurfaceShade = 0.18f;
                AddCylinder(b, new Vector3(0f, 0f, -0.34f), 0.48f, 0.48f, 0.42f, 12, 2, inner);
                AddBox(b, new Vector3(0f, 0f, -0.44f), new Vector3(3.70f, 0.18f, 0.14f), inner, 0.10f);
                AddBox(b, new Vector3(0f, 0f, -0.44f), new Vector3(0.18f, 3.70f, 0.14f), inner, 0.10f);

                b.SurfaceShade = 0.34f;
                AddBox(b, new Vector3(-1.15f, -1.90f, 0f), new Vector3(0.32f, 1.05f, 0.85f), inner, 0.14f, inner, ts.FootTint);
                AddBox(b, new Vector3( 1.15f, -1.90f, 0f), new Vector3(0.32f, 1.05f, 0.85f), inner, 0.14f, inner, ts.FootTint);
                AddBevelBox(b, new Vector3(0f, -2.18f, 0f), new Vector3(2.90f, 0.24f, 1.15f), 0.04f, ts.FootTint, 0.12f);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh FanBlades(TrackTheme theme)
        {
            if (theme != TrackTheme.CandyCanyon) return FanBlades();
            return GetOrCreate("FanBlades_Candy", () => BuildRealMesh("Real_FanBlades_Candy", b =>
            {
                Color brass = new Color(0.66f, 0.50f, 0.28f);
                Color dark  = new Color(0.38f, 0.27f, 0.16f);
                b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.08f;
                AddCylinder(b, new Vector3(0f, 0f, 0.14f), 0.38f, 0.06f, 0.48f, 12, 2, dark);
                for (int k = 0; k < 4; k++)
                {
                    Quaternion zRot = Quaternion.Euler(0f, 0f, k * 90f);
                    AddBox(b, zRot * new Vector3(1.04f, 0f, 0.04f), new Vector3(1.42f, 0.56f, 0.08f), zRot * Quaternion.Euler(24f, 0f, 0f), brass, 0.10f);
                }
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh FanGlow(TrackTheme theme, out Color glowCol, out float glowStrength)
        {
            glowCol = new Color(1.00f, 0.62f, 0.16f);
            glowStrength = 1.95f;
            if (theme != TrackTheme.NeonCity && theme != TrackTheme.RobotFactory) return null;
            return GetOrCreate("FanGlow_" + theme, () => BuildRealMesh("Real_FanGlow", b =>
            {
                b.Surface = RealLook.None;
                AddBox(b, new Vector3(0f, 2.26f, 0.18f), new Vector3(0.24f, 0.18f, 0.20f), Color.white, 0.02f);
            }));
        }

        // =====================================================================================
        //  WATER HAZARDS — REAL MARITIME BUOYS, DRIFTWOOD/PASTRY LOGS & NATURAL WHIRLPOOLS
        // =====================================================================================

        public static Mesh BuoyBody(TrackTheme theme)
        {
            bool isCandy = theme == TrackTheme.CandyCanyon;
            return GetOrCreate(isCandy ? "BuoyBody_Candy" : "BuoyBody_Sea", () => BuildRealMesh(isCandy ? "Real_Buoy_Candy" : "Real_Buoy_Sea", b =>
            {
                Color redHull   = isCandy ? new Color(0.62f, 0.26f, 0.30f) : new Color(0.58f, 0.22f, 0.19f);
                Color whiteBand = new Color(0.78f, 0.76f, 0.70f);
                Color algaeLine = isCandy ? new Color(0.28f, 0.16f, 0.09f) : new Color(0.24f, 0.28f, 0.20f);
                Color ironCol   = new Color(0.26f, 0.26f, 0.27f);

                // Riveted painted-iron maritime channel buoy float with salt/algae waterline & timber fender ring.
                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.22f;
                b.SurfaceShade = 0.14f;
                Vector2[] prof =
                {
                    new Vector2(0.00f, -0.58f), new Vector2(0.38f, -0.54f),
                    new Vector2(0.58f, -0.34f), new Vector2(0.64f, -0.10f),
                    new Vector2(0.64f,  0.04f), new Vector2(0.58f,  0.18f),
                    new Vector2(0.56f,  0.22f), new Vector2(0.46f,  0.42f),
                    new Vector2(0.32f,  0.52f), new Vector2(0.00f,  0.54f)
                };
                Color[] cols = { ironCol, algaeLine, algaeLine, redHull, whiteBand, whiteBand, redHull, redHull, ironCol, ironCol };
                AddLatheY(b, Vector3.zero, prof, cols, 14, capBottom: false, capTop: false);

                // Weathered timber/cork bumper ring around the waterline + bolted steel lantern tripod cage on top!
                b.Surface = isCandy ? RealLook.Wafer : RealLook.Planks;
                b.SurfaceTint = 0.42f;
                b.SurfaceShade = 0.18f;
                AddCylinder(b, new Vector3(0f, -0.05f, 0f), 0.68f, 0.68f, 0.12f, 14, 1, isCandy ? new Color(0.66f, 0.50f, 0.30f) : new Color(0.42f, 0.34f, 0.24f));

                b.Surface = RealLook.RustMetal;
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.12f;
                for (int k = 0; k < 3; k++)
                {
                    float a = (k / 3f) * Mathf.PI * 2f;
                    Vector3 foot = new Vector3(Mathf.Cos(a) * 0.28f, 0.48f, Mathf.Sin(a) * 0.28f);
                    Vector3 top  = new Vector3(Mathf.Cos(a) * 0.14f, 0.96f, Mathf.Sin(a) * 0.14f);
                    AddBeam(b, foot, top, 0.048f, 0.048f, ironCol, 0.10f);
                }
                AddCylinder(b, new Vector3(0f, 0.98f, 0f), 0.20f, 0.18f, 0.06f, 10, 1, ironCol, ironCol);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh BuoyLamp()
        {
            return GetOrCreate("BuoyLamp", () => BuildRealMesh("Real_BuoyLamp", b =>
            {
                b.Surface = RealLook.None;
                AddCylinder(b, Vector3.zero, 0.14f, 0.14f, 0.22f, 10, 1, Color.white, Color.white);
            }));
        }

        public static Mesh FloatingLog(TrackTheme theme, float length)
        {
            int lb = Mathf.Max(6, Mathf.RoundToInt(length * 2f));
            float len = lb * 0.5f;
            bool isCandy = theme == TrackTheme.CandyCanyon;
            return GetOrCreate("FloatingLog_" + (isCandy ? "Candy_" : "Wood_") + lb, () => BuildRealMesh("Real_FloatingLog_" + lb, b =>
            {
                if (isCandy)
                {
                    // Pastry-chef giant rolled chocolate & wafer yule log with cream swirl ends!
                    Color choc  = new Color(0.24f, 0.12f, 0.06f);
                    Color wafer = new Color(0.68f, 0.52f, 0.32f);
                    Color icing = new Color(0.86f, 0.82f, 0.75f);
                    b.Surface = RealLook.Chocolate; b.SurfaceTint = 0.36f; b.SurfaceShade = 0.14f;
                    AddCylinder(b, Vector3.zero, 0.56f, 0.54f, len, 14, 0, choc, icing);
                    b.Surface = RealLook.Wafer; b.SurfaceTint = 0.40f;
                    AddCylinder(b, new Vector3(-len * 0.28f, 0f, 0f), 0.58f, 0.58f, 0.22f, 14, 0, wafer, wafer);
                    AddCylinder(b, new Vector3( len * 0.28f, 0f, 0f), 0.58f, 0.58f, 0.22f, 14, 0, wafer, wafer);
                    b.Surface = RealLook.Icing; b.SurfaceTint = 0.18f;
                    AddCylinder(b, new Vector3(-len * 0.50f, 0f, 0f), 0.42f, 0.42f, 0.06f, 12, 0, icing, icing);
                    AddCylinder(b, new Vector3( len * 0.50f, 0f, 0f), 0.42f, 0.42f, 0.06f, 12, 0, icing, icing);
                    b.SurfaceShade = 0f;
                    return;
                }

                // Wet weathered timber driftwood log with knots, iron rafting chains & hemp rope wraps!
                Color barkCol  = new Color(0.32f, 0.25f, 0.18f);
                Color sawnEnd  = new Color(0.54f, 0.44f, 0.30f);
                Color ironBand = new Color(0.24f, 0.22f, 0.20f);
                Color ropeCol  = new Color(0.58f, 0.50f, 0.37f);

                b.Surface = theme == TrackTheme.SunnyMeadow ? RealLook.Bark : RealLook.Planks;
                b.SurfaceTint = 0.44f;
                b.SurfaceShade = 0.18f;
                AddCylinder(b, Vector3.zero, 0.56f, 0.52f, len, 12, 0, barkCol, sawnEnd);
                // Natural protruding branch stub knots!
                AddBeam(b, new Vector3(-len * 0.20f, 0.20f, 0.35f), new Vector3(-len * 0.14f, 0.48f, 0.72f), 0.22f, 0.22f, barkCol, 0.16f);
                AddBeam(b, new Vector3( len * 0.18f, 0.24f, -0.32f), new Vector3( len * 0.24f, 0.52f, -0.66f), 0.20f, 0.20f, barkCol, 0.16f);

                // Rusted iron logging bands & hemp rope lashing!
                b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.14f;
                AddCylinder(b, new Vector3(-len * 0.34f, 0f, 0f), 0.59f, 0.59f, 0.16f, 12, 0, ironBand, ironBand);
                AddCylinder(b, new Vector3( len * 0.34f, 0f, 0f), 0.56f, 0.56f, 0.16f, 12, 0, ironBand, ironBand);
                b.Surface = RealLook.Linen; b.SurfaceTint = 0.18f; b.SurfaceShade = 0.12f;
                AddCylinder(b, Vector3.zero, 0.59f, 0.59f, 0.26f, 12, 0, ropeCol, ropeCol);
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh WhirlpoolSurface(TrackTheme theme, string trackName)
        {
            bool choco = string.Equals(trackName, "Choco Rapids", StringComparison.Ordinal);
            bool storm = theme == TrackTheme.SunnyMeadow;
            string key = choco ? "WhirlSurf_Choco" : (storm ? "WhirlSurf_Storm" : "WhirlSurf_Bay");
            return GetOrCreate(key, () =>
            {
                Color deep = choco ? new Color(0.14f, 0.07f, 0.03f, 0.90f)
                           : (storm ? new Color(0.05f, 0.12f, 0.16f, 0.88f) : new Color(0.07f, 0.18f, 0.22f, 0.86f));
                Color mid  = choco ? new Color(0.24f, 0.13f, 0.06f, 0.72f)
                           : (storm ? new Color(0.10f, 0.22f, 0.26f, 0.70f) : new Color(0.12f, 0.32f, 0.38f, 0.68f));
                Color edge = new Color(mid.r, mid.g, mid.b, 0f);
                return BuildRealWhirlpoolDisc(deep, mid, edge);
            });
        }

        public static Mesh WhirlpoolFoam(TrackTheme theme, string trackName)
        {
            bool choco = string.Equals(trackName, "Choco Rapids", StringComparison.Ordinal);
            string key = choco ? "WhirlFoam_Choco" : "WhirlFoam_Sea";
            return GetOrCreate(key, () =>
            {
                Color foam = choco ? new Color(0.76f, 0.62f, 0.44f, 0.74f) : new Color(0.84f, 0.88f, 0.90f, 0.72f);
                return BuildRealWhirlpoolFoam(foam);
            });
        }

        static Mesh BuildRealWhirlpoolDisc(Color deep, Color mid, Color edge)
        {
            const int segs = 28;
            float[] rads = { 0f, 0.95f, 1.95f, 2.85f };
            float[] ys   = { -0.05f, -0.02f, 0.00f, 0.01f };
            Color[] cols = { deep, deep, mid, edge };
            var verts = new List<Vector3>(1 + segs * 3);
            var norms = new List<Vector3>(1 + segs * 3);
            var vcols = new List<Color32>(1 + segs * 3);
            var uvs   = new List<Vector2>(1 + segs * 3);
            var tris  = new List<int>(segs * 15);
            verts.Add(new Vector3(0f, ys[0], 0f)); norms.Add(Vector3.up); vcols.Add(cols[0]); uvs.Add(Vector2.zero);
            for (int r = 1; r < rads.Length; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rads[r], ys[r], Mathf.Sin(a) * rads[r]));
                    norms.Add(Vector3.up); vcols.Add(cols[r]); uvs.Add(Vector2.zero);
                }
            }
            for (int s = 0; s < segs; s++)
            {
                int sn = (s + 1) % segs;
                tris.Add(0); tris.Add(1 + sn); tris.Add(1 + s);
            }
            for (int r = 0; r < 2; r++)
            {
                int r0 = 1 + r * segs, r1 = r0 + segs;
                for (int s = 0; s < segs; s++)
                {
                    int sn = (s + 1) % segs;
                    tris.Add(r0 + s); tris.Add(r0 + sn); tris.Add(r1 + sn);
                    tris.Add(r0 + s); tris.Add(r1 + sn); tris.Add(r1 + s);
                }
            }
            var m = new Mesh { name = "Real_WhirlpoolSurface" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(vcols); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        static Mesh BuildRealWhirlpoolFoam(Color foamCol)
        {
            var verts = new List<Vector3>(256);
            var norms = new List<Vector3>(256);
            var vcols = new List<Color32>(256);
            var uvs   = new List<Vector2>(256);
            var tris  = new List<int>(384);
            const int arms = 4;
            const int steps = 12;
            for (int arm = 0; arm < arms; arm++)
            {
                float aBase = (arm / (float)arms) * Mathf.PI * 2f;
                int startIdx = verts.Count;
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    float rad = Mathf.Lerp(0.45f, 2.55f, t);
                    float ang = aBase + t * 2.5f;
                    float hw = Mathf.Sin(t * Mathf.PI) * 0.16f + 0.02f;
                    Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    Vector3 c = radial * rad;
                    Color col = new Color(foamCol.r, foamCol.g, foamCol.b, foamCol.a * Mathf.Sin(t * Mathf.PI));
                    verts.Add(c - radial * hw); norms.Add(Vector3.up); vcols.Add(col); uvs.Add(Vector2.zero);
                    verts.Add(c + radial * hw); norms.Add(Vector3.up); vcols.Add(col); uvs.Add(Vector2.zero);
                }
                for (int k = 0; k < steps; k++)
                {
                    int i0 = startIdx + k * 2;
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
                    tris.Add(i0); tris.Add(i0 + 3); tris.Add(i0 + 1);
                }
            }
            var m = new Mesh { name = "Real_WhirlpoolFoam" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(vcols); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        // =====================================================================================
        //  AIRBORNE HAZARDS — REAL CANVAS HOT-AIR / BARRAGE BALLOONS & STEEL RACE PYLON RINGS
        // =====================================================================================

        public static Mesh Balloon(TrackTheme theme, bool altVariant)
        {
            bool isFactory = theme == TrackTheme.RobotFactory;
            string key = (isFactory ? "Balloon_Factory_" : "Balloon_Meadow_") + (altVariant ? "B" : "A");
            return GetOrCreate(key, () => BuildRealMesh("Real_" + key, b =>
            {
                Color goreA = isFactory
                    ? new Color(0.42f, 0.44f, 0.40f)
                    : (altVariant ? new Color(0.58f, 0.24f, 0.22f) : new Color(0.28f, 0.42f, 0.54f));
                Color goreB = isFactory
                    ? new Color(0.32f, 0.34f, 0.31f)
                    : new Color(0.76f, 0.72f, 0.62f);
                Color trimBand = isFactory ? new Color(0.66f, 0.50f, 0.18f) : new Color(0.62f, 0.48f, 0.24f);
                Color ropeCol  = new Color(0.50f, 0.44f, 0.34f);
                Color basketCol = isFactory ? new Color(0.30f, 0.33f, 0.37f) : new Color(0.52f, 0.38f, 0.23f);

                // Stitched canvas linen envelope (teardrop profile fitting SphereCollider radius=1.5).
                b.Surface = RealLook.Linen;
                b.SurfaceTint = 0.08f;
                b.SurfaceShade = 0.08f;
                Vector2[] prof =
                {
                    new Vector2(0.00f, -1.18f), new Vector2(0.28f, -1.15f),
                    new Vector2(0.58f, -0.78f), new Vector2(1.06f, -0.15f),
                    new Vector2(1.30f,  0.42f), new Vector2(1.24f,  0.92f),
                    new Vector2(0.92f,  1.32f), new Vector2(0.42f,  1.52f),
                    new Vector2(0.00f,  1.56f)
                };
                const int gores = 12;
                for (int r = 0; r < prof.Length - 1; r++)
                {
                    float r0 = prof[r].x, y0 = prof[r].y, r1 = prof[r + 1].x, y1 = prof[r + 1].y;
                    bool bandRow = r == 3;
                    for (int g = 0; g < gores; g++)
                    {
                        float a0 = (g / (float)gores) * Mathf.PI * 2f;
                        float a1 = ((g + 1) / (float)gores) * Mathf.PI * 2f;
                        Vector3 p00 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                        Vector3 p01 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                        Vector3 p10 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                        Vector3 p11 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                        float midA = (a0 + a1) * 0.5f;
                        Vector3 rad = new Vector3(Mathf.Cos(midA), 0f, Mathf.Sin(midA));
                        Vector3 outH = rad * (y1 - y0) - Vector3.up * (r1 - r0);
                        Color gc = bandRow ? trimBand : ((g & 1) == 0 ? goreA : goreB);
                        if (r0 <= 1e-4f) AddOrientedTri(b, p00, p10, p11, gc, gc, gc, outH);
                        else if (r1 <= 1e-4f) AddOrientedTri(b, p00, p10, p01, gc, gc, gc, outH);
                        else AddOrientedQuad(b, p00, p10, p11, p01, gc, gc, gc, gc, outH);
                    }
                }

                // Suspension ropes + wicker gondola basket (or riveted steel instrument cage in Sky Factory).
                b.Surface = RealLook.Linen; b.SurfaceShade = 0.14f;
                for (int k = 0; k < 4; k++)
                {
                    float a = (k / 4f) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                    AddBeam(b, new Vector3(Mathf.Cos(a) * 0.32f, -1.12f, Mathf.Sin(a) * 0.32f),
                               new Vector3(Mathf.Cos(a) * 0.28f, -1.62f, Mathf.Sin(a) * 0.28f), 0.03f, 0.03f, ropeCol, 0.08f);
                }
                b.Surface = isFactory ? RealLook.PaintedSteel : RealLook.Planks;
                b.SurfaceTint = 0.40f; b.SurfaceShade = 0.18f;
                AddBevelBox(b, new Vector3(0f, -1.86f, 0f), new Vector3(0.58f, 0.48f, 0.58f), 0.04f, basketCol, 0.14f);

                if (isFactory)
                {
                    // Barrage balloon stabilizer fins!
                    b.Surface = RealLook.Linen; b.SurfaceTint = 0.12f; b.SurfaceShade = 0.14f;
                    for (int f = 0; f < 4; f++)
                    {
                        Quaternion rFin = Quaternion.Euler(0f, f * 90f, 0f);
                        AddBox(b, rFin * new Vector3(1.12f, -0.35f, 0f), new Vector3(0.52f, 0.72f, 0.08f), rFin, goreB, 0.12f);
                    }
                }
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh BoostRingFrame(TrackTheme theme)
        {
            bool isFactory = theme == TrackTheme.RobotFactory;
            return GetOrCreate(isFactory ? "BoostRingFrame_Factory" : "BoostRingFrame_Meadow", () => BuildRealMesh("Real_BoostRingFrame", b =>
            {
                Color steel  = isFactory ? new Color(0.32f, 0.35f, 0.39f) : new Color(0.38f, 0.41f, 0.42f);
                Color accent = isFactory ? new Color(0.68f, 0.54f, 0.18f) : new Color(0.58f, 0.25f, 0.22f);
                Color bolt   = new Color(0.22f, 0.22f, 0.23f);

                b.Surface = isFactory ? RealLook.PaintedSteel : RealLook.RustMetal;
                b.SurfaceTint = 0.26f;
                b.SurfaceShade = 0.12f;

                const int segs = 20;
                const float rIn = 2.52f, rOut = 2.86f, hz = 0.22f;
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                    Vector3 outH = (d0 + d1) * 0.5f;
                    Color fc = (s % 4 == 0) ? accent : steel;
                    AddOrientedQuad(b, d0 * rOut - Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                        d1 * rOut + Vector3.forward * hz, d1 * rOut - Vector3.forward * hz, fc, fc, fc, fc, outH);
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, steel, steel, steel, steel, -outH);
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                        d1 * rOut + Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, fc, fc, fc, fc, Vector3.forward);
                    AddOrientedQuad(b, d0 * rOut - Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rOut - Vector3.forward * hz, fc, fc, fc, fc, Vector3.back);

                    // Bolted steel gusset brackets every 90 deg.
                    if (s % 5 == 0)
                    {
                        Quaternion rot = Quaternion.Euler(0f, 0f, a0 * Mathf.Rad2Deg);
                        AddBox(b, d0 * (rOut + 0.14f), new Vector3(0.32f, 0.22f, 0.50f), rot, bolt, 0.12f);
                    }
                }
                b.SurfaceShade = 0f;
            }));
        }

        public static Mesh BoostRingGlow()
        {
            return GetOrCreate("BoostRingGlow", () => BuildRealMesh("Real_BoostRingGlow", b =>
            {
                b.Surface = RealLook.None;
                const int segs = 20;
                const float rIn = 2.34f, rOut = 2.52f, hz = 0.10f;
                for (int s = 0; s < segs; s++)
                {
                    float a0 = (s / (float)segs) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                    Vector3 d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                    Vector3 outH = (d0 + d1) * 0.5f;
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, Color.white, Color.white, Color.white, Color.white, -outH);
                    AddOrientedQuad(b, d0 * rIn + Vector3.forward * hz, d0 * rOut + Vector3.forward * hz,
                        d1 * rOut + Vector3.forward * hz, d1 * rIn + Vector3.forward * hz, Color.white, Color.white, Color.white, Color.white, Vector3.forward);
                    AddOrientedQuad(b, d0 * rOut - Vector3.forward * hz, d0 * rIn - Vector3.forward * hz,
                        d1 * rIn - Vector3.forward * hz, d1 * rOut - Vector3.forward * hz, Color.white, Color.white, Color.white, Color.white, Vector3.back);
                }
            }));
        }

        public static Mesh WarningSign(TrackTheme theme, bool friendly)
        {
            if (theme == TrackTheme.Riverside) return WarningSign(friendly);
            return GetOrCreate("WarningSign_" + theme + "_" + (friendly ? "B" : "H"), () =>
                BuildRealMesh("Real_WarnSign_" + theme, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                Color faceCol = friendly
                    ? new Color(0.36f, 0.56f, 0.60f, SignFaceAlpha)
                    : new Color(0.74f, 0.60f, 0.24f, SignFaceAlpha);
                Color postCol = ts.UseWoodPost ? new Color(0.42f, 0.33f, 0.22f) : new Color(0.35f, 0.36f, 0.36f);
                Color inkCol  = new Color(0.11f, 0.10f, 0.10f, SignFaceAlpha);

                b.Surface = ts.UseWoodPost ? RealLook.Planks : ts.PaintMetal;
                b.SurfaceTint = 0.34f; b.SurfaceShade = 0.28f;
                AddCylinder(b, new Vector3(0f, 1.2f, 0.08f), 0.10f, 0.09f, 2.4f, 8, 1, postCol, ts.FootTint);

                b.Surface = ts.PaintMetal; b.SurfaceTint = 0.14f; b.SurfaceShade = 0.06f;
                AddBox(b, new Vector3(0f, 2.6f, 0f), new Vector3(2.35f, 2.35f, 0.12f), Quaternion.Euler(0f, 0f, 45f), faceCol, 0.08f);

                b.Surface = RealLook.None; b.SurfaceShade = 0f;
                AddBox(b, new Vector3(0f, 2.80f, -0.09f), new Vector3(0.28f, 1.00f, 0.06f), inkCol, 0.04f);
                AddBox(b, new Vector3(0f, 2.00f, -0.09f), new Vector3(0.28f, 0.28f, 0.06f), inkCol, 0.04f);
            }));
        }

        // =====================================================================================
        //  PART 2 — BELIEVABLE WORLD ANIMALS & MACHINES FOR Monster.cs
        //  All fit SphereCollider(center=(0,1.8,0.4), radius=2.3), face +Z, child-friendly,
        //  zero blood, zero weapons, with glossy real eyes (RealCraftedMat) and machine lamps.
        // =====================================================================================

        static string MonsterSpeciesKey(TrackTheme theme, bool isWater)
        {
            if (isWater)
                return theme == TrackTheme.CandyCanyon ? "Crab" : "Crocodile";
            switch (theme)
            {
                case TrackTheme.Swamp:        return "Crocodile";
                case TrackTheme.Volcano:      return "LavaTortoise";
                case TrackTheme.Glacier:      return "PolarBear";
                case TrackTheme.Farm:         return "HighlandBull";
                case TrackTheme.SunnyMeadow:
                case TrackTheme.Forest:       return "WoodlandBear";
                case TrackTheme.Dunes:
                case TrackTheme.Mesa:         return "DesertTortoise";
                case TrackTheme.Beach:        return "Crab";
                case TrackTheme.RobotFactory: return "FactoryBot";
                case TrackTheme.NeonCity:     return "CitySweeper";
                case TrackTheme.Mine:         return "MineBorer";
                case TrackTheme.CandyCanyon:  return "GingerBear";
                default:                      return "Riverside";
            }
        }

        public static Mesh RoadMonster(TrackTheme theme, bool isWater)
        {
            string sp = MonsterSpeciesKey(theme, isWater);
            if (sp == "Riverside") return RoadMonster();

            return GetOrCreate("RoadMonster_" + sp + "_" + theme, () => BuildRealMesh("Real_Monster_" + sp, b =>
            {
                ThemeSurfaces ts = SurfacesFor(theme);
                switch (sp)
                {
                    case "Crocodile":      BuildRealCrocodile(b, theme); break;
                    case "LavaTortoise":   BuildRealLavaTortoise(b); break;
                    case "PolarBear":      BuildRealPolarBear(b); break;
                    case "HighlandBull":   BuildRealHighlandBull(b); break;
                    case "WoodlandBear":   BuildRealWoodlandBear(b, theme); break;
                    case "DesertTortoise": BuildRealDesertTortoise(b, theme); break;
                    case "Crab":           BuildRealCoastalCrab(b, theme); break;
                    case "FactoryBot":     BuildRealFactoryBot(b); break;
                    case "CitySweeper":    BuildRealCitySweeper(b); break;
                    case "MineBorer":      BuildRealMineBorer(b); break;
                    case "GingerBear":     BuildRealGingerBear(b); break;
                    default:               BuildRealWoodlandBear(b, theme); break;
                }
                b.SurfaceShade = 0f;
            }));
        }

        static void BuildRealCrocodile(SceneryMeshBuilder b, TrackTheme theme)
        {
            // Friendly crouched swamp/river crocodile facing +Z with armoured dorsal scutes & wet olive scales.
            Color scaleDark = new Color(0.18f, 0.25f, 0.14f);
            Color scaleMid  = new Color(0.26f, 0.34f, 0.20f);
            Color scaleTop  = new Color(0.32f, 0.40f, 0.24f);
            Color belly     = new Color(0.64f, 0.60f, 0.44f);
            Color scute     = new Color(0.15f, 0.21f, 0.12f);

            int scaleSurf = theme == TrackTheme.Swamp ? RealLook.Bark : RealLook.Leather;
            b.Surface = scaleSurf; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.16f;

            // Muscular low arched torso & broad cream underbelly.
            AddUvEllipsoid(b, new Vector3(0f, 1.45f, -0.15f), new Vector3(1.55f, 1.05f, 2.05f), Quaternion.identity, 14, 8, scaleMid, belly, scaleTop);

            // Broad ridged crocodile head & rounded friendly snout extending along +Z!
            AddUvEllipsoid(b, new Vector3(0f, 1.72f, 1.72f), new Vector3(1.02f, 0.64f, 0.96f), Quaternion.identity, 12, 6, scaleMid, belly, scaleTop);
            AddBevelBox(b, new Vector3(0f, 1.48f, 2.65f), new Vector3(1.26f, 0.56f, 1.38f), 0.16f, scaleMid, 0.14f, scaleTop);
            // Lower jaw & nostrils.
            AddBevelBox(b, new Vector3(0f, 1.18f, 2.55f), new Vector3(1.12f, 0.26f, 1.24f), 0.08f, belly, 0.10f);
            AddUvEllipsoid(b, new Vector3(-0.34f, 1.78f, 3.16f), new Vector3(0.16f, 0.10f, 0.16f), Quaternion.identity, 8, 4, scaleDark, scaleDark, scaleTop);
            AddUvEllipsoid(b, new Vector3( 0.34f, 1.78f, 3.16f), new Vector3(0.16f, 0.10f, 0.16f), Quaternion.identity, 8, 4, scaleDark, scaleDark, scaleTop);
            // Raised brow eye ridges!
            AddUvEllipsoid(b, new Vector3(-0.56f, 2.26f, 1.78f), new Vector3(0.28f, 0.22f, 0.30f), Quaternion.identity, 8, 4, scaleTop, scaleMid, scaleTop);
            AddUvEllipsoid(b, new Vector3( 0.56f, 2.26f, 1.78f), new Vector3(0.28f, 0.22f, 0.30f), Quaternion.identity, 8, 4, scaleTop, scaleMid, scaleTop);

            // Dorsal osteoderm scale scutes along spine & sweeping curved tail behind!
            b.Surface = RealLook.Leather; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.12f;
            for (int k = 0; k < 6; k++)
            {
                float z = 1.05f - k * 0.56f;
                float y = 2.38f - Mathf.Abs(z + 0.15f) * 0.18f;
                AddBox(b, new Vector3(-0.34f, y, z), new Vector3(0.26f, 0.22f, 0.36f), Quaternion.Euler(10f, 0f, 14f), scute, 0.12f);
                AddBox(b, new Vector3( 0.34f, y, z), new Vector3(0.26f, 0.22f, 0.36f), Quaternion.Euler(10f, 0f, -14f), scute, 0.12f);
            }
            // Sweeping scaled tail curving back to the side.
            AddUvEllipsoid(b, new Vector3(0.32f, 1.10f, -2.35f), new Vector3(0.84f, 0.62f, 1.15f), Quaternion.Euler(0f, 22f, 0f), 10, 6, scaleMid, belly, scaleTop);
            AddUvEllipsoid(b, new Vector3(1.15f, 0.80f, -3.30f), new Vector3(0.52f, 0.42f, 0.96f), Quaternion.Euler(0f, 44f, 0f), 8, 5, scaleDark, belly, scaleMid);

            // 4 sturdy splayed crocodile legs planted solidly on the ground.
            b.SurfaceShade = 0.32f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddUvEllipsoid(b, new Vector3(sx * 1.56f, 0.72f,  1.02f), new Vector3(0.54f, 0.62f, 0.58f), Quaternion.Euler(0f, 0f, sx * 18f), 10, 5, scaleMid, scaleDark, scaleTop);
                AddUvEllipsoid(b, new Vector3(sx * 1.72f, 0.26f,  1.26f), new Vector3(0.56f, 0.28f, 0.68f), Quaternion.identity, 8, 4, scaleDark, scaleDark, scaleMid);
                AddUvEllipsoid(b, new Vector3(sx * 1.52f, 0.72f, -1.05f), new Vector3(0.56f, 0.64f, 0.62f), Quaternion.Euler(0f, 0f, sx * 16f), 10, 5, scaleMid, scaleDark, scaleTop);
                AddUvEllipsoid(b, new Vector3(sx * 1.68f, 0.26f, -0.92f), new Vector3(0.58f, 0.28f, 0.70f), Quaternion.identity, 8, 4, scaleDark, scaleDark, scaleMid);
            }
        }

        static void BuildRealLavaTortoise(SceneryMeshBuilder b)
        {
            // Volcanic basalt-plated lava tortoise / magma lizard: dark igneous armor plates, sturdy legs, calm snout.
            Color basalt  = new Color(0.18f, 0.16f, 0.18f);
            Color ridge   = new Color(0.28f, 0.23f, 0.24f);
            Color skin    = new Color(0.24f, 0.18f, 0.16f);
            Color ember   = new Color(0.54f, 0.20f, 0.09f);

            b.Surface = RealLook.Rock; b.SurfaceTint = 0.36f; b.SurfaceShade = 0.18f;
            // Heavy domed basalt carapace with faceted igneous ridge plates.
            AddUvEllipsoid(b, new Vector3(0f, 1.85f, -0.10f), new Vector3(2.05f, 1.52f, 2.08f), Quaternion.identity, 12, 7, basalt, ember, ridge);
            for (int k = 0; k < 5; k++)
            {
                float a = (k / 5f) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 1.10f, 2.60f, -0.10f + Mathf.Sin(a) * 1.10f);
                AddBevelBox(b, p, new Vector3(0.86f, 0.42f, 0.86f), 0.10f, ridge, 0.16f);
            }
            AddBevelBox(b, new Vector3(0f, 3.22f, -0.10f), new Vector3(1.12f, 0.44f, 1.12f), 0.12f, ridge, 0.16f);

            // Friendly broad armored lizard head & heavy legs.
            b.Surface = RealLook.BurntGround; b.SurfaceTint = 0.30f; b.SurfaceShade = 0.22f;
            AddUvEllipsoid(b, new Vector3(0f, 1.58f, 2.15f), new Vector3(0.86f, 0.68f, 1.04f), Quaternion.identity, 10, 6, skin, basalt, ridge);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddCylinder(b, new Vector3(sx * 1.48f, 0.64f,  1.05f), 0.56f, 0.48f, 1.24f, 10, 1, skin, basalt);
                AddCylinder(b, new Vector3(sx * 1.44f, 0.64f, -1.15f), 0.58f, 0.50f, 1.24f, 10, 1, skin, basalt);
            }
        }

        static void BuildRealPolarBear(SceneryMeshBuilder b)
        {
            // Big friendly shaggy alpine polar bear sitting crouched beside the snow road!
            Color furSun  = new Color(0.86f, 0.89f, 0.92f);
            Color furMid  = new Color(0.76f, 0.81f, 0.86f);
            Color furShad = new Color(0.56f, 0.64f, 0.72f);
            Color noseBlk = new Color(0.14f, 0.14f, 0.16f);

            b.Surface = RealLook.Snow; b.SurfaceTint = 0.26f; b.SurfaceShade = 0.10f;
            // Broad chunky bear torso & shoulders.
            AddUvEllipsoid(b, new Vector3(0f, 1.85f, -0.15f), new Vector3(1.92f, 1.72f, 1.80f), Quaternion.identity, 14, 8, furMid, furShad, furSun);
            AddUvEllipsoid(b, new Vector3(0f, 2.65f,  0.42f), new Vector3(1.42f, 1.05f, 1.22f), Quaternion.identity, 12, 6, furMid, furShad, furSun);
            // Friendly head, muzzle & round bear ears!
            AddUvEllipsoid(b, new Vector3(0f, 3.05f,  1.28f), new Vector3(0.92f, 0.84f, 0.96f), Quaternion.identity, 12, 6, furSun, furMid, furSun);
            AddUvEllipsoid(b, new Vector3(0f, 2.86f,  2.08f), new Vector3(0.52f, 0.42f, 0.56f), Quaternion.identity, 10, 5, furSun, furMid, furSun);
            AddUvEllipsoid(b, new Vector3(-0.68f, 3.74f, 1.02f), new Vector3(0.28f, 0.28f, 0.18f), Quaternion.identity, 8, 4, furMid, furShad, furSun);
            AddUvEllipsoid(b, new Vector3( 0.68f, 3.74f, 1.02f), new Vector3(0.28f, 0.28f, 0.18f), Quaternion.identity, 8, 4, furMid, furShad, furSun);

            // Big sturdy forelegs & paws.
            b.SurfaceShade = 0.22f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddUvEllipsoid(b, new Vector3(sx * 1.48f, 1.38f, 0.78f), new Vector3(0.62f, 1.12f, 0.64f), Quaternion.Euler(14f, 0f, sx * 12f), 10, 5, furMid, furShad, furSun);
                AddUvEllipsoid(b, new Vector3(sx * 1.36f, 0.34f, 1.15f), new Vector3(0.66f, 0.34f, 0.80f), Quaternion.identity, 10, 4, furShad, furShad, furMid);
                AddUvEllipsoid(b, new Vector3(sx * 1.32f, 0.44f, -0.95f), new Vector3(0.68f, 0.44f, 0.82f), Quaternion.identity, 10, 4, furShad, furShad, furMid);
            }

            // Black leathery nose pad!
            b.Surface = RealLook.Leather; b.SurfaceTint = 0.18f; b.SurfaceShade = 0.08f;
            AddUvEllipsoid(b, new Vector3(0f, 2.98f, 2.58f), new Vector3(0.24f, 0.18f, 0.16f), Quaternion.identity, 8, 4, noseBlk, noseBlk, noseBlk);
        }

        static void BuildRealHighlandBull(SceneryMeshBuilder b)
        {
            // Sturdy shaggy Highland ox / farm bull: russet coat, sweeping cream horns, brass nose ring, hooves.
            Color coatMid  = new Color(0.46f, 0.27f, 0.16f);
            Color coatDark = new Color(0.28f, 0.16f, 0.10f);
            Color coatTop  = new Color(0.56f, 0.35f, 0.22f);
            Color hornCol  = new Color(0.78f, 0.74f, 0.62f);
            Color hoofCol  = new Color(0.18f, 0.16f, 0.15f);
            Color brass    = new Color(0.66f, 0.52f, 0.24f);

            b.Surface = RealLook.Thatch; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.16f;
            AddUvEllipsoid(b, new Vector3(0f, 1.88f, -0.25f), new Vector3(1.62f, 1.38f, 2.05f), Quaternion.identity, 14, 8, coatMid, coatDark, coatTop);
            AddUvEllipsoid(b, new Vector3(0f, 2.38f,  0.95f), new Vector3(1.32f, 1.15f, 1.10f), Quaternion.identity, 12, 6, coatMid, coatDark, coatTop);
            // Broad head & shaggy forehead tuft!
            b.Surface = RealLook.Leather; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.12f;
            AddUvEllipsoid(b, new Vector3(0f, 2.28f, 1.98f), new Vector3(0.86f, 0.84f, 0.96f), Quaternion.identity, 12, 6, coatMid, coatDark, coatTop);
            AddUvEllipsoid(b, new Vector3(0f, 1.92f, 2.66f), new Vector3(0.62f, 0.46f, 0.48f), Quaternion.identity, 10, 5, new Color(0.36f, 0.24f, 0.18f), coatDark, coatMid);
            // Sturdy legs & dark hooves.
            b.SurfaceShade = 0.28f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddCylinder(b, new Vector3(sx * 1.05f, 0.88f,  0.95f), 0.36f, 0.44f, 1.56f, 10, 1, coatDark, coatMid);
                AddCylinder(b, new Vector3(sx * 1.05f, 0.16f,  0.95f), 0.40f, 0.36f, 0.32f, 10, 1, hoofCol, hoofCol);
                AddCylinder(b, new Vector3(sx * 1.05f, 0.88f, -1.25f), 0.36f, 0.46f, 1.56f, 10, 1, coatDark, coatMid);
                AddCylinder(b, new Vector3(sx * 1.05f, 0.16f, -1.25f), 0.40f, 0.36f, 0.32f, 10, 1, hoofCol, hoofCol);
            }
            // Curved pale horns & brass nose ring.
            b.Surface = RealLook.WornPlaster; b.SurfaceTint = 0.14f; b.SurfaceShade = 0.06f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddBeam(b, new Vector3(sx * 0.64f, 2.86f, 1.85f), new Vector3(sx * 1.58f, 3.12f, 2.02f), 0.24f, 0.24f, hornCol, 0.10f);
                AddBeam(b, new Vector3(sx * 1.54f, 3.10f, 2.02f), new Vector3(sx * 1.82f, 3.68f, 2.28f), 0.16f, 0.16f, hornCol, 0.08f);
            }
            b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.18f;
            AddCylinder(b, new Vector3(0f, 1.66f, 3.04f), 0.18f, 0.18f, 0.07f, 10, 2, brass, brass);
        }

        static void BuildRealWoodlandBear(SceneryMeshBuilder b, TrackTheme theme)
        {
            // Gentle woodland brown bear seated beside the meadow / forest verge!
            Color furMid  = theme == TrackTheme.Forest ? new Color(0.32f, 0.22f, 0.14f) : new Color(0.40f, 0.28f, 0.18f);
            Color furDark = Palette.Darker(furMid, 0.30f);
            Color furTop  = Palette.Lighter(furMid, 0.12f);
            Color snout   = new Color(0.56f, 0.45f, 0.32f);
            Color noseBlk = new Color(0.14f, 0.12f, 0.12f);

            b.Surface = RealLook.Bark; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.16f;
            AddUvEllipsoid(b, new Vector3(0f, 1.82f, -0.15f), new Vector3(1.90f, 1.68f, 1.76f), Quaternion.identity, 14, 8, furMid, furDark, furTop);
            AddUvEllipsoid(b, new Vector3(0f, 2.62f,  0.42f), new Vector3(1.40f, 1.02f, 1.18f), Quaternion.identity, 12, 6, furMid, furDark, furTop);
            AddUvEllipsoid(b, new Vector3(0f, 3.04f,  1.26f), new Vector3(0.92f, 0.84f, 0.94f), Quaternion.identity, 12, 6, furMid, furDark, furTop);
            AddUvEllipsoid(b, new Vector3(-0.68f, 3.74f, 1.00f), new Vector3(0.28f, 0.28f, 0.18f), Quaternion.identity, 8, 4, furMid, furDark, furTop);
            AddUvEllipsoid(b, new Vector3( 0.68f, 3.74f, 1.00f), new Vector3(0.28f, 0.28f, 0.18f), Quaternion.identity, 8, 4, furMid, furDark, furTop);

            b.Surface = RealLook.Leather; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.12f;
            AddUvEllipsoid(b, new Vector3(0f, 2.84f, 2.04f), new Vector3(0.52f, 0.42f, 0.56f), Quaternion.identity, 10, 5, snout, furMid, snout);
            AddUvEllipsoid(b, new Vector3(0f, 2.96f, 2.54f), new Vector3(0.22f, 0.16f, 0.15f), Quaternion.identity, 8, 4, noseBlk, noseBlk, noseBlk);

            b.Surface = RealLook.Bark; b.SurfaceShade = 0.26f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddUvEllipsoid(b, new Vector3(sx * 1.46f, 1.34f, 0.78f), new Vector3(0.60f, 1.10f, 0.62f), Quaternion.Euler(14f, 0f, sx * 12f), 10, 5, furMid, furDark, furTop);
                AddUvEllipsoid(b, new Vector3(sx * 1.34f, 0.34f, 1.14f), new Vector3(0.64f, 0.34f, 0.78f), Quaternion.identity, 10, 4, furDark, furDark, furMid);
                AddUvEllipsoid(b, new Vector3(sx * 1.30f, 0.44f, -0.94f), new Vector3(0.66f, 0.44f, 0.80f), Quaternion.identity, 10, 4, furDark, furDark, furMid);
            }
        }

        static void BuildRealDesertTortoise(SceneryMeshBuilder b, TrackTheme theme)
        {
            // Giant friendly desert tortoise: faceted domed scute carapace, wrinkled leathery neck & legs, dusty feet.
            bool mesa = theme == TrackTheme.Mesa;
            Color shellMid  = mesa ? new Color(0.54f, 0.35f, 0.23f) : new Color(0.56f, 0.46f, 0.30f);
            Color shellDark = Palette.Darker(shellMid, 0.28f);
            Color shellTop  = Palette.Lighter(shellMid, 0.14f);
            Color skinCol   = new Color(0.42f, 0.37f, 0.27f);
            Color footDust  = mesa ? new Color(0.50f, 0.33f, 0.22f) : new Color(0.60f, 0.51f, 0.35f);

            b.Surface = mesa ? RealLook.RedRock : RealLook.Sandstone;
            b.SurfaceTint = 0.36f; b.SurfaceShade = 0.16f;
            AddUvEllipsoid(b, new Vector3(0f, 1.85f, -0.10f), new Vector3(2.05f, 1.48f, 2.15f), Quaternion.identity, 14, 7, shellMid, shellDark, shellTop);
            // Sculpted hexagonal carapace scute bosses!
            for (int k = 0; k < 6; k++)
            {
                float a = (k / 6f) * Mathf.PI * 2f;
                AddBevelBox(b, new Vector3(Mathf.Cos(a) * 1.10f, 2.52f, -0.10f + Mathf.Sin(a) * 1.15f),
                    new Vector3(0.78f, 0.32f, 0.78f), 0.10f, shellTop, 0.14f);
            }
            AddBevelBox(b, new Vector3(0f, 3.16f, -0.10f), new Vector3(1.06f, 0.36f, 1.06f), 0.12f, shellTop, 0.14f);

            b.Surface = RealLook.Leather; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.20f;
            AddBeam(b, new Vector3(0f, 1.35f, 1.65f), new Vector3(0f, 1.68f, 2.38f), 0.62f, 0.62f, skinCol, 0.12f);
            AddUvEllipsoid(b, new Vector3(0f, 1.76f, 2.66f), new Vector3(0.58f, 0.48f, 0.68f), Quaternion.identity, 10, 6, skinCol, shellDark, Palette.Lighter(skinCol, 0.08f));
            b.SurfaceShade = 0.30f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddCylinder(b, new Vector3(sx * 1.48f, 0.62f,  1.05f), 0.52f, 0.44f, 1.24f, 10, 1, skinCol, footDust);
                AddCylinder(b, new Vector3(sx * 1.44f, 0.62f, -1.15f), 0.54f, 0.46f, 1.24f, 10, 1, skinCol, footDust);
            }
        }

        static void BuildRealCoastalCrab(SceneryMeshBuilder b, TrackTheme theme)
        {
            // Giant coastal rock crab: textured terracotta carapace, 6 jointed legs, two blunt rounded pincers, eyestalks!
            Color shellMain = new Color(0.58f, 0.28f, 0.19f);
            Color shellDark = new Color(0.38f, 0.18f, 0.13f);
            Color bellySand = new Color(0.74f, 0.66f, 0.50f);

            b.Surface = RealLook.StoneBlock; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.14f;
            AddUvEllipsoid(b, new Vector3(0f, 1.68f, 0.05f), new Vector3(2.22f, 1.12f, 1.68f), Quaternion.identity, 14, 7, shellMain, bellySand, Palette.Lighter(shellMain, 0.10f));
            // Perched eyestalks!
            AddCylinder(b, new Vector3(-0.62f, 2.72f, 1.24f), 0.12f, 0.10f, 0.72f, 8, 1, shellMain);
            AddCylinder(b, new Vector3( 0.62f, 2.72f, 1.24f), 0.12f, 0.10f, 0.72f, 8, 1, shellMain);

            // 6 jointed coastal crab legs (3 per side) planting firmly on the sand/water!
            b.Surface = RealLook.Leather; b.SurfaceTint = 0.22f; b.SurfaceShade = 0.22f;
            float[] legZs = { 0.72f, -0.08f, -0.88f };
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int k = 0; k < 3; k++)
                {
                    Vector3 hip  = new Vector3(sx * 1.85f, 1.38f, legZs[k]);
                    Vector3 knee = new Vector3(sx * 2.48f, 1.66f, legZs[k] * 1.10f);
                    Vector3 foot = new Vector3(sx * 2.26f, 0.14f, legZs[k] * 1.15f);
                    AddBeam(b, hip, knee, 0.26f, 0.26f, shellMain, 0.12f);
                    AddBeam(b, knee, foot, 0.20f, 0.20f, shellDark, 0.14f);
                }
                // Two big rounded friendly blunt crab claws tucked forward!
                Vector3 sh = new Vector3(sx * 1.56f, 1.48f, 1.22f);
                Vector3 el = new Vector3(sx * 1.98f, 1.62f, 2.10f);
                AddBeam(b, sh, el, 0.40f, 0.40f, shellMain, 0.12f);
                AddUvEllipsoid(b, new Vector3(sx * 1.48f, 1.68f, 2.66f), new Vector3(0.64f, 0.56f, 0.78f),
                    Quaternion.Euler(0f, -sx * 26f, 0f), 10, 6, shellMain, bellySand, Palette.Lighter(shellMain, 0.10f));
            }
        }

        static void BuildRealFactoryBot(SceneryMeshBuilder b)
        {
            // Heavy worn industrial claw-loader robot: bolted painted steel, hydraulic rods, rubber hoses, chipped hazard chest!
            Color steelMid  = new Color(0.36f, 0.40f, 0.44f);
            Color steelDark = new Color(0.22f, 0.24f, 0.27f);
            Color warnYel   = new Color(0.68f, 0.54f, 0.18f);
            Color piston    = new Color(0.66f, 0.69f, 0.72f);
            Color hose      = new Color(0.14f, 0.14f, 0.16f);

            // Squat tracked/footed base + bolted torso chassis!
            b.Surface = RealLook.TreadPlate; b.SurfaceTint = 0.28f; b.SurfaceShade = 0.28f;
            AddBevelBox(b, new Vector3(-1.12f, 0.44f, 0.15f), new Vector3(0.92f, 0.88f, 2.35f), 0.08f, steelDark, 0.14f);
            AddBevelBox(b, new Vector3( 1.12f, 0.44f, 0.15f), new Vector3(0.92f, 0.88f, 2.35f), 0.08f, steelDark, 0.14f);

            b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.26f; b.SurfaceShade = 0.14f;
            AddBevelBox(b, new Vector3(0f, 2.02f, 0f), new Vector3(2.85f, 2.28f, 2.24f), 0.12f, steelMid, 0.14f);
            // Chipped yellow hazard chest bumper plate!
            AddBevelBox(b, new Vector3(0f, 1.72f, 1.18f), new Vector3(2.34f, 0.82f, 0.22f), 0.06f, warnYel, 0.12f);
            // Bolted sensor head housing with protective brow visor!
            AddBevelBox(b, new Vector3(0f, 3.55f, 0.28f), new Vector3(1.86f, 0.88f, 1.38f), 0.08f, steelDark, 0.12f);

            // Hydraulic shoulder actuators, shiny piston rods, rubber hoses & blunt industrial gripper arms!
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.Surface = RealLook.PaintedSteel; b.SurfaceShade = 0.16f;
                AddCylinder(b, new Vector3(sx * 1.72f, 2.48f, 0.10f), 0.42f, 0.42f, 0.72f, 10, 0, warnYel, steelDark);
                AddBeam(b, new Vector3(sx * 1.94f, 2.42f, 0.24f), new Vector3(sx * 2.04f, 1.56f, 1.46f), 0.44f, 0.44f, steelMid, 0.14f);
                // Blunt rounded rubber-padded bumper clamp hands (friendly, zero weapons!).
                b.Surface = RealLook.RubberTile; b.SurfaceShade = 0.22f;
                AddBevelBox(b, new Vector3(sx * 1.84f, 1.44f, 1.96f), new Vector3(0.68f, 0.64f, 0.78f), 0.10f, steelDark, 0.12f);
                // Hydraulic piston + looped black rubber hose!
                b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.12f; b.SurfaceShade = 0.06f;
                AddBeam(b, new Vector3(sx * 1.35f, 2.86f, 0.65f), new Vector3(sx * 1.96f, 2.02f, 1.12f), 0.14f, 0.14f, piston, 0.08f);
                b.Surface = RealLook.RubberTile; b.SurfaceTint = 0.20f; b.SurfaceShade = 0.22f;
                AddBeam(b, new Vector3(sx * 1.42f, 2.98f, -0.35f), new Vector3(sx * 1.98f, 2.75f, -0.60f), 0.12f, 0.12f, hose, 0.08f);
                AddBeam(b, new Vector3(sx * 1.98f, 2.75f, -0.60f), new Vector3(sx * 1.65f, 1.68f, -0.45f), 0.12f, 0.12f, hose, 0.08f);
            }
        }

        static void BuildRealCitySweeper(SceneryMeshBuilder b)
        {
            // Autonomous urban roadworks sweeper-bot: dark painted steel municipal body, rubber bumper skirts, striped shield.
            Color bodyDark = new Color(0.24f, 0.27f, 0.32f);
            Color bodyMid  = new Color(0.34f, 0.38f, 0.44f);
            Color warnOrg  = new Color(0.66f, 0.34f, 0.18f);
            Color warnWht  = new Color(0.76f, 0.76f, 0.72f);
            Color rubber   = new Color(0.15f, 0.15f, 0.17f);

            b.Surface = RealLook.RubberTile; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.30f;
            AddBevelBox(b, new Vector3(0f, 0.42f, 0.10f), new Vector3(3.15f, 0.78f, 2.65f), 0.12f, rubber, 0.12f);

            b.Surface = RealLook.PaintedSteel; b.SurfaceTint = 0.24f; b.SurfaceShade = 0.14f;
            AddBevelBox(b, new Vector3(0f, 1.92f, 0f), new Vector3(2.90f, 2.25f, 2.30f), 0.14f, bodyDark, 0.14f, bodyMid);
            // Striped roadworks safety panel on front!
            for (int k = 0; k < 5; k++)
            {
                float x = Mathf.Lerp(-1.02f, 1.02f, k / 4f);
                AddBox(b, new Vector3(x, 1.56f, 1.18f), new Vector3(0.46f, 0.56f, 0.12f), (k & 1) == 0 ? warnOrg : warnWht, 0.10f);
            }
            // Side broom/bumper pods + rooftop beacon housing.
            for (int sx = -1; sx <= 1; sx += 2)
                AddCylinder(b, new Vector3(sx * 1.62f, 1.25f, 1.05f), 0.48f, 0.48f, 0.96f, 10, 1, bodyMid, rubber);
            AddCylinder(b, new Vector3(0f, 3.16f, 0.20f), 0.38f, 0.34f, 0.28f, 10, 1, bodyDark, bodyDark);
        }

        static void BuildRealMineBorer(SceneryMeshBuilder b)
        {
            // Heavy dusty subterranean rock-loader / tunnel-borer machine with bolted armor hood & blunt ribbed bumper!
            Color ironDark = new Color(0.24f, 0.24f, 0.26f);
            Color ironRust = new Color(0.36f, 0.28f, 0.22f);
            Color dustFoot = new Color(0.30f, 0.30f, 0.33f);
            Color warnYel  = new Color(0.66f, 0.52f, 0.18f);

            b.Surface = RealLook.TreadPlate; b.SurfaceTint = 0.28f; b.SurfaceShade = 0.30f;
            AddBevelBox(b, new Vector3(-1.18f, 0.48f, 0f), new Vector3(0.86f, 0.92f, 2.48f), 0.08f, dustFoot, 0.14f);
            AddBevelBox(b, new Vector3( 1.18f, 0.48f, 0f), new Vector3(0.86f, 0.92f, 2.48f), 0.08f, dustFoot, 0.14f);

            b.Surface = RealLook.RustMetal; b.SurfaceTint = 0.28f; b.SurfaceShade = 0.16f;
            AddBevelBox(b, new Vector3(0f, 1.98f, -0.10f), new Vector3(2.80f, 2.15f, 2.20f), 0.14f, ironRust, 0.14f, ironDark);
            // Blunt horizontal ribbed ore-pusher drum on front!
            AddCylinder(b, new Vector3(0f, 1.48f, 1.45f), 0.72f, 0.72f, 2.55f, 12, 0, ironDark, warnYel);
            // Armored headlamp hood on top.
            AddBevelBox(b, new Vector3(0f, 3.24f, 0.35f), new Vector3(1.18f, 0.72f, 1.06f), 0.08f, warnYel, 0.12f);
        }

        static void BuildRealGingerBear(SceneryMeshBuilder b)
        {
            // Pastry-chef sculpted gingerbread / baked biscuit bear with piped icing buttons, wafer cuffs & chocolate vest!
            Color biscuit  = new Color(0.68f, 0.46f, 0.24f);
            Color crust    = new Color(0.50f, 0.31f, 0.15f);
            Color choco    = new Color(0.24f, 0.12f, 0.06f);
            Color icing    = new Color(0.88f, 0.85f, 0.78f);

            b.Surface = RealLook.Biscuit; b.SurfaceTint = 0.40f; b.SurfaceShade = 0.14f;
            AddUvEllipsoid(b, new Vector3(0f, 1.92f, 0f), new Vector3(1.96f, 1.82f, 1.56f), Quaternion.identity, 14, 8, biscuit, crust, Palette.Lighter(biscuit, 0.08f));
            AddUvEllipsoid(b, new Vector3(0f, 3.32f, 0.38f), new Vector3(1.12f, 1.02f, 0.98f), Quaternion.identity, 12, 6, biscuit, crust, Palette.Lighter(biscuit, 0.08f));
            AddUvEllipsoid(b, new Vector3(-0.88f, 4.18f, 0.22f), new Vector3(0.36f, 0.36f, 0.22f), Quaternion.identity, 8, 4, biscuit, crust, biscuit);
            AddUvEllipsoid(b, new Vector3( 0.88f, 4.18f, 0.22f), new Vector3(0.36f, 0.36f, 0.22f), Quaternion.identity, 8, 4, biscuit, crust, biscuit);

            // Chocolate dipped paws & legs!
            b.Surface = RealLook.Chocolate; b.SurfaceTint = 0.32f; b.SurfaceShade = 0.18f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddUvEllipsoid(b, new Vector3(sx * 1.98f, 2.05f, 0.56f), new Vector3(0.54f, 0.96f, 0.52f), Quaternion.Euler(0f, 0f, sx * 32f), 10, 5, biscuit, choco, biscuit);
                AddUvEllipsoid(b, new Vector3(sx * 0.98f, 0.42f, 0.36f), new Vector3(0.68f, 0.42f, 0.78f), Quaternion.identity, 10, 4, choco, choco, biscuit);
            }

            // Piped icing collar, buttons & friendly smile!
            b.Surface = RealLook.Icing; b.SurfaceTint = 0.16f; b.SurfaceShade = 0.04f;
            AddUvEllipsoid(b, new Vector3(0f, 2.52f, 1.12f), new Vector3(0.76f, 0.22f, 0.32f), Quaternion.identity, 10, 4, icing, icing, icing);
            AddUvEllipsoid(b, new Vector3(0f, 1.94f, 1.56f), new Vector3(0.24f, 0.24f, 0.14f), Quaternion.identity, 8, 4, icing, icing, icing);
            AddUvEllipsoid(b, new Vector3(0f, 1.32f, 1.50f), new Vector3(0.24f, 0.24f, 0.14f), Quaternion.identity, 8, 4, icing, icing, icing);
            // Friendly cream icing mouth curve.
            AddBox(b, new Vector3(0f, 2.94f, 1.32f), new Vector3(0.68f, 0.14f, 0.12f), icing, 0.04f);
        }

        /// <summary>
        /// Glossy real eyes (wet iris + subtle sclera catchlight) built for <see cref="RealCraftedMat"/>
        /// so animals &amp; pastry creatures have lifelike wet specular highlights on their eyes.
        /// </summary>
        public static Mesh RoadMonsterEyes(TrackTheme theme, bool isWater)
        {
            string sp = MonsterSpeciesKey(theme, isWater);
            if (sp == "FactoryBot" || sp == "CitySweeper" || sp == "MineBorer")
                return null; // industrial machines use RealLook.Glow work-lamps instead of animal eyes

            return GetOrCreate("RoadMonsterEyes_" + sp, () =>
            {
                Vector3 leftPos;
                float radius;
                Color32 irisCol;
                switch (sp)
                {
                    case "Crocodile":
                        leftPos = new Vector3(-0.56f, 2.28f, 2.02f);
                        radius = 0.21f;
                        irisCol = new Color32(158, 122, 34, 242); // glossy golden-amber reptile eye
                        break;
                    case "LavaTortoise":
                        leftPos = new Vector3(-0.48f, 1.82f, 2.98f);
                        radius = 0.18f;
                        irisCol = new Color32(198, 92, 24, 244);
                        break;
                    case "PolarBear":
                    case "WoodlandBear":
                        leftPos = new Vector3(-0.44f, 3.22f, 2.04f);
                        radius = 0.18f;
                        irisCol = new Color32(36, 28, 22, 245); // wet dark mammal eye
                        break;
                    case "HighlandBull":
                        leftPos = new Vector3(-0.54f, 2.48f, 2.74f);
                        radius = 0.19f;
                        irisCol = new Color32(42, 30, 22, 245);
                        break;
                    case "DesertTortoise":
                        leftPos = new Vector3(-0.36f, 1.88f, 3.18f);
                        radius = 0.16f;
                        irisCol = new Color32(48, 38, 26, 242);
                        break;
                    case "Crab":
                        leftPos = new Vector3(-0.62f, 3.10f, 1.32f);
                        radius = 0.20f;
                        irisCol = new Color32(28, 28, 32, 248); // glossy black crab stalk eyes
                        break;
                    case "GingerBear":
                        leftPos = new Vector3(-0.44f, 3.48f, 1.28f);
                        radius = 0.20f;
                        irisCol = new Color32(44, 24, 14, 242); // glossy dark chocolate drops
                        break;
                    default: // Riverside clay effigy glossy glaze eyes
                        leftPos = new Vector3(-0.85f, 3.28f, 2.00f);
                        radius = 0.24f;
                        irisCol = new Color32(32, 28, 30, 242);
                        break;
                }

                var verts = new List<Vector3>(256);
                var norms = new List<Vector3>(256);
                var cols = new List<Color32>(256);
                var extras = new List<Vector4>(256);
                var surfUvs = new List<Vector4>(256);
                var tris = new List<int>(512);
                Vector4 eyeExtra = new Vector4(0.05f, 0f, 1f, 0f);
                Color32 pupilCol = new Color32(14, 12, 14, 248);

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 center = new Vector3(side * Mathf.Abs(leftPos.x), leftPos.y, leftPos.z);
                    AddCraftedEyeBall(verts, norms, cols, extras, surfUvs, tris, center, radius, irisCol, pupilCol, eyeExtra);
                }

                var mesh = new Mesh { name = "Real_MonsterEyes_" + sp };
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetColors(cols);
                mesh.SetUVs(0, extras);
                mesh.SetUVs(1, surfUvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            });
        }

        static void AddCraftedEyeBall(List<Vector3> verts, List<Vector3> norms, List<Color32> cols,
                                      List<Vector4> extras, List<Vector4> surfUvs, List<int> tris,
                                      Vector3 center, float radius, Color32 irisCol, Color32 pupilCol, Vector4 extra)
        {
            const int lon = 10, lat = 6;
            int baseIdx = verts.Count;
            for (int r = 0; r <= lat; r++)
            {
                float v = r / (float)lat;
                float phi = (v - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                for (int j = 0; j < lon; j++)
                {
                    float th = (j / (float)lon) * Mathf.PI * 2f;
                    Vector3 d = new Vector3(cp * Mathf.Cos(th), sp, cp * Mathf.Sin(th));
                    verts.Add(center + d * radius);
                    norms.Add(d);
                    cols.Add(d.z > 0.72f ? pupilCol : irisCol);
                    extras.Add(extra);
                    surfUvs.Add(Vector4.zero);
                }
            }
            for (int r = 0; r < lat; r++)
            {
                int r0 = baseIdx + r * lon;
                int r1 = r0 + lon;
                for (int j = 0; j < lon; j++)
                {
                    int jn = (j + 1) % lon;
                    tris.Add(r0 + j); tris.Add(r1 + j); tris.Add(r1 + jn);
                    tris.Add(r0 + j); tris.Add(r1 + jn); tris.Add(r0 + jn);
                }
            }
        }

        public static Mesh RoadMonsterGlow(TrackTheme theme, bool isWater, out Color glowCol, out float glowStrength)
        {
            string sp = MonsterSpeciesKey(theme, isWater);
            glowCol = new Color(1.00f, 0.72f, 0.24f);
            glowStrength = 2.0f;

            if (sp == "LavaTortoise")
            {
                glowCol = new Color(1.00f, 0.34f, 0.06f);
                glowStrength = 2.10f;
                return GetOrCreate("MonsterGlow_Lava", () => BuildRealMesh("Real_MonsterGlow_Lava", b =>
                {
                    b.Surface = RealLook.None;
                    AddUvEllipsoid(b, new Vector3(0f, 1.85f, -0.10f), new Vector3(1.94f, 1.42f, 1.98f), Quaternion.identity, 10, 6, Color.white, Color.white, Color.white);
                }));
            }
            if (sp == "FactoryBot")
            {
                glowCol = new Color(1.00f, 0.72f, 0.22f);
                glowStrength = 2.15f;
                return GetOrCreate("MonsterGlow_Factory", () => BuildRealMesh("Real_MonsterGlow_Factory", b =>
                {
                    b.Surface = RealLook.None;
                    AddCylinder(b, new Vector3(-0.46f, 3.55f, 0.98f), 0.22f, 0.22f, 0.14f, 10, 2, Color.white, Color.white);
                    AddCylinder(b, new Vector3( 0.46f, 3.55f, 0.98f), 0.22f, 0.22f, 0.14f, 10, 2, Color.white, Color.white);
                    AddCylinder(b, new Vector3(0f, 4.10f, 0.24f), 0.18f, 0.16f, 0.22f, 8, 1, Color.white, Color.white);
                }));
            }
            if (sp == "CitySweeper")
            {
                glowCol = new Color(1.00f, 0.64f, 0.16f);
                glowStrength = 2.25f;
                return GetOrCreate("MonsterGlow_City", () => BuildRealMesh("Real_MonsterGlow_City", b =>
                {
                    b.Surface = RealLook.None;
                    AddCylinder(b, new Vector3(-0.78f, 2.38f, 1.18f), 0.24f, 0.24f, 0.12f, 10, 2, Color.white, Color.white);
                    AddCylinder(b, new Vector3( 0.78f, 2.38f, 1.18f), 0.24f, 0.24f, 0.12f, 10, 2, Color.white, Color.white);
                    AddCylinder(b, new Vector3(0f, 3.42f, 0.20f), 0.26f, 0.22f, 0.30f, 10, 1, Color.white, Color.white);
                }));
            }
            if (sp == "MineBorer")
            {
                glowCol = new Color(1.00f, 0.80f, 0.36f);
                glowStrength = 2.10f;
                return GetOrCreate("MonsterGlow_Mine", () => BuildRealMesh("Real_MonsterGlow_Mine", b =>
                {
                    b.Surface = RealLook.None;
                    AddCylinder(b, new Vector3(0f, 3.24f, 0.90f), 0.32f, 0.32f, 0.14f, 10, 2, Color.white, Color.white);
                }));
            }
            return null;
        }
    }
}
