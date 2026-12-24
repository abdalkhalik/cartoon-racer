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
    /// (SunnyMeadow, Forest, Farm, Swamp) plus shared smooth stylized crown, conifer, palm and
    /// rounded-hedge geometry builders reused across the entire SceneryKit.
    /// All pieces use crown-centred smooth normals, soft top-to-bottom light-to-dark gradients,
    /// baked underside/interior AO and vertex-alpha wind sway (&lt; 0.94 on leaves, 1.0 on trunks).
    /// Never touches <see cref="UnityEngine.Random"/>.
    /// </summary>
    public static class FoliageMeshes
    {
        public const float HedgeBayLength = 4.5f;
        public const float MeadowHedgeBayLength = 9.0f;

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static readonly Vector3 CrownSunDir = new Vector3(0.45f, 0.72f, 0.52f).normalized;

        // Cached unit-sphere topologies (zero pole pinching, uniform equilateral triangles).
        static Vector3[] _ico0Verts;
        static int[]     _ico0Tris;
        static Vector3[] _ico1Verts;
        static int[]     _ico1Tris;
        static Vector3[] _oct1Verts;
        static int[]     _oct1Tris;

        public static void ClearCache()
        {
            Cache.Clear();
            RealPlants.ClearCache();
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
                mesh.name = "Foliage_" + cacheKey;
                Cache[cacheKey] = mesh;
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
            if (LightWorldHelper.IsLight)
                return GetOrCreate("LightBroadleaf_" + species + "_" + v, () => BuildLightBroadleafTree(species, v));
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Broadleaf_" + species + "_" + v, () => RealPlants.BuildBroadleafTree(species, v));
            return GetOrCreate("Broadleaf_" + species + "_" + v, () => BuildBroadleafTree(species, v));
        }

        public static Mesh ConiferTree(bool tall, int variant)
        {
            int v = Mod(variant, 3);
            if (LightWorldHelper.IsLight)
                return ForestFarTree(true, v);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate((tall ? "ConiferTall_" : "ConiferShort_") + v, () => RealPlants.BuildConiferTree(tall, v));
            return GetOrCreate((tall ? "ConiferTall_" : "ConiferShort_") + v, () => BuildConiferTree(tall, v));
        }

        public static Mesh ForestTallConifer(int variant)
        {
            int v = Mod(variant, 4);
            if (LightWorldHelper.IsLight)
                return ForestFarTree(true, v);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("ForestTallConifer_" + v, () => RealPlants.BuildForestTallConifer(v));
            return GetOrCreate("ForestTallConifer_" + v, () => BuildForestTallConifer(v));
        }

        public static Mesh ForestYoungConifer(int variant)
        {
            int v = Mod(variant, 3);
            if (LightWorldHelper.IsLight)
                return ForestFarTree(true, v);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("ForestYoungConifer_" + v, () => RealPlants.BuildForestYoungConifer(v));
            return GetOrCreate("ForestYoungConifer_" + v, () => BuildForestYoungConifer(v));
        }

        public static Mesh ForestCanopyConifer(int variant)
        {
            int v = Mod(variant, 3);
            if (LightWorldHelper.IsLight)
                return ForestFarTree(true, v);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("ForestCanopyConifer_" + v, () => RealPlants.BuildForestCanopyConifer(v));
            return GetOrCreate("ForestCanopyConifer_" + v, () => BuildForestCanopyConifer(v));
        }

        public static Mesh ForestCanopyBroadleaf(int variant)
        {
            int v = Mod(variant, 4);
            if (LightWorldHelper.IsLight)
                return ForestFarTree(false, v);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("ForestCanopyBroadleaf_" + v, () => RealPlants.BuildForestCanopyBroadleaf(v));
            return GetOrCreate("ForestCanopyBroadleaf_" + v, () => BuildForestCanopyBroadleaf(v));
        }

        public static Mesh ForestFarTree(bool conifer, int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate((conifer ? "ForestFarConifer_" : "ForestFarBroadleaf_") + v,
                    () => RealPlants.BuildForestFarTree(conifer, v));
            return GetOrCreate((conifer ? "ForestFarConifer_" : "ForestFarBroadleaf_") + v,
                () => BuildForestFarTree(conifer, v));
        }

        public static Mesh MeadowFarBroadleaf(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("MeadowFarBroadleaf_" + v, () => RealPlants.BuildMeadowFarBroadleaf(v));
            return GetOrCreate("MeadowFarBroadleaf_" + v, () => BuildMeadowFarBroadleaf(v));
        }

        public static Mesh GreenBush(int variant)
        {
            int v = Mod(variant, 4);
            if (LightWorldHelper.IsLight)
                return GetOrCreate("LightGreenBush_" + v, () => BuildLightBush(v, flowering: false));
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("GreenBush_" + v, () => RealPlants.BuildBush(v, flowering: false));
            return GetOrCreate("GreenBush_" + v, () => BuildGreenBush(v, flowering: false));
        }

        public static Mesh FloweringBush(int variant)
        {
            int v = Mod(variant, 3);
            if (LightWorldHelper.IsLight)
                return GetOrCreate("LightFloweringBush_" + v, () => BuildLightBush(v, flowering: true));
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("FloweringBush_" + v, () => RealPlants.BuildBush(v, flowering: true));
            return GetOrCreate("FloweringBush_" + v, () => BuildGreenBush(v, flowering: true));
        }

        public static Mesh TrimmedHedgeSegment(int variant)
        {
            int v = Mod(variant, 3);
            if (LightWorldHelper.IsLight)
                return GetOrCreate("LightTrimmedHedge_" + v, () => BuildTrimmedHedgeSegment(v, light: true));
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("TrimmedHedge_" + v, () => RealPlants.BuildTrimmedHedgeSegment(v));
            return GetOrCreate("TrimmedHedge_" + v, () => BuildTrimmedHedgeSegment(v, light: false));
        }

        public static Mesh TrimmedHedgeEndCap()
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("TrimmedHedgeEndCap", RealPlants.BuildTrimmedHedgeEndCap);
            return GetOrCreate("TrimmedHedgeEndCap", BuildTrimmedHedgeEndCap);
        }

        public static Mesh MeadowHedgerowBay(int variant)
        {
            int v = Mod(variant, 3);
            if (LightWorldHelper.IsLight)
                return GetOrCreate("LightMeadowHedgerow_" + v, () => BuildMeadowHedgerowBay(v, light: true));
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("MeadowHedgerow_" + v, () => RealPlants.BuildMeadowHedgerowBay(v));
            return GetOrCreate("MeadowHedgerow_" + v, () => BuildMeadowHedgerowBay(v, light: false));
        }

        /// <summary>
        /// Real leaf-card ground tuft (kind = card 7..14: Grass, LongGrass, DryGrass, Fern, BroadWeed,
        /// Flowers, Reeds, Grain; at most 12 vertices per tuft). Falls back to classic grass when real surfaces are off.
        /// </summary>
        public static Mesh GrassTuft(int kind, int seed)
        {
            int k = Mathf.Clamp(kind, RealPlants.CardGrass, RealPlants.CardGrain);
            int v = Mod(seed, 6);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("GrassTuft_" + k + "_" + v,
                    () => RealPlants.BuildGrassTuftCard(k, 74000 + k * 977 + v * 131, Color.white));
            return GreenGrassTuft(Mod(seed, 3), k == RealPlants.CardDryGrass ? 2 : 0);
        }

        /// <summary>paletteId: 0 = Meadow/Farm lush green, 1 = Forest dark moss, 2 = Swamp olive sedge.</summary>
        public static Mesh GreenGrassTuft(int variant, int paletteId)
        {
            int v = Mod(variant, 3);
            int p = Mod(paletteId, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("GreenGrass_" + p + "_" + v, () => RealPlants.BuildGreenGrassTuft(v, p));
            return GetOrCreate("GreenGrass_" + p + "_" + v, () => BuildGreenGrassTuft(v, p));
        }

        /// <summary>variant: 0 = yellow buttercups, 1 = white daisies, 2 = purple clover, 3 = mixed.</summary>
        public static Mesh WildflowerClump(int variant)
        {
            int v = Mod(variant, 4);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Wildflower_" + v, () => RealPlants.BuildWildflowerClump(v));
            return GetOrCreate("Wildflower_" + v, () => BuildWildflowerClump(v));
        }

        public static Mesh Fern(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Fern_" + v, () => RealPlants.BuildFern(v, giant: false));
            return GetOrCreate("Fern_" + v, () => BuildFern(v));
        }

        public static Mesh MushroomCluster(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Mushroom_" + v, () => RealPlants.BuildMushroomCluster(v));
            return GetOrCreate("Mushroom_" + v, () => BuildMushroomCluster(v));
        }

        public static Mesh ReedsAndCattails(int variant)
        {
            int v = Mod(variant, 3);
            if (SceneryMeshBuilder.BakeSurfaces)
                return GetOrCreate("Reeds_" + v, () => RealPlants.BuildReedsAndCattails(v));
            return GetOrCreate("Reeds_" + v, () => BuildReedsAndCattails(v));
        }

        // =====================================================================================
        //  1. BROADLEAF TREES — smooth trunk/branches + 9 varied-size icosphere crown clusters
        //     4 species looks: Round Oak, Tall Poplar, Spreading Plane, Pink/White Blossom
        //     Budget: 800-832 tris (strictly <= 900); every crown triangle ~0.14% of crown (<< 4%)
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

            // ---- A. Smooth tapered curved trunk with flared root collar sunk -0.50 m (alpha = 1 -> zero sway) ----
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
            AddSmoothTaperedLimb(b, trunkPts, trunkRads, segs: 6, barkLight, barkDark, seed,
                shadeTopUnderCanopy: true, capTip: false); // 48 tris

            // ---- B. 2-3 smooth branches splitting outward into the canopy (alpha = 1 -> zero sway) ----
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
                AddSmoothTaperedLimb(b, new[] { p0, p1, p2 }, new[] { r0, r0 * 0.62f, r0 * 0.28f },
                    segs: 4, barkLight, barkDark, seed + 100 + br * 37,
                    shadeTopUnderCanopy: true, capTip: false); // 16 tris each
            }

            // ---- C. Smooth overlapping varied-size icosphere crown clusters (crown-centred blended normals) ----
            Vector3 canopyCenter = forkPos + Vector3.up * (species == BroadleafSpecies.Poplar ? 4.4f : 2.85f);
            float canopyMinY = forkPos.y + 0.35f;
            float canopyMaxY = canopyCenter.y + (species == BroadleafSpecies.Poplar ? 5.8f : 3.7f);

            if (species == BroadleafSpecies.Poplar)
            {
                // Tall slender flame crown: 9 varied-size UnitIco1 (80-tri) + 1 spire tip UnitOct1 (32-tri) = 752 crown + 80 wood = 832 tris!
                float[] yOffs = { 0.72f, 1.85f, 3.05f, 4.25f, 5.45f, 6.60f, 7.65f, 8.65f, 9.45f };
                float[] rXZs  = { 1.44f, 2.02f, 2.12f, 1.94f, 1.82f, 1.56f, 1.32f, 1.06f, 0.78f };
                float[] rYs   = { 1.24f, 1.58f, 1.68f, 1.55f, 1.48f, 1.36f, 1.24f, 1.12f, 0.96f };
                float popMaxY = forkPos.y + 10.9f;
                Vector3 popCenter = forkPos + Vector3.up * 5.0f;
                Vector3 popRadii = new Vector3(2.4f, 5.4f, 2.4f);

                for (int l = 0; l < yOffs.Length; l++)
                {
                    float a = l * 2.15f + variant * 1.1f;
                    float lat = (l == 0 || l == yOffs.Length - 1) ? 0.14f : SceneryNoise.Range(rng, 0.28f, 0.64f);
                    Vector3 cPos = forkPos + new Vector3(Mathf.Cos(a) * lat, yOffs[l], Mathf.Sin(a) * lat);
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.03f, rng);
                    AddSmoothCrownLobe(b, cPos,
                        new Vector3(rXZs[l], rYs[l], rXZs[l] * SceneryNoise.Range(rng, 0.88f, 1.14f)),
                        highDetail: true, scallopAmp: 0.14f, seed: seed + 500 + l * 61,
                        popCenter, popRadii, canopyMinY, popMaxY,
                        swayMinY: forkPos.y, swayMaxY: popMaxY, maxSwayWeight: 0.90f,
                        leafDark, lMid, leafSun);
                }

                // Soft sunlit upper spire puff (32 tris).
                AddSmoothCrownLobe(b, forkPos + new Vector3(0.08f, 10.18f, -0.06f), new Vector3(0.58f, 0.76f, 0.56f),
                    highDetail: false, scallopAmp: 0.12f, seed: seed + 999,
                    popCenter, popRadii, canopyMinY, popMaxY,
                    swayMinY: forkPos.y, swayMaxY: popMaxY, maxSwayWeight: 0.95f,
                    leafDark, leafMid, leafSun);
            }
            else if (species == BroadleafSpecies.Plane)
            {
                // Broad spreading plane crown: 1 central dome + 6 varied-size outer bough puffs + 2 sunlit upper pillows
                // 9 x 80 = 720 crown + 96 wood = 816 tris (<= 900)!
                Vector3 crownRadii = new Vector3(5.2f, 3.3f, 5.2f);
                Color crownMid = SceneryNoise.JitterColor(leafMid, 0.025f, rng);
                AddSmoothCrownLobe(b, canopyCenter + Vector3.up * 0.85f, new Vector3(2.95f, 1.85f, 2.85f),
                    highDetail: true, scallopAmp: 0.15f, seed: seed + 500,
                    canopyCenter, crownRadii, canopyMinY, canopyMaxY,
                    swayMinY: forkPos.y, swayMaxY: canopyMaxY, maxSwayWeight: 0.84f,
                    leafDark, crownMid, leafSun);

                const int outerLobes = 6;
                for (int l = 0; l < outerLobes; l++)
                {
                    float a = (l / (float)outerLobes) * (Mathf.PI * 2f) + variant * 0.55f + SceneryNoise.Range(rng, -0.24f, 0.24f);
                    float sizeTier = (l % 2 == 0) ? 1.08f : 0.84f;
                    float dist = SceneryNoise.Range(rng, 2.05f, 3.15f);
                    float yOff = SceneryNoise.Range(rng, -0.52f, 0.68f);
                    Vector3 pos = canopyCenter + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                    Vector3 rad = new Vector3(
                        SceneryNoise.Range(rng, 1.75f, 2.45f) * sizeTier,
                        SceneryNoise.Range(rng, 1.15f, 1.56f) * sizeTier,
                        SceneryNoise.Range(rng, 1.68f, 2.38f) * sizeTier);
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.035f, rng);
                    AddSmoothCrownLobe(b, pos, rad, highDetail: true, scallopAmp: 0.16f, seed: seed + 600 + l * 67,
                        canopyCenter, crownRadii, canopyMinY, canopyMaxY,
                        swayMinY: forkPos.y, swayMaxY: canopyMaxY, maxSwayWeight: 0.88f,
                        leafDark, lMid, leafSun);
                }

                for (int u = 0; u < 2; u++)
                {
                    float ua = variant * 1.1f + u * Mathf.PI + SceneryNoise.Range(rng, -0.50f, 0.50f);
                    float uScale = u == 0 ? 1.06f : 0.86f;
                    Vector3 uPos = canopyCenter + new Vector3(Mathf.Cos(ua) * 1.60f, SceneryNoise.Range(rng, 1.25f, 1.72f), Mathf.Sin(ua) * 1.60f);
                    Vector3 uRad = new Vector3(1.92f * uScale, 1.25f * uScale, 1.84f * uScale);
                    AddSmoothCrownLobe(b, uPos, uRad, highDetail: true, scallopAmp: 0.14f, seed: seed + 900 + u * 53,
                        canopyCenter, crownRadii, canopyMinY, canopyMaxY,
                        swayMinY: forkPos.y, swayMaxY: canopyMaxY, maxSwayWeight: 0.92f,
                        leafDark, leafMid, leafSun);
                }
            }
            else if (species == BroadleafSpecies.Blossom)
            {
                // Airy billowing pink/white orchard blossom cloud: 1 main dome + 5 varied outer lumps + 3 upper clouds
                // 9 x 80 = 720 crown + 80/96 wood = 800/816 tris (<= 900)!
                Vector3 cMain = forkPos + Vector3.up * 2.55f;
                float bMaxY = cMain.y + 3.25f;
                Vector3 crownRadii = new Vector3(4.0f, 3.2f, 4.0f);

                AddSmoothCrownLobe(b, cMain + Vector3.up * 0.68f, new Vector3(2.35f, 1.82f, 2.24f),
                    highDetail: true, scallopAmp: 0.15f, seed: seed + 500,
                    cMain, crownRadii, canopyMinY, bMaxY,
                    swayMinY: forkPos.y, swayMaxY: bMaxY, maxSwayWeight: 0.86f,
                    leafDark, leafMid, leafSun);

                const int outerLobes = 5;
                for (int l = 0; l < outerLobes; l++)
                {
                    float a = (l / (float)outerLobes) * (Mathf.PI * 2f) + variant * 0.7f + SceneryNoise.Range(rng, -0.28f, 0.28f);
                    float sizeTier = (l % 2 == 0) ? 1.10f : 0.84f;
                    float dist = SceneryNoise.Range(rng, 1.40f, 2.25f);
                    float yOff = SceneryNoise.Range(rng, -0.45f, 0.65f);
                    Vector3 pos = cMain + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                    Vector3 rad = new Vector3(
                        SceneryNoise.Range(rng, 1.42f, 1.94f) * sizeTier,
                        SceneryNoise.Range(rng, 1.16f, 1.56f) * sizeTier,
                        SceneryNoise.Range(rng, 1.38f, 1.88f) * sizeTier);
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.025f, rng);
                    AddSmoothCrownLobe(b, pos, rad, highDetail: true, scallopAmp: 0.16f, seed: seed + 600 + l * 59,
                        cMain, crownRadii, canopyMinY, bMaxY,
                        swayMinY: forkPos.y, swayMaxY: bMaxY, maxSwayWeight: 0.90f,
                        leafDark, lMid, leafSun);
                }

                for (int u = 0; u < 3; u++)
                {
                    float ua = variant * 0.9f + u * (Mathf.PI * 2f / 3f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                    float uScale = u == 0 ? 1.08f : (u == 1 ? 0.92f : 0.78f);
                    Vector3 uPos = cMain + new Vector3(Mathf.Cos(ua) * 1.25f, SceneryNoise.Range(rng, 1.05f, 1.65f), Mathf.Sin(ua) * 1.25f);
                    Vector3 uRad = new Vector3(1.52f * uScale, 1.18f * uScale, 1.46f * uScale);
                    AddSmoothCrownLobe(b, uPos, uRad, highDetail: true, scallopAmp: 0.15f, seed: seed + 900 + u * 47,
                        cMain, crownRadii, canopyMinY, bMaxY,
                        swayMinY: forkPos.y, swayMaxY: bMaxY, maxSwayWeight: 0.94f,
                        leafDark, leafMid, leafSun);
                }
            }
            else
            {
                // Round Oak: full chunky rounded crown with varied cluster sizes and gently uneven outline
                // 1 central dome + 5 varied outer puffs + 3 asymmetric upper sunlit domes = 9 x 80 = 720 crown + 80/96 wood = 800/816 tris!
                float oakMaxY = canopyMaxY + 0.60f;
                Vector3 crownRadii = new Vector3(4.5f, 3.7f, 4.5f);

                AddSmoothCrownLobe(b, canopyCenter + Vector3.up * 1.05f, new Vector3(2.58f, 2.15f, 2.48f),
                    highDetail: true, scallopAmp: 0.15f, seed: seed + 500,
                    canopyCenter, crownRadii, canopyMinY, oakMaxY,
                    swayMinY: forkPos.y, swayMaxY: oakMaxY, maxSwayWeight: 0.85f,
                    leafDark, leafMid, leafSun);

                const int outerLobes = 5;
                for (int l = 0; l < outerLobes; l++)
                {
                    float a = (l / (float)outerLobes) * (Mathf.PI * 2f) + variant * 0.6f + SceneryNoise.Range(rng, -0.26f, 0.26f);
                    float sizeTier = (l % 2 == 0) ? 1.10f : 0.84f;
                    float dist = SceneryNoise.Range(rng, 1.65f, 2.55f);
                    float yOff = SceneryNoise.Range(rng, -0.58f, 0.68f);
                    Vector3 pos = canopyCenter + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                    Vector3 rad = new Vector3(
                        SceneryNoise.Range(rng, 1.62f, 2.18f) * sizeTier,
                        SceneryNoise.Range(rng, 1.32f, 1.82f) * sizeTier,
                        SceneryNoise.Range(rng, 1.56f, 2.12f) * sizeTier);
                    Color lMid = SceneryNoise.JitterColor(leafMid, 0.035f, rng);
                    AddSmoothCrownLobe(b, pos, rad, highDetail: true, scallopAmp: 0.16f, seed: seed + 600 + l * 71,
                        canopyCenter, crownRadii, canopyMinY, oakMaxY,
                        swayMinY: forkPos.y, swayMaxY: oakMaxY, maxSwayWeight: 0.88f,
                        leafDark, lMid, leafSun);
                }

                for (int u = 0; u < 3; u++)
                {
                    float ua = variant * 1.2f + u * (Mathf.PI * 2f / 3f) + SceneryNoise.Range(rng, -0.38f, 0.38f);
                    float uScale = u == 0 ? 1.08f : (u == 1 ? 0.90f : 0.76f);
                    Vector3 uPos = canopyCenter + new Vector3(Mathf.Cos(ua) * 1.42f, SceneryNoise.Range(rng, 1.20f, 1.92f), Mathf.Sin(ua) * 1.42f);
                    Vector3 uRad = new Vector3(1.68f * uScale, 1.36f * uScale, 1.62f * uScale);
                    AddSmoothCrownLobe(b, uPos, uRad, highDetail: true, scallopAmp: 0.15f, seed: seed + 900 + u * 61,
                        canopyCenter, crownRadii, canopyMinY, oakMaxY,
                        swayMinY: forkPos.y, swayMaxY: oakMaxY, maxSwayWeight: 0.92f,
                        leafDark, leafMid, leafSun);
                }
            }

            return b.ToMesh("Broadleaf_" + species + "_" + variant);
        }

        // =====================================================================================
        //  2. CONIFER TREES — smooth trunk + plush rounded drooping bough skirts (tall & short)
        //     Tall: 520 / 616 tris (<= 900); Short: 276 / 360 tris (<= 900)
        // =====================================================================================

        static Mesh BuildConiferTree(bool tall, int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = (tall ? 54000 : 55000) + variant * 409;

            float totalH = tall
                ? (variant == 0 ? 13.5f : (variant == 1 ? 15.2f : 11.8f))
                : (variant == 0 ? 6.8f : (variant == 1 ? 8.0f : 5.8f));
            float baseCanopyY = tall ? totalH * 0.17f : totalH * 0.15f;
            float maxRadius = tall
                ? (variant == 1 ? 3.25f : 2.95f)
                : (variant == 1 ? 2.45f : 2.15f);
            int tierCount = tall ? (variant == 1 ? 6 : 5) : (variant == 2 ? 3 : 4);

            Color barkDark  = new Color(0.18f, 0.11f, 0.08f);
            Color barkLight = new Color(0.35f, 0.22f, 0.15f);

            Color deepPine = variant == 1
                ? new Color(0.06f, 0.17f, 0.13f)
                : new Color(0.07f, 0.19f, 0.10f);
            Color midPine = variant == 1
                ? new Color(0.11f, 0.28f, 0.19f)
                : (variant == 2 ? new Color(0.15f, 0.33f, 0.15f) : new Color(0.12f, 0.30f, 0.14f));
            Color tipPine = variant == 1
                ? new Color(0.22f, 0.44f, 0.27f)
                : new Color(0.27f, 0.48f, 0.21f);

            float trunkTopY = totalH * 0.85f;
            float trunkR = tall ? 0.38f : 0.26f;
            var trunkPts = new[]
            {
                new Vector3(0f, -0.50f, 0f),
                new Vector3(0f, baseCanopyY * 0.5f, 0f),
                new Vector3(0f, trunkTopY, 0f)
            };
            var trunkRads = new[] { trunkR * 1.45f, trunkR * 0.92f, trunkR * 0.22f };
            AddSmoothTaperedLimb(b, trunkPts, trunkRads, segs: 6, barkLight, barkDark, seed,
                shadeTopUnderCanopy: true, capTip: false);

            int spokes = tall ? 16 : 14;
            float canopySpan = totalH - baseCanopyY;
            Vector3 crownCenter = new Vector3(0f, baseCanopyY + canopySpan * 0.42f, 0f);
            Vector3 crownRadii = new Vector3(maxRadius, canopySpan * 0.58f, maxRadius);

            for (int t = 0; t < tierCount; t++)
            {
                float uBot = t / (float)tierCount;
                float uTop = (t + 1.38f) / tierCount;
                if (t == tierCount - 1) uTop = 1.0f;

                float yBot = baseCanopyY + uBot * canopySpan * 0.86f;
                float yTop = baseCanopyY + Mathf.Min(1.0f, uTop) * canopySpan;
                float tierR = maxRadius * Mathf.Pow(1f - uBot * 0.82f, 0.88f);
                float topR = (t == tierCount - 1) ? 0.04f : tierR * 0.28f;
                float rotOff = t * 0.62f + variant * 0.9f;

                Color tierMid = Color.Lerp(midPine, tipPine, uBot * 0.26f);
                Color tierTip = Color.Lerp(tipPine, new Color(0.34f, 0.54f, 0.25f), uBot * 0.32f);
                Color underCol = Palette.Darker(deepPine, 0.20f);

                bool closeUnder = tall ? (t <= 1) : (t == 0);
                float droopDepth = (tall ? 0.56f : 0.40f) * (1f - uBot * 0.52f);

                AddSmoothConiferTier(b, Vector3.zero, crownCenter, crownRadii, yBot, yTop,
                    tierR, topR, spokes, isTopSpire: t == tierCount - 1,
                    curvedTwoRing: true, roundedLip: true, closeUnder: closeUnder,
                    droopDepth, rotOff, seed, t,
                    canopyMinY: baseCanopyY, canopyMaxY: totalH,
                    swayMinY: baseCanopyY * 0.8f, swayMaxY: totalH, maxSwayWeight: tall ? 0.86f : 0.72f,
                    deepPine, tierMid, tierTip, underCol);
            }

            return b.ToMesh((tall ? "ConiferTall_" : "ConiferShort_") + variant);
        }

        // =====================================================================================
        //  2B. LAYERED FOREST & FAR LOD TREES
        //      Near tall conifer: 516/612 tris (<= 900); Young: 226/298 tris (<= 900)
        //      Mid canopy: Conifer 250 tris, Broadleaf 346 tris (<= 900)
        //      Far LOD: Conifer 143 tris, Broadleaf 152 tris, MeadowFar 152 tris (<= 160)
        // =====================================================================================

        static Mesh BuildForestTallConifer(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 55600 + variant * 433;

            float totalH = variant == 0 ? 16.5f : (variant == 1 ? 20.5f : (variant == 2 ? 18.2f : 23.2f));
            float baseCanopyY = totalH * (variant == 3 ? 0.28f : 0.24f);
            float maxRadius = variant == 3 ? 4.35f : (variant == 1 ? 4.05f : 3.65f);
            int tierCount = variant == 3 ? 6 : 5;

            Color barkDark  = new Color(0.16f, 0.10f, 0.07f);
            Color barkLight = variant == 2 ? new Color(0.32f, 0.22f, 0.15f) : new Color(0.37f, 0.23f, 0.14f);

            Color deepPine, midPine, tipPine;
            if (variant == 1)
            {
                deepPine = new Color(0.05f, 0.15f, 0.12f);
                midPine  = new Color(0.10f, 0.25f, 0.18f);
                tipPine  = new Color(0.20f, 0.40f, 0.26f);
            }
            else if (variant == 2)
            {
                deepPine = new Color(0.06f, 0.16f, 0.08f);
                midPine  = new Color(0.13f, 0.29f, 0.13f);
                tipPine  = new Color(0.26f, 0.45f, 0.19f);
            }
            else
            {
                deepPine = new Color(0.05f, 0.16f, 0.09f);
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
            AddSmoothTaperedLimb(b, trunkPts, trunkRads, segs: 6, barkLight, barkDark, seed,
                shadeTopUnderCanopy: true, capTip: false);

            const int spokes = 16;
            float canopySpan = totalH - baseCanopyY;
            Vector3 crownCenter = new Vector3(leanX * 0.75f, baseCanopyY + canopySpan * 0.42f, leanZ * 0.75f);
            Vector3 crownRadii = new Vector3(maxRadius, canopySpan * 0.58f, maxRadius);

            for (int t = 0; t < tierCount; t++)
            {
                float uBot = t / (float)tierCount;
                float uTop = (t + 1.38f) / tierCount;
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

                float droopDepth = 0.76f * (1f - uBot * 0.48f);

                AddSmoothConiferTier(b, new Vector3(cx, 0f, cz), crownCenter, crownRadii, yBot, yTop,
                    tierR, topR, spokes, isTopSpire: t == tierCount - 1,
                    curvedTwoRing: true, roundedLip: true, closeUnder: t == 0,
                    droopDepth, rotOff, seed, t,
                    canopyMinY: baseCanopyY, canopyMaxY: totalH,
                    swayMinY: baseCanopyY * 0.85f, swayMaxY: totalH, maxSwayWeight: 0.90f,
                    deepPine, tierMid, tierTip, underCol);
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

            AddSmoothCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0f, totalH * 0.72f, 0f),
                0.18f, 0.06f, segs: 5, barkDark, barkLight, capTop: false, capBot: false);

            const int spokes = 12;
            float canopySpan = totalH - baseCanopyY;
            Vector3 crownCenter = new Vector3(0f, baseCanopyY + canopySpan * 0.42f, 0f);
            Vector3 crownRadii = new Vector3(maxRadius, canopySpan * 0.58f, maxRadius);

            for (int t = 0; t < tierCount; t++)
            {
                float uBot = t / (float)tierCount;
                float uTop = (t + 1.36f) / tierCount;
                if (t == tierCount - 1) uTop = 1.0f;

                float yBot = baseCanopyY + uBot * canopySpan * 0.85f;
                float yTop = baseCanopyY + Mathf.Min(1.0f, uTop) * canopySpan;
                float tierR = maxRadius * Mathf.Pow(1f - uBot * 0.82f, 0.85f);
                float topR = (t == tierCount - 1) ? 0.03f : tierR * 0.26f;
                float rotOff = t * 0.72f + variant;

                AddSmoothConiferTier(b, Vector3.zero, crownCenter, crownRadii, yBot, yTop,
                    tierR, topR, spokes, isTopSpire: t == tierCount - 1,
                    curvedTwoRing: true, roundedLip: true, closeUnder: t == 0,
                    droopDepth: 0.30f * (1f - uBot * 0.45f), rotOff, seed, t,
                    canopyMinY: baseCanopyY, canopyMaxY: totalH,
                    swayMinY: baseCanopyY * 0.7f, swayMaxY: totalH, maxSwayWeight: 0.68f,
                    deepPine, midPine, tipPine, Palette.Darker(deepPine, 0.18f));
            }

            return b.ToMesh("ForestYoungConifer_" + variant);
        }

        static Mesh BuildForestCanopyConifer(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 55950 + variant * 379;

            // Midground chunked woodland conifer (250 tris <= 900) with smooth rounded drooping bough edges.
            float totalH = variant == 0 ? 16.5f : (variant == 1 ? 20.5f : 14.5f);
            float baseCanopyY = totalH * 0.24f;
            float maxRadius = variant == 1 ? 4.80f : 4.40f;
            const int tierCount = 4;
            const int spokes = 10;

            Color barkDark  = new Color(0.16f, 0.10f, 0.07f);
            Color barkLight = new Color(0.32f, 0.21f, 0.13f);
            Color deepPine  = variant == 1 ? new Color(0.05f, 0.15f, 0.12f) : new Color(0.05f, 0.16f, 0.08f);
            Color midPine   = variant == 1 ? new Color(0.10f, 0.26f, 0.18f) : new Color(0.12f, 0.29f, 0.13f);
            Color tipPine   = variant == 1 ? new Color(0.21f, 0.41f, 0.26f) : new Color(0.25f, 0.45f, 0.19f);

            AddSmoothCylinder(b, new Vector3(0f, -0.80f, 0f), new Vector3(0f, totalH * 0.70f, 0f),
                0.48f, 0.16f, segs: 5, barkDark, barkLight, capTop: false, capBot: false);

            float canopySpan = totalH - baseCanopyY;
            Vector3 crownCenter = new Vector3(0f, baseCanopyY + canopySpan * 0.42f, 0f);
            Vector3 crownRadii = new Vector3(maxRadius, canopySpan * 0.58f, maxRadius);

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

                AddSmoothConiferTier(b, Vector3.zero, crownCenter, crownRadii, yBot, yTop,
                    tierR, topR, spokes, isTopSpire: t == tierCount - 1,
                    curvedTwoRing: true, roundedLip: true, closeUnder: t == 0,
                    droopDepth: 0.62f * (1f - uBot * 0.45f), rotOff, seed, t,
                    canopyMinY: baseCanopyY, canopyMaxY: totalH,
                    swayMinY: baseCanopyY * 0.85f, swayMaxY: totalH, maxSwayWeight: 0.76f,
                    deepPine, midPine, tierTip, Palette.Darker(deepPine, 0.18f));
            }

            return b.ToMesh("ForestCanopyConifer_" + variant);
        }

        static Mesh BuildForestCanopyBroadleaf(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 56100 + variant * 421;
            var rng = new System.Random(seed);

            // Midground chunked tall woodland Oak & Plane (346 tris <= 900):
            // smooth trunk (10) + 3 UnitIco1 (240) + 3 varied UnitOct1 (96) = 346 tris!
            Color barkDark  = new Color(0.20f, 0.14f, 0.10f);
            Color barkLight = variant >= 2 ? new Color(0.46f, 0.42f, 0.33f) : new Color(0.38f, 0.28f, 0.18f);

            Color leafDark, leafMid, leafSun;
            if (variant == 3)
            {
                leafDark = new Color(0.14f, 0.24f, 0.08f);
                leafMid  = new Color(0.29f, 0.44f, 0.15f);
                leafSun  = new Color(0.47f, 0.57f, 0.21f);
            }
            else if (variant == 2)
            {
                leafDark = new Color(0.09f, 0.21f, 0.08f);
                leafMid  = new Color(0.20f, 0.38f, 0.14f);
                leafSun  = new Color(0.36f, 0.52f, 0.20f);
            }
            else
            {
                leafDark = new Color(0.08f, 0.19f, 0.07f);
                leafMid  = variant == 1 ? new Color(0.16f, 0.33f, 0.12f) : new Color(0.19f, 0.37f, 0.13f);
                leafSun  = new Color(0.34f, 0.49f, 0.19f);
            }

            float trunkH = 5.4f + variant * 0.55f;
            AddSmoothCylinder(b, new Vector3(0f, -0.80f, 0f), new Vector3(0f, trunkH + 1.6f, 0f),
                0.56f, 0.26f, segs: 5, barkDark, barkLight, capTop: false, capBot: false);

            Vector3 cBase = new Vector3(0f, trunkH + 3.2f, 0f);
            Vector3 cRadii = new Vector3(6.0f, 4.6f, 6.0f);
            float minY = trunkH + 0.4f;
            float maxY = cBase.y + 4.9f;

            // Main grand central dome (UnitIco1, 80 tris).
            AddSmoothCrownLobe(b, cBase + Vector3.up * 1.45f, new Vector3(3.95f, 3.05f, 3.80f),
                highDetail: true, scallopAmp: 0.15f, seed: seed + 100,
                cBase, cRadii, minY, maxY,
                swayMinY: trunkH, swayMaxY: maxY, maxSwayWeight: 0.78f,
                leafDark, leafMid, leafSun);

            // 5 asymmetric varied-size surrounding & upper bough clusters (2 UnitIco1 + 3 UnitOct1).
            for (int l = 0; l < 5; l++)
            {
                float a = (l / 5f) * (Mathf.PI * 2f) + variant * 0.85f + SceneryNoise.Range(rng, -0.24f, 0.24f);
                bool big = l < 2;
                float dist = big ? SceneryNoise.Range(rng, 2.45f, 3.35f) : SceneryNoise.Range(rng, 2.10f, 3.10f);
                float yOff = big ? SceneryNoise.Range(rng, -0.40f, 0.85f) : SceneryNoise.Range(rng, 0.20f, 1.85f);
                Vector3 lp = cBase + new Vector3(Mathf.Cos(a) * dist, yOff, Mathf.Sin(a) * dist);
                Vector3 rad = big
                    ? new Vector3(SceneryNoise.Range(rng, 2.95f, 3.55f), SceneryNoise.Range(rng, 2.15f, 2.65f), SceneryNoise.Range(rng, 2.85f, 3.45f))
                    : new Vector3(SceneryNoise.Range(rng, 2.25f, 2.85f), SceneryNoise.Range(rng, 1.75f, 2.25f), SceneryNoise.Range(rng, 2.20f, 2.75f));

                AddSmoothCrownLobe(b, lp, rad, highDetail: big, scallopAmp: 0.16f, seed: seed + 200 + l * 61,
                    cBase, cRadii, minY, maxY,
                    swayMinY: trunkH, swayMaxY: maxY, maxSwayWeight: 0.82f,
                    leafDark, SceneryNoise.JitterColor(leafMid, 0.03f, rng), leafSun);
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
                // Far conifer (143 tris <= 160): smooth 4-sided trunk (8) + 4 curved 2-ring smooth 9-spoke skirts (135).
                float totalH = variant == 0 ? 17.5f : (variant == 1 ? 21.5f : 15.5f);
                float baseY = totalH * 0.20f;
                float maxR = variant == 1 ? 5.4f : 4.8f;

                Color deepC = variant == 1 ? new Color(0.06f, 0.16f, 0.13f) : new Color(0.06f, 0.17f, 0.09f);
                Color midC  = variant == 1 ? new Color(0.11f, 0.26f, 0.18f) : new Color(0.12f, 0.29f, 0.13f);
                Color tipC  = variant == 1 ? new Color(0.21f, 0.40f, 0.26f) : new Color(0.24f, 0.43f, 0.19f);

                AddSmoothCylinder(b, new Vector3(0f, -1.2f, 0f), new Vector3(0f, totalH * 0.65f, 0f),
                    0.55f, 0.22f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);

                const int tiers = 4;
                const int spokes = 9;
                float span = totalH - baseY;
                Vector3 crownCenter = new Vector3(0f, baseY + span * 0.42f, 0f);
                Vector3 crownRadii = new Vector3(maxR, span * 0.58f, maxR);

                for (int t = 0; t < tiers; t++)
                {
                    float u0 = t / (float)tiers;
                    float u1 = (t + 1.36f) / tiers;
                    if (t == tiers - 1) u1 = 1.0f;
                    float y0 = baseY + u0 * span * 0.84f;
                    float y1 = baseY + Mathf.Min(1.0f, u1) * span;
                    float r0 = maxR * Mathf.Pow(1f - u0 * 0.78f, 0.86f);
                    float r1 = t == tiers - 1 ? 0.06f : r0 * 0.30f;
                    float rot = t * 0.65f + variant;

                    AddSmoothConiferTier(b, Vector3.zero, crownCenter, crownRadii, y0, y1,
                        r0, r1, spokes, isTopSpire: t == tiers - 1,
                        curvedTwoRing: true, roundedLip: false, closeUnder: false,
                        droopDepth: 0.48f * (1f - u0 * 0.48f), rot, seed, t,
                        canopyMinY: baseY, canopyMaxY: totalH,
                        swayMinY: baseY, swayMaxY: totalH, maxSwayWeight: 0.44f,
                        deepC, midC, tipC, deepC);
                }

                return b.ToMesh("ForestFarConifer_" + variant);
            }
            else
            {
                // Far broadleaf (152 tris <= 160): smooth trunk (8) + 1 central UnitIco1 (80) + 2 varied UnitOct1 (64)!
                Color leafDark = new Color(0.09f, 0.20f, 0.08f);
                Color leafMid  = variant == 2 ? new Color(0.26f, 0.41f, 0.15f) : new Color(0.18f, 0.36f, 0.13f);
                Color leafSun  = variant == 2 ? new Color(0.44f, 0.54f, 0.20f) : new Color(0.33f, 0.49f, 0.19f);

                AddSmoothCylinder(b, new Vector3(0f, -1.2f, 0f), new Vector3(0f, 7.2f, 0f),
                    0.58f, 0.28f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);

                Vector3 farCenter = new Vector3(0.4f, 10.2f, 0.2f);
                Vector3 farRadii = new Vector3(6.6f, 4.8f, 6.4f);

                AddSmoothCrownLobe(b, new Vector3(-0.3f, 10.9f, -0.2f), new Vector3(5.3f, 4.1f, 5.1f),
                    highDetail: true, scallopAmp: 0.15f, seed: seed + 17,
                    farCenter, farRadii, minY: 6.0f, maxY: 15.6f,
                    swayMinY: 5.8f, swayMaxY: 15.6f, maxSwayWeight: 0.44f,
                    leafDark, leafMid, leafSun);

                float a1 = variant * 1.7f + 0.5f;
                AddSmoothCrownLobe(b, new Vector3(Mathf.Cos(a1) * 3.1f, 8.9f, Mathf.Sin(a1) * 3.1f), new Vector3(3.8f, 2.8f, 3.6f),
                    highDetail: false, scallopAmp: 0.15f, seed: seed + 73,
                    farCenter, farRadii, minY: 5.8f, maxY: 15.2f,
                    swayMinY: 5.8f, swayMaxY: 15.6f, maxSwayWeight: 0.44f,
                    leafDark, leafMid, leafSun);

                float a2 = a1 + 2.4f;
                AddSmoothCrownLobe(b, new Vector3(Mathf.Cos(a2) * 2.4f, 11.4f, Mathf.Sin(a2) * 2.4f), new Vector3(3.2f, 2.5f, 3.1f),
                    highDetail: false, scallopAmp: 0.14f, seed: seed + 131,
                    farCenter, farRadii, minY: 5.8f, maxY: 15.6f,
                    swayMinY: 5.8f, swayMaxY: 15.6f, maxSwayWeight: 0.46f,
                    leafDark, leafMid, leafSun);

                return b.ToMesh("ForestFarBroadleaf_" + variant);
            }
        }

        static Mesh BuildMeadowFarBroadleaf(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 56600 + variant * 367;

            // Far meadow broadleaf (152 tris <= 160): smooth trunk (8) + 1 central UnitIco1 (80) + 2 varied UnitOct1 (64)!
            Color barkDark  = new Color(0.22f, 0.16f, 0.11f);
            Color barkLight = new Color(0.40f, 0.30f, 0.20f);
            Color leafDark, leafMid, leafSun;
            if (variant == 2)
            {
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

            AddSmoothCylinder(b, new Vector3(0f, -1.0f, 0f), new Vector3(0f, 5.2f, 0f),
                0.48f, 0.24f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);

            Vector3 farCenter = new Vector3(0.3f, 7.4f, 0.2f);
            Vector3 farRadii = new Vector3(5.0f, 3.8f, 4.8f);

            AddSmoothCrownLobe(b, new Vector3(-0.2f, 7.8f, -0.1f), new Vector3(3.9f, 3.1f, 3.7f),
                highDetail: true, scallopAmp: 0.15f, seed: seed + 19,
                farCenter, farRadii, minY: 4.1f, maxY: 11.6f,
                swayMinY: 4.0f, swayMaxY: 11.6f, maxSwayWeight: 0.44f,
                leafDark, leafMid, leafSun);

            float a1 = variant * 1.9f + 0.4f;
            AddSmoothCrownLobe(b, new Vector3(Mathf.Cos(a1) * 2.25f, 6.45f, Mathf.Sin(a1) * 2.25f), new Vector3(2.85f, 2.25f, 2.75f),
                highDetail: false, scallopAmp: 0.15f, seed: seed + 83,
                farCenter, farRadii, minY: 4.0f, maxY: 11.2f,
                swayMinY: 4.0f, swayMaxY: 11.6f, maxSwayWeight: 0.44f,
                leafDark, leafMid, leafSun);

            float a2 = a1 + 2.35f;
            AddSmoothCrownLobe(b, new Vector3(Mathf.Cos(a2) * 1.80f, 8.45f, Mathf.Sin(a2) * 1.80f), new Vector3(2.45f, 2.00f, 2.35f),
                highDetail: false, scallopAmp: 0.14f, seed: seed + 149,
                farCenter, farRadii, minY: 4.0f, maxY: 11.6f,
                swayMinY: 4.0f, swayMaxY: 11.6f, maxSwayWeight: 0.46f,
                leafDark, leafMid, leafSun);

            return b.ToMesh("MeadowFarBroadleaf_" + variant);
        }

        // =====================================================================================
        //  3. BUSHES, FLOWERING BUSHES & ROUNDED LUMPY HEDGES (never a box; hedge <= 220 tris)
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

            // 4-5 varied-size smooth overlapping icosphere lumps (320 / 352 tris; +140 for flowering blooms).
            int lobes = 4 + (variant & 1);
            var lobeCenters = new Vector3[lobes];
            var lobeRadii = new Vector3[lobes];
            Vector3 bushCenter = new Vector3(0f, 0.48f, 0f);
            Vector3 bushRadii = new Vector3(1.30f, 0.96f, 1.30f);

            for (int l = 0; l < lobes; l++)
            {
                bool center = l == 0;
                float a = center ? 0f : ((l - 1) / (float)(lobes - 1)) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                float dist = center ? 0f : SceneryNoise.Range(rng, 0.42f, 0.72f);
                float sizeVar = center ? 1.0f : ((l % 2 == 0) ? 1.06f : 0.84f);
                float rXZ = (center ? SceneryNoise.Range(rng, 0.68f, 0.84f) : SceneryNoise.Range(rng, 0.48f, 0.68f)) * sizeVar;
                float rY = rXZ * SceneryNoise.Range(rng, 0.66f, 0.86f);

                Vector3 pos = new Vector3(Mathf.Cos(a) * dist, rY * (center ? 0.68f : 0.54f), Mathf.Sin(a) * dist);
                Vector3 rad = new Vector3(rXZ, rY, rXZ * SceneryNoise.Range(rng, 0.90f, 1.12f));
                lobeCenters[l] = pos;
                lobeRadii[l] = rad;

                Color lCol = SceneryNoise.JitterColor(leafMid, 0.03f, rng);
                bool useIco1 = l < 4; // 4 x UnitIco1 (320) + optional 5th UnitOct1 (32) = 320 or 352 tris
                AddSmoothCrownLobe(b, pos, rad, highDetail: useIco1, scallopAmp: 0.16f, seed: seed + l * 47,
                    bushCenter, bushRadii, minY: -0.05f, maxY: 1.40f,
                    swayMinY: 0.08f, swayMaxY: 1.40f, maxSwayWeight: 0.52f,
                    leafDark, lCol, leafSun);
            }

            if (flowering)
            {
                Color bloomMid, bloomTop, bloomShd;
                if (variant == 0)
                {
                    bloomMid = new Color(0.92f, 0.48f, 0.64f);
                    bloomTop = new Color(0.99f, 0.78f, 0.86f);
                    bloomShd = new Color(0.64f, 0.26f, 0.40f);
                }
                else if (variant == 1)
                {
                    bloomMid = new Color(0.95f, 0.78f, 0.18f);
                    bloomTop = new Color(1.00f, 0.93f, 0.52f);
                    bloomShd = new Color(0.70f, 0.50f, 0.09f);
                }
                else
                {
                    bloomMid = new Color(0.78f, 0.66f, 0.92f);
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
                    float fSway = Mathf.Clamp01((fp.y - 0.08f) / 1.32f) * 0.52f;
                    AddSmoothBerryOrNut(b, fp, new Vector3(0.15f, 0.13f, 0.15f), bloomShd, bloomMid, bloomTop, fSway);
                }
            }

            return b.ToMesh((flowering ? "FloweringBush_" : "GreenBush_") + variant);
        }

        /// <summary>
        /// Lowest-poly smooth-crown broadleaf for Light tier (152 tris, preserving each species's silhouette and colours).
        /// </summary>
        static Mesh BuildLightBroadleafTree(BroadleafSpecies species, int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 51900 + (int)species * 977 + variant * 211;

            Color barkDark, barkLight, leafDark, leafMid, leafSun;
            float trunkH;
            Vector3 mainRad, off1Pos, off1Rad, off2Pos, off2Rad, crownCenter, crownRadii;

            switch (species)
            {
                case BroadleafSpecies.Poplar:
                    barkDark  = new Color(0.26f, 0.23f, 0.18f);
                    barkLight = new Color(0.49f, 0.44f, 0.36f);
                    leafDark  = new Color(0.11f, 0.25f, 0.10f);
                    leafMid   = variant == 1 ? new Color(0.22f, 0.43f, 0.17f) : new Color(0.26f, 0.47f, 0.18f);
                    leafSun   = new Color(0.42f, 0.59f, 0.23f);
                    trunkH = 4.0f + variant * 0.4f;
                    crownCenter = new Vector3(0f, trunkH + 4.4f, 0f);
                    crownRadii = new Vector3(2.4f, 5.2f, 2.4f);
                    mainRad = new Vector3(2.05f, 3.15f, 1.95f);
                    off1Pos = new Vector3(0.25f, trunkH + 1.85f, -0.20f);
                    off1Rad = new Vector3(1.85f, 2.10f, 1.80f);
                    off2Pos = new Vector3(-0.18f, trunkH + 7.25f, 0.15f);
                    off2Rad = new Vector3(1.30f, 2.25f, 1.25f);
                    break;

                case BroadleafSpecies.Plane:
                    barkDark  = new Color(0.30f, 0.27f, 0.21f);
                    barkLight = new Color(0.55f, 0.51f, 0.40f);
                    leafDark  = new Color(0.10f, 0.24f, 0.09f);
                    leafMid   = variant == 2 ? new Color(0.24f, 0.44f, 0.17f) : new Color(0.20f, 0.41f, 0.15f);
                    leafSun   = new Color(0.38f, 0.56f, 0.21f);
                    trunkH = 3.8f + variant * 0.3f;
                    crownCenter = new Vector3(0f, trunkH + 2.8f, 0f);
                    crownRadii = new Vector3(5.2f, 3.3f, 5.2f);
                    mainRad = new Vector3(3.85f, 2.55f, 3.65f);
                    off1Pos = new Vector3(2.25f, trunkH + 2.15f, 1.10f);
                    off1Rad = new Vector3(2.65f, 1.85f, 2.55f);
                    off2Pos = new Vector3(-2.10f, trunkH + 2.95f, -1.35f);
                    off2Rad = new Vector3(2.45f, 1.75f, 2.35f);
                    break;

                case BroadleafSpecies.Blossom:
                    barkDark  = new Color(0.20f, 0.13f, 0.10f);
                    barkLight = new Color(0.38f, 0.26f, 0.20f);
                    if (variant == 2)
                    {
                        leafDark = new Color(0.64f, 0.62f, 0.67f);
                        leafMid  = new Color(0.93f, 0.90f, 0.86f);
                        leafSun  = new Color(0.99f, 0.98f, 0.94f);
                    }
                    else
                    {
                        leafDark = variant == 0 ? new Color(0.58f, 0.31f, 0.44f) : new Color(0.62f, 0.36f, 0.48f);
                        leafMid  = variant == 0 ? new Color(0.89f, 0.58f, 0.70f) : new Color(0.93f, 0.68f, 0.78f);
                        leafSun  = new Color(0.99f, 0.86f, 0.91f);
                    }
                    trunkH = 3.1f + variant * 0.25f;
                    crownCenter = new Vector3(0f, trunkH + 2.55f, 0f);
                    crownRadii = new Vector3(4.0f, 3.2f, 4.0f);
                    mainRad = new Vector3(3.10f, 2.50f, 2.95f);
                    off1Pos = new Vector3(1.65f, trunkH + 2.05f, 0.95f);
                    off1Rad = new Vector3(2.15f, 1.75f, 2.05f);
                    off2Pos = new Vector3(-1.45f, trunkH + 3.15f, -1.05f);
                    off2Rad = new Vector3(1.90f, 1.65f, 1.85f);
                    break;

                default: // Oak
                    barkDark  = new Color(0.21f, 0.15f, 0.10f);
                    barkLight = new Color(0.41f, 0.30f, 0.20f);
                    leafDark  = new Color(0.09f, 0.22f, 0.08f);
                    leafMid   = variant == 1 ? new Color(0.17f, 0.36f, 0.13f) : (variant == 2 ? new Color(0.23f, 0.43f, 0.16f) : new Color(0.19f, 0.40f, 0.14f));
                    leafSun   = new Color(0.36f, 0.54f, 0.20f);
                    trunkH = 3.4f + variant * 0.3f;
                    crownCenter = new Vector3(0f, trunkH + 2.9f, 0f);
                    crownRadii = new Vector3(4.5f, 3.6f, 4.5f);
                    mainRad = new Vector3(3.45f, 2.85f, 3.30f);
                    off1Pos = new Vector3(1.90f, trunkH + 2.25f, 1.05f);
                    off1Rad = new Vector3(2.35f, 1.95f, 2.25f);
                    off2Pos = new Vector3(-1.65f, trunkH + 3.45f, -1.15f);
                    off2Rad = new Vector3(2.10f, 1.80f, 2.00f);
                    break;
            }

            float minY = trunkH - 0.2f;
            float maxY = crownCenter.y + crownRadii.y;

            AddSmoothCylinder(b, new Vector3(0f, -0.7f, 0f), new Vector3(0f, trunkH + 1.0f, 0f),
                0.46f, 0.20f, segs: 4, barkDark, barkLight, capTop: false, capBot: false);

            float rotA = variant * 1.8f;
            Quaternion q = Quaternion.Euler(0f, rotA * Mathf.Rad2Deg, 0f);

            AddSmoothCrownLobe(b, crownCenter, mainRad, highDetail: true, scallopAmp: 0.15f, seed: seed + 17,
                crownCenter, crownRadii, minY, maxY, minY, maxY, maxSwayWeight: 0.50f, leafDark, leafMid, leafSun);
            AddSmoothCrownLobe(b, new Vector3(0f, off1Pos.y, 0f) + q * new Vector3(off1Pos.x, 0f, off1Pos.z), off1Rad,
                highDetail: false, scallopAmp: 0.15f, seed: seed + 61,
                crownCenter, crownRadii, minY, maxY, minY, maxY, maxSwayWeight: 0.50f, leafDark, leafMid, leafSun);
            AddSmoothCrownLobe(b, new Vector3(0f, off2Pos.y, 0f) + q * new Vector3(off2Pos.x, 0f, off2Pos.z), off2Rad,
                highDetail: false, scallopAmp: 0.14f, seed: seed + 109,
                crownCenter, crownRadii, minY, maxY, minY, maxY, maxSwayWeight: 0.52f, leafDark, leafMid, leafSun);

            return b.ToMesh("LightBroadleaf_" + species + "_" + variant);
        }

        static Mesh BuildLightBush(int variant, bool flowering)
        {
            var b = new SceneryMeshBuilder();
            int seed = (flowering ? 57900 : 56900) + variant * 193;

            Color leafMid = BushMids[variant % BushMids.Length];
            Color leafDark = new Color(leafMid.r * 0.44f, leafMid.g * 0.46f, leafMid.b * 0.40f);
            Color leafSun = new Color(
                Mathf.Clamp01(leafMid.r * 1.45f + 0.04f),
                Mathf.Clamp01(leafMid.g * 1.28f + 0.04f),
                Mathf.Clamp01(leafMid.b * 1.15f + 0.02f));

            Vector3 bushCenter = new Vector3(0f, 0.48f, 0f);
            Vector3 bushRadii = new Vector3(1.25f, 0.92f, 1.25f);
            float a = variant * 1.7f;

            // 1 UnitIco1 (80) + 1 UnitOct1 (32) = 112 smooth tris (down from 320-490).
            AddSmoothCrownLobe(b, new Vector3(0f, 0.54f, 0f), new Vector3(0.96f, 0.72f, 0.90f),
                highDetail: true, scallopAmp: 0.16f, seed: seed + 11,
                bushCenter, bushRadii, minY: -0.05f, maxY: 1.35f,
                swayMinY: 0.08f, swayMaxY: 1.35f, maxSwayWeight: 0.40f,
                leafDark, leafMid, leafSun);
            AddSmoothCrownLobe(b, new Vector3(Mathf.Cos(a) * 0.55f, 0.44f, Mathf.Sin(a) * 0.55f), new Vector3(0.68f, 0.54f, 0.64f),
                highDetail: false, scallopAmp: 0.16f, seed: seed + 47,
                bushCenter, bushRadii, minY: -0.05f, maxY: 1.35f,
                swayMinY: 0.08f, swayMaxY: 1.35f, maxSwayWeight: 0.40f,
                leafDark, leafMid, leafSun);

            if (flowering)
            {
                Color bloomMid = variant == 0 ? new Color(0.92f, 0.48f, 0.64f)
                    : (variant == 1 ? new Color(0.95f, 0.78f, 0.18f) : new Color(0.78f, 0.66f, 0.92f));
                Color bloomTop = Palette.Lighter(bloomMid, 0.25f);
                Color bloomShd = Palette.Darker(bloomMid, 0.28f);
                for (int f = 0; f < 3; f++)
                {
                    float fa = f * 2.1f + variant;
                    Vector3 fp = new Vector3(Mathf.Cos(fa) * 0.48f, 0.98f, Mathf.Sin(fa) * 0.48f);
                    AddSmoothBerryOrNut(b, fp, new Vector3(0.17f, 0.14f, 0.17f), bloomShd, bloomMid, bloomTop, 0.35f);
                }
            }

            return b.ToMesh((flowering ? "LightFloweringBush_" : "LightGreenBush_") + variant);
        }

        static Mesh BuildTrimmedHedgeSegment(int variant, bool light)
        {
            var b = new SceneryMeshBuilder();
            int seed = 58100 + variant * 197;

            Color hedgeDark = new Color(0.09f, 0.21f, 0.08f);
            Color hedgeMid  = variant == 1 ? new Color(0.16f, 0.34f, 0.14f) : new Color(0.19f, 0.39f, 0.15f);
            Color hedgeTop  = new Color(0.33f, 0.53f, 0.22f);

            // Soft rounded top, rounded hemispherical ends, gently lumpy (never a box!).
            AddSmoothRoundedHedge(b,
                zStart: 0f, zEnd: HedgeBayLength,
                halfWidth: 0.62f, height: 1.18f, groundSink: -0.22f,
                endDomeExtend: 0.32f, archPts: light ? 6 : 9, zStations: light ? 7 : 11,
                lumpCycles: 3.0f, lumpAmp: 0.085f, seed: seed,
                maxSway: 0.42f, hedgeDark, hedgeMid, hedgeTop);

            return b.ToMesh((light ? "LightTrimmedHedge_" : "TrimmedHedge_") + variant);
        }

        static Mesh BuildTrimmedHedgeEndCap()
        {
            var b = new SceneryMeshBuilder();
            Color hedgeDark = new Color(0.09f, 0.21f, 0.08f);
            Color hedgeMid  = new Color(0.18f, 0.37f, 0.15f);
            Color hedgeTop  = new Color(0.33f, 0.53f, 0.22f);

            // Soft rounded lumpy end-cap bush (144 tris <= 220): 1 main UnitIco1 (80) + 2 varied UnitOct1 (64).
            Vector3 center = new Vector3(0f, 0.56f, 0f);
            Vector3 radii = new Vector3(0.82f, 0.72f, 0.82f);
            AddSmoothCrownLobe(b, new Vector3(0f, 0.58f, 0f), new Vector3(0.68f, 0.66f, 0.68f),
                highDetail: true, scallopAmp: 0.13f, seed: 58991,
                center, radii, minY: -0.10f, maxY: 1.28f,
                swayMinY: 0.08f, swayMaxY: 1.28f, maxSwayWeight: 0.42f,
                hedgeDark, hedgeMid, hedgeTop);
            AddSmoothCrownLobe(b, new Vector3(0.30f, 0.46f, 0.18f), new Vector3(0.46f, 0.44f, 0.44f),
                highDetail: false, scallopAmp: 0.14f, seed: 59021,
                center, radii, minY: -0.10f, maxY: 1.28f,
                swayMinY: 0.08f, swayMaxY: 1.28f, maxSwayWeight: 0.42f,
                hedgeDark, hedgeMid, hedgeTop);
            AddSmoothCrownLobe(b, new Vector3(-0.28f, 0.50f, -0.16f), new Vector3(0.44f, 0.46f, 0.42f),
                highDetail: false, scallopAmp: 0.14f, seed: 59053,
                center, radii, minY: -0.10f, maxY: 1.28f,
                swayMinY: 0.08f, swayMaxY: 1.28f, maxSwayWeight: 0.42f,
                hedgeDark, hedgeMid, hedgeTop);

            return b.ToMesh("TrimmedHedgeEndCap");
        }

        static Mesh BuildMeadowHedgerowBay(int variant, bool light)
        {
            var b = new SceneryMeshBuilder();
            int seed = 58400 + variant * 223;

            // Billowing pastoral hedgerow (9 m long): rounded arch top, rounded
            // hemispherical ends (even at farm-gate openings!), gently lumpy undulating pillows.
            Color hedgeDark = new Color(0.08f, 0.19f, 0.07f);
            Color hedgeMid  = variant == 1 ? new Color(0.15f, 0.31f, 0.12f) : new Color(0.18f, 0.36f, 0.13f);
            Color hedgeTop  = new Color(0.32f, 0.50f, 0.20f);

            AddSmoothRoundedHedge(b,
                zStart: 0f, zEnd: MeadowHedgeBayLength,
                halfWidth: 0.92f, height: 1.50f, groundSink: -0.32f,
                endDomeExtend: 0.52f, archPts: light ? 6 : 9, zStations: light ? 7 : 13,
                lumpCycles: 4.0f, lumpAmp: 0.14f, seed: seed,
                maxSway: 0.46f, hedgeDark, hedgeMid, hedgeTop);

            return b.ToMesh((light ? "LightMeadowHedgerow_" : "MeadowHedgerow_") + variant);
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
                rootCol = new Color(0.10f, 0.19f, 0.09f);
                midCol  = new Color(0.17f, 0.35f, 0.14f);
                tipCol  = new Color(0.30f, 0.49f, 0.20f);
            }
            else if (paletteId == 2)
            {
                rootCol = new Color(0.14f, 0.18f, 0.10f);
                midCol  = new Color(0.25f, 0.34f, 0.15f);
                tipCol  = new Color(0.42f, 0.49f, 0.22f);
            }
            else
            {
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

                Color cBase = WithFoliageAlpha(Color.Lerp(rootCol, midCol, 0.30f), 0f);
                Color cMid  = WithFoliageAlpha(midCol, 0.28f);
                Color cTip  = WithFoliageAlpha(SceneryNoise.JitterColor(tipCol, 0.03f, rng), 0.55f);

                b.AddFlatTriangle(p0L, p1L, p0R, cBase, cMid, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p1L, tip, p0R, cMid, cTip, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p0R, p1L, p0L, cBase, cMid, cBase, normalUpBias: 0.72f);
                b.AddFlatTriangle(p0R, tip, p1L, cBase, cTip, cMid, normalUpBias: 0.72f);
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

            Color cStemBase = WithFoliageAlpha(stemDark, 0f);
            Color cLeafTip  = WithFoliageAlpha(stemLight, 0.28f);

            for (int i = 0; i < 4; i++)
            {
                float az = i * (Mathf.PI * 0.5f) + 0.35f + SceneryNoise.Range(rng, -0.25f, 0.25f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 side = new Vector3(-outDir.z, 0f, outDir.x);
                Vector3 root = Vector3.down * 0.04f;
                Vector3 tip = outDir * 0.42f + Vector3.up * 0.26f;
                Vector3 l = root - side * 0.09f;
                Vector3 r = root + side * 0.09f;
                b.AddFlatTriangle(l, tip, r, cStemBase, cLeafTip, cStemBase, normalUpBias: 0.75f);
                b.AddFlatTriangle(r, tip, l, cStemBase, cLeafTip, cStemBase, normalUpBias: 0.75f);
            }

            const int flowers = 5;
            for (int f = 0; f < flowers; f++)
            {
                float a = (f / (float)flowers) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.3f, 0.3f);
                float dist = f == 0 ? 0.04f : SceneryNoise.Range(rng, 0.16f, 0.36f);
                float h = f == 0 ? SceneryNoise.Range(rng, 0.44f, 0.58f) : SceneryNoise.Range(rng, 0.32f, 0.50f);
                Vector3 top = new Vector3(Mathf.Cos(a) * dist, h, Mathf.Sin(a) * dist);
                Vector3 bot = new Vector3(Mathf.Cos(a) * (dist * 0.35f), -0.04f, Mathf.Sin(a) * (dist * 0.35f));

                float topSway = Mathf.Clamp01(h / 0.60f) * 0.48f;
                Color cStemTop = WithFoliageAlpha(stemLight, topSway);
                Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.025f;
                b.AddFlatTriangle(bot - side, top, bot + side, cStemBase, cStemTop, cStemBase, normalUpBias: 0.5f);
                b.AddFlatTriangle(bot + side, top, bot - side, cStemBase, cStemTop, cStemBase, normalUpBias: 0.5f);

                Color fCol = variant == 3 ? flowerPalettes[f % 3] : flowerPalettes[variant % 3];
                Color fDark = Palette.Darker(fCol, 0.25f);
                Color fTop = Palette.Lighter(fCol, 0.20f);
                if ((variant == 1) || (variant == 3 && (f % 3) == 1))
                    fTop = new Color(0.98f, 0.84f, 0.24f);

                float fr = SceneryNoise.Range(rng, 0.11f, 0.16f);
                AddSmoothBlossomCap(b, top, new Vector3(fr, fr * 0.72f, fr), fDark, fCol, fTop, topSway);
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

            const int fronds = 7;
            for (int f = 0; f < fronds; f++)
            {
                bool inner = f < 2;
                float az = (f / (float)fronds) * (Mathf.PI * 2f) + variant * 0.6f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                float len = inner ? SceneryNoise.Range(rng, 0.72f, 0.92f) : SceneryNoise.Range(rng, 0.95f, 1.30f);
                float archY = inner ? SceneryNoise.Range(rng, 0.52f, 0.72f) : SceneryNoise.Range(rng, 0.38f, 0.56f);
                float tipY = inner ? 0.36f : 0.14f;
                float halfW = inner ? 0.20f : 0.26f;

                AddSmoothPalmFrond(b, Vector3.down * 0.04f, az, len, archY, tipY, halfW,
                    segs: 4, baseSway: 0.04f, tipSway: 0.52f,
                    baseCol, Color.Lerp(midCol, tipCol, 0.65f), underCol,
                    crownCenter: new Vector3(0f, 0.25f, 0f));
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
                capMain = new Color(0.76f, 0.19f, 0.15f);
                capRim  = new Color(0.54f, 0.11f, 0.09f);
                capTop  = new Color(0.90f, 0.34f, 0.24f);
            }
            else if (variant == 1)
            {
                capMain = new Color(0.76f, 0.48f, 0.18f);
                capRim  = new Color(0.52f, 0.30f, 0.11f);
                capTop  = new Color(0.88f, 0.64f, 0.28f);
            }
            else
            {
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
            Color headDark = new Color(0.24f, 0.13f, 0.07f);
            Color headSun  = new Color(0.40f, 0.23f, 0.12f);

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

                Color cRoot = WithFoliageAlpha(reedRoot, 0f);
                Color cMid  = WithFoliageAlpha(reedMid, 0.32f);
                Color cTip  = WithFoliageAlpha(reedTip, 0.62f);

                b.AddFlatTriangle(p0L, p1L, p0R, cRoot, cMid, cRoot, normalUpBias: 0.65f);
                b.AddFlatTriangle(p1L, tip, p0R, cMid, cTip, cRoot, normalUpBias: 0.65f);
                b.AddFlatTriangle(p0R, p1L, p0L, cRoot, cMid, cRoot, normalUpBias: 0.65f);
                b.AddFlatTriangle(p0R, tip, p1L, cRoot, cTip, cMid, normalUpBias: 0.65f);
            }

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

                AddSmoothCylinder(b, bot, headBot, 0.026f, 0.022f, segs: 4,
                    WithFoliageAlpha(reedRoot, 0f), WithFoliageAlpha(reedMid, 0.36f), capTop: false, capBot: false);
                AddSmoothCylinder(b, headBot, headTop, 0.062f, 0.060f, segs: 5,
                    WithFoliageAlpha(headDark, 0.42f), WithFoliageAlpha(headSun, 0.56f), capTop: true, capBot: true);
                AddSmoothCylinder(b, headTop, spikeTip, 0.018f, 0.006f, segs: 3,
                    WithFoliageAlpha(reedMid, 0.56f), WithFoliageAlpha(reedTip, 0.64f), capTop: false, capBot: false);
            }

            return b.ToMesh("Reeds_" + variant);
        }

        // =====================================================================================
        //  SHARED SMOOTH STYLIZED FOLIAGE KIT (reused across all SceneryKit worlds)
        // =====================================================================================

        /// <summary>
        /// Encodes foliage flag + wind sway weight into vertex alpha for <c>SceneryLit.shader</c>.
        /// Alpha stays in [0.05, 0.90] (strictly &lt; 0.94 so leaf shading activates), where 0.90 = 0 sway
        /// (grounded bush/hedge bases) and 0.05 = full gentle crown-tip sway. Non-foliage keeps alpha = 1.0.
        /// </summary>
        internal static Color WithFoliageAlpha(Color c, float sway01)
        {
            float a = Mathf.Lerp(0.90f, 0.05f, Mathf.Clamp01(sway01));
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), a);
        }

        static void EnsureUnitSpheres()
        {
            if (_ico1Verts != null) return;
            BuildUnitIcosphere(subdiv: 0, out _ico0Verts, out _ico0Tris);
            BuildUnitIcosphere(subdiv: 1, out _ico1Verts, out _ico1Tris);
            BuildUnitOctasphere1(out _oct1Verts, out _oct1Tris);
        }

        static void BuildUnitIcosphere(int subdiv, out Vector3[] outVerts, out int[] outTris)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var verts = new List<Vector3>(subdiv == 0 ? 12 : 42)
            {
                new Vector3(-1f,  t, 0f).normalized,
                new Vector3( 1f,  t, 0f).normalized,
                new Vector3(-1f, -t, 0f).normalized,
                new Vector3( 1f, -t, 0f).normalized,
                new Vector3(0f, -1f,  t).normalized,
                new Vector3(0f,  1f,  t).normalized,
                new Vector3(0f, -1f, -t).normalized,
                new Vector3(0f,  1f, -t).normalized,
                new Vector3( t, 0f, -1f).normalized,
                new Vector3( t, 0f,  1f).normalized,
                new Vector3(-t, 0f, -1f).normalized,
                new Vector3(-t, 0f,  1f).normalized
            };

            var tris = new List<int>(60)
            {
                0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
                1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
                3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
                4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
            };

            // Enforce outward CCW winding in Unity's left-handed cross product: Cross(b-a, c-a) dot (a+b+c) > 0.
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

            for (int s = 0; s < subdiv; s++)
            {
                var nextTris = new List<int>(tris.Count * 4);
                var midCache = new Dictionary<long, int>(tris.Count);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i];
                    int b = tris[i + 1];
                    int c = tris[i + 2];
                    int ab = GetMidpoint(a, b, verts, midCache);
                    int bc = GetMidpoint(b, c, verts, midCache);
                    int ca = GetMidpoint(c, a, verts, midCache);

                    nextTris.Add(a);  nextTris.Add(ab); nextTris.Add(ca);
                    nextTris.Add(b);  nextTris.Add(bc); nextTris.Add(ab);
                    nextTris.Add(c);  nextTris.Add(ca); nextTris.Add(bc);
                    nextTris.Add(ab); nextTris.Add(bc); nextTris.Add(ca);
                }
                tris = nextTris;
            }

            outVerts = verts.ToArray();
            outTris = tris.ToArray();
        }

        static void BuildUnitOctasphere1(out Vector3[] outVerts, out int[] outTris)
        {
            // Subdivided octahedron: 18 verts, 32 uniform equilateral triangles (zero poles!).
            var verts = new List<Vector3>(18)
            {
                Vector3.up,      // 0
                Vector3.down,    // 1
                Vector3.right,   // 2
                Vector3.forward, // 3
                Vector3.left,    // 4
                Vector3.back     // 5
            };

            var tris = new List<int>(24)
            {
                0, 3, 2,  0, 4, 3,  0, 5, 4,  0, 2, 5,
                1, 2, 3,  1, 3, 4,  1, 4, 5,  1, 5, 2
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

            var nextTris = new List<int>(96);
            var midCache = new Dictionary<long, int>(24);
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i];
                int b = tris[i + 1];
                int c = tris[i + 2];
                int ab = GetMidpoint(a, b, verts, midCache);
                int bc = GetMidpoint(b, c, verts, midCache);
                int ca = GetMidpoint(c, a, verts, midCache);

                nextTris.Add(a);  nextTris.Add(ab); nextTris.Add(ca);
                nextTris.Add(b);  nextTris.Add(bc); nextTris.Add(ab);
                nextTris.Add(c);  nextTris.Add(ca); nextTris.Add(bc);
                nextTris.Add(ab); nextTris.Add(bc); nextTris.Add(ca);
            }

            outVerts = verts.ToArray();
            outTris = nextTris.ToArray();
        }

        static int GetMidpoint(int i0, int i1, List<Vector3> verts, Dictionary<long, int> cache)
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

        /// <summary>
        /// Appends a smooth rounded stylized foliage cluster using an isotropic subdivided sphere
        /// (<c>highDetail = true</c>: 80 uniform tris, <c>false</c>: 32 uniform tris — zero pole pinching).
        /// Normals blend the leaf cluster's own smooth outward normal with the overall crown-centre
        /// outward normal so sunlight wraps softly across the entire crown as one cohesive painterly volume.
        /// Supports optional weeping perimeter droop (<paramref name="droopAmount"/>) for mangroves/willows.
        /// </summary>
        internal static void AddSmoothCrownLobe(SceneryMeshBuilder b,
                                                Vector3 center, Vector3 radii,
                                                bool highDetail, float scallopAmp, int seed,
                                                Vector3 crownCenter, Vector3 crownRadii,
                                                float minY, float maxY,
                                                float swayMinY, float swayMaxY, float maxSwayWeight,
                                                Color darkCol, Color midCol, Color sunCol,
                                                float droopAmount = 0f, float crownNormalBlend = 0.52f)
        {
            EnsureUnitSpheres();
            Vector3[] unitV = highDetail ? _ico1Verts : _oct1Verts;
            int[] unitT = highDetail ? _ico1Tris : _oct1Tris;

            int vCount = unitV.Length;
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var cols = new Color[vCount];

            float ySpan = Mathf.Max(0.25f, maxY - minY);
            float swaySpan = Mathf.Max(0.35f, swayMaxY - swayMinY);
            float invRx = 1f / Mathf.Max(0.15f, radii.x);
            float invRy = 1f / Mathf.Max(0.15f, radii.y);
            float invRz = 1f / Mathf.Max(0.15f, radii.z);
            float invCRx = 1f / Mathf.Max(0.35f, crownRadii.x);
            float invCRy = 1f / Mathf.Max(0.35f, crownRadii.y);
            float invCRz = 1f / Mathf.Max(0.35f, crownRadii.z);

            float phaseA = (seed % 31) * 0.21f;
            float phaseB = (seed % 17) * 0.37f;

            // 1. Displace unit sphere gently for uneven scalloped leafy silhouette (no sharp facets!).
            for (int i = 0; i < vCount; i++)
            {
                Vector3 dir = unitV[i];
                float az = Mathf.Atan2(dir.z, dir.x);
                float horiz = Mathf.Sqrt(dir.x * dir.x + dir.z * dir.z);

                float scallop = (0.55f * Mathf.Sin(az * 3f + phaseA)
                               + 0.30f * Mathf.Cos(az * 5f - phaseB)) * horiz
                              + 0.15f * Mathf.Sin(dir.y * 4.2f + phaseA);
                float n = SceneryNoise.Fbm3D(dir.x * 1.75f + 3.7f, dir.y * 1.75f - 1.9f, dir.z * 1.75f + 5.3f, 2, seed);
                float disp = 1f + scallop * (scallopAmp * 0.60f) + (n - 0.5f) * 2f * (scallopAmp * 0.65f);
                float yFlat = dir.y < -0.22f ? Mathf.Lerp(1f, 0.86f, (-dir.y - 0.22f) / 0.78f) : 1f;

                float sagY = 0f;
                if (droopAmount > 0.001f)
                {
                    float edgeFactor = (1f - SceneryNoise.SmoothStep(-0.08f, 0.42f, dir.y)) * SceneryNoise.SmoothStep(0.18f, 0.78f, horiz);
                    float droopWave = 0.45f + 0.55f * Mathf.Sin(az * 3f + phaseA) * Mathf.Cos(az * 2f - phaseB);
                    sagY = edgeFactor * droopAmount * (0.40f + 0.80f * droopWave) * (0.75f + 0.45f * n);
                }

                verts[i] = center + new Vector3(
                    dir.x * radii.x * disp,
                    dir.y * radii.y * disp * yFlat - sagY,
                    dir.z * radii.z * disp);
            }

            // 2. Compute smooth area-weighted geometric normals for this leaf cluster.
            for (int t = 0; t < unitT.Length; t += 3)
            {
                int i0 = unitT[t];
                int i1 = unitT[t + 1];
                int i2 = unitT[t + 2];
                Vector3 cross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += cross;
                norms[i1] += cross;
                norms[i2] += cross;
            }

            // 3. Blend cluster smooth normal with whole-crown outward normal + bake soft top-to-bottom gradient.
            for (int i = 0; i < vCount; i++)
            {
                Vector3 p = verts[i];
                Vector3 geomN = norms[i].sqrMagnitude > 1e-10f ? norms[i].normalized : Vector3.up;

                Vector3 relLump = p - center;
                Vector3 lumpOutN = new Vector3(relLump.x * invRx, relLump.y * invRy, relLump.z * invRz);
                lumpOutN = lumpOutN.sqrMagnitude > 1e-8f ? lumpOutN.normalized : Vector3.up;

                Vector3 clusterN = Vector3.Lerp(geomN, lumpOutN, 0.42f);
                clusterN = clusterN.sqrMagnitude > 1e-8f ? clusterN.normalized : Vector3.up;

                Vector3 relCrown = p - crownCenter;
                Vector3 crownScaled = new Vector3(relCrown.x * invCRx, relCrown.y * invCRy, relCrown.z * invCRz);
                float radialOut = Mathf.Clamp01(crownScaled.magnitude);
                Vector3 crownOutN = crownScaled.sqrMagnitude > 1e-8f ? crownScaled.normalized : Vector3.up;

                Vector3 finalN = Vector3.Lerp(clusterN, crownOutN, crownNormalBlend) + Vector3.up * 0.10f;
                finalN = finalN.sqrMagnitude > 1e-8f ? finalN.normalized : Vector3.up;
                norms[i] = finalN;

                // Soft light-to-dark top-to-bottom gradient + inner canopy AO + subtle sun-side highlight.
                float hNorm = Mathf.Clamp01((p.y - minY) / ySpan);
                float crownUp = Mathf.Clamp01(crownOutN.y * 0.50f + 0.52f);
                float clusterUp = Mathf.Clamp01(clusterN.y * 0.45f + 0.52f);
                float sunSide = Mathf.Clamp01(Vector3.Dot(finalN, CrownSunDir) * 0.50f + 0.50f);

                float shadeT = Mathf.Clamp01(hNorm * 0.42f + crownUp * 0.24f + clusterUp * 0.18f + sunSide * 0.16f);
                float coreAO = Mathf.Lerp(0.74f, 1.04f, SceneryNoise.SmoothStep(0.20f, 0.94f, radialOut));
                float nTint = 0.96f + 0.08f * SceneryNoise.Hash(i, seed, 29);

                Color c = shadeT < 0.48f
                    ? Color.Lerp(darkCol, midCol, shadeT / 0.48f)
                    : Color.Lerp(midCol, sunCol, (shadeT - 0.48f) / 0.52f);
                c = ScaleRgb(c, coreAO * nTint);

                float hSway = Mathf.Clamp01((p.y - swayMinY) / swaySpan);
                float sway = hSway * (0.35f + 0.65f * radialOut) * maxSwayWeight;
                cols[i] = WithFoliageAlpha(c, sway);
            }

            b.AddSmoothWithNormals(verts, norms, cols, unitT);
        }

        /// <summary>
        /// Smooth-shaded plush layered drooping conifer bough skirt with optional rounded underside curl
        /// (<paramref name="roundedLip"/>), crown-centre + tier-outward blended normals, soft top-to-bottom
        /// shading, deep interior under-tier AO and wind sway alpha.
        /// </summary>
        internal static void AddSmoothConiferTier(SceneryMeshBuilder b,
                                                  Vector3 tierCenter, Vector3 crownCenter, Vector3 crownRadii,
                                                  float yBot, float yTop,
                                                  float tierR, float topR, int spokes,
                                                  bool isTopSpire, bool curvedTwoRing, bool roundedLip, bool closeUnder,
                                                  float droopDepth, float rotOff, int seed, int tierIndex,
                                                  float canopyMinY, float canopyMaxY,
                                                  float swayMinY, float swayMaxY, float maxSwayWeight,
                                                  Color deepCol, Color midCol, Color tipCol, Color underCol)
        {
            float swaySpan = Mathf.Max(0.5f, swayMaxY - swayMinY);
            float ySpan = Mathf.Max(0.5f, canopyMaxY - canopyMinY);
            float lobeFreq = spokes >= 14 ? 7f : (spokes >= 10 ? 5f : 4f);

            var underLipPts = roundedLip ? new Vector3[spokes] : null;
            var underLipCols = roundedLip ? new Color[spokes] : null;
            var rimPts = new Vector3[spokes];
            var rimCols = new Color[spokes];
            var midPts = curvedTwoRing ? new Vector3[spokes] : null;
            var midCols = curvedTwoRing ? new Color[spokes] : null;
            var topPts = isTopSpire ? null : new Vector3[spokes];
            var topCols = isTopSpire ? null : new Color[spokes];

            for (int j = 0; j < spokes; j++)
            {
                float frac = j / (float)spokes;
                float a = rotOff + frac * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                float boughWave = 0.5f + 0.5f * Mathf.Cos(frac * lobeFreq * (Mathf.PI * 2f));
                float nR = SceneryNoise.Hash(tierIndex * 23 + j, seed, 7);
                float nY = SceneryNoise.Hash(tierIndex * 29 + j, seed, 19);

                float rMul = Mathf.Lerp(0.80f, 1.10f, boughWave) * (0.94f + nR * 0.12f);
                float rimR = tierR * rMul;
                float droop = -droopDepth * (0.30f + 0.70f * boughWave) * (0.85f + nY * 0.30f);

                Vector3 rimPos = new Vector3(tierCenter.x + ca * rimR, yBot + droop, tierCenter.z + sa * rimR);
                rimPts[j] = rimPos;

                float hRimFrac = Mathf.Clamp01((rimPos.y - canopyMinY) / ySpan);
                float sunAlign = Mathf.Clamp01((ca * CrownSunDir.x + sa * CrownSunDir.z) * 0.5f + 0.55f);
                Color rimBase = Color.Lerp(Color.Lerp(deepCol, midCol, 0.56f + hRimFrac * 0.20f), tipCol, boughWave * 0.65f + sunAlign * 0.35f);
                float hRimSway = Mathf.Clamp01((rimPos.y - swayMinY) / swaySpan);
                rimCols[j] = WithFoliageAlpha(rimBase, hRimSway * maxSwayWeight);

                if (roundedLip)
                {
                    // Soft tucked underside cushion ring eliminates razor-sharp cone rims.
                    float lipR = rimR * 0.78f;
                    float lipY = rimPos.y - Mathf.Min(0.24f, droopDepth * 0.34f + 0.08f);
                    underLipPts[j] = new Vector3(tierCenter.x + ca * lipR, lipY, tierCenter.z + sa * lipR);
                    Color lipCol = Color.Lerp(underCol, deepCol, 0.45f);
                    underLipCols[j] = WithFoliageAlpha(lipCol, hRimSway * 0.85f * maxSwayWeight);
                }

                if (curvedTwoRing)
                {
                    float midR = Mathf.Lerp(rimR, topR, 0.36f) * 1.10f;
                    float midY = Mathf.Lerp(yBot, yTop, 0.48f) + droop * 0.15f;
                    Vector3 mPos = new Vector3(tierCenter.x + ca * midR, midY, tierCenter.z + sa * midR);
                    midPts[j] = mPos;

                    float hMidFrac = Mathf.Clamp01((midY - canopyMinY) / ySpan);
                    Color mCol = Color.Lerp(midCol, tipCol, 0.30f + hMidFrac * 0.25f + sunAlign * 0.25f);
                    float hMidSway = Mathf.Clamp01((midY - swayMinY) / swaySpan);
                    midCols[j] = WithFoliageAlpha(mCol, hMidSway * 0.86f * maxSwayWeight);
                }

                if (!isTopSpire)
                {
                    Vector3 tPos = new Vector3(tierCenter.x + ca * topR, yTop, tierCenter.z + sa * topR);
                    topPts[j] = tPos;
                    Color tCol = Color.Lerp(deepCol, midCol, 0.36f);
                    float hTopSway = Mathf.Clamp01((yTop - swayMinY) / swaySpan);
                    topCols[j] = WithFoliageAlpha(tCol, hTopSway * 0.65f * maxSwayWeight);
                }
            }

            // Assemble rings bottom -> top: [underLip?] -> rim -> [mid?] -> [top or apex]
            int ringCount = (roundedLip ? 1 : 0) + 1 + (curvedTwoRing ? 1 : 0) + (isTopSpire ? 0 : 1);
            int totalVerts = ringCount * spokes + (isTopSpire ? 1 : 0);
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];
            int rowCursor = 0;

            if (roundedLip)
            {
                for (int j = 0; j < spokes; j++) { verts[rowCursor * spokes + j] = underLipPts[j]; cols[rowCursor * spokes + j] = underLipCols[j]; }
                rowCursor++;
            }
            for (int j = 0; j < spokes; j++) { verts[rowCursor * spokes + j] = rimPts[j]; cols[rowCursor * spokes + j] = rimCols[j]; }
            rowCursor++;

            if (curvedTwoRing)
            {
                for (int j = 0; j < spokes; j++) { verts[rowCursor * spokes + j] = midPts[j]; cols[rowCursor * spokes + j] = midCols[j]; }
                rowCursor++;
            }
            if (!isTopSpire)
            {
                for (int j = 0; j < spokes; j++) { verts[rowCursor * spokes + j] = topPts[j]; cols[rowCursor * spokes + j] = topCols[j]; }
                rowCursor++;
            }

            int apexIdx = isTopSpire ? (ringCount * spokes) : -1;
            if (isTopSpire)
            {
                verts[apexIdx] = new Vector3(tierCenter.x, yTop + 0.28f, tierCenter.z);
                cols[apexIdx] = WithFoliageAlpha(tipCol, maxSwayWeight);
            }

            int quadStrips = ringCount - 1;
            var tris = new int[quadStrips * spokes * 6 + (isTopSpire ? spokes * 3 : 0)];
            int ti = 0;
            for (int s = 0; s < quadStrips; s++)
            {
                int r0 = s * spokes;
                int r1 = (s + 1) * spokes;
                for (int j = 0; j < spokes; j++)
                {
                    int jNext = (j + 1) % spokes;
                    tris[ti++] = r0 + j; tris[ti++] = r1 + j; tris[ti++] = r1 + jNext;
                    tris[ti++] = r0 + j; tris[ti++] = r1 + jNext; tris[ti++] = r0 + jNext;
                }
            }
            if (isTopSpire)
            {
                int lastR = (ringCount - 1) * spokes;
                for (int j = 0; j < spokes; j++)
                {
                    int jNext = (j + 1) % spokes;
                    tris[ti++] = lastR + j; tris[ti++] = apexIdx; tris[ti++] = lastR + jNext;
                }
            }

            // Compute smooth normals blended with whole-crown outward normal + tier dome normal.
            var norms = new Vector3[totalVerts];
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                Vector3 cross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += cross; norms[i1] += cross; norms[i2] += cross;
            }

            Vector3 tierMidCenter = new Vector3(tierCenter.x, Mathf.Lerp(yBot, yTop, 0.24f), tierCenter.z);
            float invTR = 1f / Mathf.Max(0.4f, tierR);
            float invTH = 1f / Mathf.Max(0.4f, (yTop - yBot) * 0.90f);
            float invCRx = 1f / Mathf.Max(0.5f, crownRadii.x);
            float invCRy = 1f / Mathf.Max(0.5f, crownRadii.y);
            float invCRz = 1f / Mathf.Max(0.5f, crownRadii.z);

            for (int i = 0; i < totalVerts; i++)
            {
                Vector3 p = verts[i];
                Vector3 geomN = norms[i].sqrMagnitude > 1e-10f ? norms[i].normalized : Vector3.up;

                Vector3 relT = p - tierMidCenter;
                Vector3 tierOut = new Vector3(relT.x * invTR, relT.y * invTH, relT.z * invTR);
                tierOut = tierOut.sqrMagnitude > 1e-8f ? tierOut.normalized : Vector3.up;

                Vector3 relC = p - crownCenter;
                Vector3 crownOut = new Vector3(relC.x * invCRx, relC.y * invCRy, relC.z * invCRz);
                crownOut = crownOut.sqrMagnitude > 1e-8f ? crownOut.normalized : Vector3.up;

                bool isLip = roundedLip && i < spokes;
                Vector3 n = isLip
                    ? Vector3.Lerp(geomN, new Vector3(tierOut.x, -0.45f, tierOut.z).normalized, 0.45f)
                    : Vector3.Lerp(Vector3.Lerp(geomN, tierOut, 0.36f), crownOut, 0.38f) + Vector3.up * 0.14f;
                norms[i] = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
            }

            b.AddSmoothWithNormals(verts, norms, cols, tris);

            if (closeUnder)
            {
                Vector3[] capRing = roundedLip ? underLipPts : rimPts;
                Color[] capCols = roundedLip ? underLipCols : rimCols;
                Vector3 underCenter = new Vector3(tierCenter.x, yBot + 0.16f, tierCenter.z);
                float uSway = Mathf.Clamp01((yBot - swayMinY) / swaySpan) * 0.65f * maxSwayWeight;
                Color cUnderCenter = WithFoliageAlpha(underCol, uSway);
                Color cUnderRim = WithFoliageAlpha(deepCol, uSway);

                var uVerts = new Vector3[spokes + 1];
                var uCols = new Color[spokes + 1];
                var uNorms = new Vector3[spokes + 1];
                uVerts[0] = underCenter;
                uCols[0] = cUnderCenter;
                uNorms[0] = Vector3.down;
                for (int j = 0; j < spokes; j++)
                {
                    uVerts[j + 1] = capRing[j];
                    uCols[j + 1] = new Color(cUnderRim.r, cUnderRim.g, cUnderRim.b, capCols[j].a);
                    uNorms[j + 1] = Vector3.down;
                }
                var uTris = new int[spokes * 3];
                int ut = 0;
                for (int j = 0; j < spokes; j++)
                {
                    int jNext = (j + 1) % spokes;
                    uTris[ut++] = 0; uTris[ut++] = j + 1; uTris[ut++] = jNext + 1;
                }
                b.AddSmoothWithNormals(uVerts, uNorms, uCols, uTris);
            }
        }

        /// <summary>
        /// Builds a soft, rounded, gently lumpy hedgerow along local Z from <paramref name="zStart"/>
        /// to <paramref name="zEnd"/> with a semicircular rounded top AND true hemispherical rounded
        /// ends (never a box, zero flat vertical end faces). Triangle count:
        /// <c>(zStations - 1) * (archPts - 1) * 2 + (archPts - 1) * 2</c>.
        /// </summary>
        internal static void AddSmoothRoundedHedge(SceneryMeshBuilder b,
                                                   float zStart, float zEnd,
                                                   float halfWidth, float height, float groundSink,
                                                   float endDomeExtend, int archPts, int zStations,
                                                   float lumpCycles, float lumpAmp, int seed,
                                                   float maxSway, Color darkCol, Color midCol, Color topCol)
        {
            if (archPts < 5) archPts = 5;
            if (zStations < 5) zStations = 5;

            int bodyVerts = zStations * archPts;
            int startPoleIdx = bodyVerts;
            int endPoleIdx = bodyVerts + 1;
            int totalVerts = bodyVerts + 2;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            float len = Mathf.Max(0.4f, zEnd - zStart);
            float domeRadius = Mathf.Min(endDomeExtend, len * 0.25f);
            float spineCenterY = height * 0.44f;

            // Semicircular billowing arch cross-section angles: left ground -> bulging side -> dome top -> right ground.
            var archX = new float[archPts];
            var archY = new float[archPts];
            for (int ip = 0; ip < archPts; ip++)
            {
                if (ip == 0)
                {
                    archX[ip] = -halfWidth * 0.88f;
                    archY[ip] = groundSink;
                }
                else if (ip == archPts - 1)
                {
                    archX[ip] = halfWidth * 0.88f;
                    archY[ip] = groundSink;
                }
                else
                {
                    // Smooth elliptical dome spanning angle [pi .. 0] slightly fuller at shoulders.
                    float innerT = (ip - 1) / (float)(archPts - 3); // 0 .. 1
                    float ang = Mathf.Lerp(Mathf.PI * 1.04f, -Mathf.PI * 0.04f, innerT);
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);
                    float shoulder = 1f + 0.08f * Mathf.Sin(innerT * Mathf.PI * 2f) * Mathf.Sin(innerT * Mathf.PI);
                    archX[ip] = ca * halfWidth * 1.05f * shoulder;
                    archY[ip] = Mathf.Max(0.10f, height * 0.30f + sa * (height * 0.70f));
                }
            }

            // Generate lumpy longitudinal stations with hemispherical curved end-dome taper at first & last rings.
            for (int iz = 0; iz < zStations; iz++)
            {
                float u = iz / (float)(zStations - 1);
                float zBase;
                float endScaleXZ;
                float endScaleY;
                float lumpMask;

                if (iz == 0)
                {
                    zBase = zStart - domeRadius * 0.52f;
                    endScaleXZ = 0.58f;
                    endScaleY = 0.72f;
                    lumpMask = 0.25f;
                }
                else if (iz == zStations - 1)
                {
                    zBase = zEnd + domeRadius * 0.52f;
                    endScaleXZ = 0.58f;
                    endScaleY = 0.72f;
                    lumpMask = 0.25f;
                }
                else
                {
                    float bodyU = (iz - 1) / (float)(zStations - 3); // 0 .. 1 across main bay
                    zBase = Mathf.Lerp(zStart + domeRadius * 0.08f, zEnd - domeRadius * 0.08f, bodyU);
                    bool nearEnd = (iz == 1 || iz == zStations - 2);
                    endScaleXZ = nearEnd ? 0.94f : 1.0f;
                    endScaleY = nearEnd ? 0.96f : 1.0f;
                    lumpMask = nearEnd ? 0.62f : 1.0f;
                }

                float billow = (0.55f * Mathf.Sin(u * Mathf.PI * lumpCycles + (seed % 11) * 0.55f)
                              + 0.45f * Mathf.Cos(u * Mathf.PI * (lumpCycles * 1.65f) - (seed % 7) * 0.7f)) * lumpAmp;

                for (int ip = 0; ip < archPts; ip++)
                {
                    bool isGround = (ip == 0 || ip == archPts - 1);
                    float nW = (SceneryNoise.Hash(iz * 17 + ip, seed, 5) - 0.5f) * 2f * lumpAmp;
                    float nH = (SceneryNoise.Hash(iz * 23 + ip, seed, 13) - 0.5f) * 2f * (lumpAmp * 0.85f);

                    float sideMul = 1f + (billow + nW) * lumpMask;
                    float topMul = 1f + (billow * 0.80f + nH) * lumpMask;

                    float px = archX[ip] * endScaleXZ * (isGround ? 1f : sideMul);
                    float py = isGround
                        ? groundSink
                        : Mathf.Lerp(groundSink * 0.25f, archY[ip] * topMul, endScaleY);

                    int vi = iz * archPts + ip;
                    verts[vi] = new Vector3(px, py, zBase);
                }
            }

            // Hemispherical rounded end-tip poles at -Z and +Z (zero flat end faces!).
            verts[startPoleIdx] = new Vector3(0f, spineCenterY * 0.88f, zStart - domeRadius);
            verts[endPoleIdx]   = new Vector3(0f, spineCenterY * 0.88f, zEnd + domeRadius);

            // Build body strip triangles + hemispherical start & end dome fans (verified outward winding!).
            int archSegs = archPts - 1;
            int triCount = (zStations - 1) * archSegs * 2 + archSegs * 2;
            var tris = new int[triCount * 3];
            int ti = 0;

            for (int iz = 0; iz < zStations - 1; iz++)
            {
                int r0 = iz * archPts;
                int r1 = (iz + 1) * archPts;
                for (int ip = 0; ip < archSegs; ip++)
                {
                    int p00 = r0 + ip;
                    int p01 = r0 + ip + 1;
                    int p10 = r1 + ip;
                    int p11 = r1 + ip + 1;
                    tris[ti++] = p00; tris[ti++] = p10; tris[ti++] = p11;
                    tris[ti++] = p00; tris[ti++] = p11; tris[ti++] = p01;
                }
            }

            // Start (-Z) rounded hemispherical cap fan: (startPole, row0[ip], row0[ip+1]) -> outward -Z + radial.
            for (int ip = 0; ip < archSegs; ip++)
            {
                tris[ti++] = startPoleIdx;
                tris[ti++] = ip;
                tris[ti++] = ip + 1;
            }

            // End (+Z) rounded hemispherical cap fan: (endPole, lastRow[ip+1], lastRow[ip]) -> outward +Z + radial.
            int lastRow = (zStations - 1) * archPts;
            for (int ip = 0; ip < archSegs; ip++)
            {
                tris[ti++] = endPoleIdx;
                tris[ti++] = lastRow + ip + 1;
                tris[ti++] = lastRow + ip;
            }

            // Compute smooth area-weighted normals blended with capsule-spine outward normals!
            for (int t = 0; t < tris.Length; t += 3)
            {
                int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                Vector3 cross = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += cross; norms[i1] += cross; norms[i2] += cross;
            }

            float spineZ0 = zStart + domeRadius * 0.25f;
            float spineZ1 = zEnd - domeRadius * 0.25f;
            float invHW = 1f / Mathf.Max(0.25f, halfWidth);
            float invHH = 1f / Mathf.Max(0.25f, height * 0.65f);
            float invDR = 1f / Mathf.Max(0.25f, domeRadius);

            for (int i = 0; i < totalVerts; i++)
            {
                Vector3 p = verts[i];
                Vector3 geomN = norms[i].sqrMagnitude > 1e-10f ? norms[i].normalized : Vector3.up;

                float clampedZ = Mathf.Clamp(p.z, spineZ0, spineZ1);
                Vector3 rel = new Vector3(p.x * invHW, (p.y - spineCenterY * 0.85f) * invHH, (p.z - clampedZ) * invDR);
                Vector3 capsuleN = rel.sqrMagnitude > 1e-8f ? rel.normalized : Vector3.up;

                Vector3 finalN = Vector3.Lerp(geomN, capsuleN, 0.50f) + Vector3.up * 0.14f;
                finalN = finalN.sqrMagnitude > 1e-8f ? finalN.normalized : Vector3.up;
                norms[i] = finalN;

                float hNorm = Mathf.Clamp01((p.y - 0.02f) / Mathf.Max(0.25f, height));
                float nUp = Mathf.Clamp01(finalN.y * 0.50f + 0.50f);
                float shadeT = Mathf.Clamp01(hNorm * 0.60f + nUp * 0.40f);
                float leafTint = 0.95f + 0.10f * SceneryNoise.Hash(i, seed, 41);

                Color c = shadeT < 0.45f
                    ? Color.Lerp(darkCol, midCol, shadeT / 0.45f)
                    : Color.Lerp(midCol, topCol, (shadeT - 0.45f) / 0.55f);
                c = ScaleRgb(c, leafTint);

                bool groundVert = (i < bodyVerts) && ((i % archPts) == 0 || (i % archPts) == (archPts - 1));
                float sway = groundVert ? 0f : Mathf.Clamp01((p.y - 0.08f) / Mathf.Max(0.25f, height)) * maxSway;
                cols[i] = WithFoliageAlpha(c, sway);
            }

            b.AddSmoothWithNormals(verts, norms, cols, tris);
        }

        /// <summary>
        /// Builds a smooth, gracefully arched double-sided palm/fern frond with a gently keeled
        /// midrib, softly scalloped leaflet margins, crown-centred smooth normals and progressive
        /// wind sway from stem to drooping tip (<c>segs * 8</c> tris).
        /// </summary>
        internal static void AddSmoothPalmFrond(SceneryMeshBuilder b, Vector3 origin, float azimuth,
                                                float length, float midLift, float tipDrop, float maxHalfWidth,
                                                int segs, float baseSway, float tipSway,
                                                Color baseCol, Color tipCol, Color underCol,
                                                Vector3 crownCenter)
        {
            if (segs < 3) segs = 3;
            Vector3 fwd = new Vector3(Mathf.Cos(azimuth), 0f, Mathf.Sin(azimuth));
            Vector3 side = new Vector3(-fwd.z, 0f, fwd.x);

            // Cross-section per station: LeftEdge (0), MidribSpine (1), RightEdge (2).
            int stations = segs + 1;
            int vPerSide = stations * 3;
            var topVerts = new Vector3[vPerSide];
            var topNorms = new Vector3[vPerSide];
            var topCols  = new Color[vPerSide];
            var botVerts = new Vector3[vPerSide];
            var botNorms = new Vector3[vPerSide];
            var botCols  = new Color[vPerSide];

            for (int i = 0; i < stations; i++)
            {
                float u = i / (float)segs;
                float y = 4f * midLift * u * (1f - u) + tipDrop * u * u;
                Vector3 spinePos = origin + fwd * (length * u) + Vector3.up * y;

                // Graceful leaf width envelope with subtle organic leaflet scallop wave.
                float env = Mathf.Sin(Mathf.Clamp01(u * 0.94f + 0.04f) * Mathf.PI);
                if (i == 0) env = 0.08f;
                else if (i == segs) env = 0.02f;
                float scallop = 1f + 0.10f * Mathf.Sin(u * Mathf.PI * 5f);
                float halfW = env * maxHalfWidth * scallop;
                float vDroop = halfW * 0.34f;
                float sweepFwd = halfW * 0.14f;

                Vector3 leftPos  = spinePos - side * halfW + fwd * sweepFwd - Vector3.up * vDroop;
                Vector3 rightPos = spinePos + side * halfW + fwd * sweepFwd - Vector3.up * vDroop;

                int row = i * 3;
                topVerts[row + 0] = leftPos;
                topVerts[row + 1] = spinePos + Vector3.up * 0.02f;
                topVerts[row + 2] = rightPos;

                // Slightly offset underside so shadow-caster & back-faces never z-fight.
                botVerts[row + 0] = leftPos - Vector3.up * 0.015f;
                botVerts[row + 1] = spinePos - Vector3.up * 0.02f;
                botVerts[row + 2] = rightPos - Vector3.up * 0.015f;

                float sway = Mathf.Lerp(baseSway, tipSway, Mathf.Pow(u, 1.15f));
                Color spineC = Color.Lerp(baseCol, tipCol, u * 0.85f);
                Color edgeC  = Color.Lerp(spineC, tipCol, 0.38f);
                Color underC = Color.Lerp(underCol, baseCol, u * 0.35f);

                topCols[row + 0] = WithFoliageAlpha(edgeC, sway);
                topCols[row + 1] = WithFoliageAlpha(spineC, sway * 0.95f);
                topCols[row + 2] = WithFoliageAlpha(edgeC, sway);

                botCols[row + 0] = WithFoliageAlpha(underC, sway);
                botCols[row + 1] = WithFoliageAlpha(Palette.Darker(underC, 0.12f), sway * 0.95f);
                botCols[row + 2] = WithFoliageAlpha(underC, sway);
            }

            var topTris = new int[segs * 4 * 3];
            var botTris = new int[segs * 4 * 3];
            int tTop = 0;
            int tBot = 0;

            for (int i = 0; i < segs; i++)
            {
                int r0 = i * 3;
                int r1 = (i + 1) * 3;

                // Left half (0 -> 1): Cross(r1+0 - r0+0 (+fwd), r0+1 - r0+0 (+side)) = +Y UP!
                // Wait: side = (-fwd.z, 0, fwd.x). Check fwd=(0,0,1) -> side=(-1,0,0)!
                // Then leftPos = spine - side*W = +X, rightPos = -X.
                // Cross(+fwd, +side) = Cross((0,0,1), (-1,0,0)) = (0, -1, 0) = -Y!
                // So +Y UP is Cross(+side, +fwd) -> (p00, p01, p11) & (p00, p11, p10)!
                // Let's verify: (r0+0, r0+1, r1+1): v1-v0 = +side, v2-v0 = +side + fwd.
                // Cross(+side, +side + fwd) = Cross((-1,0,0), (0,0,1)) = (0, +1, 0) = +Y UPWARD!
                topTris[tTop++] = r0 + 0; topTris[tTop++] = r0 + 1; topTris[tTop++] = r1 + 1;
                topTris[tTop++] = r0 + 0; topTris[tTop++] = r1 + 1; topTris[tTop++] = r1 + 0;

                topTris[tTop++] = r0 + 1; topTris[tTop++] = r0 + 2; topTris[tTop++] = r1 + 2;
                topTris[tTop++] = r0 + 1; topTris[tTop++] = r1 + 2; topTris[tTop++] = r1 + 1;

                // Underside (-Y downward): reverse winding!
                botTris[tBot++] = r0 + 0; botTris[tBot++] = r1 + 1; botTris[tBot++] = r0 + 1;
                botTris[tBot++] = r0 + 0; botTris[tBot++] = r1 + 0; botTris[tBot++] = r1 + 1;

                botTris[tBot++] = r0 + 1; botTris[tBot++] = r1 + 2; botTris[tBot++] = r0 + 2;
                botTris[tBot++] = r0 + 1; botTris[tBot++] = r1 + 1; botTris[tBot++] = r1 + 2;
            }

            // Compute smooth normals on upper & lower surfaces, blending softly outward from crown centre.
            for (int t = 0; t < topTris.Length; t += 3)
            {
                int i0 = topTris[t], i1 = topTris[t + 1], i2 = topTris[t + 2];
                Vector3 cn = Vector3.Cross(topVerts[i1] - topVerts[i0], topVerts[i2] - topVerts[i0]);
                topNorms[i0] += cn; topNorms[i1] += cn; topNorms[i2] += cn;
            }
            for (int t = 0; t < botTris.Length; t += 3)
            {
                int i0 = botTris[t], i1 = botTris[t + 1], i2 = botTris[t + 2];
                Vector3 cn = Vector3.Cross(botVerts[i1] - botVerts[i0], botVerts[i2] - botVerts[i0]);
                botNorms[i0] += cn; botNorms[i1] += cn; botNorms[i2] += cn;
            }

            for (int i = 0; i < vPerSide; i++)
            {
                Vector3 tn = topNorms[i].sqrMagnitude > 1e-10f ? topNorms[i].normalized : Vector3.up;
                Vector3 outC = (topVerts[i] - crownCenter);
                outC = outC.sqrMagnitude > 1e-6f ? outC.normalized : Vector3.up;
                topNorms[i] = (Vector3.Lerp(tn, outC, 0.30f) + Vector3.up * 0.25f).normalized;

                Vector3 bn = botNorms[i].sqrMagnitude > 1e-10f ? botNorms[i].normalized : Vector3.down;
                botNorms[i] = (Vector3.Lerp(bn, Vector3.down, 0.20f)).normalized;
            }

            b.AddSmoothWithNormals(topVerts, topNorms, topCols, topTris);
            b.AddSmoothWithNormals(botVerts, botNorms, botCols, botTris);
        }

        /// <summary>
        /// Smooth 20-tri rounded sphere for coconuts, date bunches, candy drops and bush flowers.
        /// Set <paramref name="sway01"/> &lt; 0 for rigid non-foliage (alpha = 1.0).
        /// </summary>
        internal static void AddSmoothBerryOrNut(SceneryMeshBuilder b, Vector3 center, Vector3 radii,
                                                 Color botCol, Color midCol, Color topCol, float sway01 = -1f)
        {
            EnsureUnitSpheres();
            int vCount = _ico0Verts.Length;
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var cols = new Color[vCount];

            for (int i = 0; i < vCount; i++)
            {
                Vector3 d = _ico0Verts[i];
                verts[i] = center + new Vector3(d.x * radii.x, d.y * radii.y, d.z * radii.z);
                norms[i] = d;
                float t = Mathf.Clamp01(d.y * 0.5f + 0.5f);
                Color c = t < 0.5f ? Color.Lerp(botCol, midCol, t * 2f) : Color.Lerp(midCol, topCol, (t - 0.5f) * 2f);
                cols[i] = sway01 >= 0f ? WithFoliageAlpha(c, sway01) : new Color(c.r, c.g, c.b, 1f);
            }

            b.AddSmoothWithNormals(verts, norms, cols, _ico0Tris);
        }

        static void AddSmoothBlossomCap(SceneryMeshBuilder b, Vector3 center, Vector3 radii,
                                        Color botCol, Color midCol, Color topCol, float sway01)
        {
            const int segs = 6;
            var verts = new Vector3[segs + 2];
            var norms = new Vector3[segs + 2];
            var cols = new Color[segs + 2];

            verts[0] = center - Vector3.up * radii.y;
            norms[0] = Vector3.down;
            cols[0] = WithFoliageAlpha(botCol, sway01);

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + 0.3f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)).normalized;
                verts[1 + j] = center + new Vector3(Mathf.Cos(a) * radii.x, 0f, Mathf.Sin(a) * radii.z);
                norms[1 + j] = d;
                cols[1 + j] = WithFoliageAlpha(midCol, sway01);
            }

            verts[segs + 1] = center + Vector3.up * radii.y;
            norms[segs + 1] = Vector3.up;
            cols[segs + 1] = WithFoliageAlpha(topCol, sway01);

            var tris = new int[segs * 6];
            int ti = 0;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[ti++] = 0; tris[ti++] = 1 + j; tris[ti++] = 1 + jNext;
                tris[ti++] = segs + 1; tris[ti++] = 1 + jNext; tris[ti++] = 1 + j;
            }
            b.AddSmoothWithNormals(verts, norms, cols, tris);
        }

        /// <summary>
        /// Smooth-shaded tapered limb/trunk (keeps alpha = 1.0 unless colour carries foliage alpha).
        /// </summary>
        internal static void AddSmoothTaperedLimb(SceneryMeshBuilder b, Vector3[] spine, float[] radii,
                                                  int segs, Color lightCol, Color darkCol, int seed,
                                                  bool shadeTopUnderCanopy = false, bool capTip = true)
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

            int vTotal = pCount * segs + (capTip ? 1 : 0);
            var verts = new Vector3[vTotal];
            var vNorms = new Vector3[vTotal];
            var cols = new Color[vTotal];

            for (int i = 0; i < pCount; i++)
            {
                float u = i / (float)Mathf.Max(1, pCount - 1);
                Vector3 c = spine[i];
                Vector3 n = normals[i];
                Vector3 bn = binormals[i];
                float rad = radii[i];

                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + u * 0.55f;
                    float gnarl = 0.92f + 0.16f * SceneryNoise.Hash(i * 13 + j, seed, 5);
                    Vector3 dir = n * Mathf.Cos(a) + bn * Mathf.Sin(a);
                    int idx = i * segs + j;
                    verts[idx] = c + dir * (rad * gnarl);
                    vNorms[idx] = dir;

                    float rootAO = SceneryNoise.SmoothStep(0.0f, 0.30f, u);
                    float canopyAO = shadeTopUnderCanopy ? Mathf.Lerp(1.0f, 0.62f, SceneryNoise.SmoothStep(0.65f, 1.0f, u)) : 1.0f;
                    float sideLight = Mathf.Clamp01(dir.y * 0.35f + 0.60f);
                    Color col = Color.Lerp(darkCol, lightCol, Mathf.Clamp01(rootAO * 0.55f + sideLight * 0.45f));
                    cols[idx] = ScaleRgb(col, canopyAO);
                }
            }

            int triCount = (pCount - 1) * segs * 6 + (capTip ? segs * 3 : 0);
            var tris = new int[triCount];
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

            if (capTip)
            {
                int tipPole = pCount * segs;
                verts[tipPole] = spine[pCount - 1] + tangents[pCount - 1] * 0.06f;
                vNorms[tipPole] = tangents[pCount - 1];
                cols[tipPole] = darkCol;
                int lastRow = (pCount - 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    tris[t++] = tipPole;
                    tris[t++] = lastRow + j;
                    tris[t++] = lastRow + jNext;
                }
            }

            b.AddSmoothWithNormals(verts, vNorms, cols, tris);
        }

        /// <summary>
        /// Smooth-shaded tapered cylinder (preserves caller alpha in <paramref name="colBot"/>/<paramref name="colTop"/>).
        /// </summary>
        internal static void AddSmoothCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                               float rBot, float rTop, int segs,
                                               Color colBot, Color colTop, bool capTop, bool capBot)
        {
            Vector3 axis = topCenter - botCenter;
            if (axis.sqrMagnitude < 1e-8f) return;
            Vector3 up = axis.normalized;
            Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(refAxis, up).normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;

            var verts = new Vector3[segs * 2];
            var norms = new Vector3[segs * 2];
            var cols = new Color[segs * 2];

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                verts[j] = botCenter + dir * rBot;
                norms[j] = dir;
                cols[j] = colBot;
                verts[segs + j] = topCenter + dir * rTop;
                norms[segs + j] = dir;
                cols[segs + j] = colTop;
            }

            var tris = new int[segs * 6];
            int ti = 0;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[ti++] = j; tris[ti++] = segs + j; tris[ti++] = segs + jNext;
                tris[ti++] = j; tris[ti++] = segs + jNext; tris[ti++] = jNext;
            }
            b.AddSmoothWithNormals(verts, norms, cols, tris);

            if (capTop)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    b.AddFlatTriangle(topCenter, verts[segs + jNext], verts[segs + j], colTop, colTop, colTop);
                }
            }
            if (capBot)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    b.AddFlatTriangle(botCenter, verts[j], verts[jNext], colBot, colBot, colBot);
                }
            }
        }

        // =====================================================================================
        //  SHARED LOW-LEVEL VERIFIED OUTWARD-WOUND ORGANIC HELPERS (kept for non-foliage props)
        // =====================================================================================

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

            {
                float n = SceneryNoise.Fbm3D(0f, -1.8f, 0f, 2, seed) * 2f - 1f;
                Vector3 p = center + new Vector3(0f, -radii.y * (1f + n * noiseAmp * 0.6f), 0f);
                verts[botIdx] = p;
                cols[botIdx] = darkCol;
            }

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

            {
                float n = SceneryNoise.Fbm3D(0f, 1.8f, 0f, 2, seed) * 2f - 1f;
                Vector3 p = center + new Vector3(0f, radii.y * (1f + n * noiseAmp * 0.7f), 0f);
                verts[topIdx] = p;
                cols[topIdx] = sunCol;
            }

            var tris = new List<int>(segs * 6 + (rings - 1) * segs * 6);

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris.Add(botIdx);
                tris.Add(1 + j);
                tris.Add(1 + jNext);
            }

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
