using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural vertex-coloured scenery meshes for the "realistic cartoon" scenery kit.
    /// Every prop type exposes 2-4 cached variants with distinct silhouettes, baked crevices/base AO,
    /// sunlit top highlights and per-variant colour tints so all props share one SceneryLit material.
    /// </summary>
    public static class SceneryMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static void ClearCache()
        {
            Cache.Clear();
        }

        static Mesh GetOrCreate(string key, Func<Mesh> builder)
        {
            string cacheKey = SceneryMeshBuilder.BakeSurfaces ? (key + "|R") : key;
            Mesh mesh;
            if (Cache.TryGetValue(cacheKey, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "Scenery_" + cacheKey;
                Cache[cacheKey] = mesh;
            }
            return mesh;
        }

        static void SetSurf(SceneryMeshBuilder b, int surface, float tint = 0.48f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        static int PickRockSurface(Color c)
        {
            if (c.r > 0.72f && c.g > 0.52f && c.b > 0.34f)
                return RealLook.Sandstone;
            if (c.r > c.b * 2.35f && c.r > 0.54f)
                return RealLook.RedRock;
            if (c.r > c.b * 1.75f)
                return RealLook.Cliff;
            return RealLook.Rock;
        }

        // =====================================================================================
        //  PUBLIC ACCESSORS (cached procedural variants per prop type)
        // =====================================================================================

        public static Mesh Rock(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("Rock_" + v, () => BuildRock(v, subdiv: 1));
        }

        public static Mesh SmallRock(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("SmallRock_" + v, () => BuildRock(v, subdiv: 0));
        }

        public static Mesh BoulderCluster(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("BoulderCluster_" + v, () => BuildBoulderCluster(v));
        }

        public static Mesh Mesa(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("Mesa_" + v, () => BuildMesa(v, isSmallButte: false));
        }

        public static Mesh Butte(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("Butte_" + v, () => BuildMesa(v, isSmallButte: true));
        }

        public static Mesh Hoodoo(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("Hoodoo_" + v, () => BuildHoodoo(v));
        }

        public static Mesh RockFin(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("RockFin_" + v, () => BuildRockFin(v));
        }

        public static Mesh StoneArch()
        {
            return GetOrCreate("StoneArch", BuildStoneArch);
        }

        public static Mesh Saguaro(int variant)
        {
            int v = Mod(variant, 4);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Saguaro_" + v, () => RealPlants.BuildSaguaro(v));
            return GetOrCreate("Saguaro_" + v, () => BuildSaguaro(v));
        }

        public static Mesh BarrelCactus(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("BarrelCactus_" + v, () => RealPlants.BuildBarrelCactus(v));
            return GetOrCreate("BarrelCactus_" + v, () => BuildBarrelCactus(v));
        }

        public static Mesh PricklyPear(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("PricklyPear_" + v, () => RealPlants.BuildPricklyPear(v));
            return GetOrCreate("PricklyPear_" + v, () => BuildPricklyPear(v));
        }

        public static Mesh Shrub(int variant)
        {
            int v = Mod(variant, 4);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Shrub_" + v, () => RealPlants.BuildDesertShrub(v));
            return GetOrCreate("Shrub_" + v, () => BuildShrub(v));
        }

        public static Mesh GrassTuft(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("GrassTuft_" + v, () => RealPlants.BuildDryGrassTuft(v));
            return GetOrCreate("GrassTuft_" + v, () => BuildGrassTuft(v));
        }

        public static Mesh DeadTree(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("DeadTree_" + v, () => RealPlants.BuildDeadTree(v));
            return GetOrCreate("DeadTree_" + v, () => BuildDeadTree(v));
        }

        public static Mesh FenceSegment(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("FenceSegment_" + v, () => BuildFenceSegment(v));
        }

        public static Mesh FenceEndPost()
        {
            return GetOrCreate("FenceEndPost", BuildFenceEndPost);
        }

        public static Mesh Tumbleweed(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Tumbleweed_" + v, () => RealPlants.BuildTumbleweed(v));
            return GetOrCreate("Tumbleweed_" + v, () => BuildTumbleweed(v));
        }

        public static Mesh Cairn(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Cairn_" + v, () => BuildCairn(v));
        }

        public static Mesh CartWheel(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("CartWheel_" + v, () => BuildCartWheel(v));
        }

        public static Mesh SignPost(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("SignPost_" + v, () => BuildSignPost(v));
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        // =====================================================================================
        //  SANDSTONE & DESERT PALETTE (clear hue/value separation from pale cream sand)
        // =====================================================================================

        static readonly Color RockDeepA     = new Color(0.604f, 0.255f, 0.165f); // #9A412A deep red-brown
        static readonly Color RockDeepB     = new Color(0.494f, 0.200f, 0.135f); // #7E3322 darker red-brown
        static readonly Color RockCreamBand = new Color(0.847f, 0.745f, 0.565f); // #D8BE90 warm tan strata band
        static readonly Color RockOrangeBnd = new Color(0.784f, 0.404f, 0.227f); // #C8673A warm orange strata
        static readonly Color RockDarkSeam  = new Color(0.306f, 0.118f, 0.082f); // #4E1E15 thin bedding seam
        static readonly Color RockTalusToe  = new Color(0.792f, 0.616f, 0.431f); // #CA9D6E sandy scree apron
        static readonly Color RockTalusMid  = new Color(0.647f, 0.365f, 0.239f); // #A55D3D weathered scree
        static readonly Color RockCapRim    = new Color(0.553f, 0.227f, 0.149f); // #8D3A26 caprock cliff
        static readonly Color RockCapTop    = new Color(0.753f, 0.498f, 0.329f); // #C07F54 sunlit plateau top

        static readonly Color[] RockTints =
        {
            new Color(0.604f, 0.255f, 0.165f), // #9A412A deep red-brown sandstone
            new Color(0.494f, 0.200f, 0.135f), // #7E3322 dark terracotta brown
            new Color(0.745f, 0.396f, 0.231f), // #BE653B warm orange-red sandstone
            new Color(0.788f, 0.612f, 0.427f)  // #C99C6D buff-tan sandstone accent
        };

        static Color TintVariant(Color c, float shift)
        {
            return new Color(
                Mathf.Clamp01(c.r * (1f + shift * 0.055f)),
                Mathf.Clamp01(c.g * (1f - shift * 0.035f)),
                Mathf.Clamp01(c.b * (1f - shift * 0.045f)),
                1f);
        }

        static Color ScaleColor(Color c, float mul)
        {
            return new Color(
                Mathf.Clamp01(c.r * mul),
                Mathf.Clamp01(c.g * mul),
                Mathf.Clamp01(c.b * mul),
                1f);
        }

        // =====================================================================================
        //  1. ROCK & BOULDER CLUSTER — angular red-brown sandstone rocks
        // =====================================================================================

        static Mesh BuildRock(int variant, int subdiv)
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(1013 + variant * 317 + subdiv * 53);

            Vector3 scale = new Vector3(
                SceneryNoise.Range(rng, 0.85f, 1.25f),
                SceneryNoise.Range(rng, 0.55f, 0.85f),
                SceneryNoise.Range(rng, 0.80f, 1.18f));
            Color baseCol = RockTints[variant];
            Color darkCol = Palette.Darker(baseCol, 0.45f);

            AddFacetedRock(b, Vector3.zero, scale, Quaternion.identity,
                subdiv: subdiv, seed: 2100 + variant * 193, baseCol, darkCol, strataStrength: 0.22f);
            return b.ToMesh((subdiv == 0 ? "SmallRock_" : "Rock_") + variant);
        }

        static Mesh BuildBoulderCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            var rng = new System.Random(2207 + variant * 409);

            Color mainTint = RockTints[variant];
            Color altTint = RockTints[(variant + 1) % RockTints.Length];
            Color darkCol = Palette.Darker(mainTint, 0.48f);

            // 1 chunky subdiv-1 hero boulder (80 tris) + 3 compact subdiv-0 companions (60 tris) = 140 tris.
            const int count = 4;
            for (int i = 0; i < count; i++)
            {
                bool hero = i == 0;
                float rScale = hero
                    ? SceneryNoise.Range(rng, 1.08f, 1.32f)
                    : (i == 1 ? SceneryNoise.Range(rng, 0.62f, 0.88f) : SceneryNoise.Range(rng, 0.36f, 0.58f));

                Vector3 scale = new Vector3(
                    rScale * SceneryNoise.Range(rng, 0.85f, 1.25f),
                    rScale * SceneryNoise.Range(rng, 0.56f, 0.90f),
                    rScale * SceneryNoise.Range(rng, 0.80f, 1.20f));

                Vector3 pos;
                if (hero)
                {
                    pos = new Vector3(0f, -0.08f, 0f);
                }
                else
                {
                    float angle = ((i - 1) / (float)(count - 1)) * (Mathf.PI * 2f)
                                + SceneryNoise.Range(rng, -0.45f, 0.45f);
                    float dist = SceneryNoise.Range(rng, 0.76f, 1.48f) + (i > 1 ? 0.28f : 0f);
                    pos = new Vector3(Mathf.Cos(angle) * dist, -0.06f, Mathf.Sin(angle) * dist);
                }

                Quaternion rot = Quaternion.Euler(
                    SceneryNoise.Range(rng, -12f, 12f),
                    SceneryNoise.Range(rng, 0f, 360f),
                    SceneryNoise.Range(rng, -12f, 12f));

                Color rockCol = Color.Lerp(mainTint, altTint, (float)rng.NextDouble() * 0.65f);
                AddFacetedRock(b, pos, scale, rot,
                    subdiv: hero ? 1 : 0,
                    seed: 3100 + variant * 500 + i * 73,
                    rockCol, darkCol, strataStrength: hero ? 0.26f : 0.16f);
            }

            return b.ToMesh("BoulderCluster_" + variant);
        }

        static void AddFacetedRock(SceneryMeshBuilder b, Vector3 offset, Vector3 scale, Quaternion rot,
                                   int subdiv, int seed, Color baseCol, Color creviceCol, float strataStrength)
        {
            Vector3[] sphereVerts;
            int[] sphereTris;
            CreateIcosphere(subdiv, out sphereVerts, out sphereTris);

            bool real = SceneryMeshBuilder.BakeSurfaces;
            int n = sphereVerts.Length;
            var verts = new Vector3[n];
            var cols = new Color[n];

            // Precompute 4 natural fracture cleavage planes for broken, angular real boulders (same overall size).
            Vector3[] cutNorms = null;
            float[] cutDists = null;
            if (real)
            {
                cutNorms = new Vector3[4];
                cutDists = new float[4];
                for (int c = 0; c < 4; c++)
                {
                    float az = SceneryNoise.Hash(seed, c * 13 + 3, 17) * (Mathf.PI * 2f);
                    float el = (c == 0)
                        ? SceneryNoise.Hash(seed, c * 17 + 7, 29) * 0.45f + 0.55f // angled bedding top cleavage
                        : (SceneryNoise.Hash(seed, c * 17 + 7, 29) * 0.90f - 0.15f);
                    float ce = Mathf.Cos(el);
                    cutNorms[c] = new Vector3(Mathf.Cos(az) * ce, Mathf.Sin(el), Mathf.Sin(az) * ce).normalized;
                    cutDists[c] = 0.62f + SceneryNoise.Hash(seed, c * 23 + 11, 41) * 0.28f;
                }
            }

            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < n; i++)
            {
                Vector3 dir = sphereVerts[i];
                float n1 = SceneryNoise.Fbm3D(dir.x * 1.45f, dir.y * 1.65f, dir.z * 1.45f, 3, seed);
                float n2 = SceneryNoise.Value3D(dir.x * 3.1f, dir.y * 2.4f, dir.z * 3.1f, seed + 41);

                float disp = 0.74f + n1 * 0.42f + (n2 - 0.5f) * 0.16f;
                Vector3 p = dir * disp;

                if (real)
                {
                    // Slice flat fractured cleavage faces + a slight stepped sedimentary bedding notch, preserving size.
                    for (int c = 0; c < 4; c++)
                    {
                        float proj = Vector3.Dot(p, cutNorms[c]);
                        if (proj > cutDists[c])
                            p -= cutNorms[c] * ((proj - cutDists[c]) * 0.78f);
                    }
                    float ridge = 1f - Mathf.Abs(n2 * 2f - 1f);
                    p *= 1.04f + (ridge - 0.5f) * 0.14f;
                }

                if (p.y < -0.25f)
                    p.y = -0.25f + (p.y + 0.25f) * 0.32f;

                float stepWave = Mathf.Sin(p.y * 9.0f + seed * 0.1f) * (real ? 0.065f : 0.04f);
                p.x *= 1f + stepWave;
                p.z *= 1f + stepWave;

                p = Vector3.Scale(p, scale);
                p = rot * p;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
                verts[i] = p;
            }

            float liftY = -minY - scale.y * 0.12f;
            float ySpan = Mathf.Max(0.1f, maxY - minY);

            for (int i = 0; i < n; i++)
            {
                Vector3 p = verts[i];
                float hNorm = Mathf.Clamp01((p.y - minY) / ySpan);
                p.y += liftY;
                verts[i] = p + offset;

                // Cohesive weathered sandstone gradient from shadowed base to sunlit upper facets
                // (avoids per-vertex sine banding blotches on coarse icosphere triangles).
                float baseAO = Mathf.Lerp(0.58f, 1.02f, SceneryNoise.SmoothStep(0.0f, 0.52f, hNorm));
                float sunWarm = SceneryNoise.SmoothStep(0.55f, 0.98f, hNorm) * strataStrength * 0.45f;
                Color c = Color.Lerp(baseCol, RockCapTop, sunWarm);
                c = Color.Lerp(creviceCol, c, baseAO);
                cols[i] = c;
            }

            if (real) SetSurf(b, PickRockSurface(baseCol), tint: 0.48f, shade: 0.06f);
            b.AddFlatIndexed(verts, cols, sphereTris, topHighlight: 0.14f, facetJitter: real ? 0.03f : 0f, seed: seed);
            if (real) SetSurf(b, 0);
        }

        static void CreateIcosphere(int subdivisions, out Vector3[] vertices, out int[] triangles)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>(162)
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            var tris = new List<int>(960)
            {
                0, 11, 5,   0, 5, 1,    0, 1, 7,    0, 7, 10,   0, 10, 11,
                1, 5, 9,    5, 11, 4,   11, 10, 2,  10, 7, 6,   7, 1, 8,
                3, 9, 4,    3, 4, 2,    3, 2, 6,    3, 6, 8,    3, 8, 9,
                4, 9, 5,    2, 4, 11,   6, 2, 10,   8, 6, 7,    9, 8, 1
            };

            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = verts[tris[i]];
                Vector3 b = verts[tris[i + 1]];
                Vector3 c = verts[tris[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                {
                    int tmp = tris[i + 1];
                    tris[i + 1] = tris[i + 2];
                    tris[i + 2] = tmp;
                }
            }

            var midCache = new Dictionary<long, int>();
            for (int s = 0; s < subdivisions; s++)
            {
                var nextTris = new List<int>(tris.Count * 4);
                midCache.Clear();

                for (int i = 0; i < tris.Count; i += 3)
                {
                    int v0 = tris[i];
                    int v1 = tris[i + 1];
                    int v2 = tris[i + 2];
                    int m01 = GetMidpoint(v0, v1, verts, midCache);
                    int m12 = GetMidpoint(v1, v2, verts, midCache);
                    int m20 = GetMidpoint(v2, v0, verts, midCache);

                    nextTris.Add(v0);  nextTris.Add(m01); nextTris.Add(m20);
                    nextTris.Add(v1);  nextTris.Add(m12); nextTris.Add(m01);
                    nextTris.Add(v2);  nextTris.Add(m20); nextTris.Add(m12);
                    nextTris.Add(m01); nextTris.Add(m12); nextTris.Add(m20);
                }
                tris = nextTris;
            }

            vertices = verts.ToArray();
            triangles = tris.ToArray();
        }

        static int GetMidpoint(int i0, int i1, List<Vector3> verts, Dictionary<long, int> cache)
        {
            int lo = i0 < i1 ? i0 : i1;
            int hi = i0 < i1 ? i1 : i0;
            long key = ((long)lo << 32) | (uint)hi;
            int idx;
            if (cache.TryGetValue(key, out idx)) return idx;

            Vector3 mid = (verts[i0] + verts[i1]).normalized;
            idx = verts.Count;
            verts.Add(mid);
            cache[key] = idx;
            return idx;
        }

        // =====================================================================================
        //  2. MESA, BUTTE, HOODOO & ROCK FIN — smooth-creased cliffs, crisp horizontal strata,
        //     stepped ledges, slight overhanging cap lip, and sloped talus apron with boulders
        // =====================================================================================

        struct StrataStripDef
        {
            public float TopH;
            public float TopR;
            public Color BotCol;
            public Color TopCol;
            public float UnderShade;

            public StrataStripDef(float topH, float topR, Color botCol, Color topCol, float underShade = 1f)
            {
                TopH = topH;
                TopR = topR;
                BotCol = botCol;
                TopCol = topCol;
                UnderShade = underShade;
            }
        }

        static Vector2[] BuildAngularMesaPolygon(int variant, bool isSmallButte, System.Random rng,
                                                 out float heightScale, out Vector2 capShift)
        {
            // Irregular angular control polygons (promontory spurs, squared-off cliff walls and deep
            // re-entrant canyon notches) in counter-clockwise order so mesas never read as round layer cakes.
            Vector2[] corners;
            if (isSmallButte)
            {
                if (variant == 0)
                {
                    // Tall angular mitten / pinnacle butte with a protruding thumb spur.
                    heightScale = 1.24f;
                    capShift = new Vector2(0.14f, -0.10f);
                    corners = new[]
                    {
                        new Vector2( 1.26f, -0.18f), new Vector2( 0.94f,  0.64f),
                        new Vector2( 0.34f,  0.52f), new Vector2( 0.08f,  1.28f),
                        new Vector2(-0.74f,  0.96f), new Vector2(-0.98f,  0.14f),
                        new Vector2(-0.84f, -0.78f), new Vector2(-0.10f, -0.62f),
                        new Vector2( 0.64f, -1.04f)
                    };
                }
                else if (variant == 1)
                {
                    // Squat chunky 2-tier blocky anvil outcrop with squared angular corners.
                    heightScale = 0.76f;
                    capShift = new Vector2(-0.18f, 0.14f);
                    corners = new[]
                    {
                        new Vector2( 1.22f, -0.44f), new Vector2( 1.12f,  0.48f),
                        new Vector2( 0.44f,  1.06f), new Vector2(-0.46f,  1.16f),
                        new Vector2(-1.26f,  0.56f), new Vector2(-1.14f, -0.34f),
                        new Vector2(-0.56f, -0.58f), new Vector2(-0.34f, -1.12f),
                        new Vector2( 0.56f, -0.96f)
                    };
                }
                else if (variant == 2)
                {
                    // Elongated swept shark-fin / angular headland butte with pinched waist.
                    heightScale = 1.02f;
                    capShift = new Vector2(0.22f, 0.06f);
                    corners = new[]
                    {
                        new Vector2( 1.54f, -0.12f), new Vector2( 0.96f,  0.58f),
                        new Vector2( 0.14f,  0.42f), new Vector2(-0.32f,  0.92f),
                        new Vector2(-1.28f,  0.66f), new Vector2(-1.42f, -0.22f),
                        new Vector2(-0.62f, -0.78f), new Vector2( 0.18f, -0.48f),
                        new Vector2( 0.94f, -0.76f)
                    };
                }
                else
                {
                    // 3-tier stepped craggy triangular turret butte with sharp buttresses.
                    heightScale = 1.16f;
                    capShift = new Vector2(0.12f, 0.16f);
                    corners = new[]
                    {
                        new Vector2( 1.32f, -0.34f), new Vector2( 0.62f,  0.34f),
                        new Vector2( 0.54f,  1.22f), new Vector2(-0.34f,  1.14f),
                        new Vector2(-0.66f,  0.44f), new Vector2(-1.32f, -0.26f),
                        new Vector2(-0.78f, -0.98f), new Vector2( 0.12f, -0.56f),
                        new Vector2( 0.84f, -1.04f)
                    };
                }
            }
            else if (variant == 0)
            {
                // Low wide single-tier jagged tabletop mesa with deep canyon embayment on north flank.
                heightScale = 0.78f;
                capShift = new Vector2(-0.16f, -0.14f);
                corners = new[]
                {
                    new Vector2( 1.56f, -0.38f), new Vector2( 1.44f,  0.46f),
                    new Vector2( 0.68f,  0.76f), new Vector2( 0.16f,  0.34f),
                    new Vector2(-0.42f,  0.96f), new Vector2(-1.34f,  0.84f),
                    new Vector2(-1.62f,  0.04f), new Vector2(-1.18f, -0.82f),
                    new Vector2(-0.22f, -0.96f), new Vector2( 0.62f, -0.68f),
                    new Vector2( 1.14f, -0.92f)
                };
            }
            else if (variant == 1)
            {
                // Tall asymmetric L-shaped 2-tier cathedral mesa with deep elbow cove.
                heightScale = 1.18f;
                capShift = new Vector2(0.24f, -0.18f);
                corners = new[]
                {
                    new Vector2( 1.54f, -0.54f), new Vector2( 1.46f,  0.34f),
                    new Vector2( 0.58f,  0.26f), new Vector2( 0.42f,  1.24f),
                    new Vector2(-0.46f,  1.32f), new Vector2(-0.92f,  0.64f),
                    new Vector2(-1.42f,  0.16f), new Vector2(-1.26f, -0.68f),
                    new Vector2(-0.44f, -1.02f), new Vector2( 0.36f, -0.84f),
                    new Vector2( 1.06f, -1.06f)
                };
            }
            else if (variant == 2)
            {
                // Elongated rugged ridge-mesa with 3 angular buttress spurs along its flanks.
                heightScale = 0.94f;
                capShift = new Vector2(-0.22f, 0.08f);
                corners = new[]
                {
                    new Vector2( 1.94f, -0.22f), new Vector2( 1.56f,  0.54f),
                    new Vector2( 0.72f,  0.42f), new Vector2( 0.24f,  0.92f),
                    new Vector2(-0.54f,  0.54f), new Vector2(-1.34f,  0.84f),
                    new Vector2(-1.88f,  0.14f), new Vector2(-1.48f, -0.62f),
                    new Vector2(-0.62f, -0.44f), new Vector2( 0.04f, -0.88f),
                    new Vector2( 0.96f, -0.58f), new Vector2( 1.54f, -0.72f)
                };
            }
            else
            {
                // Massive 3-tier tri-lobed fortress mesa with 3 sharp headland spurs & deep gullies.
                heightScale = 1.28f;
                capShift = new Vector2(0.18f, 0.14f);
                corners = new[]
                {
                    new Vector2( 1.58f, -0.16f), new Vector2( 1.28f,  0.68f),
                    new Vector2( 0.48f,  0.52f), new Vector2( 0.12f,  1.34f),
                    new Vector2(-0.74f,  1.16f), new Vector2(-0.66f,  0.42f),
                    new Vector2(-1.48f,  0.04f), new Vector2(-1.28f, -0.78f),
                    new Vector2(-0.38f, -0.54f), new Vector2( 0.14f, -1.28f),
                    new Vector2( 0.96f, -0.96f)
                };
            }

            // Subdivide each angular polygon edge with one slightly fractured midpoint so cliff faces
            // stay crisp and faceted while keeping corner headlands & canyon notches sharp.
            int cCount = corners.Length;
            var poly = new Vector2[cCount * 2];
            for (int k = 0; k < cCount; k++)
            {
                Vector2 a = corners[k];
                Vector2 bPt = corners[(k + 1) % cCount];
                poly[k * 2] = a;

                Vector2 mid = (a + bPt) * 0.5f;
                Vector2 edge = bPt - a;
                Vector2 outPerp = new Vector2(edge.y, -edge.x);
                if (outPerp.sqrMagnitude > 1e-5f) outPerp.Normalize();
                float jog = SceneryNoise.Range(rng, -0.055f, 0.055f);
                poly[k * 2 + 1] = mid + outPerp * jog;
            }
            return poly;
        }

        // Height of a loft of rings (the highest side face over the point), or of the ground (0) around it.
        static float SlopeHeight(Vector3[] ring, int rings, int segs, float x, float z)
        {
            float best = 0f;
            for (int r = 0; r + 1 < rings; r++)
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    Vector3 a = ring[r * segs + j], b = ring[r * segs + jn], c = ring[(r + 1) * segs + jn], d = ring[(r + 1) * segs + j];
                    best = Mathf.Max(best, Mathf.Max(HeightOver(a, b, c, x, z), HeightOver(a, c, d, x, z)));
                }
            return best;
        }

        static float HeightOver(Vector3 a, Vector3 b, Vector3 c, float x, float z)
        {
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 1e-9f) return float.MinValue;
            float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
            return u < 0f || v < 0f || u + v > 1f ? float.MinValue : u * a.y + v * b.y + (1f - u - v) * c.y;
        }

        static Mesh BuildMesa(int variant, bool isSmallButte)
        {
            var b = new SceneryMeshBuilder();
            int seed = (isSmallButte ? 5400 : 4100) + variant * 613;
            var rng = new System.Random(seed);
            float varShift = (variant - 1.5f) * 0.65f;

            float heightScale;
            Vector2 capShift;
            Vector2[] poly = BuildAngularMesaPolygon(variant, isSmallButte, rng, out heightScale, out capShift);
            int segs = poly.Length;

            float baseH = -0.10f;
            float baseR;
            StrataStripDef[] strips;
            float[] shiftWeights;

            if (isSmallButte)
            {
                if (variant == 0)
                {
                    // Single-tier towering sheer pinnacle / mitten butte (no mid-height terrace!).
                    baseR = 1.44f;
                    strips = new[]
                    {
                        new StrataStripDef(0.00f,  1.32f, RockTalusToe,  RockTalusToe,  0.80f),
                        new StrataStripDef(0.11f,  1.06f, RockTalusToe,  RockTalusMid,  0.90f),
                        new StrataStripDef(0.22f,  0.84f, RockTalusMid,  RockDeepA,     0.94f),
                        new StrataStripDef(0.42f,  0.80f, RockDeepA,     RockDeepA,     1.00f),
                        new StrataStripDef(0.442f, 0.802f, RockDarkSeam, RockDarkSeam,  0.92f),
                        new StrataStripDef(0.55f,  0.785f, RockCreamBand, RockCreamBand, 1.00f),
                        new StrataStripDef(0.572f, 0.787f, RockDarkSeam, RockDarkSeam,  0.92f),
                        new StrataStripDef(0.76f,  0.755f, RockDeepB,    RockDeepA,     1.00f),
                        new StrataStripDef(0.86f,  0.742f, RockOrangeBnd, RockOrangeBnd, 1.00f),
                        new StrataStripDef(0.892f, 0.805f, RockDarkSeam, RockCapRim,    0.72f),
                        new StrataStripDef(0.975f, 0.785f, RockCapRim,   RockDeepA,     1.00f),
                        new StrataStripDef(1.00f,  0.66f,  RockDeepA,    RockCapTop,    1.04f)
                    };
                    shiftWeights = new[] { 0f, 0f, 0.1f, 0.2f, 0.35f, 0.4f, 0.5f, 0.55f, 0.7f, 0.85f, 0.95f, 1.0f, 1.0f };
                }
                else if (variant == 1)
                {
                    // Squat 2-tier blocky anvil outcrop with broad lower bench & off-center angular cap.
                    baseR = 1.56f;
                    strips = new[]
                    {
                        new StrataStripDef(0.00f,  1.44f, RockTalusToe,  RockTalusToe,  0.80f),
                        new StrataStripDef(0.14f,  1.18f, RockTalusToe,  RockTalusMid,  0.90f),
                        new StrataStripDef(0.28f,  0.98f, RockTalusMid,  RockDeepB,     0.94f),
                        new StrataStripDef(0.46f,  0.95f, RockDeepB,     RockDeepA,     1.00f),
                        new StrataStripDef(0.485f, 0.952f, RockDarkSeam, RockDarkSeam,  0.92f),
                        new StrataStripDef(0.56f,  0.935f, RockOrangeBnd, RockOrangeBnd, 1.00f),
                        new StrataStripDef(0.60f,  0.66f,  RockDeepA,    RockTalusToe,  1.05f), // wide asymmetric bench
                        new StrataStripDef(0.79f,  0.64f,  RockDeepA,    RockDeepA,     1.00f),
                        new StrataStripDef(0.87f,  0.625f, RockCreamBand, RockCreamBand, 1.00f),
                        new StrataStripDef(0.902f, 0.688f, RockDarkSeam, RockCapRim,    0.72f),
                        new StrataStripDef(0.978f, 0.672f, RockCapRim,   RockDeepA,     1.00f),
                        new StrataStripDef(1.00f,  0.56f,  RockDeepA,    RockCapTop,    1.04f)
                    };
                    shiftWeights = new[] { 0f, 0f, 0f, 0.1f, 0.15f, 0.2f, 0.25f, 0.85f, 0.92f, 0.96f, 1.0f, 1.0f, 1.0f };
                }
                else if (variant == 2)
                {
                    // Swept angular 2-tier shark-fin butte with crisp tan band & dramatic overhang.
                    baseR = 1.50f;
                    strips = new[]
                    {
                        new StrataStripDef(0.00f,  1.38f, RockTalusToe,  RockTalusToe,  0.80f),
                        new StrataStripDef(0.11f,  1.12f, RockTalusToe,  RockTalusMid,  0.90f),
                        new StrataStripDef(0.22f,  0.90f, RockTalusMid,  RockDeepA,     0.94f),
                        new StrataStripDef(0.36f,  0.87f, RockDeepA,     RockDeepA,     1.00f),
                        new StrataStripDef(0.382f, 0.872f, RockDarkSeam, RockDarkSeam,  0.92f),
                        new StrataStripDef(0.46f,  0.860f, RockCreamBand, RockCreamBand, 1.00f),
                        new StrataStripDef(0.495f, 0.70f,  RockOrangeBnd, RockTalusToe,  1.05f),
                        new StrataStripDef(0.69f,  0.68f,  RockDeepB,    RockDeepA,     1.00f),
                        new StrataStripDef(0.712f, 0.682f, RockDarkSeam, RockDarkSeam,  0.92f),
                        new StrataStripDef(0.845f, 0.665f, RockOrangeBnd, RockOrangeBnd, 1.00f),
                        new StrataStripDef(0.880f, 0.725f, RockDarkSeam, RockCapRim,    0.72f),
                        new StrataStripDef(0.975f, 0.710f, RockCapRim,   RockDeepA,     1.00f),
                        new StrataStripDef(1.00f,  0.58f,  RockDeepA,    RockCapTop,    1.04f)
                    };
                    shiftWeights = new[] { 0f, 0f, 0.05f, 0.1f, 0.15f, 0.18f, 0.22f, 0.75f, 0.85f, 0.9f, 0.95f, 1.0f, 1.0f, 1.0f };
                }
                else
                {
                    // 3-tier stepped craggy turret butte narrowing sharply to a rugged summit cap.
                    baseR = 1.54f;
                    strips = new[]
                    {
                        new StrataStripDef(0.00f,  1.42f, RockTalusToe,  RockTalusToe,  0.80f),
                        new StrataStripDef(0.11f,  1.16f, RockTalusToe,  RockTalusMid,  0.90f),
                        new StrataStripDef(0.21f,  0.96f, RockTalusMid,  RockDeepA,     0.94f),
                        new StrataStripDef(0.35f,  0.93f, RockDeepA,     RockDeepA,     1.00f),
                        new StrataStripDef(0.385f, 0.78f, RockOrangeBnd, RockTalusToe,  1.05f), // tier 1 ledge
                        new StrataStripDef(0.55f,  0.76f, RockDeepB,     RockDeepB,     1.00f),
                        new StrataStripDef(0.572f, 0.762f, RockDarkSeam, RockDarkSeam,  0.92f),
                        new StrataStripDef(0.655f, 0.748f, RockCreamBand, RockCreamBand, 1.00f),
                        new StrataStripDef(0.688f, 0.58f,  RockDeepA,    RockTalusToe,  1.05f), // tier 2 ledge
                        new StrataStripDef(0.855f, 0.56f,  RockDeepA,    RockDeepA,     1.00f),
                        new StrataStripDef(0.888f, 0.625f, RockDarkSeam, RockCapRim,    0.72f),
                        new StrataStripDef(0.975f, 0.610f, RockCapRim,   RockDeepA,     1.00f),
                        new StrataStripDef(1.00f,  0.48f,  RockDeepA,    RockCapTop,    1.04f)
                    };
                    shiftWeights = new[] { 0f, 0f, 0f, 0.08f, 0.12f, 0.45f, 0.50f, 0.54f, 0.58f, 0.92f, 0.96f, 1.0f, 1.0f, 1.0f };
                }
            }
            else if (variant == 0)
            {
                // Low wide single-tier sheer tabletop mesa (NO concentric middle ledge!).
                baseR = 1.62f;
                strips = new[]
                {
                    new StrataStripDef(0.00f,  1.48f, RockTalusToe,  RockTalusToe,  0.80f),
                    new StrataStripDef(0.13f,  1.22f, RockTalusToe,  RockTalusMid,  0.90f),
                    new StrataStripDef(0.25f,  0.98f, RockTalusMid,  RockDeepA,     0.94f),
                    new StrataStripDef(0.44f,  0.95f, RockDeepA,     RockDeepA,     1.00f),
                    new StrataStripDef(0.462f, 0.952f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.58f,  0.935f, RockCreamBand, RockCreamBand, 1.00f),
                    new StrataStripDef(0.602f, 0.937f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.74f,  0.915f, RockDeepB,    RockDeepA,     1.00f),
                    new StrataStripDef(0.86f,  0.900f, RockOrangeBnd, RockOrangeBnd, 1.00f),
                    new StrataStripDef(0.895f, 0.962f, RockDarkSeam, RockCapRim,    0.72f),
                    new StrataStripDef(0.975f, 0.945f, RockCapRim,   RockDeepA,     1.00f),
                    new StrataStripDef(1.00f,  0.84f,  RockDeepA,    RockCapTop,    1.04f)
                };
                shiftWeights = new[] { 0f, 0f, 0.08f, 0.16f, 0.30f, 0.34f, 0.45f, 0.50f, 0.68f, 0.86f, 0.96f, 1.0f, 1.0f };
            }
            else if (variant == 1)
            {
                // Tall asymmetric L-shaped 2-tier cathedral mesa with broad off-center mid terrace.
                baseR = 1.66f;
                strips = new[]
                {
                    new StrataStripDef(0.00f,  1.52f, RockTalusToe,  RockTalusToe,  0.80f),
                    new StrataStripDef(0.11f,  1.26f, RockTalusToe,  RockTalusMid,  0.90f),
                    new StrataStripDef(0.22f,  1.02f, RockTalusMid,  RockDeepA,     0.94f),
                    new StrataStripDef(0.35f,  0.99f, RockDeepA,     RockDeepA,     1.00f),
                    new StrataStripDef(0.368f, 0.992f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.455f, 0.975f, RockCreamBand, RockCreamBand, 1.00f),
                    new StrataStripDef(0.495f, 0.76f,  RockOrangeBnd, RockTalusToe,  1.05f), // dramatic off-center terrace
                    new StrataStripDef(0.67f,  0.74f,  RockDeepB,    RockDeepB,     1.00f),
                    new StrataStripDef(0.690f, 0.742f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.79f,  0.728f, RockOrangeBnd, RockOrangeBnd, 1.00f),
                    new StrataStripDef(0.868f, 0.715f, RockDeepA,    RockDeepA,     1.00f),
                    new StrataStripDef(0.896f, 0.778f, RockDarkSeam, RockCapRim,    0.72f),
                    new StrataStripDef(0.975f, 0.762f, RockCapRim,   RockDeepA,     1.00f),
                    new StrataStripDef(1.00f,  0.67f,  RockDeepA,    RockCapTop,    1.04f)
                };
                shiftWeights = new[] { 0f, 0f, 0f, 0.08f, 0.12f, 0.16f, 0.20f, 0.86f, 0.92f, 0.94f, 0.96f, 0.98f, 1.0f, 1.0f, 1.0f };
            }
            else if (variant == 2)
            {
                // Elongated rugged ridge-mesa with 1 crisp mid-terrace and warm orange + tan bands.
                baseR = 1.62f;
                strips = new[]
                {
                    new StrataStripDef(0.00f,  1.48f, RockTalusToe,  RockTalusToe,  0.80f),
                    new StrataStripDef(0.11f,  1.22f, RockTalusToe,  RockTalusMid,  0.90f),
                    new StrataStripDef(0.22f,  1.00f, RockTalusMid,  RockDeepB,     0.94f),
                    new StrataStripDef(0.36f,  0.97f, RockDeepB,     RockDeepA,     1.00f),
                    new StrataStripDef(0.380f, 0.972f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.475f, 0.958f, RockOrangeBnd, RockOrangeBnd, 1.00f),
                    new StrataStripDef(0.512f, 0.82f,  RockDeepA,    RockTalusToe,  1.05f),
                    new StrataStripDef(0.665f, 0.80f,  RockDeepA,    RockDeepA,     1.00f),
                    new StrataStripDef(0.685f, 0.802f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.785f, 0.786f, RockCreamBand, RockCreamBand, 1.00f),
                    new StrataStripDef(0.868f, 0.775f, RockDeepB,    RockDeepA,     1.00f),
                    new StrataStripDef(0.896f, 0.835f, RockDarkSeam, RockCapRim,    0.72f),
                    new StrataStripDef(0.975f, 0.820f, RockCapRim,   RockDeepA,     1.00f),
                    new StrataStripDef(1.00f,  0.72f,  RockDeepA,    RockCapTop,    1.04f)
                };
                shiftWeights = new[] { 0f, 0f, 0f, 0.08f, 0.14f, 0.18f, 0.22f, 0.76f, 0.84f, 0.88f, 0.92f, 0.96f, 1.0f, 1.0f, 1.0f };
            }
            else
            {
                // Massive 3-tier stepped tri-lobed fortress mesa with staggered asymmetrical benches.
                baseR = 1.68f;
                strips = new[]
                {
                    new StrataStripDef(0.00f,  1.54f, RockTalusToe,  RockTalusToe,  0.80f),
                    new StrataStripDef(0.10f,  1.28f, RockTalusToe,  RockTalusMid,  0.90f),
                    new StrataStripDef(0.20f,  1.04f, RockTalusMid,  RockDeepA,     0.94f),
                    new StrataStripDef(0.34f,  1.01f, RockDeepA,     RockDeepA,     1.00f),
                    new StrataStripDef(0.375f, 0.86f, RockOrangeBnd, RockTalusToe,  1.05f), // lower terrace
                    new StrataStripDef(0.51f,  0.84f, RockDeepB,     RockDeepA,     1.00f),
                    new StrataStripDef(0.530f, 0.842f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.615f, 0.828f, RockCreamBand, RockCreamBand, 1.00f),
                    new StrataStripDef(0.652f, 0.68f, RockDeepA,     RockTalusToe,  1.05f), // upper terrace
                    new StrataStripDef(0.775f, 0.665f, RockOrangeBnd, RockOrangeBnd, 1.00f),
                    new StrataStripDef(0.795f, 0.667f, RockDarkSeam, RockDarkSeam,  0.92f),
                    new StrataStripDef(0.870f, 0.655f, RockDeepA,    RockDeepA,     1.00f),
                    new StrataStripDef(0.898f, 0.715f, RockDarkSeam, RockCapRim,    0.72f),
                    new StrataStripDef(0.975f, 0.700f, RockCapRim,   RockDeepA,     1.00f),
                    new StrataStripDef(1.00f,  0.59f,  RockDeepA,    RockCapTop,    1.04f)
                };
                shiftWeights = new[] { 0f, 0f, 0f, 0.06f, 0.10f, 0.42f, 0.46f, 0.48f, 0.52f, 0.88f, 0.92f, 0.94f, 0.96f, 1.0f, 1.0f, 1.0f };
            }

            int stripCount = strips.Length;
            int rings = stripCount + 1;
            float domeLift = (variant % 2 == 0) ? 0.012f : 0.024f;

            // Subtle consistent vertical cliff buttressing aligned with angular corners (no blotchy 3D noise).
            var cornerShade = new float[segs];
            for (int j = 0; j < segs; j++)
            {
                int jPrev = (j + segs - 1) % segs;
                int jNext = (j + 1) % segs;
                Vector2 ePrev = (poly[j] - poly[jPrev]).normalized;
                Vector2 eNext = (poly[jNext] - poly[j]).normalized;
                // Negative cross indicates a concave canyon notch -> bake subtle canyon crevice AO!
                float turnCross = ePrev.x * eNext.y - ePrev.y * eNext.x;
                cornerShade[j] = Mathf.Clamp(turnCross * 0.16f, -0.15f, 0.06f);
            }

            bool real = SceneryMeshBuilder.BakeSurfaces;
            var ringVerts = new Vector3[rings * segs];
            for (int r = 0; r < rings; r++)
            {
                float hNorm = r == 0 ? baseH : strips[r - 1].TopH;
                float h = hNorm * heightScale;
                float radBase = r == 0 ? baseR : strips[r - 1].TopR;
                float sw = r < shiftWeights.Length ? shiftWeights[r] : 1f;
                // Offset upper tiers toward capShift so one cliff drops sheer while the opposite forms a wide bench.
                float shiftAmt = sw * Mathf.Max(0f, 1.05f - radBase);

                for (int j = 0; j < segs; j++)
                {
                    float fracJit = 1f;
                    float yJit = 0f;
                    if (real && r > 0)
                    {
                        // Natural fractured vertical cliff buttresses & chipped strata ledges (same overall size).
                        float gully = (SceneryNoise.Hash(j, seed, 31) - 0.5f) * 0.08f;
                        float stepBreak = (SceneryNoise.Hash(r * 19 + j, seed, 47) - 0.5f) * 0.055f;
                        fracJit = 1f + gully + stepBreak;
                        if (r < rings - 1)
                            yJit = (SceneryNoise.Hash(j, r, seed + 83) - 0.5f) * 0.014f * heightScale;
                    }
                    float vx = poly[j].x * radBase * fracJit + capShift.x * shiftAmt;
                    float vz = poly[j].y * radBase * fracJit + capShift.y * shiftAmt;
                    ringVerts[r * segs + j] = new Vector3(vx, h + yJit, vz);
                }
            }

            var stripBotCols = new Color[stripCount * segs];
            var stripTopCols = new Color[stripCount * segs];
            for (int s = 0; s < stripCount; s++)
            {
                float hMid = 0.5f * ((s == 0 ? baseH : strips[s - 1].TopH) + strips[s].TopH);
                float cliffFactor = SceneryNoise.SmoothStep(0.16f, 0.30f, hMid);
                Color bc = TintVariant(strips[s].BotCol, varShift);
                Color tc = TintVariant(strips[s].TopCol, varShift);
                float shade = strips[s].UnderShade;

                for (int j = 0; j < segs; j++)
                {
                    float notchAO = 1f + cornerShade[j] * cliffFactor;
                    float m = Mathf.Clamp(shade * notchAO, 0.52f, 1.12f);
                    stripBotCols[s * segs + j] = ScaleColor(bc, m);
                    stripTopCols[s * segs + j] = ScaleColor(tc, m);
                }
            }

            Color capEdge = TintVariant(RockCapTop, varShift);
            Color capCenter = ScaleColor(Color.Lerp(capEdge, RockTalusMid, 0.18f), 1.04f);
            float topRad = strips[stripCount - 1].TopR;
            float topShiftAmt = Mathf.Max(0f, 1.05f - topRad);
            Vector3 capCenterPos = new Vector3(capShift.x * topShiftAmt, (1.0f + domeLift) * heightScale, capShift.y * topShiftAmt);
            if (real)
            {
                // Split talus apron (Sandstone) and steep fractured red-rock cliffs (RedRock / Cliff) cleanly at ring 3.
                int cliffLayer = (variant % 2 == 0) ? RealLook.RedRock : RealLook.Cliff;
                EmitSplitRealLoft(b, ringVerts, rings, segs, stripBotCols, stripTopCols,
                    splitRing: 3, lowerLayer: RealLook.Sandstone, upperLayer: cliffLayer,
                    capCenterPos, capCenter, capEdge, creaseCos: 0.78f);
            }
            else
            {
                b.AddStratifiedLoft(ringVerts, rings, segs, stripBotCols, stripTopCols,
                    capTop: true, capCenter: capCenterPos,
                    capCenterCol: capCenter, capEdgeCol: capEdge, creaseCos: 0.78f);
            }

            // Baked scree & talus boulders nestled along the irregular angular talus apron.
            int talusCount = isSmallButte ? 4 : 6;
            Color screeColA = TintVariant(RockDeepA, varShift);
            Color screeColB = TintVariant(RockTalusMid, varShift);
            Color screeDark = Palette.Darker(screeColA, 0.45f);
            for (int k = 0; k < talusCount; k++)
            {
                int jIdx = Mod((k * segs) / talusCount + (variant * 2), segs);
                float slopeU = SceneryNoise.Range(rng, 0.0f, 0.55f);
                float rad = Mathf.Lerp(1.38f, 1.02f, slopeU) * SceneryNoise.Range(rng, 0.92f, 1.08f);
                Vector3 pos = new Vector3(
                    poly[jIdx].x * rad,
                    Mathf.Lerp(-0.02f, 0.12f, slopeU) * heightScale,
                    poly[jIdx].y * rad);

                float bs = SceneryNoise.Range(rng, 0.13f, 0.21f);
                Vector3 bScale = new Vector3(bs * 1.35f, bs * (isSmallButte ? 0.50f : 0.40f), bs * 1.25f);
                if (real)
                {
                    // Fallen boulders gather at the foot, half sunk in the ground: on the steep slope above it their undersides
                    // look like holes. The cliffs are drawn about twice as high as wide, so the boulders are low and level here.
                    float foot = strips[0].TopR * Mathf.Lerp(1.07f, 0.96f, slopeU / 0.55f);
                    pos.x = poly[jIdx].x * foot;
                    pos.z = poly[jIdx].y * foot;
                    pos.y = 0.04f * heightScale;
                    bScale = new Vector3(bs * 1.28f, bs * 0.39f, bs * 1.10f);
                    float low = float.MaxValue;
                    for (int a = 0; a < 8; a++)
                    {
                        float ang = a * Mathf.PI * 0.25f;
                        low = Mathf.Min(low, SlopeHeight(ringVerts, rings, segs, pos.x + Mathf.Cos(ang) * bScale.x * 0.85f, pos.z + Mathf.Sin(ang) * bScale.x * 0.85f));
                    }
                    pos.y = Mathf.Min(pos.y, low + 0.02f);
                }
                float tilt = real ? 5f : 15f;
                Quaternion bRot = Quaternion.Euler(
                    SceneryNoise.Range(rng, -tilt, tilt),
                    SceneryNoise.Range(rng, 0f, 360f),
                    SceneryNoise.Range(rng, -tilt, tilt));
                AddFacetedRock(b, pos, bScale, bRot, subdiv: real ? 1 : 0, seed: seed + 900 + k * 53,
                    (k & 1) == 0 ? screeColA : screeColB, screeDark, strataStrength: 0.14f);
            }

            return b.ToMesh((isSmallButte ? "Butte_" : "Mesa_") + variant);
        }

        static Mesh BuildHoodoo(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 6200 + variant * 389;
            var rng = new System.Random(seed);
            float varShift = (variant - 1.5f) * 0.65f;

            // Tall wind-eroded mushroom-capped spire (normalized height 0..1, scaled to 6-16 m in world).
            float neckPinch = variant % 2 == 0 ? 0.30f : 0.36f;
            float capBulge = variant == 1 ? 0.92f : 0.80f;
            float baseR = 1.34f;

            var strips = new[]
            {
                new StrataStripDef(0.00f,  1.20f, RockTalusToe,  RockTalusToe,  0.80f),
                new StrataStripDef(0.16f,  0.76f, RockTalusToe,  RockTalusMid,  0.90f), // talus cone base
                new StrataStripDef(0.34f,  0.54f, RockDeepA,     RockDeepA,     1.00f), // lower shaft
                new StrataStripDef(0.365f, 0.542f, RockDarkSeam, RockDarkSeam,  0.90f),
                new StrataStripDef(0.49f,  neckPinch, RockCreamBand, RockCreamBand, 1.00f), // eroded cream waist
                new StrataStripDef(0.62f,  neckPinch + 0.12f, RockOrangeBnd, RockOrangeBnd, 1.00f), // mid bulge
                new StrataStripDef(0.71f,  neckPinch - 0.04f, RockDeepB, RockDarkSeam, 0.88f), // tight neck below cap
                new StrataStripDef(0.76f,  capBulge, RockDarkSeam, RockCapRim,  0.70f), // bold mushroom overhang!
                new StrataStripDef(0.91f,  capBulge * 0.94f, RockCapRim, RockDeepA, 1.00f), // balancing caprock
                new StrataStripDef(1.00f,  capBulge * 0.56f, RockDeepA, RockCapTop, 1.04f)  // bevelled cap top
            };

            const int segs = 10;
            int stripCount = strips.Length;
            int rings = stripCount + 1;

            float aspectX = SceneryNoise.Range(rng, 0.90f, 1.25f);
            float aspectZ = SceneryNoise.Range(rng, 0.80f, 1.15f);
            float p2 = SceneryNoise.Range(rng, 0f, 6.28f);
            float p3 = SceneryNoise.Range(rng, 0f, 6.28f);
            float leanX = SceneryNoise.Range(rng, -0.14f, 0.14f);
            float leanZ = SceneryNoise.Range(rng, -0.14f, 0.14f);

            var lobe = new float[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                lobe[j] = 1.0f + 0.18f * Mathf.Cos(2f * a + p2) + 0.10f * Mathf.Cos(3f * a + p3);
            }

            bool real = SceneryMeshBuilder.BakeSurfaces;
            var ringVerts = new Vector3[rings * segs];
            for (int r = 0; r < rings; r++)
            {
                float h = r == 0 ? -0.10f : strips[r - 1].TopH;
                float radBase = r == 0 ? baseR : strips[r - 1].TopR;
                float bend = Mathf.Clamp01(h) * Mathf.Clamp01(h);
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float breakJit = real && r > 0 ? (0.91f + 0.18f * SceneryNoise.Hash(r * 17 + j, seed, 29)) : 1f;
                    float rad = radBase * lobe[j] * breakJit;
                    ringVerts[r * segs + j] = new Vector3(
                        Mathf.Cos(a) * rad * aspectX + leanX * bend,
                        h,
                        Mathf.Sin(a) * rad * aspectZ + leanZ * bend);
                }
            }

            var stripBotCols = new Color[stripCount * segs];
            var stripTopCols = new Color[stripCount * segs];
            for (int s = 0; s < stripCount; s++)
            {
                Color bc = TintVariant(strips[s].BotCol, varShift);
                Color tc = TintVariant(strips[s].TopCol, varShift);
                float sh = strips[s].UnderShade;
                for (int j = 0; j < segs; j++)
                {
                    stripBotCols[s * segs + j] = ScaleColor(bc, sh);
                    stripTopCols[s * segs + j] = ScaleColor(tc, sh);
                }
            }

            Color capEdge = TintVariant(RockCapTop, varShift);
            if (real)
            {
                int capLayer = (variant % 2 == 0) ? RealLook.RedRock : RealLook.Cliff;
                EmitSplitRealLoft(b, ringVerts, rings, segs, stripBotCols, stripTopCols,
                    splitRing: 6, lowerLayer: RealLook.Sandstone, upperLayer: capLayer,
                    new Vector3(leanX, 1.04f, leanZ), ScaleColor(capEdge, 1.06f), capEdge, creaseCos: 0.76f);
            }
            else
            {
                b.AddStratifiedLoft(ringVerts, rings, segs, stripBotCols, stripTopCols,
                    capTop: true, capCenter: new Vector3(leanX, 1.04f, leanZ),
                    capCenterCol: ScaleColor(capEdge, 1.06f), capEdgeCol: capEdge, creaseCos: 0.76f);
            }

            return b.ToMesh("Hoodoo_" + variant);
        }

        static void EmitSplitRealLoft(SceneryMeshBuilder b, Vector3[] ringVerts, int rings, int segs,
                                      Color[] stripBotCols, Color[] stripTopCols, int splitRing,
                                      int lowerLayer, int upperLayer, Vector3 capCenter,
                                      Color capCenterCol, Color capEdgeCol, float creaseCos)
        {
            int split = Mathf.Clamp(splitRing, 1, rings - 2);
            int lowRings = split + 1;
            int lowStrips = split;
            var lowVerts = new Vector3[lowRings * segs];
            var lowBot = new Color[lowStrips * segs];
            var lowTop = new Color[lowStrips * segs];
            Array.Copy(ringVerts, 0, lowVerts, 0, lowVerts.Length);
            Array.Copy(stripBotCols, 0, lowBot, 0, lowBot.Length);
            Array.Copy(stripTopCols, 0, lowTop, 0, lowTop.Length);

            SetSurf(b, lowerLayer, tint: 0.44f, shade: 0.08f);
            b.AddStratifiedLoft(lowVerts, lowRings, segs, lowBot, lowTop,
                capTop: false, capCenter: Vector3.zero, capCenterCol: capCenterCol, capEdgeCol: capEdgeCol, creaseCos: creaseCos);

            int hiRings = rings - split;
            int hiStrips = hiRings - 1;
            var hiVerts = new Vector3[hiRings * segs];
            var hiBot = new Color[hiStrips * segs];
            var hiTop = new Color[hiStrips * segs];
            Array.Copy(ringVerts, split * segs, hiVerts, 0, hiVerts.Length);
            Array.Copy(stripBotCols, split * segs, hiBot, 0, hiBot.Length);
            Array.Copy(stripTopCols, split * segs, hiTop, 0, hiTop.Length);

            SetSurf(b, upperLayer, tint: 0.48f, shade: 0.04f);
            b.AddStratifiedLoft(hiVerts, hiRings, segs, hiBot, hiTop,
                capTop: true, capCenter: capCenter, capCenterCol: capCenterCol, capEdgeCol: capEdgeCol, creaseCos: creaseCos);
            SetSurf(b, 0);
        }

        static Mesh BuildRockFin(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 6800 + variant * 431;
            var rng = new System.Random(seed);
            float varShift = (variant - 1.5f) * 0.65f;

            // Thin standing sandstone blade / fin spire (normalized height 0..1, scaled 8-18 m tall).
            float baseR = 1.25f;
            var strips = new[]
            {
                new StrataStripDef(0.00f,  1.15f, RockTalusToe,  RockTalusToe,  0.80f),
                new StrataStripDef(0.18f,  0.90f, RockTalusToe,  RockTalusMid,  0.90f), // scree skirt
                new StrataStripDef(0.36f,  0.84f, RockDeepA,     RockDeepA,     1.00f), // lower red fin wall
                new StrataStripDef(0.382f, 0.842f, RockDarkSeam, RockDarkSeam,  0.92f),
                new StrataStripDef(0.50f,  0.79f, RockCreamBand, RockCreamBand, 1.00f), // crisp cream band
                new StrataStripDef(0.65f,  0.72f, RockDeepB,     RockDeepA,     1.00f), // upper-mid red wall
                new StrataStripDef(0.672f, 0.722f, RockDarkSeam, RockDarkSeam,  0.92f),
                new StrataStripDef(0.82f,  0.64f, RockOrangeBnd, RockOrangeBnd, 1.00f), // warm orange upper band
                new StrataStripDef(0.94f,  0.52f, RockCapRim,    RockDeepA,     1.00f), // razor upper fin
                new StrataStripDef(1.00f,  0.30f, RockDeepA,     RockCapTop,    1.04f)  // ridge crest
            };

            const int segs = 12;
            int stripCount = strips.Length;
            int rings = stripCount + 1;

            // Pronounced thin fin blade aspect ratio.
            float aspectX = SceneryNoise.Range(rng, 1.95f, 2.55f);
            float aspectZ = SceneryNoise.Range(rng, 0.34f, 0.48f);
            float p2 = SceneryNoise.Range(rng, 0f, 6.28f);
            float crestTilt = SceneryNoise.Range(rng, -0.055f, 0.055f);

            var lobe = new float[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                lobe[j] = 1.0f + 0.14f * Mathf.Cos(2f * a + p2) + 0.08f * Mathf.Sin(3f * a);
            }

            bool real = SceneryMeshBuilder.BakeSurfaces;
            var ringVerts = new Vector3[rings * segs];
            for (int r = 0; r < rings; r++)
            {
                float h = r == 0 ? -0.10f : strips[r - 1].TopH;
                float radBase = r == 0 ? baseR : strips[r - 1].TopR;
                // Keep all lower strata strictly horizontal; sculpt only the very top crest for needle silhouette.
                float crestMask = SceneryNoise.SmoothStep(0.90f, 1.0f, h);

                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float breakJit = real && r > 0 ? (0.91f + 0.18f * SceneryNoise.Hash(r * 13 + j, seed, 37)) : 1f;
                    float rad = radBase * lobe[j] * breakJit;
                    float yMod = crestMask * (ca * crestTilt + Mathf.Cos(2f * a) * 0.025f
                        + (real ? (SceneryNoise.Hash(j, seed, 53) - 0.5f) * 0.055f : 0f));
                    ringVerts[r * segs + j] = new Vector3(
                        ca * rad * aspectX,
                        h + yMod,
                        sa * rad * aspectZ);
                }
            }

            var stripBotCols = new Color[stripCount * segs];
            var stripTopCols = new Color[stripCount * segs];
            for (int s = 0; s < stripCount; s++)
            {
                Color bc = TintVariant(strips[s].BotCol, varShift);
                Color tc = TintVariant(strips[s].TopCol, varShift);
                float sh = strips[s].UnderShade;
                for (int j = 0; j < segs; j++)
                {
                    stripBotCols[s * segs + j] = ScaleColor(bc, sh);
                    stripTopCols[s * segs + j] = ScaleColor(tc, sh);
                }
            }

            Color capEdge = TintVariant(RockCapTop, varShift);
            if (real)
            {
                int finLayer = (variant % 2 == 0) ? RealLook.RedRock : RealLook.Cliff;
                EmitSplitRealLoft(b, ringVerts, rings, segs, stripBotCols, stripTopCols,
                    splitRing: 2, lowerLayer: RealLook.Sandstone, upperLayer: finLayer,
                    new Vector3(0f, 1.05f, 0f), ScaleColor(capEdge, 1.06f), capEdge, creaseCos: 0.78f);
            }
            else
            {
                b.AddStratifiedLoft(ringVerts, rings, segs, stripBotCols, stripTopCols,
                    capTop: true, capCenter: new Vector3(0f, 1.05f, 0f),
                    capCenterCol: ScaleColor(capEdge, 1.06f), capEdgeCol: capEdge, creaseCos: 0.78f);
            }

            return b.ToMesh("RockFin_" + variant);
        }

        // =====================================================================================
        //  3. NATURAL STONE ARCH — hero landmark (~30 m span, ~21 m tall, crisp horizontal strata)
        // =====================================================================================

        struct ArchVert
        {
            public Vector3 Pos;
            public Vector3 Norm;
            public Vector3 HorizOut;
        }

        struct ArchTri
        {
            public ArchVert A;
            public ArchVert B;
            public ArchVert C;
        }

        struct ArchCutEdge
        {
            public ArchVert P0;
            public ArchVert P1;
            public int PlaneIdx;
        }

        static ArchVert LerpArchVert(ArchVert a, ArchVert b, float t)
        {
            Vector3 pos = Vector3.Lerp(a.Pos, b.Pos, t);
            Vector3 nrm = Vector3.Lerp(a.Norm, b.Norm, t);
            nrm = nrm.sqrMagnitude > 1e-8f ? nrm.normalized : Vector3.up;
            Vector3 hOut = Vector3.Lerp(a.HorizOut, b.HorizOut, t);
            return new ArchVert { Pos = pos, Norm = nrm, HorizOut = hOut };
        }

        static void SplitArchTrisAtY(List<ArchTri> src, float cutY, int planeIdx,
                                     List<ArchTri> dst, List<ArchCutEdge> cutEdges)
        {
            for (int i = 0; i < src.Count; i++)
            {
                ArchTri tri = src[i];
                float d0 = tri.A.Pos.y - cutY;
                float d1 = tri.B.Pos.y - cutY;
                float d2 = tri.C.Pos.y - cutY;

                bool s0 = d0 >= 0f;
                bool s1 = d1 >= 0f;
                bool s2 = d2 >= 0f;

                if ((s0 && s1 && s2) || (!s0 && !s1 && !s2))
                {
                    dst.Add(tri);
                    continue;
                }

                // Isolate the lone vertex on one side while preserving cyclic winding (vL, v1, v2).
                ArchVert vL, v1, v2;
                float dL, d1v, d2v;
                if (s0 != s1 && s0 != s2)
                {
                    vL = tri.A; dL = d0; v1 = tri.B; d1v = d1; v2 = tri.C; d2v = d2;
                }
                else if (s1 != s0 && s1 != s2)
                {
                    vL = tri.B; dL = d1; v1 = tri.C; d1v = d2; v2 = tri.A; d2v = d0;
                }
                else
                {
                    vL = tri.C; dL = d2; v1 = tri.A; d1v = d0; v2 = tri.B; d2v = d1;
                }

                float t1 = Mathf.Clamp01(dL / (dL - d1v));
                float t2 = Mathf.Clamp01(dL / (dL - d2v));
                ArchVert m1 = LerpArchVert(vL, v1, t1);
                ArchVert m2 = LerpArchVert(vL, v2, t2);
                m1.Pos.y = cutY;
                m2.Pos.y = cutY;

                if (Vector3.Cross(m1.Pos - vL.Pos, m2.Pos - vL.Pos).sqrMagnitude > 1e-8f)
                    dst.Add(new ArchTri { A = vL, B = m1, C = m2 });
                if (Vector3.Cross(v1.Pos - m1.Pos, v2.Pos - m1.Pos).sqrMagnitude > 1e-8f)
                    dst.Add(new ArchTri { A = m1, B = v1, C = v2 });
                if (Vector3.Cross(v2.Pos - m1.Pos, m2.Pos - m1.Pos).sqrMagnitude > 1e-8f)
                    dst.Add(new ArchTri { A = m1, B = v2, C = m2 });

                if ((m2.Pos - m1.Pos).sqrMagnitude > 1e-6f)
                    cutEdges.Add(new ArchCutEdge { P0 = m1, P1 = m2, PlaneIdx = planeIdx });
            }
        }

        static Mesh BuildStoneArch()
        {
            var b = new SceneryMeshBuilder();
            const int seed = 7717;
            var rng = new System.Random(seed);

            const int stations = 28;
            const int radial = 14;
            const float spanHalf = 14.8f;
            const float peakY = 20.5f;

            var spine = new Vector3[stations];
            var radN = new float[stations];
            var radB = new float[stations];

            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)(stations - 1);
                float s = u * 2f - 1f;
                float absS = Mathf.Abs(s);
                float archY = 1f - s * s;

                float x = s * spanHalf + Mathf.Sin(u * Mathf.PI * 2f) * 0.85f;
                float y = -2.4f + Mathf.Pow(Mathf.Max(0f, archY), 0.78f) * (peakY + 2.4f)
                        + Mathf.Sin(u * Mathf.PI * 3f) * 0.34f;
                float z = Mathf.Sin(s * Mathf.PI) * 1.05f;
                spine[i] = new Vector3(x, y, z);

                // Wide sturdy flared feet tapering smoothly into a rounded sculpted sandstone span.
                float footFlare = Mathf.Pow(absS, 2.2f);
                float wideFoot = SceneryNoise.SmoothStep(0.66f, 1.0f, absS);
                float shoulderBulge = Mathf.Exp(-Mathf.Pow((s + 0.42f) * 3.2f, 2f)) * 0.92f;
                radN[i] = 2.42f + footFlare * 3.05f + wideFoot * 1.15f + shoulderBulge;
                radB[i] = 2.82f + footFlare * 2.50f + wideFoot * 0.95f + shoulderBulge * 0.55f;
            }

            Vector3[] tangents, normals, binormals;
            ComputeFrames(spine, Vector3.forward, out tangents, out normals, out binormals);

            // Build smooth unclipped tube positions first to compute silky rounded vertex normals.
            int gridCount = stations * radial;
            var gridPos = new Vector3[gridCount];
            var gridNorm = new Vector3[gridCount];
            var gridHoriz = new Vector3[gridCount];

            for (int i = 0; i < stations; i++)
            {
                Vector3 c = spine[i];
                Vector3 n = normals[i];
                Vector3 bn = binormals[i];
                float rn = radN[i];
                float rb = radB[i];

                for (int j = 0; j < radial; j++)
                {
                    float a = (j / (float)radial) * (Mathf.PI * 2f);
                    Vector3 dir = n * Mathf.Cos(a) + bn * Mathf.Sin(a);
                    Vector3 rawPos = c + n * (Mathf.Cos(a) * rn) + bn * (Mathf.Sin(a) * rb);

                    // Low-frequency sculpted sandstone roundness (no high-frequency blotches).
                    float noise = SceneryNoise.Fbm3D(rawPos.x * 0.08f, rawPos.y * 0.08f, rawPos.z * 0.08f, 2, seed) * 2f - 1f;
                    gridPos[i * radial + j] = rawPos + dir * (noise * 0.30f);
                }
            }

            // Accumulate area-weighted smooth normals across the continuous tube.
            var baseTris = new List<ArchTri>((stations - 1) * radial * 2);
            for (int i = 0; i < stations - 1; i++)
            {
                int r0 = i * radial;
                int r1 = (i + 1) * radial;
                for (int j = 0; j < radial; j++)
                {
                    int jNext = (j + 1) % radial;
                    int p00 = r0 + j;
                    int p01 = r0 + jNext;
                    int p10 = r1 + j;
                    int p11 = r1 + jNext;

                    Vector3 fn0 = Vector3.Cross(gridPos[p01] - gridPos[p00], gridPos[p11] - gridPos[p00]);
                    gridNorm[p00] += fn0; gridNorm[p01] += fn0; gridNorm[p11] += fn0;

                    Vector3 fn1 = Vector3.Cross(gridPos[p11] - gridPos[p00], gridPos[p10] - gridPos[p00]);
                    gridNorm[p00] += fn1; gridNorm[p11] += fn1; gridNorm[p10] += fn1;
                }
            }

            for (int k = 0; k < gridCount; k++)
            {
                Vector3 n = gridNorm[k].sqrMagnitude > 1e-8f ? gridNorm[k].normalized : Vector3.up;
                gridNorm[k] = n;
                Vector3 h = new Vector3(n.x, 0f, n.z);
                float hLen = h.magnitude;
                if (hLen > 0.15f)
                    gridHoriz[k] = (h / hLen) * SceneryNoise.SmoothStep(0.15f, 0.55f, hLen);
                else
                    gridHoriz[k] = Vector3.zero;
            }

            for (int i = 0; i < stations - 1; i++)
            {
                int r0 = i * radial;
                int r1 = (i + 1) * radial;
                for (int j = 0; j < radial; j++)
                {
                    int jNext = (j + 1) % radial;
                    int p00 = r0 + j;
                    int p01 = r0 + jNext;
                    int p10 = r1 + j;
                    int p11 = r1 + jNext;

                    ArchVert v00 = new ArchVert { Pos = gridPos[p00], Norm = gridNorm[p00], HorizOut = gridHoriz[p00] };
                    ArchVert v01 = new ArchVert { Pos = gridPos[p01], Norm = gridNorm[p01], HorizOut = gridHoriz[p01] };
                    ArchVert v10 = new ArchVert { Pos = gridPos[p10], Norm = gridNorm[p10], HorizOut = gridHoriz[p10] };
                    ArchVert v11 = new ArchVert { Pos = gridPos[p11], Norm = gridNorm[p11], HorizOut = gridHoriz[p11] };

                    baseTris.Add(new ArchTri { A = v00, B = v01, C = v11 });
                    baseTris.Add(new ArchTri { A = v00, B = v11, C = v10 });
                }
            }

            // 5 exact horizontal band cut heights -> 6 crisp geological sandstone bands of varied widths
            // with 3 to 4.2 cm physical in/out ledges and doubled vertices at every band transition.
            // Warm red-brown / terracotta / ochre-buff palette matching the Mesa (zero white blotches).
            float[] cutYs = { 3.2f, 7.6f, 10.8f, 15.6f, 19.1f };
            float[] bandLedge = { +0.022f, -0.014f, +0.018f, -0.016f, +0.012f, +0.038f };
            Color warmOchreBand = new Color(0.792f, 0.558f, 0.352f); // warm sunlit ochre-buff, never stark white
            Color[] bandCols =
            {
                Color.Lerp(RockTalusMid, RockDeepA, 0.55f), // Band 0: flared talus-red foot
                RockDeepA,                                   // Band 1: deep red-brown cliff
                warmOchreBand,                               // Band 2: narrower warm ochre stratum
                RockDeepB,                                   // Band 3: rich dark terracotta
                RockOrangeBnd,                               // Band 4: warm orange sandstone
                RockCapRim                                   // Band 5: crown caprock
            };

            var curTris = baseTris;
            var nextTris = new List<ArchTri>(baseTris.Count + 512);
            var cutEdges = new List<ArchCutEdge>(256);

            for (int p = 0; p < cutYs.Length; p++)
            {
                nextTris.Clear();
                SplitArchTrisAtY(curTris, cutYs[p], p, nextTris, cutEdges);
                var swap = curTris;
                curTris = nextTris;
                nextTris = swap;
            }

            // Emit all clipped band triangles with doubled vertices at band boundaries and smooth normals within each band.
            bool real = SceneryMeshBuilder.BakeSurfaces;
            int triCount = curTris.Count;
            if (real)
            {
                int[] bandLayers =
                {
                    RealLook.Sandstone,
                    RealLook.RedRock,
                    RealLook.Sandstone,
                    RealLook.RedRock,
                    RealLook.RedRock,
                    RealLook.Cliff
                };
                for (int targetBand = 0; targetBand < bandCols.Length; targetBand++)
                {
                    var bv = new List<Vector3>(triCount);
                    var bn = new List<Vector3>(triCount);
                    var bc = new List<Color>(triCount);
                    var bt = new List<int>(triCount);

                    float ledge = bandLedge[targetBand];
                    Color baseCol = bandCols[targetBand];
                    for (int ti = 0; ti < triCount; ti++)
                    {
                        ArchTri tri = curTris[ti];
                        float midY = (tri.A.Pos.y + tri.B.Pos.y + tri.C.Pos.y) * (1f / 3f);
                        int band = 0;
                        while (band < cutYs.Length && midY > cutYs[band]) band++;
                        if (band != targetBand) continue;

                        for (int k = 0; k < 3; k++)
                        {
                            ArchVert v = k == 0 ? tri.A : (k == 1 ? tri.B : tri.C);
                            float crag = (SceneryNoise.Fbm3D(v.Pos.x * 0.24f, v.Pos.y * 0.30f, v.Pos.z * 0.24f, 2, seed + 71) - 0.5f) * 0.26f;
                            bv.Add(v.Pos + v.HorizOut * (ledge + crag));
                            bn.Add(v.Norm);

                            Color col = baseCol;
                            if (band == bandCols.Length - 1 && v.Norm.y > 0.30f)
                            {
                                float topT = SceneryNoise.SmoothStep(0.30f, 0.85f, v.Norm.y);
                                col = Color.Lerp(col, RockCapTop, topT * 0.80f);
                            }

                            float underAO = v.Norm.y < 0f ? Mathf.Lerp(1.0f, 0.62f, -v.Norm.y) : 1.0f;
                            float baseAO = band == 0
                                ? Mathf.Lerp(0.76f, 1.0f, SceneryNoise.SmoothStep(-1.4f, 2.4f, v.Pos.y))
                                : 1.0f;
                            bc.Add(ScaleColor(col, Mathf.Clamp(underAO * baseAO, 0.48f, 1.06f)));
                            bt.Add(bt.Count);
                        }
                    }

                    if (bt.Count > 0)
                    {
                        SetSurf(b, bandLayers[targetBand], tint: 0.46f, shade: targetBand == 0 ? 0.10f : 0.04f);
                        b.AddSmoothWithNormals(bv.ToArray(), bn.ToArray(), bc.ToArray(), bt.ToArray());
                    }
                }
                SetSurf(b, RealLook.Cliff, tint: 0.42f, shade: 0.20f);
            }
            else
            {
                var outVerts = new Vector3[triCount * 3];
                var outNorms = new Vector3[triCount * 3];
                var outCols = new Color[triCount * 3];
                var outTris = new int[triCount * 3];

                for (int ti = 0; ti < triCount; ti++)
                {
                    ArchTri tri = curTris[ti];
                    float midY = (tri.A.Pos.y + tri.B.Pos.y + tri.C.Pos.y) * (1f / 3f);
                    int band = 0;
                    while (band < cutYs.Length && midY > cutYs[band]) band++;

                    float ledge = bandLedge[band];
                    Color baseCol = bandCols[band];

                    for (int k = 0; k < 3; k++)
                    {
                        ArchVert v = k == 0 ? tri.A : (k == 1 ? tri.B : tri.C);
                        int vi = ti * 3 + k;

                        outVerts[vi] = v.Pos + v.HorizOut * ledge;
                        outNorms[vi] = v.Norm;

                        Color col = baseCol;
                        if (band == bandCols.Length - 1 && v.Norm.y > 0.30f)
                        {
                            float topT = SceneryNoise.SmoothStep(0.30f, 0.85f, v.Norm.y);
                            col = Color.Lerp(col, RockCapTop, topT * 0.80f);
                        }

                        float underAO = v.Norm.y < 0f ? Mathf.Lerp(1.0f, 0.62f, -v.Norm.y) : 1.0f;
                        float baseAO = band == 0
                            ? Mathf.Lerp(0.76f, 1.0f, SceneryNoise.SmoothStep(-1.4f, 2.4f, v.Pos.y))
                            : 1.0f;
                        outCols[vi] = ScaleColor(col, Mathf.Clamp(underAO * baseAO, 0.48f, 1.06f));
                        outTris[vi] = vi;
                    }
                }
                b.AddSmoothWithNormals(outVerts, outNorms, outCols, outTris);
            }

            // Seal every 3-4 cm horizontal ledge step with a crisp bevel lip quad (watertight, catches sun & seam shadow).
            for (int e = 0; e < cutEdges.Count; e++)
            {
                ArchCutEdge edge = cutEdges[e];
                int lo = edge.PlaneIdx;
                int hi = lo + 1;
                float lLo = bandLedge[lo];
                float lHi = bandLedge[hi];
                float step = lHi - lLo;
                if (Mathf.Abs(step) < 1e-4f) continue;

                float crag0 = real
                    ? (SceneryNoise.Fbm3D(edge.P0.Pos.x * 0.24f, edge.P0.Pos.y * 0.30f, edge.P0.Pos.z * 0.24f, 2, seed + 71) - 0.5f) * 0.26f
                    : 0f;
                float crag1 = real
                    ? (SceneryNoise.Fbm3D(edge.P1.Pos.x * 0.24f, edge.P1.Pos.y * 0.30f, edge.P1.Pos.z * 0.24f, 2, seed + 71) - 0.5f) * 0.26f
                    : 0f;

                Vector3 aLo = edge.P0.Pos + edge.P0.HorizOut * (lLo + crag0);
                Vector3 bLo = edge.P1.Pos + edge.P1.HorizOut * (lLo + crag1);
                Vector3 aHi = edge.P0.Pos + edge.P0.HorizOut * (lHi + crag0);
                Vector3 bHi = edge.P1.Pos + edge.P1.HorizOut * (lHi + crag1);

                Vector3 nMid = (edge.P0.Norm + edge.P1.Norm) * 0.5f;
                Vector3 lipHint = (step > 0f ? Vector3.down : Vector3.up)
                                + new Vector3(nMid.x, 0f, nMid.z) * 0.25f;
                Color lipCol = step > 0f
                    ? RockDarkSeam
                    : Color.Lerp(bandCols[lo], RockCapTop, 0.42f);

                if (Vector3.Dot(Vector3.Cross(bLo - aLo, bHi - aLo), lipHint) >= 0f)
                    b.AddFlatQuad(aLo, bLo, bHi, aHi, lipCol, lipCol, lipCol, lipCol);
                else
                    b.AddFlatQuad(aLo, aHi, bHi, bLo, lipCol, lipCol, lipCol, lipCol);
            }
            if (real) SetSurf(b, 0);

            // Compact sandstone talus boulders grounding both wide feet of the arch (keeps total arch < 2,500 tris).
            Color baseRock = RockTints[0];
            Color darkRock = Palette.Darker(baseRock, 0.45f);
            for (int leg = -1; leg <= 1; leg += 2)
            {
                Vector3 foot = leg < 0 ? spine[0] : spine[stations - 1];
                foot.y = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float ang = (k / 4f) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.4f, 0.4f);
                    float dist = SceneryNoise.Range(rng, 4.6f, 7.8f);
                    Vector3 bp = foot + new Vector3(Mathf.Cos(ang) * dist, -0.3f, Mathf.Sin(ang) * dist);
                    Vector3 bs = new Vector3(
                        SceneryNoise.Range(rng, 2.0f, 3.6f),
                        SceneryNoise.Range(rng, 1.3f, 2.6f),
                        SceneryNoise.Range(rng, 1.8f, 3.2f));
                    Quaternion br = Quaternion.Euler(
                        SceneryNoise.Range(rng, -12f, 12f),
                        SceneryNoise.Range(rng, 0f, 360f),
                        SceneryNoise.Range(rng, -12f, 12f));
                    AddFacetedRock(b, bp, bs, br, subdiv: k == 0 ? 1 : 0, seed: seed + leg * 100 + k * 37,
                        Color.Lerp(baseRock, RockTints[1], (float)rng.NextDouble() * 0.5f), darkRock, 0.16f);
                }
            }

            return b.ToMesh("StoneArch");
        }

        // =====================================================================================
        //  4. SAGUARO, BARREL CACTUS & PRICKLY PEAR — vivid sage/cactus green (#5E8C3E range)
        // =====================================================================================

        static readonly Color[] CactusTints =
        {
            new Color(0.369f, 0.549f, 0.243f), // #5E8C3E classic sage/cactus green
            new Color(0.322f, 0.514f, 0.227f), // #52833A rich cactus green
            new Color(0.412f, 0.588f, 0.275f), // #699646 sunlit sage green
            new Color(0.337f, 0.533f, 0.290f)  // #56884A cool dusty cactus green
        };

        static Mesh BuildSaguaro(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 8200 + variant * 293;
            var rng = new System.Random(seed);

            Color bodyCol = CactusTints[variant];
            Color woodyBase = new Color(0.34f, 0.36f, 0.22f);
            Color tipCol = new Color(
                Mathf.Clamp01(bodyCol.r * 1.12f + 0.04f),
                Mathf.Clamp01(bodyCol.g * 1.14f + 0.05f),
                Mathf.Clamp01(bodyCol.b * 1.02f + 0.02f));

            // Variant 0 = 2 arms, 1 = 3 arms, 2 = 1 arm, 3 = 0 arms (0-3 curved arms).
            float height = variant == 1 ? 6.2f : (variant == 0 ? 5.4f : (variant == 2 ? 4.8f : 4.0f));
            float baseRadius = variant == 1 ? 0.37f : (variant == 3 ? 0.31f : 0.34f);
            float leanX = SceneryNoise.Range(rng, -0.26f, 0.26f);
            float leanZ = SceneryNoise.Range(rng, -0.22f, 0.22f);

            // 6-rib trunk (compact ~132 tris, crisp green ribs).
            const int trunkSegs = 6;
            var trunkPts = new Vector3[trunkSegs];
            var trunkRads = new float[trunkSegs];
            for (int i = 0; i < trunkSegs; i++)
            {
                float u = i / (float)(trunkSegs - 1);
                float y = Mathf.Lerp(-0.35f, height, u);
                float bend = u * u;
                trunkPts[i] = new Vector3(leanX * bend, y, leanZ * bend);
                float girth = 0.86f + 0.24f * Mathf.Sin(u * Mathf.PI * 0.85f) - 0.14f * u * u;
                trunkRads[i] = baseRadius * girth;
            }

            AddRibbedCactusLimb(b, trunkPts, trunkRads, ribs: 6, ribDepth: 0.15f,
                bodyCol, woodyBase, tipCol, rootDarken: true, domeRings: 1);

            int armCount = variant == 0 ? 2 : (variant == 1 ? 3 : (variant == 2 ? 1 : 0));
            float baseAzimuth = SceneryNoise.Range(rng, 0f, 6.28f);

            for (int a = 0; a < armCount; a++)
            {
                float attachU = armCount == 1
                    ? 0.46f
                    : (armCount == 2 ? (a == 0 ? 0.42f : 0.56f) : (0.36f + a * 0.13f));
                float az = baseAzimuth + a * (armCount == 2 ? 2.85f : 2.15f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));

                float bend = attachU * attachU;
                Vector3 rootPos = new Vector3(leanX * bend, Mathf.Lerp(-0.35f, height, attachU), leanZ * bend);
                float armReach = SceneryNoise.Range(rng, 0.94f, 1.34f);
                float armRise = SceneryNoise.Range(rng, 1.48f, 2.38f);
                float armR = baseRadius * SceneryNoise.Range(rng, 0.65f, 0.77f);

                const int armStations = 5;
                var armPts = new Vector3[armStations];
                var armRads = new float[armStations];
                for (int k = 0; k < armStations; k++)
                {
                    float t = k / (float)(armStations - 1);
                    float horiz;
                    float vert;
                    if (t < 0.46f)
                    {
                        float p = t / 0.46f;
                        float ang = p * (Mathf.PI * 0.5f);
                        horiz = Mathf.Sin(ang) * armReach;
                        vert = (1f - Mathf.Cos(ang)) * armReach * 0.55f - 0.05f * (1f - p);
                    }
                    else
                    {
                        float p = (t - 0.46f) / 0.54f;
                        horiz = armReach + Mathf.Sin(p * 1.2f) * 0.08f;
                        vert = armReach * 0.55f + p * armRise;
                    }
                    armPts[k] = rootPos + outDir * (horiz - baseRadius * 0.25f) + Vector3.up * vert;
                    float armGirth = t < 0.25f ? Mathf.Lerp(0.74f, 1.0f, t / 0.25f) : Mathf.Lerp(1.0f, 0.85f, (t - 0.25f) / 0.75f);
                    armRads[k] = armR * armGirth;
                }

                AddRibbedCactusLimb(b, armPts, armRads, ribs: 4, ribDepth: 0.14f,
                    bodyCol, Palette.Darker(bodyCol, 0.34f), tipCol, rootDarken: true, domeRings: 1);
            }

            return b.ToMesh("Saguaro_" + variant);
        }

        static Mesh BuildBarrelCactus(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 8700 + variant * 179;
            var rng = new System.Random(seed);

            Color bodyCol = CactusTints[(variant + 1) % CactusTints.Length];
            Color baseCol = new Color(0.32f, 0.38f, 0.20f);
            Color tipCol = new Color(0.45f, 0.65f, 0.29f);

            float h = SceneryNoise.Range(rng, 0.68f, 0.96f);
            float maxR = SceneryNoise.Range(rng, 0.36f, 0.48f);

            const int rings = 5;
            var pts = new Vector3[rings];
            var rads = new float[rings];
            for (int i = 0; i < rings; i++)
            {
                float u = i / (float)(rings - 1);
                pts[i] = new Vector3(0f, Mathf.Lerp(-0.12f, h * 0.86f, u), 0f);
                rads[i] = maxR * Mathf.Sin(Mathf.Lerp(0.42f, 2.45f, u));
            }

            AddRibbedCactusLimb(b, pts, rads, ribs: 8, ribDepth: 0.14f,
                bodyCol, baseCol, tipCol, rootDarken: true, domeRings: 1);

            if (variant < 2)
            {
                Color bloomCol = variant == 0
                    ? new Color(0.98f, 0.82f, 0.20f)
                    : new Color(0.96f, 0.46f, 0.18f);
                Color bloomDark = Palette.Darker(bloomCol, 0.32f);
                Vector3 topCenter = new Vector3(0f, h * 0.96f, 0f);
                for (int k = 0; k < 4; k++)
                {
                    float ang = (k / 4f) * (Mathf.PI * 2f) + variant * 0.5f;
                    Vector3 bp = topCenter + new Vector3(Mathf.Cos(ang) * (maxR * 0.28f), 0f, Mathf.Sin(ang) * (maxR * 0.28f));
                    AddFacetedRock(b, bp, new Vector3(0.08f, 0.07f, 0.08f), Quaternion.identity,
                        subdiv: 0, seed: seed + k * 19, bloomCol, bloomDark, 0f);
                }
            }

            return b.ToMesh("BarrelCactus_" + variant);
        }

        static Mesh BuildPricklyPear(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 8950 + variant * 211;
            var rng = new System.Random(seed);

            Color padCol = CactusTints[variant % CactusTints.Length];
            Color padLight = new Color(
                Mathf.Clamp01(padCol.r * 1.14f + 0.04f),
                Mathf.Clamp01(padCol.g * 1.14f + 0.04f),
                Mathf.Clamp01(padCol.b * 1.05f));
            Color padDark = Palette.Darker(padCol, 0.40f);

            Vector3[] unitVerts;
            int[] unitTris;
            CreateIcosphere(0, out unitVerts, out unitTris); // 20 tris per flat pad -> ~100 tris total

            // 5 chunky flat oval pads stacked & branching outward (iconic desert foreground plant).
            int padCount = 5;
            Vector3[] padPos =
            {
                new Vector3( 0.00f, 0.24f,  0.00f),
                new Vector3(-0.34f, 0.44f,  0.10f),
                new Vector3( 0.34f, 0.48f, -0.08f),
                new Vector3( 0.06f, 0.66f,  0.22f),
                new Vector3(-0.22f, 0.78f, -0.14f)
            };
            Vector3[] padEuler =
            {
                new Vector3( 4f,  15f + variant * 40f, -6f),
                new Vector3(-12f, 52f + variant * 35f,  26f),
                new Vector3( 14f, -35f + variant * 30f, -24f),
                new Vector3( 18f,  80f + variant * 25f,  12f),
                new Vector3(-10f, 110f + variant * 30f, -18f)
            };

            for (int p = 0; p < padCount; p++)
            {
                float s = p == 0 ? 1.0f : SceneryNoise.Range(rng, 0.72f, 0.95f);
                Vector3 scale = new Vector3(0.28f * s, 0.34f * s, 0.085f * s);
                Quaternion rot = Quaternion.Euler(padEuler[p]);
                Color pBase = SceneryNoise.JitterColor(padCol, 0.035f, rng);

                var verts = new Vector3[unitVerts.Length];
                var cols = new Color[unitVerts.Length];
                for (int i = 0; i < unitVerts.Length; i++)
                {
                    Vector3 d = unitVerts[i];
                    Vector3 v = rot * Vector3.Scale(d, scale) + padPos[p];
                    verts[i] = v;
                    float hT = SceneryNoise.SmoothStep(0.05f, 0.90f, v.y);
                    cols[i] = Color.Lerp(padDark, Color.Lerp(pBase, padLight, hT * 0.55f), 0.35f + 0.65f * hT);
                }
                b.AddSmoothIndexed(verts, cols, unitTris, normalUpBias: 0.25f);
            }

            // Two tiny golden-yellow cactus buds on the upper pads.
            Color budCol = variant == 1 ? new Color(0.95f, 0.42f, 0.22f) : new Color(0.98f, 0.84f, 0.22f);
            AddBeamBetween(b, padPos[3] + new Vector3(0f, 0.22f, 0f), padPos[3] + new Vector3(0.03f, 0.34f, 0.02f),
                0.045f, 0.045f, Palette.Darker(budCol, 0.2f), budCol, Vector3.right);
            AddBeamBetween(b, padPos[4] + new Vector3(-0.04f, 0.20f, 0f), padPos[4] + new Vector3(-0.06f, 0.32f, -0.02f),
                0.042f, 0.042f, Palette.Darker(budCol, 0.2f), budCol, Vector3.right);

            return b.ToMesh("PricklyPear_" + variant);
        }

        static void AddRibbedCactusLimb(SceneryMeshBuilder b, Vector3[] spine, float[] radii,
                                        int ribs, float ribDepth,
                                        Color bodyCol, Color rootCol, Color tipCol,
                                        bool rootDarken, int domeRings = 1)
        {
            int pCount = spine.Length;
            int ringVerts = ribs * 2;

            Vector3[] tangents, normals, binormals;
            ComputeFrames(spine, Vector3.right, out tangents, out normals, out binormals);

            int totalRings = pCount + domeRings;
            var verts = new Vector3[totalRings * ringVerts + 1];
            var cols = new Color[totalRings * ringVerts + 1];

            Vector3 lastC = spine[pCount - 1];
            Vector3 lastT = tangents[pCount - 1];
            Vector3 lastN = normals[pCount - 1];
            Vector3 lastB = binormals[pCount - 1];
            float lastR = radii[pCount - 1];

            for (int r = 0; r < totalRings; r++)
            {
                Vector3 c, n, bn;
                float baseR;
                float u;
                float ribScale;

                if (r < pCount)
                {
                    c = spine[r];
                    n = normals[r];
                    bn = binormals[r];
                    baseR = radii[r];
                    u = r / (float)Mathf.Max(1, pCount - 1);
                    ribScale = 1f;
                }
                else
                {
                    float capFrac = (r - pCount + 1) / (float)(domeRings + 1);
                    float ang = capFrac * (Mathf.PI * 0.5f);
                    c = lastC + lastT * (Mathf.Sin(ang) * lastR * 0.90f);
                    n = lastN;
                    bn = lastB;
                    baseR = lastR * Mathf.Cos(ang);
                    u = 1f;
                    ribScale = Mathf.Cos(ang);
                }

                for (int j = 0; j < ringVerts; j++)
                {
                    float theta = (j / (float)ringVerts) * (Mathf.PI * 2f);
                    bool isCrest = (j & 1) == 0;
                    float rad = baseR * (1f + (isCrest ? ribDepth : -ribDepth) * ribScale);
                    Vector3 offset = n * (Mathf.Cos(theta) * rad) + bn * (Mathf.Sin(theta) * rad);

                    int idx = r * ringVerts + j;
                    verts[idx] = c + offset;

                    Color col = Color.Lerp(bodyCol, tipCol, SceneryNoise.SmoothStep(0.65f, 1.0f, u));
                    if (rootDarken)
                        col = Color.Lerp(rootCol, col, SceneryNoise.SmoothStep(0.0f, 0.22f, u));

                    float ribShade = isCrest ? (1f + 0.11f * ribScale) : (1f - 0.24f * ribScale);
                    cols[idx] = ScaleColor(col, ribShade);
                }
            }

            int poleIdx = totalRings * ringVerts;
            verts[poleIdx] = lastC + lastT * (lastR * 0.95f);
            cols[poleIdx] = tipCol;

            var tris = new int[(totalRings - 1) * ringVerts * 6 + ringVerts * 3];
            int t = 0;
            for (int r = 0; r < totalRings - 1; r++)
            {
                int row0 = r * ringVerts;
                int row1 = (r + 1) * ringVerts;
                for (int j = 0; j < ringVerts; j++)
                {
                    int jNext = (j + 1) % ringVerts;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;

                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            int lastRow = (totalRings - 1) * ringVerts;
            for (int j = 0; j < ringVerts; j++)
            {
                int jNext = (j + 1) % ringVerts;
                tris[t++] = poleIdx;
                tris[t++] = lastRow + j;
                tris[t++] = lastRow + jNext;
            }

            b.AddSmoothIndexed(verts, cols, tris);
        }

        // =====================================================================================
        //  5. DESERT SHRUB / SAGEBRUSH (olive & grey-green) & DRY GRASS TUFTS
        // =====================================================================================

        static readonly Color[] ShrubTints =
        {
            new Color(0.455f, 0.525f, 0.415f), // #74866A dusty sage grey-green
            new Color(0.420f, 0.494f, 0.286f), // #6B7E49 warm desert olive
            new Color(0.357f, 0.443f, 0.267f), // #5B7144 deeper juniper olive-green
            new Color(0.490f, 0.545f, 0.392f)  // #7D8B64 pale sagebrush grey-olive
        };

        static Mesh BuildShrub(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 9100 + variant * 251;
            var rng = new System.Random(seed);

            Color leafCol = ShrubTints[variant];
            Color tipCol = Palette.Lighter(leafCol, 0.18f);
            Color coreDark = new Color(leafCol.r * 0.42f, leafCol.g * 0.44f, leafCol.b * 0.36f);

            // 4-5 overlapping varied-size smooth sagebrush lobes (176 / 208 tris) with crown-centred normals & sway!
            int lobes = 4 + (variant & 1);
            Vector3 bushCenter = new Vector3(0f, 0.42f, 0f);
            Vector3 bushRadii = new Vector3(1.12f, 0.78f, 1.12f);

            for (int l = 0; l < lobes; l++)
            {
                bool centerLobe = l == 0;
                float ang = centerLobe ? 0f : ((l - 1) / (float)(lobes - 1)) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                float dist = centerLobe ? 0f : SceneryNoise.Range(rng, 0.34f, 0.62f);
                float rXZ = centerLobe ? SceneryNoise.Range(rng, 0.56f, 0.70f) : SceneryNoise.Range(rng, 0.38f, 0.56f);
                float rY = rXZ * SceneryNoise.Range(rng, 0.58f, 0.84f);

                Vector3 lobePos = new Vector3(
                    Mathf.Cos(ang) * dist,
                    (centerLobe ? rY * 0.72f : rY * 0.56f) + SceneryNoise.Range(rng, -0.04f, 0.08f),
                    Mathf.Sin(ang) * dist);
                Vector3 rad = new Vector3(rXZ, rY, rXZ * SceneryNoise.Range(rng, 0.90f, 1.12f));
                Color lobeBase = SceneryNoise.JitterColor(leafCol, 0.045f, rng);

                FoliageMeshes.AddSmoothCrownLobe(b, lobePos, rad,
                    highDetail: centerLobe, scallopAmp: 0.17f, seed: seed + l * 43,
                    bushCenter, bushRadii, minY: -0.05f, maxY: 1.12f,
                    swayMinY: 0.06f, swayMaxY: 1.12f, maxSwayWeight: 0.44f,
                    coreDark, lobeBase, tipCol);
            }

            return b.ToMesh("Shrub_" + variant);
        }

        static Mesh BuildGrassTuft(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 9600 + variant * 197;
            var rng = new System.Random(seed);

            Color rootCol = new Color(0.48f, 0.42f, 0.27f);
            Color midCol = variant == 2
                ? new Color(0.54f, 0.58f, 0.34f)  // olive-sage dry grass
                : new Color(0.75f, 0.67f, 0.45f); // pale bleached desert straw
            Color tipCol = variant == 2
                ? new Color(0.68f, 0.71f, 0.46f)
                : new Color(0.87f, 0.80f, 0.58f); // sun-bleached cream straw tips

            // 6 bold arching double-sided blades = 24 tris per tuft (super cheap for dense verge carpet).
            const int blades = 6;
            for (int i = 0; i < blades; i++)
            {
                float az = (i / (float)blades) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.32f, 0.32f);
                float h = SceneryNoise.Range(rng, 0.46f, 0.82f);
                float lean = SceneryNoise.Range(rng, 0.20f, 0.48f);
                float wBase = SceneryNoise.Range(rng, 0.072f, 0.105f);

                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                Vector3 root = outDir * SceneryNoise.Range(rng, 0.02f, 0.14f) + Vector3.down * 0.04f;

                Vector3 p0L = root - sideDir * wBase;
                Vector3 p0R = root + sideDir * wBase;
                Vector3 tip = root + outDir * lean + Vector3.up * h;

                Color cBase = FoliageMeshes.WithFoliageAlpha(Color.Lerp(rootCol, midCol, 0.35f), 0f);
                Color cMid  = FoliageMeshes.WithFoliageAlpha(midCol, 0.28f);
                Color cTip  = FoliageMeshes.WithFoliageAlpha(SceneryNoise.JitterColor(tipCol, 0.035f, rng), 0.54f);

                // Double-sided arched triangle blade + slight mid bend: 4 tris/blade -> 24 tris/tuft.
                Vector3 midCenter = root + outDir * (lean * 0.42f) + Vector3.up * (h * 0.54f);
                Vector3 p1L = midCenter - sideDir * (wBase * 0.48f);

                b.AddFlatTriangle(p0L, p1L, p0R, cBase, cMid, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p1L, tip, p0R, cMid, cTip, cBase, normalUpBias: 0.72f);

                b.AddFlatTriangle(p0R, p1L, p0L, cBase, cMid, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p0R, tip, p1L, cBase, cTip, cMid, normalUpBias: 0.72f);
            }

            return b.ToMesh("GrassTuft_" + variant);
        }

        // =====================================================================================
        //  6. DEAD TREE — twisted, sun-bleached bare desert snag with crooked branches
        // =====================================================================================

        static Mesh BuildDeadTree(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 10400 + variant * 353;
            var rng = new System.Random(seed);

            Color barkSun = new Color(0.62f, 0.56f, 0.47f);  // sun-bleached driftwood grey-tan
            Color barkDark = new Color(0.32f, 0.25f, 0.19f); // weathered root & fork bark

            float height = SceneryNoise.Range(rng, 3.6f, 4.8f);
            float trunkR = SceneryNoise.Range(rng, 0.22f, 0.28f);
            float twistAngle = SceneryNoise.Range(rng, 0f, 6.28f);

            const int trunkPtsCount = 6;
            var trunkPts = new Vector3[trunkPtsCount];
            var trunkRads = new float[trunkPtsCount];
            for (int i = 0; i < trunkPtsCount; i++)
            {
                float u = i / (float)(trunkPtsCount - 1);
                float bend = Mathf.Sin(u * 2.5f + variant * 1.1f) * 0.45f * u;
                float bendZ = Mathf.Cos(u * 2.1f + twistAngle) * 0.38f * u;
                trunkPts[i] = new Vector3(bend, Mathf.Lerp(-0.35f, height, u), bendZ);
                float rootFlare = i == 0 ? 1.55f : (i == 1 ? 1.12f : 1.0f);
                trunkRads[i] = Mathf.Lerp(trunkR, 0.045f, Mathf.Pow(u, 0.82f)) * rootFlare;
            }
            AddGnarledBranch(b, trunkPts, trunkRads, radialSegs: 5, barkSun, barkDark, seed);

            const int mainBranches = 3;
            for (int br = 0; br < mainBranches; br++)
            {
                int attachIdx = 2 + br;
                Vector3 start = trunkPts[Mathf.Min(attachIdx, trunkPtsCount - 2)];
                float az = twistAngle + br * 2.15f + SceneryNoise.Range(rng, -0.4f, 0.4f);
                Vector3 dir = new Vector3(Mathf.Cos(az), SceneryNoise.Range(rng, 0.42f, 0.82f), Mathf.Sin(az)).normalized;
                float len = SceneryNoise.Range(rng, 1.45f, 2.35f);
                float r0 = trunkRads[Mathf.Min(attachIdx, trunkPtsCount - 2)] * 0.74f;

                var brPts = new Vector3[4];
                var brRads = new float[4];
                Vector3 cur = start;
                Vector3 stepDir = dir;
                for (int k = 0; k < 4; k++)
                {
                    float u = k / 3f;
                    brPts[k] = cur;
                    brRads[k] = Mathf.Lerp(r0, 0.025f, u);
                    stepDir = (stepDir + new Vector3(
                        SceneryNoise.Range(rng, -0.35f, 0.35f),
                        SceneryNoise.Range(rng, -0.10f, 0.32f),
                        SceneryNoise.Range(rng, -0.35f, 0.35f))).normalized;
                    cur += stepDir * (len * 0.33f);
                }
                AddGnarledBranch(b, brPts, brRads, radialSegs: 4, barkSun, barkDark, seed + br * 79);

                Vector3 twigStart = brPts[1];
                Vector3 twigDir = (Quaternion.Euler(SceneryNoise.Range(rng, -25f, 25f),
                                                    SceneryNoise.Range(rng, 35f, 75f) * (br % 2 == 0 ? 1 : -1),
                                                    0f) * dir + Vector3.up * 0.35f).normalized;
                float twigLen = SceneryNoise.Range(rng, 0.75f, 1.20f);
                var twigPts = new[]
                {
                    twigStart,
                    twigStart + twigDir * (twigLen * 0.5f) + Vector3.up * 0.12f,
                    twigStart + twigDir * twigLen + new Vector3(0.15f, 0.22f, -0.12f)
                };
                var twigRads = new[] { brRads[1] * 0.68f, brRads[1] * 0.38f, 0.015f };
                AddGnarledBranch(b, twigPts, twigRads, radialSegs: 3, barkSun, barkDark, seed + br * 131 + 17);
            }

            return b.ToMesh("DeadTree_" + variant);
        }

        static void AddGnarledBranch(SceneryMeshBuilder b, Vector3[] spine, float[] radii,
                                     int radialSegs, Color sunCol, Color darkCol, int seed)
        {
            int pCount = spine.Length;
            Vector3[] tangents, normals, binormals;
            ComputeFrames(spine, Vector3.right, out tangents, out normals, out binormals);

            var verts = new Vector3[pCount * radialSegs + 1];
            var cols = new Color[pCount * radialSegs + 1];

            for (int i = 0; i < pCount; i++)
            {
                float u = i / (float)Mathf.Max(1, pCount - 1);
                Vector3 c = spine[i];
                Vector3 n = normals[i];
                Vector3 bn = binormals[i];
                float rad = radii[i];

                for (int j = 0; j < radialSegs; j++)
                {
                    float a = (j / (float)radialSegs) * (Mathf.PI * 2f) + u * 1.4f;
                    float gnarl = 0.85f + 0.30f * SceneryNoise.Hash(i * 11 + j, seed, 3);
                    Vector3 dir = n * Mathf.Cos(a) + bn * Mathf.Sin(a);
                    int idx = i * radialSegs + j;
                    verts[idx] = c + dir * (rad * gnarl);

                    float baseAO = SceneryNoise.SmoothStep(0.0f, 0.32f, u);
                    float sunSide = Mathf.Clamp01(dir.y * 0.45f + 0.55f);
                    cols[idx] = Color.Lerp(darkCol, sunCol, Mathf.Clamp01(baseAO * 0.55f + sunSide * 0.45f));
                }
            }

            int tipPole = pCount * radialSegs;
            verts[tipPole] = spine[pCount - 1] + tangents[pCount - 1] * 0.08f;
            cols[tipPole] = sunCol;

            var tris = new int[(pCount - 1) * radialSegs * 6 + radialSegs * 3];
            int t = 0;
            for (int i = 0; i < pCount - 1; i++)
            {
                int r0 = i * radialSegs;
                int r1 = (i + 1) * radialSegs;
                for (int j = 0; j < radialSegs; j++)
                {
                    int jNext = (j + 1) % radialSegs;
                    int p00 = r0 + j;
                    int p01 = r0 + jNext;
                    int p10 = r1 + j;
                    int p11 = r1 + jNext;

                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            int lastRow = (pCount - 1) * radialSegs;
            for (int j = 0; j < radialSegs; j++)
            {
                int jNext = (j + 1) % radialSegs;
                tris[t++] = tipPole;
                tris[t++] = lastRow + j;
                tris[t++] = lastRow + jNext;
            }

            b.AddFlatIndexed(verts, cols, tris, topHighlight: 0.12f, facetJitter: 0.04f, seed: seed);
        }

        // =====================================================================================
        //  7. WOODEN RANCH FENCE — rough weathered grey-brown posts + 2 split rails (~68 tris)
        // =====================================================================================

        public const float FenceBayLength = 4.5f;

        static Mesh BuildFenceSegment(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 11200 + variant * 227;
            var rng = new System.Random(seed);

            Color woodSun = variant == 0
                ? new Color(0.56f, 0.47f, 0.37f)
                : (variant == 1 ? new Color(0.49f, 0.40f, 0.31f) : new Color(0.60f, 0.53f, 0.45f));
            Color woodDark = Palette.Darker(woodSun, 0.46f);

            bool real = SceneryMeshBuilder.BakeSurfaces;
            float postH = 1.36f + variant * 0.07f + SceneryNoise.Range(rng, -0.05f, 0.06f);
            float tiltX = SceneryNoise.Range(rng, -0.08f, 0.08f);
            float tiltZ = SceneryNoise.Range(rng, -0.06f, 0.06f);
            if (real) SetSurf(b, RealLook.Bark, tint: 0.45f, shade: 0.10f);
            AddRoughTimber(b,
                new Vector3(0f, -0.35f, 0f),
                new Vector3(tiltX, postH, tiltZ),
                0.115f, 0.095f, 5, woodSun, woodDark, seed);

            if (real) SetSurf(b, RealLook.Planks, tint: 0.40f, shade: 0.04f);
            float[] railHeights = { 0.56f + SceneryNoise.Range(rng, -0.05f, 0.05f),
                                    1.06f + SceneryNoise.Range(rng, -0.06f, 0.06f) };
            for (int r = 0; r < 2; r++)
            {
                float y0 = railHeights[r];
                float y1 = y0 + SceneryNoise.Range(rng, -0.05f, 0.05f);
                float sideOff = (r == 0 ? 0.085f : 0.095f);
                AddRoughBeam(b,
                    new Vector3(sideOff, y0, -0.06f),
                    new Vector3(sideOff, y1, FenceBayLength + 0.08f),
                    halfW: 0.044f, halfH: 0.082f,
                    Color.Lerp(woodSun, woodDark, r == 0 ? 0.12f : 0.0f), woodDark, seed + 50 + r * 37);
            }

            if (real) SetSurf(b, 0);
            return b.ToMesh("FenceSegment_" + variant);
        }

        static Mesh BuildFenceEndPost()
        {
            var b = new SceneryMeshBuilder();
            Color woodSun = new Color(0.55f, 0.46f, 0.36f);
            Color woodDark = Palette.Darker(woodSun, 0.46f);
            if (SceneryMeshBuilder.BakeSurfaces) SetSurf(b, RealLook.Bark, tint: 0.45f, shade: 0.10f);
            AddRoughTimber(b, new Vector3(0f, -0.35f, 0f), new Vector3(0.04f, 1.44f, -0.03f),
                0.12f, 0.10f, 5, woodSun, woodDark, 11999);
            if (SceneryMeshBuilder.BakeSurfaces) SetSurf(b, 0);
            return b.ToMesh("FenceEndPost");
        }

        static void AddRoughTimber(SceneryMeshBuilder b, Vector3 a, Vector3 cEnd,
                                   float radA, float radB, int segs,
                                   Color lightCol, Color darkCol, int seed)
        {
            var pts = new[]
            {
                a,
                Vector3.Lerp(a, cEnd, 0.52f) + new Vector3(0.015f, 0f, -0.012f),
                cEnd
            };
            var rads = new[] { radA, Mathf.Lerp(radA, radB, 0.52f), radB };
            AddGnarledBranch(b, pts, rads, segs, lightCol, darkCol, seed);
        }

        static void AddRoughBeam(SceneryMeshBuilder b, Vector3 start, Vector3 end,
                                 float halfW, float halfH, Color sunCol, Color darkCol, int seed)
        {
            const int segs = 2;
            var verts = new Vector3[(segs + 1) * 4];
            var cols = new Color[(segs + 1) * 4];
            Vector2[] corner =
            {
                new Vector2( 1f,  1f),
                new Vector2(-1f,  1f),
                new Vector2(-1f, -1f),
                new Vector2( 1f, -1f)
            };

            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                Vector3 c = Vector3.Lerp(start, end, u);
                c.y += Mathf.Sin(u * Mathf.PI) * ((SceneryNoise.Hash(seed, i, 9) - 0.5f) * 0.06f);
                c.x += Mathf.Sin(u * Mathf.PI) * ((SceneryNoise.Hash(seed + 7, i, 3) - 0.5f) * 0.04f);

                float endAO = Mathf.Lerp(0.76f, 1.0f, Mathf.Sin(u * Mathf.PI) * 0.85f + 0.15f);

                for (int k = 0; k < 4; k++)
                {
                    float jw = 0.88f + 0.24f * SceneryNoise.Hash(i * 5 + k, seed, 11);
                    float jh = 0.88f + 0.24f * SceneryNoise.Hash(i * 5 + k, seed, 23);
                    verts[i * 4 + k] = c + new Vector3(corner[k].x * halfW * jw, corner[k].y * halfH * jh, 0f);

                    float topT = corner[k].y > 0f ? 1.05f : 0.72f;
                    Color col = Color.Lerp(darkCol, sunCol, corner[k].y > 0f ? 0.92f : 0.45f);
                    cols[i * 4 + k] = ScaleColor(col, Mathf.Clamp(endAO * topT, 0.5f, 1.15f));
                }
            }

            var tris = new List<int>(segs * 24 + 12);
            for (int i = 0; i < segs; i++)
            {
                int r0 = i * 4;
                int r1 = (i + 1) * 4;
                for (int k = 0; k < 4; k++)
                {
                    int kNext = (k + 1) % 4;
                    int p00 = r0 + k;
                    int p01 = r0 + kNext;
                    int p10 = r1 + k;
                    int p11 = r1 + kNext;
                    tris.Add(p00); tris.Add(p01); tris.Add(p11);
                    tris.Add(p00); tris.Add(p11); tris.Add(p10);
                }
            }
            tris.Add(0); tris.Add(3); tris.Add(2);
            tris.Add(0); tris.Add(2); tris.Add(1);
            int e = segs * 4;
            tris.Add(e + 0); tris.Add(e + 1); tris.Add(e + 2);
            tris.Add(e + 0); tris.Add(e + 2); tris.Add(e + 3);

            b.AddFlatIndexed(verts, cols, tris.ToArray(), topHighlight: 0.12f, facetJitter: 0.04f, seed: seed);
        }

        // =====================================================================================
        //  8. TUMBLEWEED — tangled airy dry-twig ball (~120 tris)
        // =====================================================================================

        static Mesh BuildTumbleweed(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 12400 + variant * 311;
            var rng = new System.Random(seed);

            Color coreCol = new Color(0.42f, 0.34f, 0.22f);
            Color outerCol = new Color(0.76f, 0.66f, 0.45f);
            float radius = SceneryNoise.Range(rng, 0.52f, 0.68f);

            const int twigs = 10;
            const int segsPerTwig = 3;

            for (int i = 0; i < twigs; i++)
            {
                Quaternion planeRot = Quaternion.Euler(
                    SceneryNoise.Range(rng, 0f, 360f),
                    SceneryNoise.Range(rng, 0f, 360f),
                    SceneryNoise.Range(rng, 0f, 360f));

                float startAng = SceneryNoise.Range(rng, 0f, 6.28f);
                float arcSpan = SceneryNoise.Range(rng, 2.4f, 3.8f);
                float rScale = SceneryNoise.Range(rng, 0.68f, 1.05f);
                float width = SceneryNoise.Range(rng, 0.036f, 0.054f);

                Vector3 prevL = Vector3.zero, prevR = Vector3.zero;
                Color prevCol = coreCol;

                for (int s = 0; s <= segsPerTwig; s++)
                {
                    float u = s / (float)segsPerTwig;
                    float ang = startAng + u * arcSpan;
                    float jitterR = radius * rScale * SceneryNoise.Range(rng, 0.82f, 1.12f);

                    Vector3 local = new Vector3(
                        Mathf.Cos(ang) * jitterR,
                        Mathf.Sin(ang) * jitterR * 0.85f,
                        SceneryNoise.Range(rng, -0.14f, 0.14f));
                    Vector3 p = planeRot * local;
                    p.y = p.y * 0.88f + radius * 0.78f;

                    Vector3 side = (planeRot * Vector3.forward) * (width * (1f - Mathf.Abs(u - 0.5f) * 0.9f));
                    Vector3 curL = p - side;
                    Vector3 curR = p + side;

                    float distFromCore = Mathf.Clamp01((p - Vector3.up * (radius * 0.78f)).magnitude / radius);
                    Color curCol = Color.Lerp(coreCol, outerCol, distFromCore * 0.85f + 0.15f);

                    if (s > 0)
                    {
                        b.AddFlatQuad(prevL, curL, curR, prevR, prevCol, curCol, curCol, prevCol, normalUpBias: 0.45f);
                        b.AddFlatQuad(prevR, curR, curL, prevL, prevCol, curCol, curCol, prevCol, normalUpBias: 0.45f);
                    }

                    prevL = curL;
                    prevR = curR;
                    prevCol = curCol;
                }
            }

            return b.ToMesh("Tumbleweed_" + variant);
        }

        // =====================================================================================
        //  9. ROADSIDE ACCENTS — small stone cairn, weathered cart wheel, wooden sign post
        // =====================================================================================

        static Mesh BuildCairn(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 13100 + variant * 277;
            var rng = new System.Random(seed);

            // 4-5 stacked flat sandstone slabs tapering cleanly from wide base to balancing capstone.
            int tiers = 4 + (variant % 2);
            float y = -0.05f;
            float rad = 0.48f;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            for (int k = 0; k < tiers; k++)
            {
                float h = SceneryNoise.Range(rng, 0.18f, 0.26f) * Mathf.Lerp(1.0f, 0.74f, k / (float)tiers);
                float rx = rad * SceneryNoise.Range(rng, 0.90f, 1.15f);
                float rz = rad * SceneryNoise.Range(rng, 0.82f, 1.08f);
                Vector3 center = new Vector3(
                    k == 0 ? 0f : SceneryNoise.Range(rng, -0.06f, 0.06f),
                    y,
                    k == 0 ? 0f : SceneryNoise.Range(rng, -0.06f, 0.06f));

                Color stone = RockTints[(variant + k) % RockTints.Length];
                Color topCol = Color.Lerp(stone, RockCreamBand, 0.22f);
                Color baseAO = Palette.Darker(stone, 0.44f);
                float yaw = SceneryNoise.Range(rng, 0f, 6.28f);
                Vector3 fwd = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));

                if (real) SetSurf(b, PickRockSurface(stone), tint: 0.45f, shade: k == 0 ? 0.14f : 0.04f);
                b.AddEdgingStone(center, fwd, rx, h, rz, stone, topCol, baseAO, seed + k * 41);
                y += h * 0.78f;
                rad *= 0.76f;
            }
            if (real) SetSurf(b, 0);

            return b.ToMesh("Cairn_" + variant);
        }

        static Mesh BuildCartWheel(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 13800 + variant * 199;
            var rng = new System.Random(seed);
            bool real = SceneryMeshBuilder.BakeSurfaces;

            Color woodSun = variant == 0 ? new Color(0.58f, 0.48f, 0.37f) : new Color(0.52f, 0.44f, 0.35f);
            Color woodDark = Palette.Darker(woodSun, 0.45f);
            Color ironRust = new Color(0.36f, 0.21f, 0.15f);

            const float radius = 0.62f;
            Vector3 center = new Vector3(0f, radius - 0.06f, 0f);

            // 10-segment chunky wooden rim + rusted iron outer edge.
            const int rimSegs = 10;
            for (int i = 0; i < rimSegs; i++)
            {
                float a0 = (i / (float)rimSegs) * (Mathf.PI * 2f);
                float a1 = ((i + 1) / (float)rimSegs) * (Mathf.PI * 2f);
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, 0f);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, 0f);
                Vector3 midDir = ((p0 + p1) * 0.5f - center).normalized;

                Color segCol = SceneryNoise.JitterColor(woodSun, 0.03f, rng);
                if (real) SetSurf(b, RealLook.Planks, tint: 0.36f, shade: 0.06f);
                AddBeamBetween(b, p0, p1, halfW: 0.044f, halfH: 0.052f, woodDark, segCol, midDir);

                // Thin rusted iron tyre band hugging the outer edge.
                Vector3 ir0 = p0 + (p0 - center).normalized * 0.050f;
                Vector3 ir1 = p1 + (p1 - center).normalized * 0.050f;
                if (real) SetSurf(b, RealLook.RustMetal, tint: 0.50f, shade: 0.08f);
                AddBeamBetween(b, ir0, ir1, halfW: 0.046f, halfH: 0.015f, ironRust, ironRust, midDir);
            }

            // Chunky central hub along Z.
            if (real) SetSurf(b, RealLook.Planks, tint: 0.36f, shade: 0.10f);
            AddBeamBetween(b, center - Vector3.forward * 0.13f, center + Vector3.forward * 0.13f,
                halfW: 0.105f, halfH: 0.105f, woodDark, woodSun, Vector3.up);

            // 8 wooden spokes (variant 1 omits 1 spoke for weathered desert charm).
            const int spokes = 8;
            for (int i = 0; i < spokes; i++)
            {
                if (variant == 1 && i == 2) continue;
                float a = (i / (float)spokes) * (Mathf.PI * 2f) + 0.15f;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 s0 = center + dir * 0.08f;
                Vector3 s1 = center + dir * (radius - 0.02f);
                AddBeamBetween(b, s0, s1, halfW: 0.024f, halfH: 0.024f, woodDark, woodSun, Vector3.forward);
            }

            if (real) SetSurf(b, 0);
            return b.ToMesh("CartWheel_" + variant);
        }

        static Mesh BuildSignPost(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 14400 + variant * 241;
            bool real = SceneryMeshBuilder.BakeSurfaces;

            Color postLight = new Color(0.54f, 0.44f, 0.34f);
            Color postDark = Palette.Darker(postLight, 0.45f);
            Color plankFace = new Color(0.76f, 0.66f, 0.49f); // bleached pale ranch signboard
            Color plankEdge = new Color(0.46f, 0.36f, 0.26f);

            float postH = variant == 0 ? 2.25f : 2.05f;
            float tiltX = variant == 0 ? 0.08f : -0.09f;
            float tiltZ = variant == 0 ? -0.05f : 0.06f;

            // Crooked timber post sunk below ground.
            if (real) SetSurf(b, RealLook.Bark, tint: 0.45f, shade: 0.08f);
            AddRoughTimber(b, new Vector3(0f, -0.35f, 0f), new Vector3(tiltX, postH, tiltZ),
                0.095f, 0.080f, 5, postLight, postDark, seed);

            // Primary wooden arrow signboard nailed near top.
            if (real) SetSurf(b, RealLook.Planks, tint: 0.38f, shade: 0.04f);
            AddSignArrowBoard(b,
                origin: new Vector3(tiltX * 0.85f, postH - 0.34f, tiltZ * 0.85f + 0.085f),
                dir: new Vector3(variant == 0 ? 1f : -1f, 0.05f, 0.12f).normalized,
                length: 1.05f, halfH: 0.14f, halfT: 0.026f,
                plankFace, plankEdge);

            // Second smaller angled arrow board on variant 0.
            if (variant == 0)
            {
                AddSignArrowBoard(b,
                    origin: new Vector3(tiltX * 0.72f, postH - 0.72f, tiltZ * 0.72f - 0.085f),
                    dir: new Vector3(-0.92f, -0.04f, -0.38f).normalized,
                    length: 0.86f, halfH: 0.125f, halfT: 0.024f,
                    Color.Lerp(plankFace, postLight, 0.25f), plankEdge);
            }

            if (real) SetSurf(b, 0);
            return b.ToMesh("SignPost_" + variant);
        }

        static void AddSignArrowBoard(SceneryMeshBuilder b, Vector3 origin, Vector3 dir,
                                      float length, float halfH, float halfT,
                                      Color faceCol, Color darkCol)
        {
            Vector3 f = dir.normalized;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
            Vector3 u = Vector3.Cross(f, r).normalized;

            Vector3 tail = origin - f * (length * 0.26f);
            Vector3 shoulder = origin + f * (length * 0.56f);
            Vector3 tip = origin + f * (length * 0.76f);

            // Main plank body.
            AddBeamBetween(b, tail, shoulder, halfT, halfH, darkCol, faceCol, u);

            // Pointed arrow tip wedge (+r front, -r back, +u top slope, -u bottom slope).
            Vector3 sTL = shoulder - r * halfT + u * halfH;
            Vector3 sTR = shoulder + r * halfT + u * halfH;
            Vector3 sBL = shoulder - r * halfT - u * halfH;
            Vector3 sBR = shoulder + r * halfT - u * halfH;
            Vector3 tL = tip - r * halfT;
            Vector3 tR = tip + r * halfT;

            b.AddFlatTriangle(sBR, sTR, tR, darkCol, faceCol, faceCol); // +r face
            b.AddFlatTriangle(sTL, sBL, tL, faceCol, darkCol, faceCol); // -r face
            b.AddFlatQuad(sTL, tL, tR, sTR, faceCol, faceCol, faceCol, faceCol); // top edge
            b.AddFlatQuad(sBR, tR, tL, sBL, darkCol, darkCol, darkCol, darkCol); // bottom edge
        }

        /// <summary>
        /// Verified outward-wound 6-face rectangular beam from <paramref name="a"/> to <paramref name="cEnd"/>.
        /// </summary>
        static void AddBeamBetween(SceneryMeshBuilder b, Vector3 a, Vector3 cEnd,
                                   float halfW, float halfH, Color colDark, Color colLight, Vector3 upHint)
        {
            Vector3 fwd = cEnd - a;
            if (fwd.sqrMagnitude < 1e-8f) return;
            fwd.Normalize();

            Vector3 uh = Mathf.Abs(Vector3.Dot(fwd, upHint)) > 0.94f
                ? (Mathf.Abs(fwd.y) < 0.9f ? Vector3.up : Vector3.right)
                : upHint;
            Vector3 r = Vector3.Cross(uh, fwd).normalized;
            Vector3 u = Vector3.Cross(fwd, r).normalized;

            Vector3 a00 = a - r * halfW - u * halfH;
            Vector3 a10 = a + r * halfW - u * halfH;
            Vector3 a11 = a + r * halfW + u * halfH;
            Vector3 a01 = a - r * halfW + u * halfH;

            Vector3 b00 = cEnd - r * halfW - u * halfH;
            Vector3 b10 = cEnd + r * halfW - u * halfH;
            Vector3 b11 = cEnd + r * halfW + u * halfH;
            Vector3 b01 = cEnd - r * halfW + u * halfH;

            // Top (+u) and Bottom (-u)
            b.AddFlatQuad(a01, b01, b11, a11, colLight, colLight, colLight, colLight);
            b.AddFlatQuad(a10, b10, b00, a00, colDark, colDark, colDark, colDark);
            // Right (+r) and Left (-r)
            b.AddFlatQuad(a10, a11, b11, b10, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b00, b01, a01, a00, colDark, colLight, colLight, colDark);
            // End (+fwd) and Start (-fwd)
            b.AddFlatQuad(b10, b11, b01, b00, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(a00, a01, a11, a10, colDark, colLight, colLight, colDark);
        }

        // =====================================================================================
        //  SHARED PARALLEL-TRANSPORT FRAME HELPER
        // =====================================================================================

        static void ComputeFrames(Vector3[] points, Vector3 fallbackRef,
                                  out Vector3[] tangents, out Vector3[] normals, out Vector3[] binormals)
        {
            int n = points.Length;
            tangents = new Vector3[n];
            normals = new Vector3[n];
            binormals = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                Vector3 d;
                if (i == 0) d = points[1] - points[0];
                else if (i == n - 1) d = points[n - 1] - points[n - 2];
                else d = points[i + 1] - points[i - 1];
                tangents[i] = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.up;
            }

            Vector3 refAxis = Mathf.Abs(Vector3.Dot(tangents[0], fallbackRef)) > 0.92f
                ? (fallbackRef == Vector3.right ? Vector3.forward : Vector3.right)
                : fallbackRef;
            normals[0] = Vector3.Cross(refAxis, tangents[0]).normalized;
            binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

            for (int i = 1; i < n; i++)
            {
                Quaternion rot = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);
                Vector3 nrm = rot * normals[i - 1];
                nrm -= tangents[i] * Vector3.Dot(nrm, tangents[i]);
                normals[i] = nrm.sqrMagnitude > 1e-8f ? nrm.normalized : normals[i - 1];
                binormals[i] = Vector3.Cross(tangents[i], normals[i]).normalized;
            }
        }
    }
}
