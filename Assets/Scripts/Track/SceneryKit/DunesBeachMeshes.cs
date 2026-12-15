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
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "DunesBeach_" + key;
                Cache[key] = mesh;
            }
            return mesh;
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
        public static Mesh OasisPalm(int variant) => GetOrCreate("OasisPalm_" + Mod(variant, 3), () => BuildDesertPalm(Mod(variant, 3), tropicalBeach: false));

        // =====================================================================================
        //  PUBLIC ACCESSORS — BEACH
        // =====================================================================================

        public static Mesh BeachCoconutPalm(int variant) => GetOrCreate("BeachPalm_" + Mod(variant, 4), () => BuildDesertPalm(Mod(variant, 4), tropicalBeach: true));
        public static Mesh BeachStiltHut(int variant) => GetOrCreate("BeachStiltHut_" + Mod(variant, 2), () => BuildBeachStiltHut(Mod(variant, 2)));
        public static Mesh BeachUmbrellaSet(int variant) => GetOrCreate("BeachUmbrella_" + Mod(variant, 3), () => BuildBeachUmbrellaSet(Mod(variant, 3)));
        public static Mesh LifeguardTower(int variant) => GetOrCreate("LifeguardTower_" + Mod(variant, 2), () => BuildLifeguardTower(Mod(variant, 2)));
        public static Mesh StripedLighthouse() => GetOrCreate("StripedLighthouse", BuildStripedLighthouse);
        public static Mesh RockGroyne(int variant) => GetOrCreate("RockGroyne_" + Mod(variant, 2), () => BuildRockGroyne(Mod(variant, 2)));
        public static Mesh BeachRockyPoint(int variant) => GetOrCreate("BeachRockyPoint_" + Mod(variant, 3), () => BuildBeachRockyPoint(Mod(variant, 3)));
        public static Mesh Sandcastle(int variant) => GetOrCreate("Sandcastle_" + Mod(variant, 2), () => BuildSandcastle(Mod(variant, 2)));
        public static Mesh DuneGrassTuft(int variant) => GetOrCreate("DuneGrass_" + Mod(variant, 3), () => BuildDuneGrassTuft(Mod(variant, 3)));
        public static Mesh BeachPicketBay(int variant) => GetOrCreate("BeachPicket_" + Mod(variant, 3), () => BuildBeachPicketBay(Mod(variant, 3)));
        public static Mesh BeachRopeFenceBay(int variant) => GetOrCreate("BeachRopeFence_" + Mod(variant, 3), () => BuildBeachRopeFenceBay(Mod(variant, 3)));

        // =====================================================================================
        //  1. DUNES MESHES (pale gold sand, sharp crests, ripple bands, ochre rock — NO red rock)
        // =====================================================================================

        static Mesh BuildSculptedDuneRidge(int variant)
        {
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
            const int segs = 5;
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

                FoliageMeshes.AddCylinder(b, p0, p1, baseR * 0.90f, baseR * 1.08f, segs, cBot, cTop, r == rings - 1, false);
                crownPos = p1;
            }

            // Coconuts (Beach) or hanging golden date clusters (Dunes oasis).
            for (int cIdx = 0; cIdx < 3; cIdx++)
            {
                float a = cIdx * 2.1f + variant * 0.6f;
                Vector3 cp = crownPos + new Vector3(Mathf.Cos(a) * 0.42f, -0.36f, Mathf.Sin(a) * 0.42f);
                Vector3 cr = tropicalBeach ? new Vector3(0.22f, 0.26f, 0.22f) : new Vector3(0.24f, 0.38f, 0.24f);
                FoliageMeshes.AddDiamondPuff(b, cp, cr, nutCol, Palette.Darker(nutCol, 0.35f), Palette.Lighter(nutCol, 0.18f));
            }

            // Crown of 9 lush arching notched fronds (double-sided for full sky & ground silhouettes!).
            const int upperCount = 4;
            const int lowerCount = 5;
            for (int f = 0; f < upperCount; f++)
            {
                float az = (f / (float)upperCount) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.22f, 0.22f);
                AddPalmFrond(b, crownPos + Vector3.up * 0.20f, az,
                    SceneryNoise.Range(rng, 2.9f, 3.6f), SceneryNoise.Range(rng, 1.25f, 1.75f),
                    SceneryNoise.Range(rng, -0.20f, 0.25f), 0.78f, leafMid, leafSun, Palette.Darker(leafDark, 0.18f));
            }
            for (int f = 0; f < lowerCount; f++)
            {
                float az = (f / (float)lowerCount) * (Mathf.PI * 2f) + 0.40f + SceneryNoise.Range(rng, -0.18f, 0.18f);
                AddPalmFrond(b, crownPos + Vector3.up * 0.05f, az,
                    SceneryNoise.Range(rng, 3.5f, 4.4f), SceneryNoise.Range(rng, 0.70f, 1.10f),
                    SceneryNoise.Range(rng, -1.35f, -0.75f), 0.92f, leafDark, leafMid, Palette.Darker(leafDark, 0.24f));
            }

            return b.ToMesh((tropicalBeach ? "BeachPalm_" : "OasisPalm_") + variant);
        }

        static void AddPalmFrond(SceneryMeshBuilder b, Vector3 origin, float azimuth,
                                 float length, float midLift, float tipDrop, float maxHalfW,
                                 Color baseCol, Color tipCol, Color underCol)
        {
            Vector3 fwd = new Vector3(Mathf.Cos(azimuth), 0f, Mathf.Sin(azimuth));
            Vector3 side = new Vector3(-fwd.z, 0f, fwd.x);

            const int segs = 3;
            var spine = new Vector3[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float y = 4f * midLift * u * (1f - u) + tipDrop * u * u;
                spine[i] = origin + fwd * (length * u) + Vector3.up * y;
            }

            for (int i = 0; i < segs; i++)
            {
                float u0 = i / (float)segs;
                float uMid = (i + 0.56f) / segs;
                float u1 = (i + 1) / (float)segs;

                Vector3 p0 = spine[i];
                Vector3 p1 = spine[i + 1];
                Vector3 pMid = Vector3.Lerp(p0, p1, 0.55f);

                float wEnv = Mathf.Sin(Mathf.Clamp01(uMid) * Mathf.PI) * maxHalfW * (i == segs - 1 ? 0.65f : 1.0f);
                float vDroop = wEnv * 0.42f;
                Vector3 tipL = pMid - side * wEnv + fwd * (length * 0.08f) - Vector3.up * vDroop;
                Vector3 tipR = pMid + side * wEnv + fwd * (length * 0.08f) - Vector3.up * vDroop;

                Color c0 = Color.Lerp(baseCol, tipCol, u0);
                Color c1 = Color.Lerp(baseCol, tipCol, u1);
                Color cLeaf = Color.Lerp(c0, tipCol, 0.55f);

                b.AddFlatTriangle(p0, p1, tipL, c0, c1, cLeaf, normalUpBias: 0.45f);
                b.AddFlatTriangle(p0, tipR, p1, c0, cLeaf, c1, normalUpBias: 0.45f);
                b.AddFlatTriangle(p0, tipL, p1, underCol, underCol, underCol, normalUpBias: 0f);
                b.AddFlatTriangle(p0, p1, tipR, underCol, underCol, underCol, normalUpBias: 0f);
            }
        }

        // =====================================================================================
        //  2. BEACH MESHES — Huts on Stilts, Umbrellas & Loungers, Pier, Striped Lighthouse,
        //     Lifeguard Tower, Rock Groynes, Sandcastles, Dune Grass, Beach Fences
        // =====================================================================================

        static Mesh BuildBeachStiltHut(int variant)
        {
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

                Color cTip = SceneryNoise.JitterColor(tipCol, 0.03f, rng);
                b.AddFlatTriangle(p0L, p1L, p0R, rootCol, midCol, rootCol, normalUpBias: 0.70f);
                b.AddFlatTriangle(p1L, tip, p0R, midCol, cTip, rootCol, normalUpBias: 0.70f);
                b.AddFlatTriangle(p0R, p1L, p0L, rootCol, midCol, rootCol, normalUpBias: 0.70f);
                b.AddFlatTriangle(p0R, tip, p1L, rootCol, cTip, midCol, normalUpBias: 0.70f);
            }

            return b.ToMesh("DuneGrass_" + variant);
        }

        static Mesh BuildBeachPicketBay(int variant)
        {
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

                // Upward +Y winding: (in0, in1, out1, out0).
                Color rimC = (j & 1) == 0 ? foamSoft : shallowAqua;
                b.AddFlatQuad(in0, in1, out1, out0, deepFade, deepFade, rimC, rimC);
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
    }
}
