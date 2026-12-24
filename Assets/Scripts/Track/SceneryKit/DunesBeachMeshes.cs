using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural vertex-coloured meshes for DUNES and BEACH worlds:
    ///   - Dunes: sharp-crested sculpted golden dunes with baked ripple bands &amp; sunlit/shadow faces,
    ///     pale ochre desert rock outcrops, oasis palms &amp; spring water details, camel-free caravan
    ///     camp (striped tents, woven rugs, clay pots, cold campfire ring), half-buried ancient columns
    ///     and ruined mud-brick walls (strictly secular, no flags or text).
    ///   - Beach: leaning coconut palms in groups, beach huts on stilts, striped umbrellas &amp; loungers,
    ///     wooden pier + red-and-white striped lighthouse, lifeguard tower, rock groynes, sandcastles,
    ///     dune grass, white picket &amp; rope-and-post beach fences, and decorative shallow-aqua + foam meshes.
    /// Never touches <see cref="UnityEngine.Random"/>. All props share SceneryLit.
    /// </summary>
    public static class DunesBeachMeshes
    {
        public const float BeachFenceBayLength = 4.5f;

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
                mesh.name = "DunesBeach_" + cacheKey;
                Cache[cacheKey] = mesh;
            }
            return mesh;
        }

        static void SetSurf(SceneryMeshBuilder b, int surface, float tint = 0.55f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        // =====================================================================================
        //  PUBLIC ACCESSORS — DUNES
        // =====================================================================================

        public static Mesh SculptedDuneRidge(int variant) => GetOrCreate("DuneRidge_" + Mod(variant, 3), () => BuildSculptedDuneRidge(Mod(variant, 3)));
        public static Mesh DunesOchreOutcrop(int variant) => GetOrCreate("OchreOutcrop_" + Mod(variant, 4), () => BuildOchreOutcrop(Mod(variant, 4)));
        public static Mesh DunesOchreRock(int variant) => GetOrCreate("OchreRock_" + Mod(variant, 4), () => BuildOchreRock(Mod(variant, 4)));
        public static Mesh CaravanTent(int variant) => GetOrCreate("CaravanTent_" + Mod(variant, 3), () => BuildCaravanTent(Mod(variant, 3)));
        public static Mesh CaravanRug(int variant) => GetOrCreate("CaravanRug_" + Mod(variant, 2), () => BuildCaravanRug(Mod(variant, 2)));
        public static Mesh ClayPotCluster(int variant) => GetOrCreate("ClayPots_" + Mod(variant, 3), () => BuildClayPotCluster(Mod(variant, 3)));
        public static Mesh ColdCampfireRing() => GetOrCreate("ColdCampfire", BuildColdCampfireRing);
        public static Mesh AncientRuinedColumns(int variant) => GetOrCreate("AncientColumns_" + Mod(variant, 3), () => BuildAncientRuinedColumns(Mod(variant, 3)));
        public static Mesh RuinedMudBrickWall(int variant) => GetOrCreate("RuinedWall_" + Mod(variant, 3), () => BuildRuinedMudBrickWall(Mod(variant, 3)));
        public static Mesh OasisPalm(int variant) => SceneryMeshBuilder.BakeSurfaces
            ? GetOrCreate("OasisPalm_" + Mod(variant, 3), () => BuildRealPalmTree(Mod(variant, 3), tropicalBeach: false, far: false))
            : GetOrCreate("OasisPalm_" + Mod(variant, 3), () => BuildDesertPalm(Mod(variant, 3), tropicalBeach: false));
        public static Mesh OasisPalmFar(int variant) => SceneryMeshBuilder.BakeSurfaces
            ? GetOrCreate("OasisPalmFar_" + Mod(variant, 3), () => BuildRealPalmTree(Mod(variant, 3), tropicalBeach: false, far: true))
            : OasisPalm(variant);
        public static Mesh MudBrickHouse(int variant) => GetOrCreate("MudBrickHouse_" + Mod(variant, 3), () => BuildRealMudBrickHouse(Mod(variant, 3)));
        public static Mesh DunesRuinArch(int variant) => GetOrCreate("DunesRuinArch_" + Mod(variant, 2), () => BuildRealDunesRuinArch(Mod(variant, 2)));
        public static Mesh DryUprightGrassTuft(int variant) => GetOrCreate("DryUprightTuft_" + Mod(variant, 3), () => BuildRealDryUprightGrassTuft(Mod(variant, 3)));
        public static Mesh HalfBuriedStone(int variant, bool isBeach) => GetOrCreate((isBeach ? "HalfStoneBeach_" : "HalfStoneDunes_") + Mod(variant, 3), () => BuildRealHalfBuriedStone(Mod(variant, 3), isBeach));
        public static Mesh SandWindRipples(int variant, bool isBeach) => GetOrCreate((isBeach ? "WindRipplesBeach_" : "WindRipplesDunes_") + Mod(variant, 3), () => BuildRealSandWindRipples(Mod(variant, 3), isBeach));

        // =====================================================================================
        //  PUBLIC ACCESSORS — BEACH
        // =====================================================================================

        public static Mesh BeachCoconutPalm(int variant) => SceneryMeshBuilder.BakeSurfaces
            ? GetOrCreate("BeachPalm_" + Mod(variant, 4), () => BuildRealPalmTree(Mod(variant, 4), tropicalBeach: true, far: false))
            : GetOrCreate("BeachPalm_" + Mod(variant, 4), () => BuildDesertPalm(Mod(variant, 4), tropicalBeach: true));
        public static Mesh BeachCoconutPalmFar(int variant) => SceneryMeshBuilder.BakeSurfaces
            ? GetOrCreate("BeachPalmFar_" + Mod(variant, 4), () => BuildRealPalmTree(Mod(variant, 4), tropicalBeach: true, far: true))
            : BeachCoconutPalm(variant);
        public static Mesh BeachShellCluster(int variant) => GetOrCreate("BeachShells_" + Mod(variant, 3), () => BuildRealBeachShellCluster(Mod(variant, 3)));
        public static Mesh BeachSeaweedLine(int variant) => GetOrCreate("BeachSeaweed_" + Mod(variant, 3), () => BuildRealBeachSeaweedLine(Mod(variant, 3)));
        public static Mesh BeachFootprintTrail(int variant) => GetOrCreate("BeachFootprints_" + Mod(variant, 3), () => BuildRealBeachFootprintTrail(Mod(variant, 3)));
        public static Mesh BeachTyreTrackStrip(int variant) => GetOrCreate("BeachTyreTracks_" + Mod(variant, 2), () => BuildRealBeachTyreTrackStrip(Mod(variant, 2)));
        public static Mesh BeachStiltHut(int variant) => GetOrCreate("BeachStiltHut_" + Mod(variant, 2), () => BuildBeachStiltHut(Mod(variant, 2)));
        public static Mesh BeachUmbrellaSet(int variant) => GetOrCreate("BeachUmbrella_" + Mod(variant, 3), () => BuildBeachUmbrellaSet(Mod(variant, 3)));
        public static Mesh LifeguardTower(int variant) => GetOrCreate("LifeguardTower_" + Mod(variant, 2), () => BuildLifeguardTower(Mod(variant, 2)));
        public static Mesh StripedLighthouse() => GetOrCreate("StripedLighthouse", BuildStripedLighthouse);
        public static Mesh StripedLighthouseLamp() => GetOrCreate("StripedLighthouseLamp", BuildRealStripedLighthouseLamp);
        public static Mesh RockGroyne(int variant) => GetOrCreate("RockGroyne_" + Mod(variant, 2), () => BuildRockGroyne(Mod(variant, 2)));
        public static Mesh BeachRockyPoint(int variant) => GetOrCreate("BeachRockyPoint_" + Mod(variant, 3), () => BuildBeachRockyPoint(Mod(variant, 3)));
        public static Mesh BeachBlackRock(int variant) => GetOrCreate("BeachBlackRock_" + Mod(variant, 4), () => BuildRealBeachBlackRock(Mod(variant, 4)));
        public static Mesh BeachBlackOutcrop(int variant) => GetOrCreate("BeachBlackOutcrop_" + Mod(variant, 4), () => BuildRealBeachBlackOutcrop(Mod(variant, 4)));
        public static Mesh BeachDriftwood(int variant) => GetOrCreate("BeachDriftwood_" + Mod(variant, 3), () => BuildRealBeachDriftwood(Mod(variant, 3)));
        public static Mesh BeachedRowboat(int variant) => GetOrCreate("BeachedRowboat_" + Mod(variant, 2), () => BuildRealBeachedRowboat(Mod(variant, 2)));
        public static Mesh BeachSurfboards(int variant) => GetOrCreate("BeachSurfboards_" + Mod(variant, 2), () => BuildRealBeachSurfboards(Mod(variant, 2)));
        public static Mesh FishingNetRack(int variant) => GetOrCreate("FishingNetRack_" + Mod(variant, 2), () => BuildRealFishingNetRack(Mod(variant, 2)));
        public static Mesh Sandcastle(int variant) => GetOrCreate("Sandcastle_" + Mod(variant, 2), () => BuildSandcastle(Mod(variant, 2)));
        public static Mesh DuneGrassTuft(int variant) => GetOrCreate("DuneGrass_" + Mod(variant, 3), () => BuildDuneGrassTuft(Mod(variant, 3)));
        public static Mesh BeachPicketBay(int variant) => GetOrCreate("BeachPicket_" + Mod(variant, 3), () => BuildBeachPicketBay(Mod(variant, 3)));
        public static Mesh BeachRopeFenceBay(int variant) => GetOrCreate("BeachRopeFence_" + Mod(variant, 3), () => BuildBeachRopeFenceBay(Mod(variant, 3)));

        // =====================================================================================
        //  1. DUNES MESHES (pale gold sand, sharp crests, ripple bands, ochre rock — NO red rock)
        // =====================================================================================

        static Mesh BuildSculptedDuneRidge(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealSculptedDuneRidge(variant);
            var b = new SceneryMeshBuilder();
            int seed = 61100 + variant * 421;

            // Sunlit golden sand windward face vs soft warm amber-ochre leeward slip-face (never dark wedges!).
            Color sandCrest  = new Color(0.99f, 0.91f, 0.65f); // #FDE8A6 bright sunlit dune crest
            Color sandSunA   = new Color(0.95f, 0.83f, 0.52f); // #F2D485 warm sunlit windward gold
            Color sandSunB   = new Color(0.89f, 0.74f, 0.44f); // #E3BD70 subtle ripple trough on windward face
            Color sandFoot   = new Color(0.86f, 0.71f, 0.43f); // #DBB56E base blending cleanly into erg floor
            Color slipTop    = new Color(0.85f, 0.69f, 0.42f); // #D9B06B warm sunlit-bounce slip-face top
            Color slipMid    = new Color(0.79f, 0.62f, 0.36f); // #C99E5C gentle warm ochre slip-face mid
            Color slipFoot   = new Color(0.85f, 0.70f, 0.43f); // #D9B36E soft shadow toe

            const int lenSegs = 8; // 9 stations along X (-1..+1)
            const int profSegs = 6; // 7 cross-section stations from windward toe -> crest -> slip-face toe
            int cols = lenSegs + 1;
            int rows = profSegs + 1;

            // Profile Z positions (-Z = broad windward slope with ripple steps, 0 = smooth crest, +Z = gentle slip-face).
            float[] profZ = { -1.24f, -0.84f, -0.48f, -0.18f, 0.00f, 0.36f, 0.78f };
            float[] profH = { -0.14f,  0.22f,  0.54f,  0.84f, 1.00f, 0.48f, -0.14f };

            float crescentCurve = variant == 0 ? 0.34f : (variant == 1 ? -0.28f : 0.22f);
            float sWave = variant == 2 ? 0.16f : 0.08f;

            var verts = new Vector3[cols * rows];
            var vCols = new Color[cols * rows];

            for (int ix = 0; ix < cols; ix++)
            {
                float u = ix / (float)lenSegs; // 0..1
                float s = u * 2f - 1f;         // -1..+1
                float env = Mathf.Sin(u * Mathf.PI); // 0 at tips, 1 at center
                float crestEnv = Mathf.Pow(Mathf.Max(0f, env), 0.72f);

                // Sweeping barchan crescent horn curve + gentle S-meander along the spine.
                float spineZ = crescentCurve * (1f - s * s) + Mathf.Sin(s * Mathf.PI) * sWave;
                float xPos = s * (variant == 1 ? 1.18f : 1.05f);

                for (int iz = 0; iz < rows; iz++)
                {
                    float widthEnv = 0.30f + 0.70f * env;
                    float zPos = spineZ + profZ[iz] * widthEnv;
                    float yPos = profH[iz] < 0f
                        ? profH[iz]
                        : profH[iz] * crestEnv * (0.94f + 0.12f * SceneryNoise.Hash(ix, iz, seed));

                    int idx = ix * rows + iz;
                    verts[idx] = new Vector3(xPos, yPos, zPos);

                    // Bake windward ripple bands (iz=1..3), bright crest (iz=4), and crisp shadowed slip-face (iz=5..6).
                    Color c;
                    if (iz == 0)      c = sandFoot;
                    else if (iz == 1) c = sandSunB;
                    else if (iz == 2) c = sandSunA;
                    else if (iz == 3) c = Color.Lerp(sandSunB, sandCrest, 0.58f);
                    else if (iz == 4) c = Color.Lerp(sandSunA, sandCrest, crestEnv);
                    else if (iz == 5) c = Color.Lerp(slipMid, slipTop, 0.45f);
                    else              c = slipFoot;
                    vCols[idx] = c;
                }
            }

            // Build windward slope (smooth shaded) & leeward slip-face (sharp crease at iz = 4 crest!).
            for (int ix = 0; ix < lenSegs; ix++)
            {
                for (int iz = 0; iz < profSegs; iz++)
                {
                    int a = ix * rows + iz;
                    int bPt = ix * rows + (iz + 1);
                    int cPt = (ix + 1) * rows + (iz + 1);
                    int dPt = (ix + 1) * rows + iz;
                    // Check winding: bPt-a = +Z, cPt-a = +X+Z => Cross(+Z, +X+Z) = +Y (OUTWARD UP!).
                    b.AddFlatQuad(verts[a], verts[bPt], verts[cPt], verts[dPt],
                        vCols[a], vCols[bPt], vCols[cPt], vCols[dPt], normalUpBias: iz < 4 ? 0.22f : 0.28f);
                }
            }

            return b.ToMesh("DuneRidge_" + variant);
        }

        static Mesh BuildOchreOutcrop(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealOchreOutcrop(variant);
            var b = new SceneryMeshBuilder();
            int seed = 62100 + variant * 359;
            var rng = new System.Random(seed);

            // Warm sunlit golden-ochre sandstone benches (broad low wind-worn ledges, NEVER dark shark-fin wedges!).
            Color ochreBase = new Color(0.89f, 0.77f, 0.53f); // #E3C487 warm ochre sandstone
            Color ochreMid  = new Color(0.83f, 0.70f, 0.46f); // #D4B375 warm sandstone strata
            Color ochreSun  = new Color(0.95f, 0.86f, 0.64f); // #F2DBA3 bright sandstone cap
            Color ochreShd  = new Color(0.75f, 0.62f, 0.39f); // #BF9E63 soft warm shadow (never dark!)
            Color sandToe   = new Color(0.92f, 0.81f, 0.54f); // golden sand banked at base

            // 2-3 broad low stepped sandstone benches resting naturally in the dunes.
            int slabs = 2 + (variant & 1);
            for (int k = 0; k < slabs; k++)
            {
                bool main = k == 0;
                float rx = main ? SceneryNoise.Range(rng, 2.8f, 3.9f) : SceneryNoise.Range(rng, 1.6f, 2.5f);
                float rz = main ? SceneryNoise.Range(rng, 2.4f, 3.3f) : SceneryNoise.Range(rng, 1.4f, 2.1f);
                float h  = main ? SceneryNoise.Range(rng, 1.55f, 2.35f) : SceneryNoise.Range(rng, 0.90f, 1.45f);
                Vector3 basePos = main
                    ? new Vector3(0f, -0.45f, 0f)
                    : new Vector3((k == 1 ? -1f : 1f) * SceneryNoise.Range(rng, 1.8f, 2.8f), -0.45f, SceneryNoise.Range(rng, -1.2f, 1.2f));
                Vector3 lean = new Vector3(SceneryNoise.Range(rng, -0.04f, 0.04f), 0f, SceneryNoise.Range(rng, -0.04f, 0.04f));

                AddWindCarvedOchreBlock(b, basePos, lean, rx, h, rz, sandToe, ochreShd, ochreMid, ochreBase, ochreSun, seed + k * 71);
            }

            return b.ToMesh("OchreOutcrop_" + variant);
        }

        static Mesh BuildOchreRock(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealOchreRock(variant);
            var b = new SceneryMeshBuilder();
            int seed = 62600 + variant * 211;
            var rng = new System.Random(seed);

            Color ochreBase = variant % 2 == 0 ? new Color(0.83f, 0.69f, 0.46f) : new Color(0.76f, 0.62f, 0.39f);
            Color ochreSun  = new Color(0.90f, 0.80f, 0.57f);
            Color ochreShd  = new Color(0.62f, 0.49f, 0.30f);
            Color sandToe   = new Color(0.91f, 0.79f, 0.51f);

            AddWindCarvedOchreBlock(b, new Vector3(0f, -0.22f, 0f), new Vector3(0.06f, 0f, -0.05f),
                SceneryNoise.Range(rng, 0.85f, 1.28f), SceneryNoise.Range(rng, 0.60f, 1.02f), SceneryNoise.Range(rng, 0.75f, 1.15f),
                sandToe, ochreShd, ochreBase, ochreBase, ochreSun, seed);

            return b.ToMesh("OchreRock_" + variant);
        }

        static void AddWindCarvedOchreBlock(SceneryMeshBuilder b, Vector3 basePos, Vector3 leanXZ,
                                            float rx, float height, float rz,
                                            Color toeCol, Color darkCol, Color midCol, Color lightCol, Color sunCol, int seed)
        {
            const int segs = 7;
            const int ringCount = 4;
            float[] hs   = { 0.00f, 0.28f, 0.72f, 1.00f };
            float[] rads = { 1.18f, 1.04f, 0.94f, 0.78f };
            Color[] cols = { toeCol, darkCol, midCol, lightCol };

            var ringVerts = new Vector3[ringCount * segs];
            for (int r = 0; r < ringCount; r++)
            {
                float u = hs[r];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + (seed % 7) * 0.3f;
                    float jr = 0.84f + 0.28f * SceneryNoise.Hash(j * 11 + r * 3, seed, 5);
                    float rad = rads[r] * jr;
                    ringVerts[r * segs + j] = basePos + new Vector3(
                        Mathf.Cos(a) * rx * rad + leanXZ.x * u,
                        u * height,
                        Mathf.Sin(a) * rz * rad + leanXZ.z * u);
                }
            }

            int strips = ringCount - 1;
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    botCols[s * segs + j] = cols[s];
                    topCols[s * segs + j] = cols[s + 1];
                }
            }

            Vector3 capCenter = basePos + new Vector3(leanXZ.x, height * 1.03f, leanXZ.z);
            b.AddStratifiedLoft(ringVerts, ringCount, segs, botCols, topCols,
                capTop: true, capCenter: capCenter, capCenterCol: sunCol, capEdgeCol: lightCol, creaseCos: 0.72f);
        }

        static Mesh BuildCaravanTent(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealCaravanTent(variant);
            var b = new SceneryMeshBuilder();

            // Bold striped woven Bedouin/caravan canvas (NO flags, NO pennants, NO figures).
            Color stripeA = variant == 0
                ? new Color(0.74f, 0.21f, 0.17f) // rich desert crimson
                : (variant == 1 ? new Color(0.16f, 0.36f, 0.52f) : new Color(0.84f, 0.54f, 0.15f)); // indigo-teal or saffron
            Color stripeB = new Color(0.94f, 0.89f, 0.76f); // warm sun-bleached cream
            Color stripeC = variant == 2 ? new Color(0.68f, 0.26f, 0.16f) : new Color(0.78f, 0.56f, 0.22f);
            Color interiorDark = new Color(0.16f, 0.12f, 0.09f);
            Color woodDark = new Color(0.28f, 0.19f, 0.12f);
            Color woodLight = new Color(0.54f, 0.39f, 0.24f);
            Color ropeCol = new Color(0.66f, 0.56f, 0.38f);

            float w = variant == 0 ? 5.6f : (variant == 1 ? 4.8f : 5.2f);
            float d = variant == 0 ? 4.4f : 3.8f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float eaveH = 1.65f;
            float peakH = variant == 0 ? 3.25f : 2.95f;

            // Central wooden ridge poles & corner poles (plain tapered tops, zero flags!).
            FoliageMeshes.AddCylinder(b, new Vector3(-hw * 0.52f, -0.30f, 0f), new Vector3(-hw * 0.52f, peakH + 0.18f, 0f), 0.08f, 0.06f, 5, woodDark, woodLight, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3( hw * 0.52f, -0.30f, 0f), new Vector3( hw * 0.52f, peakH + 0.18f, 0f), 0.08f, 0.06f, 5, woodDark, woodLight, true, false);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw * 0.55f, peakH, 0f), new Vector3(hw * 0.55f, peakH, 0f), 0.06f, 0.06f, woodDark, woodLight, Vector3.up);

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 pBase = new Vector3(sx * hw, -0.25f, sz * hd);
                    Vector3 pTop = new Vector3(sx * hw, eaveH, sz * hd);
                    FoliageMeshes.AddCylinder(b, pBase, pTop, 0.06f, 0.05f, 4, woodDark, woodLight, true, false);
                    // Guy-rope peg anchored outside tent corners.
                    Vector3 peg = new Vector3(sx * (hw + 1.05f), -0.05f, sz * (hd + 0.90f));
                    GreenWorldMeshes.AddOrientedBeam(b, pTop - Vector3.up * 0.08f, peg, 0.022f, 0.022f, woodDark, ropeCol, Vector3.up);
                }
            }

            // Striped tent canopy roof sloping down front (+Z) and back (-Z) + side walls & shaded interior!
            const int stripes = 7;
            for (int s = 0; s < stripes; s++)
            {
                float u0 = s / (float)stripes;
                float u1 = (s + 1) / (float)stripes;
                float x0 = Mathf.Lerp(-hw - 0.25f, hw + 0.25f, u0);
                float x1 = Mathf.Lerp(-hw - 0.25f, hw + 0.25f, u1);

                Color c = (s % 3 == 0) ? stripeA : ((s % 3 == 1) ? stripeB : stripeC);
                Color cShd = Palette.Darker(c, 0.28f);

                // Ridge slightly dipped in middle for natural taut Bedouin tent catenary sag!
                float sag0 = Mathf.Sin(u0 * Mathf.PI) * 0.20f;
                float sag1 = Mathf.Sin(u1 * Mathf.PI) * 0.20f;
                Vector3 r0 = new Vector3(x0, peakH - sag0, 0f);
                Vector3 r1 = new Vector3(x1, peakH - sag1, 0f);
                Vector3 f0 = new Vector3(x0, eaveH,  hd + 0.25f);
                Vector3 f1 = new Vector3(x1, eaveH,  hd + 0.25f);
                Vector3 b0 = new Vector3(x0, eaveH, -hd - 0.25f);
                Vector3 b1 = new Vector3(x1, eaveH, -hd - 0.25f);

                // Front slope (+Z, +Y): r0 -> f0 -> f1 -> r1. Cross(f0-r0, f1-r0) = Cross(+Z-Y, +X+Z-Y) = (+Y, +Z)!
                b.AddFlatQuad(r0, f0, f1, r1, c, c, c, c);
                b.AddFlatQuad(r1, f1, f0, r0, interiorDark, interiorDark, interiorDark, interiorDark);

                // Back slope (-Z, +Y): b0 -> r0 -> r1 -> b1. Cross(r0-b0, r1-b0) = Cross(+Z+Y, +X+Z+Y) = (+Y, -Z)!
                b.AddFlatQuad(b0, r0, r1, b1, cShd, c, c, cShd);
                b.AddFlatQuad(b1, r1, r0, b0, interiorDark, interiorDark, interiorDark, interiorDark);

                // Back vertical cloth skirt descending to sand.
                Vector3 bBot0 = new Vector3(x0, -0.20f, -hd - 0.35f);
                Vector3 bBot1 = new Vector3(x1, -0.20f, -hd - 0.35f);
                b.AddFlatQuad(bBot0, b0, b1, bBot1, cShd, cShd, cShd, cShd);
                b.AddFlatQuad(bBot1, b1, b0, bBot0, interiorDark, interiorDark, interiorDark, interiorDark);

                // Front open-arch awning valance (short decorative fringe flap over open front entrance).
                Vector3 v0 = f0 - Vector3.up * 0.34f;
                Vector3 v1 = f1 - Vector3.up * 0.34f;
                b.AddFlatQuad(f0, v0, v1, f1, c, cShd, cShd, c);
                b.AddFlatQuad(f1, v1, v0, f0, interiorDark, interiorDark, interiorDark, interiorDark);
            }

            // Closed left (-X) and right (+X) triangular/trapezoidal side walls with warm stripe colors.
            Color sideMain = stripeA;
            Color sideShd = Palette.Darker(sideMain, 0.30f);
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * (hw + 0.16f);
                Vector3 botB = new Vector3(sx, -0.20f, -hd - 0.25f);
                Vector3 botF = new Vector3(sx, -0.20f,  hd + 0.15f);
                Vector3 topB = new Vector3(sx, eaveH, -hd - 0.25f);
                Vector3 topF = new Vector3(sx, eaveH,  hd + 0.15f);
                Vector3 pk   = new Vector3(sx, peakH, 0f);
                if (side > 0)
                {
                    b.AddFlatQuad(botB, topB, topF, botF, sideShd, sideMain, sideMain, sideShd);
                    b.AddFlatTriangle(topB, pk, topF, sideMain, stripeB, sideMain);
                    b.AddFlatQuad(botF, topF, topB, botB, interiorDark, interiorDark, interiorDark, interiorDark);
                }
                else
                {
                    b.AddFlatQuad(botF, topF, topB, botB, sideShd, sideMain, sideMain, sideShd);
                    b.AddFlatTriangle(topF, pk, topB, sideMain, stripeB, sideMain);
                    b.AddFlatQuad(botB, topB, topF, botF, interiorDark, interiorDark, interiorDark, interiorDark);
                }
            }

            // Shaded woven floor mat tucked inside the tent + stacked supply sacks inside.
            Color matCol = new Color(0.68f, 0.26f, 0.18f);
            b.AddFlatQuad(
                new Vector3(-hw + 0.3f, 0.05f, -hd + 0.3f),
                new Vector3(-hw + 0.3f, 0.05f,  hd - 0.2f),
                new Vector3( hw - 0.3f, 0.05f,  hd - 0.2f),
                new Vector3( hw - 0.3f, 0.05f, -hd + 0.3f),
                interiorDark, matCol, matCol, interiorDark);

            return b.ToMesh("CaravanTent_" + variant);
        }

        static Mesh BuildCaravanRug(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealCaravanRug(variant);
            var b = new SceneryMeshBuilder();
            Color borderCol = variant == 0 ? new Color(0.74f, 0.19f, 0.16f) : new Color(0.17f, 0.42f, 0.48f);
            Color fieldCol  = variant == 0 ? new Color(0.86f, 0.60f, 0.20f) : new Color(0.78f, 0.26f, 0.18f);
            Color centerCol = new Color(0.94f, 0.88f, 0.74f);
            Color fringeCol = new Color(0.92f, 0.87f, 0.74f);

            float hw = 1.35f;
            float hd = 1.95f;
            float y = 0.055f;

            // Outer border rug quad.
            b.AddFlatQuad(new Vector3(-hw, y, -hd), new Vector3(-hw, y, hd), new Vector3(hw, y, hd), new Vector3(hw, y, -hd),
                borderCol, borderCol, borderCol, borderCol);
            // Mid patterned inner panel.
            b.AddFlatQuad(new Vector3(-hw * 0.72f, y + 0.012f, -hd * 0.76f), new Vector3(-hw * 0.72f, y + 0.012f, hd * 0.76f),
                new Vector3(hw * 0.72f, y + 0.012f, hd * 0.76f), new Vector3(hw * 0.72f, y + 0.012f, -hd * 0.76f),
                fieldCol, fieldCol, fieldCol, fieldCol);
            // Central geometric diamond medallion.
            b.AddFlatQuad(new Vector3(0f, y + 0.022f, -hd * 0.42f), new Vector3(-hw * 0.44f, y + 0.022f, 0f),
                new Vector3(0f, y + 0.022f, hd * 0.42f), new Vector3(hw * 0.44f, y + 0.022f, 0f),
                centerCol, centerCol, centerCol, centerCol);

            // Woven cream fringe tassels at +Z and -Z ends.
            for (int end = -1; end <= 1; end += 2)
            {
                float z0 = end > 0 ? hd : -hd - 0.22f;
                float z1 = end > 0 ? hd + 0.22f : -hd;
                for (int k = 0; k < 5; k++)
                {
                    float fx0 = Mathf.Lerp(-hw + 0.08f, hw - 0.34f, k / 4f);
                    float fx1 = fx0 + 0.24f;
                    b.AddFlatQuad(new Vector3(fx0, y, z0), new Vector3(fx0, y, z1),
                        new Vector3(fx1, y, z1), new Vector3(fx1, y, z0),
                        fringeCol, fringeCol, fringeCol, fringeCol);
                }
            }

            return b.ToMesh("CaravanRug_" + variant);
        }

        static Mesh BuildClayPotCluster(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealClayPotCluster(variant);
            var b = new SceneryMeshBuilder();
            Color terraBase = new Color(0.76f, 0.44f, 0.26f);
            Color terraDark = new Color(0.46f, 0.25f, 0.14f);
            Color buffBase  = new Color(0.84f, 0.72f, 0.50f);
            Color buffDark  = new Color(0.55f, 0.44f, 0.28f);
            Color bandTeal  = new Color(0.20f, 0.48f, 0.50f);

            // Tall amphora jar.
            AddClayAmphora(b, new Vector3(-0.34f, -0.06f, 0.10f), height: 1.05f, bellyR: 0.36f,
                terraDark, terraBase, bandTeal);
            // Medium buff water jug.
            AddClayAmphora(b, new Vector3(0.36f, -0.06f, -0.14f), height: 0.78f, bellyR: 0.32f,
                buffDark, buffBase, terraBase);
            // Small companion bowl or third tipped jar.
            if (variant != 1)
            {
                AddClayAmphora(b, new Vector3(0.05f, -0.06f, 0.46f), height: 0.56f, bellyR: 0.26f,
                    terraDark, Palette.Lighter(terraBase, 0.10f), buffBase);
            }
            if (variant == 2)
            {
                // Half-buried tilted jar resting on its side in the sand.
                FoliageMeshes.AddCylinder(b, new Vector3(-0.68f, 0.14f, -0.42f), new Vector3(-0.18f, 0.30f, -0.64f),
                    0.22f, 0.16f, 6, buffDark, buffBase, true, true);
            }

            return b.ToMesh("ClayPots_" + variant);
        }

        static void AddClayAmphora(SceneryMeshBuilder b, Vector3 basePos, float height, float bellyR,
                                   Color colDark, Color colMain, Color stripeCol)
        {
            const int segs = 6;
            float y1 = height * 0.22f;
            float y2 = height * 0.58f;
            float y3 = height * 0.80f;
            float y4 = height;
            FoliageMeshes.AddCylinder(b, basePos, basePos + Vector3.up * y1, bellyR * 0.52f, bellyR * 0.94f, segs, colDark, colMain, false, false);
            FoliageMeshes.AddCylinder(b, basePos + Vector3.up * y1, basePos + Vector3.up * y2, bellyR * 0.94f, bellyR * 0.98f, segs, colMain, stripeCol, false, false);
            FoliageMeshes.AddCylinder(b, basePos + Vector3.up * y2, basePos + Vector3.up * y3, bellyR * 0.98f, bellyR * 0.44f, segs, stripeCol, colMain, false, false);
            FoliageMeshes.AddCylinder(b, basePos + Vector3.up * y3, basePos + Vector3.up * y4, bellyR * 0.44f, bellyR * 0.54f, segs, colMain, Palette.Lighter(colMain, 0.10f), true, false);
        }

        static Mesh BuildColdCampfireRing()
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealColdCampfireRing();
            var b = new SceneryMeshBuilder();
            Color stoneCol  = new Color(0.66f, 0.54f, 0.36f);
            Color stoneDark = new Color(0.38f, 0.30f, 0.19f);
            Color stoneTop  = new Color(0.79f, 0.68f, 0.48f);
            Color ashLight  = new Color(0.56f, 0.54f, 0.51f);
            Color ashDark   = new Color(0.28f, 0.26f, 0.25f);
            Color charLog   = new Color(0.18f, 0.15f, 0.13f);
            Color woodEnd   = new Color(0.42f, 0.30f, 0.19f);

            // Cold ash bed in center (no flames, no glow).
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.04f, 0f), new Vector3(0f, 0.12f, 0f),
                0.86f, 0.72f, 8, ashDark, ashLight, true, false);

            // 10 weathered ochre ring stones around the perimeter.
            const int stones = 10;
            for (int i = 0; i < stones; i++)
            {
                float a = (i / (float)stones) * (Mathf.PI * 2f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * 1.02f, -0.05f, Mathf.Sin(a) * 1.02f);
                Vector3 fwd = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                b.AddEdgingStone(pos, fwd, 0.24f, 0.30f + (i % 3) * 0.05f, 0.30f, stoneCol, stoneTop, stoneDark, 64200 + i * 29);
            }

            // 4 cold charred firewood sticks resting crossed in the cold ash.
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.72f, 0.10f, -0.25f), new Vector3(0.58f, 0.26f, 0.34f), 0.07f, 0.07f, charLog, woodEnd, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 0.66f, 0.10f, -0.44f), new Vector3(-0.48f, 0.28f, 0.42f), 0.065f, 0.065f, charLog, woodEnd, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.18f, 0.12f,  0.68f), new Vector3(0.24f, 0.24f, -0.58f), 0.06f, 0.06f, charLog, charLog, Vector3.up);

            return b.ToMesh("ColdCampfire");
        }

        static Mesh BuildAncientRuinedColumns(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealAncientRuinedColumns(variant);
            var b = new SceneryMeshBuilder();
            // Strictly secular half-buried ancient warm ochre sandstone colonnade ruins:
            // stepped rectangular sandstone flagstone stylobate, sturdy fluted columns with large
            // sculpted capitals (abacus + flared echinus + volute rolls), carved lintels & fallen drums.
            Color colSun   = new Color(0.96f, 0.88f, 0.66f); // #F5E0A8 sunlit warm sandstone
            Color colBase  = new Color(0.90f, 0.78f, 0.54f); // #E6C78A warm ochre sandstone shaft
            Color colFlute = new Color(0.82f, 0.69f, 0.45f); // #D1B073 fluted groove warm ochre
            Color colShd   = new Color(0.75f, 0.62f, 0.39f); // #BF9E63 warm bounced shadow (never dark!)
            Color paverTop = new Color(0.93f, 0.83f, 0.60f); // sunlit sandstone paving blocks
            Color paverEdg = new Color(0.80f, 0.67f, 0.44f);
            Color sandFoot = new Color(0.88f, 0.75f, 0.48f);
            Color sandBank = new Color(0.93f, 0.82f, 0.55f);
            Color sandTop  = new Color(0.97f, 0.88f, 0.62f);

            // Broad stepped rectangular warm sandstone architectural podium / flagstone floor
            // emerging cleanly out of the golden sand so aerial views immediately read architecture!
            AddWarmSandstoneBox(b, -3.95f, 3.95f, -0.55f, 0.42f, -2.35f, 2.35f, colShd, paverEdg, paverTop);
            AddWarmSandstoneBox(b, -3.55f, 3.55f,  0.38f, 0.76f, -1.95f, 1.95f, colShd, colBase, colSun);

            // Soft golden sand drift encroaching over one corner of the stepped sandstone podium.
            FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(2.15f, 0.32f, 1.35f), new Vector3(2.45f, 0.62f, 1.85f),
                segs: 7, rings: 2, noiseAmp: 0.08f, seed: 65100 + variant * 73, minY: -0.3f, maxY: 0.95f,
                sandFoot, sandBank, sandTop);

            if (variant == 0)
            {
                // Three rhythmic upright warm sandstone fluted columns with bold capitals + fallen drums.
                AddFlutedColumn(b, new Vector3(-2.55f, 0.70f, -0.20f), 5.35f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true);
                AddFlutedColumn(b, new Vector3( 0.00f, 0.70f, -0.20f), 4.65f, 0.62f, 0.54f, colShd, colFlute, colBase, colSun, withCap: true);
                AddFlutedColumn(b, new Vector3( 2.55f, 0.70f, -0.20f), 2.85f, 0.62f, 0.57f, colShd, colFlute, colBase, colSun, withCap: false);
                // Partial carved sandstone lintel beam spanning the first two capitals.
                AddWarmSandstoneBox(b, -3.45f, 0.85f, 5.30f, 5.88f, -0.92f, 0.52f, colShd, colBase, colSun);
                AddWarmSandstoneBox(b, -3.58f, 0.96f, 5.84f, 6.10f, -1.04f, 0.64f, colFlute, colSun, colSun);
                // Fallen cylindrical column drum resting on the front flagstones.
                AddCarvedDrum(b, new Vector3(0.75f, 1.14f, 1.35f), new Vector3(2.05f, 1.08f, 1.75f), 0.54f, colShd, colBase, colSun);
            }
            else if (variant == 1)
            {
                // Grand twin-bay sandstone colonnade with full sculpted capitals & heavy carved architrave!
                AddFlutedColumn(b, new Vector3(-2.45f, 0.70f, 0f), 4.85f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true);
                AddFlutedColumn(b, new Vector3( 0.00f, 0.70f, 0f), 4.85f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true);
                AddFlutedColumn(b, new Vector3( 2.45f, 0.70f, 0f), 4.85f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true);
                // Weathered carved warm sandstone lintel beam + stepped cornice resting squarely atop all three capitals.
                AddWarmSandstoneBox(b, -3.35f, 3.35f, 4.82f, 5.42f, -0.72f, 0.72f, colShd, colBase, colSun);
                AddWarmSandstoneBox(b, -3.50f, 3.50f, 5.38f, 5.66f, -0.86f, 0.86f, colFlute, colSun, colSun);
                // Low broken rectangular dwarf-wall stub connecting the rear base.
                AddWarmSandstoneBox(b, -3.25f, -0.65f, 0.72f, 1.95f, -1.75f, -1.05f, colShd, colBase, colSun);
            }
            else
            {
                // Tall hero sandstone column with full capital + two snapped drum shafts + broken L-wall stub.
                AddFlutedColumn(b, new Vector3(-2.15f, 0.70f, -0.25f), 5.65f, 0.66f, 0.56f, colShd, colFlute, colBase, colSun, withCap: true);
                AddFlutedColumn(b, new Vector3( 0.35f, 0.70f, -0.25f), 4.25f, 0.62f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true);
                AddFlutedColumn(b, new Vector3( 2.55f, 0.70f,  0.15f), 2.35f, 0.62f, 0.58f, colShd, colFlute, colBase, colSun, withCap: false);
                AddWarmSandstoneBox(b, -3.35f, -2.45f, 0.70f, 2.55f, -1.65f, 1.45f, colShd, colBase, colSun);
                AddCarvedDrum(b, new Vector3(0.95f, 1.12f, 1.30f), new Vector3(2.15f, 1.06f, 1.70f), 0.54f, colShd, colBase, colSun);
                AddCarvedDrum(b, new Vector3(-1.35f, 1.08f, 1.15f), new Vector3(-0.15f, 1.12f, 1.50f), 0.52f, colShd, colBase, colSun);
            }

            return b.ToMesh("AncientColumns_" + variant);
        }

        static void AddWarmSandstoneBox(SceneryMeshBuilder b,
                                        float minX, float maxX, float minY, float maxY, float minZ, float maxZ,
                                        Color sideBot, Color sideTop, Color topCol)
        {
            // Uses upward normal bias on vertical sandstone faces so warm desert sand bounce keeps
            // architectural ruin walls bright ochre on ALL sides instead of turning into dark wedges!
            Vector3 p000 = new Vector3(minX, minY, minZ);
            Vector3 p100 = new Vector3(maxX, minY, minZ);
            Vector3 p101 = new Vector3(maxX, minY, maxZ);
            Vector3 p001 = new Vector3(minX, minY, maxZ);

            Vector3 p010 = new Vector3(minX, maxY, minZ);
            Vector3 p110 = new Vector3(maxX, maxY, minZ);
            Vector3 p111 = new Vector3(maxX, maxY, maxZ);
            Vector3 p011 = new Vector3(minX, maxY, maxZ);

            b.AddFlatQuad(p010, p011, p111, p110, topCol, topCol, topCol, topCol, normalUpBias: 0.15f);
            b.AddFlatQuad(p100, p110, p111, p101, sideBot, sideTop, sideTop, sideBot, normalUpBias: 0.34f);
            b.AddFlatQuad(p001, p011, p010, p000, sideBot, sideTop, sideTop, sideBot, normalUpBias: 0.34f);
            b.AddFlatQuad(p101, p111, p011, p001, sideBot, sideTop, sideTop, sideBot, normalUpBias: 0.34f);
            b.AddFlatQuad(p000, p010, p110, p100, sideBot, sideTop, sideTop, sideBot, normalUpBias: 0.34f);
        }

        static void AddFlutedColumn(SceneryMeshBuilder b, Vector3 basePos, float topY, float rBot, float rTop,
                                    Color colShd, Color colFlute, Color colMain, Color colSun, bool withCap)
        {
            // 1. Broad carved square sandstone plinth & rounded torus base emerging from the stylobate.
            float plinthW = rBot * 1.62f;
            float plinthTop = basePos.y + Mathf.Min(0.68f, (topY - basePos.y) * 0.22f);
            AddWarmSandstoneBox(b,
                basePos.x - plinthW, basePos.x + plinthW,
                basePos.y - 0.12f, plinthTop,
                basePos.z - plinthW, basePos.z + plinthW,
                colShd, colMain, colSun);
            FoliageMeshes.AddCylinder(b,
                new Vector3(basePos.x, plinthTop - 0.04f, basePos.z),
                new Vector3(basePos.x, plinthTop + 0.28f, basePos.z),
                rBot * 1.26f, rBot * 1.06f, 10, colFlute, colSun, capTop: true, capBot: false);

            // 2. Real 12-sided fluted sandstone shaft (alternating raised ridges & recessed flutes) in 3 drum courses!
            float shaftStart = plinthTop + 0.24f;
            float capBaseY = withCap ? (topY - 0.92f) : topY;
            const int drums = 3;
            const int segs = 12; // 6 raised ridges alternating with 6 recessed flutes
            float drumSpan = Mathf.Max(0.35f, (capBaseY - shaftStart) / drums);

            for (int dIdx = 0; dIdx < drums; dIdx++)
            {
                float y0 = shaftStart + dIdx * drumSpan;
                float y1 = y0 + drumSpan - 0.03f;
                float u0 = dIdx / (float)drums;
                float u1 = (dIdx + 1) / (float)drums;
                float rad0 = Mathf.Lerp(rBot, rTop, u0);
                float rad1 = Mathf.Lerp(rBot, rTop, u1);

                var botRing = new Vector3[segs];
                var topRing = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float fluteMul = (j & 1) == 0 ? 1.05f : 0.90f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    botRing[j] = new Vector3(basePos.x + ca * rad0 * fluteMul, y0, basePos.z + sa * rad0 * fluteMul);
                    topRing[j] = new Vector3(basePos.x + ca * rad1 * fluteMul, y1, basePos.z + sa * rad1 * fluteMul);
                }

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Color faceBot = (j & 1) == 0 ? colMain : colFlute;
                    Color faceTop = (j & 1) == 0 ? colSun : colMain;
                    b.AddFlatQuad(botRing[j], topRing[j], topRing[jNext], botRing[jNext],
                        faceBot, faceTop, faceTop, faceBot, normalUpBias: 0.30f);
                }

                // Subtle drum-joint stone collar & broken-top cap on final drum.
                if (dIdx < drums - 1)
                {
                    FoliageMeshes.AddCylinder(b,
                        new Vector3(basePos.x, y1 - 0.02f, basePos.z),
                        new Vector3(basePos.x, y1 + 0.05f, basePos.z),
                        rad1 * 0.94f, rad1 * 0.94f, 8, colShd, colFlute, capTop: false, capBot: false);
                }
                else
                {
                    Vector3 capCenter = new Vector3(basePos.x, y1 + 0.04f, basePos.z);
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        b.AddFlatTriangle(capCenter, topRing[jNext], topRing[j], colSun, colMain, colMain);
                    }
                }
            }

            // 3. Bold sculpted sandstone architectural capital (astragal ring + wide flared echinus + large square abacus + volute scrolls)
            //    proportioned to read clearly as classical capitals from BOTH chase views and 60 m aerial views!
            if (withCap)
            {
                // Necking collar ring.
                FoliageMeshes.AddCylinder(b,
                    new Vector3(basePos.x, capBaseY - 0.04f, basePos.z),
                    new Vector3(basePos.x, capBaseY + 0.16f, basePos.z),
                    rTop * 1.18f, rTop * 1.18f, 10, colFlute, colSun, capTop: true, capBot: false);

                // Bold flared bell echinus widening prominently outward under the abacus.
                FoliageMeshes.AddCylinder(b,
                    new Vector3(basePos.x, capBaseY + 0.14f, basePos.z),
                    new Vector3(basePos.x, capBaseY + 0.56f, basePos.z),
                    rTop * 1.08f, rTop * 1.72f, 10, colFlute, colSun, capTop: true, capBot: false);

                // Large square sandstone abacus slab + carved side volute bolster rolls!
                float abW = rTop * 1.98f;
                AddWarmSandstoneBox(b,
                    basePos.x - abW, basePos.x + abW,
                    capBaseY + 0.52f, topY + 0.04f,
                    basePos.z - abW, basePos.z + abW,
                    colFlute, colMain, colSun);

                for (int sideX = -1; sideX <= 1; sideX += 2)
                {
                    float vx = basePos.x + sideX * (abW * 0.90f);
                    FoliageMeshes.AddCylinder(b,
                        new Vector3(vx, capBaseY + 0.42f, basePos.z - abW * 0.88f),
                        new Vector3(vx, capBaseY + 0.42f, basePos.z + abW * 0.88f),
                        rTop * 0.38f, rTop * 0.38f, 6, colFlute, colSun, capTop: true, capBot: true);
                }
            }
        }

        static void AddCarvedDrum(SceneryMeshBuilder b, Vector3 endA, Vector3 endB, float rad,
                                  Color colShd, Color colMain, Color colSun)
        {
            FoliageMeshes.AddCylinder(b, endA, endB, rad, rad, 10, colShd, colMain, capTop: true, capBot: true);
            Vector3 mid = (endA + endB) * 0.5f;
            Vector3 axis = (endB - endA).normalized;
            FoliageMeshes.AddCylinder(b, mid - axis * 0.06f, mid + axis * 0.06f, rad * 1.05f, rad * 1.05f, 10, colMain, colSun, capTop: false, capBot: false);
        }

        static Mesh BuildRuinedMudBrickWall(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealRuinedMudBrickWall(variant);
            var b = new SceneryMeshBuilder();
            // Bright warm sunlit ochre sandstone architectural broken wall stubs (thick rectangular ashlar
            // masonry + flat coping + flagstone floor apron — ZERO tapering wedges or dark silhouettes!).
            Color stoneMain = variant == 1 ? new Color(0.89f, 0.77f, 0.53f) : new Color(0.91f, 0.80f, 0.56f);
            Color stoneShd  = new Color(0.76f, 0.63f, 0.40f);
            Color stoneSun  = new Color(0.96f, 0.88f, 0.66f);
            Color jointCol  = new Color(0.72f, 0.59f, 0.37f);
            Color sandFoot  = new Color(0.89f, 0.76f, 0.49f);
            Color sandBank  = new Color(0.93f, 0.82f, 0.55f);
            Color sandTop   = new Color(0.97f, 0.88f, 0.62f);

            // Warm sandstone floor slab peeking beneath the broken wall stubs so aerial views read courtyard masonry!
            AddWarmSandstoneBox(b, -4.1f, 4.1f, -0.55f, 0.28f, -1.65f, 1.95f, stoneShd, stoneMain, stoneSun);

            if (variant == 0)
            {
                // Chunky broken stone gateway: two thick rectangular sandstone piers + flat lintel + low broken stub.
                AddWarmSandstoneBox(b, -3.7f, -1.6f, 0.22f, 2.75f, -0.64f, 0.64f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b, -3.86f, -1.44f, 2.70f, 3.04f, -0.78f, 0.78f, jointCol, stoneSun, stoneSun);
                AddWarmSandstoneBox(b, -1.6f,  0.8f, 0.22f, 0.92f, -0.58f, 0.58f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b,  0.8f,  2.8f, 0.22f, 2.65f, -0.64f, 0.64f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b, -1.85f, 2.95f, 2.60f, 3.12f, -0.74f, 0.74f, jointCol, stoneSun, stoneSun);
                // Short rectangular broken stub continuing on the right.
                AddWarmSandstoneBox(b,  2.8f,  3.85f, 0.22f, 1.38f, -0.58f, 0.58f, stoneShd, stoneMain, stoneSun);
            }
            else if (variant == 1)
            {
                // Chunky L-shaped broken sandstone courtyard corner with flat rectangular coping & square corner pier.
                AddWarmSandstoneBox(b, -3.85f, -2.55f, 0.22f, 2.85f, -0.72f, 0.72f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b, -3.98f, -2.42f, 2.80f, 3.10f, -0.86f, 0.86f, jointCol, stoneSun, stoneSun);
                AddWarmSandstoneBox(b, -2.55f,  0.65f, 0.22f, 2.05f, -0.60f, 0.60f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b, -2.62f,  0.72f, 2.00f, 2.26f, -0.68f, 0.68f, jointCol, stoneSun, stoneSun);
                AddWarmSandstoneBox(b,  0.65f,  3.45f, 0.22f, 1.25f, -0.58f, 0.58f, stoneShd, stoneMain, stoneSun);
                // Thick perpendicular courtyard return wall stub.
                AddWarmSandstoneBox(b, -3.85f, -2.65f, 0.22f, 2.25f, 0.68f, 3.25f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b, -3.96f, -2.54f, 2.20f, 2.48f, 0.62f, 3.36f, jointCol, stoneSun, stoneSun);
            }
            else
            {
                // Coursed sandstone colonnade wall stub with two prominent square pilasters & a short attached fluted half-column!
                AddWarmSandstoneBox(b, -3.65f,  3.45f, 0.22f, 1.55f, -0.62f, 0.62f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b, -2.45f,  1.65f, 1.52f, 2.35f, -0.58f, 0.58f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b, -2.58f,  1.78f, 2.30f, 2.60f, -0.72f, 0.72f, jointCol, stoneSun, stoneSun);
                // Broad engaged square architectural pilasters.
                AddWarmSandstoneBox(b, -3.65f, -2.55f, 0.22f, 2.85f, -0.76f, 0.76f, stoneShd, stoneMain, stoneSun);
                AddWarmSandstoneBox(b,  1.65f,  2.75f, 0.22f, 2.45f, -0.76f, 0.76f, stoneShd, stoneMain, stoneSun);
                // Companion snapped column drum resting flat on the sandstone apron.
                AddCarvedDrum(b, new Vector3(-0.95f, 0.74f, 1.45f), new Vector3(0.45f, 0.74f, 1.62f), 0.48f, stoneShd, stoneMain, stoneSun);
            }

            // Gentle golden sand bank against one flank (kept low so the crisp masonry stays unmistakable).
            FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(1.15f, 0.16f, 1.10f), new Vector3(2.85f, 0.65f, 1.35f),
                segs: 6, rings: 2, noiseAmp: 0.08f, seed: 66300 + variant * 47, minY: -0.3f, maxY: 0.9f,
                sandFoot, sandBank, sandTop);

            return b.ToMesh("RuinedWall_" + variant);
        }

        // =====================================================================================
        //  SHARED PALM TREE BUILDER (Oasis Date Palms + Dramatic Leaning Tropical Beach Palms)
        // =====================================================================================

        static Mesh BuildDesertPalm(int variant, bool tropicalBeach)
        {
            var b = new SceneryMeshBuilder();
            int seed = (tropicalBeach ? 67200 : 66800) + variant * 521;
            var rng = new System.Random(seed);

            // Every palm variant leans strictly along local +Z (single trunk, ZERO twin crossing trunks!)
            // so grove placement can orient every tree strictly radially outward without EVER crossing!
            Color barkDark = tropicalBeach ? new Color(0.36f, 0.28f, 0.20f) : new Color(0.32f, 0.23f, 0.14f);
            Color barkSun  = tropicalBeach ? new Color(0.64f, 0.53f, 0.37f) : new Color(0.58f, 0.44f, 0.27f);
            Color leafDark = tropicalBeach ? new Color(0.11f, 0.40f, 0.14f) : new Color(0.18f, 0.38f, 0.15f);
            Color leafMid  = tropicalBeach ? new Color(0.20f, 0.58f, 0.20f) : new Color(0.27f, 0.50f, 0.20f);
            Color leafSun  = tropicalBeach ? new Color(0.38f, 0.72f, 0.25f) : new Color(0.42f, 0.62f, 0.26f);
            Color nutCol   = tropicalBeach ? new Color(0.36f, 0.22f, 0.11f) : new Color(0.88f, 0.52f, 0.12f);

            float height = tropicalBeach
                ? (variant == 0 ? 11.2f : (variant == 1 ? 12.6f : (variant == 2 ? 9.6f : 8.6f)))
                : (variant == 0 ? 10.6f : (variant == 1 ? 12.4f : 9.4f));
            float leanAmt = tropicalBeach
                ? (variant == 0 ? 2.15f : (variant == 1 ? 1.55f : (variant == 2 ? 2.40f : 1.75f)))
                : (variant == 0 ? 1.35f : (variant == 1 ? 0.95f : 1.75f));
            Vector3 leanDir = Vector3.forward;

            const int rings = 7;
            const int segs = 6;
            Vector3 crownPos = Vector3.zero;
            for (int r = 0; r < rings; r++)
            {
                float u0 = r / (float)rings;
                float u1 = (r + 1) / (float)rings;
                float y0 = Mathf.Lerp(-0.55f, height, u0);
                float y1 = Mathf.Lerp(-0.55f, height, u1);
                float b0 = Mathf.Pow(u0, 0.85f) * Mathf.Sin(u0 * Mathf.PI * 0.68f) * leanAmt;
                float b1 = Mathf.Pow(u1, 0.85f) * Mathf.Sin(u1 * Mathf.PI * 0.68f) * leanAmt;

                Vector3 p0 = leanDir * b0 + Vector3.up * y0;
                Vector3 p1 = leanDir * b1 + Vector3.up * y1;
                float baseR = Mathf.Lerp(0.40f, 0.21f, Mathf.Pow(u0, 0.65f)) * (r == 0 ? 1.26f : 1.0f);
                Color cBot = Color.Lerp(barkDark, barkSun, u0 * 0.35f);
                Color cTop = Color.Lerp(barkSun, new Color(0.82f, 0.73f, 0.55f), 0.14f);

                FoliageMeshes.AddSmoothCylinder(b, p0, p1, baseR * 0.90f, baseR * 1.08f, segs, cBot, cTop, r == rings - 1, false);
                crownPos = p1;
            }

            // Smooth rounded coconuts (Beach) or hanging golden date clusters (Dunes oasis) (60 tris).
            for (int cIdx = 0; cIdx < 3; cIdx++)
            {
                float a = cIdx * 2.1f + variant * 0.6f;
                Vector3 cp = crownPos + new Vector3(Mathf.Cos(a) * 0.42f, -0.36f, Mathf.Sin(a) * 0.42f);
                Vector3 cr = tropicalBeach ? new Vector3(0.23f, 0.27f, 0.23f) : new Vector3(0.25f, 0.39f, 0.25f);
                FoliageMeshes.AddSmoothBerryOrNut(b, cp, cr,
                    Palette.Darker(nutCol, 0.35f), nutCol, Palette.Lighter(nutCol, 0.18f), sway01: 0.14f);
            }

            // Crown of 11 smooth 5-segment arching ribbed fronds (440 tris -> 590 tris total <= 900)!
            const int upperCount = 5;
            const int lowerCount = 6;
            Vector3 crownCenter = crownPos + Vector3.up * 0.40f;
            Color underDark = Palette.Darker(leafDark, 0.22f);

            for (int f = 0; f < upperCount; f++)
            {
                float az = (f / (float)upperCount) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.20f, 0.20f);
                FoliageMeshes.AddSmoothPalmFrond(b, crownPos + Vector3.up * 0.20f, az,
                    SceneryNoise.Range(rng, 2.95f, 3.65f), SceneryNoise.Range(rng, 1.30f, 1.78f),
                    SceneryNoise.Range(rng, -0.18f, 0.25f), 0.78f,
                    segs: 5, baseSway: 0.14f, tipSway: 0.88f,
                    leafMid, leafSun, Palette.Darker(leafDark, 0.16f), crownCenter);
            }
            for (int f = 0; f < lowerCount; f++)
            {
                float az = (f / (float)lowerCount) * (Mathf.PI * 2f) + 0.35f + SceneryNoise.Range(rng, -0.18f, 0.18f);
                FoliageMeshes.AddSmoothPalmFrond(b, crownPos + Vector3.up * 0.05f, az,
                    SceneryNoise.Range(rng, 3.55f, 4.45f), SceneryNoise.Range(rng, 0.72f, 1.12f),
                    SceneryNoise.Range(rng, -1.35f, -0.75f), 0.92f,
                    segs: 5, baseSway: 0.14f, tipSway: 0.92f,
                    leafDark, leafMid, underDark, crownCenter);
            }

            return b.ToMesh((tropicalBeach ? "BeachPalm_" : "OasisPalm_") + variant);
        }

        // =====================================================================================
        //  2. BEACH MESHES — Huts on Stilts, Umbrellas & Loungers, Pier, Striped Lighthouse,
        //     Lifeguard Tower, Rock Groynes, Sandcastles, Dune Grass, Beach Fences
        // =====================================================================================

        static Mesh BuildBeachStiltHut(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealBeachStiltHut(variant);
            var b = new SceneryMeshBuilder();
            Color stiltDark = new Color(0.28f, 0.21f, 0.14f);
            Color stiltMid  = new Color(0.50f, 0.39f, 0.26f);
            Color deckSun   = new Color(0.74f, 0.61f, 0.42f);
            Color wallCol   = variant == 0 ? new Color(0.95f, 0.91f, 0.80f) : new Color(0.72f, 0.90f, 0.88f);
            Color wallShd   = Palette.Darker(wallCol, 0.24f);
            Color trimCol   = variant == 0 ? new Color(0.18f, 0.64f, 0.72f) : new Color(0.90f, 0.42f, 0.34f);
            Color thatchDk  = new Color(0.56f, 0.43f, 0.21f);
            Color thatchSun = new Color(0.84f, 0.70f, 0.38f);
            Color recess    = new Color(0.14f, 0.12f, 0.11f);

            const float deckY = 2.05f;
            const float hw = 2.55f;
            const float hd = 2.65f;
            const float porchZ = 1.45f;

            // 6 sturdy wooden stilts plunged deep (-2.4 m) so huts stand cleanly in shallow water or sloped sand.
            float[] stiltXs = { -hw + 0.22f, hw - 0.22f };
            float[] stiltZs = { -hd + 0.25f, 0.25f, hd + porchZ - 0.22f };
            for (int ix = 0; ix < stiltXs.Length; ix++)
            {
                for (int iz = 0; iz < stiltZs.Length; iz++)
                {
                    FoliageMeshes.AddCylinder(b, new Vector3(stiltXs[ix], -2.40f, stiltZs[iz]),
                        new Vector3(stiltXs[ix], deckY, stiltZs[iz]), 0.16f, 0.13f, 5, stiltDark, stiltMid, false, false);
                }
            }

            // Wooden plank deck + open front porch overlooking the beach/cove (+Z).
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.15f, hw + 0.15f, deckY - 0.20f, deckY, -hd - 0.15f, hd + porchZ,
                stiltDark, stiltMid, deckSun, includeBottom: true);

            // Front porch timber handrail + 4 wooden steps descending to the sand/water.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw - 0.10f);
                FoliageMeshes.AddCylinder(b, new Vector3(px, deckY, hd + porchZ - 0.15f),
                    new Vector3(px, deckY + 2.55f, hd + porchZ - 0.15f), 0.10f, 0.09f, 5, stiltDark, stiltMid, false, false);
                GreenWorldMeshes.AddAxisBox(b, px - 0.05f, px + 0.05f, deckY + 0.85f, deckY + 0.96f, hd, hd + porchZ - 0.12f,
                    stiltDark, stiltMid, deckSun);
            }
            for (int st = 0; st < 4; st++)
            {
                float sy = deckY - (st + 1) * 0.46f;
                float sz = hd + porchZ + 0.12f + st * 0.42f;
                GreenWorldMeshes.AddAxisBox(b, -0.78f, 0.78f, sy - 0.08f, sy + 0.06f, sz - 0.16f, sz + 0.16f,
                    stiltDark, stiltMid, deckSun);
            }

            // Main beach hut timber cabin body.
            float wallTop = deckY + 2.65f;
            float peakY = wallTop + 2.35f;
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.25f, hw - 0.25f, deckY, wallTop, -hd + 0.20f, hd - 0.10f,
                wallShd, wallCol, wallCol);

            // Front doorway + colourful tropical shuttered window.
            GreenWorldMeshes.AddAxisBox(b, -0.62f, 0.62f, deckY, deckY + 2.15f, hd - 0.12f, hd + 0.04f,
                Palette.Darker(trimCol, 0.25f), trimCol, trimCol);
            b.AddFlatQuad(
                new Vector3( 0.48f, deckY + 0.06f, hd + 0.06f), new Vector3( 0.48f, deckY + 2.02f, hd + 0.06f),
                new Vector3(-0.48f, deckY + 2.02f, hd + 0.06f), new Vector3(-0.48f, deckY + 0.06f, hd + 0.06f),
                recess, recess, recess, recess);

            // Side painted window trims.
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * (hw - 0.24f);
                GreenWorldMeshes.AddAxisBox(b, side > 0 ? sx - 0.02f : sx - 0.12f, side > 0 ? sx + 0.12f : sx + 0.02f,
                    deckY + 0.95f, deckY + 1.95f, -0.65f, 0.65f, Palette.Darker(trimCol, 0.25f), trimCol, trimCol);
            }

            // Thick overhanging golden palm-thatch gable roof sheltering the porch too!
            float eaveX = hw + 0.72f;
            float eaveY = wallTop - 0.42f;
            float zBack = -hd - 0.55f;
            float zFront = hd + porchZ + 0.48f;
            // Front & back gable triangles.
            b.AddFlatTriangle(new Vector3( hw - 0.25f, wallTop,  hd - 0.10f), new Vector3(0f, peakY,  hd - 0.10f), new Vector3(-hw + 0.25f, wallTop,  hd - 0.10f), wallShd, wallCol, wallShd);
            b.AddFlatTriangle(new Vector3(-hw + 0.25f, wallTop, -hd + 0.20f), new Vector3(0f, peakY, -hd + 0.20f), new Vector3( hw - 0.25f, wallTop, -hd + 0.20f), wallShd, wallCol, wallShd);

            // Left (-X, +Y) & Right (+X, +Y) thatched slopes + underside + chunky thatched ridge cap.
            Vector3 l0 = new Vector3(-eaveX, eaveY, zBack);
            Vector3 l1 = new Vector3(-eaveX, eaveY, zFront);
            Vector3 p0 = new Vector3(0f, peakY + 0.22f, zBack);
            Vector3 p1 = new Vector3(0f, peakY + 0.22f, zFront);
            Vector3 r0 = new Vector3( eaveX, eaveY, zBack);
            Vector3 r1 = new Vector3( eaveX, eaveY, zFront);

            b.AddFlatQuad(l0, l1, p1, p0, thatchDk, thatchDk, thatchSun, thatchSun);
            b.AddFlatQuad(l0 - Vector3.up * 0.24f, p0 - Vector3.up * 0.24f, p1 - Vector3.up * 0.24f, l1 - Vector3.up * 0.24f, thatchDk, thatchDk, thatchDk, thatchDk);
            b.AddFlatQuad(p0, p1, r1, r0, thatchSun, thatchSun, thatchDk, thatchDk);
            b.AddFlatQuad(p0 - Vector3.up * 0.24f, r0 - Vector3.up * 0.24f, r1 - Vector3.up * 0.24f, p1 - Vector3.up * 0.24f, thatchDk, thatchDk, thatchDk, thatchDk);
            GreenWorldMeshes.AddOrientedBeam(b, p0, p1, 0.18f, 0.16f, thatchDk, thatchSun, Vector3.up);

            return b.ToMesh("BeachStiltHut_" + variant);
        }

        static Mesh BuildBeachUmbrellaSet(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealBeachUmbrellaSet(variant);
            var b = new SceneryMeshBuilder();
            Color stripeA = variant == 0
                ? new Color(0.94f, 0.26f, 0.24f) // bright coral-red
                : (variant == 1 ? new Color(0.98f, 0.78f, 0.14f) : new Color(0.12f, 0.68f, 0.84f)); // sunny gold or turquoise
            Color stripeB = new Color(0.98f, 0.98f, 0.96f); // crisp beach white
            Color towelCol = variant == 0 ? new Color(0.16f, 0.74f, 0.82f) : (variant == 1 ? new Color(0.94f, 0.36f, 0.34f) : new Color(0.98f, 0.76f, 0.18f));
            Color woodDark = new Color(0.42f, 0.31f, 0.19f);
            Color woodSun  = new Color(0.76f, 0.63f, 0.44f);
            Color poleCol  = new Color(0.84f, 0.85f, 0.86f);

            // Slightly tilted striped beach umbrella (8 bold alternating panels!).
            Vector3 poleBot = new Vector3(0f, -0.35f, 0f);
            Vector3 poleTop = new Vector3(0.22f, 2.48f, -0.10f);
            FoliageMeshes.AddCylinder(b, poleBot, poleTop, 0.055f, 0.05f, 5, woodDark, poleCol, true, false);

            const int segs = 8;
            Vector3 apex = poleTop + Vector3.up * 0.32f;
            var rim = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                rim[j] = poleTop + new Vector3(Mathf.Cos(a) * 1.72f, -0.44f, Mathf.Sin(a) * 1.72f);
            }
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Color c = (j & 1) == 0 ? stripeA : stripeB;
                Color cShd = Palette.Darker(c, 0.26f);
                b.AddFlatTriangle(apex, rim[jNext], rim[j], c, c, c, normalUpBias: 0.25f);
                b.AddFlatTriangle(poleTop, rim[j], rim[jNext], cShd, cShd, cShd);
            }

            // Two wooden slatted beach loungers beside the umbrella with colourful draped towels!
            AddBeachLounger(b, new Vector3(-1.05f, 0f, 0.85f), woodDark, woodSun, towelCol);
            if (variant != 2)
                AddBeachLounger(b, new Vector3( 1.05f, 0f, 0.95f), woodDark, woodSun, stripeA);

            return b.ToMesh("BeachUmbrella_" + variant);
        }

        static void AddBeachLounger(SceneryMeshBuilder b, Vector3 pos, Color woodDark, Color woodSun, Color towelCol)
        {
            // Flat wooden frame + angled backrest + bright draped beach towel.
            GreenWorldMeshes.AddAxisBox(b, pos.x - 0.38f, pos.x + 0.38f, 0.26f, 0.35f, pos.z - 0.65f, pos.z + 0.95f, woodDark, woodSun, woodSun);
            GreenWorldMeshes.AddAxisBox(b, pos.x - 0.34f, pos.x - 0.26f, -0.05f, 0.28f, pos.z - 0.56f, pos.z - 0.48f, woodDark, woodDark, woodSun);
            GreenWorldMeshes.AddAxisBox(b, pos.x + 0.26f, pos.x + 0.34f, -0.05f, 0.28f, pos.z - 0.56f, pos.z - 0.48f, woodDark, woodDark, woodSun);
            GreenWorldMeshes.AddAxisBox(b, pos.x - 0.34f, pos.x - 0.26f, -0.05f, 0.28f, pos.z + 0.78f, pos.z + 0.86f, woodDark, woodDark, woodSun);
            GreenWorldMeshes.AddAxisBox(b, pos.x + 0.26f, pos.x + 0.34f, -0.05f, 0.28f, pos.z + 0.78f, pos.z + 0.86f, woodDark, woodDark, woodSun);

            // Angled backrest.
            GreenWorldMeshes.AddOrientedBeam(b,
                new Vector3(pos.x, 0.34f, pos.z - 0.55f),
                new Vector3(pos.x, 0.92f, pos.z - 1.15f),
                0.36f, 0.045f, woodDark, towelCol, Vector3.up);
            // Bright towel on main cushion.
            b.AddFlatQuad(
                new Vector3(pos.x - 0.33f, 0.365f, pos.z - 0.52f),
                new Vector3(pos.x - 0.33f, 0.365f, pos.z + 0.82f),
                new Vector3(pos.x + 0.33f, 0.365f, pos.z + 0.82f),
                new Vector3(pos.x + 0.33f, 0.365f, pos.z - 0.52f),
                towelCol, towelCol, Palette.Lighter(towelCol, 0.10f), Palette.Lighter(towelCol, 0.10f));
        }

        static Mesh BuildLifeguardTower(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealLifeguardTower(variant);
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.36f, 0.28f, 0.19f);
            Color woodLight = new Color(0.66f, 0.54f, 0.38f);
            Color paintWhite = new Color(0.95f, 0.95f, 0.93f);
            Color paintShd  = new Color(0.75f, 0.78f, 0.80f);
            Color accent    = variant == 0 ? new Color(0.10f, 0.64f, 0.78f) : new Color(0.90f, 0.26f, 0.22f);
            Color accentDk  = Palette.Darker(accent, 0.30f);
            Color buoyRed   = new Color(0.94f, 0.20f, 0.18f);
            Color interior  = new Color(0.16f, 0.19f, 0.22f);

            const float deckY = 2.65f;
            const float hw = 1.65f;
            const float hd = 1.65f;

            // 4 sturdy splayed stilt legs + X-bracing.
            Vector2[] botC = { new Vector2(-1.85f, -1.85f), new Vector2(1.85f, -1.85f), new Vector2(1.85f, 1.85f), new Vector2(-1.85f, 1.85f) };
            Vector2[] topC = { new Vector2(-1.45f, -1.45f), new Vector2(1.45f, -1.45f), new Vector2(1.45f, 1.45f), new Vector2(-1.45f, 1.45f) };
            for (int c = 0; c < 4; c++)
            {
                GreenWorldMeshes.AddOrientedBeam(b,
                    new Vector3(botC[c].x, -0.50f, botC[c].y),
                    new Vector3(topC[c].x, deckY, topC[c].y),
                    0.11f, 0.11f, woodDark, woodLight, Vector3.right);
            }
            // Cross braces on left & right sides.
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-1.75f, 0.35f, -1.75f), new Vector3(-1.52f, deckY - 0.15f, 1.52f), 0.06f, 0.07f, woodDark, woodLight, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 1.75f, 0.35f, -1.75f), new Vector3( 1.52f, deckY - 0.15f, 1.52f), 0.06f, 0.07f, woodDark, woodLight, Vector3.up);

            // Front slatted wooden access ladder (+Z).
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.42f, -0.25f, hd + 1.05f), new Vector3(-0.42f, deckY + 0.08f, hd + 0.15f), 0.055f, 0.055f, woodDark, woodLight, Vector3.right);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 0.42f, -0.25f, hd + 1.05f), new Vector3( 0.42f, deckY + 0.08f, hd + 0.15f), 0.055f, 0.055f, woodDark, woodLight, Vector3.right);
            for (int r = 0; r < 6; r++)
            {
                float u = (r + 0.5f) / 6f;
                float ry = Mathf.Lerp(0.15f, deckY - 0.18f, u);
                float rz = Mathf.Lerp(hd + 0.95f, hd + 0.22f, u);
                GreenWorldMeshes.AddAxisBox(b, -0.40f, 0.40f, ry - 0.04f, ry + 0.04f, rz - 0.05f, rz + 0.05f, woodDark, woodLight, woodLight);
            }

            // Observation deck + wrap-around white safety handrail.
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.25f, hw + 0.25f, deckY - 0.16f, deckY, -hd - 0.25f, hd + 0.55f,
                woodDark, woodLight, woodLight, includeBottom: true);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.15f, hw + 0.15f, deckY + 0.92f, deckY + 1.04f, hd + 0.42f, hd + 0.54f,
                paintShd, paintWhite, paintWhite);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.22f, -hw - 0.10f, deckY + 0.92f, deckY + 1.04f, -hd, hd + 0.52f, paintShd, paintWhite, paintWhite);
            GreenWorldMeshes.AddAxisBox(b,  hw + 0.10f,  hw + 0.22f, deckY + 0.92f, deckY + 1.04f, -hd, hd + 0.52f, paintShd, paintWhite, paintWhite);

            // Lifeguard watch booth: lower painted cabin + dark open viewing band + sloped roof (NO text, NO flags!).
            float waistY = deckY + 1.25f;
            float topY = deckY + 2.55f;
            GreenWorldMeshes.AddAxisBox(b, -1.28f, 1.28f, deckY, waistY, -1.28f, 1.18f, paintShd, paintWhite, paintWhite);
            GreenWorldMeshes.AddAxisBox(b, -1.32f, 1.32f, deckY + 0.42f, deckY + 0.78f, -1.32f, 1.22f, accentDk, accent, accent); // crisp stripe band
            GreenWorldMeshes.AddAxisBox(b, -1.16f, 1.16f, waistY, topY, -1.16f, 1.06f, interior, interior, interior);
            // 4 white corner window posts.
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    GreenWorldMeshes.AddAxisBox(b, sx * 1.18f - 0.10f, sx * 1.18f + 0.10f, waistY, topY + 0.15f,
                        sz * 1.08f - 0.10f, sz * 1.08f + 0.10f, paintShd, paintWhite, paintWhite);

            // Sloped overhanging coastal sun-roof.
            Vector3 bL = new Vector3(-1.82f, topY + 0.12f, -1.78f);
            Vector3 bR = new Vector3( 1.82f, topY + 0.12f, -1.78f);
            Vector3 fL = new Vector3(-1.82f, topY + 0.58f,  1.88f);
            Vector3 fR = new Vector3( 1.82f, topY + 0.58f,  1.88f);
            b.AddFlatQuad(bL, fL, fR, bR, accentDk, accent, accent, accentDk);
            b.AddFlatQuad(bR - Vector3.up * 0.16f, fR - Vector3.up * 0.16f, fL - Vector3.up * 0.16f, bL - Vector3.up * 0.16f, accentDk, accentDk, accentDk, accentDk);

            // Bright red-and-white lifebuoy ring hung on the front handrail (+Z)!
            Vector3 buoyC = new Vector3(1.12f, deckY + 0.66f, hd + 0.58f);
            const int bSegs = 8;
            for (int k = 0; k < bSegs; k++)
            {
                float a0 = (k / (float)bSegs) * (Mathf.PI * 2f);
                float a1 = ((k + 1) / (float)bSegs) * (Mathf.PI * 2f);
                Vector3 p0 = buoyC + new Vector3(Mathf.Cos(a0) * 0.34f, Mathf.Sin(a0) * 0.34f, 0f);
                Vector3 p1 = buoyC + new Vector3(Mathf.Cos(a1) * 0.34f, Mathf.Sin(a1) * 0.34f, 0f);
                Color bc = (k & 1) == 0 ? buoyRed : paintWhite;
                GreenWorldMeshes.AddOrientedBeam(b, p0, p1, 0.06f, 0.07f, Palette.Darker(bc, 0.25f), bc, Vector3.forward);
            }

            return b.ToMesh("LifeguardTower_" + variant);
        }

        public static Mesh BuildWoodenPierMesh(float length)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealWoodenPierMesh(length);
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.28f, 0.22f, 0.16f);
            Color woodWet   = new Color(0.18f, 0.18f, 0.16f);
            Color plankA    = new Color(0.68f, 0.57f, 0.41f);
            Color plankB    = new Color(0.60f, 0.49f, 0.35f);
            Color ropeCol   = new Color(0.76f, 0.68f, 0.48f);
            Color boatRed   = new Color(0.86f, 0.28f, 0.24f);
            Color boatWhite = new Color(0.95f, 0.95f, 0.92f);

            const float hw = 2.75f;
            float clampedLen = Mathf.Clamp(length, 16f, 52f);

            // Longitudinal heavy stringer beams underneath the pier deck.
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.25f, -hw + 0.55f, -0.34f, -0.02f, -2.0f, clampedLen, woodDark, woodDark, woodDark);
            GreenWorldMeshes.AddAxisBox(b,  hw - 0.55f,  hw - 0.25f, -0.34f, -0.02f, -2.0f, clampedLen, woodDark, woodDark, woodDark);

            // Individual weathered wooden deck planks spanning Z = -2..clampedLen.
            const float plankStep = 1.15f;
            int plankCount = Mathf.CeilToInt((clampedLen + 2.0f) / plankStep);
            for (int p = 0; p < plankCount; p++)
            {
                float z0 = -2.0f + p * plankStep;
                float z1 = Mathf.Min(clampedLen, z0 + plankStep * 0.90f);
                Color pc = (p & 1) == 0 ? plankA : plankB;
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, -0.04f, 0.12f, z0, z1, woodDark, pc, Palette.Lighter(pc, 0.08f));
            }

            // Sturdy cylindrical timber pilings plunging down -4.2 m into the seabed every 4.5 m + bollards & sagging ropes!
            const float pileStep = 4.5f;
            int pileRows = Mathf.FloorToInt(clampedLen / pileStep);
            for (int r = 0; r <= pileRows; r++)
            {
                float pz = r * pileStep;
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (hw - 0.20f);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, -4.20f, pz), new Vector3(px, 1.05f, pz),
                        0.22f, 0.18f, 6, woodWet, plankB, true, false);
                    // Sagging hemp rail rope to next piling.
                    if (r < pileRows)
                    {
                        float nextZ = (r + 1) * pileStep;
                        float midZ = (pz + nextZ) * 0.5f;
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 0.88f, pz), new Vector3(px, 0.66f, midZ), 0.04f, 0.04f, woodDark, ropeCol, Vector3.up);
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 0.66f, midZ), new Vector3(px, 0.88f, nextZ), 0.04f, 0.04f, woodDark, ropeCol, Vector3.up);
                    }
                }
            }

            // Wider end pier-head platform (T-head) for mooring & framing the lighthouse!
            float headZ0 = clampedLen - 3.0f;
            float headZ1 = clampedLen + 3.8f;
            GreenWorldMeshes.AddAxisBox(b, -hw - 1.6f, hw + 1.6f, -0.10f, 0.14f, headZ0, headZ1, woodDark, plankB, plankA);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                FoliageMeshes.AddCylinder(b, new Vector3(sx * (hw + 1.25f), -4.20f, headZ1 - 0.35f),
                    new Vector3(sx * (hw + 1.25f), 1.15f, headZ1 - 0.35f), 0.24f, 0.20f, 6, woodWet, plankA, true, false);
            }

            // Cute painted wooden coastal rowboat bobbing quietly alongside the pier!
            Vector3 boatC = new Vector3(hw + 2.15f, -1.35f, clampedLen * 0.56f);
            GreenWorldMeshes.AddAxisBox(b, boatC.x - 0.85f, boatC.x + 0.85f, boatC.y - 0.22f, boatC.y + 0.42f,
                boatC.z - 2.1f, boatC.z + 2.1f, boatRed, boatWhite, plankA);
            GreenWorldMeshes.AddAxisBox(b, boatC.x - 0.72f, boatC.x + 0.72f, boatC.y + 0.26f, boatC.y + 0.36f,
                boatC.z - 0.22f, boatC.z + 0.22f, woodDark, plankA, plankA);

            return b.ToMesh("WoodenPier_" + Mathf.RoundToInt(clampedLen));
        }

        static Mesh BuildStripedLighthouse()
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealStripedLighthouse();
            var b = new SceneryMeshBuilder();
            Color stoneDark = new Color(0.32f, 0.34f, 0.36f);
            Color stoneMid  = new Color(0.56f, 0.58f, 0.59f);
            Color stoneSun  = new Color(0.74f, 0.75f, 0.74f);
            Color stripeRed = new Color(0.84f, 0.16f, 0.14f);
            Color redDark   = new Color(0.54f, 0.10f, 0.09f);
            Color stripeWht = new Color(0.91f, 0.91f, 0.88f);
            Color whtShd    = new Color(0.72f, 0.75f, 0.78f);
            Color ironDark  = new Color(0.16f, 0.18f, 0.21f);
            Color glassSun  = new Color(1.00f, 0.94f, 0.64f);
            Color glassBot  = new Color(0.88f, 0.78f, 0.44f);

            const int segs = 10;

            // Chunky stone seawall plinth sunk -4.2 m into seabed & rising to y = 2.6 m.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -4.20f, 0f), new Vector3(0f, 2.60f, 0f),
                4.35f, 3.65f, 8, stoneDark, stoneMid, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.55f, 0f), new Vector3(0f, 2.95f, 0f),
                3.82f, 3.75f, 8, stoneMid, stoneSun, true, false);

            // 6 bold alternating red-and-white tapered lighthouse bands (y = 2.85 .. 16.05 m)!
            const int bands = 6;
            const float botY = 2.85f;
            const float topY = 16.05f;
            const float botR = 2.85f;
            const float topR = 1.62f;

            for (int k = 0; k < bands; k++)
            {
                float u0 = k / (float)bands;
                float u1 = (k + 1) / (float)bands;
                float y0 = Mathf.Lerp(botY, topY, u0);
                float y1 = Mathf.Lerp(botY, topY, u1);
                float r0 = Mathf.Lerp(botR, topR, u0);
                float r1 = Mathf.Lerp(botR, topR, u1);
                bool isRed = (k & 1) == 0;
                Color cBot = isRed ? redDark : whtShd;
                Color cTop = isRed ? stripeRed : stripeWht;
                FoliageMeshes.AddCylinder(b, new Vector3(0f, y0, 0f), new Vector3(0f, y1, 0f),
                    r0, r1, segs, cBot, cTop, k == bands - 1, false);
            }

            // Corbelled dark-iron & white gallery balcony deck + vertical railing balusters.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, topY - 0.10f, 0f), new Vector3(0f, topY + 0.45f, 0f),
                topR * 1.04f, topR * 1.44f, segs, ironDark, stoneSun, true, false);
            float railR = topR * 1.38f;
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * railR, topY + 0.45f, Mathf.Sin(a0) * railR);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * railR, topY + 0.45f, Mathf.Sin(a1) * railR);
                FoliageMeshes.AddCylinder(b, p0, p0 + Vector3.up * 0.92f, 0.045f, 0.045f, 4, ironDark, ironDark, false, false);
                GreenWorldMeshes.AddOrientedBeam(b, p0 + Vector3.up * 0.90f, p1 + Vector3.up * 0.90f, 0.05f, 0.05f, ironDark, stoneMid, Vector3.up);
            }

            // Bright sunlit glass lantern room + dark frame ribs.
            float lanternBot = topY + 0.45f;
            float lanternTop = lanternBot + 2.25f;
            FoliageMeshes.AddCylinder(b, new Vector3(0f, lanternBot, 0f), new Vector3(0f, lanternTop, 0f),
                topR * 0.92f, topR * 0.92f, segs, glassBot, glassSun, true, false);

            // Conical bright red cupola dome roof + brass lightning ball finial (NO flags!).
            FoliageMeshes.AddCylinder(b, new Vector3(0f, lanternTop - 0.05f, 0f), new Vector3(0f, lanternTop + 0.32f, 0f),
                topR * 1.16f, topR * 1.12f, segs, redDark, stripeRed, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, lanternTop + 0.30f, 0f), new Vector3(0f, lanternTop + 2.35f, 0f),
                topR * 1.05f, 0.14f, segs, redDark, stripeRed, true, false);
            FoliageMeshes.AddDiamondPuff(b, new Vector3(0f, lanternTop + 2.55f, 0f), new Vector3(0.24f, 0.24f, 0.24f),
                glassSun, redDark, stripeWht);

            // Small dark lighthouse entry door on the base facing +Z.
            GreenWorldMeshes.AddAxisBox(b, -0.58f, 0.58f, 2.85f, 4.95f, botR - 0.45f, botR + 0.14f, ironDark, ironDark, stoneSun);

            return b.ToMesh("StripedLighthouse");
        }

        static Mesh BuildRockGroyne(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealRockGroyne(variant);
            var b = new SceneryMeshBuilder();
            int seed = 68400 + variant * 317;
            var rng = new System.Random(seed);

            Color wetDark   = new Color(0.20f, 0.25f, 0.26f); // wet coastal tide-line granite
            Color rockMid   = new Color(0.50f, 0.51f, 0.49f); // sun-bleached coastal granite
            Color rockSun   = new Color(0.68f, 0.67f, 0.62f);
            Color woodDark  = new Color(0.26f, 0.21f, 0.16f);
            Color woodSun   = new Color(0.56f, 0.47f, 0.35f);

            // Line of 8 chunky jagged coastal breakwater boulders jutting ~17 m along +Z into the surf!
            const int boulderCount = 8;
            for (int k = 0; k < boulderCount; k++)
            {
                float u = k / (float)(boulderCount - 1);
                float z = u * 16.5f;
                float x = (SceneryNoise.Hash(k, seed, 3) - 0.5f) * 1.6f;
                float wScale = Mathf.Lerp(2.35f, 1.55f, u * 0.65f);
                float hScale = Mathf.Lerp(1.65f, 1.15f, u * 0.55f) * (0.85f + 0.30f * SceneryNoise.Hash(k, seed, 11));

                AddCoastalBoulder(b, new Vector3(x, -0.55f, z),
                    new Vector3(wScale, hScale, SceneryNoise.Range(rng, 1.7f, 2.5f)),
                    wetDark, rockMid, rockSun, seed + k * 53);

                // Weathered timber groyne breakwater posts protruding every other boulder.
                if ((k & 1) == 1)
                {
                    float px = x + (k % 4 == 1 ? 1.25f : -1.25f);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, -1.6f, z), new Vector3(px, 1.55f - u * 0.35f, z),
                        0.18f, 0.15f, 5, woodDark, woodSun, true, false);
                }
            }

            return b.ToMesh("RockGroyne_" + variant);
        }

        static Mesh BuildBeachRockyPoint(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealBeachRockyPoint(variant);
            var b = new SceneryMeshBuilder();
            int seed = 68750 + variant * 389;
            var rng = new System.Random(seed);

            // Coastal granite headland crag jutting into the turquoise coves (wet tide base + warm weathered top).
            Color wetDark   = new Color(0.18f, 0.23f, 0.26f);
            Color rockMid   = new Color(0.46f, 0.47f, 0.45f);
            Color rockSun   = new Color(0.66f, 0.64f, 0.58f);
            Color mossTop   = new Color(0.42f, 0.56f, 0.28f);

            // Main dramatic coastal headland outcrop + 3 flanking sea-washed boulders.
            AddCoastalBoulder(b, new Vector3(0f, -1.2f, 0f), new Vector3(5.6f, 4.4f + variant * 0.7f, 6.4f),
                wetDark, rockMid, variant == 1 ? mossTop : rockSun, seed + 11);
            AddCoastalBoulder(b, new Vector3(-3.8f, -1.2f, 3.6f), new Vector3(3.6f, 2.8f, 4.2f),
                wetDark, rockMid, rockSun, seed + 47);
            AddCoastalBoulder(b, new Vector3( 3.6f, -1.2f, 4.8f), new Vector3(3.2f, 2.3f, 3.8f),
                wetDark, rockMid, rockSun, seed + 83);
            AddCoastalBoulder(b, new Vector3(SceneryNoise.Range(rng, -1.8f, 1.8f), -1.3f, 8.6f),
                new Vector3(2.8f, 1.85f, 3.2f), wetDark, rockMid, rockSun, seed + 131);

            return b.ToMesh("BeachRockyPoint_" + variant);
        }

        static void AddCoastalBoulder(SceneryMeshBuilder b, Vector3 basePos, Vector3 rad,
                                      Color wetDark, Color midCol, Color sunCol, int seed)
        {
            const int segs = 6;
            const int rings = 3;
            float[] hs = { 0f, 0.48f, 1.0f };
            float[] rs = { 1.15f, 0.98f, 0.55f };
            Color[] cs = { wetDark, midCol, sunCol };

            var ringVerts = new Vector3[rings * segs];
            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + seed * 0.13f;
                    float jr = 0.78f + 0.38f * SceneryNoise.Hash(j * 7 + r * 13, seed, 9);
                    ringVerts[r * segs + j] = basePos + new Vector3(
                        Mathf.Cos(a) * rad.x * rs[r] * jr,
                        hs[r] * rad.y,
                        Mathf.Sin(a) * rad.z * rs[r] * jr);
                }
            }

            var botCols = new Color[(rings - 1) * segs];
            var topCols = new Color[(rings - 1) * segs];
            for (int s = 0; s < rings - 1; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    botCols[s * segs + j] = cs[s];
                    topCols[s * segs + j] = cs[s + 1];
                }
            }

            b.AddStratifiedLoft(ringVerts, rings, segs, botCols, topCols,
                capTop: true, capCenter: basePos + Vector3.up * (rad.y * 1.05f),
                capCenterCol: sunCol, capEdgeCol: midCol, creaseCos: 0.70f);
        }

        static Mesh BuildSandcastle(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealSandcastle(variant);
            var b = new SceneryMeshBuilder();
            Color dampSand = new Color(0.80f, 0.69f, 0.45f);
            Color mainSand = new Color(0.92f, 0.82f, 0.57f);
            Color sunSand  = new Color(0.97f, 0.90f, 0.68f);
            Color gateDark = new Color(0.46f, 0.38f, 0.24f);

            // Base sand mound + square curtain wall + 4 corner turrets + tall central keep (NO flags!).
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.10f, 0f), new Vector3(0f, 0.18f, 0f), 1.48f, 1.24f, 8, dampSand, mainSand, true, false);
            GreenWorldMeshes.AddAxisBox(b, -0.82f, 0.82f, 0.12f, 0.78f, -0.82f, 0.82f, dampSand, mainSand, sunSand);
            // Tiny dark arched doorway on +Z.
            b.AddFlatQuad(new Vector3(0.22f, 0.14f, 0.835f), new Vector3(0.22f, 0.58f, 0.835f),
                new Vector3(-0.22f, 0.58f, 0.835f), new Vector3(-0.22f, 0.14f, 0.835f), gateDark, gateDark, gateDark, gateDark);

            // 4 bucket-molded corner turrets.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 tc = new Vector3(sx * 0.80f, 0.12f, sz * 0.80f);
                    FoliageMeshes.AddCylinder(b, tc, tc + Vector3.up * 0.94f, 0.28f, 0.22f, 6, dampSand, mainSand, true, false);
                    FoliageMeshes.AddCylinder(b, tc + Vector3.up * 0.92f, tc + Vector3.up * 1.06f, 0.26f, 0.26f, 6, mainSand, sunSand, true, false);
                }
            }

            // Central sculpted keep turret.
            float keepH = variant == 0 ? 1.48f : 1.28f;
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.65f, 0f), new Vector3(0f, keepH, 0f),
                0.42f, 0.34f, 6, dampSand, mainSand, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, keepH - 0.02f, 0f), new Vector3(0f, keepH + 0.16f, 0f),
                0.39f, 0.39f, 6, mainSand, sunSand, true, false);

            return b.ToMesh("Sandcastle_" + variant);
        }

        static Mesh BuildDuneGrassTuft(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealDuneGrassTuft(variant);
            var b = new SceneryMeshBuilder();
            int seed = 69100 + variant * 193;
            var rng = new System.Random(seed);

            Color rootCol = new Color(0.32f, 0.46f, 0.20f);
            Color midCol  = variant == 2 ? new Color(0.46f, 0.62f, 0.28f) : new Color(0.36f, 0.57f, 0.25f);
            Color tipCol  = variant == 1 ? new Color(0.76f, 0.78f, 0.42f) : new Color(0.62f, 0.74f, 0.34f);

            const int blades = 7;
            for (int i = 0; i < blades; i++)
            {
                float az = (i / (float)blades) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.28f, 0.28f);
                float h = SceneryNoise.Range(rng, 0.56f, 1.05f);
                float lean = SceneryNoise.Range(rng, 0.26f, 0.56f);
                float wBase = SceneryNoise.Range(rng, 0.075f, 0.11f);

                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                Vector3 root = outDir * SceneryNoise.Range(rng, 0.02f, 0.16f) + Vector3.down * 0.05f;

                Vector3 p0L = root - sideDir * wBase;
                Vector3 p0R = root + sideDir * wBase;
                Vector3 midCenter = root + outDir * (lean * 0.45f) + Vector3.up * (h * 0.56f);
                Vector3 p1L = midCenter - sideDir * (wBase * 0.48f);
                Vector3 tip = root + outDir * lean + Vector3.up * h;

                Color cRoot = FoliageMeshes.WithFoliageAlpha(rootCol, 0f);
                Color cMid  = FoliageMeshes.WithFoliageAlpha(midCol, 0.28f);
                Color cTip  = FoliageMeshes.WithFoliageAlpha(SceneryNoise.JitterColor(tipCol, 0.03f, rng), 0.56f);
                b.AddFlatTriangle(p0L, p1L, p0R, cRoot, cMid, cRoot, normalUpBias: 0.70f);
                b.AddFlatTriangle(p1L, tip, p0R, cMid, cTip, cRoot, normalUpBias: 0.70f);
                b.AddFlatTriangle(p0R, p1L, p0L, cRoot, cMid, cRoot, normalUpBias: 0.70f);
                b.AddFlatTriangle(p0R, tip, p1L, cRoot, cTip, cMid, normalUpBias: 0.70f);
            }

            return b.ToMesh("DuneGrass_" + variant);
        }

        static Mesh BuildBeachPicketBay(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealBeachPicketBay(variant);
            var b = new SceneryMeshBuilder();
            Color whiteSun = new Color(0.90f, 0.90f, 0.88f);
            Color whiteMid = new Color(0.79f, 0.80f, 0.78f);
            Color sandAO   = new Color(0.71f, 0.62f, 0.45f); // sandy splash at bottom of beach pickets

            GreenWorldMeshes.AddAxisBox(b, -0.09f, 0.09f, -0.35f, 1.24f, -0.09f, 0.09f, sandAO, whiteMid, whiteSun);
            GreenWorldMeshes.AddAxisBox(b, -0.03f, 0.03f, 0.34f, 0.44f, 0f, BeachFenceBayLength, sandAO, whiteMid, whiteSun);
            GreenWorldMeshes.AddAxisBox(b, -0.03f, 0.03f, 0.84f, 0.94f, 0f, BeachFenceBayLength, sandAO, whiteMid, whiteSun);

            const int pickets = 9;
            float step = BeachFenceBayLength / pickets;
            for (int i = 0; i < pickets; i++)
            {
                float pz = (i + 0.5f) * step;
                float h = 1.10f + ((i + variant) % 2 == 0 ? 0.03f : -0.02f);
                GreenWorldMeshes.AddAxisBox(b, 0.02f, 0.075f, -0.04f, h, pz - 0.08f, pz + 0.08f, sandAO, whiteMid, whiteSun);
            }
            return b.ToMesh("BeachPicket_" + variant);
        }

        static Mesh BuildBeachRopeFenceBay(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealBeachRopeFenceBay(variant);
            var b = new SceneryMeshBuilder();
            Color postDark = new Color(0.36f, 0.30f, 0.22f);
            Color postMid  = new Color(0.62f, 0.53f, 0.39f);
            Color postTop  = new Color(0.78f, 0.70f, 0.54f);
            Color ropeDark = new Color(0.52f, 0.43f, 0.27f);
            Color ropeSun  = new Color(0.84f, 0.75f, 0.52f);

            // Bleached driftwood cylindrical coastal post at z = 0 (and mid-post at z = 2.25 m for natural coastal rhythm).
            float h0 = 1.22f + (variant == 1 ? 0.06f : -0.03f);
            float h1 = 1.20f + (variant == 2 ? 0.05f : -0.02f);
            float midZ = BeachFenceBayLength * 0.5f;

            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.40f, 0f), new Vector3(0f, h0, 0f), 0.125f, 0.11f, 6, postDark, postTop, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.40f, midZ), new Vector3(0f, h1, midZ), 0.12f, 0.105f, 6, postDark, postTop, true, false);

            // Two sagging catenary hemp rope tiers between posts (upper + lower swags!).
            float[] ropeYs = { 0.96f, 0.50f };
            for (int r = 0; r < ropeYs.Length; r++)
            {
                float ry = ropeYs[r];
                AddRopeSwag(b, new Vector3(0f, ry, 0f), new Vector3(0f, ry, midZ), sag: 0.18f, ropeDark, ropeSun);
                AddRopeSwag(b, new Vector3(0f, ry, midZ), new Vector3(0f, ry, BeachFenceBayLength), sag: 0.18f, ropeDark, ropeSun);
            }

            return b.ToMesh("BeachRopeFence_" + variant);
        }

        static void AddRopeSwag(SceneryMeshBuilder b, Vector3 a, Vector3 end, float sag, Color darkCol, Color sunCol)
        {
            const int segs = 3;
            Vector3 prev = a;
            for (int i = 1; i <= segs; i++)
            {
                float u = i / (float)segs;
                Vector3 cur = Vector3.Lerp(a, end, u);
                cur.y -= Mathf.Sin(u * Mathf.PI) * sag;
                GreenWorldMeshes.AddOrientedBeam(b, prev, cur, 0.044f, 0.044f, darkCol, sunCol, Vector3.up);
                prev = cur;
            }
        }

        // =====================================================================================
        //  3. DYNAMIC WATER & COASTAL FOAM / SHALLOW-BAND MESH BUILDERS
        // =====================================================================================

        public static Mesh BuildBasinWaterMesh(BiomeWorldLayout.BasinSite site, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealBasinWaterMesh(site, seed);
            const int segs = 24;
            float rx = site.RadiusX * 1.28f;
            float rz = site.RadiusZ * 1.28f;
            float cosY = Mathf.Cos(site.YawRad);
            float sinY = Mathf.Sin(site.YawRad);

            var verts = new Vector3[segs + 1];
            var norms = new Vector3[segs + 1];
            var uvs = new Vector2[segs + 1];
            var tris = new int[segs * 3];

            verts[0] = new Vector3(site.Center.x, site.SurfaceY, site.Center.z);
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int j = 0; j < segs; j++)
            {
                float ang = (j / (float)segs) * (Mathf.PI * 2f);
                float wobble = 0.11f * Mathf.Sin(ang * 3f + seed * 0.37f)
                             + 0.065f * Mathf.Cos(ang * 5f - seed * 0.23f);
                float lx = Mathf.Cos(ang) * rx * (1f + wobble);
                float lz = Mathf.Sin(ang) * rz * (1f + wobble);

                float wx = site.Center.x + lx * cosY - lz * sinY;
                float wz = site.Center.z + lx * sinY + lz * cosY;

                verts[j + 1] = new Vector3(wx, site.SurfaceY, wz);
                norms[j + 1] = Vector3.up;
                uvs[j + 1] = new Vector2(0.5f + Mathf.Cos(ang) * 0.5f, 0.5f + Mathf.Sin(ang) * 0.5f);
            }

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[j * 3 + 0] = 0;
                tris[j * 3 + 1] = jNext + 1;
                tris[j * 3 + 2] = j + 1;
            }

            var mesh = new Mesh { name = "BasinWater" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildOasisShoreDetailsMesh(BiomeWorldLayout.BasinSite oasis, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRealOasisShoreDetailsMesh(oasis, seed);
            var b = new SceneryMeshBuilder();
            Color shallowAqua = new Color(0.32f, 0.78f, 0.74f);
            Color foamSoft    = new Color(0.80f, 0.94f, 0.92f);
            Color deepFade    = new Color(0.14f, 0.56f, 0.58f);

            const int segs = 24;
            float cosY = Mathf.Cos(oasis.YawRad);
            float sinY = Mathf.Sin(oasis.YawRad);
            float y = oasis.SurfaceY + 0.025f;

            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                float w0 = 1f + 0.11f * Mathf.Sin(a0 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a0 * 5f - seed * 0.23f);
                float w1 = 1f + 0.11f * Mathf.Sin(a1 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a1 * 5f - seed * 0.23f);

                Vector3 in0  = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a0) * oasis.RadiusX * 0.74f * w0, Mathf.Sin(a0) * oasis.RadiusZ * 0.74f * w0, y);
                Vector3 out0 = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a0) * oasis.RadiusX * 1.06f * w0, Mathf.Sin(a0) * oasis.RadiusZ * 1.06f * w0, y);
                Vector3 in1  = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a1) * oasis.RadiusX * 0.74f * w1, Mathf.Sin(a1) * oasis.RadiusZ * 0.74f * w1, y);
                Vector3 out1 = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a1) * oasis.RadiusX * 1.06f * w1, Mathf.Sin(a1) * oasis.RadiusZ * 1.06f * w1, y);

                // Upward +Y winding: (in0, in1, out1, out0). Connected soft foam arcs along shore.
                float foam0 = SceneryNoise.SmoothStep(-0.18f, 0.52f, Mathf.Sin(a0 * 2f + seed * 0.29f));
                float foam1 = SceneryNoise.SmoothStep(-0.18f, 0.52f, Mathf.Sin(a1 * 2f + seed * 0.29f));
                Color rim0 = Color.Lerp(shallowAqua, foamSoft, foam0);
                Color rim1 = Color.Lerp(shallowAqua, foamSoft, foam1);
                b.AddFlatQuad(in0, in1, out1, out0, deepFade, deepFade, rim1, rim0);
            }

            return b.ToMesh("OasisShoreDetails");
        }

        static Vector3 BasinPoint(BiomeWorldLayout.BasinSite site, float cosY, float sinY, float lx, float lz, float y)
        {
            return new Vector3(site.Center.x + lx * cosY - lz * sinY, y, site.Center.z + lx * sinY + lz * cosY);
        }

        /// <summary>
        /// Builds the vast flat glossy turquoise sea surface plane extending to the horizon,
        /// kept strictly at <see cref="BiomeWorldLayout.BeachLayoutData.SeaY"/> (below all track elevation).
        /// </summary>
        public static Mesh BuildBeachSeaPlaneMesh(TrackField field, float seaY)
        {
            Vector3 mid = field.TrackMid;
            float halfX = (field.TrackMax.x - field.TrackMin.x) * 0.5f + 580f;
            float halfZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f + 580f;

            const int segs = 12;
            int vertsPerSide = segs + 1;
            var verts = new Vector3[vertsPerSide * vertsPerSide];
            var norms = new Vector3[vertsPerSide * vertsPerSide];
            var uvs = new Vector2[vertsPerSide * vertsPerSide];
            var tris = new int[segs * segs * 6];

            for (int iz = 0; iz < vertsPerSide; iz++)
            {
                float vz = iz / (float)segs;
                float z = Mathf.Lerp(mid.z - halfZ, mid.z + halfZ, vz);
                for (int ix = 0; ix < vertsPerSide; ix++)
                {
                    float ux = ix / (float)segs;
                    float x = Mathf.Lerp(mid.x - halfX, mid.x + halfX, ux);
                    int idx = iz * vertsPerSide + ix;
                    verts[idx] = new Vector3(x, seaY, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(ux * 24f, vz * 24f);
                }
            }

            int t = 0;
            for (int iz = 0; iz < segs; iz++)
            {
                int r0 = iz * vertsPerSide;
                int r1 = r0 + vertsPerSide;
                for (int ix = 0; ix < segs; ix++)
                {
                    int p00 = r0 + ix;
                    int p10 = p00 + 1;
                    int p01 = r1 + ix;
                    int p11 = p01 + 1;
                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            var mesh = new Mesh { name = "BeachSeaPlane" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Decorative vertex-coloured coastal shallow-water turquoise band + crisp curved white foam lines
        /// hugging every beach cove, headland, rock groyne and the infield turquoise lagoon (SceneryLit).
        /// </summary>
        public static Mesh BuildBeachSurfAndShallowsMesh(TrackField field, BiomeWorldLayout.BeachLayoutData layout,
                                                         List<Vector3> centers, List<Vector3> rights)
        {
            var b = new SceneryMeshBuilder();
            if (SceneryMeshBuilder.BakeSurfaces) return b.ToMesh("BeachSurfAndShallows");
            if (field == null || centers == null || centers.Count < 8) return b.ToMesh("BeachSurfAndShallows");

            Color deepTurq    = new Color(0.06f, 0.54f, 0.72f);
            Color midTurq     = new Color(0.12f, 0.74f, 0.82f);
            Color shallowAqua = new Color(0.38f, 0.91f, 0.87f); // bright lighter turquoise shallow shelf!
            Color foamWhite   = new Color(0.93f, 0.96f, 0.98f); // crisp non-clipping surf foam line
            Color foamSoft    = new Color(0.68f, 0.94f, 0.93f);

            float yShelf = layout.SeaY + 0.025f;
            float yFoam  = layout.SeaY + 0.044f;
            float half = field.HalfWidth;
            int n = centers.Count;

            // 1. Continuous curving shallow turquoise coastal shelf & dual foam surf lines wrapping the whole coast!
            const int coastSegs = 128;
            var shorePts = new Vector3[coastSegs];
            var outDirs = new Vector3[coastSegs];

            for (int k = 0; k < coastSegs; k++)
            {
                float wpF = (k / (float)coastSegs) * n;
                int i0 = Mathf.FloorToInt(wpF) % n;
                int i1 = (i0 + 1) % n;
                float frac = wpF - Mathf.Floor(wpF);

                Vector3 c = Vector3.Lerp(centers[i0], centers[i1], frac);
                Vector3 od = Vector3.Lerp(layout.OutwardDirs[i0], layout.OutwardDirs[i1], frac);
                od.y = 0f;
                if (od.sqrMagnitude < 0.001f) od = Vector3.right;
                od.Normalize();

                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);

                // Inner edge hugs the exact wet waterline (seaD ~ -0.6 m) so zero burial and zero gap!
                shorePts[k] = c + od * (margin - 0.6f);
                outDirs[k] = od;
            }

            for (int k = 0; k < coastSegs; k++)
            {
                int kNext = (k + 1) % coastSegs;
                Vector3 s0 = shorePts[k];
                Vector3 s1 = shorePts[kNext];
                Vector3 d0 = outDirs[k];
                Vector3 d1 = outDirs[kNext];

                float wave0 = 3.2f * Mathf.Sin(k * 0.45f) + 1.6f * Mathf.Cos(k * 0.85f);
                float wave1 = 3.2f * Mathf.Sin(kNext * 0.45f) + 1.6f * Mathf.Cos(kNext * 0.85f);

                // Inner bright lighter-turquoise shallow band (0..22 m offshore) + mid turquoise band (22..52 m offshore).
                Vector3 a0 = new Vector3(s0.x, yShelf, s0.z);
                Vector3 a1 = new Vector3(s1.x, yShelf, s1.z);
                Vector3 m0 = new Vector3(s0.x + d0.x * (22f + wave0), yShelf, s0.z + d0.z * (22f + wave0));
                Vector3 m1 = new Vector3(s1.x + d1.x * (22f + wave1), yShelf, s1.z + d1.z * (22f + wave1));
                Vector3 o0 = new Vector3(s0.x + d0.x * (52f + wave0 * 1.4f), yShelf, s0.z + d0.z * (52f + wave0 * 1.4f));
                Vector3 o1 = new Vector3(s1.x + d1.x * (52f + wave1 * 1.4f), yShelf, s1.z + d1.z * (52f + wave1 * 1.4f));

                AddUpwardStripQuad(b, a0, a1, m1, m0, shallowAqua, shallowAqua, midTurq, midTurq);
                AddUpwardStripQuad(b, m0, m1, o1, o0, midTurq, midTurq, deepTurq, deepTurq);

                // Primary crisp shoreline foam ribbon hugging the wet sand!
                float fOff0 = 1.6f + 0.7f * Mathf.Sin(k * 0.9f);
                float fOff1 = 1.6f + 0.7f * Mathf.Sin(kNext * 0.9f);
                float fw0 = 1.85f + 0.45f * Mathf.Cos(k * 0.7f);
                float fw1 = 1.85f + 0.45f * Mathf.Cos(kNext * 0.7f);
                Vector3 fa0 = new Vector3(s0.x + d0.x * fOff0, yFoam, s0.z + d0.z * fOff0);
                Vector3 fa1 = new Vector3(s1.x + d1.x * fOff1, yFoam, s1.z + d1.z * fOff1);
                Vector3 fb0 = new Vector3(s0.x + d0.x * (fOff0 + fw0), yFoam, s0.z + d0.z * (fOff0 + fw0));
                Vector3 fb1 = new Vector3(s1.x + d1.x * (fOff1 + fw1), yFoam, s1.z + d1.z * (fOff1 + fw1));
                AddUpwardStripQuad(b, fa0, fa1, fb1, fb0, foamWhite, foamWhite, foamSoft, foamSoft);

                // Second broken outer surf wave crest (~10-13 m offshore)!
                if ((k % 3) != 2)
                {
                    float w2Off0 = 10.5f + 1.8f * Mathf.Sin(k * 0.6f);
                    float w2Off1 = 10.5f + 1.8f * Mathf.Sin(kNext * 0.6f);
                    Vector3 wa0 = new Vector3(s0.x + d0.x * w2Off0, yFoam, s0.z + d0.z * w2Off0);
                    Vector3 wa1 = new Vector3(s1.x + d1.x * w2Off1, yFoam, s1.z + d1.z * w2Off1);
                    Vector3 wb0 = new Vector3(s0.x + d0.x * (w2Off0 + 1.45f), yFoam, s0.z + d0.z * (w2Off0 + 1.45f));
                    Vector3 wb1 = new Vector3(s1.x + d1.x * (w2Off1 + 1.45f), yFoam, s1.z + d1.z * (w2Off1 + 1.45f));
                    AddUpwardStripQuad(b, wa0, wa1, wb1, wb0, foamSoft, foamSoft, foamWhite, foamWhite);
                }

                // Distant decorative offshore whitecap foam ribbons (55-145 m out) for lively aerial ocean texture!
                if ((k % 4) == 0)
                {
                    float farDist = 58f + SceneryNoise.Hash(k, layout.Seed, 23) * 95f;
                    Vector3 wc = new Vector3(s0.x + d0.x * farDist, yFoam, s0.z + d0.z * farDist);
                    Vector3 tang = Vector3.Cross(Vector3.up, d0).normalized;
                    float halfL = 5.5f + SceneryNoise.Hash(k, layout.Seed, 41) * 7.5f;
                    Vector3 wl = wc - tang * halfL;
                    Vector3 wr = wc + tang * halfL;
                    Vector3 midF = wc + d0 * 1.15f;
                    Vector3 midB = wc - d0 * 0.55f;
                    if (Vector3.Cross(midF - wl, wr - wl).y >= 0f)
                    {
                        b.AddFlatTriangle(wl, midF, wr, foamSoft, foamWhite, foamSoft);
                        b.AddFlatTriangle(wl, wr, midB, foamSoft, foamSoft, midTurq);
                    }
                    else
                    {
                        b.AddFlatTriangle(wl, wr, midF, foamSoft, foamSoft, foamWhite);
                        b.AddFlatTriangle(wl, midB, wr, foamSoft, midTurq, foamSoft);
                    }
                }
            }

            // 2. Broad lighter-turquoise shallow band & crisp foam ring around the sheltered infield lagoon!
            if (layout.HasLagoon)
            {
                var lag = layout.Lagoon;
                const int lagSegs = 36;
                float cosY = Mathf.Cos(lag.YawRad);
                float sinY = Mathf.Sin(lag.YawRad);
                int lagSeed = layout.Seed + 419;

                for (int j = 0; j < lagSegs; j++)
                {
                    float a0 = (j / (float)lagSegs) * (Mathf.PI * 2f);
                    float a1 = ((j + 1) / (float)lagSegs) * (Mathf.PI * 2f);
                    float w0 = 1f + 0.11f * Mathf.Sin(a0 * 3f + lagSeed * 0.37f) + 0.065f * Mathf.Cos(a0 * 5f - lagSeed * 0.23f);
                    float w1 = 1f + 0.11f * Mathf.Sin(a1 * 3f + lagSeed * 0.37f) + 0.065f * Mathf.Cos(a1 * 5f - lagSeed * 0.23f);

                    // Outer luminous light-turquoise shallow band (0.64..1.01 R) + mid-turquoise inner ring (0.38..0.64 R)!
                    Vector3 deep0 = BasinPoint(lag, cosY, sinY, Mathf.Cos(a0) * lag.RadiusX * 0.38f * w0, Mathf.Sin(a0) * lag.RadiusZ * 0.38f * w0, yShelf);
                    Vector3 deep1 = BasinPoint(lag, cosY, sinY, Mathf.Cos(a1) * lag.RadiusX * 0.38f * w1, Mathf.Sin(a1) * lag.RadiusZ * 0.38f * w1, yShelf);
                    Vector3 mid0  = BasinPoint(lag, cosY, sinY, Mathf.Cos(a0) * lag.RadiusX * 0.66f * w0, Mathf.Sin(a0) * lag.RadiusZ * 0.66f * w0, yShelf);
                    Vector3 mid1  = BasinPoint(lag, cosY, sinY, Mathf.Cos(a1) * lag.RadiusX * 0.66f * w1, Mathf.Sin(a1) * lag.RadiusZ * 0.66f * w1, yShelf);
                    Vector3 out0  = BasinPoint(lag, cosY, sinY, Mathf.Cos(a0) * lag.RadiusX * 1.01f * w0, Mathf.Sin(a0) * lag.RadiusZ * 1.01f * w0, yShelf);
                    Vector3 out1  = BasinPoint(lag, cosY, sinY, Mathf.Cos(a1) * lag.RadiusX * 1.01f * w1, Mathf.Sin(a1) * lag.RadiusZ * 1.01f * w1, yShelf);

                    AddUpwardStripQuad(b, deep0, deep1, mid1, mid0, deepTurq, deepTurq, midTurq, midTurq);
                    AddUpwardStripQuad(b, mid0, mid1, out1, out0, midTurq, midTurq, shallowAqua, shallowAqua);

                    Vector3 fIn0  = BasinPoint(lag, cosY, sinY, Mathf.Cos(a0) * lag.RadiusX * 0.90f * w0, Mathf.Sin(a0) * lag.RadiusZ * 0.90f * w0, yFoam);
                    Vector3 fOut0 = BasinPoint(lag, cosY, sinY, Mathf.Cos(a0) * lag.RadiusX * 0.99f * w0, Mathf.Sin(a0) * lag.RadiusZ * 0.99f * w0, yFoam);
                    Vector3 fIn1  = BasinPoint(lag, cosY, sinY, Mathf.Cos(a1) * lag.RadiusX * 0.90f * w1, Mathf.Sin(a1) * lag.RadiusZ * 0.90f * w1, yFoam);
                    Vector3 fOut1 = BasinPoint(lag, cosY, sinY, Mathf.Cos(a1) * lag.RadiusX * 0.99f * w1, Mathf.Sin(a1) * lag.RadiusZ * 0.99f * w1, yFoam);
                    AddUpwardStripQuad(b, fIn0, fIn1, fOut1, fOut0, foamSoft, foamSoft, foamWhite, foamWhite);
                }
            }

            return b.ToMesh("BeachSurfAndShallows");
        }

        static void AddUpwardStripQuad(SceneryMeshBuilder b, Vector3 a0, Vector3 a1, Vector3 b1, Vector3 b0,
                                       Color ca0, Color ca1, Color cb1, Color cb0)
        {
            if (Vector3.Cross(a1 - a0, b1 - a0).y >= 0f)
                b.AddFlatQuad(a0, a1, b1, b0, ca0, ca1, cb1, cb0);
            else
                b.AddFlatQuad(a0, b0, b1, a1, ca0, cb0, cb1, ca1);
        }

        // =====================================================================================
        //  4. REAL-LOOK SHARED GEOMETRY HELPERS (active only when SceneryMeshBuilder.BakeSurfaces)
        // =====================================================================================

        static void AddRealWrappedCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                           float rBot, float rTop, int segs,
                                           Color colBot, Color colTop, bool capTop, bool capBot,
                                           bool smooth = true, float wobble = 0f, int seed = 0, float vOffset = 0f)
        {
            Vector3 axis = topCenter - botCenter;
            float len = axis.magnitude;
            if (len < 1e-6f || segs < 3) return;
            Vector3 up = axis / len;
            Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(refAxis, up).normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;

            var bot = new Vector3[segs];
            var top = new Vector3[segs];
            var dirs = new Vector3[segs];

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                dirs[j] = dir;
                float wb0 = wobble > 0f ? (1f + (SceneryNoise.Hash(j, seed, 7) - 0.5f) * 2f * wobble) : 1f;
                float wb1 = wobble > 0f ? (1f + (SceneryNoise.Hash(j, seed, 19) - 0.5f) * 2f * wobble) : 1f;
                bot[j] = botCenter + dir * (rBot * wb0);
                top[j] = topCenter + dir * (rTop * wb1);
            }

            float circ = Mathf.PI * 2f * Mathf.Max(0.05f, 0.5f * (rBot + rTop));
            float v0 = vOffset;
            float v1 = vOffset + len;

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float u0 = (j / (float)segs) * circ;
                float u1 = ((j + 1) / (float)segs) * circ;
                if (smooth)
                {
                    b.AddSmoothQuadWithUV(bot[j], top[j], top[jNext], bot[jNext],
                        dirs[j], dirs[j], dirs[jNext], dirs[jNext],
                        colBot, colTop, colTop, colBot,
                        new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
                }
                else
                {
                    b.AddQuadWithUV(bot[j], top[j], top[jNext], bot[jNext],
                        colBot, colTop, colTop, colBot,
                        new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
                }
            }

            if (capTop)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    b.AddFlatTriangle(topCenter, top[jNext], top[j], colTop, colTop, colTop);
                }
            }
            if (capBot)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    b.AddFlatTriangle(botCenter, bot[j], bot[jNext], colBot, colBot, colBot);
                }
            }
        }

        static void AddRealWornBlock(SceneryMeshBuilder b,
                                     float minX, float maxX, float minY, float maxY, float minZ, float maxZ,
                                     float bevel, int seed,
                                     Color sideBot, Color sideTop, Color topCol, bool includeBottom = false)
        {
            float sx = maxX - minX;
            float sy = maxY - minY;
            float sz = maxZ - minZ;
            float bv = Mathf.Min(bevel, Mathf.Min(sx, Mathf.Min(sy, sz)) * 0.28f);
            float jit = bv * 0.32f;

            // Slight wind-worn corner offsets so blocks read as hand-cut eroded stone, never razor cubes.
            float jx0 = (SceneryNoise.Hash(seed, 1, 5) - 0.5f) * jit;
            float jx1 = (SceneryNoise.Hash(seed, 2, 11) - 0.5f) * jit;
            float jz0 = (SceneryNoise.Hash(seed, 3, 17) - 0.5f) * jit;
            float jz1 = (SceneryNoise.Hash(seed, 4, 23) - 0.5f) * jit;
            float jy0 = (SceneryNoise.Hash(seed, 5, 29) - 0.5f) * jit;
            float jy1 = (SceneryNoise.Hash(seed, 6, 37) - 0.5f) * jit;

            Vector3 b00 = new Vector3(minX, minY, minZ);
            Vector3 b10 = new Vector3(maxX, minY, minZ);
            Vector3 b11 = new Vector3(maxX, minY, maxZ);
            Vector3 b01 = new Vector3(minX, minY, maxZ);

            float midY = maxY - bv;
            Vector3 m00 = new Vector3(minX + jx0, midY + jy0, minZ + jz0);
            Vector3 m10 = new Vector3(maxX + jx1, midY + jy1, minZ + jz0);
            Vector3 m11 = new Vector3(maxX + jx1, midY + jy0, maxZ + jz1);
            Vector3 m01 = new Vector3(minX + jx0, midY + jy1, maxZ + jz1);

            Vector3 t00 = new Vector3(minX + bv + jx0, maxY + jy0, minZ + bv + jz0);
            Vector3 t10 = new Vector3(maxX - bv + jx1, maxY + jy1, minZ + bv + jz0);
            Vector3 t11 = new Vector3(maxX - bv + jx1, maxY + jy0, maxZ - bv + jz1);
            Vector3 t01 = new Vector3(minX + bv + jx0, maxY + jy1, maxZ - bv + jz1);

            Color bevelCol = Color.Lerp(sideTop, topCol, 0.55f);

            // Sides
            b.AddFlatQuad(b10, m10, m11, b11, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(b01, m01, m00, b00, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(b11, m11, m01, b01, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(b00, m00, m10, b10, sideBot, sideTop, sideTop, sideBot);

            // Wind-rounded bevelled top collar
            b.AddFlatQuad(m10, t10, t11, m11, sideTop, bevelCol, bevelCol, sideTop);
            b.AddFlatQuad(m01, t01, t00, m00, sideTop, bevelCol, bevelCol, sideTop);
            b.AddFlatQuad(m11, t11, t01, m01, sideTop, bevelCol, bevelCol, sideTop);
            b.AddFlatQuad(m00, t00, t10, m10, sideTop, bevelCol, bevelCol, sideTop);

            // Top face
            b.AddFlatQuad(t00, t01, t11, t10, topCol, topCol, topCol, topCol);

            if (includeBottom)
                b.AddFlatQuad(b10, b11, b01, b00, sideBot, sideBot, sideBot, sideBot);
        }

        static void AddRealSagRope(SceneryMeshBuilder b, Vector3 a, Vector3 end, float sag, float radius,
                                   int segs, Color darkCol, Color sunCol)
        {
            int count = Mathf.Max(2, segs);
            Vector3 prev = a;
            for (int i = 1; i <= count; i++)
            {
                float u = i / (float)count;
                Vector3 cur = Vector3.Lerp(a, end, u);
                cur.y -= Mathf.Sin(u * Mathf.PI) * sag;
                GreenWorldMeshes.AddOrientedBeam(b, prev, cur, radius, radius, darkCol, sunCol, Vector3.up);
                prev = cur;
            }
        }

        static void AddRealSandDrift(SceneryMeshBuilder b, Vector3 origin, float yawDeg,
                                     float length, float width, float height, int seed,
                                     Color footCol, Color sunCol, Color shdCol)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            const int uSegs = 6;
            const int vSegs = 4;
            float[] profZ = { -0.60f, -0.22f, 0.0f, 0.28f, 0.55f };
            float[] profH = { -0.14f,  0.55f, 1.0f, 0.42f, -0.14f };

            var pts = new Vector3[(uSegs + 1) * (vSegs + 1)];
            var cols = new Color[(uSegs + 1) * (vSegs + 1)];
            for (int iu = 0; iu <= uSegs; iu++)
            {
                float u = iu / (float)uSegs;
                float env = Mathf.Sin(u * Mathf.PI);
                float lx = (u - 0.5f) * length;
                float bend = Mathf.Sin(u * Mathf.PI * 2f) * width * 0.08f;
                for (int iv = 0; iv <= vSegs; iv++)
                {
                    float lz = bend + profZ[iv] * width * (0.35f + 0.65f * env);
                    float ly = profH[iv] < 0f ? profH[iv] : profH[iv] * height * env * (0.92f + 0.16f * SceneryNoise.Hash(iu, iv, seed));
                    pts[iu * (vSegs + 1) + iv] = origin + rot * new Vector3(lx, ly, lz);
                    cols[iu * (vSegs + 1) + iv] = iv == 2 ? sunCol : (iv > 2 ? shdCol : footCol);
                }
            }

            SetSurf(b, RealLook.DuneSand, tint: 0.62f, turn: false, shade: 0.06f);
            for (int iu = 0; iu < uSegs; iu++)
            {
                for (int iv = 0; iv < vSegs; iv++)
                {
                    int p00 = iu * (vSegs + 1) + iv;
                    int p01 = p00 + 1;
                    int p10 = (iu + 1) * (vSegs + 1) + iv;
                    int p11 = p10 + 1;
                    b.AddFlatQuad(pts[p00], pts[p01], pts[p11], pts[p10],
                        cols[p00], cols[p01], cols[p11], cols[p10], normalUpBias: 0.25f);
                }
            }
        }

        static void AddRealFracturedBoulder(SceneryMeshBuilder b, Vector3 offset, Vector3 scale, Quaternion rot,
                                            int subdiv, int seed, Color footCol, Color midCol, Color topCol,
                                            int surface, float tint, float baseShade)
        {
            // Fractured icosphere sliced by 4 natural cleavage planes — angular broken stone, zero smooth blobs.
            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var vertsList = new List<Vector3>(42)
            {
                new Vector3(-1,  phi,  0).normalized, new Vector3( 1,  phi,  0).normalized,
                new Vector3(-1, -phi,  0).normalized, new Vector3( 1, -phi,  0).normalized,
                new Vector3( 0, -1,  phi).normalized, new Vector3( 0,  1,  phi).normalized,
                new Vector3( 0, -1, -phi).normalized, new Vector3( 0,  1, -phi).normalized,
                new Vector3( phi,  0, -1).normalized, new Vector3( phi,  0,  1).normalized,
                new Vector3(-phi,  0, -1).normalized, new Vector3(-phi,  0,  1).normalized
            };
            var trisList = new List<int>(240)
            {
                0, 11, 5,  0, 5, 1,   0, 1, 7,   0, 7, 10,  0, 10, 11,
                1, 5, 9,   5, 11, 4,  11, 10, 2, 10, 7, 6,  7, 1, 8,
                3, 9, 4,   3, 4, 2,   3, 2, 6,   3, 6, 8,   3, 8, 9,
                4, 9, 5,   2, 4, 11,  6, 2, 10,  8, 6, 7,   9, 8, 1
            };
            for (int i = 0; i < trisList.Count; i += 3)
            {
                Vector3 a = vertsList[trisList[i]];
                Vector3 vB = vertsList[trisList[i + 1]];
                Vector3 c = vertsList[trisList[i + 2]];
                if (Vector3.Dot(Vector3.Cross(vB - a, c - a), a + vB + c) < 0f)
                {
                    int tmp = trisList[i + 1];
                    trisList[i + 1] = trisList[i + 2];
                    trisList[i + 2] = tmp;
                }
            }
            if (subdiv > 0)
            {
                var midMap = new Dictionary<long, int>();
                var nextTris = new List<int>(trisList.Count * 4);
                for (int i = 0; i < trisList.Count; i += 3)
                {
                    int v0 = trisList[i], v1 = trisList[i + 1], v2 = trisList[i + 2];
                    int m01 = GetRockMid(v0, v1, vertsList, midMap);
                    int m12 = GetRockMid(v1, v2, vertsList, midMap);
                    int m20 = GetRockMid(v2, v0, vertsList, midMap);
                    nextTris.Add(v0);  nextTris.Add(m01); nextTris.Add(m20);
                    nextTris.Add(v1);  nextTris.Add(m12); nextTris.Add(m01);
                    nextTris.Add(v2);  nextTris.Add(m20); nextTris.Add(m12);
                    nextTris.Add(m01); nextTris.Add(m12); nextTris.Add(m20);
                }
                trisList = nextTris;
            }

            var cutNorms = new Vector3[4];
            var cutDists = new float[4];
            for (int c = 0; c < 4; c++)
            {
                float az = SceneryNoise.Hash(seed, c * 13 + 3, 17) * (Mathf.PI * 2f);
                float el = c == 0 ? (0.48f + SceneryNoise.Hash(seed, c, 29) * 0.42f) : (SceneryNoise.Hash(seed, c * 17, 29) * 0.85f - 0.12f);
                float ce = Mathf.Cos(el);
                cutNorms[c] = new Vector3(Mathf.Cos(az) * ce, Mathf.Sin(el), Mathf.Sin(az) * ce).normalized;
                cutDists[c] = 0.60f + SceneryNoise.Hash(seed, c * 23 + 7, 41) * 0.28f;
            }

            int vCount = vertsList.Count;
            var verts = new Vector3[vCount];
            var cols = new Color[vCount];
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < vCount; i++)
            {
                Vector3 dir = vertsList[i];
                float n1 = SceneryNoise.Fbm3D(dir.x * 1.6f, dir.y * 1.8f, dir.z * 1.6f, 3, seed);
                float n2 = SceneryNoise.Value3D(dir.x * 3.4f, dir.y * 2.6f, dir.z * 3.4f, seed + 53);
                Vector3 p = dir * (0.76f + n1 * 0.38f + (n2 - 0.5f) * 0.18f);

                for (int c = 0; c < 4; c++)
                {
                    float proj = Vector3.Dot(p, cutNorms[c]);
                    if (proj > cutDists[c])
                        p -= cutNorms[c] * ((proj - cutDists[c]) * 0.82f);
                }
                if (p.y < -0.22f) p.y = -0.22f + (p.y + 0.22f) * 0.25f;
                p.x *= 1f + Mathf.Sin(p.y * 8.5f + seed) * 0.06f;
                p.z *= 1f + Mathf.Sin(p.y * 8.5f + seed) * 0.06f;

                p = rot * Vector3.Scale(p, scale);
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
                verts[i] = p;
            }

            float spanY = Mathf.Max(0.1f, maxY - minY);
            float liftY = -minY - scale.y * 0.10f;
            for (int i = 0; i < vCount; i++)
            {
                float hNorm = Mathf.Clamp01((verts[i].y - minY) / spanY);
                verts[i] = new Vector3(verts[i].x, verts[i].y + liftY, verts[i].z) + offset;
                cols[i] = hNorm < 0.36f
                    ? Color.Lerp(footCol, midCol, hNorm / 0.36f)
                    : Color.Lerp(midCol, topCol, (hNorm - 0.36f) / 0.64f);
            }

            SetSurf(b, surface, tint: tint, turn: false, shade: baseShade);
            b.AddFlatIndexed(verts, cols, trisList.ToArray(), topHighlight: 0.12f, facetJitter: 0.035f, seed: seed);
        }

        static int GetRockMid(int i0, int i1, List<Vector3> verts, Dictionary<long, int> cache)
        {
            int lo = i0 < i1 ? i0 : i1;
            int hi = i0 < i1 ? i1 : i0;
            long key = ((long)lo << 32) | (uint)hi;
            int idx;
            if (cache.TryGetValue(key, out idx)) return idx;
            idx = verts.Count;
            verts.Add((verts[i0] + verts[i1]).normalized);
            cache[key] = idx;
            return idx;
        }

        static void AddRealStoneArchSpan(SceneryMeshBuilder b, Vector3 baseCenter, float clearSpan, float springY,
                                         float archDepth, float ringThick, int voussoirs, int seed,
                                         Color shdCol, Color midCol, Color sunCol)
        {
            float rIn = clearSpan * 0.5f;
            float rOut = rIn + ringThick;
            float hz = archDepth * 0.5f;

            for (int k = 0; k < voussoirs; k++)
            {
                float a0 = Mathf.PI * (k / (float)voussoirs);
                float a1 = Mathf.PI * ((k + 1) / (float)voussoirs);
                bool keystone = k == voussoirs / 2;
                float rO = keystone ? rOut + 0.09f : rOut * (0.97f + 0.06f * SceneryNoise.Hash(k, seed, 7));
                float rI = rIn * (0.99f + 0.03f * SceneryNoise.Hash(k, seed, 13));
                float gap = 0.018f;
                float ta0 = a0 + gap;
                float ta1 = a1 - gap;
                float c0 = Mathf.Cos(ta0), s0 = Mathf.Sin(ta0);
                float c1 = Mathf.Cos(ta1), s1 = Mathf.Sin(ta1);

                // Block corners in X-Y arch plane extruded along Z (-hz..+hz).
                Vector3 i0B = baseCenter + new Vector3(-c0 * rI, springY + s0 * rI, -hz);
                Vector3 i1B = baseCenter + new Vector3(-c1 * rI, springY + s1 * rI, -hz);
                Vector3 o0B = baseCenter + new Vector3(-c0 * rO, springY + s0 * rO, -hz);
                Vector3 o1B = baseCenter + new Vector3(-c1 * rO, springY + s1 * rO, -hz);

                Vector3 i0F = new Vector3(i0B.x, i0B.y, baseCenter.z + hz);
                Vector3 i1F = new Vector3(i1B.x, i1B.y, baseCenter.z + hz);
                Vector3 o0F = new Vector3(o0B.x, o0B.y, baseCenter.z + hz);
                Vector3 o1F = new Vector3(o1B.x, o1B.y, baseCenter.z + hz);

                Color cFace = keystone ? sunCol : ((k & 1) == 0 ? midCol : Color.Lerp(midCol, sunCol, 0.45f));
                Color cUnder = Palette.Darker(shdCol, 0.16f);

                SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.06f);
                // Front (+Z) and Back (-Z) arch faces
                b.AddFlatQuad(i1F, o1F, o0F, i0F, cFace, sunCol, sunCol, cFace);
                b.AddFlatQuad(i0B, o0B, o1B, i1B, cFace, sunCol, sunCol, cFace);
                // Outer extrados top
                b.AddFlatQuad(o0B, o0F, o1F, o1B, sunCol, sunCol, sunCol, sunCol);
                // End joint faces
                b.AddFlatQuad(i0F, o0F, o0B, i0B, shdCol, cFace, cFace, shdCol);
                b.AddFlatQuad(i1B, o1B, o1F, i1F, shdCol, cFace, cFace, shdCol);
                // Shaded intrados underside
                SetSurf(b, RealLook.Sandstone, tint: 0.52f, turn: false, shade: 0.34f);
                b.AddFlatQuad(i0F, i0B, i1B, i1F, cUnder, cUnder, cUnder, cUnder);
            }
        }

        // =====================================================================================
        //  5. REAL DUNES MESHES (worn sandstone ruins, mud-brick village, linen tents, clay jars)
        // =====================================================================================

        static Mesh BuildRealSculptedDuneRidge(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 61100 + variant * 421;

            // Natural sun-baked Sahara gold tones letting RealLook.DuneSand photo texture lead!
            Color sandCrest  = new Color(0.92f, 0.82f, 0.59f);
            Color sandSunA   = new Color(0.86f, 0.74f, 0.50f);
            Color sandSunB   = new Color(0.81f, 0.68f, 0.45f);
            Color sandFoot   = new Color(0.79f, 0.66f, 0.44f);
            Color slipTop    = new Color(0.76f, 0.62f, 0.41f);
            Color slipMid    = new Color(0.69f, 0.55f, 0.36f);
            Color slipFoot   = new Color(0.76f, 0.63f, 0.42f);

            const int lenSegs = 8;
            const int profSegs = 6;
            int cols = lenSegs + 1;
            int rows = profSegs + 1;

            float[] profZ = { -1.24f, -0.84f, -0.48f, -0.18f, 0.00f, 0.36f, 0.78f };
            float[] profH = { -0.14f,  0.22f,  0.54f,  0.84f, 1.00f, 0.48f, -0.14f };

            float crescentCurve = variant == 0 ? 0.34f : (variant == 1 ? -0.28f : 0.22f);
            float sWave = variant == 2 ? 0.16f : 0.08f;

            var verts = new Vector3[cols * rows];
            var vCols = new Color[cols * rows];

            for (int ix = 0; ix < cols; ix++)
            {
                float u = ix / (float)lenSegs;
                float s = u * 2f - 1f;
                float env = Mathf.Sin(u * Mathf.PI);
                float crestEnv = Mathf.Pow(Mathf.Max(0f, env), 0.72f);

                float spineZ = crescentCurve * (1f - s * s) + Mathf.Sin(s * Mathf.PI) * sWave;
                float xPos = s * (variant == 1 ? 1.18f : 1.05f);

                for (int iz = 0; iz < rows; iz++)
                {
                    float widthEnv = 0.30f + 0.70f * env;
                    float zPos = spineZ + profZ[iz] * widthEnv;
                    float yPos = profH[iz] < 0f
                        ? profH[iz]
                        : profH[iz] * crestEnv * (0.94f + 0.12f * SceneryNoise.Hash(ix, iz, seed));

                    int idx = ix * rows + iz;
                    verts[idx] = new Vector3(xPos, yPos, zPos);

                    Color c;
                    if (iz == 0)      c = sandFoot;
                    else if (iz == 1) c = sandSunB;
                    else if (iz == 2) c = sandSunA;
                    else if (iz == 3) c = Color.Lerp(sandSunB, sandCrest, 0.56f);
                    else if (iz == 4) c = Color.Lerp(sandSunA, sandCrest, crestEnv);
                    else if (iz == 5) c = Color.Lerp(slipMid, slipTop, 0.45f);
                    else              c = slipFoot;
                    vCols[idx] = c;
                }
            }

            for (int ix = 0; ix < lenSegs; ix++)
            {
                for (int iz = 0; iz < profSegs; iz++)
                {
                    SetSurf(b, RealLook.DuneSand, tint: 0.62f, turn: false, shade: iz >= 4 ? 0.16f : (iz == 0 ? 0.08f : 0f));
                    int a = ix * rows + iz;
                    int bPt = ix * rows + (iz + 1);
                    int cPt = (ix + 1) * rows + (iz + 1);
                    int dPt = (ix + 1) * rows + iz;
                    b.AddFlatQuad(verts[a], verts[bPt], verts[cPt], verts[dPt],
                        vCols[a], vCols[bPt], vCols[cPt], vCols[dPt], normalUpBias: iz < 4 ? 0.24f : 0.28f);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("DuneRidge_" + variant + "|R");
        }

        static Mesh BuildRealOchreOutcrop(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 62100 + variant * 359;
            var rng = new System.Random(seed);

            Color sandToe   = new Color(0.84f, 0.72f, 0.50f);
            Color stoneShd  = new Color(0.60f, 0.47f, 0.30f);
            Color stoneMid  = new Color(0.76f, 0.62f, 0.42f);
            Color stoneSun  = new Color(0.88f, 0.77f, 0.56f);

            // Layered wind-undercut ochre sandstone rock slabs + fractured base boulders + banked sand apron.
            int slabs = 2 + (variant & 1);
            for (int k = 0; k < slabs; k++)
            {
                bool main = k == 0;
                float rx = main ? SceneryNoise.Range(rng, 2.7f, 3.7f) : SceneryNoise.Range(rng, 1.5f, 2.3f);
                float rz = main ? SceneryNoise.Range(rng, 2.3f, 3.1f) : SceneryNoise.Range(rng, 1.3f, 2.0f);
                float h  = main ? SceneryNoise.Range(rng, 1.50f, 2.25f) : SceneryNoise.Range(rng, 0.88f, 1.40f);
                Vector3 pos = main
                    ? new Vector3(0f, -0.35f, 0f)
                    : new Vector3((k == 1 ? -1f : 1f) * SceneryNoise.Range(rng, 1.7f, 2.7f), -0.35f, SceneryNoise.Range(rng, -1.1f, 1.1f));
                Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Range(rng, -18f, 18f), 0f);
                AddRealFracturedBoulder(b, pos, new Vector3(rx, h, rz), rot, subdiv: main ? 1 : 0,
                    seed: seed + k * 71, stoneShd, stoneMid, stoneSun,
                    RealLook.Sandstone, tint: 0.58f, baseShade: 0.12f);

                // Stepped wind-carved cap ledge sitting on top of the main slab.
                if (main)
                {
                    AddRealFracturedBoulder(b, pos + new Vector3(0.25f, h * 0.52f, -0.15f),
                        new Vector3(rx * 0.72f, h * 0.54f, rz * 0.74f),
                        Quaternion.Euler(0f, 24f, 0f), subdiv: 0, seed: seed + 193,
                        stoneShd, stoneMid, stoneSun, RealLook.Sandstone, tint: 0.55f, baseShade: 0.16f);
                }
            }

            // Wind-banked sand skirt hugging one flank + 2 small fallen sandstone blocks.
            AddRealSandDrift(b, new Vector3(-0.6f, -0.10f, 2.15f), 14f, 4.6f, 2.1f, 0.58f, seed + 311,
                sandToe, stoneSun, stoneShd);
            AddRealFracturedBoulder(b, new Vector3(2.4f, -0.12f, 1.6f), new Vector3(0.65f, 0.42f, 0.58f),
                Quaternion.Euler(6f, 42f, -4f), 0, seed + 401, stoneShd, stoneMid, stoneSun,
                RealLook.Sandstone, tint: 0.55f, baseShade: 0.18f);

            SetSurf(b, 0);
            return b.ToMesh("OchreOutcrop_" + variant + "|R");
        }

        static Mesh BuildRealOchreRock(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 62600 + variant * 211;
            var rng = new System.Random(seed);

            Color stoneShd = new Color(0.56f, 0.43f, 0.28f);
            Color stoneMid = variant % 2 == 0 ? new Color(0.76f, 0.62f, 0.42f) : new Color(0.70f, 0.56f, 0.37f);
            Color stoneSun = new Color(0.86f, 0.75f, 0.54f);

            AddRealFracturedBoulder(b, new Vector3(0f, -0.12f, 0f),
                new Vector3(SceneryNoise.Range(rng, 0.86f, 1.24f), SceneryNoise.Range(rng, 0.58f, 0.96f), SceneryNoise.Range(rng, 0.74f, 1.12f)),
                Quaternion.Euler(SceneryNoise.Range(rng, -6f, 6f), SceneryNoise.Range(rng, 0f, 360f), SceneryNoise.Range(rng, -6f, 6f)),
                subdiv: 0, seed: seed, stoneShd, stoneMid, stoneSun, RealLook.Sandstone, tint: 0.58f, baseShade: 0.14f);

            SetSurf(b, 0);
            return b.ToMesh("OchreRock_" + variant + "|R");
        }

        static Mesh BuildRealCaravanTent(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 63100 + variant * 197;

            // Dusty natural-dye heavy woven nomad linen (photo Linen weave leads while muted stripes stay).
            Color stripeA = variant == 0
                ? new Color(0.54f, 0.21f, 0.17f) // sun-faded madder crimson
                : (variant == 1 ? new Color(0.20f, 0.31f, 0.42f) : new Color(0.68f, 0.47f, 0.22f)); // dusty indigo or ochre
            Color stripeB = new Color(0.83f, 0.77f, 0.64f); // raw unbleached desert linen
            Color stripeC = variant == 2 ? new Color(0.46f, 0.24f, 0.17f) : new Color(0.58f, 0.45f, 0.28f);
            Color clothUnder = new Color(0.16f, 0.12f, 0.09f);
            Color poleDark = new Color(0.28f, 0.20f, 0.13f);
            Color poleLight = new Color(0.52f, 0.39f, 0.25f);
            Color ropeDark = new Color(0.42f, 0.34f, 0.22f);
            Color ropeSun = new Color(0.68f, 0.59f, 0.42f);
            Color leatherDark = new Color(0.26f, 0.15f, 0.09f);
            Color leatherMid = new Color(0.44f, 0.27f, 0.15f);

            float w = variant == 0 ? 5.6f : (variant == 1 ? 4.8f : 5.2f);
            float d = variant == 0 ? 4.4f : 3.8f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float eaveH = 1.65f;
            float peakH = variant == 0 ? 3.25f : 2.95f;

            // 1. Hand-cut gnarled wooden ridge poles, crossbeam & corner poles (PalmBark, slight lean).
            SetSurf(b, RealLook.PalmBark, tint: 0.48f, turn: false, shade: 0.14f);
            Vector3 pRidgeL = new Vector3(-hw * 0.52f, peakH + 0.22f, 0f);
            Vector3 pRidgeR = new Vector3( hw * 0.52f, peakH + 0.22f, 0f);
            AddRealWrappedCylinder(b, new Vector3(-hw * 0.54f, -0.30f, 0.03f), pRidgeL, 0.085f, 0.062f, 6, poleDark, poleLight, true, false, true, 0.10f, seed + 1);
            AddRealWrappedCylinder(b, new Vector3( hw * 0.54f, -0.30f, -0.02f), pRidgeR, 0.085f, 0.062f, 6, poleDark, poleLight, true, false, true, 0.10f, seed + 7);
            AddRealWrappedCylinder(b, pRidgeL - Vector3.up * 0.16f - Vector3.right * 0.28f, pRidgeR - Vector3.up * 0.16f + Vector3.right * 0.28f,
                0.058f, 0.055f, 5, poleDark, poleLight, true, true, true, 0.08f, seed + 13);

            // Corner & mid-side awning poles + sagging hemp guy ropes down to angled wooden pegs.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 pBase = new Vector3(sx * (hw + 0.04f), -0.25f, sz * (hd + 0.04f));
                    Vector3 pTop = new Vector3(sx * hw, eaveH + 0.10f, sz * hd);
                    SetSurf(b, RealLook.PalmBark, tint: 0.48f, turn: false, shade: 0.12f);
                    AddRealWrappedCylinder(b, pBase, pTop, 0.064f, 0.050f, 5, poleDark, poleLight, true, false, true, 0.10f, seed + sx * 19 + sz * 31);

                    // Wooden tent peg driven angled into sand + sagging hemp guy rope.
                    Vector3 pegTop = new Vector3(sx * (hw + 1.15f), 0.14f, sz * (hd + 0.96f));
                    Vector3 pegBot = new Vector3(sx * (hw + 1.02f), -0.18f, sz * (hd + 0.84f));
                    SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.20f);
                    AddRealWrappedCylinder(b, pegBot, pegTop, 0.036f, 0.028f, 4, poleDark, poleLight, true, false, false);

                    SetSurf(b, RealLook.Linen, tint: 0.25f, turn: false, shade: 0.08f);
                    AddRealSagRope(b, pTop - Vector3.up * 0.10f, pegTop - Vector3.up * 0.04f, sag: 0.10f, radius: 0.022f, segs: 3, ropeDark, ropeSun);
                }
            }

            // 2. Heavy woven Linen canopy subdivided along slope AND ridge for real catenary cloth sag!
            const int stripes = 7;
            const int slopeSteps = 3;
            for (int s = 0; s < stripes; s++)
            {
                float u0 = s / (float)stripes;
                float u1 = (s + 1) / (float)stripes;
                float x0 = Mathf.Lerp(-hw - 0.30f, hw + 0.30f, u0);
                float x1 = Mathf.Lerp(-hw - 0.30f, hw + 0.30f, u1);

                Color c = (s % 3 == 0) ? stripeA : ((s % 3 == 1) ? stripeB : stripeC);
                Color cShd = Palette.Darker(c, 0.24f);

                // Ridge sags between the two inner ridge poles and droops gently outside them.
                float ridgeSag0 = Mathf.Sin(u0 * Mathf.PI) * 0.24f;
                float ridgeSag1 = Mathf.Sin(u1 * Mathf.PI) * 0.24f;
                Vector3 r0 = new Vector3(x0, peakH - ridgeSag0, 0f);
                Vector3 r1 = new Vector3(x1, peakH - ridgeSag1, 0f);
                Vector3 f0 = new Vector3(x0, eaveH - Mathf.Sin(u0 * Mathf.PI) * 0.14f,  hd + 0.28f);
                Vector3 f1 = new Vector3(x1, eaveH - Mathf.Sin(u1 * Mathf.PI) * 0.14f,  hd + 0.28f);
                Vector3 b0 = new Vector3(x0, eaveH - Mathf.Sin(u0 * Mathf.PI) * 0.14f, -hd - 0.28f);
                Vector3 b1 = new Vector3(x1, eaveH - Mathf.Sin(u1 * Mathf.PI) * 0.14f, -hd - 0.28f);

                // Front & back curved sagging cloth slopes (3 strips each -> realistic drape!).
                for (int k = 0; k < slopeSteps; k++)
                {
                    float tA = k / (float)slopeSteps;
                    float tB = (k + 1) / (float)slopeSteps;
                    float droopA = Mathf.Sin(tA * Mathf.PI) * 0.22f;
                    float droopB = Mathf.Sin(tB * Mathf.PI) * 0.22f;

                    Vector3 fa0 = Vector3.Lerp(r0, f0, tA) - Vector3.up * droopA;
                    Vector3 fa1 = Vector3.Lerp(r1, f1, tA) - Vector3.up * droopA;
                    Vector3 fb0 = Vector3.Lerp(r0, f0, tB) - Vector3.up * droopB;
                    Vector3 fb1 = Vector3.Lerp(r1, f1, tB) - Vector3.up * droopB;

                    SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: k == slopeSteps - 1 ? 0.14f : 0.04f);
                    b.AddFlatQuad(fa0, fb0, fb1, fa1, c, c, c, c);
                    SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.52f);
                    b.AddFlatQuad(fa1, fb1, fb0, fa0, clothUnder, clothUnder, clothUnder, clothUnder);

                    Vector3 ba0 = Vector3.Lerp(b0, r0, tA) - Vector3.up * droopA;
                    Vector3 ba1 = Vector3.Lerp(b1, r1, tA) - Vector3.up * droopA;
                    Vector3 bb0 = Vector3.Lerp(b0, r0, tB) - Vector3.up * droopB;
                    Vector3 bb1 = Vector3.Lerp(b1, r1, tB) - Vector3.up * droopB;

                    SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: k == 0 ? 0.16f : 0.06f);
                    b.AddFlatQuad(ba0, bb0, bb1, ba1, k == 0 ? cShd : c, c, c, k == 0 ? cShd : c);
                    SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.52f);
                    b.AddFlatQuad(ba1, bb1, bb0, ba0, clothUnder, clothUnder, clothUnder, clothUnder);
                }

                // Back draped skirt billowing softly into the sand.
                Vector3 bMid0 = new Vector3(x0, eaveH * 0.45f, -hd - 0.34f);
                Vector3 bMid1 = new Vector3(x1, eaveH * 0.45f, -hd - 0.34f);
                Vector3 bBot0 = new Vector3(x0, -0.20f, -hd - 0.48f);
                Vector3 bBot1 = new Vector3(x1, -0.20f, -hd - 0.48f);
                SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: 0.22f);
                b.AddFlatQuad(bMid0, b0, b1, bMid1, cShd, cShd, cShd, cShd);
                b.AddFlatQuad(bBot0, bMid0, bMid1, bBot1, Palette.Darker(cShd, 0.16f), cShd, cShd, Palette.Darker(cShd, 0.16f));

                // Front scalloped valance overhang flap with dusty hem shadow.
                float flapDrop = 0.32f + ((s & 1) == 0 ? 0.08f : 0f);
                Vector3 v0 = f0 - Vector3.up * flapDrop;
                Vector3 v1 = f1 - Vector3.up * flapDrop;
                SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: 0.12f);
                b.AddFlatQuad(f0, v0, v1, f1, c, cShd, cShd, c);
                SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.48f);
                b.AddFlatQuad(f1, v1, v0, f0, clothUnder, clothUnder, clothUnder, clothUnder);
            }

            // 3. Closed sagging side linen curtains + rolled-back front door tiebacks.
            Color sideMain = stripeA;
            Color sideShd = Palette.Darker(sideMain, 0.26f);
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * (hw + 0.16f);
                Vector3 botB = new Vector3(sx + side * 0.14f, -0.20f, -hd - 0.26f);
                Vector3 botF = new Vector3(sx + side * 0.10f, -0.20f,  hd + 0.16f);
                Vector3 topB = new Vector3(sx, eaveH, -hd - 0.26f);
                Vector3 topF = new Vector3(sx, eaveH,  hd + 0.16f);
                Vector3 pk   = new Vector3(sx, peakH - 0.08f, 0f);

                SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: 0.18f);
                if (side > 0)
                {
                    b.AddFlatQuad(botB, topB, topF, botF, sideShd, sideMain, sideMain, sideShd);
                    b.AddFlatTriangle(topB, pk, topF, sideMain, stripeB, sideMain);
                    SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.54f);
                    b.AddFlatQuad(botF, topF, topB, botB, clothUnder, clothUnder, clothUnder, clothUnder);
                }
                else
                {
                    b.AddFlatQuad(botF, topF, topB, botB, sideShd, sideMain, sideMain, sideShd);
                    b.AddFlatTriangle(topF, pk, topB, sideMain, stripeB, sideMain);
                    SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.54f);
                    b.AddFlatQuad(botB, topB, topF, botF, clothUnder, clothUnder, clothUnder, clothUnder);
                }
            }

            // 4. Shaded interior kilim floor mat & leather-and-burlap cargo bundles tucked inside!
            SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.36f);
            Color matCol = new Color(0.46f, 0.21f, 0.16f);
            b.AddFlatQuad(
                new Vector3(-hw + 0.32f, 0.05f, -hd + 0.35f),
                new Vector3(-hw + 0.32f, 0.05f,  hd - 0.15f),
                new Vector3( hw - 0.32f, 0.05f,  hd - 0.15f),
                new Vector3( hw - 0.32f, 0.05f, -hd + 0.35f),
                clothUnder, matCol, matCol, clothUnder);

            // Leather saddle pack & grain sack resting inside the back corner.
            SetSurf(b, RealLook.Leather, tint: 0.45f, turn: false, shade: 0.28f);
            AddRealWornBlock(b, -hw + 0.55f, -hw + 1.45f, 0.04f, 0.62f, -hd + 0.55f, -hd + 1.25f, 0.14f, seed + 88,
                leatherDark, leatherMid, leatherMid);
            SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.24f);
            AddRealWornBlock(b, hw - 1.45f, hw - 0.55f, 0.04f, 0.56f, -hd + 0.65f, -hd + 1.35f, 0.14f, seed + 97,
                ropeDark, stripeB, stripeB);

            SetSurf(b, 0);
            return b.ToMesh("CaravanTent_" + variant + "|R");
        }

        static Mesh BuildRealCaravanRug(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Muted dusty natural-dye wool kilim rug (4-sided border + guard + diamond medallions + fringe).
            Color outerCol  = variant == 0 ? new Color(0.48f, 0.19f, 0.16f) : new Color(0.18f, 0.28f, 0.36f);
            Color guardCol  = new Color(0.76f, 0.69f, 0.54f);
            Color fieldCol  = variant == 0 ? new Color(0.64f, 0.42f, 0.21f) : new Color(0.52f, 0.22f, 0.17f);
            Color motifCol  = variant == 0 ? new Color(0.20f, 0.26f, 0.34f) : new Color(0.78f, 0.71f, 0.56f);
            Color fringeCol = new Color(0.76f, 0.70f, 0.56f);

            float hw = 1.35f;
            float hd = 1.95f;
            float y = 0.052f;

            SetSurf(b, RealLook.Linen, tint: 0.16f, turn: false, shade: 0.10f);
            // Outer border
            b.AddFlatQuad(new Vector3(-hw, y, -hd), new Vector3(-hw, y, hd), new Vector3(hw, y, hd), new Vector3(hw, y, -hd),
                Palette.Darker(outerCol, 0.10f), outerCol, outerCol, Palette.Darker(outerCol, 0.10f));
            // Guard frame
            b.AddFlatQuad(new Vector3(-hw * 0.80f, y + 0.008f, -hd * 0.82f), new Vector3(-hw * 0.80f, y + 0.008f, hd * 0.82f),
                new Vector3(hw * 0.80f, y + 0.008f, hd * 0.82f), new Vector3(hw * 0.80f, y + 0.008f, -hd * 0.82f),
                guardCol, guardCol, guardCol, guardCol);
            // Inner field
            b.AddFlatQuad(new Vector3(-hw * 0.68f, y + 0.015f, -hd * 0.72f), new Vector3(-hw * 0.68f, y + 0.015f, hd * 0.72f),
                new Vector3(hw * 0.68f, y + 0.015f, hd * 0.72f), new Vector3(hw * 0.68f, y + 0.015f, -hd * 0.72f),
                fieldCol, fieldCol, fieldCol, fieldCol);

            // 3 woven diamond medallions along rug spine
            for (int d = -1; d <= 1; d++)
            {
                float cz = d * (hd * 0.38f);
                float rx = hw * 0.42f;
                float rz = hd * 0.18f;
                b.AddFlatQuad(new Vector3(0f, y + 0.022f, cz - rz), new Vector3(-rx, y + 0.022f, cz),
                    new Vector3(0f, y + 0.022f, cz + rz), new Vector3(rx, y + 0.022f, cz),
                    motifCol, motifCol, motifCol, motifCol);
                b.AddFlatQuad(new Vector3(0f, y + 0.026f, cz - rz * 0.46f), new Vector3(-rx * 0.46f, y + 0.026f, cz),
                    new Vector3(0f, y + 0.026f, cz + rz * 0.46f), new Vector3(rx * 0.46f, y + 0.026f, cz),
                    guardCol, guardCol, guardCol, guardCol);
            }

            // Woven fringe tassels at both ends
            for (int end = -1; end <= 1; end += 2)
            {
                float z0 = end > 0 ? hd : -hd - 0.20f;
                float z1 = end > 0 ? hd + 0.20f : -hd;
                for (int k = 0; k < 7; k++)
                {
                    float fx0 = Mathf.Lerp(-hw + 0.06f, hw - 0.22f, k / 6f);
                    float fx1 = fx0 + 0.14f;
                    b.AddFlatQuad(new Vector3(fx0, y, z0), new Vector3(fx0, y, z1),
                        new Vector3(fx1, y, z1), new Vector3(fx1, y, z0),
                        fringeCol, fringeCol, fringeCol, fringeCol);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("CaravanRug_" + variant + "|R");
        }

        static Mesh BuildRealClayPotCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color terraBase = new Color(0.66f, 0.40f, 0.26f);
            Color terraDark = new Color(0.40f, 0.23f, 0.14f);
            Color buffBase  = new Color(0.76f, 0.65f, 0.48f);
            Color buffDark  = new Color(0.48f, 0.39f, 0.27f);
            Color ochreBand = new Color(0.50f, 0.27f, 0.17f);
            Color ropeCol   = new Color(0.68f, 0.59f, 0.42f);

            // Tall hand-thrown amphora with hollow mouth, neck rope binding & twin handles.
            AddRealClayAmphora(b, new Vector3(-0.34f, -0.06f, 0.10f), height: 1.05f, bellyR: 0.36f,
                terraDark, terraBase, ochreBand, ropeCol, withHandles: true, seed: 641 + variant);
            // Medium buff water jar.
            AddRealClayAmphora(b, new Vector3(0.36f, -0.06f, -0.14f), height: 0.78f, bellyR: 0.32f,
                buffDark, buffBase, terraBase, ropeCol, withHandles: false, seed: 733 + variant);

            if (variant != 1)
            {
                AddRealClayAmphora(b, new Vector3(0.05f, -0.06f, 0.46f), height: 0.56f, bellyR: 0.26f,
                    terraDark, Color.Lerp(terraBase, buffBase, 0.35f), buffDark, ropeCol, withHandles: false, seed: 827 + variant);
            }
            if (variant == 2)
            {
                // Half-buried tipped jar resting on its side in drifted sand.
                SetSurf(b, RealLook.WornPlaster, tint: 0.24f, turn: false, shade: 0.22f);
                AddRealWrappedCylinder(b, new Vector3(-0.72f, 0.16f, -0.42f), new Vector3(-0.16f, 0.30f, -0.66f),
                    0.23f, 0.15f, 8, buffDark, buffBase, true, true, true, 0.04f, 911);
            }

            SetSurf(b, 0);
            return b.ToMesh("ClayPots_" + variant + "|R");
        }

        static void AddRealClayAmphora(SceneryMeshBuilder b, Vector3 basePos, float height, float bellyR,
                                       Color colDark, Color colMain, Color bandCol, Color ropeCol,
                                       bool withHandles, int seed)
        {
            const int segs = 8;
            float[] hs = { 0f, 0.20f, 0.46f, 0.70f, 0.86f, 0.96f, 1.00f };
            float[] rs = { 0.46f, 0.88f, 1.00f, 0.72f, 0.40f, 0.48f, 0.42f };

            float vAcc = 0f;
            for (int k = 0; k < hs.Length - 1; k++)
            {
                Vector3 p0 = basePos + Vector3.up * (hs[k] * height);
                Vector3 p1 = basePos + Vector3.up * (hs[k + 1] * height);
                float r0 = bellyR * rs[k];
                float r1 = bellyR * rs[k + 1];
                Color c0 = k == 0 ? colDark : (k == 2 ? bandCol : colMain);
                Color c1 = k == 1 ? bandCol : (k == hs.Length - 2 ? Palette.Lighter(colMain, 0.08f) : colMain);
                float shade = k == 0 ? 0.30f : (k == 3 ? 0.18f : 0.08f);
                SetSurf(b, RealLook.WornPlaster, tint: 0.22f, turn: false, shade: shade);
                AddRealWrappedCylinder(b, p0, p1, r0, r1, segs, c0, c1, capTop: false, capBot: false,
                    smooth: true, wobble: 0.025f, seed: seed + k * 13, vOffset: vAcc);
                vAcc += (hs[k + 1] - hs[k]) * height;
            }

            // Recessed dark hollow mouth interior (replaces solid flat cap!).
            SetSurf(b, 0, 0f, false, 0.65f);
            Color mouthDark = new Color(0.08f, 0.06f, 0.05f);
            AddRealWrappedCylinder(b, basePos + Vector3.up * (height * 0.90f), basePos + Vector3.up * (height * 0.99f),
                bellyR * 0.34f, bellyR * 0.36f, segs, mouthDark, mouthDark, capTop: true, capBot: false, smooth: false);

            // Woven hemp cord tied around the neck + twin arched clay handles.
            if (withHandles)
            {
                SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.12f);
                AddRealWrappedCylinder(b, basePos + Vector3.up * (height * 0.78f), basePos + Vector3.up * (height * 0.85f),
                    bellyR * 0.46f, bellyR * 0.45f, 8, Palette.Darker(ropeCol, 0.22f), ropeCol, false, false, false);

                SetSurf(b, RealLook.WornPlaster, tint: 0.22f, turn: false, shade: 0.16f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Vector3 hBot = basePos + new Vector3(sx * bellyR * 0.82f, height * 0.56f, 0f);
                    Vector3 hMid = basePos + new Vector3(sx * bellyR * 1.12f, height * 0.73f, 0f);
                    Vector3 hTop = basePos + new Vector3(sx * bellyR * 0.44f, height * 0.88f, 0f);
                    GreenWorldMeshes.AddOrientedBeam(b, hBot, hMid, 0.038f, 0.028f, colDark, colMain, Vector3.forward);
                    GreenWorldMeshes.AddOrientedBeam(b, hMid, hTop, 0.036f, 0.026f, colDark, colMain, Vector3.forward);
                }
            }
        }

        static Mesh BuildRealColdCampfireRing()
        {
            var b = new SceneryMeshBuilder();
            Color stoneCol  = new Color(0.64f, 0.53f, 0.37f);
            Color stoneDark = new Color(0.24f, 0.19f, 0.14f);
            Color stoneTop  = new Color(0.78f, 0.68f, 0.49f);
            Color ashLight  = new Color(0.52f, 0.49f, 0.45f);
            Color ashDark   = new Color(0.22f, 0.20f, 0.19f);
            Color charLog   = new Color(0.16f, 0.13f, 0.11f);
            Color woodEnd   = new Color(0.46f, 0.34f, 0.22f);

            // Cold wood-ash bed using SandyGround photo surface.
            SetSurf(b, RealLook.SandyGround, tint: 0.25f, turn: false, shade: 0.34f);
            AddRealWrappedCylinder(b, new Vector3(0f, -0.04f, 0f), new Vector3(0f, 0.11f, 0f),
                0.88f, 0.74f, 8, ashDark, ashLight, true, false, false, 0.08f, 64201);

            // 10 irregular broken Sandstone ring stones with soot-darkened shade.
            const int stones = 10;
            for (int i = 0; i < stones; i++)
            {
                float a = (i / (float)stones) * (Mathf.PI * 2f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * 1.02f, -0.05f, Mathf.Sin(a) * 1.02f);
                AddRealFracturedBoulder(b, pos, new Vector3(0.26f, 0.24f + (i % 3) * 0.05f, 0.30f),
                    Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f), 0, 64200 + i * 29,
                    stoneDark, stoneCol, stoneTop, RealLook.Sandstone, tint: 0.50f, baseShade: 0.28f);
            }

            // Charred split firewood sticks & small rusted iron kettle pot resting on a rock.
            SetSurf(b, RealLook.PalmBark, tint: 0.30f, turn: false, shade: 0.45f);
            AddRealWrappedCylinder(b, new Vector3(-0.74f, 0.09f, -0.25f), new Vector3(0.58f, 0.26f, 0.34f), 0.072f, 0.058f, 5, charLog, woodEnd, true, true, false, 0.12f, 64301);
            AddRealWrappedCylinder(b, new Vector3( 0.66f, 0.09f, -0.44f), new Vector3(-0.48f, 0.28f, 0.42f), 0.068f, 0.055f, 5, charLog, woodEnd, true, true, false, 0.12f, 64309);
            AddRealWrappedCylinder(b, new Vector3(-0.18f, 0.11f,  0.68f), new Vector3(0.24f, 0.24f, -0.58f), 0.060f, 0.050f, 5, charLog, charLog, true, true, false, 0.12f, 64317);

            SetSurf(b, RealLook.RustMetal, tint: 0.45f, turn: false, shade: 0.30f);
            Color ironDark = new Color(0.22f, 0.18f, 0.16f);
            AddRealWrappedCylinder(b, new Vector3(0.32f, 0.10f, 0.28f), new Vector3(0.32f, 0.42f, 0.28f),
                0.20f, 0.17f, 7, ironDark, new Color(0.36f, 0.28f, 0.22f), true, false, true);

            SetSurf(b, 0);
            return b.ToMesh("ColdCampfire|R");
        }

        static Mesh BuildRealAncientRuinedColumns(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 65100 + variant * 193;

            // Worn sun-baked desert sandstone ruins: individual flagstones, wind-eroded column drums,
            // broken missing drum pieces, sandstone arch / lintel & wind-drifted sand banked against steps!
            Color colSun   = new Color(0.89f, 0.79f, 0.59f);
            Color colBase  = new Color(0.80f, 0.68f, 0.47f);
            Color colFlute = new Color(0.69f, 0.56f, 0.37f);
            Color colShd   = new Color(0.55f, 0.43f, 0.27f);
            Color sandFoot = new Color(0.82f, 0.70f, 0.47f);
            Color sandSun  = new Color(0.90f, 0.80f, 0.56f);

            // 1. Stepped sandstone stylobate made of individual worn stone blocks (with gaps & missing edge block!).
            SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.18f);
            for (int bx = 0; bx < 4; bx++)
            {
                float x0 = Mathf.Lerp(-3.95f, 3.95f, bx / 4f) + 0.03f;
                float x1 = Mathf.Lerp(-3.95f, 3.95f, (bx + 1) / 4f) - 0.03f;
                float hJit = (SceneryNoise.Hash(bx, seed, 5) - 0.5f) * 0.06f;
                AddRealWornBlock(b, x0, x1, -0.55f, 0.42f + hJit, -2.35f, 2.35f, 0.09f, seed + bx * 17,
                    colShd, colFlute, colBase);
            }
            SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.08f);
            for (int bx = 0; bx < 4; bx++)
            {
                if (variant == 2 && bx == 3) continue; // missing broken corner flagstone!
                float x0 = Mathf.Lerp(-3.55f, 3.55f, bx / 4f) + 0.03f;
                float x1 = Mathf.Lerp(-3.55f, 3.55f, (bx + 1) / 4f) - 0.03f;
                AddRealWornBlock(b, x0, x1, 0.38f, 0.76f, -1.95f, 1.95f, 0.07f, seed + 40 + bx * 23,
                    colShd, colBase, colSun);
            }

            // Wind-drifted golden sand banked up against the stylobate corner.
            AddRealSandDrift(b, new Vector3(2.25f, 0.36f, 1.40f), 26f, 5.2f, 3.1f, 0.72f, seed + 73,
                sandFoot, sandSun, colShd);

            if (variant == 0)
            {
                AddRealDrumColumn(b, new Vector3(-2.55f, 0.70f, -0.20f), 5.35f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true, seed: seed + 101);
                AddRealDrumColumn(b, new Vector3( 0.00f, 0.70f, -0.20f), 4.65f, 0.62f, 0.54f, colShd, colFlute, colBase, colSun, withCap: true, seed: seed + 137);
                AddRealDrumColumn(b, new Vector3( 2.55f, 0.70f, -0.20f), 2.75f, 0.62f, 0.57f, colShd, colFlute, colBase, colSun, withCap: false, seed: seed + 173);

                // Weathered carved architrave lintel spanning the two taller capitals.
                SetSurf(b, RealLook.Sandstone, tint: 0.55f, turn: false, shade: 0.14f);
                AddRealWornBlock(b, -3.45f, 0.85f, 5.30f, 5.88f, -0.90f, 0.50f, 0.09f, seed + 211, colShd, colBase, colSun, true);
                AddRealWornBlock(b, -3.56f, 0.94f, 5.84f, 6.10f, -1.00f, 0.60f, 0.07f, seed + 223, colFlute, colSun, colSun, true);

                // Fallen eroded column drums & broken stone chunk resting on the front flagstones.
                AddRealFallenDrum(b, new Vector3(0.68f, 1.18f, 1.32f), new Vector3(1.98f, 1.12f, 1.72f), 0.52f, colShd, colBase, colSun, seed + 251);
                AddRealFracturedBoulder(b, new Vector3(-1.35f, 0.72f, 1.25f), new Vector3(0.58f, 0.36f, 0.48f),
                    Quaternion.Euler(8f, 34f, 0f), 0, seed + 277, colShd, colBase, colSun, RealLook.Sandstone, 0.55f, 0.16f);
            }
            else if (variant == 1)
            {
                // Twin-bay weathered colonnade with a true voussoir sandstone arch spanning the central bay!
                AddRealDrumColumn(b, new Vector3(-2.45f, 0.70f, 0f), 4.70f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true, seed: seed + 307);
                AddRealDrumColumn(b, new Vector3( 0.00f, 0.70f, 0f), 4.70f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true, seed: seed + 331);
                AddRealDrumColumn(b, new Vector3( 2.45f, 0.70f, 0f), 4.70f, 0.64f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true, seed: seed + 359);

                // Two stone voussoir arches springing from the column capitals!
                AddRealStoneArchSpan(b, new Vector3(-1.225f, 0f, 0f), clearSpan: 1.75f, springY: 4.65f,
                    archDepth: 1.02f, ringThick: 0.48f, voussoirs: 7, seed: seed + 383, colShd, colBase, colSun);
                AddRealStoneArchSpan(b, new Vector3( 1.225f, 0f, 0f), clearSpan: 1.75f, springY: 4.65f,
                    archDepth: 1.02f, ringThick: 0.48f, voussoirs: 7, seed: seed + 409, colShd, colBase, colSun);

                // Partial broken top cornice stones resting over the left arch.
                SetSurf(b, RealLook.Sandstone, tint: 0.55f, turn: false, shade: 0.10f);
                AddRealWornBlock(b, -3.30f, 0.35f, 5.95f, 6.32f, -0.62f, 0.62f, 0.08f, seed + 433, colFlute, colBase, colSun, true);

                // Broken individual ashlar dwarf wall stub behind the left bay.
                AddRealWornBlock(b, -3.20f, -1.90f, 0.74f, 1.55f, -1.72f, -1.04f, 0.08f, seed + 449, colShd, colBase, colSun);
                AddRealWornBlock(b, -1.85f, -0.70f, 0.74f, 1.38f, -1.72f, -1.04f, 0.08f, seed + 461, colShd, colBase, colSun);
            }
            else
            {
                // Hero tall column + broken stepped drum shafts + fallen drums & scattered broken blocks!
                AddRealDrumColumn(b, new Vector3(-2.15f, 0.70f, -0.25f), 5.65f, 0.66f, 0.56f, colShd, colFlute, colBase, colSun, withCap: true, seed: seed + 503);
                AddRealDrumColumn(b, new Vector3( 0.35f, 0.70f, -0.25f), 4.15f, 0.62f, 0.55f, colShd, colFlute, colBase, colSun, withCap: true, seed: seed + 521);
                AddRealDrumColumn(b, new Vector3( 2.55f, 0.70f,  0.15f), 2.25f, 0.62f, 0.58f, colShd, colFlute, colBase, colSun, withCap: false, seed: seed + 547);

                // Broken L-wall stub made of individual wind-worn sandstone courses.
                SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.14f);
                AddRealWornBlock(b, -3.35f, -2.45f, 0.72f, 1.65f, -1.65f, 0.15f, 0.08f, seed + 563, colShd, colBase, colSun);
                AddRealWornBlock(b, -3.35f, -2.45f, 0.72f, 1.45f,  0.20f, 1.45f, 0.08f, seed + 577, colShd, colBase, colSun);
                AddRealWornBlock(b, -3.32f, -2.48f, 1.64f, 2.48f, -1.55f, -0.10f, 0.09f, seed + 587, colFlute, colBase, colSun);

                AddRealFallenDrum(b, new Vector3(0.92f, 1.16f, 1.28f), new Vector3(2.12f, 1.10f, 1.68f), 0.52f, colShd, colBase, colSun, seed + 601);
                AddRealFallenDrum(b, new Vector3(-1.35f, 1.10f, 1.15f), new Vector3(-0.18f, 1.14f, 1.48f), 0.50f, colShd, colBase, colSun, seed + 613);
            }

            SetSurf(b, 0);
            return b.ToMesh("AncientColumns_" + variant + "|R");
        }

        static void AddRealDrumColumn(SceneryMeshBuilder b, Vector3 basePos, float topY, float rBot, float rTop,
                                      Color colShd, Color colFlute, Color colMain, Color colSun, bool withCap, int seed)
        {
            // 1. Worn square plinth + rounded eroded torus base.
            float plinthW = rBot * 1.60f;
            float plinthTop = basePos.y + Mathf.Min(0.66f, (topY - basePos.y) * 0.22f);
            SetSurf(b, RealLook.StoneBlock, tint: 0.54f, turn: false, shade: 0.20f);
            AddRealWornBlock(b, basePos.x - plinthW, basePos.x + plinthW, basePos.y - 0.12f, plinthTop,
                basePos.z - plinthW, basePos.z + plinthW, 0.09f, seed + 3, colShd, colMain, colSun);

            SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.14f);
            AddRealWrappedCylinder(b, new Vector3(basePos.x, plinthTop - 0.03f, basePos.z),
                new Vector3(basePos.x, plinthTop + 0.28f, basePos.z), rBot * 1.24f, rBot * 1.05f, 10,
                colFlute, colSun, true, false, true, 0.04f, seed + 9);

            // 2. Stacked slightly-offset fluted sandstone drums (4 courses) with recessed dark joints & jagged top if broken!
            float shaftStart = plinthTop + 0.25f;
            float capBaseY = withCap ? (topY - 0.92f) : topY;
            int drums = withCap ? 4 : 3;
            const int segs = 12;
            float drumSpan = Mathf.Max(0.32f, (capBaseY - shaftStart) / drums);

            for (int dIdx = 0; dIdx < drums; dIdx++)
            {
                float y0 = shaftStart + dIdx * drumSpan;
                float y1 = y0 + drumSpan - 0.045f;
                float u0 = dIdx / (float)drums;
                float u1 = (dIdx + 1) / (float)drums;
                float rad0 = Mathf.Lerp(rBot, rTop, u0);
                float rad1 = Mathf.Lerp(rBot, rTop, u1);
                // Slight ancient earthquake/wind shift between individual column drums.
                float shiftX = (SceneryNoise.Hash(dIdx, seed, 17) - 0.5f) * 0.055f;
                float shiftZ = (SceneryNoise.Hash(dIdx, seed, 29) - 0.5f) * 0.055f;
                bool brokenTop = (!withCap && dIdx == drums - 1);

                var botRing = new Vector3[segs];
                var topRing = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float fluteMul = (j & 1) == 0 ? 1.045f : 0.91f;
                    float chip = 0.96f + 0.08f * SceneryNoise.Hash(dIdx * 17 + j, seed, 37);
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float topSlopeY = brokenTop
                        ? (ca * 0.24f + sa * 0.14f + (SceneryNoise.Hash(j, seed, 53) - 0.5f) * 0.16f)
                        : 0f;
                    botRing[j] = new Vector3(basePos.x + shiftX + ca * rad0 * fluteMul * chip, y0, basePos.z + shiftZ + sa * rad0 * fluteMul * chip);
                    topRing[j] = new Vector3(basePos.x + shiftX + ca * rad1 * fluteMul * chip, y1 + topSlopeY, basePos.z + shiftZ + sa * rad1 * fluteMul * chip);
                }

                float circ = Mathf.PI * 2f * (0.5f * (rad0 + rad1));
                float v0 = dIdx * drumSpan;
                float v1 = v0 + (y1 - y0);
                SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: dIdx == 0 ? 0.18f : 0.08f);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Color faceBot = (j & 1) == 0 ? colMain : colFlute;
                    Color faceTop = (j & 1) == 0 ? colSun : colMain;
                    float ua = (j / (float)segs) * circ;
                    float ub = ((j + 1) / (float)segs) * circ;
                    b.AddQuadWithUV(botRing[j], topRing[j], topRing[jNext], botRing[jNext],
                        faceBot, faceTop, faceTop, faceBot,
                        new Vector2(ua, v0), new Vector2(ua, v1), new Vector2(ub, v1), new Vector2(ub, v0));
                }

                if (dIdx < drums - 1)
                {
                    // Dark shadowed mortar/joint notch between drums.
                    SetSurf(b, RealLook.Sandstone, tint: 0.50f, turn: false, shade: 0.40f);
                    AddRealWrappedCylinder(b, new Vector3(basePos.x + shiftX, y1 - 0.01f, basePos.z + shiftZ),
                        new Vector3(basePos.x + shiftX, y1 + 0.055f, basePos.z + shiftZ),
                        rad1 * 0.90f, rad1 * 0.90f, 8, colShd, colFlute, false, false, false);
                }
                else
                {
                    Vector3 capCenter = new Vector3(basePos.x + shiftX, y1 + (brokenTop ? 0.02f : 0.04f), basePos.z + shiftZ);
                    SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.10f);
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        b.AddFlatTriangle(capCenter, topRing[jNext], topRing[j], colSun, colMain, colMain);
                    }
                }
            }

            // 3. Wind-worn carved sandstone capital (astragal + bell echinus + chipped square abacus + volutes).
            if (withCap)
            {
                SetSurf(b, RealLook.Sandstone, tint: 0.54f, turn: false, shade: 0.22f);
                AddRealWrappedCylinder(b, new Vector3(basePos.x, capBaseY - 0.03f, basePos.z),
                    new Vector3(basePos.x, capBaseY + 0.16f, basePos.z), rTop * 1.18f, rTop * 1.18f, 10,
                    colFlute, colSun, true, false, true, 0.03f, seed + 71);
                AddRealWrappedCylinder(b, new Vector3(basePos.x, capBaseY + 0.14f, basePos.z),
                    new Vector3(basePos.x, capBaseY + 0.54f, basePos.z), rTop * 1.06f, rTop * 1.68f, 10,
                    colShd, colSun, true, false, true, 0.04f, seed + 79);

                float abW = rTop * 1.94f;
                SetSurf(b, RealLook.Sandstone, tint: 0.55f, turn: false, shade: 0.10f);
                AddRealWornBlock(b, basePos.x - abW, basePos.x + abW, capBaseY + 0.52f, topY + 0.04f,
                    basePos.z - abW, basePos.z + abW, 0.09f, seed + 89, colFlute, colMain, colSun, true);

                for (int sideX = -1; sideX <= 1; sideX += 2)
                {
                    float vx = basePos.x + sideX * (abW * 0.88f);
                    AddRealWrappedCylinder(b,
                        new Vector3(vx, capBaseY + 0.42f, basePos.z - abW * 0.86f),
                        new Vector3(vx, capBaseY + 0.42f, basePos.z + abW * 0.86f),
                        rTop * 0.36f, rTop * 0.36f, 8, colFlute, colSun, true, true, true, 0.04f, seed + 97 + sideX);
                }
            }
        }

        static void AddRealFallenDrum(SceneryMeshBuilder b, Vector3 endA, Vector3 endB, float rad,
                                      Color colShd, Color colMain, Color colSun, int seed)
        {
            SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.18f);
            AddRealWrappedCylinder(b, endA, endB, rad, rad * 0.97f, 10, colShd, colMain, true, true, true, 0.055f, seed);
            Vector3 mid = (endA + endB) * 0.5f;
            Vector3 axis = (endB - endA).normalized;
            SetSurf(b, RealLook.Sandstone, tint: 0.50f, turn: false, shade: 0.34f);
            AddRealWrappedCylinder(b, mid - axis * 0.05f, mid + axis * 0.05f, rad * 1.03f, rad * 1.03f, 10, colShd, colSun, false, false, false);
        }

        static Mesh BuildRealRuinedMudBrickWall(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 66300 + variant * 181;

            // Walls built of individual wind-worn Sandstone blocks with rounded edges, arch doorway,
            // toothy missing courses, fallen blocks & golden DuneSand banked high against them!
            Color stoneMain = variant == 1 ? new Color(0.80f, 0.68f, 0.47f) : new Color(0.84f, 0.72f, 0.51f);
            Color stoneAlt  = new Color(0.75f, 0.62f, 0.42f);
            Color stoneShd  = new Color(0.56f, 0.44f, 0.28f);
            Color stoneSun  = new Color(0.90f, 0.80f, 0.59f);
            Color sandFoot  = new Color(0.82f, 0.70f, 0.47f);
            Color sandSun   = new Color(0.90f, 0.80f, 0.56f);

            // Buried flagstone apron blocks.
            SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.20f);
            for (int k = 0; k < 4; k++)
            {
                float x0 = Mathf.Lerp(-4.05f, 4.05f, k / 4f) + 0.04f;
                float x1 = Mathf.Lerp(-4.05f, 4.05f, (k + 1) / 4f) - 0.04f;
                AddRealWornBlock(b, x0, x1, -0.55f, 0.28f, -1.55f, 1.85f, 0.08f, seed + k * 13, stoneShd, stoneAlt, stoneMain);
            }

            if (variant == 0)
            {
                // Coursed sandstone gateway piers + genuine voussoir arch spanning the breach!
                AddCoursedSandstoneWall(b, -3.75f, -1.25f, 0.24f, 4, 0.62f, -0.62f, 0.62f, seed + 41, stoneShd, stoneMain, stoneAlt, stoneSun);
                AddCoursedSandstoneWall(b,  1.25f,  3.55f, 0.24f, 3, 0.62f, -0.62f, 0.62f, seed + 79, stoneShd, stoneMain, stoneAlt, stoneSun);
                // Top partial stone course on right pier to support arch springline
                SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.08f);
                AddRealWornBlock(b, 1.25f, 2.55f, 2.08f, 2.66f, -0.60f, 0.60f, 0.09f, seed + 97, stoneShd, stoneMain, stoneSun);

                // Weathered voussoir sandstone arch over the central opening!
                AddRealStoneArchSpan(b, new Vector3(0.0f, 0f, 0f), clearSpan: 2.48f, springY: 2.38f,
                    archDepth: 1.18f, ringThick: 0.52f, voussoirs: 9, seed: seed + 127, stoneShd, stoneMain, stoneSun);
            }
            else if (variant == 1)
            {
                // L-shaped broken sandstone block wall with stepped missing courses & wind-rounded top blocks.
                AddCoursedSandstoneWall(b, -3.85f, -0.45f, 0.24f, 4, 0.64f, -0.62f, 0.62f, seed + 151, stoneShd, stoneMain, stoneAlt, stoneSun);
                AddCoursedSandstoneWall(b, -0.40f,  2.15f, 0.24f, 3, 0.62f, -0.58f, 0.58f, seed + 191, stoneShd, stoneMain, stoneAlt, stoneSun);
                AddCoursedSandstoneWall(b,  2.20f,  3.55f, 0.24f, 2, 0.58f, -0.56f, 0.56f, seed + 223, stoneShd, stoneMain, stoneAlt, stoneSun);
                // Perpendicular return wall stub of stacked single blocks
                for (int c = 0; c < 3; c++)
                {
                    float y0 = 0.24f + c * 0.66f;
                    float zEnd = 3.25f - c * 0.58f;
                    SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: c == 0 ? 0.22f : 0.08f);
                    AddRealWornBlock(b, -3.82f, -2.62f, y0, y0 + 0.63f, 0.66f, zEnd, 0.09f, seed + 251 + c * 19,
                        stoneShd, (c & 1) == 0 ? stoneMain : stoneAlt, stoneSun);
                }
            }
            else
            {
                // Coursed ashlar wall with engaged pilasters, missing upper blocks & fallen column drum.
                AddCoursedSandstoneWall(b, -3.65f, 3.45f, 0.24f, 2, 0.66f, -0.60f, 0.60f, seed + 307, stoneShd, stoneMain, stoneAlt, stoneSun);
                AddCoursedSandstoneWall(b, -2.45f, 1.55f, 1.56f, 2, 0.52f, -0.56f, 0.56f, seed + 347, stoneShd, stoneMain, stoneAlt, stoneSun);
                SetSurf(b, RealLook.Sandstone, tint: 0.55f, turn: false, shade: 0.14f);
                AddRealWornBlock(b, -3.68f, -2.56f, 0.24f, 2.86f, -0.74f, 0.74f, 0.10f, seed + 373, stoneShd, stoneMain, stoneSun);
                AddRealWornBlock(b,  1.62f,  2.74f, 0.24f, 2.48f, -0.74f, 0.74f, 0.10f, seed + 389, stoneShd, stoneAlt, stoneSun);
                AddRealFallenDrum(b, new Vector3(-0.95f, 0.74f, 1.48f), new Vector3(0.45f, 0.74f, 1.66f), 0.46f, stoneShd, stoneMain, stoneSun, seed + 401);
            }

            // Fallen individual sandstone blocks & golden sand banked heavily against both flanks!
            SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.18f);
            AddRealWornBlock(b, 1.45f, 2.42f, 0.12f, 0.72f, 1.25f, 1.98f, 0.10f, seed + 431, stoneShd, stoneMain, stoneSun);
            AddRealWornBlock(b, -2.10f, -1.25f, 0.08f, 0.64f, -1.78f, -1.05f, 0.09f, seed + 443, stoneShd, stoneAlt, stoneSun);

            AddRealSandDrift(b, new Vector3(1.15f, 0.12f, 1.15f), 8f, 5.4f, 2.5f, 0.85f, seed + 467, sandFoot, sandSun, stoneShd);
            AddRealSandDrift(b, new Vector3(-1.35f, 0.08f, -1.10f), -12f, 4.4f, 2.1f, 0.68f, seed + 491, sandFoot, sandSun, stoneShd);

            SetSurf(b, 0);
            return b.ToMesh("RuinedWall_" + variant + "|R");
        }

        static void AddCoursedSandstoneWall(SceneryMeshBuilder b, float xStart, float xEnd, float baseY,
                                            int courses, float courseH, float minZ, float maxZ, int seed,
                                            Color shdCol, Color mainCol, Color altCol, Color sunCol)
        {
            float span = xEnd - xStart;
            int blocksPerRow = Mathf.Max(2, Mathf.RoundToInt(span / 1.15f));
            for (int c = 0; c < courses; c++)
            {
                float y0 = baseY + c * courseH;
                float y1 = y0 + courseH - 0.025f;
                float stagger = (c & 1) == 1 ? 0.35f : 0f;
                SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: c == 0 ? 0.22f : 0.08f);
                for (int k = 0; k < blocksPerRow; k++)
                {
                    // Drop occasional upper-course blocks to create authentic stepped ruin silhouettes.
                    if (c == courses - 1 && SceneryNoise.Hash(k * 7 + c, seed, 19) < 0.24f) continue;

                    float u0 = Mathf.Clamp01((k - stagger * 0.45f) / blocksPerRow);
                    float u1 = Mathf.Clamp01((k + 1f - stagger * 0.45f) / blocksPerRow);
                    float bx0 = Mathf.Lerp(xStart, xEnd, u0) + 0.025f;
                    float bx1 = Mathf.Lerp(xStart, xEnd, u1) - 0.025f;
                    if (bx1 - bx0 < 0.25f) continue;

                    float zWob = (SceneryNoise.Hash(k, c, seed + 31) - 0.5f) * 0.05f;
                    Color face = ((k + c) & 1) == 0 ? mainCol : altCol;
                    AddRealWornBlock(b, bx0, bx1, y0, y1, minZ + zWob, maxZ + zWob, 0.085f,
                        seed + c * 43 + k * 17, shdCol, face, sunCol);
                }
            }
        }

        static Mesh BuildRealDunesRuinArch(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 66700 + variant * 211;
            Color colShd  = new Color(0.54f, 0.42f, 0.27f);
            Color colBase = new Color(0.80f, 0.68f, 0.47f);
            Color colAlt  = new Color(0.74f, 0.61f, 0.41f);
            Color colSun  = new Color(0.89f, 0.79f, 0.58f);
            Color sandFoot = new Color(0.82f, 0.70f, 0.47f);
            Color sandSun  = new Color(0.90f, 0.80f, 0.56f);

            // Standalone half-buried ancient sandstone ruin arch with coursed piers, voussoirs & sand drift!
            float pierX = variant == 0 ? 2.15f : 1.85f;
            float springY = variant == 0 ? 2.75f : 2.35f;
            AddCoursedSandstoneWall(b, -pierX - 0.85f, -pierX + 0.55f, -0.35f, 5, (springY + 0.35f) / 5f, -0.78f, 0.78f, seed + 11, colShd, colBase, colAlt, colSun);
            AddCoursedSandstoneWall(b,  pierX - 0.55f,  pierX + 0.85f, -0.35f, 5, (springY + 0.35f) / 5f, -0.78f, 0.78f, seed + 47, colShd, colBase, colAlt, colSun);

            AddRealStoneArchSpan(b, Vector3.zero, clearSpan: (pierX - 0.55f) * 2f, springY: springY,
                archDepth: 1.38f, ringThick: 0.62f, voussoirs: 9, seed: seed + 83, colShd, colBase, colSun);

            // Surviving jagged spandrel stones above the arch shoulders.
            SetSurf(b, RealLook.Sandstone, tint: 0.56f, turn: false, shade: 0.10f);
            AddRealWornBlock(b, -pierX - 0.75f, -pierX + 0.35f, springY + 0.15f, springY + 1.45f, -0.68f, 0.68f, 0.10f, seed + 113, colShd, colBase, colSun);
            AddRealWornBlock(b,  pierX - 0.35f,  pierX + 0.75f, springY + 0.15f, springY + 1.15f, -0.68f, 0.68f, 0.10f, seed + 131, colShd, colAlt, colSun);

            // Fallen blocks & banked sand around both piers.
            AddRealWornBlock(b, -pierX - 1.55f, -pierX - 0.75f, -0.10f, 0.52f, 0.55f, 1.32f, 0.09f, seed + 157, colShd, colBase, colSun);
            AddRealSandDrift(b, new Vector3(pierX + 0.3f, -0.08f, 0.85f), 22f, 4.8f, 2.4f, 0.82f, seed + 179, sandFoot, sandSun, colShd);

            SetSurf(b, 0);
            return b.ToMesh("DunesRuinArch_" + variant + "|R");
        }

        /// <summary>
        /// Sun-baked mud-brick desert dwelling for Sun Dunes village: battered WornPlaster / Plaster
        /// adobe walls with exposed PaleBrick base courses, palm trunk roof beams sticking out of walls,
        /// framed Planks doorway with iron hinges, recessed shuttered windows & sagging Linen awning.
        /// </summary>
        static Mesh BuildRealMudBrickHouse(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 66900 + variant * 241;

            // Warm sun-baked desert adobe mud-brick palette (uses WornPlaster, Plaster, PaleBrick, Planks, PalmBark, Linen, RustMetal).
            Color mudMain  = variant == 0 ? new Color(0.76f, 0.62f, 0.44f) : (variant == 1 ? new Color(0.72f, 0.58f, 0.41f) : new Color(0.80f, 0.68f, 0.50f));
            Color mudBase  = new Color(0.56f, 0.44f, 0.30f);
            Color mudTop   = new Color(0.84f, 0.73f, 0.55f);
            Color plasterP = new Color(0.84f, 0.77f, 0.64f);
            Color woodDark = new Color(0.27f, 0.19f, 0.12f);
            Color woodMid  = new Color(0.49f, 0.36f, 0.22f);
            Color woodSun  = new Color(0.62f, 0.48f, 0.31f);
            Color ironRust = new Color(0.32f, 0.20f, 0.14f);
            Color recess   = new Color(0.11f, 0.08f, 0.06f);
            Color awningC  = variant == 0 ? new Color(0.79f, 0.73f, 0.59f) : (variant == 1 ? new Color(0.56f, 0.24f, 0.19f) : new Color(0.24f, 0.36f, 0.42f));
            Color awningDk = Palette.Darker(awningC, 0.26f);

            float w = variant == 0 ? 6.2f : (variant == 1 ? 5.2f : 6.8f);
            float d = variant == 0 ? 5.0f : (variant == 1 ? 4.4f : 4.8f);
            float h = variant == 0 ? 3.55f : (variant == 1 ? 3.10f : 4.15f);
            float hw = w * 0.5f;
            float hd = d * 0.5f;

            // 1. Slightly battered (inward-tapered) thick mud-brick main volume + exposed PaleBrick footing.
            SetSurf(b, RealLook.PaleBrick, tint: 0.52f, turn: false, shade: 0.26f);
            AddRealWornBlock(b, -hw - 0.12f, hw + 0.12f, -0.55f, 0.85f, -hd - 0.12f, hd + 0.12f, 0.08f, seed + 5,
                mudBase, Color.Lerp(mudBase, mudMain, 0.6f), mudMain);

            // Battered upper adobe walls (WornPlaster with soft rounded bevelled parapet rim).
            SetSurf(b, RealLook.WornPlaster, tint: 0.46f, turn: false, shade: 0.08f);
            float topHW = hw - 0.18f;
            float topHD = hd - 0.16f;
            Vector3 wB00 = new Vector3(-hw, 0.80f, -hd), wB10 = new Vector3(hw, 0.80f, -hd),
                    wB11 = new Vector3(hw, 0.80f, hd),   wB01 = new Vector3(-hw, 0.80f, hd);
            Vector3 wT00 = new Vector3(-topHW, h, -topHD), wT10 = new Vector3(topHW, h, -topHD),
                    wT11 = new Vector3(topHW, h, topHD),   wT01 = new Vector3(-topHW, h, topHD);
            b.AddFlatQuad(wB10, wT10, wT11, wB11, mudBase, mudMain, mudMain, mudBase);
            b.AddFlatQuad(wB01, wT01, wT00, wB00, mudBase, mudMain, mudMain, mudBase);
            b.AddFlatQuad(wB11, wT11, wT01, wB01, mudBase, mudMain, mudMain, mudBase);
            b.AddFlatQuad(wB00, wT00, wT10, wB10, mudBase, mudMain, mudMain, mudBase);

            // Recessed mud-roof deck + thick uneven low adobe parapet walls around all 4 roof edges.
            SetSurf(b, RealLook.SandyGround, tint: 0.55f, turn: false, shade: 0.18f);
            b.AddFlatQuad(wT00, wT01, wT11, wT10, mudTop, mudTop, mudTop, mudTop);

            SetSurf(b, RealLook.Plaster, tint: 0.40f, turn: false, shade: 0.06f);
            float pH = 0.52f;
            float pT = 0.34f;
            AddRealWornBlock(b, -topHW, topHW, h - 0.04f, h + pH, topHD - pT, topHD + 0.02f, 0.08f, seed + 17, mudMain, plasterP, mudTop);
            AddRealWornBlock(b, -topHW, topHW, h - 0.04f, h + pH - 0.06f, -topHD - 0.02f, -topHD + pT, 0.08f, seed + 23, mudMain, plasterP, mudTop);
            AddRealWornBlock(b, -topHW - 0.02f, -topHW + pT, h - 0.04f, h + pH - 0.04f, -topHD + pT, topHD - pT, 0.08f, seed + 29, mudMain, plasterP, mudTop);
            AddRealWornBlock(b,  topHW - pT, topHW + 0.02f, h - 0.04f, h + pH - 0.02f, -topHD + pT, topHD - pT, 0.08f, seed + 37, mudMain, plasterP, mudTop);

            // Second-stepped adobe room block on variant 2 for organic village skyline variety!
            if (variant == 2)
            {
                SetSurf(b, RealLook.WornPlaster, tint: 0.46f, turn: false, shade: 0.08f);
                AddRealWornBlock(b, -topHW + 0.25f, 0.35f, h - 0.05f, h + 1.95f, -topHD + 0.25f, 0.55f, 0.10f, seed + 47,
                    mudBase, plasterP, mudTop);
            }

            // 2. Signature palm-trunk roof beams sticking out of front & back adobe walls!
            SetSurf(b, RealLook.PalmBark, tint: 0.55f, turn: false, shade: 0.20f);
            int beamCount = Mathf.Max(4, Mathf.RoundToInt(w / 1.15f));
            float beamY = h - 0.28f;
            for (int k = 0; k < beamCount; k++)
            {
                float bx = Mathf.Lerp(-topHW + 0.55f, topHW - 0.55f, k / (float)(beamCount - 1));
                float stickF = 0.42f + 0.26f * SceneryNoise.Hash(k, seed, 53);
                float stickB = 0.36f + 0.24f * SceneryNoise.Hash(k, seed, 61);
                AddRealWrappedCylinder(b, new Vector3(bx, beamY, topHD - 0.22f), new Vector3(bx, beamY - 0.03f, topHD + stickF),
                    0.095f, 0.082f, 5, woodDark, woodMid, true, false, false, 0.08f, seed + 71 + k);
                AddRealWrappedCylinder(b, new Vector3(bx, beamY, -topHD + 0.22f), new Vector3(bx, beamY - 0.03f, -topHD - stickB),
                    0.095f, 0.082f, 5, woodDark, woodMid, true, false, false, 0.08f, seed + 91 + k);
            }

            // 3. Recessed timber-framed Plank doorway (+Z) with individual boards, iron strap hinges & lintel!
            float doorCX = variant == 1 ? 0.35f : -0.65f;
            float doorHW = 0.62f;
            float doorH = 2.08f;
            float doorZ = hd - 0.04f;
            // Heavy palm-wood lintel & frame jambs
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.22f);
            AddRealWornBlock(b, doorCX - doorHW - 0.28f, doorCX + doorHW + 0.28f, doorH, doorH + 0.24f, doorZ - 0.14f, doorZ + 0.18f, 0.03f, seed + 109, woodDark, woodMid, woodSun);
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: true, shade: 0.26f);
            GreenWorldMeshes.AddAxisBox(b, doorCX - doorHW - 0.14f, doorCX - doorHW, 0.02f, doorH, doorZ - 0.10f, doorZ + 0.12f, woodDark, woodMid, woodSun);
            GreenWorldMeshes.AddAxisBox(b, doorCX + doorHW, doorCX + doorHW + 0.14f, 0.02f, doorH, doorZ - 0.10f, doorZ + 0.12f, woodDark, woodMid, woodSun);
            // Stone threshold step
            SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.20f);
            AddRealWornBlock(b, doorCX - doorHW - 0.18f, doorCX + doorHW + 0.18f, -0.05f, 0.18f, doorZ - 0.05f, doorZ + 0.38f, 0.04f, seed + 115, mudBase, mudMain, mudTop);
            // Individual vertical wooden planks forming the recessed door + rusted iron strap hinges!
            const int doorBoards = 5;
            float boardW = (doorHW * 2f) / doorBoards;
            for (int db = 0; db < doorBoards; db++)
            {
                float x0 = doorCX - doorHW + db * boardW + 0.012f;
                float x1 = doorCX - doorHW + (db + 1) * boardW - 0.012f;
                Color bc = (db & 1) == 0 ? woodMid : Color.Lerp(woodDark, woodMid, 0.55f);
                SetSurf(b, RealLook.Planks, tint: 0.38f, turn: true, shade: 0.32f);
                GreenWorldMeshes.AddAxisBox(b, x0, x1, 0.16f, doorH - 0.02f, doorZ - 0.06f, doorZ + 0.02f, woodDark, bc, woodSun);
            }
            SetSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.24f);
            GreenWorldMeshes.AddAxisBox(b, doorCX - doorHW + 0.04f, doorCX + doorHW - 0.24f, 0.58f, 0.67f, doorZ + 0.01f, doorZ + 0.05f, ironRust, ironRust, ironRust);
            GreenWorldMeshes.AddAxisBox(b, doorCX - doorHW + 0.04f, doorCX + doorHW - 0.24f, 1.56f, 1.65f, doorZ + 0.01f, doorZ + 0.05f, ironRust, ironRust, ironRust);

            // 4. Recessed shuttered windows with timber frames & dark interior recess.
            float winCX = variant == 1 ? -1.35f : 1.45f;
            float winY0 = 1.48f, winY1 = 2.38f;
            float winHW = 0.44f;
            float winZ = Mathf.Lerp(hd, topHD, (winY0 - 0.8f) / Mathf.Max(0.5f, h - 0.8f));
            SetSurf(b, RealLook.Planks, tint: 0.38f, turn: false, shade: 0.18f);
            GreenWorldMeshes.AddAxisBox(b, winCX - winHW - 0.12f, winCX + winHW + 0.12f, winY0 - 0.10f, winY0, winZ - 0.06f, winZ + 0.16f, woodDark, woodMid, woodSun);
            GreenWorldMeshes.AddAxisBox(b, winCX - winHW - 0.12f, winCX + winHW + 0.12f, winY1, winY1 + 0.12f, winZ - 0.06f, winZ + 0.14f, woodDark, woodMid, woodSun);
            SetSurf(b, 0, 0f, false, 0.62f);
            b.AddFlatQuad(
                new Vector3(winCX + winHW, winY0, winZ + 0.02f), new Vector3(winCX + winHW, winY1, winZ + 0.02f),
                new Vector3(winCX - winHW, winY1, winZ + 0.02f), new Vector3(winCX - winHW, winY0, winZ + 0.02f),
                recess, recess, recess, recess);
            // Open wooden shutter leaf beside window
            SetSurf(b, RealLook.Planks, tint: 0.38f, turn: true, shade: 0.18f);
            GreenWorldMeshes.AddAxisBox(b, winCX + winHW + 0.04f, winCX + winHW + 0.44f, winY0 + 0.02f, winY1 - 0.02f, winZ + 0.02f, winZ + 0.09f, woodDark, woodMid, woodSun);

            // 5. Sagging heavy Linen sun-awning projecting out from front facade on palm-wood poles + rope!
            float awX0 = doorCX - 1.35f;
            float awX1 = doorCX + 1.55f;
            float awWallY = 2.68f;
            float awTipY = 2.02f;
            float awOutZ = hd + 2.15f;
            SetSurf(b, RealLook.PalmBark, tint: 0.50f, turn: false, shade: 0.16f);
            AddRealWrappedCylinder(b, new Vector3(awX0 + 0.10f, -0.25f, awOutZ), new Vector3(awX0 + 0.08f, awTipY + 0.12f, awOutZ), 0.068f, 0.056f, 5, woodDark, woodMid, true, false, true, 0.08f, seed + 161);
            AddRealWrappedCylinder(b, new Vector3(awX1 - 0.10f, -0.25f, awOutZ), new Vector3(awX1 - 0.08f, awTipY + 0.12f, awOutZ), 0.068f, 0.056f, 5, woodDark, woodMid, true, false, true, 0.08f, seed + 167);
            AddRealWrappedCylinder(b, new Vector3(awX0 - 0.06f, awTipY + 0.04f, awOutZ), new Vector3(awX1 + 0.06f, awTipY + 0.04f, awOutZ), 0.048f, 0.048f, 5, woodDark, woodMid, true, true, true, 0.06f, seed + 173);

            // Subdivided catenary linen awning cloth (top + shadowed underside)
            const int awCols = 4;
            const int awRows = 3;
            for (int r = 0; r < awRows; r++)
            {
                float t0 = r / (float)awRows;
                float t1 = (r + 1) / (float)awRows;
                float s0 = Mathf.Sin(t0 * Mathf.PI) * 0.24f;
                float s1 = Mathf.Sin(t1 * Mathf.PI) * 0.24f;
                float y0 = Mathf.Lerp(awWallY, awTipY, t0) - s0;
                float y1 = Mathf.Lerp(awWallY, awTipY, t1) - s1;
                float z0 = Mathf.Lerp(hd - 0.08f, awOutZ + 0.12f, t0);
                float z1 = Mathf.Lerp(hd - 0.08f, awOutZ + 0.12f, t1);
                for (int c = 0; c < awCols; c++)
                {
                    float u0 = c / (float)awCols;
                    float u1 = (c + 1) / (float)awCols;
                    float x0 = Mathf.Lerp(awX0, awX1, u0);
                    float x1 = Mathf.Lerp(awX0, awX1, u1);
                    float xSag0 = Mathf.Sin(u0 * Mathf.PI) * 0.08f;
                    float xSag1 = Mathf.Sin(u1 * Mathf.PI) * 0.08f;
                    Vector3 p00 = new Vector3(x0, y0 - xSag0, z0);
                    Vector3 p01 = new Vector3(x0, y1 - xSag0, z1);
                    Vector3 p11 = new Vector3(x1, y1 - xSag1, z1);
                    Vector3 p10 = new Vector3(x1, y0 - xSag1, z0);

                    SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: 0.06f);
                    b.AddFlatQuad(p00, p01, p11, p10, awningC, awningC, awningC, awningC);
                    SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.44f);
                    b.AddFlatQuad(p10, p11, p01, p00, awningDk, awningDk, awningDk, awningDk);
                }
            }

            // Wind-banked sand drift along one outer side wall.
            AddRealSandDrift(b, new Vector3(-hw - 0.55f, -0.06f, 0.2f), 86f, d * 0.95f, 1.9f, 0.62f, seed + 211,
                new Color(0.82f, 0.70f, 0.47f), new Color(0.90f, 0.80f, 0.56f), mudBase);

            SetSurf(b, 0);
            return b.ToMesh("MudBrickHouse_" + variant + "|R");
        }

        // =====================================================================================
        //  6. REAL BEACH MESHES (stilt huts w/ layered thatch, linen parasols, plank piers,
        //     peeling rowboats, fishing nets, driftwood, surfboards, black coastal rock, lighthouse)
        // =====================================================================================

        static Mesh BuildRealBeachStiltHut(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 67400 + variant * 197;

            Color postWet   = new Color(0.14f, 0.14f, 0.12f);
            Color postDark  = new Color(0.27f, 0.21f, 0.15f);
            Color postMid   = new Color(0.49f, 0.39f, 0.27f);
            Color plankA    = new Color(0.64f, 0.54f, 0.39f);
            Color plankB    = new Color(0.56f, 0.46f, 0.33f);
            Color wallCol   = variant == 0 ? new Color(0.84f, 0.79f, 0.69f) : new Color(0.58f, 0.71f, 0.70f);
            Color wallShd   = Palette.Darker(wallCol, 0.28f);
            Color trimCol   = variant == 0 ? new Color(0.24f, 0.48f, 0.54f) : new Color(0.64f, 0.33f, 0.26f);
            Color trimDk    = Palette.Darker(trimCol, 0.30f);
            Color thatchDk  = new Color(0.44f, 0.34f, 0.19f);
            Color thatchMid = new Color(0.62f, 0.50f, 0.29f);
            Color thatchSun = new Color(0.76f, 0.64f, 0.38f);
            Color ironRust  = new Color(0.32f, 0.20f, 0.14f);
            Color ropeCol   = new Color(0.68f, 0.59f, 0.42f);
            Color recess    = new Color(0.10f, 0.09f, 0.08f);

            const float deckY = 2.05f;
            const float hw = 2.55f;
            const float hd = 2.65f;
            const float porchZ = 1.45f;

            // 1. Six rough palm-timber pilings with dark wet tide-line foot & diagonal plank cross-bracing!
            float[] stiltXs = { -hw + 0.22f, hw - 0.22f };
            float[] stiltZs = { -hd + 0.25f, 0.25f, hd + porchZ - 0.22f };
            for (int ix = 0; ix < stiltXs.Length; ix++)
            {
                for (int iz = 0; iz < stiltZs.Length; iz++)
                {
                    float px = stiltXs[ix];
                    float pz = stiltZs[iz];
                    // Dark wet algae-stained lower piling
                    SetSurf(b, RealLook.PalmBark, tint: 0.55f, turn: false, shade: 0.44f);
                    AddRealWrappedCylinder(b, new Vector3(px, -2.40f, pz), new Vector3(px, 0.25f, pz),
                        0.17f, 0.15f, 6, postWet, postDark, false, false, true, 0.08f, seed + ix * 17 + iz * 31);
                    // Sun-bleached upper piling
                    SetSurf(b, RealLook.PalmBark, tint: 0.55f, turn: false, shade: 0.16f);
                    AddRealWrappedCylinder(b, new Vector3(px, 0.22f, pz), new Vector3(px, deckY, pz),
                        0.15f, 0.135f, 6, postDark, postMid, false, false, true, 0.08f, seed + ix * 23 + iz * 41);
                    // Rusted iron bolt collar where beam meets stilt top
                    SetSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.24f);
                    AddRealWrappedCylinder(b, new Vector3(px, deckY - 0.28f, pz), new Vector3(px, deckY - 0.14f, pz),
                        0.155f, 0.155f, 6, ironRust, ironRust, false, false, false);
                }
            }
            // Diagonal timber X-braces between front and mid stilts + heavy deck joist stringers.
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.30f);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw + 0.22f, 0.35f, -hd + 0.25f), new Vector3(-hw + 0.22f, deckY - 0.22f, 0.25f), 0.06f, 0.07f, postDark, postMid, Vector3.right);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3( hw - 0.22f, 0.35f,  0.25f), new Vector3( hw - 0.22f, deckY - 0.22f, hd + porchZ - 0.22f), 0.06f, 0.07f, postDark, postMid, Vector3.right);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.10f, -hw + 0.34f, deckY - 0.28f, deckY - 0.06f, -hd - 0.10f, hd + porchZ, postDark, postMid, postMid, true);
            GreenWorldMeshes.AddAxisBox(b,  hw - 0.34f,  hw - 0.10f, deckY - 0.28f, deckY - 0.06f, -hd - 0.10f, hd + porchZ, postDark, postMid, postMid, true);

            // 2. Individual spaced weathered deck planks (varied overhangs & slight tone shifts).
            const int deckPlanks = 14;
            float zDeck0 = -hd - 0.14f;
            float zDeck1 = hd + porchZ + 0.02f;
            float pStep = (zDeck1 - zDeck0) / deckPlanks;
            for (int p = 0; p < deckPlanks; p++)
            {
                float zp0 = zDeck0 + p * pStep + 0.015f;
                float zp1 = zDeck0 + (p + 1) * pStep - 0.018f;
                float overL = (SceneryNoise.Hash(p, seed, 7) - 0.5f) * 0.10f;
                float overR = (SceneryNoise.Hash(p, seed, 13) - 0.5f) * 0.10f;
                Color pc = (p & 1) == 0 ? plankA : plankB;
                SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.10f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.15f + overL, hw + 0.15f + overR, deckY - 0.08f, deckY, zp0, zp1, postDark, pc, Palette.Lighter(pc, 0.06f), true);
            }

            // 3. Porch posts, handrail with vertical spindles & open plank stair steps with side stringers!
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw - 0.10f);
                SetSurf(b, RealLook.PalmBark, tint: 0.50f, turn: false, shade: 0.14f);
                AddRealWrappedCylinder(b, new Vector3(px, deckY, hd + porchZ - 0.15f),
                    new Vector3(px, deckY + 2.55f, hd + porchZ - 0.15f), 0.105f, 0.090f, 6, postDark, postMid, false, false, true, 0.06f, seed + sx * 19);
                SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.10f);
                GreenWorldMeshes.AddAxisBox(b, px - 0.055f, px + 0.055f, deckY + 0.86f, deckY + 0.96f, hd - 0.05f, hd + porchZ - 0.10f, postDark, plankB, plankA);
                // Vertical porch balusters
                for (int bl = 0; bl < 3; bl++)
                {
                    float bz = Mathf.Lerp(hd + 0.20f, hd + porchZ - 0.36f, bl / 2f);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.03f, px + 0.03f, deckY, deckY + 0.88f, bz - 0.03f, bz + 0.03f, postDark, postMid, plankB);
                }
            }
            // Stair stringers + 4 individual plank treads
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.18f);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.74f, deckY - 0.08f, hd + porchZ - 0.05f), new Vector3(-0.74f, -0.05f, hd + porchZ + 1.65f), 0.05f, 0.12f, postDark, postMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 0.74f, deckY - 0.08f, hd + porchZ - 0.05f), new Vector3( 0.74f, -0.05f, hd + porchZ + 1.65f), 0.05f, 0.12f, postDark, postMid, Vector3.up);
            for (int st = 0; st < 4; st++)
            {
                float sy = deckY - (st + 1) * 0.46f;
                float sz = hd + porchZ + 0.12f + st * 0.42f;
                GreenWorldMeshes.AddAxisBox(b, -0.82f, 0.82f, sy - 0.05f, sy + 0.04f, sz - 0.15f, sz + 0.15f, postDark, plankB, plankA, true);
            }

            // 4. Timber cabin walls (weathered clapboard Planks + corner trim battens + framed recessed door & shuttered windows).
            float wallTop = deckY + 2.65f;
            float peakY = wallTop + 2.35f;
            SetSurf(b, variant == 0 ? RealLook.WornPlaster : RealLook.Planks, tint: 0.34f, turn: false, shade: 0.12f);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.25f, hw - 0.25f, deckY, wallTop, -hd + 0.20f, hd - 0.10f, wallShd, wallCol, wallCol);
            // Corner vertical timber trim battens
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: true, shade: 0.14f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    GreenWorldMeshes.AddAxisBox(b,
                        sx * (hw - 0.25f) - 0.08f, sx * (hw - 0.25f) + 0.08f, deckY, wallTop,
                        (sz > 0 ? hd - 0.10f : -hd + 0.20f) - 0.08f, (sz > 0 ? hd - 0.10f : -hd + 0.20f) + 0.08f,
                        postDark, plankB, plankA);

            // Framed recessed front doorway + individual wooden plank door ajar + dark interior!
            SetSurf(b, RealLook.Planks, tint: 0.36f, turn: true, shade: 0.14f);
            GreenWorldMeshes.AddAxisBox(b, -0.68f, -0.52f, deckY, deckY + 2.18f, hd - 0.14f, hd + 0.06f, trimDk, trimCol, trimCol);
            GreenWorldMeshes.AddAxisBox(b,  0.52f,  0.68f, deckY, deckY + 2.18f, hd - 0.14f, hd + 0.06f, trimDk, trimCol, trimCol);
            SetSurf(b, RealLook.Planks, tint: 0.36f, turn: false, shade: 0.12f);
            GreenWorldMeshes.AddAxisBox(b, -0.72f, 0.72f, deckY + 2.12f, deckY + 2.28f, hd - 0.14f, hd + 0.08f, trimDk, trimCol, trimCol);
            SetSurf(b, 0, 0f, false, 0.62f);
            b.AddFlatQuad(
                new Vector3( 0.52f, deckY + 0.02f, hd - 0.06f), new Vector3( 0.52f, deckY + 2.12f, hd - 0.06f),
                new Vector3(-0.52f, deckY + 2.12f, hd - 0.06f), new Vector3(-0.52f, deckY + 0.02f, hd - 0.06f),
                recess, recess, recess, recess);

            // Framed side windows with recessed dark panes & propped-open slatted shutters!
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * (hw - 0.24f);
                float xIn = side > 0 ? sx - 0.04f : sx - 0.10f;
                float xOut = side > 0 ? sx + 0.10f : sx + 0.04f;
                SetSurf(b, RealLook.Planks, tint: 0.36f, turn: false, shade: 0.14f);
                GreenWorldMeshes.AddAxisBox(b, xIn, xOut, deckY + 0.88f, deckY + 1.00f, -0.72f, 0.72f, trimDk, trimCol, trimCol);
                GreenWorldMeshes.AddAxisBox(b, xIn, xOut, deckY + 1.92f, deckY + 2.04f, -0.72f, 0.72f, trimDk, trimCol, trimCol);
                SetSurf(b, 0, 0f, false, 0.60f);
                float xPane = sx + side * 0.02f;
                if (side > 0)
                    b.AddFlatQuad(new Vector3(xPane, deckY + 1.00f, -0.58f), new Vector3(xPane, deckY + 1.92f, -0.58f),
                        new Vector3(xPane, deckY + 1.92f, 0.58f), new Vector3(xPane, deckY + 1.00f, 0.58f), recess, recess, recess, recess);
                else
                    b.AddFlatQuad(new Vector3(xPane, deckY + 1.00f, 0.58f), new Vector3(xPane, deckY + 1.92f, 0.58f),
                        new Vector3(xPane, deckY + 1.92f, -0.58f), new Vector3(xPane, deckY + 1.00f, -0.58f), recess, recess, recess, recess);
                // Propped-open wooden shutter awning angled outward above window!
                SetSurf(b, RealLook.Planks, tint: 0.38f, turn: false, shade: 0.16f);
                Vector3 shHinge0 = new Vector3(sx + side * 0.06f, deckY + 1.96f, -0.60f);
                Vector3 shHinge1 = new Vector3(sx + side * 0.06f, deckY + 1.96f,  0.60f);
                Vector3 shTip0   = new Vector3(sx + side * 0.68f, deckY + 1.48f, -0.60f);
                Vector3 shTip1   = new Vector3(sx + side * 0.68f, deckY + 1.48f,  0.60f);
                if (side > 0)
                    b.AddFlatQuad(shHinge0, shHinge1, shTip1, shTip0, trimCol, trimCol, trimDk, trimDk);
                else
                    b.AddFlatQuad(shHinge1, shHinge0, shTip0, shTip1, trimCol, trimCol, trimDk, trimDk);
            }

            // 5. Overhanging THATCH ROOF OF LAYERED BUNDLES (4 stepped overlapping thatch tiers + ridge roll + rope ties!).
            float eaveX = hw + 0.78f;
            float eaveY = wallTop - 0.44f;
            float zBack = -hd - 0.58f;
            float zFront = hd + porchZ + 0.52f;

            // Front & back gable timber triangles + exposed rafter tails under eaves.
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.22f);
            b.AddFlatTriangle(new Vector3( hw - 0.25f, wallTop,  hd - 0.10f), new Vector3(0f, peakY,  hd - 0.10f), new Vector3(-hw + 0.25f, wallTop,  hd - 0.10f), wallShd, wallCol, wallShd);
            b.AddFlatTriangle(new Vector3(-hw + 0.25f, wallTop, -hd + 0.20f), new Vector3(0f, peakY, -hd + 0.20f), new Vector3( hw - 0.25f, wallTop, -hd + 0.20f), wallShd, wallCol, wallShd);

            // 4 stepped overlapping layered thatch tiers per roof slope!
            const int tiers = 4;
            for (int t = 0; t < tiers; t++)
            {
                float u0 = t / (float)tiers;
                float u1 = (t + 1) / (float)tiers;
                // Each upper bundle overlaps slightly down over the tier beneath it with a chunky stepped eave lip!
                float xOut = Mathf.Lerp(eaveX, 0.08f, u0) + (t == 0 ? 0.08f : 0.14f);
                float xIn  = Mathf.Lerp(eaveX, 0.00f, u1);
                float yOut = Mathf.Lerp(eaveY, peakY + 0.20f, u0) - (t == 0 ? 0.05f : 0.09f) + t * 0.045f;
                float yIn  = Mathf.Lerp(eaveY, peakY + 0.24f, u1) + t * 0.045f;
                float thick = 0.20f + (tiers - 1 - t) * 0.025f;

                Color cTop = Color.Lerp(thatchMid, thatchSun, u1);
                Color cBot = Color.Lerp(thatchDk, thatchMid, u0 * 0.6f);

                // Left slope tier (-X, +Y) + thick shaggy bundle drop lip + dark underside
                Vector3 l0 = new Vector3(-xOut, yOut, zBack);
                Vector3 l1 = new Vector3(-xOut, yOut, zFront);
                Vector3 lTop0 = new Vector3(-xIn, yIn, zBack);
                Vector3 lTop1 = new Vector3(-xIn, yIn, zFront);
                Vector3 lLip0 = l0 - Vector3.up * thick;
                Vector3 lLip1 = l1 - Vector3.up * thick;

                SetSurf(b, RealLook.Thatch, tint: 0.58f, turn: false, shade: 0.06f);
                b.AddFlatQuad(l0, l1, lTop1, lTop0, cBot, cBot, cTop, cTop);
                SetSurf(b, RealLook.Thatch, tint: 0.52f, turn: false, shade: 0.34f);
                b.AddFlatQuad(lLip1, l1, l0, lLip0, thatchDk, cBot, cBot, thatchDk);
                if (t == 0)
                {
                    SetSurf(b, RealLook.Thatch, tint: 0.48f, turn: false, shade: 0.50f);
                    b.AddFlatQuad(lLip0, new Vector3(0f, peakY - 0.08f, zBack), new Vector3(0f, peakY - 0.08f, zFront), lLip1,
                        thatchDk, thatchDk, thatchDk, thatchDk);
                }

                // Right slope tier (+X, +Y) + thick shaggy bundle drop lip + dark underside
                Vector3 r0 = new Vector3(xOut, yOut, zBack);
                Vector3 r1 = new Vector3(xOut, yOut, zFront);
                Vector3 rTop0 = new Vector3(xIn, yIn, zBack);
                Vector3 rTop1 = new Vector3(xIn, yIn, zFront);
                Vector3 rLip0 = r0 - Vector3.up * thick;
                Vector3 rLip1 = r1 - Vector3.up * thick;

                SetSurf(b, RealLook.Thatch, tint: 0.58f, turn: false, shade: 0.06f);
                b.AddFlatQuad(rTop0, rTop1, r1, r0, cTop, cTop, cBot, cBot);
                SetSurf(b, RealLook.Thatch, tint: 0.52f, turn: false, shade: 0.34f);
                b.AddFlatQuad(rLip0, r0, r1, rLip1, thatchDk, cBot, cBot, thatchDk);
                if (t == 0)
                {
                    SetSurf(b, RealLook.Thatch, tint: 0.48f, turn: false, shade: 0.50f);
                    b.AddFlatQuad(new Vector3(0f, peakY - 0.08f, zBack), rLip0, rLip1, new Vector3(0f, peakY - 0.08f, zFront),
                        thatchDk, thatchDk, thatchDk, thatchDk);
                }
            }

            // Lashed cylindrical thatch ridge roll + hemp binding bands along the peak!
            SetSurf(b, RealLook.Thatch, tint: 0.56f, turn: false, shade: 0.12f);
            AddRealWrappedCylinder(b, new Vector3(0f, peakY + 0.34f, zBack - 0.08f), new Vector3(0f, peakY + 0.34f, zFront + 0.08f),
                0.24f, 0.24f, 7, thatchDk, thatchSun, true, true, true, 0.08f, seed + 191);
            SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.18f);
            for (int r = 0; r < 4; r++)
            {
                float rz = Mathf.Lerp(zBack + 0.45f, zFront - 0.45f, r / 3f);
                AddRealWrappedCylinder(b, new Vector3(0f, peakY + 0.34f, rz - 0.04f), new Vector3(0f, peakY + 0.34f, rz + 0.04f),
                    0.265f, 0.265f, 7, postDark, ropeCol, false, false, false);
            }

            // 6. Small porch storytelling detail: wooden fish crate + coiled rope on porch deck!
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.16f);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.42f, -hw + 1.12f, deckY, deckY + 0.52f, hd + 0.22f, hd + 0.86f, postDark, plankB, plankA);
            SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.14f);
            AddRealWrappedCylinder(b, new Vector3(hw - 0.65f, deckY, hd + 0.65f), new Vector3(hw - 0.65f, deckY + 0.20f, hd + 0.65f),
                0.30f, 0.26f, 8, postDark, ropeCol, true, false, false, 0.05f, seed + 227);

            SetSurf(b, 0);
            return b.ToMesh("BeachStiltHut_" + variant + "|R");
        }

        static Mesh BuildRealBeachUmbrellaSet(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 67800 + variant * 131;

            // Sun-faded worn coastal Linen parasol stripes (muted photo realism, zero neon plastic!).
            Color stripeA = variant == 0
                ? new Color(0.68f, 0.28f, 0.24f) // sun-faded coral-terracotta
                : (variant == 1 ? new Color(0.78f, 0.61f, 0.24f) : new Color(0.22f, 0.49f, 0.60f)); // bleached ochre or faded sea blue
            Color stripeB = new Color(0.88f, 0.85f, 0.77f); // worn off-white linen
            Color towelCol = variant == 0 ? new Color(0.24f, 0.54f, 0.62f) : (variant == 1 ? new Color(0.70f, 0.33f, 0.28f) : new Color(0.78f, 0.62f, 0.26f));
            Color woodDark = new Color(0.34f, 0.25f, 0.16f);
            Color woodMid  = new Color(0.58f, 0.47f, 0.33f);
            Color woodSun  = new Color(0.70f, 0.59f, 0.43f);
            Color metalCol = new Color(0.52f, 0.44f, 0.36f);

            // 1. Weathered wooden umbrella pole with rusted metal sleeve joint.
            Vector3 poleBot = new Vector3(0f, -0.35f, 0f);
            Vector3 poleMid = new Vector3(0.11f, 1.06f, -0.05f);
            Vector3 poleTop = new Vector3(0.22f, 2.48f, -0.10f);
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: true, shade: 0.14f);
            AddRealWrappedCylinder(b, poleBot, poleTop, 0.052f, 0.044f, 6, woodDark, woodSun, true, false, true, 0.04f, seed + 1);
            SetSurf(b, RealLook.RustMetal, tint: 0.50f, turn: false, shade: 0.18f);
            AddRealWrappedCylinder(b, poleMid - Vector3.up * 0.09f, poleMid + Vector3.up * 0.09f, 0.058f, 0.058f, 6, woodDark, metalCol, false, false, false);

            // 2. Curved 10-panel worn Linen parasol canopy (2 rings so it domes gracefully + hanging valance fringe + wooden ribs!).
            const int segs = 10;
            Vector3 apex = poleTop + Vector3.up * 0.30f;
            Vector3 hub = poleTop - Vector3.up * 0.18f;
            var midRim = new Vector3[segs];
            var outRim = new Vector3[segs];
            var valRim = new Vector3[segs];

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float droopJit = (SceneryNoise.Hash(j, seed, 11) - 0.5f) * 0.04f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                midRim[j] = poleTop + dir * 0.94f + Vector3.up * (0.04f + droopJit);
                outRim[j] = poleTop + dir * 1.72f - Vector3.up * (0.44f - droopJit);
                valRim[j] = outRim[j] - Vector3.up * 0.17f + dir * 0.02f;
            }

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Color c = (j & 1) == 0 ? stripeA : stripeB;
                Color cMid = Palette.Darker(c, 0.08f);
                Color cShd = Palette.Darker(c, 0.34f);

                SetSurf(b, RealLook.Linen, tint: 0.18f, turn: false, shade: 0.04f);
                b.AddFlatTriangle(apex, midRim[jNext], midRim[j], c, cMid, cMid, normalUpBias: 0.25f);
                b.AddFlatQuad(midRim[j], midRim[jNext], outRim[jNext], outRim[j], cMid, cMid, c, c, normalUpBias: 0.18f);
                // Hanging scalloped valance flap around outer edge
                SetSurf(b, RealLook.Linen, tint: 0.18f, turn: false, shade: 0.16f);
                b.AddFlatQuad(outRim[j], outRim[jNext], valRim[jNext], valRim[j], c, c, cMid, cMid);
                b.AddFlatQuad(valRim[j], valRim[jNext], outRim[jNext], outRim[j], cShd, cShd, cShd, cShd);

                // Shaded parasol underside
                SetSurf(b, RealLook.Linen, tint: 0.15f, turn: false, shade: 0.44f);
                b.AddFlatTriangle(apex - Vector3.up * 0.04f, midRim[j], midRim[jNext], cShd, cShd, cShd);
                b.AddFlatQuad(midRim[jNext], midRim[j], outRim[j], outRim[jNext], cShd, cShd, cShd, cShd);

                // Visible wooden parasol ribs underneath (every other panel)
                if ((j & 1) == 0)
                {
                    SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.34f);
                    GreenWorldMeshes.AddOrientedBeam(b, hub, midRim[j] - Vector3.up * 0.04f, 0.016f, 0.016f, woodDark, woodMid, Vector3.up);
                }
            }

            // 3. Slatted wooden beach loungers (individual boards + draped faded Linen towel).
            AddRealBeachLounger(b, new Vector3(-1.05f, 0f, 0.85f), woodDark, woodMid, woodSun, towelCol);
            if (variant != 2)
                AddRealBeachLounger(b, new Vector3( 1.05f, 0f, 0.95f), woodDark, woodMid, woodSun, stripeA);

            SetSurf(b, 0);
            return b.ToMesh("BeachUmbrella_" + variant + "|R");
        }

        static void AddRealBeachLounger(SceneryMeshBuilder b, Vector3 pos, Color woodDark, Color woodMid, Color woodSun, Color towelCol)
        {
            // Side frame rails & legs (Planks)
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.16f);
            GreenWorldMeshes.AddAxisBox(b, pos.x - 0.39f, pos.x - 0.31f, 0.25f, 0.34f, pos.z - 0.66f, pos.z + 0.96f, woodDark, woodMid, woodSun);
            GreenWorldMeshes.AddAxisBox(b, pos.x + 0.31f, pos.x + 0.39f, 0.25f, 0.34f, pos.z - 0.66f, pos.z + 0.96f, woodDark, woodMid, woodSun);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float lx = pos.x + sx * 0.33f;
                GreenWorldMeshes.AddAxisBox(b, lx - 0.035f, lx + 0.035f, -0.06f, 0.28f, pos.z - 0.56f, pos.z - 0.48f, woodDark, woodDark, woodMid);
                GreenWorldMeshes.AddAxisBox(b, lx - 0.035f, lx + 0.035f, -0.06f, 0.28f, pos.z + 0.78f, pos.z + 0.86f, woodDark, woodDark, woodMid);
            }
            // 6 individual spaced cross-slats along the lounger bed
            for (int s = 0; s < 6; s++)
            {
                float sz = Mathf.Lerp(pos.z - 0.54f, pos.z + 0.82f, s / 5f);
                GreenWorldMeshes.AddAxisBox(b, pos.x - 0.34f, pos.x + 0.34f, 0.30f, 0.345f, sz - 0.08f, sz + 0.08f, woodDark, woodMid, woodSun);
            }
            // Angled slatted backrest with wooden rear prop strut
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(pos.x - 0.33f, 0.33f, pos.z - 0.56f), new Vector3(pos.x - 0.33f, 0.92f, pos.z - 1.14f), 0.035f, 0.035f, woodDark, woodSun, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(pos.x + 0.33f, 0.33f, pos.z - 0.56f), new Vector3(pos.x + 0.33f, 0.92f, pos.z - 1.14f), 0.035f, 0.035f, woodDark, woodSun, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(pos.x, 0.32f, pos.z - 0.58f), new Vector3(pos.x, 0.88f, pos.z - 1.10f), 0.30f, 0.025f, woodDark, woodMid, Vector3.up);

            // Draped faded Linen beach towel with folded edge hanging slightly down over the foot!
            SetSurf(b, RealLook.Linen, tint: 0.18f, turn: false, shade: 0.08f);
            Color towelDk = Palette.Darker(towelCol, 0.20f);
            b.AddFlatQuad(
                new Vector3(pos.x - 0.31f, 0.36f, pos.z - 0.50f),
                new Vector3(pos.x - 0.31f, 0.36f, pos.z + 0.88f),
                new Vector3(pos.x + 0.31f, 0.36f, pos.z + 0.88f),
                new Vector3(pos.x + 0.31f, 0.36f, pos.z - 0.50f),
                towelCol, towelCol, Palette.Lighter(towelCol, 0.08f), Palette.Lighter(towelCol, 0.08f));
            // Draped front edge fold
            b.AddFlatQuad(
                new Vector3(pos.x + 0.31f, 0.16f, pos.z + 0.92f),
                new Vector3(pos.x + 0.31f, 0.36f, pos.z + 0.88f),
                new Vector3(pos.x - 0.31f, 0.36f, pos.z + 0.88f),
                new Vector3(pos.x - 0.31f, 0.16f, pos.z + 0.92f),
                towelDk, towelCol, towelCol, towelDk);
        }

        static Mesh BuildRealLifeguardTower(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark   = new Color(0.32f, 0.25f, 0.17f);
            Color woodLight  = new Color(0.60f, 0.50f, 0.36f);
            Color paintWhite = new Color(0.84f, 0.84f, 0.80f);
            Color paintShd   = new Color(0.64f, 0.66f, 0.67f);
            Color accent     = variant == 0 ? new Color(0.20f, 0.50f, 0.59f) : new Color(0.68f, 0.25f, 0.21f);
            Color accentDk   = Palette.Darker(accent, 0.30f);
            Color buoyRed    = new Color(0.72f, 0.22f, 0.19f);
            Color ironRust   = new Color(0.32f, 0.20f, 0.14f);
            Color interior   = new Color(0.11f, 0.12f, 0.14f);

            const float deckY = 2.65f;
            const float hw = 1.65f;
            const float hd = 1.65f;

            // 1. Four splayed weathered Planks legs + X-bracing + iron gusset brackets.
            SetSurf(b, RealLook.Planks, tint: 0.44f, turn: false, shade: 0.16f);
            Vector2[] botC = { new Vector2(-1.85f, -1.85f), new Vector2(1.85f, -1.85f), new Vector2(1.85f, 1.85f), new Vector2(-1.85f, 1.85f) };
            Vector2[] topC = { new Vector2(-1.45f, -1.45f), new Vector2(1.45f, -1.45f), new Vector2(1.45f, 1.45f), new Vector2(-1.45f, 1.45f) };
            for (int c = 0; c < 4; c++)
            {
                GreenWorldMeshes.AddOrientedBeam(b,
                    new Vector3(botC[c].x, -0.50f, botC[c].y),
                    new Vector3(topC[c].x, deckY, topC[c].y),
                    0.11f, 0.11f, woodDark, woodLight, Vector3.right);
            }
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-1.75f, 0.35f, -1.75f), new Vector3(-1.52f, deckY - 0.15f, 1.52f), 0.06f, 0.07f, woodDark, woodLight, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 1.75f, 0.35f, -1.75f), new Vector3( 1.52f, deckY - 0.15f, 1.52f), 0.06f, 0.07f, woodDark, woodLight, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-1.75f, 0.35f, -1.75f), new Vector3( 1.52f, deckY - 0.15f, -1.52f), 0.055f, 0.065f, woodDark, woodLight, Vector3.up);

            // Wooden access ladder with side rails & individual treads.
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.42f, -0.25f, hd + 1.05f), new Vector3(-0.42f, deckY + 0.08f, hd + 0.15f), 0.055f, 0.055f, woodDark, woodLight, Vector3.right);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 0.42f, -0.25f, hd + 1.05f), new Vector3( 0.42f, deckY + 0.08f, hd + 0.15f), 0.055f, 0.055f, woodDark, woodLight, Vector3.right);
            for (int r = 0; r < 6; r++)
            {
                float u = (r + 0.5f) / 6f;
                float ry = Mathf.Lerp(0.15f, deckY - 0.18f, u);
                float rz = Mathf.Lerp(hd + 0.95f, hd + 0.22f, u);
                GreenWorldMeshes.AddAxisBox(b, -0.40f, 0.40f, ry - 0.04f, ry + 0.04f, rz - 0.05f, rz + 0.05f, woodDark, woodLight, woodLight);
            }

            // 2. Spaced plank observation deck + weathered painted safety rail with posts & mid-rail.
            const int dPlanks = 9;
            for (int p = 0; p < dPlanks; p++)
            {
                float z0 = Mathf.Lerp(-hd - 0.25f, hd + 0.55f, p / (float)dPlanks) + 0.015f;
                float z1 = Mathf.Lerp(-hd - 0.25f, hd + 0.55f, (p + 1) / (float)dPlanks) - 0.015f;
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.25f, hw + 0.25f, deckY - 0.14f, deckY, z0, z1, woodDark, woodLight, woodLight, true);
            }
            SetSurf(b, RealLook.Planks, tint: 0.28f, turn: false, shade: 0.08f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.18f, hw + 0.18f, deckY + 0.92f, deckY + 1.04f, hd + 0.42f, hd + 0.54f, paintShd, paintWhite, paintWhite);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.18f, hw + 0.18f, deckY + 0.48f, deckY + 0.56f, hd + 0.44f, hd + 0.52f, paintShd, paintWhite, paintWhite);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.22f, -hw - 0.10f, deckY + 0.92f, deckY + 1.04f, -hd, hd + 0.52f, paintShd, paintWhite, paintWhite);
            GreenWorldMeshes.AddAxisBox(b,  hw + 0.10f,  hw + 0.22f, deckY + 0.92f, deckY + 1.04f, -hd, hd + 0.52f, paintShd, paintWhite, paintWhite);
            for (int sx = -1; sx <= 1; sx += 2)
                GreenWorldMeshes.AddAxisBox(b, sx * (hw + 0.14f) - 0.06f, sx * (hw + 0.14f) + 0.06f, deckY, deckY + 1.04f, hd + 0.42f, hd + 0.54f, paintShd, paintWhite, paintWhite);

            // 3. Weathered watch booth (WornPlaster/Planks clapboard, framed viewing opening, overhanging timber/shingle roof).
            float waistY = deckY + 1.25f;
            float topY = deckY + 2.55f;
            SetSurf(b, RealLook.WornPlaster, tint: 0.28f, turn: false, shade: 0.10f);
            GreenWorldMeshes.AddAxisBox(b, -1.28f, 1.28f, deckY, waistY, -1.28f, 1.18f, paintShd, paintWhite, paintWhite);
            SetSurf(b, RealLook.Planks, tint: 0.25f, turn: false, shade: 0.10f);
            GreenWorldMeshes.AddAxisBox(b, -1.33f, 1.33f, deckY + 0.42f, deckY + 0.78f, -1.33f, 1.23f, accentDk, accent, accent);
            // Window sill ledge around cabin
            GreenWorldMeshes.AddAxisBox(b, -1.36f, 1.36f, waistY - 0.04f, waistY + 0.06f, -1.36f, 1.26f, paintShd, paintWhite, paintWhite);
            SetSurf(b, 0, 0f, false, 0.58f);
            GreenWorldMeshes.AddAxisBox(b, -1.16f, 1.16f, waistY, topY, -1.16f, 1.06f, interior, interior, interior);
            SetSurf(b, RealLook.Planks, tint: 0.28f, turn: true, shade: 0.10f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    GreenWorldMeshes.AddAxisBox(b, sx * 1.18f - 0.10f, sx * 1.18f + 0.10f, waistY, topY + 0.15f,
                        sz * 1.08f - 0.10f, sz * 1.08f + 0.10f, paintShd, paintWhite, paintWhite);

            // Sloped overhanging roof with visible wooden rafters underneath!
            Vector3 bL = new Vector3(-1.86f, topY + 0.10f, -1.80f);
            Vector3 bR = new Vector3( 1.86f, topY + 0.10f, -1.80f);
            Vector3 fL = new Vector3(-1.86f, topY + 0.60f,  1.92f);
            Vector3 fR = new Vector3( 1.86f, topY + 0.60f,  1.92f);
            SetSurf(b, RealLook.RoofTile, tint: 0.35f, turn: false, shade: 0.08f);
            b.AddFlatQuad(bL, fL, fR, bR, accentDk, accent, accent, accentDk);
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.42f);
            b.AddFlatQuad(bR - Vector3.up * 0.16f, fR - Vector3.up * 0.16f, fL - Vector3.up * 0.16f, bL - Vector3.up * 0.16f, woodDark, woodDark, woodDark, woodDark);
            // Fascia edge trim
            GreenWorldMeshes.AddOrientedBeam(b, fL - Vector3.up * 0.08f, fR - Vector3.up * 0.08f, 0.05f, 0.09f, paintShd, paintWhite, Vector3.up);

            // Weathered lifebuoy ring hung on front rail + iron hook.
            Vector3 buoyC = new Vector3(1.12f, deckY + 0.66f, hd + 0.58f);
            SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: 0.12f);
            const int bSegs = 8;
            for (int k = 0; k < bSegs; k++)
            {
                float a0 = (k / (float)bSegs) * (Mathf.PI * 2f);
                float a1 = ((k + 1) / (float)bSegs) * (Mathf.PI * 2f);
                Vector3 p0 = buoyC + new Vector3(Mathf.Cos(a0) * 0.34f, Mathf.Sin(a0) * 0.34f, 0f);
                Vector3 p1 = buoyC + new Vector3(Mathf.Cos(a1) * 0.34f, Mathf.Sin(a1) * 0.34f, 0f);
                Color bc = (k & 1) == 0 ? buoyRed : paintWhite;
                GreenWorldMeshes.AddOrientedBeam(b, p0, p1, 0.06f, 0.07f, Palette.Darker(bc, 0.25f), bc, Vector3.forward);
            }
            SetSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.22f);
            GreenWorldMeshes.AddAxisBox(b, 1.07f, 1.17f, deckY + 0.90f, deckY + 1.06f, hd + 0.52f, hd + 0.60f, ironRust, ironRust, ironRust);

            SetSurf(b, 0);
            return b.ToMesh("LifeguardTower_" + variant + "|R");
        }

        static Mesh BuildRealWoodenPierMesh(float length)
        {
            var b = new SceneryMeshBuilder();
            int seed = 68100 + Mathf.RoundToInt(length) * 17;

            Color woodDark  = new Color(0.24f, 0.19f, 0.14f);
            Color woodWet   = new Color(0.12f, 0.14f, 0.12f); // wet tide-line algae timber
            Color plankA    = new Color(0.62f, 0.53f, 0.40f);
            Color plankB    = new Color(0.54f, 0.45f, 0.34f);
            Color plankBleach = new Color(0.70f, 0.63f, 0.50f);
            Color ropeDark  = new Color(0.42f, 0.35f, 0.23f);
            Color ropeSun   = new Color(0.72f, 0.64f, 0.45f);
            Color ironRust  = new Color(0.30f, 0.19f, 0.13f);
            Color netCol    = new Color(0.24f, 0.27f, 0.24f);

            const float hw = 2.75f;
            float clampedLen = Mathf.Clamp(length, 16f, 52f);

            // 1. Heavy weathered timber stringer beams underneath the deck.
            SetSurf(b, RealLook.Planks, tint: 0.45f, turn: false, shade: 0.36f);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.24f, -hw + 0.54f, -0.36f, -0.02f, -2.0f, clampedLen, woodDark, woodDark, woodDark, true);
            GreenWorldMeshes.AddAxisBox(b,  hw - 0.54f,  hw - 0.24f, -0.36f, -0.02f, -2.0f, clampedLen, woodDark, woodDark, woodDark, true);
            GreenWorldMeshes.AddAxisBox(b, -0.16f, 0.16f, -0.32f, -0.02f, -2.0f, clampedLen, woodDark, woodDark, woodDark, true);

            // 2. Individual weathered wooden deck planks with real gaps, varied end lengths & slight height variation!
            const float plankStep = 0.62f;
            int plankCount = Mathf.CeilToInt((clampedLen + 2.0f) / plankStep);
            for (int p = 0; p < plankCount; p++)
            {
                float z0 = -2.0f + p * plankStep;
                float z1 = Mathf.Min(clampedLen, z0 + plankStep * 0.86f);
                if (z1 - z0 < 0.10f) continue;
                float overL = (SceneryNoise.Hash(p, seed, 5) - 0.5f) * 0.16f;
                float overR = (SceneryNoise.Hash(p, seed, 11) - 0.5f) * 0.16f;
                float yVar  = (SceneryNoise.Hash(p, seed, 17) - 0.5f) * 0.024f;
                Color pc = (p % 3 == 0) ? plankBleach : ((p & 1) == 0 ? plankA : plankB);
                SetSurf(b, RealLook.Planks, tint: 0.44f, turn: false, shade: 0.08f);
                GreenWorldMeshes.AddAxisBox(b, -hw + overL, hw + overR, -0.04f, 0.12f + yVar, z0, z1, woodDark, pc, Palette.Lighter(pc, 0.05f));
            }

            // 3. Rough timber pilings with dark wet algae-line base, iron mooring cleats & multi-segment sagging hemp ropes!
            const float pileStep = 4.5f;
            int pileRows = Mathf.FloorToInt(clampedLen / pileStep);
            for (int r = 0; r <= pileRows; r++)
            {
                float pz = r * pileStep;
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (hw - 0.20f);
                    float topH = 1.02f + (SceneryNoise.Hash(r * 7 + side, seed, 23) - 0.5f) * 0.12f;
                    // Dark wet lower piling
                    SetSurf(b, RealLook.PalmBark, tint: 0.55f, turn: false, shade: 0.48f);
                    AddRealWrappedCylinder(b, new Vector3(px, -4.20f, pz), new Vector3(px, -0.40f, pz),
                        0.23f, 0.20f, 6, woodWet, woodDark, false, false, true, 0.07f, seed + r * 19 + side);
                    // Sun-bleached upper bollard piling
                    SetSurf(b, RealLook.PalmBark, tint: 0.52f, turn: false, shade: 0.14f);
                    AddRealWrappedCylinder(b, new Vector3(px, -0.44f, pz), new Vector3(px, topH, pz),
                        0.20f, 0.18f, 6, woodDark, plankBleach, true, false, true, 0.07f, seed + r * 31 + side);
                    // Wrapped hemp rope collar around bollard head
                    SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.14f);
                    AddRealWrappedCylinder(b, new Vector3(px, 0.78f, pz), new Vector3(px, 0.94f, pz),
                        0.21f, 0.21f, 6, ropeDark, ropeSun, false, false, false);

                    // 4-segment sagging catenary hemp rail rope between consecutive pilings!
                    if (r < pileRows)
                    {
                        float nextZ = (r + 1) * pileStep;
                        AddRealSagRope(b, new Vector3(px, 0.86f, pz), new Vector3(px, 0.86f, nextZ),
                            sag: 0.28f, radius: 0.044f, segs: 4, ropeDark, ropeSun);
                    }
                }
            }

            // 4. Wider T-head pier platform built of cross-planks, mooring bollards, iron cleats & draped fishing net!
            float headZ0 = clampedLen - 3.0f;
            float headZ1 = clampedLen + 3.8f;
            const int headPlanks = 11;
            for (int hp = 0; hp < headPlanks; hp++)
            {
                float z0 = Mathf.Lerp(headZ0, headZ1, hp / (float)headPlanks) + 0.015f;
                float z1 = Mathf.Lerp(headZ0, headZ1, (hp + 1) / (float)headPlanks) - 0.018f;
                Color pc = (hp & 1) == 0 ? plankA : plankB;
                SetSurf(b, RealLook.Planks, tint: 0.44f, turn: false, shade: 0.08f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 1.6f, hw + 1.6f, -0.08f, 0.14f, z0, z1, woodDark, pc, Palette.Lighter(pc, 0.06f));
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float bx = sx * (hw + 1.25f);
                SetSurf(b, RealLook.PalmBark, tint: 0.54f, turn: false, shade: 0.32f);
                AddRealWrappedCylinder(b, new Vector3(bx, -4.20f, headZ1 - 0.35f), new Vector3(bx, 1.15f, headZ1 - 0.35f),
                    0.24f, 0.20f, 6, woodWet, plankBleach, true, false, true, 0.07f, seed + sx * 61);
                SetSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.20f);
                GreenWorldMeshes.AddAxisBox(b, bx - 0.24f, bx + 0.24f, 0.14f, 0.28f, headZ1 - 0.95f, headZ1 - 0.72f, ironRust, ironRust, ironRust);
            }

            // Draped dark woven fishing net & stacked fish crates near mid-pier!
            float netZ = clampedLen * 0.42f;
            SetSurf(b, RealLook.Linen, tint: 0.20f, turn: false, shade: 0.32f);
            b.AddFlatQuad(
                new Vector3(-hw + 0.15f, 0.82f, netZ - 1.2f), new Vector3(-hw - 0.18f, -0.15f, netZ - 1.1f),
                new Vector3(-hw - 0.20f, -0.22f, netZ + 1.1f), new Vector3(-hw + 0.15f, 0.78f, netZ + 1.2f),
                netCol, Palette.Darker(netCol, 0.25f), Palette.Darker(netCol, 0.25f), netCol);
            b.AddFlatQuad(
                new Vector3(-hw + 0.15f, 0.78f, netZ + 1.2f), new Vector3(-hw - 0.20f, -0.22f, netZ + 1.1f),
                new Vector3(-hw - 0.18f, -0.15f, netZ - 1.1f), new Vector3(-hw + 0.15f, 0.82f, netZ - 1.2f),
                Palette.Darker(netCol, 0.20f), Palette.Darker(netCol, 0.35f), Palette.Darker(netCol, 0.35f), Palette.Darker(netCol, 0.20f));
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.14f);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.38f, -hw + 1.16f, 0.12f, 0.64f, netZ - 0.55f, netZ + 0.20f, woodDark, plankB, plankA);

            // 5. Realistic curved clinker-planked wooden rowing boat with peeling paint moored alongside the pier!
            Vector3 boatPos = new Vector3(hw + 2.20f, -1.32f, clampedLen * 0.56f);
            AddRealRowingBoat(b, boatPos, Quaternion.Euler(0f, -6f, 0f), variant: 0, withNet: true, seed: seed + 311);
            // Mooring rope from boat bow up to the nearest pier piling!
            SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.12f);
            AddRealSagRope(b, boatPos + new Vector3(-0.18f, 0.48f, 1.95f),
                new Vector3(hw - 0.20f, 0.80f, Mathf.Min(clampedLen - 1.5f, boatPos.z + 2.2f)),
                sag: 0.26f, radius: 0.032f, segs: 4, ropeDark, ropeSun);

            SetSurf(b, 0);
            return b.ToMesh("WoodenPier_" + Mathf.RoundToInt(clampedLen) + "|R");
        }

        static void AddRealRowingBoat(SceneryMeshBuilder b, Vector3 pos, Quaternion rot, int variant, bool withNet, int seed)
        {
            // Curved clinker-built coastal wooden rowing boat (~4.2 m long, ~1.6 m beam) with peeling weathered paint,
            // hollow interior, wooden ribs, thwart benches, gunwale rail & wooden oars!
            Color paintOuter = variant == 0
                ? new Color(0.24f, 0.45f, 0.58f) // peeling coastal faded slate-blue
                : new Color(0.64f, 0.26f, 0.21f); // peeling faded barn-red
            Color paintPeel  = new Color(0.80f, 0.78f, 0.72f); // weathered chalky white upper strake
            Color woodBare   = new Color(0.46f, 0.37f, 0.26f); // exposed weathered wood where paint peeled
            Color woodDark   = new Color(0.22f, 0.17f, 0.12f);
            Color woodThwart = new Color(0.64f, 0.54f, 0.39f);
            Color netCol     = new Color(0.23f, 0.26f, 0.23f);
            Color corkCol    = new Color(0.70f, 0.54f, 0.34f);

            const int stations = 7;
            // Lengthwise Z stations from flat transom stern (-2.05) to sharp pointed bow (+2.15)
            float[] zs    = { -2.05f, -1.55f, -0.75f, 0.05f, 0.85f, 1.58f, 2.15f };
            float[] beam  = {  0.52f,  0.72f,  0.84f, 0.86f, 0.76f, 0.48f, 0.04f };
            float[] sheer = {  0.54f,  0.48f,  0.44f, 0.44f, 0.48f, 0.56f, 0.68f };
            float[] keelY = {  0.04f, -0.08f, -0.14f, -0.14f, -0.10f, 0.02f, 0.24f };

            // 4 cross-section profile points from keel (0) -> bilge (1) -> upper strake (2) -> gunwale (3)
            var leftPts  = new Vector3[stations * 4];
            var rightPts = new Vector3[stations * 4];
            for (int i = 0; i < stations; i++)
            {
                float z = zs[i];
                float w = beam[i];
                float yBot = keelY[i];
                float yTop = sheer[i];
                float[] xFrac = { 0.02f, 0.62f, 0.94f, 1.00f };
                float[] yFrac = { 0.00f, 0.22f, 0.66f, 1.00f };
                for (int k = 0; k < 4; k++)
                {
                    Vector3 lLocal = new Vector3(-w * xFrac[k], Mathf.Lerp(yBot, yTop, yFrac[k]), z);
                    Vector3 rLocal = new Vector3( w * xFrac[k], Mathf.Lerp(yBot, yTop, yFrac[k]), z);
                    leftPts[i * 4 + k]  = pos + rot * lLocal;
                    rightPts[i * 4 + k] = pos + rot * rLocal;
                }
            }

            // Clinker plank strakes (outer peeling paint + inner weathered bare wood).
            for (int i = 0; i < stations - 1; i++)
            {
                for (int k = 0; k < 3; k++)
                {
                    // Peeling paint patches: mix exposed bare wood into random plank panels!
                    bool peeled = SceneryNoise.Hash(i * 11 + k * 5, seed, 7) < 0.34f;
                    Color outBot = k == 0 ? woodDark : (peeled ? woodBare : (k == 1 ? paintOuter : paintPeel));
                    Color outTop = k == 2 ? (peeled ? woodBare : paintPeel) : (peeled ? woodBare : paintOuter);
                    Color inBot  = k == 0 ? woodDark : woodBare;
                    Color inTop  = k == 2 ? woodThwart : woodBare;

                    int r00 = i * 4 + k,     r01 = i * 4 + k + 1;
                    int r10 = (i + 1) * 4 + k, r11 = (i + 1) * 4 + k + 1;

                    // Outer hull right (+X) and left (-X)
                    SetSurf(b, RealLook.Planks, tint: 0.30f, turn: false, shade: k == 0 ? 0.36f : 0.12f);
                    b.AddFlatQuad(rightPts[r00], rightPts[r01], rightPts[r11], rightPts[r10], outBot, outTop, outTop, outBot);
                    b.AddFlatQuad(leftPts[r00], leftPts[r10], leftPts[r11], leftPts[r01], outBot, outBot, outTop, outTop);

                    // Hollow interior hull (darker damp bilge shadow)
                    SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: k == 0 ? 0.48f : 0.28f);
                    b.AddFlatQuad(rightPts[r00], rightPts[r10], rightPts[r11], rightPts[r01], inBot, inBot, inTop, inTop);
                    b.AddFlatQuad(leftPts[r00], leftPts[r01], leftPts[r11], leftPts[r10], inBot, inTop, inTop, inBot);
                }

                // Wooden gunwale trim cap rail along top rim
                SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.10f);
                GreenWorldMeshes.AddOrientedBeam(b, rightPts[i * 4 + 3], rightPts[(i + 1) * 4 + 3], 0.042f, 0.036f, woodDark, woodThwart, rot * Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, leftPts[i * 4 + 3],  leftPts[(i + 1) * 4 + 3],  0.042f, 0.036f, woodDark, woodThwart, rot * Vector3.up);
            }

            // Flat wooden transom stern (-Z) closing station 0 (outer + inner).
            SetSurf(b, RealLook.Planks, tint: 0.32f, turn: false, shade: 0.18f);
            b.AddFlatQuad(leftPts[0], leftPts[3], rightPts[3], rightPts[0], woodDark, paintPeel, paintPeel, woodDark);
            b.AddFlatQuad(rightPts[0], rightPts[3], leftPts[3], leftPts[0], woodDark, woodBare, woodBare, woodDark);

            // 3 wooden thwart seat benches spanning across the hollow interior!
            float[] thwartZs = { -1.25f, -0.05f, 1.05f };
            float[] thwartWs = { 0.68f, 0.80f, 0.62f };
            SetSurf(b, RealLook.Planks, tint: 0.42f, turn: false, shade: 0.16f);
            for (int th = 0; th < thwartZs.Length; th++)
            {
                Vector3 a = pos + rot * new Vector3(-thwartWs[th], 0.34f, thwartZs[th]);
                Vector3 e = pos + rot * new Vector3( thwartWs[th], 0.34f, thwartZs[th]);
                GreenWorldMeshes.AddOrientedBeam(b, a, e, 0.14f, 0.028f, woodDark, woodThwart, rot * Vector3.up);
            }

            // Pair of wooden oars resting casually diagonally across the thwart seats!
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.10f);
            Vector3 oar0A = pos + rot * new Vector3(-0.34f, 0.42f, -1.55f);
            Vector3 oar0B = pos + rot * new Vector3( 0.28f, 0.48f,  1.25f);
            GreenWorldMeshes.AddOrientedBeam(b, oar0A, oar0B, 0.026f, 0.026f, woodDark, woodThwart, rot * Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, Vector3.Lerp(oar0A, oar0B, 0.72f), oar0B + rot * new Vector3(0.05f, 0.01f, 0.28f),
                0.085f, 0.016f, woodDark, paintPeel, rot * Vector3.up);

            Vector3 oar1A = pos + rot * new Vector3( 0.30f, 0.40f, -1.45f);
            Vector3 oar1B = pos + rot * new Vector3(-0.22f, 0.46f,  1.15f);
            GreenWorldMeshes.AddOrientedBeam(b, oar1A, oar1B, 0.026f, 0.026f, woodDark, woodThwart, rot * Vector3.up);

            // Optional draped fishing net with cork floats spilling over the gunwale!
            if (withNet)
            {
                SetSurf(b, RealLook.Linen, tint: 0.18f, turn: false, shade: 0.34f);
                Vector3 n0 = pos + rot * new Vector3( 0.42f, 0.36f, -0.85f);
                Vector3 n1 = pos + rot * new Vector3( 0.88f, 0.48f, -0.75f);
                Vector3 n2 = pos + rot * new Vector3( 0.90f, 0.48f,  0.35f);
                Vector3 n3 = pos + rot * new Vector3( 0.42f, 0.36f,  0.25f);
                Vector3 d1 = pos + rot * new Vector3( 1.06f, 0.06f, -0.70f);
                Vector3 d2 = pos + rot * new Vector3( 1.08f, 0.04f,  0.30f);
                b.AddFlatQuad(n0, n3, n2, n1, netCol, netCol, netCol, netCol);
                b.AddFlatQuad(n1, n2, d2, d1, netCol, netCol, Palette.Darker(netCol, 0.25f), Palette.Darker(netCol, 0.25f));
                // 3 tiny cork net floats along the hem
                SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.14f);
                for (int cf = 0; cf < 3; cf++)
                {
                    Vector3 fp = Vector3.Lerp(d1, d2, (cf + 0.5f) / 3f);
                    AddRealWrappedCylinder(b, fp - Vector3.up * 0.05f, fp + Vector3.up * 0.05f, 0.055f, 0.055f, 5, woodDark, corkCol, true, true, false);
                }
            }
        }

        static Mesh BuildRealStripedLighthouse()
        {
            var b = new SceneryMeshBuilder();
            // WornPlaster (loaded on Beach, weathered/stained masonry feel), StoneBlock plinth,
            // RustMetal rusty gallery rail & lantern mullions, real glow lamp built in StripedLighthouseLamp!
            Color stoneWet  = new Color(0.18f, 0.20f, 0.20f);
            Color stoneMid  = new Color(0.50f, 0.51f, 0.49f);
            Color stoneSun  = new Color(0.68f, 0.68f, 0.65f);
            Color stripeRed = new Color(0.68f, 0.20f, 0.17f); // weathered salt-faded lighthouse crimson
            Color redDark   = new Color(0.42f, 0.12f, 0.11f);
            Color stripeWht = new Color(0.82f, 0.81f, 0.76f); // salt-stained weathered whitewash
            Color whtShd    = new Color(0.62f, 0.63f, 0.61f);
            Color rustDark  = new Color(0.24f, 0.15f, 0.11f);
            Color rustMid   = new Color(0.44f, 0.27f, 0.18f);
            Color woodDoor  = new Color(0.32f, 0.22f, 0.14f);
            Color glassTint = new Color(0.28f, 0.36f, 0.38f);

            const int segs = 12;

            // 1. Heavy stone seawall foundation plinth (StoneBlock) with dark wet sea-spray lower zone!
            SetSurf(b, RealLook.StoneBlock, tint: 0.55f, turn: false, shade: 0.46f);
            AddRealWrappedCylinder(b, new Vector3(0f, -4.20f, 0f), new Vector3(0f, 0.40f, 0f),
                4.35f, 3.92f, 10, stoneWet, stoneMid, false, false, false, 0.03f, 68501);
            SetSurf(b, RealLook.StoneBlock, tint: 0.54f, turn: false, shade: 0.18f);
            AddRealWrappedCylinder(b, new Vector3(0f, 0.38f, 0f), new Vector3(0f, 2.60f, 0f),
                3.92f, 3.65f, 10, stoneMid, stoneSun, true, false, false, 0.025f, 68513);
            AddRealWrappedCylinder(b, new Vector3(0f, 2.55f, 0f), new Vector3(0f, 2.98f, 0f),
                3.82f, 3.74f, 10, stoneMid, stoneSun, true, false, false);

            // 2. Tapered salt-stained masonry tower (WornPlaster — stained/weathered plaster surface loaded on Beach!).
            const int bands = 6;
            const float botY = 2.85f;
            const float topY = 16.05f;
            const float botR = 2.85f;
            const float topR = 1.62f;

            float vAcc = 0f;
            for (int k = 0; k < bands; k++)
            {
                float u0 = k / (float)bands;
                float u1 = (k + 1) / (float)bands;
                float y0 = Mathf.Lerp(botY, topY, u0);
                float y1 = Mathf.Lerp(botY, topY, u1);
                float r0 = Mathf.Lerp(botR, topR, u0);
                float r1 = Mathf.Lerp(botR, topR, u1);
                bool isRed = (k & 1) == 0;
                Color cBot = isRed ? redDark : whtShd;
                Color cTop = isRed ? stripeRed : stripeWht;
                float bandShade = k == 0 ? 0.24f : (k == bands - 1 ? 0.22f : 0.10f);
                SetSurf(b, RealLook.WornPlaster, tint: 0.36f, turn: false, shade: bandShade);
                AddRealWrappedCylinder(b, new Vector3(0f, y0, 0f), new Vector3(0f, y1, 0f),
                    r0, r1, segs, cBot, cTop, k == bands - 1, false, true, 0.012f, 68530 + k, vAcc);
                vAcc += (y1 - y0);
            }

            // 3. Framed entry porch & recessed wooden door at base + 3 recessed porthole windows stepping up the tower!
            SetSurf(b, RealLook.StoneBlock, tint: 0.52f, turn: false, shade: 0.16f);
            AddRealWornBlock(b, -0.84f, 0.84f, 2.85f, 5.22f, botR - 0.55f, botR + 0.34f, 0.06f, 68571, stoneMid, stoneSun, stoneSun);
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: true, shade: 0.28f);
            GreenWorldMeshes.AddAxisBox(b, -0.54f, 0.54f, 2.95f, 4.92f, botR + 0.16f, botR + 0.38f, rustDark, woodDoor, woodDoor);
            for (int wIdx = 0; wIdx < 3; wIdx++)
            {
                float wy = 6.2f + wIdx * 3.1f;
                float wr = Mathf.Lerp(botR, topR, (wy - botY) / (topY - botY));
                float wa = (wIdx == 1 ? 0.78f : -0.42f);
                Vector3 wDir = new Vector3(Mathf.Sin(wa), 0f, Mathf.Cos(wa));
                Vector3 wRight = Vector3.Cross(Vector3.up, wDir).normalized;
                Vector3 wc = wDir * (wr + 0.04f) + Vector3.up * wy;
                SetSurf(b, RealLook.StoneBlock, tint: 0.50f, turn: false, shade: 0.18f);
                GreenWorldMeshes.AddOrientedBeam(b, wc - wRight * 0.42f - Vector3.up * 0.48f, wc + wRight * 0.42f - Vector3.up * 0.48f, 0.09f, 0.07f, stoneMid, stoneSun, Vector3.up);
                SetSurf(b, RealLook.RustMetal, tint: 0.50f, turn: false, shade: 0.40f);
                GreenWorldMeshes.AddOrientedBeam(b, wc - Vector3.up * 0.42f, wc + Vector3.up * 0.42f, 0.32f, 0.06f, rustDark, glassTint, wRight);
            }

            // 4. Corbelled stone gallery deck + weathered RUSTY IRON railing (stanchions + top/mid rails)!
            SetSurf(b, RealLook.StoneBlock, tint: 0.52f, turn: false, shade: 0.24f);
            AddRealWrappedCylinder(b, new Vector3(0f, topY - 0.22f, 0f), new Vector3(0f, topY + 0.46f, 0f),
                topR * 1.02f, topR * 1.48f, segs, stoneMid, stoneSun, true, false, false);

            SetSurf(b, RealLook.RustMetal, tint: 0.62f, turn: false, shade: 0.16f);
            float railR = topR * 1.40f;
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * railR, topY + 0.45f, Mathf.Sin(a0) * railR);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * railR, topY + 0.45f, Mathf.Sin(a1) * railR);
                AddRealWrappedCylinder(b, p0, p0 + Vector3.up * 0.98f, 0.052f, 0.046f, 5, rustDark, rustMid, true, false, false);
                GreenWorldMeshes.AddOrientedBeam(b, p0 + Vector3.up * 0.95f, p1 + Vector3.up * 0.95f, 0.048f, 0.048f, rustDark, rustMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, p0 + Vector3.up * 0.50f, p1 + Vector3.up * 0.50f, 0.032f, 0.032f, rustDark, rustMid, Vector3.up);
            }

            // 5. Lantern room iron base drum, structural iron mullions & riveted cupola dome (inner glowing lamp is separate!).
            float lanternBot = topY + 0.45f;
            float glassBot = lanternBot + 0.68f;
            float lanternTop = lanternBot + 2.35f;

            // Lower iron drum of lantern room
            SetSurf(b, RealLook.RustMetal, tint: 0.58f, turn: false, shade: 0.22f);
            AddRealWrappedCylinder(b, new Vector3(0f, lanternBot, 0f), new Vector3(0f, glassBot, 0f),
                topR * 0.96f, topR * 0.96f, segs, rustDark, rustMid, true, false, false);

            // 8 vertical + diagonal iron lantern cage mullions framing the open glowing Fresnel lamp!
            const int mullions = 8;
            for (int j = 0; j < mullions; j++)
            {
                float a = (j / (float)mullions) * (Mathf.PI * 2f);
                Vector3 m0 = new Vector3(Mathf.Cos(a) * (topR * 0.94f), glassBot, Mathf.Sin(a) * (topR * 0.94f));
                Vector3 m1 = new Vector3(Mathf.Cos(a) * (topR * 0.94f), lanternTop, Mathf.Sin(a) * (topR * 0.94f));
                GreenWorldMeshes.AddOrientedBeam(b, m0, m1, 0.045f, 0.045f, rustDark, rustMid, Vector3.right);
            }

            // Overhanging rusted/painted iron cupola dome, vent ball & lightning rod finial
            SetSurf(b, RealLook.RustMetal, tint: 0.42f, turn: false, shade: 0.14f);
            AddRealWrappedCylinder(b, new Vector3(0f, lanternTop - 0.04f, 0f), new Vector3(0f, lanternTop + 0.34f, 0f),
                topR * 1.18f, topR * 1.14f, segs, redDark, stripeRed, true, true, false);
            AddRealWrappedCylinder(b, new Vector3(0f, lanternTop + 0.32f, 0f), new Vector3(0f, lanternTop + 2.25f, 0f),
                topR * 1.06f, 0.18f, segs, redDark, stripeRed, true, false, true);
            SetSurf(b, RealLook.RustMetal, tint: 0.65f, turn: false, shade: 0.10f);
            AddRealWrappedCylinder(b, new Vector3(0f, lanternTop + 2.20f, 0f), new Vector3(0f, lanternTop + 2.95f, 0f),
                0.08f, 0.025f, 6, rustDark, rustMid, true, false, false);

            SetSurf(b, 0);
            return b.ToMesh("StripedLighthouse|R");
        }

        static Mesh BuildRealStripedLighthouseLamp()
        {
            // Companion glowing Fresnel lamp core inside the lighthouse lantern room (rendered with RealLook.Glow!).
            var b = new SceneryMeshBuilder();
            const float glassBot = 16.05f + 0.45f + 0.70f;
            const float lanternTop = 16.05f + 0.45f + 2.30f;
            const float lampR = 1.62f * 0.66f;
            Color lampCore = new Color(1.00f, 0.93f, 0.68f);
            Color lampRim  = new Color(0.98f, 0.84f, 0.48f);

            SetSurf(b, 0, 0f, false, 0f);
            float midY = 0.5f * (glassBot + lanternTop);
            AddRealWrappedCylinder(b, new Vector3(0f, glassBot + 0.08f, 0f), new Vector3(0f, midY, 0f),
                lampR * 0.80f, lampR, 10, lampRim, lampCore, false, true, true);
            AddRealWrappedCylinder(b, new Vector3(0f, midY, 0f), new Vector3(0f, lanternTop - 0.12f, 0f),
                lampR, lampR * 0.72f, 10, lampCore, lampRim, true, false, true);
            return b.ToMesh("StripedLighthouseLamp|R");
        }

        static Mesh BuildRealRockGroyne(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 68400 + variant * 317;
            var rng = new System.Random(seed);

            // Black volcanic coastal basalt Rock with dark wet tide-line foot + weathered timber groin posts & iron ties!
            Color wetBlack = new Color(0.08f, 0.09f, 0.10f);
            Color rockDark = new Color(0.19f, 0.20f, 0.21f);
            Color rockTop  = new Color(0.35f, 0.35f, 0.34f);
            Color woodWet  = new Color(0.14f, 0.15f, 0.13f);
            Color woodSun  = new Color(0.56f, 0.48f, 0.37f);
            Color ironRust = new Color(0.30f, 0.19f, 0.14f);

            const int boulderCount = 8;
            for (int k = 0; k < boulderCount; k++)
            {
                float u = k / (float)(boulderCount - 1);
                float z = u * 16.5f;
                float x = (SceneryNoise.Hash(k, seed, 3) - 0.5f) * 1.55f;
                float wScale = Mathf.Lerp(2.35f, 1.50f, u * 0.65f);
                float hScale = Mathf.Lerp(1.65f, 1.12f, u * 0.55f) * (0.85f + 0.30f * SceneryNoise.Hash(k, seed, 11));

                AddRealFracturedBoulder(b, new Vector3(x, -0.50f, z),
                    new Vector3(wScale, hScale, SceneryNoise.Range(rng, 1.65f, 2.45f)),
                    Quaternion.Euler(SceneryNoise.Range(rng, -8f, 8f), SceneryNoise.Range(rng, 0f, 360f), SceneryNoise.Range(rng, -8f, 8f)),
                    subdiv: k < 3 ? 1 : 0, seed: seed + k * 53,
                    wetBlack, rockDark, rockTop, RealLook.Rock, tint: 0.40f, baseShade: 0.30f);

                if ((k & 1) == 1)
                {
                    float px = x + (k % 4 == 1 ? 1.25f : -1.25f);
                    float pTop = 1.55f - u * 0.35f;
                    SetSurf(b, RealLook.PalmBark, tint: 0.50f, turn: false, shade: 0.36f);
                    AddRealWrappedCylinder(b, new Vector3(px, -1.6f, z), new Vector3(px, pTop, z),
                        0.18f, 0.15f, 6, woodWet, woodSun, true, false, true, 0.08f, seed + k * 19);
                    SetSurf(b, RealLook.RustMetal, tint: 0.58f, turn: false, shade: 0.24f);
                    AddRealWrappedCylinder(b, new Vector3(px, pTop - 0.32f, z), new Vector3(px, pTop - 0.20f, z),
                        0.17f, 0.17f, 6, ironRust, ironRust, false, false, false);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("RockGroyne_" + variant + "|R");
        }

        static Mesh BuildRealBeachRockyPoint(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 68750 + variant * 389;
            var rng = new System.Random(seed);

            // Dramatic angular black basalt coastal headland crags with dark wet foot & mossy high shelves!
            Color wetBlack = new Color(0.07f, 0.08f, 0.09f);
            Color rockDark = new Color(0.18f, 0.19f, 0.20f);
            Color rockTop  = new Color(0.36f, 0.36f, 0.34f);
            Color mossTop  = new Color(0.34f, 0.42f, 0.25f);

            AddRealFracturedBoulder(b, new Vector3(0f, -1.15f, 0f),
                new Vector3(5.6f, 4.4f + variant * 0.7f, 6.4f), Quaternion.Euler(0f, variant * 28f, 0f),
                subdiv: 1, seed: seed + 11, wetBlack, rockDark, variant == 1 ? mossTop : rockTop,
                variant == 1 ? RealLook.MossyRock : RealLook.Rock, tint: 0.40f, baseShade: 0.30f);

            AddRealFracturedBoulder(b, new Vector3(-3.8f, -1.15f, 3.6f), new Vector3(3.6f, 2.8f, 4.2f),
                Quaternion.Euler(4f, 62f, -3f), subdiv: 1, seed: seed + 47, wetBlack, rockDark, rockTop,
                RealLook.Rock, tint: 0.40f, baseShade: 0.34f);

            AddRealFracturedBoulder(b, new Vector3( 3.6f, -1.15f, 4.8f), new Vector3(3.2f, 2.3f, 3.8f),
                Quaternion.Euler(-5f, -44f, 4f), subdiv: 0, seed: seed + 83, wetBlack, rockDark, rockTop,
                RealLook.Rock, tint: 0.40f, baseShade: 0.36f);

            AddRealFracturedBoulder(b, new Vector3(SceneryNoise.Range(rng, -1.8f, 1.8f), -1.25f, 8.6f),
                new Vector3(2.8f, 1.85f, 3.2f), Quaternion.Euler(0f, 118f, 0f), subdiv: 0, seed: seed + 131,
                wetBlack, rockDark, rockTop, RealLook.Rock, tint: 0.40f, baseShade: 0.40f);

            // Smaller fractured sea-washed rubble blocks wedged around the wet surf foot!
            for (int r = 0; r < 3; r++)
            {
                float a = r * 2.1f + variant;
                AddRealFracturedBoulder(b, new Vector3(Mathf.Cos(a) * 5.2f, -0.75f, Mathf.Sin(a) * 4.5f + 2.4f),
                    new Vector3(1.25f, 0.85f, 1.15f), Quaternion.Euler(6f, a * 57f, -4f), 0, seed + 211 + r * 31,
                    wetBlack, rockDark, rockTop, RealLook.Rock, tint: 0.40f, baseShade: 0.42f);
            }

            SetSurf(b, 0);
            return b.ToMesh("BeachRockyPoint_" + variant + "|R");
        }

        static Mesh BuildRealBeachBlackRock(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 68910 + variant * 173;
            var rng = new System.Random(seed);
            Color wetBlack = new Color(0.08f, 0.09f, 0.10f);
            Color rockDark = new Color(0.20f, 0.21f, 0.22f);
            Color rockTop  = new Color(0.38f, 0.38f, 0.36f);

            AddRealFracturedBoulder(b, new Vector3(0f, -0.10f, 0f),
                new Vector3(SceneryNoise.Range(rng, 0.82f, 1.24f), SceneryNoise.Range(rng, 0.56f, 0.94f), SceneryNoise.Range(rng, 0.72f, 1.10f)),
                Quaternion.Euler(SceneryNoise.Range(rng, -8f, 8f), SceneryNoise.Range(rng, 0f, 360f), SceneryNoise.Range(rng, -8f, 8f)),
                subdiv: 0, seed: seed, wetBlack, rockDark, rockTop, RealLook.Rock, tint: 0.42f, baseShade: 0.28f);

            SetSurf(b, 0);
            return b.ToMesh("BeachBlackRock_" + variant + "|R");
        }

        static Mesh BuildRealBeachBlackOutcrop(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 68970 + variant * 227;
            var rng = new System.Random(seed);
            Color wetBlack = new Color(0.08f, 0.09f, 0.10f);
            Color rockDark = new Color(0.19f, 0.20f, 0.21f);
            Color rockTop  = new Color(0.36f, 0.36f, 0.34f);
            Color mossTop  = new Color(0.32f, 0.42f, 0.24f);
            Color sandCol  = new Color(0.84f, 0.77f, 0.60f);

            // Offshore black volcanic sea-stack islet with sandy bar foot & mossy crown!
            AddRealFracturedBoulder(b, new Vector3(0f, -0.45f, 0f),
                new Vector3(3.4f, 2.2f, 3.0f), Quaternion.Euler(0f, variant * 40f, 0f),
                subdiv: 0, seed: seed, wetBlack, rockDark, (variant & 1) == 0 ? mossTop : rockTop,
                (variant & 1) == 0 ? RealLook.MossyRock : RealLook.Rock, tint: 0.42f, baseShade: 0.32f);

            AddRealFracturedBoulder(b, new Vector3(-2.1f, -0.48f, 1.1f),
                new Vector3(1.9f, 1.35f, 1.8f), Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                subdiv: 0, seed: seed + 53, wetBlack, rockDark, rockTop, RealLook.Rock, tint: 0.40f, baseShade: 0.38f);

            // Pale coastal sandbank rim tucked around one side of the sea stack
            SetSurf(b, RealLook.BeachSand, tint: 0.60f, turn: false, shade: 0.16f);
            AddRealWrappedCylinder(b, new Vector3(0.6f, -0.35f, -0.4f), new Vector3(0.6f, 0.38f, -0.4f),
                4.2f, 2.4f, 8, Palette.Darker(sandCol, 0.22f), sandCol, true, false, false, 0.14f, seed + 97);

            SetSurf(b, 0);
            return b.ToMesh("BeachBlackOutcrop_" + variant + "|R");
        }

        static Mesh BuildRealBeachDriftwood(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 69310 + variant * 191;
            var rng = new System.Random(seed);

            // Sun-bleached silvery-grey coastal driftwood logs & forked sea-worn timber (Planks surface, loaded on Beach!).
            Color driftDark = new Color(0.36f, 0.33f, 0.28f);
            Color driftMid  = new Color(0.64f, 0.60f, 0.53f);
            Color driftSun  = new Color(0.76f, 0.73f, 0.66f);

            float len = SceneryNoise.Range(rng, 2.4f, 3.8f);
            float rad = SceneryNoise.Range(rng, 0.16f, 0.24f);
            Vector3 p0 = new Vector3(-len * 0.5f, 0.08f, 0.05f);
            Vector3 p1 = new Vector3(-len * 0.12f, 0.22f, -0.14f);
            Vector3 p2 = new Vector3( len * 0.24f, 0.16f,  0.12f);
            Vector3 p3 = new Vector3( len * 0.52f, 0.24f, -0.06f);

            SetSurf(b, RealLook.Planks, tint: 0.32f, turn: false, shade: 0.16f);
            AddRealWrappedCylinder(b, p0, p1, rad * 1.15f, rad, 6, driftDark, driftMid, false, true, true, 0.14f, seed + 1);
            AddRealWrappedCylinder(b, p1, p2, rad, rad * 0.86f, 6, driftMid, driftSun, false, false, true, 0.14f, seed + 11);
            AddRealWrappedCylinder(b, p2, p3, rad * 0.86f, rad * 0.52f, 6, driftMid, driftSun, true, false, true, 0.16f, seed + 23);

            // Forked bleached driftwood limb & companion smaller washed-up stick
            Vector3 brTip = p1 + new Vector3(0.45f, 0.42f, -0.82f);
            AddRealWrappedCylinder(b, p1, brTip, rad * 0.62f, rad * 0.24f, 5, driftDark, driftSun, true, false, true, 0.14f, seed + 37);
            if (variant != 1)
            {
                AddRealWrappedCylinder(b, new Vector3(-0.65f, 0.06f, 0.58f), new Vector3(0.85f, 0.12f, 0.36f),
                    0.09f, 0.06f, 5, driftDark, driftSun, true, true, true, 0.12f, seed + 53);
            }

            SetSurf(b, 0);
            return b.ToMesh("BeachDriftwood_" + variant + "|R");
        }

        static Mesh BuildRealBeachedRowboat(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Old clinker-planked coastal rowing boat resting tilted on the cove sand with fishing net & coiled rope!
            Quaternion tilt = Quaternion.Euler(variant == 0 ? 4f : -3f, 0f, variant == 0 ? 11f : -13f);
            AddRealRowingBoat(b, new Vector3(0f, 0.18f, 0f), tilt, variant, withNet: true, seed: 69400 + variant * 173);

            // Small coiled mooring rope resting on the sand beside the bow
            SetSurf(b, RealLook.Linen, tint: 0.30f, turn: false, shade: 0.18f);
            AddRealWrappedCylinder(b, new Vector3(0.95f, -0.02f, 1.55f), new Vector3(0.95f, 0.16f, 1.55f),
                0.32f, 0.28f, 8, new Color(0.42f, 0.35f, 0.23f), new Color(0.72f, 0.64f, 0.45f), true, false, false, 0.06f, 69451 + variant);

            SetSurf(b, 0);
            return b.ToMesh("BeachedRowboat_" + variant + "|R");
        }

        static Mesh BuildRealBeachSurfboards(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Two vintage coastal wooden/painted surfboards stuck upright at casual angles in the sand (NO text!).
            Color boardA   = variant == 0 ? new Color(0.24f, 0.56f, 0.64f) : new Color(0.76f, 0.36f, 0.26f);
            Color boardB   = variant == 0 ? new Color(0.84f, 0.71f, 0.34f) : new Color(0.84f, 0.82f, 0.74f);
            Color stripe   = new Color(0.88f, 0.86f, 0.79f);
            Color woodTrim = new Color(0.54f, 0.41f, 0.26f);

            AddSingleSurfboard(b, new Vector3(-0.34f, -0.18f, 0f), Quaternion.Euler(8f, -14f, -11f), 2.25f, 0.32f, boardA, stripe, woodTrim);
            AddSingleSurfboard(b, new Vector3( 0.36f, -0.18f, 0.10f), Quaternion.Euler(-5f, 18f, 14f), 2.02f, 0.30f, boardB, boardA, woodTrim);

            SetSurf(b, 0);
            return b.ToMesh("BeachSurfboards_" + variant + "|R");
        }

        static void AddSingleSurfboard(SceneryMeshBuilder b, Vector3 foot, Quaternion rot, float len, float halfW,
                                       Color mainCol, Color stripeCol, Color finCol)
        {
            // Shaped 6-station surfboard outline (tapered tail -> wide mid -> pointed nose) with center stringer stripe & tail fin!
            float[] ys = { 0.00f, 0.16f, 0.42f, 0.68f, 0.88f, 1.00f };
            float[] ws = { 0.48f, 0.82f, 1.00f, 0.94f, 0.58f, 0.06f };
            float[] ts = { 0.024f, 0.036f, 0.044f, 0.042f, 0.030f, 0.014f };

            SetSurf(b, RealLook.WornPlaster, tint: 0.16f, turn: false, shade: 0.08f);
            Color darkSide = Palette.Darker(mainCol, 0.24f);
            for (int i = 0; i < ys.Length - 1; i++)
            {
                float y0 = ys[i] * len, y1 = ys[i + 1] * len;
                float w0 = ws[i] * halfW, w1 = ws[i + 1] * halfW;
                float t0 = ts[i], t1 = ts[i + 1];

                Vector3 fL0 = foot + rot * new Vector3(-w0, y0,  t0), fR0 = foot + rot * new Vector3(w0, y0,  t0);
                Vector3 fL1 = foot + rot * new Vector3(-w1, y1,  t1), fR1 = foot + rot * new Vector3(w1, y1,  t1);
                Vector3 bL0 = foot + rot * new Vector3(-w0, y0, -t0), bR0 = foot + rot * new Vector3(w0, y0, -t0);
                Vector3 bL1 = foot + rot * new Vector3(-w1, y1, -t1), bR1 = foot + rot * new Vector3(w1, y1, -t1);

                // Front (+Z), Back (-Z), Right (+X), Left (-X)
                b.AddFlatQuad(fR0, fR1, fL1, fL0, mainCol, mainCol, mainCol, mainCol);
                b.AddFlatQuad(bL0, bL1, bR1, bR0, darkSide, darkSide, darkSide, darkSide);
                b.AddFlatQuad(bR0, bR1, fR1, fR0, darkSide, darkSide, mainCol, mainCol);
                b.AddFlatQuad(fL0, fL1, bL1, bL0, mainCol, mainCol, darkSide, darkSide);
            }

            // Center longitudinal stripe on front deck + wooden skeg fin on rear bottom!
            SetSurf(b, RealLook.Planks, tint: 0.24f, turn: true, shade: 0.08f);
            GreenWorldMeshes.AddOrientedBeam(b, foot + rot * new Vector3(0f, len * 0.12f, 0.048f),
                foot + rot * new Vector3(0f, len * 0.88f, 0.036f), halfW * 0.20f, 0.008f, stripeCol, stripeCol, rot * Vector3.forward);
            GreenWorldMeshes.AddOrientedBeam(b, foot + rot * new Vector3(0f, len * 0.18f, -0.04f),
                foot + rot * new Vector3(0f, len * 0.26f, -0.22f), 0.012f, 0.07f, finCol, finCol, rot * Vector3.right);
        }

        static Mesh BuildRealFishingNetRack(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 69610 + variant * 137;
            Color woodDark = new Color(0.28f, 0.22f, 0.16f);
            Color woodSun  = new Color(0.62f, 0.56f, 0.46f);
            Color netCol   = variant == 0 ? new Color(0.22f, 0.26f, 0.23f) : new Color(0.32f, 0.28f, 0.21f);
            Color netDk    = Palette.Darker(netCol, 0.28f);
            Color corkCol  = new Color(0.70f, 0.55f, 0.35f);

            // Rustic driftwood drying frame with twin leaning poles, crossbar & sagging draped fishing net!
            SetSurf(b, RealLook.PalmBark, tint: 0.48f, turn: false, shade: 0.18f);
            AddRealWrappedCylinder(b, new Vector3(-1.35f, -0.25f, -0.10f), new Vector3(-1.26f, 2.05f, 0.04f), 0.08f, 0.065f, 5, woodDark, woodSun, true, false, true, 0.10f, seed + 1);
            AddRealWrappedCylinder(b, new Vector3( 1.35f, -0.25f,  0.08f), new Vector3( 1.28f, 1.98f, -0.04f), 0.08f, 0.065f, 5, woodDark, woodSun, true, false, true, 0.10f, seed + 7);
            AddRealWrappedCylinder(b, new Vector3(-1.62f, 1.88f, 0f), new Vector3(1.62f, 1.84f, 0f), 0.058f, 0.052f, 5, woodDark, woodSun, true, true, true, 0.08f, seed + 13);

            // Draped folded fishing net hanging from the crossbar (subdivided for natural sag & sway!).
            const int cols = 5;
            for (int c = 0; c < cols; c++)
            {
                float u0 = c / (float)cols, u1 = (c + 1) / (float)cols;
                float x0 = Mathf.Lerp(-1.12f, 1.12f, u0), x1 = Mathf.Lerp(-1.12f, 1.12f, u1);
                float botY0 = 0.42f + Mathf.Sin(u0 * Mathf.PI) * 0.22f + (SceneryNoise.Hash(c, seed, 23) - 0.5f) * 0.14f;
                float botY1 = 0.42f + Mathf.Sin(u1 * Mathf.PI) * 0.22f + (SceneryNoise.Hash(c + 1, seed, 23) - 0.5f) * 0.14f;
                float swayZ0 = 0.14f + Mathf.Sin(u0 * Mathf.PI * 2f) * 0.08f;
                float swayZ1 = 0.14f + Mathf.Sin(u1 * Mathf.PI * 2f) * 0.08f;

                SetSurf(b, RealLook.Linen, tint: 0.18f, turn: false, shade: 0.28f);
                b.AddFlatQuad(new Vector3(x0, 1.86f, 0.05f), new Vector3(x0, botY0, swayZ0),
                    new Vector3(x1, botY1, swayZ1), new Vector3(x1, 1.86f, 0.05f), netCol, netDk, netDk, netCol);
                b.AddFlatQuad(new Vector3(x1, 1.86f, -0.05f), new Vector3(x1, botY1, -swayZ1 * 0.8f),
                    new Vector3(x0, botY0, -swayZ0 * 0.8f), new Vector3(x0, 1.86f, -0.05f), netCol, netDk, netDk, netCol);
            }
            // Cork floats tied along bottom hem + wooden crate under the rack
            SetSurf(b, RealLook.Planks, tint: 0.40f, turn: false, shade: 0.14f);
            for (int cf = 0; cf < 4; cf++)
            {
                float fx = Mathf.Lerp(-0.92f, 0.92f, cf / 3f);
                AddRealWrappedCylinder(b, new Vector3(fx, 0.50f, 0.16f), new Vector3(fx, 0.60f, 0.16f), 0.055f, 0.055f, 5, woodDark, corkCol, true, true, false);
            }
            GreenWorldMeshes.AddAxisBox(b, -0.45f, 0.45f, -0.02f, 0.46f, -0.35f, 0.35f, woodDark, woodSun, woodSun);

            SetSurf(b, 0);
            return b.ToMesh("FishingNetRack_" + variant + "|R");
        }

        static Mesh BuildRealSandcastle(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 69050 + variant * 113;
            Color dampSand = new Color(0.68f, 0.58f, 0.40f);
            Color mainSand = new Color(0.82f, 0.73f, 0.52f);
            Color sunSand  = new Color(0.89f, 0.82f, 0.62f);
            Color gateDark = new Color(0.32f, 0.27f, 0.18f);

            // Damp hand-patted BeachSand mound + softly slumped walls & weathered bucket towers.
            SetSurf(b, RealLook.BeachSand, tint: 0.58f, turn: false, shade: 0.16f);
            AddRealWrappedCylinder(b, new Vector3(0f, -0.10f, 0f), new Vector3(0f, 0.20f, 0f),
                1.50f, 1.20f, 9, dampSand, mainSand, true, false, true, 0.08f, seed + 1);
            AddRealWornBlock(b, -0.82f, 0.82f, 0.12f, 0.76f, -0.82f, 0.82f, 0.12f, seed + 11, dampSand, mainSand, sunSand);

            SetSurf(b, RealLook.BeachSand, tint: 0.50f, turn: false, shade: 0.46f);
            b.AddFlatQuad(new Vector3(0.22f, 0.14f, 0.835f), new Vector3(0.22f, 0.56f, 0.835f),
                new Vector3(-0.22f, 0.56f, 0.835f), new Vector3(-0.22f, 0.14f, 0.835f), gateDark, gateDark, gateDark, gateDark);

            SetSurf(b, RealLook.BeachSand, tint: 0.58f, turn: false, shade: 0.12f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 tc = new Vector3(sx * 0.78f, 0.12f, sz * 0.78f);
                    float th = 0.88f + (SceneryNoise.Hash(sx + 2, sz + 2, seed) - 0.5f) * 0.14f;
                    AddRealWrappedCylinder(b, tc, tc + Vector3.up * th, 0.29f, 0.22f, 7, dampSand, mainSand, true, false, true, 0.07f, seed + sx * 19 + sz * 31);
                }
            }
            float keepH = variant == 0 ? 1.42f : 1.24f;
            AddRealWrappedCylinder(b, new Vector3(0f, 0.62f, 0f), new Vector3(0f, keepH, 0f),
                0.44f, 0.33f, 8, dampSand, sunSand, true, false, true, 0.06f, seed + 77);

            SetSurf(b, 0);
            return b.ToMesh("Sandcastle_" + variant + "|R");
        }

        static Mesh BuildRealDuneGrassTuft(int variant)
        {
            // Tall upright dry grey-green coastal dune grass (marram / sea-oats, NO orange-brown CardDryGrass rugs!).
            var b = new SceneryMeshBuilder();
            int seed = 69100 + variant * 193;
            var rng = new System.Random(seed);

            Color tint = variant == 0
                ? new Color(0.62f, 0.72f, 0.58f) // cool dry coastal grey-green
                : (variant == 1 ? new Color(0.68f, 0.75f, 0.61f) : new Color(0.57f, 0.68f, 0.54f));

            Vector3 foot = new Vector3(0f, -0.06f, 0f);
            Vector3 normalCentre = foot - Vector3.up * 8.0f;
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
            float w = SceneryNoise.Range(rng, 0.58f, 0.80f);
            float h = SceneryNoise.Range(rng, 0.82f, 1.22f);

            // 2 crossed upright narrow LongGrass blades (12 verts total, crisp vertical silhouette).
            for (int k = 0; k < 2; k++)
            {
                float a = baseAz + k * (Mathf.PI * 0.5f) + SceneryNoise.Range(rng, -0.18f, 0.18f);
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (w * SceneryNoise.Range(rng, 0.90f, 1.08f));
                Vector3 lean = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (h * SceneryNoise.Range(rng, -0.09f, 0.09f));
                Vector3 up = Vector3.up * (h * SceneryNoise.Range(rng, 0.92f, 1.08f)) + lean;
                b.AddLeafCard(foot, up, side, RealPlants.CardLongGrass, tint, normalCentre, swayFoot: 0f, swayTop: 0.64f, shade: 0.12f, bend: 1);
            }

            return b.ToMesh("DuneGrass_" + variant + "|R");
        }

        static Mesh BuildRealDryUprightGrassTuft(int variant)
        {
            // Sparse upright dry desert grey-green grass blades (replaces low orange-brown dropped-rug tufts on sand!).
            var b = new SceneryMeshBuilder();
            int seed = 69170 + variant * 179;
            var rng = new System.Random(seed);

            Color tint = variant == 0
                ? new Color(0.62f, 0.70f, 0.56f) // dusty dry sage grey-green
                : (variant == 1 ? new Color(0.67f, 0.73f, 0.58f) : new Color(0.58f, 0.66f, 0.53f));

            Vector3 foot = new Vector3(0f, -0.05f, 0f);
            Vector3 normalCentre = foot - Vector3.up * 8.0f;
            float baseAz = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
            float w = SceneryNoise.Range(rng, 0.46f, 0.68f);
            float h = SceneryNoise.Range(rng, 0.64f, 0.96f);

            for (int k = 0; k < 2; k++)
            {
                float a = baseAz + k * (Mathf.PI * 0.5f) + SceneryNoise.Range(rng, -0.20f, 0.20f);
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (w * SceneryNoise.Range(rng, 0.90f, 1.08f));
                Vector3 lean = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (h * SceneryNoise.Range(rng, -0.08f, 0.08f));
                Vector3 up = Vector3.up * (h * SceneryNoise.Range(rng, 0.92f, 1.08f)) + lean;
                int card = (k == 1 && variant == 2) ? RealPlants.CardGrass : RealPlants.CardLongGrass;
                b.AddLeafCard(foot, up, side, card, tint, normalCentre, swayFoot: 0f, swayTop: 0.54f, shade: 0.14f, bend: 1);
            }

            return b.ToMesh("DryUprightTuft_" + variant + "|R");
        }

        static Mesh BuildRealPalmTree(int variant, bool tropicalBeach, bool far)
        {
            // Real coconut & date palms: slightly bent slender continuous trunk with tiny subtle leaf-scar steps
            // (NO thick stacked wedding-cake rings!), shaggy collar of old fibrous leaf bases near the crown,
            // tucked coconuts/dates, 16 gracefully arching green fronds (14..18) + hanging brown dead fronds!
            var b = new SceneryMeshBuilder();
            int seed = (tropicalBeach ? 67250 : 66850) + variant * 521 + (far ? 900 : 0);
            var rng = new System.Random(seed);

            Color barkBase = tropicalBeach ? new Color(0.50f, 0.46f, 0.39f) : new Color(0.46f, 0.37f, 0.26f);
            Color barkMid  = tropicalBeach ? new Color(0.58f, 0.52f, 0.42f) : new Color(0.55f, 0.44f, 0.31f);
            Color barkTop  = tropicalBeach ? new Color(0.42f, 0.33f, 0.23f) : new Color(0.40f, 0.30f, 0.20f);
            Color bootDark = new Color(0.24f, 0.17f, 0.11f);
            Color bootMid  = new Color(0.44f, 0.33f, 0.21f);
            Color nutDark  = tropicalBeach ? new Color(0.24f, 0.15f, 0.08f) : new Color(0.52f, 0.28f, 0.09f);
            Color nutLight = tropicalBeach ? new Color(0.42f, 0.28f, 0.15f) : new Color(0.76f, 0.46f, 0.15f);

            float height = tropicalBeach
                ? (variant == 0 ? 11.4f : (variant == 1 ? 12.6f : (variant == 2 ? 9.8f : 8.8f)))
                : (variant == 0 ? 10.6f : (variant == 1 ? 12.2f : 9.4f));
            // Graceful coastal lean along local +Z (keeps radial grove orientation) + gentle lateral S-bend!
            float leanZ = tropicalBeach
                ? (variant == 0 ? 2.15f : (variant == 1 ? 1.55f : (variant == 2 ? 2.40f : 1.75f)))
                : (variant == 0 ? 1.25f : (variant == 1 ? 0.90f : 1.55f));
            float swayX = SceneryNoise.Range(rng, -0.34f, 0.34f);
            float baseR = tropicalBeach ? 0.37f : 0.42f;
            float topR  = tropicalBeach ? 0.18f : 0.24f;

            // 1. Continuous curved trunk with 15 fine rings (near) / 7 rings (far) and tiny 3% organic growth-scar ripples!
            int rings = far ? 7 : 15;
            int segs  = far ? 5 : 6;
            Vector3 crownPos = Vector3.zero;
            float trunkV = 0f;

            for (int r = 0; r < rings; r++)
            {
                float u0 = r / (float)rings;
                float u1 = (r + 1) / (float)rings;
                float y0 = Mathf.Lerp(-0.55f, height, u0);
                float y1 = Mathf.Lerp(-0.55f, height, u1);

                // Smooth natural arch along +Z with a slight organic lateral S-bend.
                float z0 = Mathf.Pow(u0, 1.12f) * Mathf.Sin(u0 * Mathf.PI * 0.62f) * leanZ;
                float z1 = Mathf.Pow(u1, 1.12f) * Mathf.Sin(u1 * Mathf.PI * 0.62f) * leanZ;
                float x0 = Mathf.Sin(u0 * Mathf.PI * 1.15f) * swayX;
                float x1 = Mathf.Sin(u1 * Mathf.PI * 1.15f) * swayX;

                Vector3 p0 = new Vector3(x0, y0, z0);
                Vector3 p1 = new Vector3(x1, y1, z1);

                // Gentle root flare at base + tiny 2.5% leaf-scar micro-ridge (NO chunky stacked steps!).
                float flare0 = r == 0 ? 1.38f : (r == 1 ? 1.12f : 1.0f);
                float flare1 = r == 0 ? 1.12f : 1.0f;
                float sR0 = Mathf.Lerp(baseR, topR, Mathf.Pow(u0, 0.72f)) * flare0;
                float sR1 = Mathf.Lerp(baseR, topR, Mathf.Pow(u1, 0.72f)) * flare1;

                float rBot = sR0 * (far ? 0.992f : 0.982f);
                float rTop = sR1 * (far ? 1.008f : 1.016f);

                Vector3 axis = p1 - p0;
                float segLen = Mathf.Max(0.05f, axis.magnitude);
                Vector3 tan = axis / segLen;
                Vector3 refAx = Mathf.Abs(tan.x) < 0.9f ? Vector3.right : Vector3.forward;
                Vector3 nrm = Vector3.Cross(refAx, tan).normalized;
                Vector3 bn  = Vector3.Cross(tan, nrm).normalized;

                float rMid = 0.5f * (rBot + rTop);
                float v0 = trunkV;
                float v1 = trunkV + segLen;
                trunkV = v1;

                float ringShade = r == 0 ? 0.24f : (r >= rings - 2 ? 0.26f : 0.06f);
                SetSurf(b, RealLook.PalmBark, tint: 0.56f, turn: false, shade: ringShade);

                Color cBot = u0 < 0.55f ? Color.Lerp(barkBase, barkMid, u0 / 0.55f) : Color.Lerp(barkMid, barkTop, (u0 - 0.55f) / 0.45f);
                Color cTop = u1 < 0.55f ? Color.Lerp(barkBase, barkMid, u1 / 0.55f) : Color.Lerp(barkMid, barkTop, (u1 - 0.55f) / 0.45f);

                var botPts = new Vector3[segs];
                var topPts = new Vector3[segs];
                var dirs   = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float ang = (j / (float)segs) * (Mathf.PI * 2f);
                    Vector3 d = nrm * Mathf.Cos(ang) + bn * Mathf.Sin(ang);
                    dirs[j] = d;
                    botPts[j] = p0 + d * rBot;
                    topPts[j] = p1 + d * rTop;
                }

                float circ = Mathf.PI * 2f * rMid;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float uA = (j / (float)segs) * circ;
                    float uB = ((j + 1) / (float)segs) * circ;
                    b.AddSmoothQuadWithUV(botPts[j], botPts[jNext], topPts[jNext], topPts[j],
                        dirs[j], dirs[jNext], dirs[jNext], dirs[j],
                        cBot, cBot, cTop, cTop,
                        new Vector2(uA, v0), new Vector2(uB, v0), new Vector2(uB, v1), new Vector2(uA, v1));
                }

                crownPos = p1;
            }

            // 2. Fibrous collar of old leaf bases (petiole stubs) tightly layered directly under the crown + coconuts/dates!
            if (!far)
            {
                // Crown heart swelling
                SetSurf(b, RealLook.Thatch, tint: 0.48f, turn: false, shade: 0.34f);
                AddRealWrappedCylinder(b, crownPos - Vector3.up * 0.52f, crownPos + Vector3.up * 0.22f,
                    topR * 1.15f, topR * 1.48f, 6, bootDark, bootMid, true, false, true, 0.06f, seed + 17);

                // 2 staggered whorls of 5 woody/fibrous old leaf-base stubs hugging the upper 0.95 m of the trunk!
                for (int wIdx = 0; wIdx < 2; wIdx++)
                {
                    float wy = -0.34f - wIdx * 0.34f;
                    float wOff = wIdx * 0.62f + variant * 0.4f;
                    SetSurf(b, wIdx == 0 ? RealLook.Thatch : RealLook.PalmBark, tint: 0.50f, turn: false, shade: 0.38f);
                    for (int k = 0; k < 5; k++)
                    {
                        float az = (k / 5f) * (Mathf.PI * 2f) + wOff + SceneryNoise.Range(rng, -0.15f, 0.15f);
                        Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                        Vector3 stubRoot = crownPos + Vector3.up * wy + outDir * (topR * 0.78f);
                        Vector3 stubTip  = stubRoot + outDir * SceneryNoise.Range(rng, 0.24f, 0.36f) + Vector3.up * SceneryNoise.Range(rng, 0.10f, 0.22f);
                        GreenWorldMeshes.AddOrientedBeam(b, stubRoot, stubTip, 0.085f, 0.045f, bootDark, bootMid, Vector3.up);
                    }
                }

                // Tucked cluster of 4 coconuts / date bunches right under the lower green fronds
                SetSurf(b, RealLook.PalmBark, tint: 0.34f, turn: false, shade: 0.26f);
                int nutCount = tropicalBeach ? 4 : 3;
                for (int cIdx = 0; cIdx < nutCount; cIdx++)
                {
                    float a = cIdx * (Mathf.PI * 2f / nutCount) + variant * 0.7f;
                    Vector3 cp = crownPos + new Vector3(Mathf.Cos(a) * (topR * 1.55f), -0.26f, Mathf.Sin(a) * (topR * 1.55f));
                    float nh = tropicalBeach ? 0.26f : 0.44f;
                    float nr = tropicalBeach ? 0.16f : 0.19f;
                    AddRealWrappedCylinder(b, cp - Vector3.up * (nh * 0.55f), cp + Vector3.up * (nh * 0.45f),
                        nr * 0.78f, nr, 6, nutDark, nutLight, true, true, true, 0.05f, seed + 83 + cIdx);
                }
            }

            // 3. Crown with 14..18 gracefully arching green fronds + hanging brown dead fronds!
            SetSurf(b, 0);
            int mainCard = tropicalBeach ? RealPlants.CardFern : RealPlants.CardFeatherLeaves;
            int altCard  = tropicalBeach ? RealPlants.CardFeatherLeaves : RealPlants.CardFern;

            Color greenSun  = tropicalBeach ? new Color(0.84f, 0.94f, 0.72f) : new Color(0.76f, 0.84f, 0.64f);
            Color greenMid  = tropicalBeach ? new Color(0.74f, 0.88f, 0.66f) : new Color(0.68f, 0.77f, 0.58f);
            Color greenDeep = tropicalBeach ? new Color(0.62f, 0.78f, 0.58f) : new Color(0.58f, 0.68f, 0.52f);
            Color brownDead = new Color(0.66f, 0.50f, 0.33f); // weathered dry brown hanging fronds

            if (far)
            {
                // Far palm: 11 arching green fronds + 2 brown hanging fronds.
                for (int f = 0; f < 11; f++)
                {
                    float az = (f / 11f) * (Mathf.PI * 2f) + variant * 0.5f;
                    bool upper = (f & 1) == 0;
                    float len = upper ? SceneryNoise.Range(rng, 2.9f, 3.6f) : SceneryNoise.Range(rng, 3.5f, 4.2f);
                    float pitch = upper ? SceneryNoise.Range(rng, 0.36f, 0.66f) : SceneryNoise.Range(rng, 0.08f, 0.26f);
                    float roll = ((f & 1) == 0 ? 1f : -1f) * 0.24f;
                    AddArchingPalmFrond(b, crownPos + Vector3.up * (upper ? 0.16f : 0.04f), az, len, pitch,
                        width: len * 0.42f, rollRad: roll, card: mainCard, tint: upper ? greenSun : greenMid,
                        shade: upper ? 0.08f : 0.22f, swayTop: 0.68f, bend: 1);
                }
                for (int d = 0; d < 2; d++)
                {
                    float az = d * Mathf.PI + variant * 0.85f + 0.4f;
                    Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                    Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                    Vector3 upVec = (outDir * 0.34f - Vector3.up * 0.94f).normalized * 2.25f;
                    b.AddLeafCard(crownPos - Vector3.up * 0.16f + outDir * 0.14f, upVec, sideDir * 0.78f,
                        RealPlants.CardFeatherLeaves, brownDead, crownPos - Vector3.up * 1.2f, 0.06f, 0.42f, shade: 0.44f, bend: 0);
                }
                return b.ToMesh((tropicalBeach ? "BeachPalmFar_" : "OasisPalmFar_") + variant + "|R");
            }

            // Near palm: 16 arching green fronds (4 upper + 7 mid sweeping + 5 lower drooping, strictly 14..18!)
            // plus 4 weathered dry brown hanging fronds tucked underneath!
            const int upperCount = 4;
            const int midCount   = 7;
            const int lowerCount = 5;
            const int deadCount  = 4;

            for (int f = 0; f < deadCount; f++)
            {
                float az = (f / (float)deadCount) * (Mathf.PI * 2f) + variant * 0.65f + SceneryNoise.Range(rng, -0.24f, 0.24f);
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                float len = SceneryNoise.Range(rng, 2.05f, 2.75f);
                Vector3 dir = (outDir * SceneryNoise.Range(rng, 0.26f, 0.46f) - Vector3.up * 0.90f).normalized;
                b.AddLeafCard(crownPos - Vector3.up * 0.20f + outDir * 0.16f, dir * len,
                    sideDir * SceneryNoise.Range(rng, 0.68f, 0.90f),
                    RealPlants.CardFeatherLeaves, SceneryNoise.JitterColor(brownDead, 0.04f, rng),
                    crownPos - Vector3.up * 1.4f, 0.06f, 0.44f, shade: 0.46f, bend: 1);
            }

            for (int f = 0; f < upperCount; f++)
            {
                float az = (f / (float)upperCount) * (Mathf.PI * 2f) + variant * 0.40f + SceneryNoise.Range(rng, -0.20f, 0.20f);
                float len = SceneryNoise.Range(rng, 2.65f, 3.25f);
                float pitch = SceneryNoise.Range(rng, 0.62f, 0.92f);
                float roll = ((f & 1) == 0 ? 1f : -1f) * SceneryNoise.Range(rng, 0.20f, 0.34f);
                AddArchingPalmFrond(b, crownPos + Vector3.up * 0.22f, az, len, pitch,
                    width: len * 0.36f, rollRad: roll, card: mainCard, tint: SceneryNoise.JitterColor(greenSun, 0.04f, rng),
                    shade: 0.06f, swayTop: 0.80f, bend: 2);
            }

            for (int f = 0; f < midCount; f++)
            {
                float az = (f / (float)midCount) * (Mathf.PI * 2f) + 0.31f + variant * 0.55f + SceneryNoise.Range(rng, -0.15f, 0.15f);
                float len = SceneryNoise.Range(rng, 3.55f, 4.35f);
                float pitch = SceneryNoise.Range(rng, 0.18f, 0.42f);
                float roll = ((f & 1) == 0 ? 1f : -1f) * SceneryNoise.Range(rng, 0.22f, 0.38f);
                int card = (f % 3 == 0) ? altCard : mainCard;
                AddArchingPalmFrond(b, crownPos + Vector3.up * 0.10f, az, len, pitch,
                    width: len * 0.40f, rollRad: roll, card: card, tint: SceneryNoise.JitterColor(greenMid, 0.04f, rng),
                    shade: 0.14f, swayTop: 0.88f, bend: 2);
            }

            for (int f = 0; f < lowerCount; f++)
            {
                float az = (f / (float)lowerCount) * (Mathf.PI * 2f) + 0.58f + variant * 0.25f + SceneryNoise.Range(rng, -0.18f, 0.18f);
                float len = SceneryNoise.Range(rng, 3.30f, 4.05f);
                // Starts slightly above horizontal and bends smoothly DOWNWARD under gravity via AddArchingPalmFrond!
                float pitch = SceneryNoise.Range(rng, 0.04f, 0.16f);
                float roll = ((f & 1) == 0 ? -1f : 1f) * SceneryNoise.Range(rng, 0.20f, 0.36f);
                AddArchingPalmFrond(b, crownPos - Vector3.up * 0.02f, az, len, pitch,
                    width: len * 0.40f, rollRad: roll, card: mainCard, tint: SceneryNoise.JitterColor(greenDeep, 0.04f, rng),
                    shade: 0.28f, swayTop: 0.90f, bend: 2);
            }

            return b.ToMesh((tropicalBeach ? "BeachPalm_" : "OasisPalm_") + variant + "|R");
        }

        static void AddArchingPalmFrond(SceneryMeshBuilder b, Vector3 crownOrigin, float az,
                                        float len, float pitch, float width, float rollRad,
                                        int card, Color tint, float shade, float swayTop, int bend)
        {
            Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
            Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
            Vector3 frondDir = (outDir + Vector3.up * pitch).normalized;
            Vector3 frondUp = Vector3.Cross(sideDir, frondDir).normalized;
            Vector3 rolledSide = (sideDir * Mathf.Cos(rollRad) + frondUp * Mathf.Sin(rollRad)) * width;
            Vector3 foot = crownOrigin + outDir * 0.10f;

            // Place normalCentre behind and slightly below the crown along -outDir so AddLeafCard bends
            // the frond gracefully OUTWARD AND DOWNWARD under gravity while keeping warm sunlit normals!
            Vector3 normalCentre = crownOrigin - outDir * 5.2f - Vector3.up * 1.05f;
            b.AddLeafCard(foot, frondDir * len, rolledSide, card, tint,
                normalCentre, swayFoot: 0.10f, swayTop: swayTop, shade: shade, bend: bend);
        }

        static Mesh BuildRealHalfBuriedStone(int variant, bool isBeach)
        {
            // Half-buried desert sandstone or coastal basalt stones nested into a low wind-drifted sand skirt!
            var b = new SceneryMeshBuilder();
            int seed = (isBeach ? 69210 : 69130) + variant * 173;
            var rng = new System.Random(seed);

            int rockSurf = isBeach ? RealLook.Rock : RealLook.Sandstone;
            int sandSurf = isBeach ? RealLook.BeachSand : RealLook.DuneSand;
            Color rockShd = isBeach ? new Color(0.14f, 0.15f, 0.16f) : new Color(0.56f, 0.44f, 0.29f);
            Color rockMid = isBeach ? new Color(0.28f, 0.29f, 0.30f) : new Color(0.75f, 0.62f, 0.43f);
            Color rockTop = isBeach ? new Color(0.46f, 0.46f, 0.44f) : new Color(0.86f, 0.76f, 0.56f);
            Color sandCol = isBeach ? new Color(0.84f, 0.78f, 0.62f) : new Color(0.86f, 0.75f, 0.52f);
            Color sandShd = Palette.Darker(sandCol, 0.18f);

            // Main flat weathered stone sunk 55% into the sand + 1-2 smaller companion pebbles.
            AddRealFracturedBoulder(b, new Vector3(0f, -0.22f, 0f),
                new Vector3(SceneryNoise.Range(rng, 0.52f, 0.84f), SceneryNoise.Range(rng, 0.28f, 0.44f), SceneryNoise.Range(rng, 0.46f, 0.74f)),
                Quaternion.Euler(SceneryNoise.Range(rng, -10f, 10f), SceneryNoise.Range(rng, 0f, 360f), SceneryNoise.Range(rng, -10f, 10f)),
                subdiv: 0, seed: seed, rockShd, rockMid, rockTop, rockSurf, tint: isBeach ? 0.40f : 0.54f, baseShade: 0.20f);

            int pebbles = 1 + (variant % 2);
            for (int p = 0; p < pebbles; p++)
            {
                float a = p * 2.4f + variant * 1.1f;
                float d = SceneryNoise.Range(rng, 0.52f, 0.92f);
                AddRealFracturedBoulder(b, new Vector3(Mathf.Cos(a) * d, -0.14f, Mathf.Sin(a) * d),
                    new Vector3(SceneryNoise.Range(rng, 0.22f, 0.36f), SceneryNoise.Range(rng, 0.15f, 0.24f), SceneryNoise.Range(rng, 0.20f, 0.34f)),
                    Quaternion.Euler(0f, a * 57f, 0f), 0, seed + 41 + p * 23,
                    rockShd, rockMid, rockTop, rockSurf, tint: isBeach ? 0.40f : 0.54f, baseShade: 0.22f);
            }

            // Tiny wind-banked sand pillow hugging one edge so the stone looks genuinely half-buried!
            SetSurf(b, sandSurf, tint: 0.58f, turn: false, shade: 0.08f);
            AddRealWrappedCylinder(b, new Vector3(0.24f, -0.06f, 0.14f), new Vector3(0.24f, 0.12f, 0.14f),
                0.98f, 0.42f, 7, sandShd, sandCol, true, false, true, 0.12f, seed + 79);

            SetSurf(b, 0);
            return b.ToMesh((isBeach ? "HalfStoneBeach_" : "HalfStoneDunes_") + variant + "|R");
        }

        static Mesh BuildRealSandWindRipples(int variant, bool isBeach)
        {
            // Low subtle wind-sculpted sand ripple patch (4 corrugated crests tapering smoothly into the sand!).
            var b = new SceneryMeshBuilder();
            int seed = (isBeach ? 69280 : 69240) + variant * 137;
            Color sunCol  = isBeach ? new Color(0.88f, 0.83f, 0.67f) : new Color(0.90f, 0.79f, 0.56f);
            Color baseCol = isBeach ? new Color(0.81f, 0.75f, 0.58f) : new Color(0.83f, 0.71f, 0.48f);
            Color shdCol  = isBeach ? new Color(0.68f, 0.61f, 0.46f) : new Color(0.70f, 0.56f, 0.36f);

            const int xSegs = 6;
            const int zSegs = 10;
            float spanX = 2.6f + variant * 0.45f;
            float spanZ = 2.2f + (variant % 2) * 0.55f;

            var pts  = new Vector3[(xSegs + 1) * (zSegs + 1)];
            var cols = new Color[(xSegs + 1) * (zSegs + 1)];
            for (int ix = 0; ix <= xSegs; ix++)
            {
                float ux = ix / (float)xSegs;
                float envX = Mathf.Sin(ux * Mathf.PI);
                float x = (ux - 0.5f) * spanX;
                for (int iz = 0; iz <= zSegs; iz++)
                {
                    float uz = iz / (float)zSegs;
                    float envZ = Mathf.Sin(uz * Mathf.PI);
                    float env = envX * envZ;
                    float z = (uz - 0.5f) * spanZ;
                    float phase = uz * Mathf.PI * 6f + Mathf.Sin(ux * Mathf.PI * 2f + variant) * 0.65f;
                    float wave = Mathf.Sin(phase);
                    float y = env < 0.02f ? -0.025f : (0.012f + (0.048f + 0.036f * wave) * env);
                    int idx = ix * (zSegs + 1) + iz;
                    pts[idx] = new Vector3(x, y, z);
                    cols[idx] = wave > 0.25f ? sunCol : (wave < -0.25f ? shdCol : baseCol);
                }
            }

            SetSurf(b, isBeach ? RealLook.BeachSand : RealLook.DuneSand, tint: 0.60f, turn: false, shade: 0.06f);
            for (int ix = 0; ix < xSegs; ix++)
            {
                for (int iz = 0; iz < zSegs; iz++)
                {
                    int p00 = ix * (zSegs + 1) + iz;
                    int p01 = p00 + 1;
                    int p10 = (ix + 1) * (zSegs + 1) + iz;
                    int p11 = p10 + 1;
                    b.AddFlatQuad(pts[p00], pts[p01], pts[p11], pts[p10],
                        cols[p00], cols[p01], cols[p11], cols[p10], normalUpBias: 0.30f);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh((isBeach ? "WindRipplesBeach_" : "WindRipplesDunes_") + variant + "|R");
        }

        static Mesh BuildRealBeachShellCluster(int variant)
        {
            // Scattered small pale ivory/blush coastal shells & smooth pebbles resting naturally in BeachSand.
            var b = new SceneryMeshBuilder();
            int seed = 69510 + variant * 131;
            var rng = new System.Random(seed);

            Color shellCream = new Color(0.90f, 0.86f, 0.77f);
            Color shellBlush = new Color(0.84f, 0.72f, 0.65f);
            Color shellDark  = new Color(0.56f, 0.50f, 0.44f);
            Color pebbleDk   = new Color(0.28f, 0.29f, 0.30f);
            Color pebbleLt   = new Color(0.54f, 0.53f, 0.49f);

            int count = 6 + (variant % 3);
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.4f, 0.4f);
                float d = i == 0 ? 0.12f : SceneryNoise.Range(rng, 0.28f, 1.15f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * d, 0.015f, Mathf.Sin(a) * d);
                float yaw = SceneryNoise.Range(rng, 0f, 360f);
                Quaternion rot = Quaternion.Euler(SceneryNoise.Range(rng, -12f, 12f), yaw, SceneryNoise.Range(rng, -12f, 12f));

                if (i % 3 == 2)
                {
                    // Smooth wave-worn beach pebble
                    AddRealFracturedBoulder(b, pos - Vector3.up * 0.04f,
                        new Vector3(SceneryNoise.Range(rng, 0.11f, 0.18f), SceneryNoise.Range(rng, 0.06f, 0.10f), SceneryNoise.Range(rng, 0.09f, 0.16f)),
                        rot, 0, seed + i * 19, pebbleDk, pebbleLt, pebbleLt, RealLook.Rock, tint: 0.40f, baseShade: 0.18f);
                }
                else
                {
                    // Tiny scalloped bivalve / conch shell (4-sided curved shell cap, 4 tris)
                    float r = SceneryNoise.Range(rng, 0.08f, 0.15f);
                    float h = r * SceneryNoise.Range(rng, 0.36f, 0.58f);
                    Color sc = (i & 1) == 0 ? shellCream : shellBlush;
                    SetSurf(b, RealLook.WornPlaster, tint: 0.24f, turn: false, shade: 0.08f);
                    Vector3 apex = pos + rot * new Vector3(0f, h, 0f);
                    Vector3 c0 = pos + rot * new Vector3(-r, 0f, -r * 0.75f);
                    Vector3 c1 = pos + rot * new Vector3(-r * 0.85f, 0f, r);
                    Vector3 c2 = pos + rot * new Vector3( r * 0.85f, 0f, r);
                    Vector3 c3 = pos + rot * new Vector3( r, 0f, -r * 0.75f);
                    b.AddFlatTriangle(apex, c0, c1, sc, shellDark, sc);
                    b.AddFlatTriangle(apex, c1, c2, sc, sc, sc);
                    b.AddFlatTriangle(apex, c2, c3, sc, sc, shellDark);
                    b.AddFlatTriangle(apex, c3, c0, sc, shellDark, shellDark);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("BeachShells_" + variant + "|R");
        }

        static Mesh BuildRealBeachSeaweedLine(int variant)
        {
            // Sinuous high-tide coastal wrack line: dark olive-brown kelp strands, damp sand rim & scattered shells!
            var b = new SceneryMeshBuilder();
            int seed = 69560 + variant * 149;
            var rng = new System.Random(seed);

            Color kelpDark  = new Color(0.16f, 0.17f, 0.09f);
            Color kelpMid   = new Color(0.28f, 0.27f, 0.13f);
            Color kelpDry   = new Color(0.39f, 0.33f, 0.18f);
            Color dampSand  = new Color(0.58f, 0.52f, 0.39f);
            Color shellCol  = new Color(0.88f, 0.84f, 0.75f);

            const int segs = 12;
            float totalLen = 6.8f + variant * 1.1f;
            float curveAmp = 0.65f + (variant % 2) * 0.35f;

            var spine = new Vector3[segs + 1];
            var rights = new Vector3[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float z = (u - 0.5f) * totalLen;
                float x = Mathf.Sin(u * Mathf.PI * 2f + variant * 1.1f) * curveAmp * Mathf.Sin(u * Mathf.PI);
                spine[i] = new Vector3(x, 0.02f, z);
            }
            for (int i = 0; i <= segs; i++)
            {
                Vector3 fwd = spine[Mathf.Min(segs, i + 1)] - spine[Mathf.Max(0, i - 1)];
                fwd.y = 0f;
                fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
                rights[i] = Vector3.Cross(Vector3.up, fwd).normalized;
            }

            // 1. Subtle damp darkened tide-mark sand ribbon under the seaweed wrack.
            SetSurf(b, RealLook.BeachSand, tint: 0.52f, turn: false, shade: 0.28f);
            for (int i = 0; i < segs; i++)
            {
                float u0 = i / (float)segs, u1 = (i + 1) / (float)segs;
                float w0 = 0.55f * Mathf.Sin(u0 * Mathf.PI) + 0.12f;
                float w1 = 0.55f * Mathf.Sin(u1 * Mathf.PI) + 0.12f;
                Vector3 l0 = spine[i] - rights[i] * w0 - Vector3.up * 0.01f;
                Vector3 r0 = spine[i] + rights[i] * w0 - Vector3.up * 0.01f;
                Vector3 l1 = spine[i + 1] - rights[i + 1] * w1 - Vector3.up * 0.01f;
                Vector3 r1 = spine[i + 1] + rights[i + 1] * w1 - Vector3.up * 0.01f;
                b.AddFlatQuad(l0, l1, r1, r0, dampSand, dampSand, dampSand, dampSand, normalUpBias: 0.5f);
            }

            // 2. Tangled irregular dark olive-brown kelp clumps + fibrous seaweed strands along the spine!
            for (int i = 0; i < segs; i++)
            {
                float u = (i + 0.5f) / segs;
                float env = Mathf.Sin(u * Mathf.PI);
                if (env < 0.15f) continue;

                Vector3 p0 = spine[i] + rights[i] * SceneryNoise.Range(rng, -0.18f, 0.18f);
                Vector3 p1 = spine[i + 1] + rights[i + 1] * SceneryNoise.Range(rng, -0.18f, 0.18f);
                float rad = SceneryNoise.Range(rng, 0.045f, 0.095f) * (0.6f + 0.6f * env);
                Color kc = (i % 3 == 0) ? kelpDry : ((i & 1) == 0 ? kelpMid : kelpDark);

                SetSurf(b, (i & 1) == 0 ? RealLook.Thatch : RealLook.MossyRock, tint: 0.34f, turn: false, shade: 0.34f);
                GreenWorldMeshes.AddOrientedBeam(b, p0 + Vector3.up * (rad * 0.45f), p1 + Vector3.up * (rad * 0.45f),
                    rad * 2.2f, rad * 0.65f, kelpDark, kc, Vector3.up);

                // Side kelp tendrils & tiny pale shell caught in the seaweed line
                if ((i & 1) == 0)
                {
                    float sideS = (i % 4 == 0) ? 1f : -1f;
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Vector3 tip = mid + rights[i] * (sideS * SceneryNoise.Range(rng, 0.25f, 0.52f)) + Vector3.forward * SceneryNoise.Range(rng, -0.25f, 0.25f);
                    GreenWorldMeshes.AddOrientedBeam(b, mid + Vector3.up * 0.025f, tip + Vector3.up * 0.015f,
                        0.08f, 0.022f, kelpDark, kelpMid, Vector3.up);

                    // Tiny trapped white shell
                    SetSurf(b, RealLook.WornPlaster, tint: 0.20f, turn: false, shade: 0.10f);
                    Vector3 sh = mid - rights[i] * (sideS * 0.24f) + Vector3.up * 0.025f;
                    b.AddFlatTriangle(sh + Vector3.up * 0.055f, sh + new Vector3(-0.08f, 0f, -0.06f), sh + new Vector3(-0.08f, 0f, 0.08f), shellCol, shellCol, shellCol);
                    b.AddFlatTriangle(sh + Vector3.up * 0.055f, sh + new Vector3(-0.08f, 0f,  0.08f), sh + new Vector3( 0.08f, 0f, 0.08f), shellCol, shellCol, shellCol);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("BeachSeaweed_" + variant + "|R");
        }

        static Mesh BuildRealBeachFootprintTrail(int variant)
        {
            // Curved 6 m trail of staggered shallow pressed footprints with darkened hollow & pale sand rim!
            var b = new SceneryMeshBuilder();
            int seed = 69640 + variant * 113;
            var rng = new System.Random(seed);

            Color hollowCol = new Color(0.56f, 0.50f, 0.37f); // shaded pressed footprint bottom
            Color rimCol    = new Color(0.88f, 0.83f, 0.67f); // bright kicked-up sand rim
            Color blendCol  = new Color(0.80f, 0.74f, 0.58f);

            const int steps = 11;
            float stride = 0.62f;
            float curve = variant == 0 ? 0.18f : (variant == 1 ? -0.22f : 0.12f);

            for (int s = 0; s < steps; s++)
            {
                float u = s / (float)(steps - 1);
                float z = (u - 0.5f) * (steps * stride);
                float xCenter = Mathf.Sin(u * Mathf.PI) * curve * 2.2f;
                float side = (s & 1) == 0 ? -0.15f : 0.15f;
                float yaw = Mathf.Atan2(Mathf.Cos(u * Mathf.PI) * curve * 2.2f * Mathf.PI, steps * stride) * Mathf.Rad2Deg
                          + side * 42f + SceneryNoise.Range(rng, -5f, 5f);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                Vector3 c = new Vector3(xCenter + side, 0.022f, z);

                // Outer pale pushed-up sand lip + inner darkened pressed footprint oval (8 tris per print)
                float rxOut = 0.125f, rzOut = 0.22f;
                float rxIn  = 0.075f, rzIn  = 0.145f;

                Vector3 oL = c + rot * new Vector3(-rxOut, 0.012f,  0.00f);
                Vector3 oR = c + rot * new Vector3( rxOut, 0.012f,  0.00f);
                Vector3 oF = c + rot * new Vector3( 0.00f, 0.016f,  rzOut);
                Vector3 oB = c + rot * new Vector3( 0.00f, 0.018f, -rzOut);

                Vector3 iL = c + rot * new Vector3(-rxIn, -0.006f,  0.00f);
                Vector3 iR = c + rot * new Vector3( rxIn, -0.006f,  0.00f);
                Vector3 iF = c + rot * new Vector3( 0.00f, -0.006f,  rzIn);
                Vector3 iB = c + rot * new Vector3( 0.00f, -0.006f, -rzIn);

                SetSurf(b, RealLook.BeachSand, tint: 0.54f, turn: false, shade: 0.36f);
                b.AddFlatQuad(iB, iL, iF, iR, hollowCol, hollowCol, hollowCol, hollowCol, normalUpBias: 0.4f);

                SetSurf(b, RealLook.BeachSand, tint: 0.60f, turn: false, shade: 0.04f);
                b.AddFlatQuad(oB, oL, iL, iB, rimCol, blendCol, hollowCol, hollowCol, normalUpBias: 0.25f);
                b.AddFlatQuad(oL, oF, iF, iL, blendCol, rimCol, hollowCol, hollowCol, normalUpBias: 0.25f);
                b.AddFlatQuad(oF, oR, iR, iF, rimCol, blendCol, hollowCol, hollowCol, normalUpBias: 0.25f);
                b.AddFlatQuad(oR, oB, iB, iR, blendCol, rimCol, hollowCol, hollowCol, normalUpBias: 0.25f);
            }

            SetSurf(b, 0);
            return b.ToMesh("BeachFootprints_" + variant + "|R");
        }

        static Mesh BuildRealBeachTyreTrackStrip(int variant)
        {
            // Curving 10 m pair of parallel pressed sand tyre tracks (1.42 m gauge) with dark ruts & pale raised sand berms!
            var b = new SceneryMeshBuilder();
            Color rutDark = new Color(0.55f, 0.49f, 0.37f);
            Color rutMid  = new Color(0.66f, 0.60f, 0.46f);
            Color bermSun = new Color(0.88f, 0.83f, 0.67f);
            Color edgeCol = new Color(0.80f, 0.74f, 0.58f);

            const int segs = 10;
            float len = 9.5f + variant * 1.8f;
            float curve = variant == 0 ? 0.95f : -1.15f;
            const float halfGauge = 0.71f;

            var spine = new Vector3[segs + 1];
            var right = new Vector3[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float z = (u - 0.5f) * len;
                float x = Mathf.Sin(u * Mathf.PI) * curve;
                spine[i] = new Vector3(x, 0.02f, z);
            }
            for (int i = 0; i <= segs; i++)
            {
                Vector3 fwd = spine[Mathf.Min(segs, i + 1)] - spine[Mathf.Max(0, i - 1)];
                fwd.y = 0f;
                fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
                right[i] = Vector3.Cross(Vector3.up, fwd).normalized;
            }

            // Cross-section across each tyre rut: outer-toe -> outer-berm -> rut-left -> rut-right -> inner-berm -> inner-toe.
            float[] profX = { -0.34f, -0.21f, -0.14f,  0.14f,  0.21f,  0.34f };
            float[] profY = { -0.015f, 0.042f, 0.004f, 0.004f, 0.042f, -0.015f };

            for (int wheel = -1; wheel <= 1; wheel += 2)
            {
                for (int i = 0; i < segs; i++)
                {
                    float u0 = i / (float)segs;
                    float u1 = (i + 1) / (float)segs;
                    float env0 = Mathf.Sin(u0 * Mathf.PI);
                    float env1 = Mathf.Sin(u1 * Mathf.PI);
                    float tread = ((i & 1) == 0) ? 0f : 0.06f;

                    for (int p = 0; p < profX.Length - 1; p++)
                    {
                        bool isRut = p == 2;
                        bool isBermSlope = p == 1 || p == 3;
                        SetSurf(b, RealLook.BeachSand, tint: isRut ? 0.52f : 0.60f, turn: false, shade: isRut ? (0.34f + tread) : 0.06f);

                        float offA = wheel * halfGauge + profX[p];
                        float offB = wheel * halfGauge + profX[p + 1];
                        Vector3 a0 = spine[i]     + right[i]     * offA + Vector3.up * (profY[p]     * (0.25f + 0.75f * env0));
                        Vector3 b0 = spine[i]     + right[i]     * offB + Vector3.up * (profY[p + 1] * (0.25f + 0.75f * env0));
                        Vector3 a1 = spine[i + 1] + right[i + 1] * offA + Vector3.up * (profY[p]     * (0.25f + 0.75f * env1));
                        Vector3 b1 = spine[i + 1] + right[i + 1] * offB + Vector3.up * (profY[p + 1] * (0.25f + 0.75f * env1));

                        Color cA = isRut ? rutDark : (p == 0 ? edgeCol : (p == 1 ? bermSun : (p == 3 ? rutMid : bermSun)));
                        Color cB = isRut ? rutDark : (p == 0 ? bermSun : (p == 1 ? rutMid  : (p == 3 ? bermSun : edgeCol)));
                        b.AddFlatQuad(a0, a1, b1, b0, cA, cA, cB, cB, normalUpBias: isBermSlope ? 0.25f : 0.45f);
                    }
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("BeachTyreTracks_" + variant + "|R");
        }

        static Mesh BuildRealBeachPicketBay(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 69710 + variant * 107;
            Color whiteSun = new Color(0.83f, 0.82f, 0.78f); // salt-weathered faded coastal whitewash
            Color whiteMid = new Color(0.71f, 0.71f, 0.67f);
            Color sandAO   = new Color(0.58f, 0.51f, 0.39f);
            Color ironRust = new Color(0.32f, 0.20f, 0.14f);

            // Slightly crooked weathered timber fence post + twin horizontal rails
            SetSurf(b, RealLook.Planks, tint: 0.34f, turn: true, shade: 0.16f);
            float postLeanX = (SceneryNoise.Hash(variant, seed, 5) - 0.5f) * 0.05f;
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, -0.35f, 0f), new Vector3(postLeanX, 1.24f, 0f), 0.088f, 0.088f, sandAO, whiteSun, Vector3.right);

            SetSurf(b, RealLook.Planks, tint: 0.36f, turn: false, shade: 0.12f);
            GreenWorldMeshes.AddAxisBox(b, -0.03f, 0.03f, 0.34f, 0.44f, 0f, BeachFenceBayLength, sandAO, whiteMid, whiteSun);
            GreenWorldMeshes.AddAxisBox(b, -0.03f, 0.03f, 0.84f, 0.94f, 0f, BeachFenceBayLength, sandAO, whiteMid, whiteSun);

            // Individual weathered wooden pickets with varied heights, slight tilt & sandy bottom shade!
            const int pickets = 9;
            float step = BeachFenceBayLength / pickets;
            for (int i = 0; i < pickets; i++)
            {
                float pz = (i + 0.5f) * step + (SceneryNoise.Hash(i, seed, 11) - 0.5f) * 0.025f;
                float h = 1.06f + (SceneryNoise.Hash(i, seed, 19) - 0.5f) * 0.11f;
                float bw = 0.076f + (SceneryNoise.Hash(i, seed, 23) - 0.5f) * 0.012f;
                Color face = (i % 3 == 0) ? whiteSun : whiteMid;

                SetSurf(b, RealLook.Planks, tint: 0.34f, turn: true, shade: 0.14f);
                GreenWorldMeshes.AddAxisBox(b, 0.02f, 0.072f, -0.05f, h - 0.06f, pz - bw, pz + bw, sandAO, face, whiteSun);
                // Pointed weathered picket tip bevel
                b.AddFlatTriangle(new Vector3(0.072f, h - 0.06f, pz - bw), new Vector3(0.046f, h + 0.03f, pz),
                    new Vector3(0.072f, h - 0.06f, pz + bw), face, whiteSun, face);
                b.AddFlatTriangle(new Vector3(0.020f, h - 0.06f, pz + bw), new Vector3(0.046f, h + 0.03f, pz),
                    new Vector3(0.020f, h - 0.06f, pz - bw), sandAO, whiteMid, sandAO);
            }

            // Tiny rusted iron nail plates where rails meet main post
            SetSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -0.05f, 0.05f, 0.85f, 0.93f, -0.06f, 0.06f, ironRust, ironRust, ironRust);

            SetSurf(b, 0);
            return b.ToMesh("BeachPicket_" + variant + "|R");
        }

        static Mesh BuildRealBeachRopeFenceBay(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 69830 + variant * 131;
            Color postDark = new Color(0.32f, 0.27f, 0.21f);
            Color postMid  = new Color(0.58f, 0.52f, 0.42f);
            Color postTop  = new Color(0.72f, 0.67f, 0.57f);
            Color ropeDark = new Color(0.42f, 0.35f, 0.23f);
            Color ropeSun  = new Color(0.74f, 0.66f, 0.47f);
            Color ironRust = new Color(0.30f, 0.19f, 0.14f);

            float h0 = 1.22f + (variant == 1 ? 0.07f : -0.04f);
            float h1 = 1.18f + (variant == 2 ? 0.06f : -0.03f);
            float midZ = BeachFenceBayLength * 0.5f;
            float lean0 = (SceneryNoise.Hash(variant, seed, 7) - 0.5f) * 0.08f;
            float lean1 = (SceneryNoise.Hash(variant, seed, 17) - 0.5f) * 0.08f;

            // Rough gnarled bleached driftwood coastal posts with wrapped PalmBark UVs & iron rope rings!
            SetSurf(b, RealLook.PalmBark, tint: 0.48f, turn: false, shade: 0.18f);
            AddRealWrappedCylinder(b, new Vector3(0f, -0.40f, 0f), new Vector3(lean0, h0, 0f), 0.125f, 0.105f, 6, postDark, postTop, true, false, true, 0.10f, seed + 3);
            AddRealWrappedCylinder(b, new Vector3(0f, -0.40f, midZ), new Vector3(lean1, h1, midZ), 0.120f, 0.100f, 6, postDark, postTop, true, false, true, 0.10f, seed + 19);

            // Rusted iron eye-bands + wrapped hemp knot coils on both posts
            float[] ropeYs = { 0.96f, 0.50f };
            for (int r = 0; r < ropeYs.Length; r++)
            {
                float ry = ropeYs[r];
                float lx0 = lean0 * (ry / h0);
                float lx1 = lean1 * (ry / h1);

                SetSurf(b, RealLook.RustMetal, tint: 0.55f, turn: false, shade: 0.22f);
                AddRealWrappedCylinder(b, new Vector3(lx0, ry - 0.04f, 0f), new Vector3(lx0, ry + 0.04f, 0f), 0.132f, 0.132f, 6, ironRust, ironRust, false, false, false);
                AddRealWrappedCylinder(b, new Vector3(lx1, ry - 0.04f, midZ), new Vector3(lx1, ry + 0.04f, midZ), 0.128f, 0.128f, 6, ironRust, ironRust, false, false, false);

                // Smooth 5-segment sagging twisted hemp ropes (Linen surface)!
                SetSurf(b, RealLook.Linen, tint: 0.28f, turn: false, shade: 0.10f);
                AddRealSagRope(b, new Vector3(lx0, ry, 0f), new Vector3(lx1, ry, midZ), sag: 0.22f, radius: 0.044f, segs: 5, ropeDark, ropeSun);
                AddRealSagRope(b, new Vector3(lx1, ry, midZ), new Vector3(lx0, ry, BeachFenceBayLength), sag: 0.22f, radius: 0.044f, segs: 5, ropeDark, ropeSun);
            }

            SetSurf(b, 0);
            return b.ToMesh("BeachRopeFence_" + variant + "|R");
        }

        // =====================================================================================
        //  7. REAL WATER & COASTAL SEA MESH BUILDERS (CRWater vertex colors: R=depth, G=foam)
        // =====================================================================================

        static Mesh BuildRealBasinWaterMesh(BiomeWorldLayout.BasinSite site, int seed)
        {
            // Subdivided 3-ring oasis water disc with CRWater vertex colors: R = depth, G = shore foam, A = 0 calm.
            const int rings = 3;
            const int segs = 24;
            float rx = site.RadiusX * 1.28f;
            float rz = site.RadiusZ * 1.28f;
            float cosY = Mathf.Cos(site.YawRad);
            float sinY = Mathf.Sin(site.YawRad);

            int vCount = 1 + rings * segs;
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var cols  = new Color[vCount];
            var uvs   = new Vector2[vCount];
            var tris  = new int[segs * 3 + (rings - 1) * segs * 6];

            verts[0] = new Vector3(site.Center.x, site.SurfaceY, site.Center.z);
            norms[0] = Vector3.up;
            cols[0]  = new Color(0.88f, 0.0f, 0.0f, 0.0f);
            uvs[0]   = new Vector2(0.5f, 0.5f);

            float[] rFracs = { 0.44f, 0.78f, 1.00f };
            float[] depths = { 0.62f, 0.22f, 0.02f };
            float[] foams  = { 0.00f, 0.14f, 0.52f };

            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float ang = (j / (float)segs) * (Mathf.PI * 2f);
                    float wobble = 0.11f * Mathf.Sin(ang * 3f + seed * 0.37f)
                                 + 0.065f * Mathf.Cos(ang * 5f - seed * 0.23f);
                    float rf = rFracs[r] * (1f + wobble);
                    float lx = Mathf.Cos(ang) * rx * rf;
                    float lz = Mathf.Sin(ang) * rz * rf;
                    float wx = site.Center.x + lx * cosY - lz * sinY;
                    float wz = site.Center.z + lx * sinY + lz * cosY;

                    int idx = 1 + r * segs + j;
                    verts[idx] = new Vector3(wx, site.SurfaceY, wz);
                    norms[idx] = Vector3.up;
                    cols[idx]  = new Color(depths[r], foams[r], 0f, 0f);
                    uvs[idx]   = new Vector2(0.5f + Mathf.Cos(ang) * 0.5f * rFracs[r], 0.5f + Mathf.Sin(ang) * 0.5f * rFracs[r]);
                }
            }

            int t = 0;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[t++] = 0;
                tris[t++] = 1 + jNext;
                tris[t++] = 1 + j;
            }
            for (int r = 0; r < rings - 1; r++)
            {
                int r0 = 1 + r * segs;
                int r1 = 1 + (r + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    int a = r0 + j, bPt = r0 + jNext, c = r1 + j, d = r1 + jNext;
                    tris[t++] = a; tris[t++] = bPt; tris[t++] = d;
                    tris[t++] = a; tris[t++] = d;   tris[t++] = c;
                }
            }

            var mesh = new Mesh { name = "BasinWater_R" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildRealOasisShoreDetailsMesh(BiomeWorldLayout.BasinSite oasis, int seed)
        {
            // Wet darkened sandy oasis margin (SandyGround photo surface) replacing cartoon aqua ribbons.
            var b = new SceneryMeshBuilder();
            Color wetSand  = new Color(0.52f, 0.43f, 0.30f);
            Color dampSand = new Color(0.72f, 0.60f, 0.41f);

            const int segs = 24;
            float cosY = Mathf.Cos(oasis.YawRad);
            float sinY = Mathf.Sin(oasis.YawRad);
            float y = oasis.SurfaceY + 0.018f;

            SetSurf(b, RealLook.SandyGround, tint: 0.58f, turn: false, shade: 0.34f);
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                float w0 = 1f + 0.11f * Mathf.Sin(a0 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a0 * 5f - seed * 0.23f);
                float w1 = 1f + 0.11f * Mathf.Sin(a1 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a1 * 5f - seed * 0.23f);

                Vector3 in0  = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a0) * oasis.RadiusX * 0.94f * w0, Mathf.Sin(a0) * oasis.RadiusZ * 0.94f * w0, y);
                Vector3 out0 = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a0) * oasis.RadiusX * 1.14f * w0, Mathf.Sin(a0) * oasis.RadiusZ * 1.14f * w0, y + 0.04f);
                Vector3 in1  = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a1) * oasis.RadiusX * 0.94f * w1, Mathf.Sin(a1) * oasis.RadiusZ * 0.94f * w1, y);
                Vector3 out1 = BasinPoint(oasis, cosY, sinY, Mathf.Cos(a1) * oasis.RadiusX * 1.14f * w1, Mathf.Sin(a1) * oasis.RadiusZ * 1.14f * w1, y + 0.04f);
                b.AddFlatQuad(in0, in1, out1, out0, wetSand, wetSand, dampSand, dampSand);
            }

            SetSurf(b, 0);
            return b.ToMesh("OasisShoreDetails_R");
        }

        /// <summary>
        /// Real coastal sea mesh for Palm Cove (Beach) using <c>CartoonRacer/Water</c>:
        /// denser inner coastal grid (~8 m spacing) for smooth depth gradients (shallow clear turquoise
        /// over sand -> deep sapphire-teal offshore) and animated broken white shoreline/headland foam
        /// in vertex colours (R = depth, G = shore foam, B = 0, A = 0 calm), stitched cleanly to a
        /// wide ocean skirt extending 580 m to the horizon.
        /// </summary>
        public static Mesh BuildRealBeachSeaMesh(TrackField field, BiomeWorldLayout.BeachLayoutData layout)
        {
            Vector3 mid = field.TrackMid;
            float innerHX = (field.TrackMax.x - field.TrackMin.x) * 0.5f + 135f;
            float innerHZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f + 135f;
            float outerHX = (field.TrackMax.x - field.TrackMin.x) * 0.5f + 580f;
            float outerHZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f + 580f;
            float seaY = layout.SeaY;

            // Adaptive non-uniform grid: 56 inner coastal subdivisions + 4 outer ocean margin bands each side = 64x64!
            const int innerSegs = 56;
            const int marginSegs = 4;
            int totalSegs = innerSegs + marginSegs * 2;
            int sideVerts = totalSegs + 1;

            var xs = new float[sideVerts];
            var zs = new float[sideVerts];
            for (int i = 0; i < sideVerts; i++)
            {
                xs[i] = EvalSeaAxisCoord(i, marginSegs, innerSegs, mid.x, innerHX, outerHX);
                zs[i] = EvalSeaAxisCoord(i, marginSegs, innerSegs, mid.z, innerHZ, outerHZ);
            }

            int vCount = sideVerts * sideVerts;
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var cols  = new Color[vCount];
            var uvs   = new Vector2[vCount];
            var tris  = new int[totalSegs * totalSegs * 6];

            for (int iz = 0; iz < sideVerts; iz++)
            {
                float z = zs[iz];
                for (int ix = 0; ix < sideVerts; ix++)
                {
                    float x = xs[ix];
                    int idx = iz * sideVerts + ix;
                    verts[idx] = new Vector3(x, seaY, z);
                    norms[idx] = Vector3.up;
                    uvs[idx]   = new Vector2((x - mid.x) * 0.02f, (z - mid.z) * 0.02f);

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(x, z, out dist, out baseY, out nearWp);
                    float seaD = BiomeWorldLayout.SampleBeachSeaDepthMeters(layout, field, x, z, dist, nearWp);

                    float depth01;
                    float foam01;
                    if (seaD <= -1.2f)
                    {
                        // Under dry island sand: keep shallow & foamy near wet shoreline transition.
                        depth01 = 0.0f;
                        foam01  = SceneryNoise.SmoothStep(-5.5f, -0.4f, seaD) * 0.92f;
                    }
                    else
                    {
                        float swirl = (SceneryNoise.Fbm2D(x * 0.018f, z * 0.018f, 2, layout.Seed + 37) - 0.5f) * 0.14f;
                        depth01 = Mathf.Clamp01(SceneryNoise.SmoothStep(0.0f, 52.0f, seaD) + swirl * SceneryNoise.SmoothStep(2.0f, 18.0f, seaD));
                        // Crisp breaking shore foam along wet waterline + soft outer surf band around ~10 m offshore!
                        float shoreBand = 1.0f - SceneryNoise.SmoothStep(0.0f, 7.5f, seaD);
                        float outerWave = Mathf.Exp(-Mathf.Pow((seaD - 11.5f) / 3.4f, 2f)) * 0.46f;
                        foam01 = Mathf.Clamp01(Mathf.Max(shoreBand * 0.94f, outerWave));
                    }

                    // Sheltered turquoise infield lagoon gets clear shallow emerald edge + delicate shoreline foam!
                    if (layout.HasLagoon)
                    {
                        float lagD = BiomeWorldLayout.SampleBasinSignedDepthMeters(layout.Lagoon, x, z, layout.Seed + 419);
                        if (lagD > -4.0f)
                        {
                            float lagDepth = Mathf.Clamp01(SceneryNoise.SmoothStep(0.0f, 22.0f, lagD)) * 0.52f;
                            float lagFoam = (1.0f - SceneryNoise.SmoothStep(0.0f, 4.2f, Mathf.Abs(lagD))) * 0.72f;
                            if (lagD > -0.5f)
                            {
                                depth01 = lagDepth;
                                foam01  = Mathf.Max(foam01, lagFoam);
                            }
                        }
                    }

                    cols[idx] = new Color(depth01, foam01, 0f, 0f);
                }
            }

            int t = 0;
            for (int iz = 0; iz < totalSegs; iz++)
            {
                int r0 = iz * sideVerts;
                int r1 = r0 + sideVerts;
                for (int ix = 0; ix < totalSegs; ix++)
                {
                    int p00 = r0 + ix;
                    int p10 = p00 + 1;
                    int p01 = r1 + ix;
                    int p11 = p01 + 1;
                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }

            var mesh = new Mesh { name = "BeachSeaPlane_R" };
            mesh.indexFormat = vCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        static float EvalSeaAxisCoord(int idx, int marginSegs, int innerSegs, float mid, float innerH, float outerH)
        {
            if (idx <= marginSegs)
            {
                float u = idx / (float)marginSegs;
                return Mathf.Lerp(mid - outerH, mid - innerH, u * u);
            }
            if (idx >= marginSegs + innerSegs)
            {
                float u = (idx - marginSegs - innerSegs) / (float)marginSegs;
                return Mathf.Lerp(mid + innerH, mid + outerH, 1f - (1f - u) * (1f - u));
            }
            float t = (idx - marginSegs) / (float)innerSegs;
            return Mathf.Lerp(mid - innerH, mid + innerH, t);
        }
    }
}
