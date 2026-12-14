using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public enum BroadleafSpecies
    {
        Oak = 0,
        Poplar = 1,
        Plane = 2,
        Blossom = 3
    }

    /// <summary>
    /// Cached procedural vertex-coloured vegetation and ground-cover meshes for the green worlds
    /// (SunnyMeadow, Forest, Farm, Swamp). All pieces use baked base/underside AO, sunlit tops,
    /// chunky organic silhouettes and zero external textures so they share the single SceneryLit material.
    /// Never touches <see cref="UnityEngine.Random"/>.
    /// </summary>
    public static class FoliageMeshes
    {
        public const float HedgeBayLength = 4.5f;
        public const float MeadowHedgeBayLength = 9.0f;

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static void ClearCache()
        {
            Cache.Clear();
        }

        static Mesh GetOrCreate(string key, Func<Mesh> builder)
        {
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "Foliage_" + key;
                Cache[key] = mesh;
            }
            return mesh;
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        // =====================================================================================
        //  PUBLIC ACCESSORS
        // =====================================================================================

        public static Mesh BroadleafTree(BroadleafSpecies species, int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Broadleaf_" + species + "_" + v, () => BuildBroadleafTree(species, v));
        }

        public static Mesh ConiferTree(bool tall, int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate((tall ? "ConiferTall_" : "ConiferShort_") + v, () => BuildConiferTree(tall, v));
        }

        public static Mesh ForestTallConifer(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("ForestTallConifer_" + v, () => BuildForestTallConifer(v));
        }

        public static Mesh ForestYoungConifer(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("ForestYoungConifer_" + v, () => BuildForestYoungConifer(v));
        }

        public static Mesh ForestCanopyConifer(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("ForestCanopyConifer_" + v, () => BuildForestCanopyConifer(v));
        }

        public static Mesh ForestCanopyBroadleaf(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("ForestCanopyBroadleaf_" + v, () => BuildForestCanopyBroadleaf(v));
        }

        public static Mesh ForestFarTree(bool conifer, int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate((conifer ? "ForestFarConifer_" : "ForestFarBroadleaf_") + v,
                () => BuildForestFarTree(conifer, v));
        }

        public static Mesh MeadowFarBroadleaf(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("MeadowFarBroadleaf_" + v, () => BuildMeadowFarBroadleaf(v));
        }

        public static Mesh GreenBush(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("GreenBush_" + v, () => BuildGreenBush(v, flowering: false));
        }

        public static Mesh FloweringBush(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("FloweringBush_" + v, () => BuildGreenBush(v, flowering: true));
        }

        public static Mesh TrimmedHedgeSegment(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("TrimmedHedge_" + v, () => BuildTrimmedHedgeSegment(v));
        }

        public static Mesh TrimmedHedgeEndCap()
        {
            return GetOrCreate("TrimmedHedgeEndCap", BuildTrimmedHedgeEndCap);
        }

        public static Mesh MeadowHedgerowBay(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("MeadowHedgerow_" + v, () => BuildMeadowHedgerowBay(v));
        }

        /// <summary>paletteId: 0 = Meadow/Farm lush green, 1 = Forest dark moss, 2 = Swamp olive sedge.</summary>
        public static Mesh GreenGrassTuft(int variant, int paletteId)
        {
            int v = Mod(variant, 3);
            int p = Mod(paletteId, 3);
            return GetOrCreate("GreenGrass_" + p + "_" + v, () => BuildGreenGrassTuft(v, p));
        }

        /// <summary>variant: 0 = yellow buttercups, 1 = white daisies, 2 = purple clover, 3 = mixed.</summary>
        public static Mesh WildflowerClump(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("Wildflower_" + v, () => BuildWildflowerClump(v));
        }

        public static Mesh Fern(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Fern_" + v, () => BuildFern(v));
        }

        public static Mesh MushroomCluster(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Mushroom_" + v, () => BuildMushroomCluster(v));
        }

        public static Mesh ReedsAndCattails(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("Reeds_" + v, () => BuildReedsAndCattails(v));
        }

        // =====================================================================================
        //  1. BROADLEAF TREES — tapered trunk, 1-3 branches, 4-8 noise-displaced canopy lobes
        //     4 species looks: Round Oak, Tall Poplar, Spreading Plane, Pink/White Blossom
        // =====================================================================================

        static Mesh BuildBroadleafTree(BroadleafSpecies species, int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 51000 + (int)species * 1301 + variant * 317;
            var rng = new System.Random(seed);

            Color barkDark, barkLight, leafDark, leafMid, leafSun;
            float trunkH, trunkBaseR, trunkTopR;
            int branchCount;

            switch (species)
            {
                case BroadleafSpecies.Poplar:
                    barkDark  = new Color(0.26f, 0.23f, 0.18f);
                    barkLight = new Color(0.49f, 0.44f, 0.36f); // pale grey-tan poplar bark
                    leafDark  = new Color(0.11f, 0.25f, 0.10f);
                    leafMid   = variant == 1 ? new Color(0.22f, 0.43f, 0.17f) : new Color(0.26f, 0.47f, 0.18f);
                    leafSun   = new Color(0.42f, 0.59f, 0.23f);
                    trunkH = 3.8f + variant * 0.45f;
                    trunkBaseR = 0.34f;
                    trunkTopR = 0.14f;
                    branchCount = 2;
                    break;

                case BroadleafSpecies.Plane:
                    barkDark  = new Color(0.30f, 0.27f, 0.21f);
                    barkLight = new Color(0.55f, 0.51f, 0.40f); // mottled olive-grey plane bark
                    leafDark  = new Color(0.10f, 0.24f, 0.09f);
                    leafMid   = variant == 2 ? new Color(0.24f, 0.44f, 0.17f) : new Color(0.20f, 0.41f, 0.15f);
                    leafSun   = new Color(0.38f, 0.56f, 0.21f);
                    trunkH = 3.6f + variant * 0.35f;
                    trunkBaseR = 0.48f;
                    trunkTopR = 0.24f;
                    branchCount = 3;
                    break;

                case BroadleafSpecies.Blossom:
                    barkDark  = new Color(0.20f, 0.13f, 0.10f);
                    barkLight = new Color(0.38f, 0.26f, 0.20f); // dark cherry/orchard bark
                    if (variant == 2)
                    {
                        // Creamy orchard white blossom with soft cool blush shadow underneath.
                        leafDark = new Color(0.64f, 0.62f, 0.67f);
                        leafMid  = new Color(0.93f, 0.90f, 0.86f);
                        leafSun  = new Color(0.99f, 0.98f, 0.94f);
                    }
                    else
                    {
                        // Soft apple/cherry blossom pink with dusty-rose shadow undersides.
                        leafDark = variant == 0 ? new Color(0.58f, 0.31f, 0.44f) : new Color(0.62f, 0.36f, 0.48f);
                        leafMid  = variant == 0 ? new Color(0.89f, 0.58f, 0.70f) : new Color(0.93f, 0.68f, 0.78f);
                        leafSun  = new Color(0.99f, 0.86f, 0.91f);
                    }
                    trunkH = 2.9f + variant * 0.25f;
                    trunkBaseR = 0.38f;
                    trunkTopR = 0.19f;
                    branchCount = 2 + (variant % 2);
                    break;

                default: // Round Oak
                    barkDark  = new Color(0.21f, 0.15f, 0.10f);
                    barkLight = new Color(0.41f, 0.30f, 0.20f); // warm furrowed oak bark
                    leafDark  = new Color(0.09f, 0.22f, 0.08f);
                    leafMid   = variant == 1 ? new Color(0.17f, 0.36f, 0.13f) : (variant == 2 ? new Color(0.23f, 0.43f, 0.16f) : new Color(0.19f, 0.40f, 0.14f));
                    leafSun   = new Color(0.36f, 0.54f, 0.20f);
                    trunkH = 3.2f + variant * 0.35f;
                    trunkBaseR = 0.50f;
                    trunkTopR = 0.25f;
                    branchCount = 2 + (variant == 1 ? 1 : 0);
                    break;
            }

            // ---- A. Tapered curved trunk with flared root collar sunk -0.50 m ----
            float leanX = SceneryNoise.Range(rng, -0.35f, 0.35f);
            float leanZ = SceneryNoise.Range(rng, -0.35f, 0.35f);
            var trunkPts = new Vector3[5];
            var trunkRads = new float[5];
            for (int i = 0; i < 5; i++)
            {
                float u = i / 4f;
                float y = Mathf.Lerp(-0.50f, trunkH, u);
                float bend = Mathf.Sin(u * Mathf.PI * 0.75f);
                trunkPts[i] = new Vector3(leanX * bend, y, leanZ * bend);
                float flare = i == 0 ? 1.55f : (i == 1 ? 1.15f : 1.0f);
                trunkRads[i] = Mathf.Lerp(trunkBaseR, trunkTopR, Mathf.Pow(u, 0.72f)) * flare;
            }
            AddTaperedLimb(b, trunkPts, trunkRads, segs: 5, barkLight, barkDark, seed, shadeTopUnderCanopy: true);

            // ---- B. 1-3 sturdy branches splitting outward into the canopy ----
            Vector3 forkPos = trunkPts[4] - Vector3.up * 0.35f;
            float baseAz = SceneryNoise.Range(rng, 0f, 6.28f);

            for (int br = 0; br < branchCount; br++)
            {
                float az = baseAz + (br / (float)branchCount) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                float spread = species == BroadleafSpecies.Poplar ? SceneryNoise.Range(rng, 0.45f, 0.80f)
                    : (species == BroadleafSpecies.Plane ? SceneryNoise.Range(rng, 1.95f, 2.75f)
                    : SceneryNoise.Range(rng, 1.35f, 2.10f));
                float rise = species == BroadleafSpecies.Poplar ? SceneryNoise.Range(rng, 2.4f, 3.4f)
                    : (species == BroadleafSpecies.Plane ? SceneryNoise.Range(rng, 1.7f, 2.3f)
                    : SceneryNoise.Range(rng, 1.8f, 2.6f));

                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 p0 = forkPos + Vector3.up * SceneryNoise.Range(rng, -0.25f, 0.20f);
                Vector3 p1 = p0 + outDir * (spread * 0.55f) + Vector3.up * (rise * 0.58f);
                Vector3 p2 = p0 + outDir * spread + Vector3.up * rise;

                float r0 = trunkTopR * 0.78f;
                AddTaperedLimb(b, new[] { p0, p1, p2 }, new[] { r0, r0 * 0.62f, r0 * 0.28f },
                    segs: 4, barkLight, barkDark, seed + 100 + br * 37, shadeTopUnderCanopy: true);
            }

            // ---- C. Canopy of 5-7 overlapping noise-displaced organic lobes ----
            Vector3 canopyCenter = forkPos + Vector3.up * (species == BroadleafSpecies.Poplar ? 4.4f : 2.85f);
            float canopyMinY = forkPos.y + 0.5f;
            float canopyMaxY = canopyCenter.y + (species == BroadleafSpecies.Poplar ? 5.6f : 3.4f);

            if (species == BroadleafSpecies.Poplar)
            {
                // 6 vertically stacked tapered flame lobes (tall slender poplar!).
                float[] yOffs = { 0.8f, 2.5f, 4.3f, 6.0f, 7.6f, 8.9f };
                float[] rXZs  = { 1.45f, 2.05f, 1.98f, 1.65f, 1.25f, 0.78f };
                float[] rYs   = { 1.35f, 1.75f, 1.85f, 1.65f, 1.38f, 1.12f };
                for (int l = 0; l < yOffs.Length; l++)
                {
                    float a = l * 2.25f + variant * 1.1f;
                    float lat = (l == 0 || l == 5) ? 0.14f : SceneryNoise.Range(rng, 0.22f, 0.54f);
                    Vector3 cPos = forkPos + new Vector3(Mathf.Cos(a) * lat, yOffs[l], Mathf.Sin(a) * lat);
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.03f, rng);
                    AddOrganicCanopyLobe(b, cPos, new Vector3(rXZs[l], rYs[l], rXZs[l] * SceneryNoise.Range(rng, 0.9f, 1.12f)),
                        segs: 7, rings: 3, noiseAmp: 0.22f, seed: seed + 500 + l * 61,
                        canopyMinY, forkPos.y + 10.2f, leafDark, lMid, leafSun);
                }
            }
            else if (species == BroadleafSpecies.Plane)
            {
                // Broad spreading layered plane-tree canopy (1 grand crown + 5-6 wide horizontal bough lobes).
                Color crownMid = SceneryNoise.JitterColor(leafMid, 0.025f, rng);
                AddOrganicCanopyLobe(b, canopyCenter + Vector3.up * 0.95f, new Vector3(2.85f, 1.75f, 2.75f),
                    segs: 8, rings: 3, noiseAmp: 0.24f, seed: seed + 500,
                    canopyMinY, canopyMaxY, leafDark, crownMid, leafSun);

                int outerLobes = 5 + (variant % 2);
                for (int l = 0; l < outerLobes; l++)
                {
                    float a = (l / (float)outerLobes) * (Mathf.PI * 2f) + variant * 0.55f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                    float dist = SceneryNoise.Range(rng, 2.15f, 3.05f);
                    float yOff = SceneryNoise.Range(rng, -0.45f, 0.65f);
                    Vector3 pos = canopyCenter + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                    Vector3 rad = new Vector3(
                        SceneryNoise.Range(rng, 1.95f, 2.55f),
                        SceneryNoise.Range(rng, 1.15f, 1.55f),
                        SceneryNoise.Range(rng, 1.85f, 2.45f));
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.035f, rng);
                    AddOrganicCanopyLobe(b, pos, rad, segs: 7, rings: 3, noiseAmp: 0.24f, seed: seed + 600 + l * 67,
                        canopyMinY, canopyMaxY, leafDark, lMid, leafSun);
                }
            }
            else if (species == BroadleafSpecies.Blossom)
            {
                // Airy billowing pink/white orchard blossom cloud (1 main dome + 5 overlapping rounded lobes).
                Vector3 cMain = forkPos + Vector3.up * 2.55f;
                float bMaxY = cMain.y + 3.0f;
                AddOrganicCanopyLobe(b, cMain + Vector3.up * 0.72f, new Vector3(2.25f, 1.75f, 2.15f),
                    segs: 8, rings: 3, noiseAmp: 0.24f, seed: seed + 500,
                    canopyMinY, bMaxY, leafDark, leafMid, leafSun);

                const int outerLobes = 5;
                for (int l = 0; l < outerLobes; l++)
                {
                    float a = (l / (float)outerLobes) * (Mathf.PI * 2f) + variant * 0.7f + SceneryNoise.Range(rng, -0.25f, 0.25f);
                    float dist = SceneryNoise.Range(rng, 1.45f, 2.15f);
                    float yOff = SceneryNoise.Range(rng, -0.40f, 0.65f);
                    Vector3 pos = cMain + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                    Vector3 rad = new Vector3(
                        SceneryNoise.Range(rng, 1.45f, 1.95f),
                        SceneryNoise.Range(rng, 1.15f, 1.55f),
                        SceneryNoise.Range(rng, 1.40f, 1.90f));
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.025f, rng);
                    AddOrganicCanopyLobe(b, pos, rad, segs: 7, rings: 3, noiseAmp: 0.25f, seed: seed + 600 + l * 59,
                        canopyMinY, bMaxY, leafDark, lMid, leafSun);
                }
            }
            else
            {
                // Round Oak: full chunky rounded crown (1 grand top dome + 5-6 overlapping lower/side lobes).
                AddOrganicCanopyLobe(b, canopyCenter + Vector3.up * 1.15f, new Vector3(2.45f, 2.05f, 2.35f),
                    segs: 8, rings: 3, noiseAmp: 0.24f, seed: seed + 500,
                    canopyMinY, canopyMaxY + 0.5f, leafDark, leafMid, leafSun);

                int outerLobes = 5 + (variant % 2);
                for (int l = 0; l < outerLobes; l++)
                {
                    float a = (l / (float)outerLobes) * (Mathf.PI * 2f) + variant * 0.6f + SceneryNoise.Range(rng, -0.24f, 0.24f);
                    float dist = SceneryNoise.Range(rng, 1.65f, 2.45f);
                    float yOff = SceneryNoise.Range(rng, -0.55f, 0.70f);
                    Vector3 pos = canopyCenter + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                    Vector3 rad = new Vector3(
                        SceneryNoise.Range(rng, 1.65f, 2.25f),
                        SceneryNoise.Range(rng, 1.35f, 1.85f),
                        SceneryNoise.Range(rng, 1.60f, 2.20f));
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.035f, rng);
                    AddOrganicCanopyLobe(b, pos, rad, segs: 7, rings: 3, noiseAmp: 0.25f, seed: seed + 600 + l * 71,
                        canopyMinY, canopyMaxY + 0.5f, leafDark, lMid, leafSun);
                }
            }

            return b.ToMesh("Broadleaf_" + species + "_" + variant);
        }

        // =====================================================================================
        //  2. CONIFER TREES — straight trunk + stacked noisy drooping tiers (tall & short)
        // =====================================================================================

        static Mesh BuildConiferTree(bool tall, int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = (tall ? 54000 : 55000) + variant * 409;
            var rng = new System.Random(seed);

            float totalH = tall
                ? (variant == 0 ? 13.5f : (variant == 1 ? 15.2f : 11.8f))
                : (variant == 0 ? 6.8f : (variant == 1 ? 8.0f : 5.8f));
            float baseCanopyY = tall ? totalH * 0.17f : totalH * 0.15f;
            float maxRadius = tall
                ? (variant == 1 ? 3.25f : 2.95f)
                : (variant == 1 ? 2.45f : 2.15f);
            int tierCount = tall ? (variant == 1 ? 6 : 5) : (variant == 2 ? 3 : 4);

            Color barkDark  = new Color(0.18f, 0.11f, 0.08f);
            Color barkLight = new Color(0.35f, 0.22f, 0.15f); // warm redwood/pine trunk

            // Deep evergreen spruce/pine palette (varied slightly from blue-spruce to warm fir).
            Color deepPine = variant == 1
                ? new Color(0.06f, 0.17f, 0.13f) // blue-spruce deep shadow
                : new Color(0.07f, 0.19f, 0.10f); // dark forest pine shadow
            Color midPine = variant == 1
                ? new Color(0.11f, 0.28f, 0.19f)
                : (variant == 2 ? new Color(0.15f, 0.33f, 0.15f) : new Color(0.12f, 0.30f, 0.14f));
            Color tipPine = variant == 1
                ? new Color(0.22f, 0.44f, 0.27f) // lighter sunlit spruce tips
                : new Color(0.27f, 0.48f, 0.21f); // fresh lighter pine tips

            // Straight slightly-tapered trunk sunk -0.50 m.
            float trunkTopY = totalH * 0.85f;
            float trunkR = tall ? 0.38f : 0.26f;
            var trunkPts = new[]
            {
                new Vector3(0f, -0.50f, 0f),
                new Vector3(0f, baseCanopyY * 0.5f, 0f),
                new Vector3(0f, trunkTopY, 0f)
            };
            var trunkRads = new[] { trunkR * 1.45f, trunkR * 0.92f, trunkR * 0.22f };
            AddTaperedLimb(b, trunkPts, trunkRads, segs: 5, barkLight, barkDark, seed, shadeTopUnderCanopy: true);

            // Stacked noisy drooping bough tiers (each tier overlaps the one below with deep AO).
            const int spokes = 10; // 5 main drooping boughs alternating with 5 notched recesses
            float canopySpan = totalH - baseCanopyY;

            for (int t = 0; t < tierCount; t++)
            {
                float uBot = t / (float)tierCount;
                float uTop = (t + 1.34f) / tierCount;
                if (t == tierCount - 1) uTop = 1.0f;

                float yBot = baseCanopyY + uBot * canopySpan * 0.86f;
                float yTop = baseCanopyY + Mathf.Min(1.0f, uTop) * canopySpan;
                float tierR = maxRadius * Mathf.Pow(1f - uBot * 0.82f, 0.88f);
                float topR = (t == tierCount - 1) ? 0.04f : tierR * 0.28f;
                float rotOff = t * 0.62f + variant * 0.9f;

                // Subtle height tint: top tiers catch slightly warmer sunlight.
                Color tierMid = Color.Lerp(midPine, tipPine, uBot * 0.24f);
                Color tierTip = Color.Lerp(tipPine, new Color(0.34f, 0.54f, 0.25f), uBot * 0.30f);
                Color underCol = Palette.Darker(deepPine, 0.18f);

                var botRing = new Vector3[spokes];
                var topRing = new Vector3[spokes];
                var botCols = new Color[spokes];
                var topCols = new Color[spokes];

                for (int j = 0; j < spokes; j++)
                {
                    float a = rotOff + (j / (float)spokes) * (Mathf.PI * 2f);
                    bool boughOut = (j & 1) == 0;
                    float nR = SceneryNoise.Hash(t * 23 + j, seed, 7);
                    float nY = SceneryNoise.Hash(t * 29 + j, seed, 19);

                    // Alternating long drooping bough tips and tucked notches create crisp organic conifer silhouettes!
                    float rMul = boughOut ? (0.94f + nR * 0.26f) : (0.64f + nR * 0.16f);
                    float droop = boughOut ? -(0.32f + nY * 0.36f) * (1f - uBot * 0.55f) : (0.10f + nY * 0.14f);

                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    botRing[j] = new Vector3(ca * tierR * rMul, yBot + droop, sa * tierR * rMul);
                    topRing[j] = new Vector3(ca * topR, yTop, sa * topR);

                    // Outer bough tips get lighter sunlit green; inner notches and under-tier crowns stay dark AO!
                    botCols[j] = boughOut ? tierTip : Color.Lerp(deepPine, tierMid, 0.55f);
                    topCols[j] = (t == tierCount - 1)
                        ? tierTip
                        : Color.Lerp(deepPine, tierMid, 0.45f); // shaded where upper tier overhangs it
                }

                Vector3 underCenter = new Vector3(0f, yBot + 0.30f, 0f);
                Vector3 apex = new Vector3(0f, yTop + 0.24f, 0f);

                for (int j = 0; j < spokes; j++)
                {
                    int jNext = (j + 1) % spokes;

                    // Outer sloped foliage skirt: verified outward (+radial, +Y) winding!
                    if (t == tierCount - 1)
                    {
                        b.AddFlatTriangle(botRing[j], apex, botRing[jNext],
                            botCols[j], tierTip, botCols[jNext], normalUpBias: 0.32f);
                    }
                    else
                    {
                        b.AddFlatQuad(botRing[j], topRing[j], topRing[jNext], botRing[jNext],
                            botCols[j], topCols[j], topCols[jNext], botCols[jNext], normalUpBias: 0.32f);
                    }

                    // Shaded underside closure skirt (verified downward -Y winding).
                    b.AddFlatTriangle(underCenter, botRing[j], botRing[jNext],
                        underCol, deepPine, deepPine);
                }
            }

            return b.ToMesh((tall ? "ConiferTall_" : "ConiferShort_") + variant);
        }

        // =====================================================================================
        //  2B. LAYERED FOREST & LOW-POLY LOD TREES (12-26 m tall conifers, saplings, canopy & far LOD)
        // =====================================================================================

        static Mesh BuildForestTallConifer(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 55600 + variant * 433;

            // Native heights 16-23.5 m (scaled 0.82-1.15 -> 13-26 m) with tall exposed lower trunks
            // so chase views read understory -> young trees -> tall trunks -> towering canopy.
            float totalH = variant == 0 ? 16.5f : (variant == 1 ? 20.5f : (variant == 2 ? 18.2f : 23.2f));
            float baseCanopyY = totalH * (variant == 3 ? 0.28f : 0.24f);
            float maxRadius = variant == 3 ? 4.35f : (variant == 1 ? 4.05f : 3.65f);
            int tierCount = variant == 3 ? 6 : 5;

            Color barkDark  = new Color(0.16f, 0.10f, 0.07f);
            Color barkLight = variant == 2 ? new Color(0.32f, 0.22f, 0.15f) : new Color(0.37f, 0.23f, 0.14f);

            Color deepPine, midPine, tipPine;
            if (variant == 1)
            {
                deepPine = new Color(0.05f, 0.15f, 0.12f); // deep blue-spruce
                midPine  = new Color(0.10f, 0.25f, 0.18f);
                tipPine  = new Color(0.20f, 0.40f, 0.26f);
            }
            else if (variant == 2)
            {
                deepPine = new Color(0.06f, 0.16f, 0.08f); // dark Douglas fir
                midPine  = new Color(0.13f, 0.29f, 0.13f);
                tipPine  = new Color(0.26f, 0.45f, 0.19f);
            }
            else
            {
                deepPine = new Color(0.05f, 0.16f, 0.09f); // towering dark woodland pine
                midPine  = new Color(0.11f, 0.27f, 0.13f);
                tipPine  = new Color(0.23f, 0.43f, 0.19f);
            }

            float trunkR = totalH * 0.025f;
            float leanX = (SceneryNoise.Hash(variant, 3, seed) - 0.5f) * 0.45f;
            float leanZ = (SceneryNoise.Hash(variant, 7, seed) - 0.5f) * 0.45f;
            var trunkPts = new[]
            {
                new Vector3(0f, -0.70f, 0f),
                new Vector3(leanX * 0.25f, baseCanopyY * 0.55f, leanZ * 0.25f),
                new Vector3(leanX * 0.65f, baseCanopyY + 1.2f, leanZ * 0.65f),
                new Vector3(leanX, totalH * 0.86f, leanZ)
            };
            var trunkRads = new[] { trunkR * 1.55f, trunkR * 1.02f, trunkR * 0.78f, trunkR * 0.18f };
            AddTaperedLimb(b, trunkPts, trunkRads, segs: 5, barkLight, barkDark, seed, shadeTopUnderCanopy: true);

            const int spokes = 8;
            float canopySpan = totalH - baseCanopyY;
            for (int t = 0; t < tierCount; t++)
            {
                float uBot = t / (float)tierCount;
                float uTop = (t + 1.36f) / tierCount;
                if (t == tierCount - 1) uTop = 1.0f;

                float yBot = baseCanopyY + uBot * canopySpan * 0.86f;
                float yTop = baseCanopyY + Mathf.Min(1.0f, uTop) * canopySpan;
                float tierR = maxRadius * Mathf.Pow(1f - uBot * 0.80f, 0.85f);
                float topR = (t == tierCount - 1) ? 0.05f : tierR * 0.28f;
                float rotOff = t * 0.78f + variant * 0.9f;
                float cx = leanX * Mathf.Lerp(0.55f, 1.0f, uBot);
                float cz = leanZ * Mathf.Lerp(0.55f, 1.0f, uBot);

                Color tierMid = Color.Lerp(midPine, tipPine, uBot * 0.25f);
                Color tierTip = Color.Lerp(tipPine, new Color(0.32f, 0.50f, 0.23f), uBot * 0.30f);
                Color underCol = Palette.Darker(deepPine, 0.22f);

                var botRing = new Vector3[spokes];
                var topRing = new Vector3[spokes];
                var botCols = new Color[spokes];
                var topCols = new Color[spokes];

                for (int j = 0; j < spokes; j++)
                {
                    float a = rotOff + (j / (float)spokes) * (Mathf.PI * 2f);
                    bool boughOut = (j & 1) == 0;
                    float nR = SceneryNoise.Hash(t * 23 + j, seed, 7);
                    float nY = SceneryNoise.Hash(t * 29 + j, seed, 19);

                    float rMul = boughOut ? (0.96f + nR * 0.26f) : (0.64f + nR * 0.16f);
                    float droop = boughOut ? -(0.45f + nY * 0.45f) * (1f - uBot * 0.50f) : (0.12f + nY * 0.16f);

                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    botRing[j] = new Vector3(cx + ca * tierR * rMul, yBot + droop, cz + sa * tierR * rMul);
                    topRing[j] = new Vector3(cx + ca * topR, yTop, cz + sa * topR);

                    botCols[j] = boughOut ? tierTip : Color.Lerp(deepPine, tierMid, 0.50f);
                    topCols[j] = (t == tierCount - 1) ? tierTip : Color.Lerp(deepPine, tierMid, 0.42f);
                }

                Vector3 underCenter = new Vector3(cx, yBot + 0.35f, cz);
                Vector3 apex = new Vector3(cx, yTop + 0.30f, cz);
                bool closeUnder = t <= 2; // lower tiers are visible from chase view; upper ones are fully occluded

                for (int j = 0; j < spokes; j++)
                {
                    int jNext = (j + 1) % spokes;
                    if (t == tierCount - 1)
                    {
                        b.AddFlatTriangle(botRing[j], apex, botRing[jNext],
                            botCols[j], tierTip, botCols[jNext], normalUpBias: 0.32f);
                    }
                    else
                    {
                        b.AddFlatQuad(botRing[j], topRing[j], topRing[jNext], botRing[jNext],
                            botCols[j], topCols[j], topCols[jNext], botCols[jNext], normalUpBias: 0.32f);
                    }
                    if (closeUnder)
                    {
                        b.AddFlatTriangle(underCenter, botRing[j], botRing[jNext], underCol, deepPine, deepPine);
                    }
                }
            }

            return b.ToMesh("ForestTallConifer_" + variant);
        }

        static Mesh BuildForestYoungConifer(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 55800 + variant * 311;

            float totalH = variant == 0 ? 4.8f : (variant == 1 ? 6.4f : 7.8f);
            float baseCanopyY = 0.65f + variant * 0.18f;
            float maxRadius = 1.65f + variant * 0.28f;
            int tierCount = variant == 0 ? 3 : 4;

            Color barkDark = new Color(0.18f, 0.12f, 0.08f);
            Color barkLight = new Color(0.35f, 0.24f, 0.16f);
            Color deepPine = new Color(0.08f, 0.20f, 0.10f);
            Color midPine  = variant == 1 ? new Color(0.15f, 0.34f, 0.17f) : new Color(0.17f, 0.37f, 0.15f);
            Color tipPine  = new Color(0.30f, 0.51f, 0.22f);

            AddCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0f, totalH * 0.72f, 0f),
                0.18f, 0.06f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);

            const int spokes = 8;
            float canopySpan = totalH - baseCanopyY;
            for (int t = 0; t < tierCount; t++)
            {
                float uBot = t / (float)tierCount;
                float uTop = (t + 1.35f) / tierCount;
                if (t == tierCount - 1) uTop = 1.0f;

                float yBot = baseCanopyY + uBot * canopySpan * 0.85f;
                float yTop = baseCanopyY + Mathf.Min(1.0f, uTop) * canopySpan;
                float tierR = maxRadius * Mathf.Pow(1f - uBot * 0.82f, 0.85f);
                float topR = (t == tierCount - 1) ? 0.03f : tierR * 0.26f;
                float rotOff = t * 0.72f + variant;

                var botRing = new Vector3[spokes];
                var topRing = new Vector3[spokes];
                var botCols = new Color[spokes];
                var topCols = new Color[spokes];

                for (int j = 0; j < spokes; j++)
                {
                    float a = rotOff + (j / (float)spokes) * (Mathf.PI * 2f);
                    bool outSpoke = (j & 1) == 0;
                    float nR = SceneryNoise.Hash(t * 17 + j, seed, 5);
                    float rMul = outSpoke ? (0.94f + nR * 0.22f) : (0.66f + nR * 0.14f);
                    float droop = outSpoke ? -0.22f * (1f - uBot * 0.5f) : 0.06f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    botRing[j] = new Vector3(ca * tierR * rMul, yBot + droop, sa * tierR * rMul);
                    topRing[j] = new Vector3(ca * topR, yTop, sa * topR);
                    botCols[j] = outSpoke ? tipPine : midPine;
                    topCols[j] = (t == tierCount - 1) ? tipPine : deepPine;
                }

                Vector3 underCenter = new Vector3(0f, yBot + 0.15f, 0f);
                Vector3 apex = new Vector3(0f, yTop + 0.16f, 0f);
                for (int j = 0; j < spokes; j++)
                {
                    int jNext = (j + 1) % spokes;
                    if (t == tierCount - 1)
                        b.AddFlatTriangle(botRing[j], apex, botRing[jNext], botCols[j], tipPine, botCols[jNext], normalUpBias: 0.35f);
                    else
                        b.AddFlatQuad(botRing[j], topRing[j], topRing[jNext], botRing[jNext], botCols[j], topCols[j], topCols[jNext], botCols[jNext], normalUpBias: 0.35f);

                    if (t == 0)
                        b.AddFlatTriangle(underCenter, botRing[j], botRing[jNext], deepPine, deepPine, deepPine);
                }
            }

            return b.ToMesh("ForestYoungConifer_" + variant);
        }

        static Mesh BuildForestCanopyConifer(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 55950 + variant * 379;

            // Medium-LOD broad woodland conifer (~56 tris) for dense continuous 35-120 m forest canopy.
            float totalH = variant == 0 ? 16.5f : (variant == 1 ? 20.5f : 14.5f);
            float baseCanopyY = totalH * 0.24f;
            float maxRadius = variant == 1 ? 4.80f : 4.40f;
            const int tierCount = 4;
            const int spokes = 6;

            Color barkDark  = new Color(0.16f, 0.10f, 0.07f);
            Color barkLight = new Color(0.32f, 0.21f, 0.13f);
            Color deepPine  = variant == 1 ? new Color(0.05f, 0.15f, 0.12f) : new Color(0.05f, 0.16f, 0.08f);
            Color midPine   = variant == 1 ? new Color(0.10f, 0.26f, 0.18f) : new Color(0.12f, 0.29f, 0.13f);
            Color tipPine   = variant == 1 ? new Color(0.21f, 0.41f, 0.26f) : new Color(0.25f, 0.45f, 0.19f);

            AddCylinder(b, new Vector3(0f, -0.80f, 0f), new Vector3(0f, totalH * 0.70f, 0f),
                0.48f, 0.16f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);

            float canopySpan = totalH - baseCanopyY;
            for (int t = 0; t < tierCount; t++)
            {
                float uBot = t / (float)tierCount;
                float uTop = (t + 1.38f) / tierCount;
                if (t == tierCount - 1) uTop = 1.0f;

                float yBot = baseCanopyY + uBot * canopySpan * 0.85f;
                float yTop = baseCanopyY + Mathf.Min(1.0f, uTop) * canopySpan;
                float tierR = maxRadius * Mathf.Pow(1f - uBot * 0.78f, 0.85f);
                float topR = (t == tierCount - 1) ? 0.05f : tierR * 0.30f;
                float rotOff = t * 0.75f + variant * 1.1f;

                Color tierTip = Color.Lerp(tipPine, new Color(0.31f, 0.49f, 0.23f), uBot * 0.30f);

                var botRing = new Vector3[spokes];
                var topRing = new Vector3[spokes];
                var botCols = new Color[spokes];
                var topCols = new Color[spokes];

                for (int j = 0; j < spokes; j++)
                {
                    float a = rotOff + (j / (float)spokes) * (Mathf.PI * 2f);
                    bool boughOut = (j & 1) == 0;
                    float nR = SceneryNoise.Hash(t * 19 + j, seed, 11);
                    float rMul = boughOut ? (0.96f + nR * 0.24f) : (0.68f + nR * 0.14f);
                    float droop = boughOut ? -0.45f * (1f - uBot * 0.45f) : 0.10f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    botRing[j] = new Vector3(ca * tierR * rMul, yBot + droop, sa * tierR * rMul);
                    topRing[j] = new Vector3(ca * topR, yTop, sa * topR);
                    botCols[j] = boughOut ? tierTip : Color.Lerp(deepPine, midPine, 0.55f);
                    topCols[j] = (t == tierCount - 1) ? tierTip : Color.Lerp(deepPine, midPine, 0.40f);
                }

                Vector3 underCenter = new Vector3(0f, yBot + 0.35f, 0f);
                Vector3 apex = new Vector3(0f, yTop + 0.30f, 0f);
                for (int j = 0; j < spokes; j++)
                {
                    int jNext = (j + 1) % spokes;
                    if (t == tierCount - 1)
                        b.AddFlatTriangle(botRing[j], apex, botRing[jNext], botCols[j], tierTip, botCols[jNext], normalUpBias: 0.35f);
                    else
                        b.AddFlatQuad(botRing[j], topRing[j], topRing[jNext], botRing[jNext], botCols[j], topCols[j], topCols[jNext], botCols[jNext], normalUpBias: 0.35f);

                    if (t == 0)
                        b.AddFlatTriangle(underCenter, botRing[j], botRing[jNext], deepPine, deepPine, deepPine);
                }
            }

            return b.ToMesh("ForestCanopyConifer_" + variant);
        }

        static Mesh BuildForestCanopyBroadleaf(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 56100 + variant * 421;
            var rng = new System.Random(seed);

            // Medium-LOD tall woodland Oak & Plane (~104 tris) with wide lush interlocking crowns
            // for mixed-woodland canopy coverage.
            Color barkDark  = new Color(0.20f, 0.14f, 0.10f);
            Color barkLight = variant >= 2 ? new Color(0.46f, 0.42f, 0.33f) : new Color(0.38f, 0.28f, 0.18f);

            Color leafDark, leafMid, leafSun;
            if (variant == 3)
            {
                // Warm olive-gold sunlit woodland maple/beech accent to break evergreen monotony from the air.
                leafDark = new Color(0.14f, 0.24f, 0.08f);
                leafMid  = new Color(0.29f, 0.44f, 0.15f);
                leafSun  = new Color(0.47f, 0.57f, 0.21f);
            }
            else if (variant == 2)
            {
                // Broad spreading plane green.
                leafDark = new Color(0.09f, 0.21f, 0.08f);
                leafMid  = new Color(0.20f, 0.38f, 0.14f);
                leafSun  = new Color(0.36f, 0.52f, 0.20f);
            }
            else
            {
                // Deep woodland oak greens.
                leafDark = new Color(0.08f, 0.19f, 0.07f);
                leafMid  = variant == 1 ? new Color(0.16f, 0.33f, 0.12f) : new Color(0.19f, 0.37f, 0.13f);
                leafSun  = new Color(0.34f, 0.49f, 0.19f);
            }

            float trunkH = 5.4f + variant * 0.55f;
            AddCylinder(b, new Vector3(0f, -0.80f, 0f), new Vector3(0f, trunkH + 1.6f, 0f),
                0.56f, 0.26f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);

            Vector3 cBase = new Vector3(0f, trunkH + 3.2f, 0f);
            float minY = trunkH + 0.4f;
            float maxY = cBase.y + 4.8f;

            // Main high rounded crown + 3 wide irregular bough lobes -> 24 + 3 * 20 + 8 = 92 tris!
            AddOrganicCanopyLobe(b, cBase + Vector3.up * 1.55f, new Vector3(3.9f, 2.95f, 3.75f),
                segs: 6, rings: 2, noiseAmp: 0.24f, seed: seed + 100, minY, maxY, leafDark, leafMid, leafSun);

            for (int l = 0; l < 3; l++)
            {
                float a = (l / 3f) * (Mathf.PI * 2f) + variant * 0.9f + SceneryNoise.Range(rng, -0.25f, 0.25f);
                float dist = SceneryNoise.Range(rng, 2.55f, 3.45f);
                Vector3 lp = cBase + new Vector3(Mathf.Cos(a) * dist, SceneryNoise.Range(rng, -0.45f, 0.85f), Mathf.Sin(a) * dist);
                Vector3 rad = new Vector3(SceneryNoise.Range(rng, 2.85f, 3.55f), SceneryNoise.Range(rng, 2.05f, 2.65f), SceneryNoise.Range(rng, 2.75f, 3.45f));
                AddOrganicCanopyLobe(b, lp, rad, segs: 5, rings: 2, noiseAmp: 0.24f, seed: seed + 200 + l * 61,
                    minY, maxY, leafDark, SceneryNoise.JitterColor(leafMid, 0.03f, rng), leafSun);
            }

            return b.ToMesh("ForestCanopyBroadleaf_" + variant);
        }

        static Mesh BuildForestFarTree(bool conifer, int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = (conifer ? 56300 : 56450) + variant * 353;

            Color barkDark  = new Color(0.16f, 0.11f, 0.08f);
            Color barkLight = new Color(0.30f, 0.20f, 0.14f);

            if (conifer)
            {
                // Ultra-lean distant conifer (~31 tris): 3-sided trunk + 2 stacked 5-sided bough skirts + 5-sided spire.
                float totalH = variant == 0 ? 17.5f : (variant == 1 ? 21.5f : 15.5f);
                float baseY = totalH * 0.20f;
                float maxR = variant == 1 ? 5.4f : 4.8f;

                Color deepC = variant == 1 ? new Color(0.06f, 0.16f, 0.13f) : new Color(0.06f, 0.17f, 0.09f);
                Color midC  = variant == 1 ? new Color(0.11f, 0.26f, 0.18f) : new Color(0.12f, 0.29f, 0.13f);
                Color tipC  = variant == 1 ? new Color(0.21f, 0.40f, 0.26f) : new Color(0.24f, 0.43f, 0.19f);

                AddCylinder(b, new Vector3(0f, -1.2f, 0f), new Vector3(0f, totalH * 0.65f, 0f),
                    0.55f, 0.22f, segs: 3, barkDark, barkLight, capTop: false, capBot: false);

                const int segs = 5;
                float span = totalH - baseY;
                for (int t = 0; t < 3; t++)
                {
                    float u0 = t / 3f;
                    float u1 = (t + 1.32f) / 3f;
                    if (t == 2) u1 = 1.0f;
                    float y0 = baseY + u0 * span * 0.82f;
                    float y1 = baseY + Mathf.Min(1.0f, u1) * span;
                    float r0 = maxR * (1f - u0 * 0.66f);
                    float r1 = t == 2 ? 0.05f : r0 * 0.34f;
                    float rot = t * 0.55f + variant;

                    var botR = new Vector3[segs];
                    var topR = new Vector3[segs];
                    for (int j = 0; j < segs; j++)
                    {
                        float a = rot + (j / (float)segs) * (Mathf.PI * 2f);
                        float jit = 0.84f + 0.32f * SceneryNoise.Hash(t * 11 + j, seed, 7);
                        botR[j] = new Vector3(Mathf.Cos(a) * r0 * jit, y0, Mathf.Sin(a) * r0 * jit);
                        topR[j] = new Vector3(Mathf.Cos(a) * r1, y1, Mathf.Sin(a) * r1);
                    }
                    Vector3 apex = new Vector3(0f, y1 + 0.35f, 0f);
                    Color cBot = t == 0 ? deepC : midC;
                    Color cTop = t == 2 ? tipC : midC;
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        if (t == 2)
                            b.AddFlatTriangle(botR[j], apex, botR[jNext], cBot, tipC, cBot, normalUpBias: 0.35f);
                        else
                            b.AddFlatQuad(botR[j], topR[j], topR[jNext], botR[jNext], cBot, cTop, cTop, cBot, normalUpBias: 0.35f);
                    }
                }
                return b.ToMesh("ForestFarConifer_" + variant);
            }
            else
            {
                // Ultra-lean distant broadleaf (~34 tris): 3-sided trunk + main organic lobe + 1 shoulder lobe.
                Color leafDark = new Color(0.09f, 0.20f, 0.08f);
                Color leafMid  = variant == 2 ? new Color(0.26f, 0.41f, 0.15f) : new Color(0.18f, 0.36f, 0.13f);
                Color leafSun  = variant == 2 ? new Color(0.44f, 0.54f, 0.20f) : new Color(0.33f, 0.49f, 0.19f);

                AddCylinder(b, new Vector3(0f, -1.2f, 0f), new Vector3(0f, 7.2f, 0f),
                    0.58f, 0.28f, segs: 3, barkDark, barkLight, capTop: false, capBot: false);
                AddOrganicCanopyLobe(b, new Vector3(0f, 10.6f, 0f), new Vector3(5.6f, 4.1f, 5.3f),
                    segs: 5, rings: 2, noiseAmp: 0.22f, seed: seed + 17, minY: 6.2f, maxY: 15.2f,
                    leafDark, leafMid, leafSun);
                AddOrganicCanopyLobe(b, new Vector3(2.8f, 8.8f, 1.4f), new Vector3(3.8f, 2.7f, 3.6f),
                    segs: 4, rings: 1, noiseAmp: 0.20f, seed: seed + 73, minY: 6.0f, maxY: 14.0f,
                    leafDark, leafMid, leafSun);
                return b.ToMesh("ForestFarBroadleaf_" + variant);
            }
        }

        static Mesh BuildMeadowFarBroadleaf(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 56600 + variant * 367;

            Color barkDark  = new Color(0.22f, 0.16f, 0.11f);
            Color barkLight = new Color(0.40f, 0.30f, 0.20f);
            Color leafDark, leafMid, leafSun;
            if (variant == 2)
            {
                // Soft distant orchard pink-blossom copse accent.
                leafDark = new Color(0.58f, 0.34f, 0.45f);
                leafMid  = new Color(0.86f, 0.60f, 0.70f);
                leafSun  = new Color(0.96f, 0.84f, 0.89f);
            }
            else if (variant == 1)
            {
                leafDark = new Color(0.11f, 0.24f, 0.10f);
                leafMid  = new Color(0.23f, 0.41f, 0.16f);
                leafSun  = new Color(0.39f, 0.54f, 0.22f);
            }
            else
            {
                leafDark = new Color(0.10f, 0.22f, 0.09f);
                leafMid  = new Color(0.19f, 0.37f, 0.14f);
                leafSun  = new Color(0.34f, 0.50f, 0.20f);
            }

            AddCylinder(b, new Vector3(0f, -1.0f, 0f), new Vector3(0f, 5.2f, 0f),
                0.48f, 0.24f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);
            AddOrganicCanopyLobe(b, new Vector3(0f, 7.6f, 0f), new Vector3(4.1f, 3.2f, 3.9f),
                segs: 6, rings: 2, noiseAmp: 0.22f, seed: seed + 19, minY: 4.2f, maxY: 11.4f,
                leafDark, leafMid, leafSun);
            AddOrganicCanopyLobe(b, new Vector3(2.1f, 6.4f, 1.1f), new Vector3(2.8f, 2.2f, 2.7f),
                segs: 5, rings: 1, noiseAmp: 0.20f, seed: seed + 83, minY: 4.0f, maxY: 10.6f,
                leafDark, leafMid, leafSun);
            return b.ToMesh("MeadowFarBroadleaf_" + variant);
        }

        // =====================================================================================
        //  3. BUSHES, FLOWERING BUSHES & TRIMMED FARM HEDGES
        // =====================================================================================

        static readonly Color[] BushMids =
        {
            new Color(0.20f, 0.41f, 0.16f), // rich meadow green
            new Color(0.14f, 0.32f, 0.14f), // deep woodland green
            new Color(0.26f, 0.44f, 0.17f), // warm olive-clover bush
            new Color(0.18f, 0.38f, 0.19f)  // cool lush garden bush
        };

        static Mesh BuildGreenBush(int variant, bool flowering)
        {
            var b = new SceneryMeshBuilder();
            int seed = (flowering ? 57000 : 56000) + variant * 283;
            var rng = new System.Random(seed);

            Color leafMid = BushMids[variant % BushMids.Length];
            Color leafDark = new Color(leafMid.r * 0.44f, leafMid.g * 0.46f, leafMid.b * 0.40f);
            Color leafSun = new Color(
                Mathf.Clamp01(leafMid.r * 1.45f + 0.04f),
                Mathf.Clamp01(leafMid.g * 1.28f + 0.04f),
                Mathf.Clamp01(leafMid.b * 1.15f + 0.02f));

            // 4-5 clumpy overlapping organic lobes -> ~100-120 tris per bush.
            int lobes = 4 + (variant & 1);
            var lobeCenters = new Vector3[lobes];
            var lobeRadii = new Vector3[lobes];

            for (int l = 0; l < lobes; l++)
            {
                bool center = l == 0;
                float a = center ? 0f : ((l - 1) / (float)(lobes - 1)) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                float dist = center ? 0f : SceneryNoise.Range(rng, 0.42f, 0.72f);
                float rXZ = center ? SceneryNoise.Range(rng, 0.64f, 0.80f) : SceneryNoise.Range(rng, 0.46f, 0.66f);
                float rY = rXZ * SceneryNoise.Range(rng, 0.64f, 0.86f);

                Vector3 pos = new Vector3(Mathf.Cos(a) * dist, rY * (center ? 0.68f : 0.54f), Mathf.Sin(a) * dist);
                Vector3 rad = new Vector3(rXZ, rY, rXZ * SceneryNoise.Range(rng, 0.90f, 1.12f));
                lobeCenters[l] = pos;
                lobeRadii[l] = rad;

                Color lCol = SceneryNoise.JitterColor(leafMid, 0.03f, rng);
                AddOrganicCanopyLobe(b, pos, rad, segs: 6, rings: 2, noiseAmp: 0.24f, seed: seed + l * 47,
                    minY: -0.05f, maxY: 1.35f, leafDark, lCol, leafSun);
            }

            if (flowering)
            {
                Color bloomMid, bloomTop, bloomShd;
                if (variant == 0)
                {
                    bloomMid = new Color(0.92f, 0.48f, 0.64f); // rose-pink shrub flowers
                    bloomTop = new Color(0.99f, 0.78f, 0.86f);
                    bloomShd = new Color(0.64f, 0.26f, 0.40f);
                }
                else if (variant == 1)
                {
                    bloomMid = new Color(0.95f, 0.78f, 0.18f); // golden-yellow blossom shrub
                    bloomTop = new Color(1.00f, 0.93f, 0.52f);
                    bloomShd = new Color(0.70f, 0.50f, 0.09f);
                }
                else
                {
                    bloomMid = new Color(0.78f, 0.66f, 0.92f); // soft lavender-white lilac shrub
                    bloomTop = new Color(0.96f, 0.94f, 0.99f);
                    bloomShd = new Color(0.50f, 0.40f, 0.66f);
                }

                const int flowerPuffs = 7;
                for (int f = 0; f < flowerPuffs; f++)
                {
                    int li = f % lobes;
                    float fa = f * 2.1f + variant;
                    Vector3 dir = new Vector3(Mathf.Cos(fa) * 0.62f, 0.78f, Mathf.Sin(fa) * 0.62f).normalized;
                    Vector3 fp = lobeCenters[li] + Vector3.Scale(dir, lobeRadii[li] * 0.92f);
                    AddDiamondPuff(b, fp, new Vector3(0.15f, 0.13f, 0.15f), bloomMid, bloomShd, bloomTop);
                }
            }

            return b.ToMesh((flowering ? "FloweringBush_" : "GreenBush_") + variant);
        }

        static Mesh BuildTrimmedHedgeSegment(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 58100 + variant * 197;

            Color hedgeDark = new Color(0.09f, 0.21f, 0.08f);
            Color hedgeMid  = variant == 1 ? new Color(0.16f, 0.34f, 0.14f) : new Color(0.19f, 0.39f, 0.15f);
            Color hedgeTop  = new Color(0.31f, 0.51f, 0.20f);

            // Chunky sculpted 5-station rounded-top hedgerow running Z = -0.10 .. HedgeBayLength + 0.10.
            const int zStations = 5;
            const float halfW = 0.58f;
            const float baseH = 1.14f;

            // Cross-section profile (7 points around from left base -> left shoulder -> crown -> right shoulder -> right base).
            Vector2[] profile =
            {
                new Vector2(-halfW * 0.96f, -0.22f),
                new Vector2(-halfW * 1.04f,  0.54f),
                new Vector2(-halfW * 0.80f,  1.02f),
                new Vector2( 0.00f,          baseH),
                new Vector2( halfW * 0.80f,  1.02f),
                new Vector2( halfW * 1.04f,  0.54f),
                new Vector2( halfW * 0.96f, -0.22f)
            };
            int pCount = profile.Length;

            var verts = new Vector3[zStations * pCount];
            var cols = new Color[zStations * pCount];

            for (int iz = 0; iz < zStations; iz++)
            {
                float u = iz / (float)(zStations - 1);
                float z = Mathf.Lerp(-0.08f, HedgeBayLength + 0.08f, u);
                for (int ip = 0; ip < pCount; ip++)
                {
                    float nx = (SceneryNoise.Hash(iz * 11 + ip, seed, 5) - 0.5f) * 0.14f;
                    float ny = (SceneryNoise.Hash(iz * 17 + ip, seed, 13) - 0.5f) * 0.10f;
                    // Keep endpoints matching neatly so consecutive bays join seamlessly.
                    float endMask = (iz == 0 || iz == zStations - 1) ? 0.25f : 1.0f;

                    float px = profile[ip].x + nx * endMask;
                    float py = profile[ip].y + (ip == 0 || ip == pCount - 1 ? 0f : ny * endMask);
                    verts[iz * pCount + ip] = new Vector3(px, py, z);

                    float hNorm = Mathf.Clamp01((py + 0.05f) / (baseH + 0.05f));
                    float leafNoise = (SceneryNoise.Hash(iz * 7 + ip, seed, 29) - 0.5f) * 0.10f;
                    Color c = hNorm < 0.45f
                        ? Color.Lerp(hedgeDark, hedgeMid, hNorm / 0.45f)
                        : Color.Lerp(hedgeMid, hedgeTop, (hNorm - 0.45f) / 0.55f);
                    cols[iz * pCount + ip] = ScaleRgb(c, 1f + leafNoise);
                }
            }

            // Verified outward winding:
            // At left side (ip=0 -> ip=1): d/dp = +Y, d/dz = +Z.
            // Cross(d/dz, d/dp) = Cross(+Z, +Y) = -X (OUTWARD LEFT!).
            // At top (ip=2 -> ip=3 -> ip=4): d/dp = +X, d/dz = +Z.
            // Cross(+Z, +X) = +Y (OUTWARD UP!).
            // At right side (ip=4 -> ip=5 -> ip=6): d/dp = -Y, d/dz = +Z.
            // Cross(+Z, -Y) = +X (OUTWARD RIGHT!).
            var tris = new List<int>((zStations - 1) * (pCount - 1) * 6);
            for (int iz = 0; iz < zStations - 1; iz++)
            {
                int r0 = iz * pCount;
                int r1 = (iz + 1) * pCount;
                for (int ip = 0; ip < pCount - 1; ip++)
                {
                    int p00 = r0 + ip;
                    int p01 = r0 + ip + 1;
                    int p10 = r1 + ip;
                    int p11 = r1 + ip + 1;
                    tris.Add(p00); tris.Add(p10); tris.Add(p11);
                    tris.Add(p00); tris.Add(p11); tris.Add(p01);
                }
            }

            b.AddFlatIndexed(verts, cols, tris.ToArray(), topHighlight: 0.10f, facetJitter: 0.035f,
                seed: seed, normalUpBias: 0.40f);

            // Cap start (-Z) and end (+Z) faces so standalone hedge runs & wall transitions are 100% solid.
            Vector3 startCenter = new Vector3(0f, 0.42f, -0.08f);
            Vector3 endCenter = new Vector3(0f, 0.42f, HedgeBayLength + 0.08f);
            int lastRow = (zStations - 1) * pCount;
            for (int ip = 0; ip < pCount - 1; ip++)
            {
                // Start (-Z): profile goes left -> top -> right; Cross(a - c, b - c) points -Z -> (c, a, b).
                b.AddFlatTriangle(startCenter, verts[ip], verts[ip + 1], hedgeDark, cols[ip], cols[ip + 1], normalUpBias: 0.25f);
                // End (+Z): reverse -> (c, b, a).
                b.AddFlatTriangle(endCenter, verts[lastRow + ip + 1], verts[lastRow + ip], hedgeDark, cols[lastRow + ip + 1], cols[lastRow + ip], normalUpBias: 0.25f);
            }

            return b.ToMesh("TrimmedHedge_" + variant);
        }

        static Mesh BuildTrimmedHedgeEndCap()
        {
            var b = new SceneryMeshBuilder();
            Color hedgeDark = new Color(0.09f, 0.21f, 0.08f);
            Color hedgeMid  = new Color(0.18f, 0.37f, 0.15f);
            Color hedgeTop  = new Color(0.31f, 0.51f, 0.20f);
            AddOrganicCanopyLobe(b, new Vector3(0f, 0.56f, 0f), new Vector3(0.64f, 0.62f, 0.64f),
                segs: 6, rings: 2, noiseAmp: 0.16f, seed: 58991, minY: -0.10f, maxY: 1.25f,
                hedgeDark, hedgeMid, hedgeTop);
            return b.ToMesh("TrimmedHedgeEndCap");
        }

        static Mesh BuildMeadowHedgerowBay(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 58400 + variant * 223;

            // Natural rich pastoral hedgerow (9 m long, 32 tris) for SunnyMeadow paddock dividers.
            Color hedgeDark = new Color(0.08f, 0.18f, 0.07f);
            Color hedgeMid  = variant == 1 ? new Color(0.15f, 0.30f, 0.12f) : new Color(0.18f, 0.35f, 0.13f);
            Color hedgeTop  = new Color(0.30f, 0.46f, 0.18f);

            const int zStations = 4;
            const float halfW = 0.85f;
            const float baseH = 1.42f;
            Vector2[] profile =
            {
                new Vector2(-halfW * 0.96f, -0.30f),
                new Vector2(-halfW * 1.02f,  0.90f),
                new Vector2( 0.00f,          baseH),
                new Vector2( halfW * 1.02f,  0.90f),
                new Vector2( halfW * 0.96f, -0.30f)
            };
            int pCount = profile.Length;
            var verts = new Vector3[zStations * pCount];
            var cols = new Color[zStations * pCount];

            for (int iz = 0; iz < zStations; iz++)
            {
                float u = iz / (float)(zStations - 1);
                float z = Mathf.Lerp(-0.14f, MeadowHedgeBayLength + 0.14f, u);
                float endMask = (iz == 0 || iz == zStations - 1) ? 0.30f : 1.0f;
                for (int ip = 0; ip < pCount; ip++)
                {
                    float nx = (SceneryNoise.Hash(iz * 13 + ip, seed, 5) - 0.5f) * 0.24f;
                    float ny = (SceneryNoise.Hash(iz * 19 + ip, seed, 11) - 0.5f) * 0.22f;
                    float px = profile[ip].x + nx * endMask;
                    float py = profile[ip].y + (ip == 0 || ip == pCount - 1 ? 0f : ny * endMask);
                    verts[iz * pCount + ip] = new Vector3(px, py, z);

                    float hNorm = Mathf.Clamp01((py + 0.10f) / (baseH + 0.10f));
                    float leafNoise = (SceneryNoise.Hash(iz * 7 + ip, seed, 23) - 0.5f) * 0.12f;
                    Color c = hNorm < 0.45f
                        ? Color.Lerp(hedgeDark, hedgeMid, hNorm / 0.45f)
                        : Color.Lerp(hedgeMid, hedgeTop, (hNorm - 0.45f) / 0.55f);
                    cols[iz * pCount + ip] = ScaleRgb(c, 1f + leafNoise);
                }
            }

            var tris = new List<int>((zStations - 1) * (pCount - 1) * 6);
            for (int iz = 0; iz < zStations - 1; iz++)
            {
                int r0 = iz * pCount;
                int r1 = (iz + 1) * pCount;
                for (int ip = 0; ip < pCount - 1; ip++)
                {
                    int p00 = r0 + ip;
                    int p01 = r0 + ip + 1;
                    int p10 = r1 + ip;
                    int p11 = r1 + ip + 1;
                    tris.Add(p00); tris.Add(p10); tris.Add(p11);
                    tris.Add(p00); tris.Add(p11); tris.Add(p01);
                }
            }
            b.AddFlatIndexed(verts, cols, tris.ToArray(), topHighlight: 0.10f, facetJitter: 0.035f,
                seed: seed, normalUpBias: 0.40f);

            Vector3 startCenter = new Vector3(0f, 0.52f, -0.14f);
            Vector3 endCenter = new Vector3(0f, 0.52f, MeadowHedgeBayLength + 0.14f);
            int lastRow = (zStations - 1) * pCount;
            for (int ip = 0; ip < pCount - 1; ip++)
            {
                b.AddFlatTriangle(startCenter, verts[ip], verts[ip + 1], hedgeDark, cols[ip], cols[ip + 1], normalUpBias: 0.25f);
                b.AddFlatTriangle(endCenter, verts[lastRow + ip + 1], verts[lastRow + ip], hedgeDark, cols[lastRow + ip + 1], cols[lastRow + ip], normalUpBias: 0.25f);
            }

            return b.ToMesh("MeadowHedgerow_" + variant);
        }

        // =====================================================================================
        //  4. GROUND COVER — grass tufts, wildflowers (yellow/white/purple), ferns,
        //     forest mushrooms, swamp reeds & cattails
        // =====================================================================================

        static Mesh BuildGreenGrassTuft(int variant, int paletteId)
        {
            var b = new SceneryMeshBuilder();
            int seed = 59000 + paletteId * 503 + variant * 197;
            var rng = new System.Random(seed);

            Color rootCol, midCol, tipCol;
            if (paletteId == 1)
            {
                // Forest dark mossy grass
                rootCol = new Color(0.10f, 0.19f, 0.09f);
                midCol  = new Color(0.17f, 0.35f, 0.14f);
                tipCol  = new Color(0.30f, 0.49f, 0.20f);
            }
            else if (paletteId == 2)
            {
                // Swamp olive-sedge grass
                rootCol = new Color(0.14f, 0.18f, 0.10f);
                midCol  = new Color(0.25f, 0.34f, 0.15f);
                tipCol  = new Color(0.42f, 0.49f, 0.22f);
            }
            else
            {
                // SunnyMeadow / Farm natural rich grass (not neon!)
                rootCol = new Color(0.14f, 0.27f, 0.11f);
                midCol  = new Color(0.24f, 0.44f, 0.17f);
                tipCol  = new Color(0.39f, 0.56f, 0.23f);
            }

            const int blades = 6;
            for (int i = 0; i < blades; i++)
            {
                float az = (i / (float)blades) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.32f, 0.32f);
                float h = SceneryNoise.Range(rng, 0.42f, 0.78f);
                float lean = SceneryNoise.Range(rng, 0.18f, 0.46f);
                float wBase = SceneryNoise.Range(rng, 0.068f, 0.100f);

                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                Vector3 root = outDir * SceneryNoise.Range(rng, 0.02f, 0.13f) + Vector3.down * 0.05f;

                Vector3 p0L = root - sideDir * wBase;
                Vector3 p0R = root + sideDir * wBase;
                Vector3 midCenter = root + outDir * (lean * 0.44f) + Vector3.up * (h * 0.55f);
                Vector3 p1L = midCenter - sideDir * (wBase * 0.48f);
                Vector3 tip = root + outDir * lean + Vector3.up * h;

                Color cBase = Color.Lerp(rootCol, midCol, 0.30f);
                Color cTip = SceneryNoise.JitterColor(tipCol, 0.03f, rng);

                // Double-sided arched grass blade (4 tris per blade -> 24 tris/tuft).
                b.AddFlatTriangle(p0L, p1L, p0R, cBase, midCol, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p1L, tip, p0R, midCol, cTip, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p0R, p1L, p0L, cBase, midCol, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p0R, tip, p1L, cBase, cTip, midCol, normalUpBias: 0.72f);
            }

            return b.ToMesh("GreenGrass_" + paletteId + "_" + variant);
        }

        static Mesh BuildWildflowerClump(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 60500 + variant * 239;
            var rng = new System.Random(seed);

            Color stemDark = new Color(0.14f, 0.29f, 0.12f);
            Color stemLight = new Color(0.27f, 0.46f, 0.18f);

            Color[] flowerPalettes =
            {
                new Color(0.96f, 0.80f, 0.16f), // 0: buttercup yellow
                new Color(0.96f, 0.95f, 0.90f), // 1: meadow white daisy
                new Color(0.64f, 0.42f, 0.84f)  // 2: purple wildflower / lavender
            };

            // 4 low green leaf blades hugging the ground.
            for (int i = 0; i < 4; i++)
            {
                float az = i * (Mathf.PI * 0.5f) + 0.35f + SceneryNoise.Range(rng, -0.25f, 0.25f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 side = new Vector3(-outDir.z, 0f, outDir.x);
                Vector3 root = Vector3.down * 0.04f;
                Vector3 tip = outDir * 0.42f + Vector3.up * 0.26f;
                Vector3 l = root - side * 0.09f;
                Vector3 r = root + side * 0.09f;
                b.AddFlatTriangle(l, tip, r, stemDark, stemLight, stemDark, normalUpBias: 0.75f);
                b.AddFlatTriangle(r, tip, l, stemDark, stemLight, stemDark, normalUpBias: 0.75f);
            }

            // 5 chunky upright flower heads on slim stems (yellow, white, purple, or mixed).
            const int flowers = 5;
            for (int f = 0; f < flowers; f++)
            {
                float a = (f / (float)flowers) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.3f, 0.3f);
                float dist = f == 0 ? 0.04f : SceneryNoise.Range(rng, 0.16f, 0.36f);
                float h = f == 0 ? SceneryNoise.Range(rng, 0.44f, 0.58f) : SceneryNoise.Range(rng, 0.32f, 0.50f);
                Vector3 top = new Vector3(Mathf.Cos(a) * dist, h, Mathf.Sin(a) * dist);
                Vector3 bot = new Vector3(Mathf.Cos(a) * (dist * 0.35f), -0.04f, Mathf.Sin(a) * (dist * 0.35f));

                // Slim double-sided stem ribbon (4 tris).
                Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.025f;
                b.AddFlatTriangle(bot - side, top, bot + side, stemDark, stemLight, stemDark, normalUpBias: 0.5f);
                b.AddFlatTriangle(bot + side, top, bot - side, stemDark, stemLight, stemDark, normalUpBias: 0.5f);

                Color fCol = variant == 3 ? flowerPalettes[f % 3] : flowerPalettes[variant % 3];
                Color fDark = Palette.Darker(fCol, 0.25f);
                Color fTop = Palette.Lighter(fCol, 0.20f);
                // Daisy white gets a warm yellow center highlight on top!
                if ((variant == 1) || (variant == 3 && (f % 3) == 1))
                    fTop = new Color(0.98f, 0.84f, 0.24f);

                float fr = SceneryNoise.Range(rng, 0.11f, 0.16f);
                AddDiamondPuff(b, top, new Vector3(fr, fr * 0.72f, fr), fCol, fDark, fTop);
            }

            return b.ToMesh("Wildflower_" + variant);
        }

        static Mesh BuildFern(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 61200 + variant * 271;
            var rng = new System.Random(seed);

            Color baseCol = new Color(0.09f, 0.22f, 0.08f);
            Color midCol  = variant == 1 ? new Color(0.18f, 0.39f, 0.14f) : new Color(0.22f, 0.44f, 0.16f);
            Color tipCol  = new Color(0.35f, 0.54f, 0.20f);
            Color underCol = Palette.Darker(baseCol, 0.20f);

            // 7 arching notched woodland fern fronds (~84 tris total).
            const int fronds = 7;
            for (int f = 0; f < fronds; f++)
            {
                bool inner = f < 2;
                float az = (f / (float)fronds) * (Mathf.PI * 2f) + variant * 0.6f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                float len = inner ? SceneryNoise.Range(rng, 0.72f, 0.92f) : SceneryNoise.Range(rng, 0.95f, 1.30f);
                float archY = inner ? SceneryNoise.Range(rng, 0.52f, 0.72f) : SceneryNoise.Range(rng, 0.38f, 0.56f);
                float tipY = inner ? 0.36f : 0.14f;
                float halfW = inner ? 0.20f : 0.26f;

                Vector3 fwd = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 side = new Vector3(-fwd.z, 0f, fwd.x);
                Vector3 origin = Vector3.down * 0.04f;

                const int segs = 3;
                var spine = new Vector3[segs + 1];
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float y = 4f * archY * u * (1f - u) + tipY * u;
                    spine[s] = origin + fwd * (len * u) + Vector3.up * y;
                }

                for (int s = 0; s < segs; s++)
                {
                    float u0 = s / (float)segs;
                    float u1 = (s + 1) / (float)segs;
                    float uMid = (s + 0.55f) / segs;

                    Vector3 p0 = spine[s];
                    Vector3 p1 = spine[s + 1];
                    Vector3 pMid = Vector3.Lerp(p0, p1, 0.52f);
                    float w = Mathf.Sin(Mathf.Clamp01(uMid) * Mathf.PI) * halfW;
                    float vDrop = w * 0.28f;

                    Vector3 lPt = pMid - side * w + fwd * (len * 0.06f) - Vector3.up * vDrop;
                    Vector3 rPt = pMid + side * w + fwd * (len * 0.06f) - Vector3.up * vDrop;

                    Color c0 = Color.Lerp(baseCol, midCol, u0);
                    Color c1 = Color.Lerp(midCol, tipCol, u1);
                    Color cEdge = Color.Lerp(c0, tipCol, 0.52f);

                    b.AddFlatTriangle(p0, p1, lPt, c0, c1, cEdge, normalUpBias: 0.60f);
                    b.AddFlatTriangle(p0, rPt, p1, c0, cEdge, c1, normalUpBias: 0.60f);
                    b.AddFlatTriangle(p0, lPt, p1, underCol, underCol, underCol);
                    b.AddFlatTriangle(p0, p1, rPt, underCol, underCol, underCol);
                }
            }

            return b.ToMesh("Fern_" + variant);
        }

        static Mesh BuildMushroomCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 62100 + variant * 313;
            var rng = new System.Random(seed);

            Color stemBot = new Color(0.60f, 0.54f, 0.44f);
            Color stemTop = new Color(0.88f, 0.83f, 0.72f);
            Color gillCol = new Color(0.58f, 0.50f, 0.39f);

            Color capMain, capTop, capRim;
            if (variant == 0)
            {
                // Classic storybook forest toadstool (deep woodland crimson-red with cream top highlight).
                capMain = new Color(0.76f, 0.19f, 0.15f);
                capRim  = new Color(0.54f, 0.11f, 0.09f);
                capTop  = new Color(0.90f, 0.34f, 0.24f);
            }
            else if (variant == 1)
            {
                // Warm woodland amber/chanterelle bolete.
                capMain = new Color(0.76f, 0.48f, 0.18f);
                capRim  = new Color(0.52f, 0.30f, 0.11f);
                capTop  = new Color(0.88f, 0.64f, 0.28f);
            }
            else
            {
                // Pale creamy woodland mushroom cluster.
                capMain = new Color(0.74f, 0.64f, 0.48f);
                capRim  = new Color(0.54f, 0.44f, 0.32f);
                capTop  = new Color(0.88f, 0.80f, 0.66f);
            }

            int count = 3 + (variant == 0 ? 1 : 0);
            for (int m = 0; m < count; m++)
            {
                bool big = m == 0;
                float a = m * 2.15f + variant;
                float dist = big ? 0f : SceneryNoise.Range(rng, 0.22f, 0.42f);
                float h = big ? SceneryNoise.Range(rng, 0.44f, 0.56f) : SceneryNoise.Range(rng, 0.24f, 0.38f);
                float capR = big ? SceneryNoise.Range(rng, 0.28f, 0.36f) : SceneryNoise.Range(rng, 0.16f, 0.24f);
                float capH = capR * SceneryNoise.Range(rng, 0.62f, 0.82f);
                float lean = big ? 0.04f : SceneryNoise.Range(rng, 0.06f, 0.12f);

                Vector3 basePos = new Vector3(Mathf.Cos(a) * dist, -0.06f, Mathf.Sin(a) * dist);
                Vector3 topPos = basePos + new Vector3(Mathf.Cos(a) * lean, h, Mathf.Sin(a) * lean);

                AddCylinder(b, basePos, topPos, capR * 0.28f, capR * 0.20f, segs: 5, stemBot, stemTop, capTop: false, capBot: false);

                // Domed mushroom cap (6 sides -> 18 tris per cap).
                const int segs = 6;
                var rim = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float ca = (j / (float)segs) * (Mathf.PI * 2f);
                    rim[j] = topPos + new Vector3(Mathf.Cos(ca) * capR, -0.02f, Mathf.Sin(ca) * capR);
                }
                Vector3 apex = topPos + Vector3.up * capH;
                Vector3 gillCenter = topPos - Vector3.up * 0.04f;

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Color sideC = (variant == 0 && (j & 1) == 0) ? new Color(0.95f, 0.91f, 0.82f) : capMain;
                    b.AddFlatTriangle(apex, rim[jNext], rim[j], capTop, sideC, capRim, normalUpBias: 0.35f);
                    b.AddFlatTriangle(gillCenter, rim[j], rim[jNext], gillCol, capRim, capRim);
                }
            }

            return b.ToMesh("Mushroom_" + variant);
        }

        static Mesh BuildReedsAndCattails(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 63100 + variant * 257;
            var rng = new System.Random(seed);

            Color reedRoot = new Color(0.15f, 0.21f, 0.11f);
            Color reedMid  = new Color(0.28f, 0.38f, 0.17f);
            Color reedTip  = new Color(0.46f, 0.52f, 0.23f);
            Color headDark = new Color(0.24f, 0.13f, 0.07f); // velvety brown cattail head
            Color headSun  = new Color(0.40f, 0.23f, 0.12f);

            // 6 tall arching sedge/reed blades (24 tris).
            const int blades = 6;
            for (int i = 0; i < blades; i++)
            {
                float az = (i / (float)blades) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                float h = SceneryNoise.Range(rng, 1.05f, 1.65f);
                float lean = SceneryNoise.Range(rng, 0.22f, 0.56f);
                float wBase = 0.055f;

                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 side = new Vector3(-outDir.z, 0f, outDir.x);
                Vector3 root = outDir * SceneryNoise.Range(rng, 0.05f, 0.24f) + Vector3.down * 0.18f;

                Vector3 p0L = root - side * wBase;
                Vector3 p0R = root + side * wBase;
                Vector3 mid = root + outDir * (lean * 0.42f) + Vector3.up * (h * 0.56f);
                Vector3 p1L = mid - side * (wBase * 0.48f);
                Vector3 tip = root + outDir * lean + Vector3.up * h;

                b.AddFlatTriangle(p0L, p1L, p0R, reedRoot, reedMid, reedRoot, normalUpBias: 0.65f);
                b.AddFlatTriangle(p1L, tip, p0R, reedMid, reedTip, reedRoot, normalUpBias: 0.65f);
                b.AddFlatTriangle(p0R, p1L, p0L, reedRoot, reedMid, reedRoot, normalUpBias: 0.65f);
                b.AddFlatTriangle(p0R, tip, p1L, reedRoot, reedTip, reedMid, normalUpBias: 0.65f);
            }

            // 2-3 iconic brown cattail stalks rising above the reeds (~36 tris).
            int cattails = 2 + (variant % 2);
            for (int c = 0; c < cattails; c++)
            {
                float az = c * 2.35f + variant * 0.8f;
                float dist = SceneryNoise.Range(rng, 0.08f, 0.26f);
                float stalkH = SceneryNoise.Range(rng, 1.35f, 1.85f);
                float lean = SceneryNoise.Range(rng, 0.08f, 0.24f);

                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 bot = outDir * dist + Vector3.down * 0.18f;
                Vector3 headBot = bot + outDir * (lean * 0.72f) + Vector3.up * (stalkH * 0.70f);
                Vector3 headTop = bot + outDir * (lean * 0.92f) + Vector3.up * (stalkH * 0.92f);
                Vector3 spikeTip = bot + outDir * lean + Vector3.up * (stalkH * 1.04f);

                AddCylinder(b, bot, headBot, 0.026f, 0.022f, segs: 4, reedRoot, reedMid, capTop: false, capBot: false);
                AddCylinder(b, headBot, headTop, 0.062f, 0.060f, segs: 5, headDark, headSun, capTop: true, capBot: true);
                AddCylinder(b, headTop, spikeTip, 0.018f, 0.006f, segs: 3, reedMid, reedTip, capTop: false, capBot: false);
            }

            return b.ToMesh("Reeds_" + variant);
        }

        // =====================================================================================
        //  SHARED LOW-LEVEL VERIFIED OUTWARD-WOUND ORGANIC HELPERS
        // =====================================================================================

        /// <summary>
        /// Noise-displaced organic canopy/bush lobe with dark underside AO and sunlit top crown.
        /// Uses verified outward winding (Cross(d/dLat, d/dAz) = outward radial).
        /// </summary>
        internal static void AddOrganicCanopyLobe(SceneryMeshBuilder b, Vector3 center, Vector3 radii,
                                                  int segs, int rings, float noiseAmp, int seed,
                                                  float minY, float maxY,
                                                  Color darkCol, Color midCol, Color sunCol)
        {
            int totalVerts = rings * segs + 2;
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            int botIdx = 0;
            int topIdx = totalVerts - 1;

            float ySpan = Mathf.Max(0.25f, maxY - minY);

            // Bottom pole
            {
                float n = SceneryNoise.Fbm3D(0f, -1.8f, 0f, 2, seed) * 2f - 1f;
                Vector3 p = center + new Vector3(0f, -radii.y * (1f + n * noiseAmp * 0.6f), 0f);
                verts[botIdx] = p;
                cols[botIdx] = darkCol;
            }

            // Latitude rings (bottom -> top)
            for (int r = 0; r < rings; r++)
            {
                float elev = Mathf.Lerp(-Mathf.PI * 0.34f, Mathf.PI * 0.34f, rings == 1 ? 0.5f : r / (float)(rings - 1));
                float ce = Mathf.Cos(elev);
                float se = Mathf.Sin(elev);

                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    Vector3 dir = new Vector3(Mathf.Cos(a) * ce, se, Mathf.Sin(a) * ce);
                    float n = SceneryNoise.Fbm3D(dir.x * 2.1f + 3.7f, dir.y * 2.1f - 1.9f, dir.z * 2.1f + 5.3f, 2, seed);
                    float disp = 1f + (n - 0.5f) * 2f * noiseAmp;

                    Vector3 p = center + new Vector3(dir.x * radii.x * disp, dir.y * radii.y * disp, dir.z * radii.z * disp);
                    int idx = 1 + r * segs + j;
                    verts[idx] = p;

                    float hNorm = Mathf.Clamp01((p.y - minY) / ySpan);
                    float localUp = Mathf.Clamp01(dir.y * 0.55f + 0.50f);
                    float shadeT = Mathf.Clamp01(hNorm * 0.55f + localUp * 0.45f);

                    Color c = shadeT < 0.45f
                        ? Color.Lerp(darkCol, midCol, shadeT / 0.45f)
                        : Color.Lerp(midCol, sunCol, (shadeT - 0.45f) / 0.55f);
                    cols[idx] = ScaleRgb(c, 0.94f + n * 0.14f);
                }
            }

            // Top pole
            {
                float n = SceneryNoise.Fbm3D(0f, 1.8f, 0f, 2, seed) * 2f - 1f;
                Vector3 p = center + new Vector3(0f, radii.y * (1f + n * noiseAmp * 0.7f), 0f);
                verts[topIdx] = p;
                cols[topIdx] = sunCol;
            }

            var tris = new List<int>(segs * 6 + (rings - 1) * segs * 6);

            // Bottom cap (verified -Y outward)
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris.Add(botIdx);
                tris.Add(1 + j);
                tris.Add(1 + jNext);
            }

            // Middle strips (verified outward radial)
            for (int r = 0; r < rings - 1; r++)
            {
                int row0 = 1 + r * segs;
                int row1 = 1 + (r + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;
                    tris.Add(p00); tris.Add(p10); tris.Add(p11);
                    tris.Add(p00); tris.Add(p11); tris.Add(p01);
                }
            }

            // Top cap (verified +Y outward)
            int lastRow = 1 + (rings - 1) * segs;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris.Add(topIdx);
                tris.Add(lastRow + jNext);
                tris.Add(lastRow + j);
            }

            b.AddFlatIndexed(verts, cols, tris.ToArray(), topHighlight: 0.11f, facetJitter: 0.025f,
                seed: seed, normalUpBias: 0.44f);
        }

        /// <summary>
        /// Tapered gnarled bark limb along a polyline spine (verified outward winding matching SceneryMeshes).
        /// </summary>
        internal static void AddTaperedLimb(SceneryMeshBuilder b, Vector3[] spine, float[] radii,
                                            int segs, Color lightCol, Color darkCol, int seed,
                                            bool shadeTopUnderCanopy = false)
        {
            int pCount = spine.Length;
            if (pCount < 2) return;

            var tangents = new Vector3[pCount];
            var normals = new Vector3[pCount];
            var binormals = new Vector3[pCount];

            for (int i = 0; i < pCount; i++)
            {
                Vector3 d = i == 0 ? spine[1] - spine[0]
                    : (i == pCount - 1 ? spine[pCount - 1] - spine[pCount - 2] : spine[i + 1] - spine[i - 1]);
                tangents[i] = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.up;
            }

            Vector3 refAxis = Mathf.Abs(Vector3.Dot(tangents[0], Vector3.right)) > 0.92f ? Vector3.forward : Vector3.right;
            normals[0] = Vector3.Cross(refAxis, tangents[0]).normalized;
            binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

            for (int i = 1; i < pCount; i++)
            {
                Quaternion rot = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);
                Vector3 nrm = rot * normals[i - 1];
                nrm -= tangents[i] * Vector3.Dot(nrm, tangents[i]);
                normals[i] = nrm.sqrMagnitude > 1e-8f ? nrm.normalized : normals[i - 1];
                binormals[i] = Vector3.Cross(tangents[i], normals[i]).normalized;
            }

            var verts = new Vector3[pCount * segs + 1];
            var cols = new Color[pCount * segs + 1];

            for (int i = 0; i < pCount; i++)
            {
                float u = i / (float)Mathf.Max(1, pCount - 1);
                Vector3 c = spine[i];
                Vector3 n = normals[i];
                Vector3 bn = binormals[i];
                float rad = radii[i];

                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + u * 0.6f;
                    float gnarl = 0.88f + 0.24f * SceneryNoise.Hash(i * 13 + j, seed, 5);
                    Vector3 dir = n * Mathf.Cos(a) + bn * Mathf.Sin(a);
                    int idx = i * segs + j;
                    verts[idx] = c + dir * (rad * gnarl);

                    float rootAO = SceneryNoise.SmoothStep(0.0f, 0.30f, u);
                    float canopyAO = shadeTopUnderCanopy ? Mathf.Lerp(1.0f, 0.62f, SceneryNoise.SmoothStep(0.65f, 1.0f, u)) : 1.0f;
                    float sideLight = Mathf.Clamp01(dir.y * 0.35f + 0.60f);
                    Color col = Color.Lerp(darkCol, lightCol, Mathf.Clamp01(rootAO * 0.55f + sideLight * 0.45f));
                    cols[idx] = ScaleRgb(col, canopyAO);
                }
            }

            int tipPole = pCount * segs;
            verts[tipPole] = spine[pCount - 1] + tangents[pCount - 1] * 0.06f;
            cols[tipPole] = darkCol;

            var tris = new int[(pCount - 1) * segs * 6 + segs * 3];
            int t = 0;
            for (int i = 0; i < pCount - 1; i++)
            {
                int r0 = i * segs;
                int r1 = (i + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    int p00 = r0 + j;
                    int p01 = r0 + jNext;
                    int p10 = r1 + j;
                    int p11 = r1 + jNext;
                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            int lastRow = (pCount - 1) * segs;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[t++] = tipPole;
                tris[t++] = lastRow + j;
                tris[t++] = lastRow + jNext;
            }

            b.AddFlatIndexed(verts, cols, tris, topHighlight: 0.08f, facetJitter: 0.03f, seed: seed);
        }

        internal static void AddCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                         float rBot, float rTop, int segs,
                                         Color colBot, Color colTop, bool capTop, bool capBot)
        {
            Vector3 axis = topCenter - botCenter;
            if (axis.sqrMagnitude < 1e-8f) return;
            Vector3 up = axis.normalized;
            Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(refAxis, up).normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;

            var bot = new Vector3[segs];
            var top = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                bot[j] = botCenter + dir * rBot;
                top[j] = topCenter + dir * rTop;
            }

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatQuad(bot[j], top[j], top[jNext], bot[jNext], colBot, colTop, colTop, colBot);
                if (capTop)
                    b.AddFlatTriangle(topCenter, top[jNext], top[j], colTop, colTop, colTop);
                if (capBot)
                    b.AddFlatTriangle(botCenter, bot[j], bot[jNext], colBot, colBot, colBot);
            }
        }

        internal static void AddDiamondPuff(SceneryMeshBuilder b, Vector3 center, Vector3 radii,
                                            Color midCol, Color botCol, Color topCol)
        {
            const int segs = 4;
            Vector3 top = center + Vector3.up * radii.y;
            Vector3 bot = center - Vector3.up * radii.y;
            var ring = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + 0.4f;
                ring[j] = center + new Vector3(Mathf.Cos(a) * radii.x, 0f, Mathf.Sin(a) * radii.z);
            }
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatTriangle(top, ring[jNext], ring[j], topCol, midCol, midCol, normalUpBias: 0.45f);
                b.AddFlatTriangle(bot, ring[j], ring[jNext], botCol, midCol, midCol);
            }
        }

        internal static Color ScaleRgb(Color c, float mul)
        {
            return new Color(Mathf.Clamp01(c.r * mul), Mathf.Clamp01(c.g * mul), Mathf.Clamp01(c.b * mul), 1f);
        }
    }
}
