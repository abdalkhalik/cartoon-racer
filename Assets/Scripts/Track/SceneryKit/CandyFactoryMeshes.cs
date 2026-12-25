using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural vertex-coloured meshes for CANDYCANYON and ROBOTFACTORY worlds:
    ///   - CandyCanyon: layered cake cliffs with sponge/cream/jam/ganache strata &amp; hanging frosting
    ///     drips, striped candy-cane posts &amp; overhead candy-cane arches, giant swirl-disc lollipop trees,
    ///     clustered sugar-coated gumdrop hills, chocolate-chip &amp; sandwich cookie rocks, arched crispy
    ///     wafer bridges, wrapped candy bonbons, chocolate river/pool banks and wafer/candy-stripe walls.
    ///   - RobotFactory: saw-tooth roof factory halls, industrial chimneys with static steam plumes,
    ///     elevated pipe-and-catwalk runs, width-adaptive lattice gantry cranes, conveyor belts carrying
    ///     plain crates, stacked corrugated shipping containers (zero logos/text), articulated robot-arm
    ///     sculptures, half-buried giant toothed gears, warning bollards &amp; hazard/railing walls.
    /// Never touches <see cref="UnityEngine.Random"/>. All non-glow props share SceneryLit.
    /// </summary>
    public static class CandyFactoryMeshes
    {
        public const float WaferBridgeSpan = 15.0f;
        public const float CatwalkBayLength = 8.0f;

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
                mesh.name = "CandyFactory_" + cacheKey;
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
        //  PUBLIC ACCESSORS — CANDYCANYON
        // =====================================================================================

        public static Mesh LayeredCakeCliff(int variant) => GetOrCreate("CakeCliff_" + Mod(variant, 4), () => BuildLayeredCakeCliff(Mod(variant, 4), far: false));
        public static Mesh LayeredCakeCliffFar(int variant) => GetOrCreate("CakeCliffFar_" + Mod(variant, 3), () => BuildLayeredCakeCliff(Mod(variant, 3), far: true));
        public static Mesh CandyCanePost(int variant) => GetOrCreate("CandyCanePost_" + Mod(variant, 3), () => BuildCandyCanePost(Mod(variant, 3)));
        public static Mesh LollipopTree(int variant) => GetOrCreate("LollipopTree_" + Mod(variant, 4), () => BuildLollipopTree(Mod(variant, 4), far: false));
        public static Mesh LollipopTreeFar(int variant) => GetOrCreate("LollipopFar_" + Mod(variant, 3), () => BuildLollipopTree(Mod(variant, 3), far: true));
        public static Mesh GumdropHill(int variant) => GetOrCreate("GumdropHill_" + Mod(variant, 4), () => BuildGumdropHill(Mod(variant, 4)));
        public static Mesh CookieRock(int variant) => GetOrCreate("CookieRock_" + Mod(variant, 3), () => BuildCookieRock(Mod(variant, 3)));
        public static Mesh WaferBridge() => GetOrCreate("WaferBridge", BuildWaferBridge);
        public static Mesh CandyVergeProp(int variant) => GetOrCreate("CandyVerge_" + Mod(variant, 4), () => BuildCandyVergeProp(Mod(variant, 4)));

        // =====================================================================================
        //  PUBLIC ACCESSORS — ROBOTFACTORY
        // =====================================================================================

        public static Mesh FactoryHall(int variant) => GetOrCreate("FactoryHall_" + Mod(variant, 3), () => BuildFactoryHall(Mod(variant, 3), far: false));
        public static Mesh FactoryHallFar(int variant) => GetOrCreate("FactoryHallFar_" + Mod(variant, 2), () => BuildFactoryHall(Mod(variant, 2), far: true));
        public static Mesh FactoryHallLights(int variant) => GetOrCreate("FactoryHallLights_" + Mod(variant, 3), () => BuildFactoryHallLights(Mod(variant, 3)));
        public static Mesh FactoryChimney(int variant) => GetOrCreate("FactoryChimney_" + Mod(variant, 2), () => BuildFactoryChimney(Mod(variant, 2), includeSteam: true));
        public static Mesh CatwalkPipeBay(int variant) => GetOrCreate("CatwalkPipe_" + Mod(variant, 2), () => BuildCatwalkPipeBay(Mod(variant, 2)));
        public static Mesh ConveyorWithCrates(int variant) => GetOrCreate("Conveyor_" + Mod(variant, 2), () => BuildConveyorWithCrates(Mod(variant, 2)));
        public static Mesh StackedContainers(int variant) => GetOrCreate("Containers_" + Mod(variant, 3), () => BuildStackedContainers(Mod(variant, 3)));
        public static Mesh RobotArmSculpture(int variant) => GetOrCreate("RobotArm_" + Mod(variant, 2), () => BuildRobotArmSculpture(Mod(variant, 2), glowPass: false));
        public static Mesh RobotArmGlow(int variant) => GetOrCreate("RobotArmGlow_" + Mod(variant, 2), () => BuildRobotArmSculpture(Mod(variant, 2), glowPass: true));
        public static Mesh HalfBuriedGear(int variant) => GetOrCreate("BuriedGear_" + Mod(variant, 3), () => BuildHalfBuriedGear(Mod(variant, 3)));
        public static Mesh FactoryVergeProp(int variant) => GetOrCreate("FactoryVerge_" + Mod(variant, 4), () => BuildFactoryVergeProp(Mod(variant, 4)));
        public static Mesh WarningBollardBody() => GetOrCreate("WarnBollardBody", BuildWarningBollardBody);
        public static Mesh WarningBollardLamp() => GetOrCreate("WarnBollardLamp", BuildWarningBollardLamp);

        internal static Mesh SodiumYardLampBody() => GetOrCreate("SodiumYardLampBody", BuildSodiumYardLampBody);
        internal static Mesh SodiumYardLampGlow() => GetOrCreate("SodiumYardLampGlow", BuildSodiumYardLampGlow);
        internal static Mesh FactoryHallLightsMid(int variant) => GetOrCreate("FactoryHallLightsMid_" + Mod(variant, 3), () => BuildRealFactoryHallWindowTier(Mod(variant, 3), brightTier: true));
        internal static Mesh FactoryHallLightsDim(int variant) => GetOrCreate("FactoryHallLightsDim_" + Mod(variant, 3), () => BuildRealFactoryHallWindowTier(Mod(variant, 3), brightTier: false));
        internal static Mesh CandyCrumbCluster(int variant) => GetOrCreate("CandyCrumb_" + Mod(variant, 3), () => BuildCandyCrumbCluster(Mod(variant, 3)));
        internal static Mesh GumdropHillFar(int variant) => GetOrCreate("GumdropHillFar_" + Mod(variant, 4), () => BuildRealGumdropHill(Mod(variant, 4), far: true));

        // =====================================================================================
        //  1. CANDYCANYON MESHES (crafted confectionery with distinct saturated pastel palette)
        // =====================================================================================

        static Mesh BuildLayeredCakeCliff(int variant, bool far)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealLayeredCakeCliff(variant, far);

            var b = new SceneryMeshBuilder();
            int seed = 81100 + variant * 521 + (far ? 700 : 0);

            // Rich clearly separated confectionery cake strata rising naturally from the ground:
            // wide caramel-biscuit ground apron -> sponge -> raspberry jam -> buttercream -> dark ganache -> overhanging frosting!
            Color groundApron = new Color(0.86f, 0.71f, 0.52f); // #DBB585 soft caramel-crumb ground blend
            Color crumbToe    = new Color(0.82f, 0.64f, 0.40f); // #D1A366 toasted biscuit skirt
            Color spongeGold  = new Color(0.94f, 0.76f, 0.40f); // #F0C266 warm vanilla sponge cake
            Color spongeWarm  = new Color(0.88f, 0.66f, 0.31f); // #E0A84F toasted sponge layer
            Color jamBerry    = new Color(0.84f, 0.17f, 0.34f); // #D62B57 vivid raspberry jam band
            Color chocGanache = new Color(0.32f, 0.15f, 0.08f); // #522614 deep dark chocolate ganache
            Color creamFill   = new Color(0.96f, 0.90f, 0.77f); // #F5E6C4 warm buttercream band

            // Distinct pastel frosting tops per variant (NEVER monochrome pink!).
            Color frostCap, frostShade;
            if (variant == 0)
            {
                frostCap = new Color(0.48f, 0.88f, 0.74f); // mint cream icing
                frostShade = new Color(0.30f, 0.70f, 0.58f);
            }
            else if (variant == 1)
            {
                frostCap = new Color(0.95f, 0.48f, 0.66f); // berry strawberry icing
                frostShade = new Color(0.76f, 0.30f, 0.48f);
            }
            else if (variant == 2)
            {
                frostCap = new Color(0.97f, 0.82f, 0.34f); // lemon-butter icing
                frostShade = new Color(0.80f, 0.63f, 0.18f);
            }
            else
            {
                frostCap = new Color(0.74f, 0.58f, 0.94f); // lavender icing
                frostShade = new Color(0.54f, 0.38f, 0.76f);
            }
            Color frostLit = Palette.Lighter(frostCap, 0.15f);

            // Elongated canyon-wall bluff footprint (wider along X so adjacent cliffs lock into canyon walls!).
            int segs = far ? 10 : 14;
            float rx = variant == 0 ? 10.2f : (variant == 1 ? 9.4f : (variant == 2 ? 11.2f : 10.0f));
            float rz = variant == 0 ? 5.8f  : (variant == 1 ? 6.4f : (variant == 2 ? 5.4f  : 6.0f));
            float height = variant == 0 ? 11.2f : (variant == 1 ? 14.0f : (variant == 2 ? 9.4f : 12.6f));

            var poly = new Vector2[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.25f;
                float lobe = 1.0f + 0.14f * Mathf.Sin(a * 3f + variant * 1.1f)
                                  + 0.08f * Mathf.Cos(a * 5f - variant * 0.7f);
                lobe *= 0.94f + 0.12f * SceneryNoise.Hash(j, seed, 7);
                poly[j] = new Vector2(Mathf.Cos(a) * rx * lobe, Mathf.Sin(a) * rz * lobe);
            }

            // 10 vertical rings = 9 strata strips:
            // deep wide ground-rising talus skirt (-0.24..0.17) -> cake strata -> overhanging frosting cap (1.04)!
            float[] yFrac  = { -0.24f, 0.03f, 0.17f, 0.33f, 0.42f, 0.57f, 0.66f, 0.76f, 0.86f, 1.00f };
            float[] rScale = {  1.68f, 1.38f, 1.13f, 1.02f, 1.04f, 0.97f, 0.99f, 0.93f, 0.91f, 1.04f };
            Color[] stripBot = { groundApron, crumbToe,   spongeWarm, jamBerry,   spongeGold, creamFill,  chocGanache, spongeWarm, frostShade };
            Color[] stripTop = { crumbToe,    spongeWarm, spongeGold, jamBerry,   spongeWarm, creamFill,  chocGanache, spongeGold, frostCap   };

            int ringCount = yFrac.Length;
            int strips = ringCount - 1;
            var ringVerts = new Vector3[ringCount * segs];
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];

            for (int r = 0; r < ringCount; r++)
            {
                float y = yFrac[r] * height;
                for (int j = 0; j < segs; j++)
                {
                    float jr = 0.96f + 0.08f * SceneryNoise.Hash(r * 17 + j, seed, 19);
                    ringVerts[r * segs + j] = new Vector3(poly[j].x * rScale[r] * jr, y, poly[j].y * rScale[r] * jr);
                }
            }
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    botCols[s * segs + j] = stripBot[s];
                    topCols[s * segs + j] = stripTop[s];
                }
            }

            b.AddStratifiedLoft(ringVerts, ringCount, segs, botCols, topCols,
                capTop: true, capCenter: new Vector3(0f, height + 0.95f, 0f),
                capCenterCol: frostLit, capEdgeCol: frostCap, creaseCos: 0.74f);

            // Continuous scalloped FROSTING DRIP EDGE draping over the entire upper cliff rim (both near & far!).
            int topRow = (ringCount - 1) * segs;
            var rimDrops = new float[segs];
            for (int j = 0; j < segs; j++)
                rimDrops[j] = Mathf.Lerp(0.85f, 1.55f, SceneryNoise.Hash(j, seed, 41));

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Vector3 rim0 = ringVerts[topRow + j];
                Vector3 rim1 = ringVerts[topRow + jNext];
                Vector3 rimMid = (rim0 + rim1) * 0.5f;

                Vector3 out0 = new Vector3(rim0.x, 0f, rim0.z).normalized;
                Vector3 out1 = new Vector3(rim1.x, 0f, rim1.z).normalized;
                Vector3 outMid = new Vector3(rimMid.x, 0f, rimMid.z).normalized;

                float dropMid = Mathf.Lerp(1.85f, 3.85f, SceneryNoise.Hash(j, seed, 47));
                Vector3 pT0 = rim0 + out0 * 0.22f - Vector3.up * 0.06f;
                Vector3 pT1 = rim1 + out1 * 0.22f - Vector3.up * 0.06f;
                Vector3 pTM = rimMid + outMid * 0.28f - Vector3.up * 0.04f;

                Vector3 pB0 = rim0 + out0 * 0.28f - Vector3.up * rimDrops[j];
                Vector3 pB1 = rim1 + out1 * 0.28f - Vector3.up * rimDrops[jNext];
                Vector3 pBM = rimMid + outMid * 0.36f - Vector3.up * dropMid;

                // Thick pillowy frosting lip bevel over the top edge.
                Vector3 lipRef = (outMid + Vector3.up).normalized;
                AddOutwardQuad(b, rim0, rimMid, pTM, pT0, frostCap, frostCap, frostLit, frostLit, lipRef);
                AddOutwardQuad(b, rimMid, rim1, pT1, pTM, frostCap, frostCap, frostLit, frostLit, lipRef);

                // Hanging scalloped frosting drip curtain along the upper cake face.
                AddOutwardQuad(b, pT0, pTM, pBM, pB0, frostCap, frostCap, frostShade, frostShade, outMid);
                AddOutwardQuad(b, pTM, pT1, pB1, pBM, frostCap, frostCap, frostShade, frostShade, outMid);

                if (!far)
                {
                    float dripRad = Mathf.Lerp(0.54f, 0.84f, SceneryNoise.Hash(j, seed, 53));
                    FoliageMeshes.AddDiamondPuff(b, pBM + Vector3.up * (dripRad * 0.18f),
                        new Vector3(dripRad, dripRad * 1.15f, dripRad), frostCap, frostShade, frostLit);

                    if ((j & 1) == 0)
                    {
                        float hangLen = Mathf.Lerp(1.65f, 3.35f, SceneryNoise.Hash(j, seed, 59));
                        float hangRad = Mathf.Lerp(0.46f, 0.72f, SceneryNoise.Hash(j, seed, 61));
                        Vector3 dTop = pT0 + out0 * 0.08f - Vector3.up * 0.08f;
                        Vector3 dBot = dTop - Vector3.up * hangLen;
                        FoliageMeshes.AddCylinder(b, dBot, dTop, hangRad * 0.80f, hangRad, 6, frostShade, frostCap, capTop: true, capBot: false);
                        FoliageMeshes.AddDiamondPuff(b, dBot, new Vector3(hangRad * 0.94f, hangRad * 0.98f, hangRad * 0.94f),
                            frostCap, frostShade, frostLit);
                    }
                }
            }

            if (!far)
            {
                // Integrated lower cake-terrace shoulder rising out of the ground alongside the main cliff face
                // so the cliff has a stepped canyon-wall profile instead of a single flat-sided block!
                int btSegs = 8;
                float btRx = rx * 0.54f;
                float btRz = rz * 0.58f;
                float btH = height * 0.48f;
                Vector3 btOff = new Vector3((variant == 1 ? -1f : 1f) * rx * 0.52f, 0f, (variant == 2 ? -1f : 1f) * rz * 0.28f);

                float[] btYFrac = { -0.32f, 0.05f, 0.36f, 0.74f, 1.00f };
                float[] btScale = {  1.58f, 1.28f, 1.02f, 0.94f, 1.06f };
                Color[] btBot   = { groundApron, crumbToe,   jamBerry,   frostShade };
                Color[] btTop   = { crumbToe,    spongeGold, spongeWarm, frostCap   };

                int btRings = btYFrac.Length;
                int btStrips = btRings - 1;
                var btVerts = new Vector3[btRings * btSegs];
                var btBotCols = new Color[btStrips * btSegs];
                var btTopCols = new Color[btStrips * btSegs];

                for (int br = 0; br < btRings; br++)
                {
                    float by = btYFrac[br] * btH;
                    for (int bj = 0; bj < btSegs; bj++)
                    {
                        float ba = (bj / (float)btSegs) * (Mathf.PI * 2f) + variant * 0.6f;
                        float blobe = 0.92f + 0.16f * SceneryNoise.Hash(br * 13 + bj, seed + 307, 11);
                        btVerts[br * btSegs + bj] = btOff + new Vector3(
                            Mathf.Cos(ba) * btRx * btScale[br] * blobe,
                            by,
                            Mathf.Sin(ba) * btRz * btScale[br] * blobe);
                    }
                }
                for (int bs = 0; bs < btStrips; bs++)
                {
                    for (int bj = 0; bj < btSegs; bj++)
                    {
                        btBotCols[bs * btSegs + bj] = btBot[bs];
                        btTopCols[bs * btSegs + bj] = btTop[bs];
                    }
                }

                b.AddStratifiedLoft(btVerts, btRings, btSegs, btBotCols, btTopCols,
                    capTop: true, capCenter: btOff + new Vector3(0f, btH + 0.45f, 0f),
                    capCenterCol: frostLit, capEdgeCol: frostCap, creaseCos: 0.74f);

                // Hanging frosting drip edge along the lower cake terrace rim as well!
                int btTopRow = (btRings - 1) * btSegs;
                for (int bj = 0; bj < btSegs; bj++)
                {
                    int bjNext = (bj + 1) % btSegs;
                    Vector3 bRim0 = btVerts[btTopRow + bj];
                    Vector3 bRim1 = btVerts[btTopRow + bjNext];
                    Vector3 bMid = (bRim0 + bRim1) * 0.5f;
                    Vector3 bOut = new Vector3(bMid.x - btOff.x, 0f, bMid.z - btOff.z).normalized;
                    float bDrop = Mathf.Lerp(1.05f, 2.15f, SceneryNoise.Hash(bj, seed + 419, 17));
                    Vector3 bTop0 = bRim0 + bOut * 0.14f;
                    Vector3 bTop1 = bRim1 + bOut * 0.14f;
                    Vector3 bBotM = bMid + bOut * 0.24f - Vector3.up * bDrop;
                    AddOutwardTri(b, bTop0, bTop1, bBotM, frostCap, frostCap, frostShade, bOut);
                }

                // Bright colourful giant candy sprinkles perched atop the cake plateau!
                Color[] topSprinkles =
                {
                    new Color(0.94f, 0.22f, 0.36f),
                    new Color(0.16f, 0.75f, 0.92f),
                    new Color(0.98f, 0.83f, 0.18f),
                    new Color(0.24f, 0.82f, 0.44f)
                };
                for (int sp = 0; sp < 5; sp++)
                {
                    float sa = sp * 1.25f + variant * 0.7f;
                    float sr = 1.8f + 2.8f * SceneryNoise.Hash(sp, seed, 71);
                    Vector3 spPos = new Vector3(Mathf.Cos(sa) * sr * 1.25f, height + 0.62f, Mathf.Sin(sa) * sr * 0.75f);
                    Vector3 spDir = new Vector3(Mathf.Cos(sa + 0.9f), 0f, Mathf.Sin(sa + 0.9f)).normalized;
                    Color spCol = topSprinkles[(sp + variant) % topSprinkles.Length];
                    AddSprinkleCapsule(b, spPos, spDir, Vector3.up, halfLen: 0.55f, radius: 0.22f, spCol);
                }
            }

            return b.ToMesh((far ? "CakeCliffFar_" : "CakeCliff_") + variant);
        }

        static Mesh BuildCandyCanePost(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealCandyCanePost(variant);

            var b = new SceneryMeshBuilder();
            Color stripeA = variant == 0
                ? new Color(0.95f, 0.18f, 0.30f) // classic peppermint red
                : (variant == 1 ? new Color(0.16f, 0.80f, 0.64f) : new Color(0.22f, 0.62f, 0.96f)); // spearmint or blueberry
            Color stripeB = new Color(0.98f, 0.97f, 0.95f); // crisp sugar white

            // Smooth curved J-hook candy cane built from 14 spine stations with alternating sharp spiral stripes!
            const int stemSteps = 7;
            const int hookSteps = 7;
            int totalPts = stemSteps + hookSteps;
            var spine = new Vector3[totalPts];
            float stemH = variant == 1 ? 3.85f : 3.45f;
            float hookR = 0.72f;

            for (int i = 0; i < stemSteps; i++)
            {
                float u = i / (float)(stemSteps - 1);
                spine[i] = new Vector3(0f, Mathf.Lerp(-0.35f, stemH, u), 0f);
            }
            for (int h = 1; h <= hookSteps; h++)
            {
                float ang = (h / (float)hookSteps) * (Mathf.PI * 1.08f);
                spine[stemSteps - 1 + h] = new Vector3(
                    hookR * (1f - Mathf.Cos(ang)),
                    stemH + Mathf.Sin(ang) * hookR,
                    0f);
            }

            AddStripedTube(b, spine, radius: 0.24f, segs: 8, stripeA, stripeB, capEnds: true);
            return b.ToMesh("CandyCanePost_" + variant);
        }

        /// <summary>
        /// Builds a dramatic width-adaptive overhead Candy-Cane Arch spanning cleanly over the track
        /// from <c>-(halfWidth + 3.8 m)</c> to <c>+(halfWidth + 3.8 m)</c> at clearance 11.4 m.
        /// Grounded side stems are outside both guard walls; colliders are added ONLY on the stems.
        /// </summary>
        public static Mesh BuildCandyCaneArchMesh(float halfWidth, int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealCandyCaneArchMesh(halfWidth, variant);

            var b = new SceneryMeshBuilder();
            Color stripeA = (variant & 1) == 0
                ? new Color(0.94f, 0.18f, 0.34f) // crimson peppermint
                : new Color(0.16f, 0.80f, 0.64f); // fresh spearmint
            Color stripeB = new Color(0.98f, 0.97f, 0.95f);
            Color ribbonCol = (variant & 1) == 0
                ? new Color(0.20f, 0.82f, 0.88f)
                : new Color(0.98f, 0.44f, 0.64f);
            Color goldCol = new Color(0.98f, 0.82f, 0.24f);

            float footX = halfWidth + 3.85f;
            float apexY = 12.2f;
            const int halfSteps = 12;

            for (int side = -1; side <= 1; side += 2)
            {
                var spine = new Vector3[halfSteps + 1];
                for (int i = 0; i <= halfSteps; i++)
                {
                    float u = i / (float)halfSteps; // 0 = ground foot, 1 = arch crown
                    if (u < 0.42f)
                    {
                        float su = u / 0.42f;
                        spine[i] = new Vector3(side * footX, Mathf.Lerp(-0.60f, 6.4f, su), 0f);
                    }
                    else
                    {
                        float au = (u - 0.42f) / 0.58f;
                        float ang = au * (Mathf.PI * 0.5f);
                        float x = side * footX * Mathf.Cos(ang);
                        float y = 6.4f + (apexY - 6.4f) * Mathf.Sin(ang);
                        spine[i] = new Vector3(x, y, 0f);
                    }
                }
                AddStripedTube(b, spine, radius: 0.64f, segs: 8, stripeA, stripeB, capEnds: false);

                // Candy wrapper collar pedestal around each grounded stem base.
                FoliageMeshes.AddCylinder(b, new Vector3(side * footX, -0.50f, 0f), new Vector3(side * footX, 1.05f, 0f),
                    1.08f, 0.78f, 8, Palette.Darker(ribbonCol, 0.25f), ribbonCol, capTop: true, capBot: false);
            }

            // Festive giant peppermint medallion keystone where both arching candy canes meet overhead!
            Vector3 crown = new Vector3(0f, apexY, 0f);
            AddSwirlDisc(b, crown, radius: 1.85f, halfThick: 0.42f, segs: 12, stripeA, stripeB, goldCol);

            return b.ToMesh("CandyCaneArch_" + variant);
        }

        static Mesh BuildLollipopTree(int variant, bool far)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealLollipopTree(variant, far);

            var b = new SceneryMeshBuilder();
            Color stickBot = new Color(0.82f, 0.80f, 0.76f);
            Color stickTop = new Color(0.97f, 0.96f, 0.94f);
            Color swirlA, swirlB, rimCol;
            if (variant == 0)
            {
                swirlA = new Color(0.96f, 0.22f, 0.44f); // cherry red-pink
                swirlB = new Color(0.99f, 0.96f, 0.92f); // cream white
                rimCol = new Color(0.84f, 0.14f, 0.34f);
            }
            else if (variant == 1)
            {
                swirlA = new Color(0.14f, 0.76f, 0.86f); // vibrant turquoise
                swirlB = new Color(0.98f, 0.96f, 0.82f); // vanilla cream
                rimCol = new Color(0.10f, 0.58f, 0.70f);
            }
            else if (variant == 2)
            {
                swirlA = new Color(0.98f, 0.54f, 0.14f); // bright tangerine orange
                swirlB = new Color(0.99f, 0.92f, 0.56f); // lemon cream
                rimCol = new Color(0.86f, 0.38f, 0.08f);
            }
            else
            {
                swirlA = new Color(0.62f, 0.30f, 0.90f); // juicy grape violet
                swirlB = new Color(0.96f, 0.84f, 0.98f); // soft lilac white
                rimCol = new Color(0.46f, 0.18f, 0.72f);
            }

            float stickH = variant == 1 ? 6.6f : (variant == 2 ? 5.2f : (variant == 3 ? 7.4f : 5.9f));
            float discR = variant == 3 ? 2.45f : (variant == 2 ? 1.85f : 2.15f);
            float halfThick = far ? 0.32f : 0.38f;
            int segs = far ? 10 : 16;

            // Tapered crisp paper stick rooted -0.50 m into the frosting terrain.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.50f, 0f), new Vector3(0f, stickH + discR * 0.2f, 0f),
                0.24f, 0.18f, far ? 5 : 6, stickBot, stickTop, capTop: false, capBot: false);

            // Candy bow/wrapper knot collar beneath the swirl disc (never a bare cylinder!).
            if (!far)
            {
                Color knotCol = variant == 1 ? new Color(0.98f, 0.44f, 0.62f) : new Color(0.22f, 0.84f, 0.74f);
                FoliageMeshes.AddCylinder(b, new Vector3(0f, stickH - 0.58f, 0f), new Vector3(0f, stickH - 0.14f, 0f),
                    0.44f, 0.30f, 6, Palette.Darker(knotCol, 0.25f), knotCol, capTop: true, capBot: true);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(-0.56f, stickH - 0.38f, 0f), new Vector3(0.48f, 0.28f, 0.18f), knotCol, Palette.Darker(knotCol, 0.22f), Palette.Lighter(knotCol, 0.14f));
                FoliageMeshes.AddDiamondPuff(b, new Vector3( 0.56f, stickH - 0.38f, 0f), new Vector3(0.48f, 0.28f, 0.18f), knotCol, Palette.Darker(knotCol, 0.22f), Palette.Lighter(knotCol, 0.14f));
            }

            // Thick beveled 3D lollipop disc with crisp multi-ring pinwheel swirl pattern on both faces!
            AddSwirlDisc(b, new Vector3(0f, stickH + discR * 0.86f, 0f), discR, halfThick, segs, swirlA, swirlB, rimCol);

            return b.ToMesh((far ? "LollipopFar_" : "LollipopTree_") + variant);
        }

        static void AddSwirlDisc(SceneryMeshBuilder b, Vector3 center, float radius, float halfThick, int segs,
                                 Color swirlA, Color swirlB, Color rimCol)
        {
            // Two concentric rings (inner core + mid swirl + outer beveled rim) twisted progressively in angle
            // so the vertex colours form a vibrant readable spiral swirl on BOTH front (+Z) and back (-Z)!
            float rInner = radius * 0.36f;
            float rMid   = radius * 0.72f;
            float rOuter = radius;
            float zBevel = halfThick * 0.68f;

            var fIn  = new Vector3[segs];
            var fMid = new Vector3[segs];
            var fOut = new Vector3[segs];
            var bIn  = new Vector3[segs];
            var bMid = new Vector3[segs];
            var bOut = new Vector3[segs];

            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = a0 + 0.42f; // spiral twist from center to mid ring
                float a2 = a0 + 0.84f; // spiral twist from mid ring to outer rim

                fIn[j]  = center + new Vector3(Mathf.Cos(a0) * rInner, Mathf.Sin(a0) * rInner,  halfThick);
                fMid[j] = center + new Vector3(Mathf.Cos(a1) * rMid,   Mathf.Sin(a1) * rMid,    halfThick * 0.95f);
                fOut[j] = center + new Vector3(Mathf.Cos(a2) * rOuter, Mathf.Sin(a2) * rOuter,  zBevel);

                bIn[j]  = center + new Vector3(Mathf.Cos(a0) * rInner, Mathf.Sin(a0) * rInner, -halfThick);
                bMid[j] = center + new Vector3(Mathf.Cos(a1) * rMid,   Mathf.Sin(a1) * rMid,   -halfThick * 0.95f);
                bOut[j] = center + new Vector3(Mathf.Cos(a2) * rOuter, Mathf.Sin(a2) * rOuter, -zBevel);
            }

            Vector3 fCenter = center + Vector3.forward * (halfThick * 1.04f);
            Vector3 bCenter = center - Vector3.forward * (halfThick * 1.04f);

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                bool stripe = ((j / 2) & 1) == 0;
                Color cMain = stripe ? swirlA : swirlB;
                Color cEdge = stripe ? rimCol : Palette.Darker(swirlB, 0.08f);

                // Front (+Z) face: Cross(fIn[j]-fCenter, fIn[jNext]-fCenter) = Cross(+X, +Y) = +Z OUTWARD!
                b.AddFlatTriangle(fCenter, fIn[j], fIn[jNext], swirlB, cMain, cMain);
                b.AddFlatQuad(fIn[j], fMid[j], fMid[jNext], fIn[jNext], cMain, cMain, cMain, cMain);
                b.AddFlatQuad(fMid[j], fOut[j], fOut[jNext], fMid[jNext], cMain, cEdge, cEdge, cMain);

                // Back (-Z) face: reverse order for -Z OUTWARD!
                b.AddFlatTriangle(bCenter, bIn[jNext], bIn[j], swirlB, cMain, cMain);
                b.AddFlatQuad(bIn[jNext], bMid[jNext], bMid[j], bIn[j], cMain, cMain, cMain, cMain);
                b.AddFlatQuad(bMid[jNext], bOut[jNext], bOut[j], bMid[j], cMain, cEdge, cEdge, cMain);

                // Outer thick rounded candy rim connecting front (+Z) and back (-Z):
                // At j=0 (+X): fOut[j]->bOut[j] is -Z, fOut[j]->fOut[jNext] is +Y. Cross(+Y, -Z)? Wait: Cross((0,1,0),(0,0,-1))=(-1,0,0)=-X.
                // So (bOut[j], bOut[jNext], fOut[jNext], fOut[j]): Cross(+Y, +Z) = +X OUTWARD!
                b.AddFlatQuad(bOut[j], bOut[jNext], fOut[jNext], fOut[j], cEdge, cEdge, cEdge, cEdge);
            }
        }

        static Mesh BuildGumdropHill(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealGumdropHill(variant);

            var b = new SceneryMeshBuilder();
            // Distinct saturated fruit-jelly gumdrop hues with faceted sugar-crystal glints!
            Color[] gumPalette =
            {
                new Color(0.18f, 0.80f, 0.44f), // emerald lime
                new Color(0.98f, 0.50f, 0.14f), // tangy tangerine
                new Color(0.20f, 0.66f, 0.96f), // blueberry sky
                new Color(0.94f, 0.24f, 0.52f), // raspberry coral
                new Color(0.98f, 0.80f, 0.16f)  // lemon gold
            };

            Color mainCol = gumPalette[variant % gumPalette.Length];
            Color sideColA = gumPalette[(variant + 2) % gumPalette.Length];
            Color sideColB = gumPalette[(variant + 3) % gumPalette.Length];

            // Cluster of 1 hero sculpted gumdrop hill + 2 smaller companion gumdrops nestled around its base!
            AddSingleGumdrop(b, new Vector3(0f, -0.30f, 0f), radius: 2.85f, height: 3.65f, segs: 10, mainCol, 82100 + variant * 73);
            AddSingleGumdrop(b, new Vector3(-2.35f, -0.30f, 1.35f), radius: 1.65f, height: 2.15f, segs: 8, sideColA, 82400 + variant * 89);
            AddSingleGumdrop(b, new Vector3( 2.15f, -0.30f, -1.15f), radius: 1.45f, height: 1.85f, segs: 8, sideColB, 82700 + variant * 97);

            return b.ToMesh("GumdropHill_" + variant);
        }

        static void AddSingleGumdrop(SceneryMeshBuilder b, Vector3 basePos, float radius, float height, int segs,
                                     Color baseCol, int seed)
        {
            Color baseAO = Palette.Darker(baseCol, 0.34f);
            Color sugarGlint = Color.Lerp(baseCol, Color.white, 0.42f);
            Color crownCol = Palette.Lighter(baseCol, 0.24f);

            // Classic flared flat-base tapered-dome gumdrop silhouette (5 rings).
            float[] hs   = { 0.00f, 0.26f, 0.56f, 0.82f, 0.96f };
            float[] rads = { 1.08f, 0.96f, 0.78f, 0.50f, 0.22f };

            var rings = new Vector3[hs.Length][];
            for (int r = 0; r < hs.Length; r++)
            {
                rings[r] = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float rr = radius * rads[r];
                    rings[r][j] = basePos + new Vector3(Mathf.Cos(a) * rr, height * hs[r], Mathf.Sin(a) * rr);
                }
            }

            for (int r = 0; r < hs.Length - 1; r++)
            {
                Color rowBot = r == 0 ? baseAO : Color.Lerp(baseCol, crownCol, r * 0.24f);
                Color rowTop = Color.Lerp(baseCol, crownCol, (r + 1) * 0.24f);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    // Subtle faceted crystalline sugar sparkles scattered across select upper facets!
                    bool glint = r >= 1 && SceneryNoise.Hash(r * 19 + j, seed, 11) > 0.74f;
                    Color c0 = glint ? sugarGlint : rowBot;
                    Color c1 = glint ? sugarGlint : rowTop;
                    b.AddFlatQuad(rings[r][j], rings[r + 1][j], rings[r + 1][jNext], rings[r][jNext], c0, c1, c1, c0, normalUpBias: 0.16f);
                }
            }

            Vector3 apex = basePos + Vector3.up * height;
            int topR = hs.Length - 1;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatTriangle(apex, rings[topR][jNext], rings[topR][j], sugarGlint, crownCol, crownCol, normalUpBias: 0.35f);
            }
        }

        static Mesh BuildCookieRock(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealCookieRock(variant);

            var b = new SceneryMeshBuilder();
            int seed = 83100 + variant * 317;

            if (variant == 2)
            {
                // Chunky chocolate-cream sandwich cookie boulder tilted into the frosting ground!
                Color chocCookie = new Color(0.24f, 0.14f, 0.09f);
                Color chocEdge   = new Color(0.16f, 0.09f, 0.06f);
                Color creamMid   = new Color(0.98f, 0.95f, 0.88f);
                Vector3 tiltDir = new Vector3(0.32f, 0.95f, 0.14f).normalized;
                Vector3 baseC = new Vector3(0f, 0.55f, 0f);
                FoliageMeshes.AddCylinder(b, baseC - tiltDir * 0.62f, baseC - tiltDir * 0.20f, 2.05f, 2.00f, 10, chocEdge, chocCookie, true, true);
                FoliageMeshes.AddCylinder(b, baseC - tiltDir * 0.22f, baseC + tiltDir * 0.22f, 1.94f, 1.94f, 10, Palette.Darker(creamMid, 0.08f), creamMid, true, true);
                FoliageMeshes.AddCylinder(b, baseC + tiltDir * 0.20f, baseC + tiltDir * 0.62f, 2.00f, 1.96f, 10, chocCookie, Palette.Lighter(chocCookie, 0.12f), true, true);
                return b.ToMesh("CookieRock_2");
            }

            // Baked golden-brown chocolate-chip cookie boulder cluster with chunky raised dark chocolate chips!
            Color doughBot  = new Color(0.64f, 0.43f, 0.20f);
            Color doughMid  = new Color(0.84f, 0.62f, 0.32f);
            Color doughTop  = new Color(0.92f, 0.74f, 0.44f);
            Color chipDark  = new Color(0.20f, 0.10f, 0.05f);
            Color chipTop   = new Color(0.34f, 0.18f, 0.10f);

            float rMain = variant == 0 ? 2.15f : 1.85f;
            float hMain = variant == 0 ? 1.35f : 1.55f;
            FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(0f, hMain * 0.45f, 0f), new Vector3(rMain, hMain * 0.72f, rMain * 0.92f),
                segs: 9, rings: 3, noiseAmp: 0.14f, seed: seed, minY: -0.25f, maxY: hMain * 1.2f,
                doughBot, doughMid, doughTop);

            // Embedded chunky dark chocolate chips dotting the cookie top and flanks!
            const int chipCount = 9;
            for (int c = 0; c < chipCount; c++)
            {
                float a = (c / (float)chipCount) * (Mathf.PI * 2f) + variant * 0.5f;
                float elev = 0.25f + 0.68f * SceneryNoise.Hash(c, seed, 17);
                float cr = rMain * Mathf.Cos(elev * 1.15f) * (0.85f + 0.18f * SceneryNoise.Hash(c, seed, 23));
                Vector3 cp = new Vector3(Mathf.Cos(a) * cr, hMain * 0.45f + Mathf.Sin(elev * 1.15f) * (hMain * 0.68f), Mathf.Sin(a) * cr * 0.92f);
                FoliageMeshes.AddDiamondPuff(b, cp, new Vector3(0.34f, 0.24f, 0.34f), chipTop, chipDark, chipTop);
            }

            if (variant == 1)
            {
                // Companion smaller cookie nugget tucked beside the main cookie rock.
                FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(1.95f, 0.52f, 0.85f), new Vector3(1.15f, 0.75f, 1.05f),
                    segs: 7, rings: 2, noiseAmp: 0.14f, seed: seed + 131, minY: -0.2f, maxY: 1.3f,
                    doughBot, doughMid, doughTop);
            }

            return b.ToMesh("CookieRock_" + variant);
        }

        static Mesh BuildWaferBridge()
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealWaferBridge();

            var b = new SceneryMeshBuilder();
            // Crafted arched golden crispy wafer-biscuit bridge with chocolate-cream filling & wafer-roll rails!
            Color waferDark = new Color(0.68f, 0.45f, 0.20f);
            Color waferMid  = new Color(0.89f, 0.67f, 0.34f);
            Color waferTop  = new Color(0.96f, 0.80f, 0.48f);
            Color chocCream = new Color(0.30f, 0.14f, 0.07f);
            Color whiteIcing = new Color(0.98f, 0.95f, 0.89f);
            Color candyPink = new Color(0.95f, 0.34f, 0.56f);

            float halfSpan = WaferBridgeSpan * 0.5f;
            const float halfW = 2.15f;
            const int archSegs = 10;

            // Thick biscuit-block end abutments plunged deep into the caramel riverbanks!
            for (int end = -1; end <= 1; end += 2)
            {
                float z0 = end < 0 ? -halfSpan - 1.6f : halfSpan - 0.8f;
                float z1 = end < 0 ? -halfSpan + 0.8f : halfSpan + 1.6f;
                GreenWorldMeshes.AddAxisBox(b, -halfW - 0.55f, halfW + 0.55f, -2.4f, 1.35f, z0, z1, waferDark, waferMid, waferTop);
                GreenWorldMeshes.AddAxisBox(b, -halfW - 0.62f, halfW + 0.62f, 0.35f, 0.72f, z0 - 0.04f, z1 + 0.04f, chocCream, chocCream, chocCream);
            }

            // Gently arched multi-layer wafer deck (bottom wafer -> chocolate cream -> crispy top wafer + grid ridges!).
            for (int i = 0; i < archSegs; i++)
            {
                float u0 = i / (float)archSegs;
                float u1 = (i + 1) / (float)archSegs;
                float z0 = Mathf.Lerp(-halfSpan, halfSpan, u0);
                float z1 = Mathf.Lerp(-halfSpan, halfSpan, u1);
                float y0 = 1.25f + Mathf.Sin(u0 * Mathf.PI) * 1.45f;
                float y1 = 1.25f + Mathf.Sin(u1 * Mathf.PI) * 1.45f;

                Vector3 p0 = new Vector3(0f, y0, z0);
                Vector3 p1 = new Vector3(0f, y1, z1);
                GreenWorldMeshes.AddOrientedBeam(b, p0 - Vector3.up * 0.38f, p1 - Vector3.up * 0.38f, halfW, 0.14f, waferDark, waferMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, p0 - Vector3.up * 0.14f, p1 - Vector3.up * 0.14f, halfW * 0.98f, 0.12f, chocCream, chocCream, Vector3.up);
                Color plankCol = (i & 1) == 0 ? waferTop : waferMid;
                GreenWorldMeshes.AddOrientedBeam(b, p0 + Vector3.up * 0.12f, p1 + Vector3.up * 0.12f, halfW * 1.02f, 0.14f, waferMid, plankCol, Vector3.up);

                // Side wafer-roll balustrade posts & striped candy handrails!
                for (int side = -1; side <= 1; side += 2)
                {
                    float rx = side * (halfW - 0.16f);
                    Vector3 railA = new Vector3(rx, y0 + 1.15f, z0);
                    Vector3 railB = new Vector3(rx, y1 + 1.15f, z1);
                    Color rCol = (i & 1) == 0 ? candyPink : whiteIcing;
                    GreenWorldMeshes.AddOrientedBeam(b, railA, railB, 0.11f, 0.11f, Palette.Darker(rCol, 0.20f), rCol, Vector3.up);

                    if ((i & 1) == 0 || i == archSegs - 1)
                    {
                        FoliageMeshes.AddCylinder(b, new Vector3(rx, y0 + 0.15f, z0), new Vector3(rx, y0 + 1.32f, z0),
                            0.12f, 0.11f, 6, waferDark, waferTop, capTop: true, capBot: false);
                    }
                }
            }

            return b.ToMesh("WaferBridge");
        }

        static Mesh BuildCandyVergeProp(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealCandyVergeProp(variant);

            var b = new SceneryMeshBuilder();
            if (variant == 0)
            {
                // Wrapped twisted-foil hard candy bonbon resting on the frosting verge!
                Color wrapCol = new Color(0.18f, 0.80f, 0.86f);
                Color wrapStripe = new Color(0.98f, 0.96f, 0.86f);
                Color wrapDark = new Color(0.10f, 0.56f, 0.66f);
                FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.42f, 0.44f),
                    segs: 8, rings: 2, noiseAmp: 0.06f, seed: 84101, minY: 0f, maxY: 0.9f, wrapDark, wrapCol, wrapStripe);
                // Flared twisted wrapper wings on both ends!
                FoliageMeshes.AddCylinder(b, new Vector3(-0.52f, 0.42f, 0f), new Vector3(-1.05f, 0.48f, 0f), 0.12f, 0.36f, 5, wrapDark, wrapStripe, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3( 0.52f, 0.42f, 0f), new Vector3( 1.05f, 0.48f, 0f), 0.12f, 0.36f, 5, wrapDark, wrapStripe, true, false);
            }
            else if (variant == 1)
            {
                // Swirled pastel whipped-cream frosting dollop topped with a bright cherry!
                Color creamBot = new Color(0.88f, 0.84f, 0.78f);
                Color creamTop = new Color(0.99f, 0.98f, 0.95f);
                Color cherry   = new Color(0.92f, 0.14f, 0.24f);
                FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.42f, 0f), 0.72f, 0.48f, 8, creamBot, creamTop, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.40f, 0f), new Vector3(0f, 0.82f, 0f), 0.46f, 0.18f, 7, creamBot, creamTop, true, false);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(0f, 0.96f, 0f), new Vector3(0.24f, 0.22f, 0.24f), cherry, Palette.Darker(cherry, 0.32f), Palette.Lighter(cherry, 0.20f));
            }
            else if (variant == 2)
            {
                // Pair of mini bright sugar gumdrops (non-solid verge cluster).
                AddSingleGumdrop(b, new Vector3(-0.34f, -0.08f, 0.12f), 0.46f, 0.62f, 7, new Color(0.98f, 0.52f, 0.16f), 84201);
                AddSingleGumdrop(b, new Vector3( 0.38f, -0.08f, -0.18f), 0.38f, 0.52f, 7, new Color(0.24f, 0.82f, 0.48f), 84209);
            }
            else
            {
                // Fresh peppermint leaf tuft + small crumbled biscuit pebble.
                Color mintDark = new Color(0.14f, 0.56f, 0.36f);
                Color mintLit  = new Color(0.36f, 0.86f, 0.58f);
                for (int leaf = 0; leaf < 4; leaf++)
                {
                    float a = leaf * 1.57f + 0.3f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 side = new Vector3(-d.z, 0f, d.x);
                    Vector3 p0 = Vector3.up * 0.04f;
                    Vector3 pMid = d * 0.42f + Vector3.up * 0.26f;
                    Vector3 pTip = d * 0.84f + Vector3.up * 0.16f;
                    b.AddFlatTriangle(p0, pTip, pMid + side * 0.24f, mintDark, mintLit, mintLit, normalUpBias: 0.45f);
                    b.AddFlatTriangle(p0, pMid - side * 0.24f, pTip, mintDark, mintLit, mintLit, normalUpBias: 0.45f);
                }
            }
            return b.ToMesh("CandyVerge_" + variant);
        }

        /// <summary>Builds a glossy caramel/cream shoreline detail strip around chocolate pools &amp; rivers.</summary>
        public static Mesh BuildChocoPoolSwirlRim(BiomeWorldLayout.BasinSite pool, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealChocoPoolSwirlRim(pool, seed);

            var b = new SceneryMeshBuilder();
            Color caramel = new Color(0.76f, 0.46f, 0.18f);
            Color cream   = new Color(0.96f, 0.89f, 0.74f);
            Color chocMid = new Color(0.32f, 0.15f, 0.07f);

            const int segs = 22;
            float y = pool.SurfaceY + 0.025f;

            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                float w0 = 1f + 0.11f * Mathf.Sin(a0 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a0 * 5f - seed * 0.23f);
                float w1 = 1f + 0.11f * Mathf.Sin(a1 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a1 * 5f - seed * 0.23f);

                Vector3 in0 = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a0) * pool.RadiusX * 0.78f * w0, Mathf.Sin(a0) * pool.RadiusZ * 0.78f * w0, y);
                Vector3 out0 = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a0) * pool.RadiusX * 1.05f * w0, Mathf.Sin(a0) * pool.RadiusZ * 1.05f * w0, y);
                Vector3 in1 = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a1) * pool.RadiusX * 0.78f * w1, Mathf.Sin(a1) * pool.RadiusZ * 0.78f * w1, y);
                Vector3 out1 = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a1) * pool.RadiusX * 1.05f * w1, Mathf.Sin(a1) * pool.RadiusZ * 1.05f * w1, y);

                Color edgeC = (j % 3 == 0) ? cream : caramel;
                if (Vector3.Cross(in1 - in0, out1 - in0).y >= 0f)
                    b.AddFlatQuad(in0, in1, out1, out0, chocMid, chocMid, edgeC, edgeC);
                else
                    b.AddFlatQuad(in0, out0, out1, in1, chocMid, edgeC, edgeC, chocMid);
            }
            return b.ToMesh("ChocoPoolRim");
        }

        // =====================================================================================
        //  2. ROBOTFACTORY MESHES (cool steel greys + industrial orange & teal accents, NO text!)
        // =====================================================================================

        static readonly Color SteelDeep   = new Color(0.20f, 0.23f, 0.28f); // #333B47 heavy structural gunmetal
        static readonly Color SteelMid    = new Color(0.38f, 0.43f, 0.49f); // #616E7D brushed factory steel
        static readonly Color SteelLight  = new Color(0.58f, 0.64f, 0.70f); // #94A3B3 sunlit galvanized steel
        static readonly Color SteelRoof   = new Color(0.30f, 0.35f, 0.42f); // #4D596B corrugated steel roof
        static readonly Color SkylightCol = new Color(0.62f, 0.84f, 0.94f); // north-light saw-tooth clerestory glass
        static readonly Color IndOrange   = new Color(0.92f, 0.42f, 0.12f); // #EB6B1F industrial safety orange
        static readonly Color IndOrangeDk = new Color(0.58f, 0.24f, 0.06f);
        static readonly Color IndTeal     = new Color(0.14f, 0.56f, 0.62f); // #248F9E industrial teal accent
        static readonly Color IndTealDk   = new Color(0.08f, 0.34f, 0.39f);
        static readonly Color HazYellow   = new Color(0.95f, 0.76f, 0.14f); // #F2C224 caution yellow
        static readonly Color HazCharcoal = new Color(0.13f, 0.14f, 0.17f);

        static Mesh BuildFactoryHall(int variant, bool far)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealFactoryHall(variant, far);

            var b = new SceneryMeshBuilder();
            // Iconic industrial hall with asymmetric SAW-TOOTH ROOFS, steel pilasters, teal & orange trim,
            // loading-bay roller doors and rooftop vent ducts — zero text, zero logos!
            float w = variant == 0 ? 18.0f : (variant == 1 ? 15.0f : 21.0f);
            float d = variant == 0 ? 14.0f : (variant == 1 ? 12.0f : 15.0f);
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = variant == 1 ? 6.6f : 7.8f;
            int sawBays = variant == 2 ? 4 : 3;
            float sawH = 2.85f;

            // Concrete plinth + corrugated steel hall body sunk -0.60 m.
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.25f, hw + 0.25f, -0.60f, 0.85f, -hd - 0.25f, hd + 0.25f, SteelDeep, SteelMid, SteelLight);
            GreenWorldMeshes.AddAxisBox(b, -hw, hw, 0.80f, wallH, -hd, hd, SteelDeep, SteelMid, SteelLight);

            // Bold horizontal teal & orange industrial fascia stripes wrapping the upper building eaves.
            Color stripeMain = (variant == 1) ? IndOrange : IndTeal;
            Color stripeDark = (variant == 1) ? IndOrangeDk : IndTealDk;
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.10f, hw + 0.10f, wallH - 1.15f, wallH - 0.22f, -hd - 0.10f, hd + 0.10f,
                stripeDark, stripeMain, Palette.Lighter(stripeMain, 0.12f));

            // Authentic ASYMMETRIC SAW-TOOTH ROOF BAYS running across X!
            float bayW = w / sawBays;
            for (int bay = 0; bay < sawBays; bay++)
            {
                float x0 = -hw + bay * bayW;
                float x1 = x0 + bayW;
                float xPeak = x0 + bayW * 0.22f; // steep glazed north-light face on left, long sloped metal roof on right!
                float yBase = wallH;
                float yPeak = wallH + sawH;

                // Steep clerestory skylight face (-X, +Y): (x0, yBase, -hd) -> (x0, yBase, hd) -> (xPeak, yPeak, hd) -> (xPeak, yPeak, -hd)
                Vector3 lb0 = new Vector3(x0, yBase, -hd - 0.15f);
                Vector3 lb1 = new Vector3(x0, yBase,  hd + 0.15f);
                Vector3 pk0 = new Vector3(xPeak, yPeak, -hd - 0.15f);
                Vector3 pk1 = new Vector3(xPeak, yPeak,  hd + 0.15f);
                Vector3 rb0 = new Vector3(x1, yBase, -hd - 0.15f);
                Vector3 rb1 = new Vector3(x1, yBase,  hd + 0.15f);

                // Steep pale-cyan skylight slope (-X, +Y).
                b.AddFlatQuad(lb0, lb1, pk1, pk0, Palette.Darker(SkylightCol, 0.18f), Palette.Darker(SkylightCol, 0.18f), SkylightCol, SkylightCol);
                // Long corrugated steel back slope (+X, +Y).
                b.AddFlatQuad(pk0, pk1, rb1, rb0, SteelLight, SteelLight, SteelRoof, SteelRoof);

                // Front (+Z) & Back (-Z) triangular saw-tooth gable end cheeks!
                b.AddFlatTriangle(new Vector3(x1, yBase,  hd), new Vector3(xPeak, yPeak,  hd), new Vector3(x0, yBase,  hd), SteelDeep, SteelMid, SteelDeep);
                b.AddFlatTriangle(new Vector3(x0, yBase, -hd), new Vector3(xPeak, yPeak, -hd), new Vector3(x1, yBase, -hd), SteelDeep, SteelMid, SteelDeep);
            }

            if (!far)
            {
                // Vertical exterior structural steel I-beam pilasters along front & back facades.
                for (int p = 0; p <= sawBays; p++)
                {
                    float px = -hw + p * bayW;
                    GreenWorldMeshes.AddAxisBox(b, px - 0.22f, px + 0.22f, 0.50f, wallH,  hd - 0.05f,  hd + 0.34f, SteelDeep, SteelLight, SteelLight);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.22f, px + 0.22f, 0.50f, wallH, -hd - 0.34f, -hd + 0.05f, SteelDeep, SteelLight, SteelLight);
                }

                // Industrial roller-shutter loading bay door + orange safety frame on front (+Z)!
                GreenWorldMeshes.AddAxisBox(b, -3.1f, 3.1f, 0.0f, 4.65f, hd - 0.04f, hd + 0.28f, IndOrangeDk, IndOrange, IndOrange);
                GreenWorldMeshes.AddAxisBox(b, -2.65f, 2.65f, 0.0f, 4.25f, hd + 0.04f, hd + 0.34f, HazCharcoal, SteelDeep, SteelMid);
                // Side industrial conduit pipe + exterior ventilation box.
                FoliageMeshes.AddCylinder(b, new Vector3(hw + 0.45f, 0.2f, -hd * 0.4f), new Vector3(hw + 0.45f, wallH + 1.8f, -hd * 0.4f),
                    0.36f, 0.36f, 6, IndTealDk, IndTeal, capTop: true, capBot: false);
            }

            return b.ToMesh((far ? "FactoryHallFar_" : "FactoryHall_") + variant);
        }

        static Mesh BuildFactoryHallLights(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealFactoryHallLights(variant);

            var b = new SceneryMeshBuilder();
            float w = variant == 0 ? 18.0f : (variant == 1 ? 15.0f : 21.0f);
            float d = variant == 0 ? 14.0f : (variant == 1 ? 12.0f : 15.0f);
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = variant == 1 ? 6.6f : 7.8f;

            // Paired glowing amber warning strip over the loading bay & rooftop corner beacons!
            GreenWorldMeshes.AddAxisBox(b, -2.6f, 2.6f, 4.72f, 5.04f, hd + 0.14f, hd + 0.36f, Color.white, Color.white, Color.white);
            for (int sx = -1; sx <= 1; sx += 2)
                FoliageMeshes.AddDiamondPuff(b, new Vector3(sx * (hw - 0.4f), wallH + 0.55f, hd - 0.2f), new Vector3(0.32f, 0.36f, 0.32f), Color.white, Color.white, Color.white);

            return b.ToMesh("FactoryHallLights_" + variant);
        }

        static Mesh BuildFactoryChimney(int variant, bool includeSteam)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealFactoryChimney(variant, includeSteam);

            var b = new SceneryMeshBuilder();
            int seed = 85100 + variant * 223;
            float totalH = variant == 0 ? 18.5f : 15.0f;
            float rBot = variant == 0 ? 1.85f : 1.55f;
            float rTop = variant == 0 ? 1.05f : 0.92f;

            // Heavy bolted concrete-and-steel base plinth sunk -0.60 m.
            GreenWorldMeshes.AddAxisBox(b, -rBot * 1.28f, rBot * 1.28f, -0.60f, 2.25f, -rBot * 1.28f, rBot * 1.28f, SteelDeep, SteelMid, SteelLight);

            // Tapered steel smokestack with crisp orange & white industrial warning bands near top!
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.10f, 0f), new Vector3(0f, totalH * 0.68f, 0f), rBot, Mathf.Lerp(rBot, rTop, 0.68f), 10, SteelDeep, SteelMid, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, totalH * 0.68f, 0f), new Vector3(0f, totalH * 0.80f, 0f), Mathf.Lerp(rBot, rTop, 0.68f) + 0.04f, Mathf.Lerp(rBot, rTop, 0.80f) + 0.04f, 10, IndOrangeDk, IndOrange, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, totalH * 0.80f, 0f), new Vector3(0f, totalH * 0.90f, 0f), Mathf.Lerp(rBot, rTop, 0.80f) + 0.04f, Mathf.Lerp(rBot, rTop, 0.90f) + 0.04f, 10, SteelMid, SteelLight, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, totalH * 0.90f, 0f), new Vector3(0f, totalH, 0f), Mathf.Lerp(rBot, rTop, 0.90f) + 0.05f, rTop + 0.14f, 10, IndOrangeDk, IndOrange, true, false);

            // Billowing pale-white/cool-grey static steam plume drifting cleanly downwind (+X, +Y)!
            if (includeSteam)
            {
                Color steamBot = new Color(0.68f, 0.74f, 0.80f);
                Color steamMid = new Color(0.84f, 0.88f, 0.92f);
                Color steamTop = new Color(0.95f, 0.97f, 0.99f);
                const int puffs = 6;
                for (int p = 0; p < puffs; p++)
                {
                    float u = p / (float)(puffs - 1);
                    Vector3 pos = new Vector3(
                        u * 8.2f + Mathf.Sin(u * 3.5f) * 0.8f,
                        totalH + 0.85f + Mathf.Pow(u, 0.80f) * 7.8f,
                        u * 3.4f);
                    float r = Mathf.Lerp(1.05f, 3.15f, u);
                    FoliageMeshes.AddOrganicCanopyLobe(b, pos, new Vector3(r * 1.15f, r * 0.82f, r * 0.95f),
                        segs: 7, rings: 2, noiseAmp: 0.16f, seed: seed + p * 47,
                        minY: pos.y - r, maxY: pos.y + r, steamBot, steamMid, steamTop);
                }
            }

            return b.ToMesh("FactoryChimney_" + variant);
        }

        /// <summary>
        /// Builds a width-adaptive overhead industrial lattice Gantry Crane straddling the track
        /// cleanly at clearance 10.6 m (works on 11.5 m Bike, 15 m Car, AND 24 m Tank Steel Yard!).
        /// </summary>
        public static Mesh BuildGantryCraneMesh(float halfWidth, int variant, bool glowPass)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealGantryCraneMesh(halfWidth, variant, glowPass);

            var b = new SceneryMeshBuilder();
            float legX = halfWidth + 4.45f;
            float bridgeY = 10.8f;
            float topY = 12.6f;

            if (glowPass)
            {
                // Glowing amber warning beacons atop both crane towers + underside trolley work lights!
                for (int side = -1; side <= 1; side += 2)
                {
                    FoliageMeshes.AddDiamondPuff(b, new Vector3(side * legX, topY + 0.65f, 0f),
                        new Vector3(0.45f, 0.50f, 0.45f), Color.white, Color.white, Color.white);
                    GreenWorldMeshes.AddAxisBox(b, side * (legX - 1.2f) - 0.8f, side * (legX - 1.2f) + 0.8f,
                        bridgeY - 0.35f, bridgeY - 0.08f, -0.35f, 0.35f, Color.white, Color.white, Color.white);
                }
                float trolleyX = (variant & 1) == 0 ? (halfWidth * 0.34f) : (-halfWidth * 0.34f);
                GreenWorldMeshes.AddAxisBox(b, trolleyX - 1.1f, trolleyX + 1.1f, bridgeY - 0.65f, bridgeY - 0.38f,
                    -0.55f, 0.55f, Color.white, Color.white, Color.white);
                return b.ToMesh("GantryGlow_" + variant);
            }

            Color beamMain = (variant & 1) == 0 ? IndOrange : IndTeal;
            Color beamDark = (variant & 1) == 0 ? IndOrangeDk : IndTealDk;

            // Left & right A-frame steel gantry legs strictly outside both track walls!
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * legX;
                GreenWorldMeshes.AddAxisBox(b, x - 1.15f, x + 1.15f, -0.60f, 1.35f, -2.35f, 2.35f, SteelDeep, SteelMid, SteelLight);
                // Twin splayed A-frame legs rising to the cross-girder bridge.
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 1.1f, -1.85f), new Vector3(x, topY, -0.65f), 0.32f, 0.32f, SteelDeep, SteelMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 1.1f,  1.85f), new Vector3(x, topY,  0.65f), 0.32f, 0.32f, SteelDeep, SteelMid, Vector3.right);
                // Horizontal cross-ties & diagonal bracing.
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 5.2f, -1.35f), new Vector3(x, 5.2f, 1.35f), 0.18f, 0.22f, beamDark, beamMain, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 8.8f, -0.98f), new Vector3(x, 8.8f, 0.98f), 0.18f, 0.22f, beamDark, beamMain, Vector3.up);
            }

            // Twin heavy overhead lattice box-girders spanning across the entire track!
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.4f, legX + 1.4f, bridgeY, bridgeY + 0.52f, -1.15f, 1.15f, beamDark, beamMain, Palette.Lighter(beamMain, 0.14f));
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.4f, legX + 1.4f, topY - 0.45f, topY + 0.10f, -0.95f, 0.95f, SteelDeep, SteelMid, SteelLight);

            // Diagonal truss web struts between bottom & top cross-girders.
            int trussSteps = Mathf.Max(6, Mathf.RoundToInt((legX * 2f) / 3.4f));
            for (int t = 0; t < trussSteps; t++)
            {
                float x0 = Mathf.Lerp(-legX, legX, t / (float)trussSteps);
                float x1 = Mathf.Lerp(-legX, legX, (t + 1) / (float)trussSteps);
                float yA = (t & 1) == 0 ? bridgeY + 0.4f : topY - 0.35f;
                float yB = (t & 1) == 0 ? topY - 0.35f : bridgeY + 0.4f;
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA,  0.85f), new Vector3(x1, yB,  0.85f), 0.11f, 0.11f, beamDark, beamMain, Vector3.forward);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA, -0.85f), new Vector3(x1, yB, -0.85f), 0.11f, 0.11f, beamDark, beamMain, Vector3.forward);
            }

            // Sliding hoist trolley + lifted mechanical claw safely at y >= 8.7 m!
            float tX = (variant & 1) == 0 ? (halfWidth * 0.34f) : (-halfWidth * 0.34f);
            GreenWorldMeshes.AddAxisBox(b, tX - 1.45f, tX + 1.45f, bridgeY - 0.42f, bridgeY + 0.95f, -1.25f, 1.25f, SteelDeep, HazYellow, HazYellow);
            FoliageMeshes.AddCylinder(b, new Vector3(tX - 0.45f, bridgeY - 1.65f, 0f), new Vector3(tX - 0.45f, bridgeY - 0.40f, 0f), 0.07f, 0.07f, 5, SteelDeep, SteelLight, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(tX + 0.45f, bridgeY - 1.65f, 0f), new Vector3(tX + 0.45f, bridgeY - 0.40f, 0f), 0.07f, 0.07f, 5, SteelDeep, SteelLight, false, false);
            GreenWorldMeshes.AddAxisBox(b, tX - 0.72f, tX + 0.72f, bridgeY - 2.05f, bridgeY - 1.55f, -0.45f, 0.45f, IndOrangeDk, IndOrange, HazYellow);

            return b.ToMesh("GantryBody_" + variant);
        }

        static Mesh BuildCatwalkPipeBay(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealCatwalkPipeBay(variant);

            var b = new SceneryMeshBuilder();
            // 8 m roadside industrial catwalk deck + steel safety handrails + bundled teal/orange/steel pipes along +Z!
            float len = CatwalkBayLength;
            float deckY = variant == 0 ? 3.85f : 4.55f;

            // Twin sturdy steel H-columns rooted -0.50 m.
            for (int end = 0; end < 2; end++)
            {
                float z = end == 0 ? 0.35f : len - 0.35f;
                GreenWorldMeshes.AddAxisBox(b, -0.82f, -0.56f, -0.50f, deckY + 0.1f, z - 0.16f, z + 0.16f, SteelDeep, SteelMid, SteelLight);
                GreenWorldMeshes.AddAxisBox(b,  0.56f,  0.82f, -0.50f, deckY + 0.1f, z - 0.16f, z + 0.16f, SteelDeep, SteelMid, SteelLight);
                GreenWorldMeshes.AddAxisBox(b, -0.95f,  0.95f, deckY - 0.34f, deckY - 0.06f, z - 0.18f, z + 0.18f, SteelDeep, SteelMid, SteelLight);
            }

            // Elevated steel-grating catwalk platform + twin safety railings!
            GreenWorldMeshes.AddAxisBox(b, -0.92f, 0.92f, deckY - 0.08f, deckY + 0.12f, 0f, len, SteelDeep, SteelMid, SteelLight, includeBottom: true);
            for (int side = -1; side <= 1; side += 2)
            {
                float rx = side * 0.86f;
                GreenWorldMeshes.AddAxisBox(b, rx - 0.04f, rx + 0.04f, deckY + 0.52f, deckY + 0.60f, 0f, len, SteelDeep, HazYellow, HazYellow);
                GreenWorldMeshes.AddAxisBox(b, rx - 0.05f, rx + 0.05f, deckY + 1.02f, deckY + 1.12f, 0f, len, SteelDeep, HazYellow, HazYellow);
                for (int st = 0; st <= 2; st++)
                {
                    float sz = st * (len * 0.5f);
                    GreenWorldMeshes.AddAxisBox(b, rx - 0.05f, rx + 0.05f, deckY + 0.10f, deckY + 1.14f, sz - 0.05f, sz + 0.05f, SteelDeep, SteelMid, SteelLight);
                }
            }

            // Bundled heavy industrial pipelines running beneath & beside the catwalk (teal, orange & galvanized steel)!
            FoliageMeshes.AddCylinder(b, new Vector3(-0.42f, deckY - 0.72f, 0f), new Vector3(-0.42f, deckY - 0.72f, len), 0.28f, 0.28f, 7, IndTealDk, IndTeal, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3( 0.42f, deckY - 0.72f, 0f), new Vector3( 0.42f, deckY - 0.72f, len), 0.24f, 0.24f, 7, IndOrangeDk, IndOrange, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3( 0.00f, deckY - 1.28f, 0f), new Vector3( 0.00f, deckY - 1.28f, len), 0.34f, 0.34f, 7, SteelDeep, SteelLight, false, false);
            // Pipe flange rings midway.
            FoliageMeshes.AddCylinder(b, new Vector3(-0.42f, deckY - 0.72f, len * 0.48f), new Vector3(-0.42f, deckY - 0.72f, len * 0.52f), 0.36f, 0.36f, 7, SteelDeep, SteelLight, true, true);
            FoliageMeshes.AddCylinder(b, new Vector3( 0.00f, deckY - 1.28f, len * 0.48f), new Vector3( 0.00f, deckY - 1.28f, len * 0.52f), 0.44f, 0.44f, 7, IndOrangeDk, IndOrange, true, true);

            return b.ToMesh("CatwalkPipe_" + variant);
        }

        static Mesh BuildConveyorWithCrates(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealConveyorWithCrates(variant);

            var b = new SceneryMeshBuilder();
            // Raised industrial roller conveyor carrying chunky plain slatted crates & machine housings (NO text!).
            float len = variant == 0 ? 11.5f : 9.0f;
            float hl = len * 0.5f;
            float beltY = 1.65f;
            float beltHW = 1.15f;

            // Angled A-frame steel support legs sunk -0.45 m.
            int supports = variant == 0 ? 3 : 2;
            for (int s = 0; s < supports; s++)
            {
                float sz = Mathf.Lerp(-hl + 1.1f, hl - 1.1f, supports == 1 ? 0.5f : s / (float)(supports - 1));
                GreenWorldMeshes.AddAxisBox(b, -beltHW - 0.14f, -beltHW + 0.14f, -0.45f, beltY, sz - 0.18f, sz + 0.18f, SteelDeep, SteelMid, SteelLight);
                GreenWorldMeshes.AddAxisBox(b,  beltHW - 0.14f,  beltHW + 0.14f, -0.45f, beltY, sz - 0.18f, sz + 0.18f, SteelDeep, SteelMid, SteelLight);
                GreenWorldMeshes.AddAxisBox(b, -beltHW, beltHW, 0.55f, 0.82f, sz - 0.12f, sz + 0.12f, SteelDeep, SteelMid, SteelLight);
            }

            // Teal steel trough side rails + dark ribbed rubber conveyor belt + orange end drive drums!
            GreenWorldMeshes.AddAxisBox(b, -beltHW - 0.20f, -beltHW + 0.04f, beltY - 0.28f, beltY + 0.24f, -hl, hl, IndTealDk, IndTeal, Palette.Lighter(IndTeal, 0.12f));
            GreenWorldMeshes.AddAxisBox(b,  beltHW - 0.04f,  beltHW + 0.20f, beltY - 0.28f, beltY + 0.24f, -hl, hl, IndTealDk, IndTeal, Palette.Lighter(IndTeal, 0.12f));
            GreenWorldMeshes.AddAxisBox(b, -beltHW, beltHW, beltY - 0.18f, beltY + 0.08f, -hl, hl, HazCharcoal, HazCharcoal, new Color(0.20f, 0.22f, 0.26f));
            FoliageMeshes.AddCylinder(b, new Vector3(-beltHW, beltY - 0.06f, -hl), new Vector3(beltHW, beltY - 0.06f, -hl), 0.24f, 0.24f, 8, IndOrangeDk, IndOrange, true, true);
            FoliageMeshes.AddCylinder(b, new Vector3(-beltHW, beltY - 0.06f,  hl), new Vector3(beltHW, beltY - 0.06f,  hl), 0.24f, 0.24f, 8, IndOrangeDk, IndOrange, true, true);

            // 3-4 chunky industrial cargo crates & plain metal robot-chassis boxes riding along the belt!
            Color crateWood = new Color(0.70f, 0.54f, 0.30f);
            Color crateDark = new Color(0.42f, 0.30f, 0.16f);
            int crateCount = variant == 0 ? 4 : 3;
            for (int c = 0; c < crateCount; c++)
            {
                float cz = Mathf.Lerp(-hl + 1.5f, hl - 1.5f, c / (float)Mathf.Max(1, crateCount - 1));
                float cw = (c & 1) == 0 ? 1.55f : 1.30f;
                float ch = (c % 3 == 0) ? 1.35f : 1.05f;
                bool metalCrate = (c % 2 == 1);
                Color cBot = metalCrate ? SteelDeep : crateDark;
                Color cMid = metalCrate ? (c == 1 ? IndOrange : IndTeal) : crateWood;
                Color cTop = Palette.Lighter(cMid, 0.14f);
                GreenWorldMeshes.AddAxisBox(b, -cw * 0.5f, cw * 0.5f, beltY + 0.08f, beltY + 0.08f + ch, cz - cw * 0.5f, cz + cw * 0.5f, cBot, cMid, cTop);
                // Corner reinforcement trim bands (pure geometric framing, zero text!).
                GreenWorldMeshes.AddAxisBox(b, -cw * 0.53f, cw * 0.53f, beltY + 0.08f + ch - 0.14f, beltY + 0.08f + ch + 0.02f, cz - cw * 0.53f, cz + cw * 0.53f, SteelDeep, SteelLight, SteelLight);
            }

            return b.ToMesh("Conveyor_" + variant);
        }

        static Mesh BuildStackedContainers(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealStackedContainers(variant);

            var b = new SceneryMeshBuilder();
            // Corrugated steel shipping containers stacked 2-high / 3-high — STRICTLY NO LOGOS OR TEXT!
            Color[] containerCols =
            {
                new Color(0.14f, 0.52f, 0.58f), // industrial teal
                new Color(0.84f, 0.36f, 0.14f), // safety rust-orange
                new Color(0.28f, 0.40f, 0.56f), // slate steel-blue
                new Color(0.76f, 0.58f, 0.18f)  // muted industrial ochre
            };

            const float cw = 2.65f;
            const float ch = 2.65f;
            const float cl = 6.80f;

            // Bottom row: two parallel shipping containers.
            AddCorrugatedContainer(b, new Vector3(-cw * 0.56f, -0.10f, 0f), cw, ch, cl, containerCols[variant % 4]);
            AddCorrugatedContainer(b, new Vector3( cw * 0.56f, -0.10f, 0.45f), cw, ch, cl, containerCols[(variant + 1) % 4]);

            // Second tier: offset container resting cleanly on top!
            AddCorrugatedContainer(b, new Vector3(variant == 1 ? -cw * 0.52f : 0.15f, ch - 0.12f, -0.35f), cw, ch, cl, containerCols[(variant + 2) % 4]);

            // Variant 2 adds a 3rd-tier high container for dramatic vertical industrial skyline silhouette!
            if (variant == 2)
                AddCorrugatedContainer(b, new Vector3(0.35f, ch * 2f - 0.14f, 0.15f), cw, ch, cl * 0.88f, containerCols[3]);

            return b.ToMesh("Containers_" + variant);
        }

        static void AddCorrugatedContainer(SceneryMeshBuilder b, Vector3 baseCenter, float w, float h, float l, Color bodyCol)
        {
            float hw = w * 0.5f;
            float hl = l * 0.5f;
            Color darkCol = Palette.Darker(bodyCol, 0.34f);
            Color topCol  = Palette.Lighter(bodyCol, 0.14f);

            // Main steel container shell.
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw, baseCenter.x + hw, baseCenter.y, baseCenter.y + h, baseCenter.z - hl, baseCenter.z + hl,
                darkCol, bodyCol, topCol);

            // Heavy steel perimeter frame rails & corner castings.
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw - 0.06f, baseCenter.x + hw + 0.06f, baseCenter.y + h - 0.18f, baseCenter.y + h + 0.04f,
                baseCenter.z - hl - 0.06f, baseCenter.z + hl + 0.06f, SteelDeep, SteelMid, SteelLight);
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw - 0.06f, baseCenter.x + hw + 0.06f, baseCenter.y - 0.02f, baseCenter.y + 0.18f,
                baseCenter.z - hl - 0.06f, baseCenter.z + hl + 0.06f, SteelDeep, SteelMid, SteelLight);

            // 5 raised vertical corrugated steel ribs along both long sides (tactile crafted industrial detail!).
            for (int r = 0; r < 5; r++)
            {
                float rz = Mathf.Lerp(baseCenter.z - hl + 0.85f, baseCenter.z + hl - 0.85f, r / 4f);
                GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw - 0.09f, baseCenter.x + hw + 0.09f,
                    baseCenter.y + 0.22f, baseCenter.y + h - 0.22f, rz - 0.16f, rz + 0.16f, darkCol, topCol, topCol);
            }
        }

        static Mesh BuildRobotArmSculpture(int variant, bool glowPass)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealRobotArmSculpture(variant, glowPass);

            var b = new SceneryMeshBuilder();
            // Giant articulated industrial factory robot arm sculpture (pedestal -> turret -> orange boom ->
            // teal elbow drum -> forearm -> mechanical 3-finger gripper claw + glowing cyan status ring!).
            float reachSign = variant == 0 ? 1f : -1f;
            Vector3 shoulder = new Vector3(0f, 2.55f, 0f);
            Vector3 elbow = new Vector3(reachSign * 1.15f, 6.25f, 1.35f);
            Vector3 wrist = new Vector3(reachSign * 0.55f, 7.15f, 4.75f);

            if (glowPass)
            {
                // Glowing cyan optical ring on elbow drum & status band on turret + gripper sensor!
                FoliageMeshes.AddCylinder(b, elbow - Vector3.right * 0.82f, elbow + Vector3.right * 0.82f, 0.38f, 0.38f, 8, Color.white, Color.white, true, true);
                FoliageMeshes.AddDiamondPuff(b, wrist + Vector3.forward * 0.45f, new Vector3(0.32f, 0.32f, 0.32f), Color.white, Color.white, Color.white);
                return b.ToMesh("RobotArmGlow_" + variant);
            }

            // Heavy octagonal bolted steel base & rotating turret waist!
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.50f, 0f), new Vector3(0f, 0.75f, 0f), 2.15f, 1.95f, 8, SteelDeep, SteelMid, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.72f, 0f), new Vector3(0f, 2.35f, 0f), 1.38f, 1.18f, 8, IndTealDk, IndTeal, true, false);
            GreenWorldMeshes.AddAxisBox(b, -1.05f, 1.05f, 1.95f, 3.10f, -1.15f, 1.05f, SteelDeep, SteelMid, SteelLight);

            // Shoulder joint drum & heavy orange articulated lower boom + chrome hydraulic piston!
            FoliageMeshes.AddCylinder(b, shoulder - Vector3.right * 1.15f, shoulder + Vector3.right * 1.15f, 0.72f, 0.72f, 8, SteelDeep, SteelLight, true, true);
            GreenWorldMeshes.AddOrientedBeam(b, shoulder, elbow, 0.48f, 0.56f, IndOrangeDk, IndOrange, Vector3.right);
            // Hydraulic cylinder piston flanking the boom!
            Vector3 pisA = shoulder + new Vector3(0f, -0.35f, 0.95f);
            Vector3 pisB = Vector3.Lerp(shoulder, elbow, 0.68f) + new Vector3(0f, -0.20f, 0.65f);
            FoliageMeshes.AddCylinder(b, pisA, pisB, 0.22f, 0.16f, 6, SteelDeep, SteelLight, true, true);

            // Teal rotary elbow drum + sleek forearm beam!
            FoliageMeshes.AddCylinder(b, elbow - Vector3.right * 0.76f, elbow + Vector3.right * 0.76f, 0.68f, 0.68f, 8, IndTealDk, IndTeal, true, true);
            GreenWorldMeshes.AddOrientedBeam(b, elbow, wrist, 0.36f, 0.42f, IndOrangeDk, IndOrange, Vector3.up);

            // Wrist collar & chunky 3-jaw industrial mechanical gripper claw!
            FoliageMeshes.AddCylinder(b, wrist - Vector3.forward * 0.32f, wrist + Vector3.forward * 0.42f, 0.52f, 0.46f, 8, SteelDeep, SteelLight, true, true);
            for (int f = 0; f < 3; f++)
            {
                float ang = (f / 3f) * (Mathf.PI * 2f) + 0.52f;
                Vector3 rad = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                Vector3 knuckle = wrist + Vector3.forward * 0.95f + rad * 0.85f;
                Vector3 tip = wrist + Vector3.forward * 1.85f + rad * 0.34f;
                GreenWorldMeshes.AddOrientedBeam(b, wrist + Vector3.forward * 0.35f + rad * 0.32f, knuckle, 0.14f, 0.14f, SteelDeep, HazYellow, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, knuckle, tip, 0.12f, 0.12f, SteelDeep, SteelLight, Vector3.up);
            }

            return b.ToMesh("RobotArm_" + variant);
        }

        static Mesh BuildHalfBuriedGear(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealHalfBuriedGear(variant);

            var b = new SceneryMeshBuilder();
            // Sculptural giant toothed cogwheel half-buried at a dramatic industrial tilt!
            Color rimMain = variant == 0 ? SteelMid : (variant == 1 ? new Color(0.56f, 0.44f, 0.34f) : IndTeal);
            Color rimDark = Palette.Darker(rimMain, 0.38f);
            Color rimSun  = Palette.Lighter(rimMain, 0.18f);

            float outerR = variant == 0 ? 3.25f : (variant == 1 ? 2.55f : 3.85f);
            float innerR = outerR * 0.68f;
            float hubR   = outerR * 0.28f;
            float thick  = 0.52f;
            int teeth    = variant == 1 ? 10 : 12;

            // Tilt the gear so half is buried cleanly in the yard floor and half rises like a dramatic steel arch!
            Quaternion tilt = Quaternion.Euler(variant == 1 ? 68f : 78f, variant * 28f, variant == 2 ? 14f : -12f);
            Vector3 center = new Vector3(0f, outerR * 0.22f, 0f);

            // Outer ring body & central hub axle.
            AddTiltedCylinder(b, center, tilt, outerR * 0.86f, thick, teeth * 2, rimDark, rimMain, rimSun);
            AddTiltedCylinder(b, center, tilt, hubR, thick * 1.45f, 8, SteelDeep, SteelLight, SteelLight);

            // Crisp trapezoidal gear teeth projecting radially around the rim!
            for (int t = 0; t < teeth; t++)
            {
                float a = (t / (float)teeth) * (Mathf.PI * 2f);
                Vector3 dirLocal = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 pIn = center + tilt * (dirLocal * (outerR * 0.78f));
                Vector3 pOut = center + tilt * (dirLocal * (outerR * 1.12f));
                Vector3 upHint = tilt * Vector3.up;
                GreenWorldMeshes.AddOrientedBeam(b, pIn, pOut, outerR * 0.13f, thick * 0.46f, rimDark, rimSun, upHint);
            }

            // Inner cutout ring accent & 4 sturdy radial spokes.
            for (int s = 0; s < 4; s++)
            {
                float a = (s / 4f) * (Mathf.PI * 2f) + 0.35f;
                Vector3 dirLocal = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                GreenWorldMeshes.AddOrientedBeam(b, center + tilt * (dirLocal * hubR), center + tilt * (dirLocal * innerR),
                    0.22f, thick * 0.32f, SteelDeep, SteelLight, tilt * Vector3.up);
            }

            return b.ToMesh("BuriedGear_" + variant);
        }

        static void AddTiltedCylinder(SceneryMeshBuilder b, Vector3 center, Quaternion rot, float radius, float height,
                                      int segs, Color botCol, Color sideCol, Color topCol)
        {
            Vector3 up = rot * Vector3.up;
            Vector3 pBot = center - up * (height * 0.5f);
            Vector3 pTop = center + up * (height * 0.5f);
            FoliageMeshes.AddCylinder(b, pBot, pTop, radius, radius, segs, botCol, sideCol, capTop: true, capBot: true);
        }

        static Mesh BuildWarningBollardBody()
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealWarningBollardBody();

            var b = new SceneryMeshBuilder();
            // Chunky industrial hazard-striped steel bollard post ready for a glowing amber warning beacon cap!
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0f, 0.38f, 0f), 0.34f, 0.28f, 8, SteelDeep, SteelMid, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.36f, 0f), new Vector3(0f, 0.92f, 0f), 0.22f, 0.22f, 8, HazCharcoal, HazCharcoal, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.90f, 0f), new Vector3(0f, 1.38f, 0f), 0.22f, 0.22f, 8, HazYellow, HazYellow, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.36f, 0f), new Vector3(0f, 1.62f, 0f), 0.26f, 0.22f, 8, SteelDeep, SteelLight, true, false);
            return b.ToMesh("WarnBollardBody");
        }

        static Mesh BuildWarningBollardLamp()
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealWarningBollardLamp();

            var b = new SceneryMeshBuilder();
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.62f, 0f), new Vector3(0f, 1.98f, 0f), 0.17f, 0.14f, 6, Color.white, Color.white, true, false);
            return b.ToMesh("WarnBollardLamp");
        }

        static Mesh BuildFactoryVergeProp(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealFactoryVergeProp(variant);

            var b = new SceneryMeshBuilder();
            if (variant == 0)
            {
                // Heavy steel cable spool drum resting on its flange.
                FoliageMeshes.AddCylinder(b, new Vector3(-0.48f, 0.78f, 0f), new Vector3(-0.34f, 0.78f, 0f), 0.78f, 0.78f, 8, IndTealDk, IndTeal, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3( 0.34f, 0.78f, 0f), new Vector3( 0.48f, 0.78f, 0f), 0.78f, 0.78f, 8, IndTealDk, IndTeal, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3(-0.34f, 0.78f, 0f), new Vector3( 0.34f, 0.78f, 0f), 0.56f, 0.56f, 8, HazCharcoal, IndOrangeDk, false, false);
            }
            else if (variant == 1)
            {
                // Pair of plain industrial steel drums (orange & teal, zero text!).
                FoliageMeshes.AddCylinder(b, new Vector3(-0.42f, -0.05f, 0.15f), new Vector3(-0.42f, 1.15f, 0.15f), 0.38f, 0.38f, 8, IndOrangeDk, IndOrange, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3( 0.44f, -0.05f, -0.18f), new Vector3( 0.44f, 1.15f, -0.18f), 0.38f, 0.38f, 8, IndTealDk, IndTeal, true, false);
            }
            else if (variant == 2)
            {
                // Ground-mounted steel pipe manifold elbow & valve wheel.
                FoliageMeshes.AddCylinder(b, new Vector3(-0.65f, -0.15f, 0f), new Vector3(-0.65f, 0.95f, 0f), 0.24f, 0.24f, 7, SteelDeep, SteelMid, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3( 0.65f, -0.15f, 0f), new Vector3( 0.65f, 0.95f, 0f), 0.24f, 0.24f, 7, SteelDeep, SteelMid, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3(-0.65f, 0.85f, 0f), new Vector3( 0.65f, 0.85f, 0f), 0.24f, 0.24f, 7, IndOrangeDk, IndOrange, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.05f, 0f), new Vector3(0f, 1.38f, 0f), 0.08f, 0.08f, 6, SteelDeep, SteelLight, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.36f, 0f), new Vector3(0f, 1.46f, 0f), 0.34f, 0.34f, 8, IndOrangeDk, HazYellow, true, true);
            }
            else
            {
                // Stacked plain slatted wooden/steel factory supply crates.
                Color woodMid = new Color(0.66f, 0.51f, 0.29f);
                Color woodDk  = new Color(0.40f, 0.29f, 0.16f);
                GreenWorldMeshes.AddAxisBox(b, -0.82f, 0.42f, -0.05f, 1.05f, -0.62f, 0.62f, woodDk, woodMid, Palette.Lighter(woodMid, 0.14f));
                GreenWorldMeshes.AddAxisBox(b,  0.15f, 1.15f, -0.05f, 0.82f, -0.42f, 0.58f, SteelDeep, SteelMid, SteelLight);
            }
            return b.ToMesh("FactoryVerge_" + variant);
        }

        // =====================================================================================
        //  SHARED STRIPED TUBE, SPRINKLE CAPSULE & FLOOR-MARKING HELPERS
        // =====================================================================================

        public static readonly Color FloorLineWhite  = new Color(0.76f, 0.79f, 0.84f);
        public static readonly Color FloorLineYellow = new Color(0.88f, 0.70f, 0.16f);
        static readonly Color FloorHazYellow         = new Color(0.90f, 0.72f, 0.14f);
        static readonly Color FloorHazBlack          = new Color(0.13f, 0.14f, 0.17f);

        static void AddOutwardQuad(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                   Color c0, Color c1, Color c2, Color c3, Vector3 outwardRef)
        {
            if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), outwardRef) >= 0f)
                b.AddFlatQuad(v0, v1, v2, v3, c0, c1, c2, c3);
            else
                b.AddFlatQuad(v0, v3, v2, v1, c0, c3, c2, c1);
        }

        static void AddOutwardTri(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2,
                                  Color c0, Color c1, Color c2, Vector3 outwardRef)
        {
            if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), outwardRef) >= 0f)
                b.AddFlatTriangle(v0, v1, v2, c0, c1, c2);
            else
                b.AddFlatTriangle(v0, v2, v1, c0, c2, c1);
        }

        /// <summary>
        /// Adds a crisp 3D rounded candy sprinkle capsule aligned along <paramref name="axis"/>
        /// on a surface with normal <paramref name="up"/> (zero colliders, batched into detailRoot).
        /// </summary>
        public static void AddSprinkleCapsule(SceneryMeshBuilder b, Vector3 center, Vector3 axis, Vector3 up,
                                              float halfLen, float radius, Color col)
        {
            if (axis.sqrMagnitude < 1e-5f) axis = Vector3.forward;
            axis.Normalize();
            if (up.sqrMagnitude < 1e-5f) up = Vector3.up;
            up.Normalize();

            Vector3 right = Vector3.Cross(up, axis);
            if (right.sqrMagnitude < 1e-4f) right = Vector3.Cross(Vector3.right, axis);
            right.Normalize();
            Vector3 orthoUp = Vector3.Cross(axis, right).normalized;

            const int segs = 5;
            Vector3 pNeg = center - axis * halfLen;
            Vector3 pPos = center + axis * halfLen;
            Vector3 tipNeg = pNeg - axis * (radius * 0.92f);
            Vector3 tipPos = pPos + axis * (radius * 0.92f);

            var rNeg = new Vector3[segs];
            var rPos = new Vector3[segs];
            var rDirs = new Vector3[segs];
            for (int s = 0; s < segs; s++)
            {
                float ang = (s / (float)segs) * (Mathf.PI * 2f) + 0.314f;
                Vector3 radial = right * Mathf.Cos(ang) + orthoUp * Mathf.Sin(ang);
                rDirs[s] = radial;
                rNeg[s] = pNeg + radial * radius;
                rPos[s] = pPos + radial * radius;
            }

            Color cLit = Palette.Lighter(col, 0.14f);
            Color cShd = Palette.Darker(col, 0.24f);

            int prevSurf = b.Surface;
            float prevTint = b.SurfaceTint;
            bool prevTurn = b.SurfaceTurn;
            float prevShade = b.SurfaceShade;
            if (SceneryMeshBuilder.BakeSurfaces)
                SetSurf(b, RealLook.HardCandy, 0.16f, false, 0.08f);

            for (int s = 0; s < segs; s++)
            {
                int sNext = (s + 1) % segs;
                Vector3 outDir = (rDirs[s] + rDirs[sNext]).normalized;
                float upDot = Mathf.Clamp01(Vector3.Dot(outDir, orthoUp) * 0.5f + 0.5f);
                Color fCol = Color.Lerp(cShd, cLit, upDot);

                AddOutwardQuad(b, rNeg[s], rPos[s], rPos[sNext], rNeg[sNext], fCol, fCol, fCol, fCol, outDir);
                AddOutwardTri(b, tipPos, rPos[s], rPos[sNext], col, fCol, fCol, axis);
                AddOutwardTri(b, tipNeg, rNeg[sNext], rNeg[s], col, fCol, fCol, -axis);
            }

            if (SceneryMeshBuilder.BakeSurfaces)
                SetSurf(b, prevSurf, prevTint, prevTurn, prevShade);
        }

        /// <summary>Adds a thin upward-facing floor marking quad lifted 2-3 cm above the terrain.</summary>
        public static void AddFloorQuad(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                                        Color col, float liftY = 0.028f)
        {
            p0.y = TrackTerrain.SampleHeight(p0.x, p0.z) + liftY;
            p1.y = TrackTerrain.SampleHeight(p1.x, p1.z) + liftY;
            p2.y = TrackTerrain.SampleHeight(p2.x, p2.z) + liftY;
            p3.y = TrackTerrain.SampleHeight(p3.x, p3.z) + liftY;

            if (Vector3.Cross(p1 - p0, p2 - p0).y >= 0f)
                b.AddFlatQuad(p0, p1, p2, p3, col, col, col, col);
            else
                b.AddFlatQuad(p0, p3, p2, p1, col, col, col, col);
        }

        /// <summary>Adds a thin upward-facing floor marking triangle lifted 2-3 cm above the terrain.</summary>
        public static void AddFloorTriangle(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2,
                                            Color col, float liftY = 0.028f)
        {
            p0.y = TrackTerrain.SampleHeight(p0.x, p0.z) + liftY;
            p1.y = TrackTerrain.SampleHeight(p1.x, p1.z) + liftY;
            p2.y = TrackTerrain.SampleHeight(p2.x, p2.z) + liftY;

            if (Vector3.Cross(p1 - p0, p2 - p0).y >= 0f)
                b.AddFlatTriangle(p0, p1, p2, col, col, col);
            else
                b.AddFlatTriangle(p0, p2, p1, col, col, col);
        }

        /// <summary>
        /// Adds a razor-sharp diagonal yellow-black hazard band of thin flat quads lifted 2.8 cm
        /// above the ground (zero colliders; automatically skips any stripe encroaching on roads/shortcuts).
        /// </summary>
        public static void AddFloorHazardBand(SceneryMeshBuilder b, TrackField field, float roadPad,
                                              Vector3 start, Vector3 end, float width,
                                              float stripePitch = 0.90f, float liftY = 0.028f)
        {
            Vector3 delta = end - start;
            delta.y = 0f;
            float len = delta.magnitude;
            if (len < 0.15f) return;

            Vector3 fwd = delta / len;
            Vector3 right = new Vector3(-fwd.z, 0f, fwd.x);
            float hw = width * 0.5f;
            float pitch = Mathf.Max(0.45f, stripePitch);
            float skew = Mathf.Min(width * 0.58f, pitch * 0.68f);

            bool real = SceneryMeshBuilder.BakeSurfaces;
            int prevSurf = b.Surface;
            float prevTint = b.SurfaceTint;
            bool prevTurn = b.SurfaceTurn;
            float prevShade = b.SurfaceShade;
            if (real)
                SetSurf(b, RealLook.ConcreteFloor, 0.24f, false, 0.10f);

            for (int k = 0; k < 256; k++)
            {
                float s = -skew + k * pitch;
                if (s >= len - 0.01f) break;

                float a0 = Mathf.Clamp(s, 0f, len);
                float a1 = Mathf.Clamp(s + pitch, 0f, len);
                float b0 = Mathf.Clamp(s + skew, 0f, len);
                float b1 = Mathf.Clamp(s + pitch + skew, 0f, len);

                bool hasLeft = (a1 - a0) > 0.02f;
                bool hasRight = (b1 - b0) > 0.02f;
                if (!hasLeft && !hasRight) continue;

                Vector3 midPt = start + fwd * ((a0 + a1 + b0 + b1) * 0.25f);
                if (field != null && (!field.IsClearOfRoad(midPt, roadPad) || !field.IsClearOfShortcut(midPt, 3.2f)))
                    continue;

                Color col = (k & 1) == 0 ? FloorHazYellow : FloorHazBlack;
                float hwL = hw;
                float hwR = hw;
                if (real)
                {
                    int hx = Mathf.RoundToInt(midPt.x * 3.1f);
                    int hz = Mathf.RoundToInt(midPt.z * 3.1f);
                    float chip = SceneryNoise.Hash(hx + k * 7, hz, 913);
                    if (chip > 0.86f)
                        continue; // worn/chipped away paint patch exposing yard concrete
                    float wear = SceneryNoise.Hash(hx, hz + k * 11, 919);
                    col = (k & 1) == 0
                        ? Color.Lerp(new Color(0.90f, 0.70f, 0.15f), new Color(0.54f, 0.44f, 0.20f), wear * 0.40f)
                        : Color.Lerp(new Color(0.14f, 0.15f, 0.17f), new Color(0.28f, 0.28f, 0.29f), wear * 0.32f);
                    // Slightly irregular chipped edge width per stripe
                    hwL = hw * (0.86f + 0.18f * SceneryNoise.Hash(hx, hz, 929));
                    hwR = hw * (0.86f + 0.18f * SceneryNoise.Hash(hx, hz, 937));
                }

                Vector3 l0 = start + fwd * a0 - right * hwL;
                Vector3 l1 = start + fwd * a1 - right * hwL;
                Vector3 r0 = start + fwd * b0 + right * hwR;
                Vector3 r1 = start + fwd * b1 + right * hwR;

                if (hasLeft && hasRight)
                    AddFloorQuad(b, l0, l1, r1, r0, col, liftY);
                else if (hasLeft)
                    AddFloorTriangle(b, l0, l1, r0, col, liftY);
                else
                    AddFloorTriangle(b, l0, r1, r0, col, liftY);
            }

            if (real)
                SetSurf(b, prevSurf, prevTint, prevTurn, prevShade);
        }

        /// <summary>
        /// Adds a crisp 4-sided yellow-black hazard perimeter frame with non-overlapping corners
        /// around a machinery pad.
        /// </summary>
        public static void AddFloorHazardFrame(SceneryMeshBuilder b, TrackField field, float roadPad,
                                               Vector3 center, Quaternion rot, float halfW, float halfL,
                                               float bandWidth, float liftY = 0.028f)
        {
            float bw = Mathf.Max(0.20f, bandWidth);
            float outerW = halfW + bw;
            float zBand = halfL + bw * 0.5f;
            float xBand = halfW + bw * 0.5f;

            // Front & back bands cover the full outer width; left & right bands fit snugly between them (zero corner overlap!).
            AddFloorHazardBand(b, field, roadPad,
                center + rot * new Vector3(-outerW, 0f,  zBand),
                center + rot * new Vector3( outerW, 0f,  zBand), bw, 0.85f, liftY);
            AddFloorHazardBand(b, field, roadPad,
                center + rot * new Vector3( outerW, 0f, -zBand),
                center + rot * new Vector3(-outerW, 0f, -zBand), bw, 0.85f, liftY);
            AddFloorHazardBand(b, field, roadPad,
                center + rot * new Vector3( xBand, 0f, -halfL),
                center + rot * new Vector3( xBand, 0f,  halfL), bw, 0.85f, liftY);
            AddFloorHazardBand(b, field, roadPad,
                center + rot * new Vector3(-xBand, 0f,  halfL),
                center + rot * new Vector3(-xBand, 0f, -halfL), bw, 0.85f, liftY);
        }

        /// <summary>
        /// Adds a crisp solid or dashed painted industrial floor bay line lifted 2.8 cm above the terrain.
        /// </summary>
        public static void AddFloorPaintedLine(SceneryMeshBuilder b, TrackField field, float roadPad,
                                               Vector3 start, Vector3 end, float width, Color col,
                                               bool dashed = false, float dashLen = 2.2f, float gapLen = 1.4f,
                                               float liftY = 0.028f)
        {
            Vector3 delta = end - start;
            delta.y = 0f;
            float len = delta.magnitude;
            if (len < 0.15f) return;

            Vector3 fwd = delta / len;
            Vector3 right = new Vector3(-fwd.z, 0f, fwd.x);
            float hw = width * 0.5f;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            int prevSurf = b.Surface;
            float prevTint = b.SurfaceTint;
            bool prevTurn = b.SurfaceTurn;
            float prevShade = b.SurfaceShade;
            if (real)
            {
                SetSurf(b, RealLook.ConcreteFloor, 0.28f, false, 0.10f);
                col = Color.Lerp(col, new Color(0.45f, 0.44f, 0.40f), 0.24f);
            }

            if (dashed)
            {
                float step = Mathf.Max(0.5f, dashLen + gapLen);
                for (float s = 0f; s < len - 0.15f; s += step)
                {
                    float sEnd = Mathf.Min(s + dashLen, len);
                    if (sEnd - s < 0.15f) continue;
                    Vector3 midPt = start + fwd * ((s + sEnd) * 0.5f);
                    if (field != null && (!field.IsClearOfRoad(midPt, roadPad) || !field.IsClearOfShortcut(midPt, 3.2f)))
                        continue;
                    Color cSeg = col;
                    if (real)
                    {
                        float wear = SceneryNoise.Hash(Mathf.RoundToInt(midPt.x * 2f), Mathf.RoundToInt(midPt.z * 2f), 947);
                        if (wear > 0.90f) continue;
                        cSeg = Palette.Darker(col, wear * 0.22f);
                    }
                    Vector3 p0 = start + fwd * s    - right * hw;
                    Vector3 p1 = start + fwd * sEnd - right * hw;
                    Vector3 p2 = start + fwd * sEnd + right * hw;
                    Vector3 p3 = start + fwd * s    + right * hw;
                    AddFloorQuad(b, p0, p1, p2, p3, cSeg, liftY);
                }
            }
            else
            {
                int segs = Mathf.Max(1, Mathf.CeilToInt(len / (real ? 2.6f : 4.5f)));
                for (int k = 0; k < segs; k++)
                {
                    float s0 = (k / (float)segs) * len;
                    float s1 = ((k + 1) / (float)segs) * len;
                    Vector3 midPt = start + fwd * ((s0 + s1) * 0.5f);
                    if (field != null && (!field.IsClearOfRoad(midPt, roadPad) || !field.IsClearOfShortcut(midPt, 3.2f)))
                        continue;
                    Color cSeg = col;
                    if (real)
                    {
                        float wear = SceneryNoise.Hash(Mathf.RoundToInt(midPt.x * 2.3f), Mathf.RoundToInt(midPt.z * 2.3f), 953 + k);
                        if (wear > 0.89f) continue; // scuffed break in painted bay line
                        cSeg = Palette.Darker(col, wear * 0.24f);
                    }
                    Vector3 p0 = start + fwd * s0 - right * hw;
                    Vector3 p1 = start + fwd * s1 - right * hw;
                    Vector3 p2 = start + fwd * s1 + right * hw;
                    Vector3 p3 = start + fwd * s0 + right * hw;
                    AddFloorQuad(b, p0, p1, p2, p3, cSeg, liftY);
                }
            }

            if (real)
                SetSurf(b, prevSurf, prevTint, prevTurn, prevShade);
        }

        /// <summary>
        /// Adds a crisp non-overlapping painted rectangular bay outline lifted 2.8 cm above the ground.
        /// </summary>
        public static void AddFloorBoxOutline(SceneryMeshBuilder b, TrackField field, float roadPad,
                                              Vector3 center, Quaternion rot, float halfW, float halfL,
                                              float lineWidth, Color col, float liftY = 0.028f)
        {
            float lw = Mathf.Max(0.14f, lineWidth);
            float outerW = halfW + lw;
            float zLine = halfL + lw * 0.5f;
            float xLine = halfW + lw * 0.5f;

            AddFloorPaintedLine(b, field, roadPad,
                center + rot * new Vector3(-outerW, 0f,  zLine),
                center + rot * new Vector3( outerW, 0f,  zLine), lw, col, dashed: false, liftY: liftY);
            AddFloorPaintedLine(b, field, roadPad,
                center + rot * new Vector3(-outerW, 0f, -zLine),
                center + rot * new Vector3( outerW, 0f, -zLine), lw, col, dashed: false, liftY: liftY);
            AddFloorPaintedLine(b, field, roadPad,
                center + rot * new Vector3( xLine, 0f, -halfL),
                center + rot * new Vector3( xLine, 0f,  halfL), lw, col, dashed: false, liftY: liftY);
            AddFloorPaintedLine(b, field, roadPad,
                center + rot * new Vector3(-xLine, 0f, -halfL),
                center + rot * new Vector3(-xLine, 0f,  halfL), lw, col, dashed: false, liftY: liftY);
        }

        internal static void AddStripedTube(SceneryMeshBuilder b, Vector3[] spine, float radius, int segs,
                                            Color colA, Color colB, bool capEnds)
        {
            int count = spine.Length;
            if (count < 2) return;

            var tangents = new Vector3[count];
            var normals = new Vector3[count];
            var binormals = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                Vector3 d = i == 0 ? (spine[1] - spine[0])
                    : (i == count - 1 ? (spine[count - 1] - spine[count - 2]) : (spine[i + 1] - spine[i - 1]));
                tangents[i] = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;
            }

            Vector3 refAx = Mathf.Abs(Vector3.Dot(tangents[0], Vector3.forward)) > 0.92f ? Vector3.right : Vector3.forward;
            normals[0] = Vector3.Cross(refAx, tangents[0]).normalized;
            binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

            for (int i = 1; i < count; i++)
            {
                Quaternion rot = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);
                Vector3 nrm = rot * normals[i - 1];
                nrm -= tangents[i] * Vector3.Dot(nrm, tangents[i]);
                normals[i] = nrm.sqrMagnitude > 1e-6f ? nrm.normalized : normals[i - 1];
                binormals[i] = Vector3.Cross(tangents[i], normals[i]).normalized;
            }

            var rings = new Vector3[count][];
            for (int i = 0; i < count; i++)
            {
                rings[i] = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    Vector3 dir = normals[i] * Mathf.Cos(a) + binormals[i] * Mathf.Sin(a);
                    rings[i][j] = spine[i] + dir * radius;
                }
            }

            for (int i = 0; i < count - 1; i++)
            {
                Color cSeg = (i & 1) == 0 ? colA : colB;
                Color cShade = Palette.Darker(cSeg, 0.14f);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    // Check outward radial direction from spine[i] so winding is ALWAYS strictly outward!
                    Vector3 v0 = rings[i][j];
                    Vector3 v1 = rings[i + 1][j];
                    Vector3 v2 = rings[i + 1][jNext];
                    Vector3 v3 = rings[i][jNext];
                    Vector3 faceCenter = (v0 + v1 + v2 + v3) * 0.25f;
                    Vector3 outRef = faceCenter - (spine[i] + spine[i + 1]) * 0.5f;
                    if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), outRef) >= 0f)
                        b.AddFlatQuad(v0, v1, v2, v3, cShade, cSeg, cSeg, cShade);
                    else
                        b.AddFlatQuad(v0, v3, v2, v1, cShade, cShade, cSeg, cSeg);
                }
            }

            if (capEnds)
            {
                int last = count - 1;
                Vector3 tip = spine[last] + tangents[last] * (radius * 0.55f);
                Color tipC = ((count - 1) & 1) == 0 ? colA : colB;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Vector3 v0 = rings[last][j];
                    Vector3 v1 = rings[last][jNext];
                    if (Vector3.Dot(Vector3.Cross(v0 - tip, v1 - tip), tangents[last]) >= 0f)
                        b.AddFlatTriangle(tip, v0, v1, tipC, tipC, tipC);
                    else
                        b.AddFlatTriangle(tip, v1, v0, tipC, tipC, tipC);
                }
            }
        }

        // =====================================================================================
        //  REAL-LOOK SHARED GEOMETRY HELPERS (used ONLY when SceneryMeshBuilder.BakeSurfaces)
        // =====================================================================================

        internal static void AddSmoothWrappedCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                                      float rBot, float rTop, int segs,
                                                      Color colBot, Color colTop, bool capTop, bool capBot,
                                                      float vOffset = 0f, float uScale = 1f)
        {
            Vector3 axis = topCenter - botCenter;
            float len = axis.magnitude;
            if (len < 1e-6f || segs < 3) return;
            Vector3 up = axis / len;
            Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(refAxis, up).normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;

            float circum = Mathf.PI * (rBot + rTop) * uScale;
            var bot = new Vector3[segs];
            var top = new Vector3[segs];
            var dirs = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                dirs[j] = dir;
                bot[j] = botCenter + dir * rBot;
                top[j] = topCenter + dir * rTop;
            }

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float u0 = (j / (float)segs) * circum;
                float u1 = ((j + 1) / (float)segs) * circum;
                b.AddSmoothQuadWithUV(
                    bot[j], top[j], top[jNext], bot[jNext],
                    dirs[j], dirs[j], dirs[jNext], dirs[jNext],
                    colBot, colTop, colTop, colBot,
                    new Vector2(u0, vOffset), new Vector2(u0, vOffset + len),
                    new Vector2(u1, vOffset + len), new Vector2(u1, vOffset));
                if (capTop)
                    b.AddFlatTriangle(topCenter, top[jNext], top[j], colTop, colTop, colTop);
                if (capBot)
                    b.AddFlatTriangle(botCenter, bot[j], bot[jNext], colBot, colBot, colBot);
            }
        }

        static void AddSmoothOutwardQuadUV(SceneryMeshBuilder b,
                                           Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                           Vector3 n0, Vector3 n1, Vector3 n2, Vector3 n3,
                                           Color c0, Color c1, Color c2, Color c3,
                                           Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3,
                                           Vector3 outRef)
        {
            if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), outRef) >= 0f)
                b.AddSmoothQuadWithUV(v0, v1, v2, v3, n0, n1, n2, n3, c0, c1, c2, c3, uv0, uv1, uv2, uv3);
            else
                b.AddSmoothQuadWithUV(v0, v3, v2, v1, n0, n3, n2, n1, c0, c3, c2, c1, uv0, uv3, uv2, uv1);
        }

        static void AddSmoothOutwardTriUV(SceneryMeshBuilder b,
                                          Vector3 a, Vector3 c1, Vector3 c2,
                                          Vector3 na, Vector3 n1, Vector3 n2,
                                          Color ca, Color col1, Color col2,
                                          Vector2 uva, Vector2 uv1, Vector2 uv2,
                                          Vector3 outRef)
        {
            // Degenerate 4th vertex (c2/c1) is automatically dropped by SceneryMeshBuilder.ToMesh welding,
            // leaving a single crisp smooth-shaded triangle with exact custom photo UV0.
            if (Vector3.Dot(Vector3.Cross(c1 - a, c2 - a), outRef) >= 0f)
                b.AddSmoothQuadWithUV(a, c1, c2, c2, na, n1, n2, n2, ca, col1, col2, col2, uva, uv1, uv2, uv2);
            else
                b.AddSmoothQuadWithUV(a, c2, c1, c1, na, n2, n1, n1, ca, col2, col1, col1, uva, uv2, uv1, uv1);
        }

        static void AddTwistedCandyTube(SceneryMeshBuilder b, Vector3[] spine, float radius, int segs,
                                        float turns, Color colMain, Color colCream, Color colPin,
                                        int seed, bool capEnds)
        {
            int count = spine.Length;
            if (count < 2 || segs < 8) return;

            var tangents = new Vector3[count];
            var normals = new Vector3[count];
            var binormals = new Vector3[count];
            var arcLen = new float[count];

            for (int i = 0; i < count; i++)
            {
                Vector3 d = i == 0 ? (spine[1] - spine[0])
                    : (i == count - 1 ? (spine[count - 1] - spine[count - 2]) : (spine[i + 1] - spine[i - 1]));
                tangents[i] = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;
                if (i > 0) arcLen[i] = arcLen[i - 1] + Vector3.Distance(spine[i], spine[i - 1]);
            }

            Vector3 refAx = Mathf.Abs(Vector3.Dot(tangents[0], Vector3.forward)) > 0.92f ? Vector3.right : Vector3.forward;
            normals[0] = Vector3.Cross(refAx, tangents[0]).normalized;
            binormals[0] = Vector3.Cross(tangents[0], normals[0]).normalized;

            for (int i = 1; i < count; i++)
            {
                Quaternion rot = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);
                Vector3 nrm = rot * normals[i - 1];
                nrm -= tangents[i] * Vector3.Dot(nrm, tangents[i]);
                normals[i] = nrm.sqrMagnitude > 1e-6f ? nrm.normalized : normals[i - 1];
                binormals[i] = Vector3.Cross(tangents[i], normals[i]).normalized;
            }

            float totalLen = Mathf.Max(0.2f, arcLen[count - 1]);
            float circum = Mathf.PI * 2f * radius;
            float phaseSeed = SceneryNoise.Hash(seed, 3, 11) * (Mathf.PI * 2f);
            var rings = new Vector3[count][];
            var ringNorms = new Vector3[count][];

            for (int i = 0; i < count; i++)
            {
                float u = arcLen[i] / totalLen;
                float twist = u * turns * (Mathf.PI * 2f);
                // Smooth continuous hand-pulled swell (zero per-station hash kinks!)
                float pullSwell = 1.0f + 0.032f * Mathf.Sin(u * Mathf.PI * 4.0f + phaseSeed)
                                       + 0.016f * Mathf.Cos(u * Mathf.PI * 7.0f - phaseSeed);
                float rLocal = radius * pullSwell;

                rings[i] = new Vector3[segs];
                ringNorms[i] = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + twist;
                    float oval = 1.0f + 0.025f * Mathf.Sin(a * 2f + u * 4f);
                    Vector3 dir = (normals[i] * Mathf.Cos(a) + binormals[i] * Mathf.Sin(a)).normalized;
                    rings[i][j] = spine[i] + dir * (rLocal * oval);
                    ringNorms[i][j] = dir;
                }
            }

            // Compute exact smooth surface normals along the twisted cylinder so curved specular highlights stay silky!
            for (int i = 0; i < count; i++)
            {
                int iPrev = Mathf.Max(0, i - 1);
                int iNext = Mathf.Min(count - 1, i + 1);
                for (int j = 0; j < segs; j++)
                {
                    int jPrev = (j + segs - 1) % segs;
                    int jNext = (j + 1) % segs;
                    Vector3 dCircum = rings[i][jNext] - rings[i][jPrev];
                    Vector3 dAlong = rings[iNext][j] - rings[iPrev][j];
                    Vector3 n = Vector3.Cross(dAlong, dCircum);
                    Vector3 radial = rings[i][j] - spine[i];
                    if (n.sqrMagnitude > 1e-8f)
                    {
                        if (Vector3.Dot(n, radial) < 0f) n = -n;
                        ringNorms[i][j] = n.normalized;
                    }
                    else
                    {
                        ringNorms[i][j] = radial.sqrMagnitude > 1e-6f ? radial.normalized : normals[i];
                    }
                }
            }

            // Glossy pulled-sugar HardCandy surface (low tint keeps rich culinary colour + high glossy specular!).
            SetSurf(b, RealLook.HardCandy, 0.14f, false, 0.0f);
            for (int i = 0; i < count - 1; i++)
            {
                Vector3 segMid = (spine[i] + spine[i + 1]) * 0.5f;
                float v0 = arcLen[i] * 0.65f;
                float v1 = arcLen[i + 1] * 0.65f;
                b.SurfaceShade = i == 0 ? 0.10f : 0.0f;

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    // Smooth colour ribbons following the 32-side helical twist cleanly!
                    float f = j / (float)segs;
                    Color bandCol;
                    if (f < 0.25f) bandCol = colMain;
                    else if (f < 0.50f) bandCol = colCream;
                    else if (f < 0.59f) bandCol = colPin;
                    else if (f < 0.75f) bandCol = colCream;
                    else if (f < 0.875f) bandCol = colMain;
                    else bandCol = colCream;

                    Vector3 p0 = rings[i][j];
                    Vector3 p1 = rings[i + 1][j];
                    Vector3 p2 = rings[i + 1][jNext];
                    Vector3 p3 = rings[i][jNext];
                    Vector3 n0 = ringNorms[i][j];
                    Vector3 n1 = ringNorms[i + 1][j];
                    Vector3 n2 = ringNorms[i + 1][jNext];
                    Vector3 n3 = ringNorms[i][jNext];
                    Vector3 outRef = ((p0 + p1 + p2 + p3) * 0.25f) - segMid;

                    float u0 = (j / (float)segs) * circum * 0.65f;
                    float u1 = ((j + 1) / (float)segs) * circum * 0.65f;
                    AddSmoothOutwardQuadUV(b, p0, p1, p2, p3, n0, n1, n2, n3,
                        bandCol, bandCol, bandCol, bandCol,
                        new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0),
                        outRef);
                }
            }

            if (capEnds)
            {
                // Smooth 3-ring rounded hemispherical candy tip (never a faceted cone!)
                b.SurfaceShade = 0.0f;
                int last = count - 1;
                Vector3 endCenter = spine[last];
                Vector3 endTang = tangents[last];
                float endTwist = turns * (Mathf.PI * 2f);
                const int capRings = 3;
                var capPts = new Vector3[capRings + 1][];
                var capNrms = new Vector3[capRings + 1][];
                capPts[0] = rings[last];
                capNrms[0] = ringNorms[last];

                for (int cr = 1; cr <= capRings; cr++)
                {
                    float phi = (cr / (float)(capRings + 1)) * (Mathf.PI * 0.5f);
                    float cPhi = Mathf.Cos(phi);
                    float sPhi = Mathf.Sin(phi);
                    capPts[cr] = new Vector3[segs];
                    capNrms[cr] = new Vector3[segs];
                    for (int j = 0; j < segs; j++)
                    {
                        float a = (j / (float)segs) * (Mathf.PI * 2f) + endTwist + cr * 0.08f;
                        Vector3 radDir = (normals[last] * Mathf.Cos(a) + binormals[last] * Mathf.Sin(a)).normalized;
                        Vector3 nDir = (radDir * cPhi + endTang * sPhi).normalized;
                        capPts[cr][j] = endCenter + radDir * (radius * cPhi) + endTang * (radius * 0.85f * sPhi);
                        capNrms[cr][j] = nDir;
                    }
                }

                float vEnd = arcLen[last] * 0.65f;
                for (int cr = 0; cr < capRings; cr++)
                {
                    float vc0 = vEnd + cr * radius * 0.25f;
                    float vc1 = vEnd + (cr + 1) * radius * 0.25f;
                    for (int j = 0; j < segs; j++)
                    {
                        int jNext = (j + 1) % segs;
                        float f = j / (float)segs;
                        Color bandCol = (f < 0.25f || (f >= 0.75f && f < 0.875f)) ? colMain : (f >= 0.50f && f < 0.59f ? colPin : colCream);
                        float u0 = (j / (float)segs) * circum * 0.65f;
                        float u1 = ((j + 1) / (float)segs) * circum * 0.65f;
                        Vector3 outRef = (capNrms[cr][j] + capNrms[cr + 1][jNext]).normalized;
                        AddSmoothOutwardQuadUV(b, capPts[cr][j], capPts[cr + 1][j], capPts[cr + 1][jNext], capPts[cr][jNext],
                            capNrms[cr][j], capNrms[cr + 1][j], capNrms[cr + 1][jNext], capNrms[cr][jNext],
                            bandCol, bandCol, bandCol, bandCol,
                            new Vector2(u0, vc0), new Vector2(u0, vc1), new Vector2(u1, vc1), new Vector2(u1, vc0),
                            outRef);
                    }
                }

                Vector3 tipPos = endCenter + endTang * (radius * 0.85f);
                Vector2 uvTip = new Vector2(circum * 0.32f, vEnd + radius * 0.85f);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float f = j / (float)segs;
                    Color bandCol = (f < 0.25f || (f >= 0.75f && f < 0.875f)) ? colMain : colCream;
                    float u0 = (j / (float)segs) * circum * 0.65f;
                    float u1 = ((j + 1) / (float)segs) * circum * 0.65f;
                    AddSmoothOutwardTriUV(b, tipPos, capPts[capRings][j], capPts[capRings][jNext],
                        endTang, capNrms[capRings][j], capNrms[capRings][jNext],
                        colCream, bandCol, bandCol,
                        uvTip, new Vector2(u0, vEnd + radius * 0.75f), new Vector2(u1, vEnd + radius * 0.75f),
                        endTang);
                }
            }
        }

        internal static void AddIrregularCrumb(SceneryMeshBuilder b, Vector3 center, Vector3 radii,
                                               Color botCol, Color midCol, Color topCol, int seed)
        {
            const int sides = 5;
            var bot = new Vector3[sides];
            var top = new Vector3[sides];
            float phase = SceneryNoise.Hash(seed, 3, 7) * 6.283f;

            for (int j = 0; j < sides; j++)
            {
                float a = phase + (j / (float)sides) * (Mathf.PI * 2f);
                float jr = 0.72f + 0.44f * SceneryNoise.Hash(seed, j, 19);
                float ca = Mathf.Cos(a) * radii.x * jr;
                float sa = Mathf.Sin(a) * radii.z * jr;
                bot[j] = center + new Vector3(ca, -radii.y * 0.12f, sa);

                float shrink = 0.52f + 0.30f * SceneryNoise.Hash(seed, j, 37);
                float hj = radii.y * (0.55f + 0.45f * SceneryNoise.Hash(seed, j, 53));
                top[j] = center + new Vector3(ca * shrink, hj, sa * shrink);
            }

            Vector3 apex = center + new Vector3(
                (SceneryNoise.Hash(seed, 11, 29) - 0.5f) * radii.x * 0.35f,
                radii.y * 1.06f,
                (SceneryNoise.Hash(seed, 13, 41) - 0.5f) * radii.z * 0.35f);

            for (int j = 0; j < sides; j++)
            {
                int jNext = (j + 1) % sides;
                AddOutwardQuad(b, bot[j], top[j], top[jNext], bot[jNext],
                    botCol, midCol, midCol, botCol, (bot[j] + bot[jNext]) * 0.5f - center);
                AddOutwardTri(b, apex, top[jNext], top[j], topCol, midCol, midCol, Vector3.up);
            }
        }

        static void AddRealDoughnut(SceneryMeshBuilder b, Vector3 center, Quaternion rot,
                                    float majorR, float minorR, int ringSegs, int tubeSegs,
                                    Color doughBot, Color doughMid, Color doughLine,
                                    Color glazeCol, Color glazeShade, bool withSprinkles, int seed)
        {
            var pts = new Vector3[ringSegs][];
            var nrms = new Vector3[ringSegs][];
            var glazePts = new Vector3[ringSegs][];

            for (int i = 0; i < ringSegs; i++)
            {
                float a = (i / (float)ringSegs) * (Mathf.PI * 2f);
                // Slightly uneven hand-fried dough radius & plumpness
                float majJ = majorR * (0.95f + 0.10f * SceneryNoise.Hash(i, seed, 5));
                float minJ = minorR * (0.94f + 0.12f * SceneryNoise.Hash(i, seed, 11));
                Vector3 radDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 ringC = radDir * majJ;

                pts[i] = new Vector3[tubeSegs];
                nrms[i] = new Vector3[tubeSegs];
                glazePts[i] = new Vector3[tubeSegs];

                for (int k = 0; k < tubeSegs; k++)
                {
                    float phi = (k / (float)tubeSegs) * (Mathf.PI * 2f);
                    Vector3 outLocal = radDir * Mathf.Cos(phi) + Vector3.up * (Mathf.Sin(phi) * 0.88f);
                    Vector3 nLocal = outLocal.normalized;
                    Vector3 pLocal = ringC + outLocal * minJ;

                    pts[i][k] = center + rot * pLocal;
                    nrms[i][k] = (rot * nLocal).normalized;

                    // Glaze sits slightly thicker on top and dips unevenly down the flanks
                    float dripDip = 0.06f + 0.05f * Mathf.Sin(a * 4f + seed * 0.3f);
                    glazePts[i][k] = center + rot * (ringC + outLocal * (minJ + dripDip));
                }
            }

            float circumRing = Mathf.PI * 2f * majorR;
            float circumTube = Mathf.PI * 2f * minorR;

            for (int i = 0; i < ringSegs; i++)
            {
                int iNext = (i + 1) % ringSegs;
                float u0 = (i / (float)ringSegs) * circumRing;
                float u1 = ((i + 1) / (float)ringSegs) * circumRing;
                float aMid = ((i + 0.5f) / ringSegs) * (Mathf.PI * 2f);
                // Uneven glaze drip line angle per segment
                float dripThreshold = 0.14f + 0.24f * Mathf.Sin(aMid * 3f + seed * 0.7f)
                                    + 0.14f * Mathf.Cos(aMid * 5f - seed * 0.4f);

                for (int k = 0; k < tubeSegs; k++)
                {
                    int kNext = (k + 1) % tubeSegs;
                    float phiMid = ((k + 0.5f) / tubeSegs) * (Mathf.PI * 2f);
                    float sinPhi = Mathf.Sin(phiMid);
                    float v0 = (k / (float)tubeSegs) * circumTube;
                    float v1 = ((k + 1) / (float)tubeSegs) * circumTube;

                    bool glazed = sinPhi > dripThreshold;
                    Vector3 vA = glazed ? glazePts[i][k] : pts[i][k];
                    Vector3 vB = glazed ? glazePts[i][kNext] : pts[i][kNext];
                    Vector3 vC = glazed ? glazePts[iNext][kNext] : pts[iNext][kNext];
                    Vector3 vD = glazed ? glazePts[iNext][k] : pts[iNext][k];
                    Vector3 nAvg = (nrms[i][k] + nrms[i][kNext] + nrms[iNext][kNext] + nrms[iNext][k]).normalized;

                    Color c0, c1;
                    if (glazed)
                    {
                        SetSurf(b, RealLook.Icing, 0.22f, false, sinPhi < dripThreshold + 0.25f ? 0.16f : 0.02f);
                        c0 = sinPhi < dripThreshold + 0.25f ? glazeShade : glazeCol;
                        c1 = glazeCol;
                    }
                    else
                    {
                        // Iconic pale golden equatorial fry line on a real doughnut!
                        bool onFryLine = Mathf.Abs(sinPhi) < 0.30f;
                        float shd = sinPhi < -0.35f ? 0.34f : 0.10f;
                        SetSurf(b, RealLook.Biscuit, 0.46f, false, shd);
                        c0 = onFryLine ? doughLine : (sinPhi < 0f ? doughBot : doughMid);
                        c1 = onFryLine ? doughLine : doughMid;
                    }

                    AddSmoothOutwardQuadUV(b, vA, vB, vC, vD,
                        nrms[i][k], nrms[i][kNext], nrms[iNext][kNext], nrms[iNext][k],
                        c0, c1, c1, c0,
                        new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0),
                        nAvg);
                }
            }

            if (withSprinkles)
            {
                Color[] edibleSprinkles =
                {
                    new Color(0.76f, 0.16f, 0.26f), // raspberry
                    new Color(0.56f, 0.74f, 0.38f), // pistachio
                    new Color(0.92f, 0.78f, 0.26f), // lemon
                    new Color(0.95f, 0.92f, 0.84f), // vanilla cream
                    new Color(0.32f, 0.17f, 0.10f)  // dark chocolate
                };
                int spCount = majorR > 0.8f ? 10 : 5;
                float spRad = Mathf.Clamp(minorR * 0.10f, 0.024f, 0.065f);
                float spHalfL = spRad * 2.4f;
                for (int s = 0; s < spCount; s++)
                {
                    float a = (s / (float)spCount) * (Mathf.PI * 2f) + SceneryNoise.Hash(s, seed, 41) * 0.55f;
                    float phi = Mathf.Lerp(0.85f, 2.28f, SceneryNoise.Hash(s, seed, 47));
                    Vector3 radDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 nLocal = (radDir * Mathf.Cos(phi) + Vector3.up * Mathf.Sin(phi)).normalized;
                    Vector3 tang = new Vector3(-radDir.z, 0f, radDir.x);
                    float yaw = SceneryNoise.Hash(s, seed, 53) * Mathf.PI;
                    Vector3 axisLocal = (tang * Mathf.Cos(yaw) + Vector3.Cross(nLocal, tang) * Mathf.Sin(yaw)).normalized;

                    // The ring is drawn with flat faces, so the sprinkle asks its own face where the glaze is.
                    float ringAt = a / (Mathf.PI * 2f) * ringSegs, tubeAt = phi / (Mathf.PI * 2f) * tubeSegs;
                    int r0 = Mathf.FloorToInt(ringAt), t0 = Mathf.FloorToInt(tubeAt);
                    Vector3[] g0 = glazePts[r0 % ringSegs], g1 = glazePts[(r0 + 1) % ringSegs];
                    Vector3 p00 = g0[t0 % tubeSegs], p01 = g0[(t0 + 1) % tubeSegs], p10 = g1[t0 % tubeSegs], p11 = g1[(t0 + 1) % tubeSegs];
                    Vector3 skin = Vector3.Lerp(Vector3.Lerp(p00, p01, tubeAt - t0), Vector3.Lerp(p10, p11, tubeAt - t0), ringAt - r0);
                    Vector3 face = Vector3.Cross(p01 - p10, p11 - p00).normalized;
                    if (Vector3.Dot(face, rot * nLocal) < 0f) face = -face;
                    Vector3 axis = Vector3.ProjectOnPlane(rot * axisLocal, face).normalized;
                    Color sc = edibleSprinkles[(s + seed) % edibleSprinkles.Length];
                    AddSprinkleCapsule(b, skin + face * (spRad * 0.45f), axis, face, spHalfL, spRad, sc);
                }
            }
        }

        static void AddMeringueSwirl(SceneryMeshBuilder b, Vector3 baseCenter, float radius, float height,
                                     int segs, Color botCol, Color midCol, Color tipCol, int seed,
                                     int surface = RealLook.Meringue, float surfTint = 0.42f)
        {
            const int rings = 4;
            float[] yF = { 0.00f, 0.32f, 0.66f, 0.92f };
            float[] rF = { 1.04f, 0.86f, 0.52f, 0.18f };
            float circum = Mathf.PI * 2f * radius;

            var ringPts = new Vector3[rings][];
            var ringNorms = new Vector3[rings][];
            for (int r = 0; r < rings; r++)
            {
                ringPts[r] = new Vector3[segs];
                ringNorms[r] = new Vector3[segs];
                float twist = r * 0.52f + seed * 0.17f;
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + twist;
                    // Alternating star-nozzle piped flutes
                    float flute = (j & 1) == 0 ? 1.12f : 0.86f;
                    float rr = radius * rF[r] * flute;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    ringPts[r][j] = baseCenter + new Vector3(dir.x * rr, height * yF[r], dir.z * rr);
                    ringNorms[r][j] = (dir + Vector3.up * (0.28f + r * 0.16f)).normalized;
                }
            }

            SetSurf(b, surface, surfTint, false, 0.04f);
            for (int r = 0; r < rings - 1; r++)
            {
                b.SurfaceShade = r == 0 ? 0.24f : 0.04f;
                Color cBot = r == 0 ? botCol : midCol;
                Color cTop = r == rings - 2 ? tipCol : midCol;
                float v0 = height * yF[r];
                float v1 = height * yF[r + 1];
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float u0 = (j / (float)segs) * circum;
                    float u1 = ((j + 1) / (float)segs) * circum;
                    Vector3 p0 = ringPts[r][j];
                    Vector3 p1 = ringPts[r + 1][j];
                    Vector3 p2 = ringPts[r + 1][jNext];
                    Vector3 p3 = ringPts[r][jNext];
                    Vector3 outRef = ((p0 + p1 + p2 + p3) * 0.25f) - (baseCenter + Vector3.up * ((v0 + v1) * 0.5f));
                    AddSmoothOutwardQuadUV(b, p0, p1, p2, p3,
                        ringNorms[r][j], ringNorms[r + 1][j], ringNorms[r + 1][jNext], ringNorms[r][jNext],
                        cBot, cTop, cTop, cBot,
                        new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0),
                        outRef);
                }
            }

            // Curled toasted meringue peak tip
            b.SurfaceShade = 0.0f;
            Vector3 peak = baseCenter + new Vector3(radius * 0.14f, height * 1.06f, -radius * 0.08f);
            int topR = rings - 1;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                AddOutwardTri(b, peak, ringPts[topR][jNext], ringPts[topR][j], tipCol, midCol, midCol, Vector3.up);
            }
        }

        internal static void AddSaggingCable(SceneryMeshBuilder b, Vector3 a, Vector3 end, float sag,
                                             float radius, int segs, Color col)
        {
            if (segs < 2) segs = 2;
            Vector3 prev = a;
            int prevSurf = b.Surface;
            float prevTint = b.SurfaceTint;
            bool prevTurn = b.SurfaceTurn;
            float prevShade = b.SurfaceShade;
            SetSurf(b, RealLook.RubberTile, 0.35f, false, 0.20f);
            Color dark = Palette.Darker(col, 0.28f);

            for (int i = 1; i <= segs; i++)
            {
                float u = i / (float)segs;
                Vector3 cur = Vector3.Lerp(a, end, u);
                cur.y -= Mathf.Sin(u * Mathf.PI) * sag;
                GreenWorldMeshes.AddOrientedBeam(b, prev, cur, radius, radius, dark, col, Vector3.up);
                prev = cur;
            }
            SetSurf(b, prevSurf, prevTint, prevTurn, prevShade);
        }

        internal static void AddFlangedPipe(SceneryMeshBuilder b, Vector3 a, Vector3 end, float radius, int segs,
                                            int surface, float tint, Color colDark, Color colMain,
                                            int flangeCount, bool lagged, Color lagCol)
        {
            Vector3 delta = end - a;
            float len = delta.magnitude;
            if (len < 0.05f) return;
            Vector3 dir = delta / len;

            SetSurf(b, surface, tint, false, 0.10f);
            AddSmoothWrappedCylinder(b, a, end, radius, radius, segs, colDark, colMain, true, true);

            if (lagged && len > 1.2f)
            {
                // Sheet-metal / canvas insulation lagging jacket with dark steel strapping bands
                float lagR = radius + 0.055f;
                Vector3 lagA = a + dir * (len * 0.10f);
                Vector3 lagB = end - dir * (len * 0.10f);
                SetSurf(b, RealLook.WornPlaster, 0.50f, false, 0.08f);
                AddSmoothWrappedCylinder(b, lagA, lagB, lagR, lagR, segs, Palette.Darker(lagCol, 0.18f), lagCol, true, true);

                int straps = Mathf.Clamp(Mathf.RoundToInt(len / 1.8f), 2, 5);
                SetSurf(b, RealLook.RustMetal, 0.65f, false, 0.18f);
                for (int s = 0; s < straps; s++)
                {
                    float su = Mathf.Lerp(0.14f, 0.86f, straps == 1 ? 0.5f : s / (float)(straps - 1));
                    Vector3 sp = Vector3.Lerp(a, end, su);
                    AddSmoothWrappedCylinder(b, sp - dir * 0.04f, sp + dir * 0.04f, lagR + 0.02f, lagR + 0.02f, segs,
                        new Color(0.24f, 0.22f, 0.20f), new Color(0.42f, 0.36f, 0.30f), true, true);
                }
            }

            if (flangeCount > 0)
            {
                float fRad = radius + (lagged ? 0.13f : 0.10f);
                SetSurf(b, RealLook.RustMetal, 0.60f, false, 0.22f);
                for (int f = 0; f < flangeCount; f++)
                {
                    float fu = flangeCount == 1 ? 0.5f : Mathf.Lerp(0.06f, 0.94f, f / (float)(flangeCount - 1));
                    Vector3 fp = Vector3.Lerp(a, end, fu);
                    AddSmoothWrappedCylinder(b, fp - dir * 0.07f, fp + dir * 0.07f, fRad, fRad, segs,
                        new Color(0.26f, 0.22f, 0.19f), new Color(0.48f, 0.40f, 0.33f), true, true);
                }
            }
        }

        // =====================================================================================
        //  REAL-LOOK CANDYCANYON MESH BUILDERS (Macro Food-Photography Confectionery)
        // =====================================================================================

        static void AddCakeRingStrip(SceneryMeshBuilder b, Vector3[] botRing, Vector3[] topRing,
                                     Vector3 centerBot, Vector3 centerTop, float v0, float v1,
                                     Color botCol, Color topCol, float uvScale = 1.0f, float upBias = 0.08f)
        {
            int segs = botRing.Length;
            float runU = 0f;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Vector3 p0 = botRing[j];
                Vector3 p1 = topRing[j];
                Vector3 p2 = topRing[jNext];
                Vector3 p3 = botRing[jNext];

                // Slightly upward-lifted outward normals ensure overhanging cake undersides catch warm sky bounce instead of going black!
                Vector3 n0 = (new Vector3(p0.x - centerBot.x, 0f, p0.z - centerBot.z).normalized + Vector3.up * upBias).normalized;
                Vector3 n1 = (new Vector3(p1.x - centerTop.x, 0f, p1.z - centerTop.z).normalized + Vector3.up * upBias).normalized;
                Vector3 n2 = (new Vector3(p2.x - centerTop.x, 0f, p2.z - centerTop.z).normalized + Vector3.up * upBias).normalized;
                Vector3 n3 = (new Vector3(p3.x - centerBot.x, 0f, p3.z - centerBot.z).normalized + Vector3.up * upBias).normalized;

                float segW = Vector3.Distance(p0, p3);
                float u0 = runU * uvScale;
                float u1 = (runU + segW) * uvScale;
                runU += segW;

                Vector3 outRef = ((p0 + p1 + p2 + p3) * 0.25f) - ((centerBot + centerTop) * 0.5f);
                AddSmoothOutwardQuadUV(b, p0, p1, p2, p3, n0, n1, n2, n3,
                    botCol, topCol, topCol, botCol,
                    new Vector2(u0, v0 * uvScale), new Vector2(u0, v1 * uvScale), new Vector2(u1, v1 * uvScale), new Vector2(u1, v0 * uvScale),
                    outRef);
            }
        }

        // Point on a closed ring of corners: whole numbers are the corners, the rest lies on the way to the next one.
        static Vector3 RingAt(Vector3[] ring, float q)
        {
            int n = ring.Length, j = Mathf.FloorToInt(q);
            float f = q - j;
            j = ((j % n) + n) % n;
            return Vector3.Lerp(ring[j], ring[(j + 1) % n], f);
        }

        // Point on the side of a cake (rings from the foot up) at a height.
        static Vector3 CakeWall(Vector3[][] rings, float q, float y)
        {
            int r = 0;
            while (r + 2 < rings.Length && rings[r + 1][0].y < y) r++;
            float f = Mathf.InverseLerp(rings[r][0].y, rings[r + 1][0].y, y);
            Vector3 p = Vector3.Lerp(RingAt(rings[r], q), RingAt(rings[r + 1], q), f);
            p.y = y;
            return p;
        }

        /// <summary>
        /// Icing that runs over the edge of a cake: it starts on top, rounds the edge and hangs down as one solid tongue. Its
        /// sides and its tip end inside the cake at every height, so no drip ever stands free in the air beside it.
        /// </summary>
        /// <param name="rings">Rings of the cake from the foot up, all with the same number of corners.</param>
        /// <param name="top">The ring it runs over.</param>
        /// <param name="q">Place on that ring (see <see cref="RingAt"/>).</param>
        /// <param name="rise">How much higher the top of the cake is 0.42 m in from the edge.</param>
        /// <param name="far">Half the points, for cakes that are only seen from far away.</param>
        static void AddIcingDrip(SceneryMeshBuilder b, Vector3[][] rings, int top, float q, float halfW, float dropLen, float thick, float rise,
                                 Color colTop, Color colMid, Color colDark, int surface, float surfTint, bool far = false)
        {
            Vector3[] rim = rings[top];
            float edgeR = Mathf.Floor(q), edgeL = Mathf.Ceil(q) - 1f;
            float lenR = Vector3.Distance(RingAt(rim, edgeR), RingAt(rim, edgeR + 1f));
            float lenL = Vector3.Distance(RingAt(rim, edgeL), RingAt(rim, edgeL + 1f));
            Vector3 mid = Vector3.zero;
            for (int j = 0; j < rim.Length; j++) mid += rim[j] / rim.Length;
            Vector3 along = RingAt(rim, q + 0.3f) - RingAt(rim, q - 0.3f);
            Vector3 outDir = new Vector3(along.z, 0f, -along.x).normalized;
            if (Vector3.Dot(outDir, RingAt(rim, q) - mid) < 0f) outDir = -outDir;

            float edgeY = rim[0].y;
            float[] y = { rise + 0.05f, 0.03f, -0.22f, -0.52f * dropLen, -0.86f * dropLen, -dropLen };
            float[] front = { -0.42f, 0.18f, 0.10f + thick * 0.88f, 0.10f + thick * 0.96f, 0.10f + thick * 1.18f, 0f };
            float[] wide = { 0.96f, 1.00f, 0.98f, 0.72f, 0.84f, 0.26f };
            float[] u = { -1f, -0.62f, 0f, 0.62f, 1f };
            if (far)
            {
                y = new[] { y[0], y[1], y[3], y[4], y[5] };
                front = new[] { front[0], 0.10f + thick * 0.70f, front[3], front[4], front[5] };
                wide = new[] { wide[0], wide[1], 0.80f, wide[4], wide[5] };
                u = new[] { -1f, 0f, 1f };
            }
            int rows = y.Length, cols = u.Length, centre = cols / 2;
            var p = new Vector3[rows * cols];
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < cols; k++)
                {
                    float m = u[k] * halfW * wide[r], h = edgeY + y[r];
                    float qk = q + (m >= 0f ? m / lenR : m / lenL);
                    bool side = k == 0 || k == cols - 1;
                    Vector3 at = RingAt(rim, qk);
                    float reach = k == centre ? front[r] : 0.10f + (front[r] - 0.10f) * 0.74f;
                    if (r == 0) { reach = front[0]; if (side) h -= 0.14f; }
                    else if (r == 1) { if (side) { reach = -0.04f; h = edgeY - 0.05f; } }
                    else if (side || r == rows - 1)
                    {
                        float wall = Vector3.Dot(CakeWall(rings, qk, h) - at, outDir) - 0.12f;
                        reach = r == rows - 1 ? wall : Mathf.Min(wall, reach - 0.05f);
                    }
                    Vector3 v = at + outDir * reach;
                    v.y = h;
                    p[r * cols + k] = v;
                }

            // One soft skin: every point is shared by its neighbours.
            var n = new Vector3[p.Length];
            for (int r = 0; r + 1 < rows; r++)
                for (int k = 0; k + 1 < cols; k++)
                {
                    int i = r * cols + k;
                    Vector3 c = Vector3.Cross(p[i + cols + 1] - p[i], p[i + cols] - p[i + 1]);
                    n[i] += c; n[i + 1] += c; n[i + cols] += c; n[i + cols + 1] += c;
                }
            float turn = Vector3.Dot(n[2 * cols + centre], outDir) < 0f ? -1f : 1f;
            var run = new float[rows];
            for (int r = 1; r < rows; r++) run[r] = run[r - 1] - Vector3.Distance(p[r * cols + centre], p[(r - 1) * cols + centre]);
            for (int i = 0; i < n.Length; i++) n[i] = (n[i] * turn).normalized;

            SetSurf(b, surface, surfTint, false, 0.03f);
            for (int r = 0; r + 1 < rows; r++)
            {
                int dark = rows - 2;
                Color ca = r < 2 ? colTop : r < dark ? colMid : colDark, cb = r + 1 < 2 ? colTop : r + 1 < dark ? colMid : colDark;
                for (int k = 0; k + 1 < cols; k++)
                {
                    int i = r * cols + k, j = i + cols;
                    AddSmoothOutwardQuadUV(b, p[i], p[j], p[j + 1], p[i + 1], n[i], n[j], n[j + 1], n[i + 1], ca, cb, cb, ca,
                        new Vector2(u[k] * halfW, run[r]), new Vector2(u[k] * halfW, run[r + 1]), new Vector2(u[k + 1] * halfW, run[r + 1]), new Vector2(u[k + 1] * halfW, run[r]),
                        n[i] + n[j] + n[j + 1] + n[i + 1]);
                }
            }
        }

        static Mesh BuildRealLayeredCakeCliff(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = 81100 + variant * 521 + (far ? 700 : 0);

            // Real patisserie showpiece palette: luminous porous golden sponge, bright pressed cream/jam,
            // glossy milk/dark couverture chocolate with warm bounce-lit undersides (never black!).
            Color crumbBot    = new Color(0.68f, 0.49f, 0.26f);
            Color crumbTop    = new Color(0.84f, 0.64f, 0.36f);
            Color spongeBase  = variant == 3 ? new Color(0.70f, 0.48f, 0.28f)
                              : (variant == 2 ? new Color(0.94f, 0.78f, 0.40f) : new Color(0.92f, 0.72f, 0.38f));
            // Four different cakes: mint icing, strawberry, vanilla with chocolate, and chocolate with cream.
            if (variant == 1) spongeBase = new Color(0.90f, 0.52f, 0.56f);
            else if (variant == 3) spongeBase = new Color(0.44f, 0.27f, 0.17f);
            float spongeTint = variant == 1 ? 0.10f : variant == 3 ? 0.20f : 0.78f;
            int glaze = variant == 2 ? RealLook.Chocolate : RealLook.Icing;
            float glazeTint = variant == 2 ? 0.56f : 0.12f;
            Color spongeEdge  = Palette.Darker(spongeBase, 0.08f);

            // Pressed-out fillings: vanilla buttercream, pistachio cream, lemon curd, raspberry coulis, salted caramel
            Color creamFill = variant == 0 ? new Color(0.95f, 0.62f, 0.72f)  // strawberry cream
                            : variant == 2 ? new Color(0.94f, 0.56f, 0.68f)
                            : variant == 3 ? new Color(0.62f, 0.86f, 0.74f)  // mint cream
                            : new Color(0.98f, 0.94f, 0.86f);
            Color creamShd  = Palette.Darker(creamFill, 0.07f);

            Color jamFill   = variant == 3 ? new Color(0.78f, 0.49f, 0.21f) // salted caramel
                            : new Color(0.74f, 0.19f, 0.29f);               // rich raspberry jam
            Color jamShd    = Palette.Darker(jamFill, 0.12f);

            // Luminous poured couverture chocolate glaze (rich cocoa even on shaded overhangs!)
            Color chocoTop  = variant == 0 ? new Color(0.56f, 0.86f, 0.72f)
                            : variant == 1 ? new Color(0.95f, 0.52f, 0.66f)
                            : variant == 2 ? new Color(0.44f, 0.25f, 0.13f) : new Color(0.97f, 0.91f, 0.84f);
            Color chocoMid  = Palette.Darker(chocoTop, 0.08f);
            Color chocoDark = Palette.Darker(chocoTop, 0.15f);

            const int segs = 12;
            float rx = variant == 0 ? 10.2f : (variant == 1 ? 9.4f : (variant == 2 ? 11.2f : 10.0f));
            float rz = variant == 0 ? 5.8f  : (variant == 1 ? 6.4f : (variant == 2 ? 5.4f  : 6.0f));
            float height = variant == 0 ? 11.2f : (variant == 1 ? 14.0f : (variant == 2 ? 9.4f : 12.6f));

            var poly = new Vector2[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.25f;
                float lobe = 1.0f + 0.14f * Mathf.Sin(a * 3f + variant * 1.1f)
                                  + 0.08f * Mathf.Cos(a * 5f - variant * 0.7f);
                lobe *= 0.93f + 0.14f * SceneryNoise.Hash(j, seed, 7);
                poly[j] = new Vector2(Mathf.Cos(a) * rx * lobe, Mathf.Sin(a) * rz * lobe);
            }

            // Concentric cake rings with bulging cream & jam seams pressed out between porous Sponge layers!
            float[] yFrac  = { -0.22f, 0.06f, 0.31f, 0.36f, 0.41f, 0.62f, 0.67f, 0.72f, 0.89f, 1.00f };
            float[] rScale = {  1.58f, 1.16f, 1.01f, 1.09f, 0.99f, 0.96f, 1.05f, 0.94f, 0.92f, 1.04f };
            int ringCount = yFrac.Length;
            var rings = new Vector3[ringCount][];

            for (int r = 0; r < ringCount; r++)
            {
                rings[r] = new Vector3[segs];
                float y = yFrac[r] * height;
                bool isBulge = (r == 3 || r == 6);
                for (int j = 0; j < segs; j++)
                {
                    float jr = isBulge
                        ? (0.94f + 0.14f * SceneryNoise.Hash(r * 19 + j, seed, 23))
                        : (0.96f + 0.08f * SceneryNoise.Hash(r * 17 + j, seed, 19));
                    rings[r][j] = new Vector3(poly[j].x * rScale[r] * jr, y, poly[j].y * rScale[r] * jr);
                }
            }

            // Strip 0: biscuit crumb foot talus (light SurfaceShade so foot never turns dark)
            SetSurf(b, RealLook.Biscuit, 0.62f, false, 0.08f);
            AddCakeRingStrip(b, rings[0], rings[1], Vector3.up * (yFrac[0] * height), Vector3.up * (yFrac[1] * height),
                yFrac[0] * height, yFrac[1] * height, crumbBot, crumbTop, uvScale: 0.72f, upBias: 0.24f);

            // Strip 1: bottom sponge tier — macro UV scale (0.54x) + high SurfaceTint (0.78) so sponge pores read clearly!
            SetSurf(b, RealLook.Sponge, spongeTint, false, 0.02f);
            AddCakeRingStrip(b, rings[1], rings[2], Vector3.up * (yFrac[1] * height), Vector3.up * (yFrac[2] * height),
                yFrac[1] * height, yFrac[2] * height, spongeEdge, spongeBase, uvScale: 0.54f, upBias: 0.12f);

            // Strips 2-3: bulging pressed-out Icing / cream layer (light SurfaceShade on underside!)
            SetSurf(b, RealLook.Icing, 0.28f, false, 0.03f);
            AddCakeRingStrip(b, rings[2], rings[3], Vector3.up * (yFrac[2] * height), Vector3.up * (yFrac[3] * height),
                yFrac[2] * height, yFrac[3] * height, creamShd, creamFill, uvScale: 0.80f, upBias: 0.14f);
            SetSurf(b, RealLook.Icing, 0.28f, false, 0.0f);
            AddCakeRingStrip(b, rings[3], rings[4], Vector3.up * (yFrac[3] * height), Vector3.up * (yFrac[4] * height),
                yFrac[3] * height, yFrac[4] * height, creamFill, creamShd, uvScale: 0.80f, upBias: 0.22f);

            // Strip 4: middle porous sponge tier
            SetSurf(b, RealLook.Sponge, spongeTint, false, 0.02f);
            AddCakeRingStrip(b, rings[4], rings[5], Vector3.up * (yFrac[4] * height), Vector3.up * (yFrac[5] * height),
                yFrac[4] * height, yFrac[5] * height, spongeEdge, spongeBase, uvScale: 0.54f, upBias: 0.12f);

            // Strips 5-6: bulging pressed-out raspberry jam / salted caramel layer
            SetSurf(b, RealLook.HardCandy, 0.16f, false, 0.04f);
            AddCakeRingStrip(b, rings[5], rings[6], Vector3.up * (yFrac[5] * height), Vector3.up * (yFrac[6] * height),
                yFrac[5] * height, yFrac[6] * height, jamShd, jamFill, uvScale: 0.75f, upBias: 0.14f);
            SetSurf(b, RealLook.HardCandy, 0.16f, false, 0.0f);
            AddCakeRingStrip(b, rings[6], rings[7], Vector3.up * (yFrac[6] * height), Vector3.up * (yFrac[7] * height),
                yFrac[6] * height, yFrac[7] * height, jamFill, jamShd, uvScale: 0.75f, upBias: 0.22f);

            // Strip 7: upper porous sponge tier (gentle shade beneath overhanging chocolate glaze)
            SetSurf(b, RealLook.Sponge, spongeTint, false, 0.04f);
            AddCakeRingStrip(b, rings[7], rings[8], Vector3.up * (yFrac[7] * height), Vector3.up * (yFrac[8] * height),
                yFrac[7] * height, yFrac[8] * height, spongeBase, spongeEdge, uvScale: 0.54f, upBias: 0.14f);

            // Strip 8 + domed top cap: thick poured Chocolate glaze (light underside shade so it reads rich cocoa!)
            SetSurf(b, glaze, glazeTint, false, 0.04f);
            AddCakeRingStrip(b, rings[8], rings[9], Vector3.up * (yFrac[8] * height), Vector3.up * (yFrac[9] * height),
                yFrac[8] * height, yFrac[9] * height, chocoDark, chocoMid, uvScale: 0.85f, upBias: 0.16f);

            // Domed poured chocolate plateau (2 concentric top rings so sunlight catches a curved glossy pour!)
            SetSurf(b, glaze, glazeTint, false, 0.0f);
            var midTop = new Vector3[segs];
            Vector3 capCenter = new Vector3(0f, height + 0.92f, 0f);
            for (int j = 0; j < segs; j++)
            {
                Vector3 rim = rings[9][j];
                midTop[j] = new Vector3(rim.x * 0.56f, height + 0.68f, rim.z * 0.56f);
            }
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Vector3 r0 = rings[9][j];
                Vector3 r1 = rings[9][jNext];
                Vector3 m0 = midTop[j];
                Vector3 m1 = midTop[jNext];
                Vector3 nr0 = (new Vector3(r0.x, 0f, r0.z).normalized * 0.45f + Vector3.up).normalized;
                Vector3 nr1 = (new Vector3(r1.x, 0f, r1.z).normalized * 0.45f + Vector3.up).normalized;
                Vector3 nm0 = (new Vector3(m0.x, 0f, m0.z).normalized * 0.16f + Vector3.up).normalized;
                Vector3 nm1 = (new Vector3(m1.x, 0f, m1.z).normalized * 0.16f + Vector3.up).normalized;

                AddSmoothOutwardQuadUV(b, r0, m0, m1, r1, nr0, nm0, nm1, nr1,
                    chocoMid, chocoTop, chocoTop, chocoMid,
                    new Vector2(r0.x, r0.z), new Vector2(m0.x, m0.z), new Vector2(m1.x, m1.z), new Vector2(r1.x, r1.z),
                    Vector3.up);
                AddSmoothOutwardTriUV(b, capCenter, m1, m0, Vector3.up, nm1, nm0,
                    chocoTop, chocoTop, chocoTop,
                    Vector2.zero, new Vector2(m1.x, m1.z), new Vector2(m0.x, m0.z),
                    Vector3.up);
            }

            // Abundant uneven poured Chocolate tongues + secondary companion drips + oozing jam/cream drips!
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Vector3 rim0 = rings[9][j];
                Vector3 rim1 = rings[9][jNext];
                Vector3 rimMid = (rim0 + rim1) * 0.5f;
                float segW = Vector3.Distance(rim0, rim1);

                float hRoll = SceneryNoise.Hash(j, seed, 47);
                float tongueLen = (j & 1) == 0
                    ? Mathf.Lerp(2.8f, 5.8f, hRoll)
                    : Mathf.Lerp(1.4f, 3.2f, hRoll);

                float tongueHalfW = segW * Mathf.Lerp(0.30f, 0.46f, SceneryNoise.Hash(j, seed, 53)) * (far ? 0.78f : 1f);
                AddIcingDrip(b, rings, 9, j + 0.5f, tongueHalfW, tongueLen, 0.48f, 0.65f / new Vector2(rimMid.x, rimMid.z).magnitude, chocoTop, chocoMid, chocoDark, glaze, glazeTint, far);

                // Companion secondary chocolate drip hanging at the rim vertex between main tongues!
                float secLen = Mathf.Lerp(1.1f, 3.4f, SceneryNoise.Hash(j, seed, 59));
                AddIcingDrip(b, rings, 9, j, segW * 0.22f, secLen, 0.36f, 0.65f / new Vector2(rim0.x, rim0.z).magnitude - 0.03f, chocoTop, chocoMid, chocoDark, glaze, glazeTint, far);

                if (!far)
                {
                    // Oozing raspberry jam / cream drip squeezing down from the middle cake filling seams!
                    if ((j % 2) == 0)
                    {
                        AddIcingDrip(b, rings, 6, j + 0.5f, segW * 0.18f, Mathf.Lerp(0.85f, 1.95f, SceneryNoise.Hash(j, seed, 63)),
                            0.24f, 0.24f, jamFill, jamFill, jamShd, RealLook.HardCandy, 0.16f);
                    }
                    else
                    {
                        AddIcingDrip(b, rings, 3, j + 0.5f, segW * 0.20f, Mathf.Lerp(0.65f, 1.45f, SceneryNoise.Hash(j, seed, 65)),
                            0.26f, 0.24f, creamFill, creamFill, creamShd, RealLook.Icing, 0.26f);
                    }
                }
            }

            if (!far)
            {
                // Generous crumbled Sponge, Biscuit & Chocolate chunks spilled all around the cliff foot!
                for (int c = 0; c < 18; c++)
                {
                    float ca = (c / 18f) * (Mathf.PI * 2f) + SceneryNoise.Hash(c, seed, 61) * 0.38f;
                    float cr = 1.06f + 0.44f * SceneryNoise.Hash(c, seed, 67);
                    Vector3 cp = new Vector3(Mathf.Cos(ca) * rx * cr, 0.06f, Mathf.Sin(ca) * rz * cr);
                    float sz = (c % 3 == 0)
                        ? (0.72f + 0.65f * SceneryNoise.Hash(c, seed, 71))
                        : (0.34f + 0.42f * SceneryNoise.Hash(c, seed, 73));
                    int kind = c % 3;
                    if (kind == 0)
                    {
                        SetSurf(b, RealLook.Sponge, spongeTint, false, 0.04f);
                        AddIrregularCrumb(b, cp, new Vector3(sz * 1.18f, sz * 0.72f, sz * 0.96f),
                            spongeEdge, spongeBase, spongeBase, seed + 400 + c * 17);
                    }
                    else if (kind == 1)
                    {
                        SetSurf(b, RealLook.Biscuit, 0.62f, false, 0.06f);
                        AddIrregularCrumb(b, cp, new Vector3(sz * 1.12f, sz * 0.65f, sz * 0.94f),
                            crumbBot, crumbTop, crumbTop, seed + 400 + c * 17);
                    }
                    else
                    {
                        SetSurf(b, glaze, glazeTint, false, 0.05f);
                        AddIrregularCrumb(b, cp, new Vector3(sz * 1.05f, sz * 0.52f, sz * 0.88f),
                            chocoDark, chocoMid, chocoTop, seed + 400 + c * 17);
                    }
                }

                // Stepped lower cake terrace shoulder with visible porous Sponge + cream + poured Chocolate drips!
                int btSegs = 8;
                float btRx = rx * 0.54f;
                float btRz = rz * 0.58f;
                float btH = height * 0.48f;
                Vector3 btOff = new Vector3((variant == 1 ? -1f : 1f) * rx * 0.52f, 0f, (variant == 2 ? -1f : 1f) * rz * 0.28f);

                float[] btY = { -0.28f, 0.08f, 0.46f, 0.58f, 0.88f, 1.00f };
                float[] btS = {  1.48f, 1.16f, 1.01f, 1.08f, 0.95f, 1.05f };
                var btRings = new Vector3[btY.Length][];
                for (int br = 0; br < btY.Length; br++)
                {
                    btRings[br] = new Vector3[btSegs];
                    for (int bj = 0; bj < btSegs; bj++)
                    {
                        float ba = (bj / (float)btSegs) * (Mathf.PI * 2f) + variant * 0.6f;
                        float bl = 0.92f + 0.16f * SceneryNoise.Hash(br * 13 + bj, seed + 307, 11);
                        btRings[br][bj] = btOff + new Vector3(Mathf.Cos(ba) * btRx * btS[br] * bl, btY[br] * btH, Mathf.Sin(ba) * btRz * btS[br] * bl);
                    }
                }
                SetSurf(b, RealLook.Biscuit, 0.62f, false, 0.08f);
                AddCakeRingStrip(b, btRings[0], btRings[1], btOff + Vector3.up * (btY[0] * btH), btOff + Vector3.up * (btY[1] * btH), btY[0] * btH, btY[1] * btH, crumbBot, crumbTop, 0.72f, 0.20f);
                SetSurf(b, RealLook.Sponge, spongeTint, false, 0.02f);
                AddCakeRingStrip(b, btRings[1], btRings[2], btOff + Vector3.up * (btY[1] * btH), btOff + Vector3.up * (btY[2] * btH), btY[1] * btH, btY[2] * btH, spongeEdge, spongeBase, 0.54f, 0.12f);
                SetSurf(b, RealLook.Icing, 0.28f, false, 0.03f);
                AddCakeRingStrip(b, btRings[2], btRings[3], btOff + Vector3.up * (btY[2] * btH), btOff + Vector3.up * (btY[3] * btH), btY[2] * btH, btY[3] * btH, creamShd, creamFill, 0.80f, 0.16f);
                SetSurf(b, RealLook.Sponge, spongeTint, false, 0.03f);
                AddCakeRingStrip(b, btRings[3], btRings[4], btOff + Vector3.up * (btY[3] * btH), btOff + Vector3.up * (btY[4] * btH), btY[3] * btH, btY[4] * btH, spongeEdge, spongeBase, 0.54f, 0.14f);
                SetSurf(b, glaze, glazeTint, false, 0.04f);
                AddCakeRingStrip(b, btRings[4], btRings[5], btOff + Vector3.up * (btY[4] * btH), btOff + Vector3.up * (btY[5] * btH), btY[4] * btH, btY[5] * btH, chocoDark, chocoTop, 0.85f, 0.16f);

                Vector3 btCap = btOff + Vector3.up * (btH + 0.42f);
                SetSurf(b, glaze, glazeTint, false, 0.0f);
                for (int bj = 0; bj < btSegs; bj++)
                {
                    int bjNext = (bj + 1) % btSegs;
                    AddOutwardTri(b, btCap, btRings[5][bjNext], btRings[5][bj], chocoTop, chocoMid, chocoMid, Vector3.up);
                    AddIcingDrip(b, btRings, 5, bj + 0.5f, 0.92f, Mathf.Lerp(1.2f, 2.8f, SceneryNoise.Hash(bj, seed + 419, 17)),
                        0.34f, 0.04f, chocoTop, chocoMid, chocoDark, glaze, glazeTint);
                }

                // Scattered sponge/biscuit crumbs resting on top of the lower terrace ledge too!
                for (int tc = 0; tc < 5; tc++)
                {
                    float ta = tc * 1.25f + variant * 0.8f;
                    Vector3 tp = btOff + new Vector3(Mathf.Cos(ta) * btRx * 0.58f, btH + 0.18f, Mathf.Sin(ta) * btRz * 0.58f);
                    SetSurf(b, (tc & 1) == 0 ? RealLook.Sponge : RealLook.Biscuit, 0.72f, false, 0.04f);
                    AddIrregularCrumb(b, tp, new Vector3(0.42f, 0.24f, 0.36f), crumbBot, spongeBase, spongeBase, seed + 550 + tc * 19);
                }

                // Pastry-chef plateau garnish: piped Meringue kisses, angled crispy Wafer shards & edible sprinkles!
                AddMeringueSwirl(b, new Vector3(-rx * 0.24f, height + 0.62f, rz * 0.16f), 1.05f, 1.45f, 8,
                    new Color(0.84f, 0.78f, 0.68f), new Color(0.96f, 0.93f, 0.86f), new Color(0.86f, 0.68f, 0.42f), seed + 701);
                AddMeringueSwirl(b, new Vector3(rx * 0.22f, height + 0.56f, -rz * 0.18f), 0.88f, 1.20f, 8,
                    new Color(0.82f, 0.78f, 0.68f), creamFill, new Color(0.96f, 0.93f, 0.86f), seed + 719);

                // Crisp angled Wafer shards pressed into the poured chocolate top
                SetSurf(b, RealLook.Wafer, 0.58f, false, 0.08f);
                Color wDk = new Color(0.62f, 0.42f, 0.20f);
                Color wLt = new Color(0.88f, 0.66f, 0.36f);
                GreenWorldMeshes.AddOrientedBeam(b,
                    new Vector3(rx * 0.04f, height + 0.45f, rz * 0.12f),
                    new Vector3(rx * 0.14f, height + 2.35f, rz * 0.22f), 0.85f, 0.10f, wDk, wLt, Vector3.right);

                Color[] garnishCols =
                {
                    new Color(0.74f, 0.16f, 0.26f),
                    new Color(0.56f, 0.74f, 0.40f),
                    new Color(0.92f, 0.78f, 0.28f),
                    new Color(0.94f, 0.90f, 0.80f)
                };
                for (int sp = 0; sp < 4; sp++)
                {
                    float sa = sp * 1.55f + variant * 0.7f;
                    float sr = 1.9f + 2.4f * SceneryNoise.Hash(sp, seed, 71);
                    Vector3 spPos = new Vector3(Mathf.Cos(sa) * sr * 1.15f, height + 0.68f, Mathf.Sin(sa) * sr * 0.68f);
                    Vector3 spDir = new Vector3(Mathf.Cos(sa + 0.9f), 0f, Mathf.Sin(sa + 0.9f)).normalized;
                    AddSprinkleCapsule(b, spPos, spDir, Vector3.up, halfLen: 0.42f, radius: 0.16f, garnishCols[(sp + variant) % garnishCols.Length]);
                }
            }

            return b.ToMesh((far ? "CakeCliffFar_" : "CakeCliff_") + variant);
        }

        static Mesh BuildRealCandyCanePost(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 81500 + variant * 97;

            // Rich pulled-sugar culinary hues (no neon plastic)
            Color colMain, colPin;
            Color colCream = new Color(0.96f, 0.93f, 0.87f);
            if (variant == 0)
            {
                colMain = new Color(0.74f, 0.14f, 0.22f); // deep raspberry
                colPin  = new Color(0.46f, 0.08f, 0.14f); // dark berry thread
            }
            else if (variant == 1)
            {
                colMain = new Color(0.38f, 0.66f, 0.44f); // natural pistachio mint
                colPin  = new Color(0.72f, 0.44f, 0.18f); // caramel thread
            }
            else
            {
                colMain = new Color(0.84f, 0.56f, 0.18f); // golden caramel-lemon
                colPin  = new Color(0.70f, 0.16f, 0.24f); // raspberry thread
            }

            const int stemSteps = 10;
            const int hookSteps = 16;
            int totalPts = stemSteps + hookSteps;
            var spine = new Vector3[totalPts];
            float stemH = variant == 1 ? 3.85f : 3.45f;
            float hookR = 0.72f;

            for (int i = 0; i < stemSteps; i++)
            {
                float u = i / (float)(stemSteps - 1);
                float wobX = Mathf.Sin(u * 3.14f + variant) * 0.025f;
                float wobZ = Mathf.Cos(u * 2.80f - variant) * 0.020f;
                spine[i] = new Vector3(wobX, Mathf.Lerp(-0.35f, stemH, u), wobZ);
            }
            for (int h = 1; h <= hookSteps; h++)
            {
                float ang = (h / (float)hookSteps) * (Mathf.PI * 1.08f);
                spine[stemSteps - 1 + h] = new Vector3(
                    hookR * (1f - Mathf.Cos(ang)),
                    stemH + Mathf.Sin(ang) * hookR,
                    Mathf.Sin(ang * 2f) * 0.025f);
            }

            AddTwistedCandyTube(b, spine, radius: 0.23f, segs: 32, turns: 2.2f, colMain, colCream, colPin, seed, capEnds: true);

            // Small crumbled biscuit/sugar footing where the cane enters the ground
            SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.14f);
            AddIrregularCrumb(b, new Vector3(0.24f, 0.02f, 0.18f), new Vector3(0.26f, 0.16f, 0.22f),
                new Color(0.58f, 0.40f, 0.20f), new Color(0.76f, 0.54f, 0.30f), new Color(0.86f, 0.66f, 0.40f), seed + 13);

            return b.ToMesh("CandyCanePost_" + variant);
        }

        static Mesh BuildRealCandyCaneArchMesh(float halfWidth, int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 81900 + variant * 131;

            Color colMain = (variant & 1) == 0
                ? new Color(0.76f, 0.15f, 0.24f)  // raspberry
                : new Color(0.42f, 0.70f, 0.44f); // pistachio
            Color colCream = new Color(0.97f, 0.94f, 0.88f);
            Color colPin = (variant & 1) == 0
                ? new Color(0.80f, 0.48f, 0.18f)  // caramel thread
                : new Color(0.72f, 0.16f, 0.24f); // berry thread

            float footX = halfWidth + 3.85f;
            float apexY = 12.2f;
            const int halfSteps = 26;

            for (int side = -1; side <= 1; side += 2)
            {
                var spine = new Vector3[halfSteps + 1];
                for (int i = 0; i <= halfSteps; i++)
                {
                    float u = i / (float)halfSteps;
                    if (u < 0.42f)
                    {
                        float su = u / 0.42f;
                        spine[i] = new Vector3(side * footX + Mathf.Sin(su * 3.14f) * 0.05f, Mathf.Lerp(-0.60f, 6.4f, su), 0f);
                    }
                    else
                    {
                        float au = (u - 0.42f) / 0.58f;
                        float ang = au * (Mathf.PI * 0.5f);
                        float x = side * footX * Mathf.Cos(ang);
                        float y = 6.4f + (apexY - 6.4f) * Mathf.Sin(ang);
                        spine[i] = new Vector3(x, y, Mathf.Sin(au * 3.14f) * 0.05f);
                    }
                }
                AddTwistedCandyTube(b, spine, radius: 0.62f, segs: 32, turns: 3.6f, colMain, colCream, colPin, seed + side * 23, capEnds: false);

                // Stacked Biscuit & Wafer pastry plinth collar with squeezed Icing trim at each stem foot!
                Vector3 fc = new Vector3(side * footX, 0f, 0f);
                SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.16f);
                AddSmoothWrappedCylinder(b, fc + Vector3.down * 0.50f, fc + Vector3.up * 0.55f, 1.18f, 1.06f, 12,
                    new Color(0.60f, 0.42f, 0.22f), new Color(0.80f, 0.58f, 0.32f), true, false);
                SetSurf(b, RealLook.Icing, 0.30f, false, 0.06f);
                AddSmoothWrappedCylinder(b, fc + Vector3.up * 0.52f, fc + Vector3.up * 0.80f, 1.12f, 1.02f, 12,
                    new Color(0.88f, 0.83f, 0.72f), colCream, true, false);
                SetSurf(b, RealLook.Chocolate, 0.58f, false, 0.06f);
                AddSmoothWrappedCylinder(b, fc + Vector3.up * 0.78f, fc + Vector3.up * 1.10f, 0.98f, 0.76f, 12,
                    new Color(0.32f, 0.17f, 0.09f), new Color(0.42f, 0.24f, 0.12f), true, false);
            }

            // Overhead pulled-sugar HardCandy spiral medallion (40 sides, bulged, true Archimedean spiral!)
            Vector3 crown = new Vector3(0f, apexY, 0f);
            SetSurf(b, RealLook.HardCandy, 0.14f, false, 0.0f);
            AddRealSwirlMedallion(b, crown, radius: 1.80f, halfThick: 0.44f, segs: 40, colMain, colCream, colPin, seed + 501);

            return b.ToMesh("CandyCaneArch_" + variant);
        }

        static void AddRealSwirlMedallion(SceneryMeshBuilder b, Vector3 center, float radius, float halfThick, int segs,
                                          Color swirlA, Color swirlB, Color rimCol, int seed)
        {
            // Bulged 3D lenticular boiled-sweet disc with exact smooth normals and true Archimedean spiral bands!
            int radialRings = segs >= 32 ? 7 : 4;
            const float spiralTurns = 1.45f; // full turns from center out to rim
            float phaseSeed = SceneryNoise.Hash(seed, 7, 13) * (Mathf.PI * 2f);

            var fPts = new Vector3[radialRings + 1][];
            var fNrms = new Vector3[radialRings + 1][];
            var bPts = new Vector3[radialRings + 1][];
            var bNrms = new Vector3[radialRings + 1][];

            for (int r = 1; r <= radialRings; r++)
            {
                float rho = r / (float)radialRings;
                float zFactor = Mathf.Sqrt(Mathf.Max(0.06f, 1.0f - 0.88f * rho * rho));
                float zOff = halfThick * zFactor;
                // Analytic lenticular normal slope: -dz/dr
                float slopeR = (halfThick * 0.88f * rho) / Mathf.Max(0.08f, radius * zFactor);
                float twistAngle = rho * spiralTurns * (Mathf.PI * 2f);

                fPts[r] = new Vector3[segs];
                fNrms[r] = new Vector3[segs];
                bPts[r] = new Vector3[segs];
                bNrms[r] = new Vector3[segs];

                for (int j = 0; j < segs; j++)
                {
                    float aBase = (j / (float)segs) * (Mathf.PI * 2f);
                    float aF = aBase + twistAngle;
                    float aB = aBase - twistAngle;

                    // Subtle organic hand-poured boiled-sweet roundness wobble (smooth, never jagged!)
                    float wobF = 1.0f + 0.022f * Mathf.Sin(aF * 2f + phaseSeed) + 0.012f * Mathf.Cos(aF * 3f - phaseSeed);
                    float wobB = 1.0f + 0.022f * Mathf.Sin(aB * 2f + phaseSeed) + 0.012f * Mathf.Cos(aB * 3f - phaseSeed);
                    float rF = radius * rho * wobF;
                    float rB = radius * rho * wobB;

                    float cF = Mathf.Cos(aF);
                    float sF = Mathf.Sin(aF);
                    fPts[r][j] = center + new Vector3(cF * rF, sF * rF, zOff);
                    fNrms[r][j] = new Vector3(cF * slopeR, sF * slopeR, 1f).normalized;

                    float cB = Mathf.Cos(aB);
                    float sB = Mathf.Sin(aB);
                    bPts[r][j] = center + new Vector3(cB * rB, sB * rB, -zOff);
                    bNrms[r][j] = new Vector3(cB * slopeR, sB * slopeR, -1f).normalized;
                }
            }

            SetSurf(b, RealLook.HardCandy, 0.14f, false, 0.0f);
            Vector3 fCenter = center + Vector3.forward * halfThick;
            Vector3 bCenter = center - Vector3.forward * halfThick;

            // Smooth center fan + spiral radial rings on both front (+Z) and back (-Z)!
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                // 2 sweeping Archimedean spiral arms with delicate contrasting pinstripe
                float armF = ((j * 2) % segs) / (float)segs;
                Color cBand = armF < 0.44f ? swirlA : (armF < 0.88f ? swirlB : rimCol);

                Vector3 fp1 = fPts[1][j];
                Vector3 fp2 = fPts[1][jNext];
                AddSmoothOutwardTriUV(b, fCenter, fp1, fp2,
                    Vector3.forward, fNrms[1][j], fNrms[1][jNext],
                    swirlB, cBand, cBand,
                    Vector2.zero, new Vector2(fp1.x - center.x, fp1.y - center.y), new Vector2(fp2.x - center.x, fp2.y - center.y),
                    Vector3.forward);

                Vector3 bp1 = bPts[1][jNext];
                Vector3 bp2 = bPts[1][j];
                AddSmoothOutwardTriUV(b, bCenter, bp1, bp2,
                    Vector3.back, bNrms[1][jNext], bNrms[1][j],
                    swirlB, cBand, cBand,
                    Vector2.zero, new Vector2(bp1.x - center.x, bp1.y - center.y), new Vector2(bp2.x - center.x, bp2.y - center.y),
                    Vector3.back);

                for (int r = 1; r < radialRings; r++)
                {
                    Vector3 q0 = fPts[r][j];
                    Vector3 q1 = fPts[r + 1][j];
                    Vector3 q2 = fPts[r + 1][jNext];
                    Vector3 q3 = fPts[r][jNext];
                    AddSmoothOutwardQuadUV(b, q0, q1, q2, q3,
                        fNrms[r][j], fNrms[r + 1][j], fNrms[r + 1][jNext], fNrms[r][jNext],
                        cBand, cBand, cBand, cBand,
                        new Vector2(q0.x - center.x, q0.y - center.y), new Vector2(q1.x - center.x, q1.y - center.y),
                        new Vector2(q2.x - center.x, q2.y - center.y), new Vector2(q3.x - center.x, q3.y - center.y),
                        Vector3.forward);

                    Vector3 b0 = bPts[r][j];
                    Vector3 b1 = bPts[r + 1][j];
                    Vector3 b2 = bPts[r + 1][jNext];
                    Vector3 b3 = bPts[r][jNext];
                    AddSmoothOutwardQuadUV(b, b0, b1, b2, b3,
                        bNrms[r][j], bNrms[r + 1][j], bNrms[r + 1][jNext], bNrms[r][jNext],
                        cBand, cBand, cBand, cBand,
                        new Vector2(b0.x - center.x, b0.y - center.y), new Vector2(b1.x - center.x, b1.y - center.y),
                        new Vector2(b2.x - center.x, b2.y - center.y), new Vector2(b3.x - center.x, b3.y - center.y),
                        Vector3.back);
                }
            }

            // Smooth rounded equatorial rim connecting front (+Z) and back (-Z) bevel edges cleanly!
            // Sample rim at uniform angles so front & back outer rings align cleanly around the perimeter.
            var rimFront = new Vector3[segs];
            var rimMid   = new Vector3[segs];
            var rimBack  = new Vector3[segs];
            var nRimF    = new Vector3[segs];
            var nRimM    = new Vector3[segs];
            var nRimB    = new Vector3[segs];
            float edgeZ  = halfThick * Mathf.Sqrt(0.12f);
            float endTwist = spiralTurns * (Mathf.PI * 2f);
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + endTwist;
                float wob = 1.0f + 0.022f * Mathf.Sin(a * 2f + phaseSeed) + 0.012f * Mathf.Cos(a * 3f - phaseSeed);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                float rr = radius * wob;
                Vector3 radVec = new Vector3(ca, sa, 0f);
                rimFront[j] = center + radVec * rr + Vector3.forward * edgeZ;
                rimMid[j]   = center + radVec * (rr + halfThick * 0.14f);
                rimBack[j]  = center + radVec * rr - Vector3.forward * edgeZ;
                nRimF[j]    = (radVec + Vector3.forward * 0.45f).normalized;
                nRimM[j]    = radVec;
                nRimB[j]    = (radVec - Vector3.forward * 0.45f).normalized;
            }

            b.SurfaceShade = 0.04f;
            float circum = Mathf.PI * 2f * radius;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float armF = ((j * 2) % segs) / (float)segs;
                Color cRim = armF < 0.44f ? swirlA : (armF < 0.88f ? swirlB : rimCol);
                float u0 = (j / (float)segs) * circum;
                float u1 = ((j + 1) / (float)segs) * circum;
                Vector3 outR = (nRimM[j] + nRimM[jNext]).normalized;

                AddSmoothOutwardQuadUV(b, rimFront[j], rimMid[j], rimMid[jNext], rimFront[jNext],
                    nRimF[j], nRimM[j], nRimM[jNext], nRimF[jNext],
                    cRim, cRim, cRim, cRim,
                    new Vector2(u0, 0f), new Vector2(u0, edgeZ), new Vector2(u1, edgeZ), new Vector2(u1, 0f),
                    outR);
                AddSmoothOutwardQuadUV(b, rimMid[j], rimBack[j], rimBack[jNext], rimMid[jNext],
                    nRimM[j], nRimB[j], nRimB[jNext], nRimM[jNext],
                    cRim, cRim, cRim, cRim,
                    new Vector2(u0, edgeZ), new Vector2(u0, edgeZ * 2f), new Vector2(u1, edgeZ * 2f), new Vector2(u1, edgeZ),
                    outR);
            }
        }

        static Mesh BuildRealLollipopTree(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = 82500 + variant * 211 + (far ? 900 : 0);

            // Rolled toasted Wafer stick trunk (slight organic curve, chocolate-dipped foot!)
            Color waferDark = new Color(0.58f, 0.39f, 0.19f);
            Color waferMid  = new Color(0.84f, 0.62f, 0.32f);
            Color waferTop  = new Color(0.92f, 0.74f, 0.44f);
            Color mintTint  = new Color(0.58f, 0.80f, 0.54f); // fresh culinary mint leaves (card 4)

            float stickH = variant == 1 ? 6.4f : (variant == 2 ? 5.2f : (variant == 3 ? 7.0f : 5.8f));
            float bendX = (variant == 1 ? -0.18f : 0.15f);
            float bendZ = (variant == 2 ? 0.14f : -0.12f);
            Vector3 pFoot = new Vector3(0f, -0.50f, 0f);
            Vector3 pMid  = new Vector3(bendX * 0.55f, stickH * 0.50f, bendZ * 0.55f);
            Vector3 pTop  = new Vector3(bendX, stickH, bendZ);

            // Chocolate-dipped wafer root sleeve + rolled wafer trunk
            SetSurf(b, RealLook.Chocolate, 0.58f, false, 0.32f);
            AddSmoothWrappedCylinder(b, pFoot, new Vector3(bendX * 0.12f, 0.95f, bendZ * 0.12f), 0.28f, 0.24f, far ? 5 : 6,
                new Color(0.24f, 0.12f, 0.06f), new Color(0.36f, 0.20f, 0.10f), true, false);
            SetSurf(b, RealLook.Wafer, 0.62f, turn: true, shade: 0.08f);
            AddSmoothWrappedCylinder(b, new Vector3(bendX * 0.10f, 0.90f, bendZ * 0.10f), pMid, 0.24f, 0.21f, far ? 5 : 6, waferDark, waferMid, false, false);
            AddSmoothWrappedCylinder(b, pMid, pTop + Vector3.up * 0.45f, 0.21f, 0.17f, far ? 5 : 6, waferMid, waferTop, true, false);

            if (variant == 0 || variant == 2)
            {
                // Hand-pulled HardCandy spiral showpiece lollipop + airy meringue/spun-sugar tufts + real mint leaves!
                Color swirlA = variant == 0 ? new Color(0.74f, 0.16f, 0.26f) : new Color(0.88f, 0.58f, 0.18f); // raspberry or caramel-lemon
                Color swirlB = new Color(0.96f, 0.93f, 0.86f); // warm vanilla cream
                Color rimCol = variant == 0 ? new Color(0.52f, 0.10f, 0.18f) : new Color(0.66f, 0.36f, 0.12f);

                float discR = variant == 0 ? 2.15f : 1.88f;
                Vector3 crownC = pTop + Vector3.up * (discR * 0.82f);

                SetSurf(b, RealLook.HardCandy, 0.14f, false, 0.0f);
                AddRealSwirlMedallion(b, crownC, discR, far ? 0.36f : 0.44f, far ? 18 : 40, swirlA, swirlB, rimCol, seed + 19);

                // Spun-sugar / piped meringue collar tufts hugging the wafer-to-candy joint
                if (!far)
                {
                    AddMeringueSwirl(b, pTop + new Vector3(-0.36f, -0.18f, 0.16f), 0.48f, 0.62f, 6,
                        new Color(0.84f, 0.78f, 0.68f), swirlB, new Color(0.90f, 0.74f, 0.46f), seed + 41);
                    AddMeringueSwirl(b, pTop + new Vector3( 0.38f, -0.22f, -0.14f), 0.44f, 0.56f, 6,
                        new Color(0.84f, 0.78f, 0.68f), swirlB, new Color(0.90f, 0.74f, 0.46f), seed + 53);
                }

                // Fresh real mint leaves (leaf card 4) tucked gracefully beneath the candy crown!
                b.SurfaceShade = 0f;
                int leafCount = far ? 3 : 6;
                for (int lf = 0; lf < leafCount; lf++)
                {
                    float la = (lf / (float)leafCount) * (Mathf.PI * 2f) + variant * 0.45f;
                    Vector3 rad = new Vector3(Mathf.Cos(la), 0f, Mathf.Sin(la));
                    Vector3 side = new Vector3(-rad.z, 0f, rad.x);
                    Vector3 foot = pTop + rad * 0.22f + Vector3.up * (-0.15f + (lf & 1) * 0.18f);
                    float len = far ? 1.45f : (1.15f + 0.35f * SceneryNoise.Hash(lf, seed, 71));
                    Vector3 upVec = (rad * 0.78f + Vector3.up * 0.62f).normalized * len;
                    Vector3 sideVec = side * (len * 0.76f);
                    b.AddLeafCard(foot, upVec, sideVec, card: 4, tint: mintTint,
                        normalCentre: pTop + Vector3.up * 0.6f, swayFoot: 0.05f, swayTop: 0.40f, shade: 0.10f, bend: far ? 0 : 1);
                }
            }
            else
            {
                // Spun-Sugar & Piped Meringue Confectionery Tree on forked Wafer sticks + real mint leaves!
                Color mBot = variant == 1 ? new Color(0.68f, 0.78f, 0.56f) : new Color(0.84f, 0.72f, 0.68f); // pale pistachio or blush berry shadow
                Color mMid = variant == 1 ? new Color(0.95f, 0.93f, 0.85f) : new Color(0.97f, 0.91f, 0.84f); // meringue cream
                Color mTip = variant == 1 ? new Color(0.88f, 0.74f, 0.44f) : new Color(0.90f, 0.68f, 0.42f); // toasted meringue tip

                Vector3 crownC = pTop + Vector3.up * 1.45f;
                if (!far)
                {
                    // Twin side wafer stick twigs forking into the spun-sugar crown
                    SetSurf(b, RealLook.Wafer, 0.60f, turn: true, shade: 0.14f);
                    AddSmoothWrappedCylinder(b, pTop - Vector3.up * 0.65f, pTop + new Vector3(1.15f, 0.95f, 0.45f), 0.14f, 0.09f, 5, waferDark, waferTop, true, false);
                    AddSmoothWrappedCylinder(b, pTop - Vector3.up * 0.45f, pTop + new Vector3(-1.05f, 1.10f, -0.50f), 0.14f, 0.09f, 5, waferDark, waferTop, true, false);
                }

                // Central tall piped meringue spire + clustered spun-sugar lobes
                AddMeringueSwirl(b, pTop + Vector3.up * 0.10f, 1.55f, 2.85f, far ? 6 : 8, mBot, mMid, mTip, seed + 101);
                AddMeringueSwirl(b, pTop + new Vector3( 1.05f, 0.45f,  0.42f), 1.02f, 1.75f, 6, mBot, mMid, mTip, seed + 113);
                AddMeringueSwirl(b, pTop + new Vector3(-0.98f, 0.55f, -0.45f), 0.96f, 1.65f, 6, mBot, mMid, mTip, seed + 127);

                if (!far)
                {
                    // Airy spun-sugar wisp clump perched on side
                    AddMeringueSwirl(b, pTop + new Vector3(-0.18f, 0.30f, 1.02f), 0.86f, 1.35f, 6,
                        new Color(0.84f, 0.64f, 0.62f), new Color(0.96f, 0.88f, 0.82f), mTip, seed + 139,
                        surface: RealLook.Sugar, surfTint: 0.36f);
                }

                // Fresh real mint leaves (leaf card 4) tucked around the wafer forks & meringue crown!
                b.SurfaceShade = 0f;
                int leafCount = far ? 4 : 9;
                for (int lf = 0; lf < leafCount; lf++)
                {
                    float la = (lf / (float)leafCount) * (Mathf.PI * 2f) + variant * 0.6f;
                    Vector3 rad = new Vector3(Mathf.Cos(la), 0f, Mathf.Sin(la));
                    Vector3 side = new Vector3(-rad.z, 0f, rad.x);
                    float yOff = (lf % 3 == 0) ? 1.25f : ((lf % 3 == 1) ? 0.55f : -0.10f);
                    float rOut = (lf % 3 == 0) ? 0.95f : 1.15f;
                    Vector3 foot = pTop + rad * rOut + Vector3.up * yOff;
                    float len = far ? 1.55f : (1.10f + 0.42f * SceneryNoise.Hash(lf, seed, 89));
                    Vector3 upVec = (rad * 0.72f + Vector3.up * 0.68f).normalized * len;
                    Vector3 sideVec = side * (len * 0.80f);
                    b.AddLeafCard(foot, upVec, sideVec, card: 4, tint: mintTint,
                        normalCentre: crownC, swayFoot: 0.06f, swayTop: 0.44f, shade: 0.08f, bend: far ? 0 : 1);
                }
            }

            return b.ToMesh((far ? "LollipopFar_" : "LollipopTree_") + variant);
        }

        static Mesh BuildRealGumdropHill(int variant, bool far = false)
        {
            var b = new SceneryMeshBuilder();
            // Edible fruit-jelly cores beneath fine rough Sugar crystal coating (no neon plastic!)
            Color[] fruitCores =
            {
                new Color(0.42f, 0.70f, 0.34f), // pistachio-lime
                new Color(0.88f, 0.48f, 0.16f), // apricot-mandarin
                new Color(0.50f, 0.24f, 0.46f), // blackcurrant-plum
                new Color(0.76f, 0.17f, 0.28f), // raspberry
                new Color(0.92f, 0.76f, 0.22f)  // lemon
            };

            Color mainCol  = fruitCores[variant % fruitCores.Length];
            Color sideColA = fruitCores[(variant + 2) % fruitCores.Length];
            Color sideColB = fruitCores[(variant + 3) % fruitCores.Length];

            int heroSegs = far ? 10 : 20;
            int heroRings = far ? 6 : 12;
            int sideSegs = far ? 8 : 16;
            int sideRings = far ? 5 : 10;

            AddRealSingleGumdrop(b, new Vector3(0f, -0.30f, 0f), 2.85f, 3.65f, heroSegs, heroRings, mainCol, 82100 + variant * 73);
            AddRealSingleGumdrop(b, new Vector3(-2.35f, -0.30f, 1.35f), 1.65f, 2.15f, sideSegs, sideRings, sideColA, 82400 + variant * 89);
            AddRealSingleGumdrop(b, new Vector3( 2.15f, -0.30f, -1.15f), 1.45f, 1.85f, sideSegs, sideRings, sideColB, 82700 + variant * 97);

            if (!far)
            {
                // Loose crystalline sugar chunks fallen around the gumdrop base
                SetSurf(b, RealLook.Sugar, 0.72f, false, 0.08f);
                Color sugBot = new Color(0.82f, 0.80f, 0.76f);
                Color sugTop = new Color(0.97f, 0.96f, 0.93f);
                for (int c = 0; c < 6; c++)
                {
                    float a = c * 1.05f + variant * 0.6f;
                    float cr = 2.95f + 0.45f * SceneryNoise.Hash(c, variant, 19);
                    Vector3 cp = new Vector3(Mathf.Cos(a) * cr, -0.04f, Mathf.Sin(a) * (cr * 0.92f));
                    AddIrregularCrumb(b, cp, new Vector3(0.38f, 0.22f, 0.34f), sugBot, sugTop, sugTop, 82900 + variant * 31 + c * 13);
                }
            }

            return b.ToMesh((far ? "GumdropHillFar_" : "GumdropHill_") + variant);
        }

        static void AddRealSingleGumdrop(SceneryMeshBuilder b, Vector3 basePos, float radius, float height,
                                         int segs, int rings, Color fruitCore, int seed)
        {
            Color sugarFrost = Color.Lerp(fruitCore, new Color(0.97f, 0.95f, 0.91f), 0.34f);
            Color coreDeep   = Palette.Darker(fruitCore, 0.16f);
            Color crownFrost = Color.Lerp(fruitCore, new Color(0.98f, 0.96f, 0.92f), 0.48f);

            int ringCount = Mathf.Max(5, rings);
            float phaseA = SceneryNoise.Hash(seed, 7, 13) * (Mathf.PI * 2f);
            float phaseB = SceneryNoise.Hash(seed, 17, 29) * (Mathf.PI * 2f);
            float leanX = (SceneryNoise.Hash(seed, 3, 7) - 0.5f) * radius * 0.16f;
            float leanZ = (SceneryNoise.Hash(seed, 5, 11) - 0.5f) * radius * 0.16f;

            // Smooth slumped organic jelly dome: flared settled base -> plump rounded shoulders -> smooth dome crown!
            var grid = new Vector3[ringCount][];
            var nrms = new Vector3[ringCount][];
            var vCoord = new float[ringCount];
            Vector3 apex = basePos + new Vector3(leanX, height, leanZ);

            for (int r = 0; r < ringCount; r++)
            {
                // Leave top ring just below pole (t max ~ 0.955) so pole fan connects cleanly without pinch
                float t = (r / (float)ringCount) * 0.955f;
                float y = height * Mathf.Sin(t * Mathf.PI * 0.5f);
                float baseFlare = 0.10f * Mathf.Pow(1f - t, 3.0f);
                float rProf = Mathf.Pow(Mathf.Max(0.001f, Mathf.Cos(t * Mathf.PI * 0.5f)), 0.72f) + baseFlare;
                vCoord[r] = t * (height + radius);

                grid[r] = new Vector3[segs];
                nrms[r] = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    // Gentle low-frequency organic slump & uneven hand-cast jelly outline (zero sharp kinks!)
                    float slump = 1.0f + 0.055f * Mathf.Sin(a * 2f + phaseA)
                                       + 0.032f * Mathf.Cos(a * 3f + phaseB)
                                       + 0.020f * Mathf.Sin(t * Mathf.PI * 2f + a + phaseA);
                    float ySlump = 1.0f + 0.025f * Mathf.Sin(a * 2f - phaseB) * (1f - t) * t * 4f;
                    float rr = radius * rProf * slump;
                    grid[r][j] = basePos + new Vector3(
                        Mathf.Cos(a) * rr + leanX * t * t,
                        y * ySlump,
                        Mathf.Sin(a) * rr + leanZ * t * t);
                }
            }

            // Exact smooth finite-difference surface normals across the entire slumped dome!
            for (int r = 0; r < ringCount; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jPrev = (j + segs - 1) % segs;
                    int jNext = (j + 1) % segs;
                    Vector3 dCirc = grid[r][jNext] - grid[r][jPrev];
                    Vector3 pPrev = r == 0 ? (grid[0][j] - Vector3.up * 0.25f) : grid[r - 1][j];
                    Vector3 pNext = r == ringCount - 1 ? apex : grid[r + 1][j];
                    Vector3 dMerid = pNext - pPrev;
                    Vector3 n = Vector3.Cross(dMerid, dCirc);
                    Vector3 outCheck = grid[r][j] - (basePos + Vector3.up * (grid[r][j].y * 0.5f));
                    if (n.sqrMagnitude > 1e-8f)
                    {
                        if (Vector3.Dot(n, outCheck) < 0f) n = -n;
                        nrms[r][j] = n.normalized;
                    }
                    else
                    {
                        nrms[r][j] = Vector3.up;
                    }
                }
            }

            Vector3 apexNorm = (Vector3.up + new Vector3(leanX, 0f, leanZ) * 0.08f).normalized;
            // Fine rough crystalline Sugar coating (2.4x UV frequency makes individual crystal grain clearly tactile!)
            const float sugarUvScale = 2.40f;
            float circum = Mathf.PI * 2f * radius;
            SetSurf(b, RealLook.Sugar, 0.28f, false, 0.0f);

            for (int r = 0; r < ringCount - 1; r++)
            {
                float t0 = r / (float)ringCount;
                float t1 = (r + 1) / (float)ringCount;
                b.SurfaceShade = r == 0 ? 0.12f : (r == 1 ? 0.04f : 0.0f);
                Color rowBot = r == 0 ? coreDeep : Color.Lerp(fruitCore, sugarFrost, t0 * 0.72f);
                Color rowTop = Color.Lerp(fruitCore, crownFrost, t1 * 0.80f);
                float v0 = vCoord[r] * sugarUvScale;
                float v1 = vCoord[r + 1] * sugarUvScale;

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float u0 = (j / (float)segs) * circum * sugarUvScale;
                    float u1 = ((j + 1) / (float)segs) * circum * sugarUvScale;
                    Vector3 p0 = grid[r][j];
                    Vector3 p1 = grid[r + 1][j];
                    Vector3 p2 = grid[r + 1][jNext];
                    Vector3 p3 = grid[r][jNext];
                    Vector3 outRef = (nrms[r][j] + nrms[r + 1][jNext]).normalized;
                    AddSmoothOutwardQuadUV(b, p0, p1, p2, p3,
                        nrms[r][j], nrms[r + 1][j], nrms[r + 1][jNext], nrms[r][jNext],
                        rowBot, rowTop, rowTop, rowBot,
                        new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0),
                        outRef);
                }
            }

            // Smooth pole fan closing the rounded dome crown with zero flat facets!
            b.SurfaceShade = 0.0f;
            int topR = ringCount - 1;
            float vTop = vCoord[topR] * sugarUvScale;
            float vApex = (height + radius) * sugarUvScale;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float u0 = (j / (float)segs) * circum * sugarUvScale;
                float u1 = ((j + 1) / (float)segs) * circum * sugarUvScale;
                AddSmoothOutwardTriUV(b, apex, grid[topR][jNext], grid[topR][j],
                    apexNorm, nrms[topR][jNext], nrms[topR][j],
                    crownFrost, sugarFrost, sugarFrost,
                    new Vector2((u0 + u1) * 0.5f, vApex), new Vector2(u1, vTop), new Vector2(u0, vTop),
                    apexNorm);
            }
        }

        static Mesh BuildRealCookieRock(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 83100 + variant * 317;

            Color doughBot  = new Color(0.54f, 0.36f, 0.17f);
            Color doughMid  = new Color(0.78f, 0.56f, 0.28f);
            Color doughTop  = new Color(0.88f, 0.68f, 0.38f);
            Color chipDark  = new Color(0.20f, 0.10f, 0.05f);
            Color chipTop   = new Color(0.32f, 0.17f, 0.09f);

            if (variant == 1)
            {
                // Glazed Ring Doughnut leaning at an appetizing tilt against a baked Biscuit slab!
                Color glazeCol = new Color(0.68f, 0.16f, 0.26f); // glossy raspberry glaze
                Color glazeShd = new Color(0.46f, 0.10f, 0.18f);
                Color doughLine = new Color(0.92f, 0.78f, 0.50f);
                Quaternion tilt = Quaternion.Euler(34f, 18f, -14f);
                AddRealDoughnut(b, new Vector3(-0.18f, 0.96f, 0.0f), tilt,
                    majorR: 1.24f, minorR: 0.54f, ringSegs: 10, tubeSegs: 6,
                    doughBot, doughMid, doughLine, glazeCol, glazeShd, withSprinkles: true, seed: seed + 17);

                // Companion broken baked biscuit resting behind/beside the doughnut
                SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.20f);
                AddBakedBiscuitSlab(b, new Vector3(1.55f, 0.24f, -0.55f), Quaternion.Euler(10f, 35f, -16f),
                    1.15f, 0.42f, 7, doughBot, doughMid, doughTop, seed + 83);
                return b.ToMesh("CookieRock_1");
            }

            if (variant == 2)
            {
                // Cream-filled Dark-Cocoa Sandwich Biscuit with embossed rim, broken corner & crumbs!
                Color cocoaEdge = new Color(0.18f, 0.11f, 0.07f);
                Color cocoaMid  = new Color(0.28f, 0.17f, 0.11f);
                Color cocoaTop  = new Color(0.36f, 0.22f, 0.14f);
                Color creamBot  = new Color(0.84f, 0.78f, 0.66f);
                Color creamTop  = new Color(0.96f, 0.93f, 0.86f);
                Quaternion tilt = Quaternion.Euler(16f, 12f, -18f);
                Vector3 c = new Vector3(0f, 0.62f, 0f);

                SetSurf(b, RealLook.Biscuit, 0.44f, false, 0.24f);
                AddBakedBiscuitSlab(b, c + tilt * new Vector3(0f, -0.34f, 0f), tilt, 1.98f, 0.34f, 10, cocoaEdge, cocoaMid, cocoaTop, seed + 11);
                SetSurf(b, RealLook.Icing, 0.46f, false, 0.16f);
                AddBakedBiscuitSlab(b, c, tilt, 1.88f, 0.34f, 10, creamBot, creamTop, creamTop, seed + 23);
                SetSurf(b, RealLook.Biscuit, 0.44f, false, 0.08f);
                AddBakedBiscuitSlab(b, c + tilt * new Vector3(0f,  0.34f, 0f), tilt, 1.96f, 0.34f, 10, cocoaEdge, cocoaMid, cocoaTop, seed + 37);

                // Dark cocoa crumbs fallen at the foot
                SetSurf(b, RealLook.Biscuit, 0.48f, false, 0.24f);
                AddIrregularCrumb(b, new Vector3(1.85f, 0.02f, 0.75f), new Vector3(0.45f, 0.26f, 0.38f), cocoaEdge, cocoaMid, cocoaTop, seed + 51);
                AddIrregularCrumb(b, new Vector3(-1.60f, 0.02f, -0.95f), new Vector3(0.36f, 0.22f, 0.32f), cocoaEdge, cocoaMid, cocoaTop, seed + 67);
                return b.ToMesh("CookieRock_2");
            }

            // Variant 0: Stacked uneven baked chocolate-chip biscuits with rough cracked edges & chunky chocolate chunks!
            SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.22f);
            AddBakedBiscuitSlab(b, new Vector3(0f, 0.28f, 0f), Quaternion.Euler(4f, 12f, -5f), 2.10f, 0.68f, 9, doughBot, doughMid, doughTop, seed);
            SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.12f);
            AddBakedBiscuitSlab(b, new Vector3(-0.35f, 0.88f, 0.25f), Quaternion.Euler(-12f, 44f, 10f), 1.55f, 0.56f, 8, doughBot, doughMid, doughTop, seed + 41);

            // Irregular dark chocolate chunks pressed into the baked biscuits
            SetSurf(b, RealLook.Chocolate, 0.62f, false, 0.10f);
            for (int c = 0; c < 7; c++)
            {
                float a = (c / 7f) * (Mathf.PI * 2f) + 0.35f;
                bool onTop = c < 3;
                float cr = onTop ? (0.45f + 0.55f * SceneryNoise.Hash(c, seed, 19)) : (1.15f + 0.55f * SceneryNoise.Hash(c, seed, 23));
                Vector3 cp = onTop
                    ? new Vector3(-0.35f + Mathf.Cos(a) * cr, 1.18f, 0.25f + Mathf.Sin(a) * cr)
                    : new Vector3(Mathf.Cos(a) * cr, 0.62f, Mathf.Sin(a) * cr);
                AddIrregularCrumb(b, cp, new Vector3(0.32f, 0.20f, 0.28f), chipDark, chipTop, chipTop, seed + 200 + c * 17);
            }

            // Biscuit crumbs at base
            SetSurf(b, RealLook.Biscuit, 0.60f, false, 0.24f);
            AddIrregularCrumb(b, new Vector3(1.95f, 0.02f, 0.90f), new Vector3(0.42f, 0.24f, 0.36f), doughBot, doughMid, doughTop, seed + 301);
            AddIrregularCrumb(b, new Vector3(-1.75f, 0.02f, -1.10f), new Vector3(0.34f, 0.20f, 0.30f), doughBot, doughMid, doughTop, seed + 313);

            return b.ToMesh("CookieRock_" + variant);
        }

        static void AddBakedBiscuitSlab(SceneryMeshBuilder b, Vector3 center, Quaternion rot,
                                        float radius, float thick, int segs,
                                        Color edgeCol, Color midCol, Color topCol, int seed)
        {
            float halfT = thick * 0.5f;
            var bot = new Vector3[segs];
            var mid = new Vector3[segs];
            var top = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                // Rough baked cracked edge wobble (broken biscuit feel, never a smooth cylinder!)
                float rJ = 0.84f + 0.26f * SceneryNoise.Hash(j, seed, 7);
                if (j == 0) rJ *= 0.82f; // subtle broken bite/notch on one edge
                float rr = radius * rJ;
                float cx = Mathf.Cos(a) * rr;
                float cz = Mathf.Sin(a) * rr;
                bot[j] = center + rot * new Vector3(cx * 0.94f, -halfT, cz * 0.94f);
                mid[j] = center + rot * new Vector3(cx * 1.03f, 0f, cz * 1.03f);
                top[j] = center + rot * new Vector3(cx * 0.86f, halfT * (0.90f + 0.18f * SceneryNoise.Hash(j, seed, 19)), cz * 0.86f);
            }
            Vector3 up = rot * Vector3.up;
            Vector3 capTop = center + up * (halfT * 1.18f);
            Vector3 capBot = center - up * halfT;

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Vector3 outR = ((mid[j] + mid[jNext]) * 0.5f) - center;
                AddOutwardQuad(b, bot[j], mid[j], mid[jNext], bot[jNext], edgeCol, midCol, midCol, edgeCol, outR);
                AddOutwardQuad(b, mid[j], top[j], top[jNext], mid[jNext], midCol, topCol, topCol, midCol, outR + up * 0.4f);
                AddOutwardTri(b, capTop, top[jNext], top[j], topCol, topCol, topCol, up);
                AddOutwardTri(b, capBot, bot[j], bot[jNext], edgeCol, edgeCol, edgeCol, -up);
            }
        }

        static Mesh BuildRealWaferBridge()
        {
            var b = new SceneryMeshBuilder();
            Color waferDark = new Color(0.58f, 0.38f, 0.18f);
            Color waferMid  = new Color(0.84f, 0.62f, 0.32f);
            Color waferTop  = new Color(0.92f, 0.74f, 0.44f);
            Color chocCream = new Color(0.25f, 0.13f, 0.065f);
            Color caramel   = new Color(0.76f, 0.46f, 0.18f);
            Color creamCol  = new Color(0.95f, 0.90f, 0.79f);

            float halfSpan = WaferBridgeSpan * 0.5f;
            const float halfW = 2.15f;

            // Layered Biscuit & Wafer abutments with bulging dark chocolate ganache seam!
            for (int end = -1; end <= 1; end += 2)
            {
                float z0 = end < 0 ? -halfSpan - 1.6f : halfSpan - 0.8f;
                float z1 = end < 0 ? -halfSpan + 0.8f : halfSpan + 1.6f;
                SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.34f);
                GreenWorldMeshes.AddAxisBox(b, -halfW - 0.58f, halfW + 0.58f, -2.4f, 0.38f, z0, z1, waferDark, waferMid, waferTop);
                SetSurf(b, RealLook.Chocolate, 0.60f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -halfW - 0.66f, halfW + 0.66f, 0.36f, 0.74f, z0 - 0.05f, z1 + 0.05f, chocCream, chocCream, chocCream);
                SetSurf(b, RealLook.Wafer, 0.58f, false, 0.08f);
                GreenWorldMeshes.AddAxisBox(b, -halfW - 0.52f, halfW + 0.52f, 0.72f, 1.32f, z0, z1, waferDark, waferMid, waferTop);
            }

            // Twin dark-chocolate rolled arch beams supporting the bridge underside
            const int archSegs = 10;
            SetSurf(b, RealLook.Chocolate, 0.60f, false, 0.34f);
            for (int i = 0; i < archSegs; i++)
            {
                float u0 = i / (float)archSegs;
                float u1 = (i + 1) / (float)archSegs;
                float z0 = Mathf.Lerp(-halfSpan, halfSpan, u0);
                float z1 = Mathf.Lerp(-halfSpan, halfSpan, u1);
                float y0 = 1.25f + Mathf.Sin(u0 * Mathf.PI) * 1.45f;
                float y1 = 1.25f + Mathf.Sin(u1 * Mathf.PI) * 1.45f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float sx = side * (halfW - 0.42f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx, y0 - 0.34f, z0), new Vector3(sx, y1 - 0.34f, z1),
                        0.26f, 0.22f, Palette.Darker(chocCream, 0.25f), chocCream, Vector3.up);
                }
            }

            // Individual staggered crispy Wafer deck planks with real gaps & slightly different lengths!
            const int planks = 14;
            for (int p = 0; p < planks; p++)
            {
                float uMid = (p + 0.5f) / planks;
                float zMid = Mathf.Lerp(-halfSpan + 0.2f, halfSpan - 0.2f, uMid);
                float yMid = 1.25f + Mathf.Sin(uMid * Mathf.PI) * 1.45f;
                float slope = Mathf.Cos(uMid * Mathf.PI) * 1.45f * Mathf.PI / WaferBridgeSpan;
                float lenJitter = (SceneryNoise.Hash(p, 83701, 5) - 0.5f) * 0.24f;
                float xLeft = -halfW - 0.08f + lenJitter;
                float xRight = halfW + 0.08f + (SceneryNoise.Hash(p, 83701, 11) - 0.5f) * 0.24f;
                float plankHalfZ = (WaferBridgeSpan / planks) * 0.42f; // visible ~16% gap between boards!

                Vector3 pA = new Vector3(xLeft, yMid + 0.04f, zMid);
                Vector3 pB = new Vector3(xRight, yMid + 0.04f, zMid);
                Vector3 upTilt = new Vector3(0f, 1f, -slope).normalized;
                SetSurf(b, RealLook.Wafer, 0.58f, false, (p & 1) == 0 ? 0.04f : 0.10f);
                Color pCol = (p & 1) == 0 ? waferTop : waferMid;
                GreenWorldMeshes.AddOrientedBeam(b, pA, pB, plankHalfZ, 0.11f, waferDark, pCol, upTilt);
            }

            // Rolled Wafer-stick balustrade posts & individual caramel/biscuit rails with subtle sag!
            for (int i = 0; i < archSegs; i++)
            {
                float u0 = i / (float)archSegs;
                float u1 = (i + 1) / (float)archSegs;
                float z0 = Mathf.Lerp(-halfSpan, halfSpan, u0);
                float z1 = Mathf.Lerp(-halfSpan, halfSpan, u1);
                float y0 = 1.25f + Mathf.Sin(u0 * Mathf.PI) * 1.45f;
                float y1 = 1.25f + Mathf.Sin(u1 * Mathf.PI) * 1.45f;

                for (int side = -1; side <= 1; side += 2)
                {
                    float rx = side * (halfW - 0.14f);
                    // Lower biscuit rail + upper twisted caramel/cream rail
                    SetSurf(b, RealLook.Biscuit, 0.52f, false, 0.12f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(rx, y0 + 0.62f, z0 + 0.04f), new Vector3(rx, y1 + 0.62f, z1 - 0.04f),
                        0.08f, 0.08f, waferDark, waferMid, Vector3.up);
                    SetSurf(b, RealLook.HardCandy, 0.24f, false, 0.04f);
                    Color rCol = (i & 1) == 0 ? caramel : creamCol;
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(rx, y0 + 1.16f, z0), new Vector3(rx, y1 + 1.16f, z1),
                        0.10f, 0.10f, Palette.Darker(rCol, 0.18f), rCol, Vector3.up);

                    if ((i & 1) == 0 || i == archSegs - 1)
                    {
                        float hVar = 1.28f + (SceneryNoise.Hash(i, side + 83777, 13) - 0.5f) * 0.14f;
                        SetSurf(b, RealLook.Wafer, 0.62f, turn: true, shade: 0.10f);
                        AddSmoothWrappedCylinder(b, new Vector3(rx, y0 + 0.10f, z0), new Vector3(rx, y0 + hVar, z0),
                            0.12f, 0.10f, 6, waferDark, waferTop, true, false);
                    }
                }
            }

            return b.ToMesh("WaferBridge");
        }

        static Mesh BuildRealCandyVergeProp(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color doughBot = new Color(0.56f, 0.38f, 0.18f);
            Color doughMid = new Color(0.80f, 0.58f, 0.30f);
            Color doughTop = new Color(0.90f, 0.72f, 0.42f);
            Color mintTint = new Color(0.58f, 0.80f, 0.54f);

            if (variant == 0)
            {
                // Mini Glazed Doughnut with real sprinkles + small broken biscuit shard!
                AddRealDoughnut(b, new Vector3(-0.08f, 0.17f, 0f), Quaternion.Euler(7f, 22f, -4f),
                    majorR: 0.46f, minorR: 0.20f, ringSegs: 8, tubeSegs: 5,
                    doughBot, doughMid, new Color(0.92f, 0.80f, 0.54f),
                    new Color(0.74f, 0.44f, 0.18f), new Color(0.52f, 0.28f, 0.10f), withSprinkles: true, seed: 84101);
                SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.20f);
                AddIrregularCrumb(b, new Vector3(0.68f, 0.02f, 0.22f), new Vector3(0.28f, 0.16f, 0.24f),
                    doughBot, doughMid, doughTop, 84119);
            }
            else if (variant == 1)
            {
                // Fluted piped Meringue kiss topped with a dark raspberry & two tiny fresh mint leaves!
                AddMeringueSwirl(b, new Vector3(0f, -0.04f, 0f), 0.64f, 0.94f, 7,
                    new Color(0.82f, 0.77f, 0.66f), new Color(0.96f, 0.93f, 0.86f), new Color(0.88f, 0.70f, 0.42f), 84151);
                SetSurf(b, RealLook.HardCandy, 0.16f, false, 0.08f);
                AddIrregularCrumb(b, new Vector3(0f, 0.90f, 0f), new Vector3(0.18f, 0.18f, 0.18f),
                    new Color(0.44f, 0.08f, 0.14f), new Color(0.70f, 0.14f, 0.22f), new Color(0.82f, 0.22f, 0.30f), 84163);
                b.SurfaceShade = 0f;
                b.AddLeafCard(new Vector3(0.18f, 0.22f, 0.38f), new Vector3(0.32f, 0.28f, 0.24f), new Vector3(-0.24f, 0f, 0.32f),
                    card: 4, tint: mintTint, normalCentre: new Vector3(0f, 0.3f, 0f), swayFoot: 0.05f, swayTop: 0.32f, shade: 0.12f, bend: 1);
            }
            else if (variant == 2)
            {
                // Pair of smooth sugar-coated fruit gumdrops (apricot & pistachio)
                AddRealSingleGumdrop(b, new Vector3(-0.34f, -0.06f, 0.12f), 0.46f, 0.60f, 16, 9, new Color(0.88f, 0.48f, 0.16f), 84201);
                AddRealSingleGumdrop(b, new Vector3( 0.38f, -0.06f, -0.18f), 0.38f, 0.50f, 16, 9, new Color(0.42f, 0.70f, 0.34f), 84209);
            }
            else
            {
                // Fresh real culinary mint sprig (leaf card 4) + broken Biscuit & Wafer crumbs!
                SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.22f);
                AddIrregularCrumb(b, new Vector3(-0.26f, 0.0f, 0.18f), new Vector3(0.30f, 0.18f, 0.26f), doughBot, doughMid, doughTop, 84301);
                SetSurf(b, RealLook.Wafer, 0.60f, false, 0.16f);
                AddIrregularCrumb(b, new Vector3( 0.32f, 0.0f, -0.14f), new Vector3(0.24f, 0.14f, 0.28f), doughBot, doughMid, doughTop, 84313);

                b.SurfaceShade = 0f;
                for (int lf = 0; lf < 4; lf++)
                {
                    float a = lf * 1.57f + 0.35f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 s = new Vector3(-d.z, 0f, d.x);
                    Vector3 foot = d * 0.06f + Vector3.up * 0.02f;
                    Vector3 upVec = (d * 0.58f + Vector3.up * 0.82f).normalized * (0.62f + (lf & 1) * 0.16f);
                    b.AddLeafCard(foot, upVec, s * 0.56f, card: 4, tint: mintTint,
                        normalCentre: new Vector3(0f, -0.8f, 0f), swayFoot: 0.04f, swayTop: 0.36f, shade: 0.14f, bend: 1);
                }
            }
            return b.ToMesh("CandyVerge_" + variant);
        }

        static Mesh BuildCandyCrumbCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 84600 + variant * 113;
            Color bDark = new Color(0.52f, 0.34f, 0.16f);
            Color bMid  = new Color(0.76f, 0.54f, 0.28f);
            Color bTop  = new Color(0.88f, 0.68f, 0.38f);

            if (variant == 2)
            {
                // Broken crisp Wafer pieces resting at casual angles
                SetSurf(b, RealLook.Wafer, 0.60f, false, 0.18f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.45f, 0.04f, -0.18f), new Vector3(0.42f, 0.16f, 0.24f), 0.26f, 0.055f, bDark, bTop, Vector3.up);
                SetSurf(b, RealLook.Biscuit, 0.58f, false, 0.22f);
                AddIrregularCrumb(b, new Vector3(-0.38f, 0.0f, 0.32f), new Vector3(0.26f, 0.15f, 0.22f), bDark, bMid, bTop, seed + 17);
                AddIrregularCrumb(b, new Vector3( 0.44f, 0.0f, -0.26f), new Vector3(0.20f, 0.12f, 0.18f), bDark, bMid, bTop, seed + 29);
                return b.ToMesh("CandyCrumb_2");
            }

            // Scattered Sponge & Biscuit crumbs
            int count = 4;
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * (Mathf.PI * 2f) + variant * 0.7f;
                float r = 0.22f + 0.52f * SceneryNoise.Hash(i, seed, 7);
                float sz = 0.18f + 0.24f * SceneryNoise.Hash(i, seed, 13);
                bool sponge = ((i + variant) & 1) == 0;
                SetSurf(b, sponge ? RealLook.Sponge : RealLook.Biscuit, 0.60f, false, 0.20f);
                Color mid = sponge ? new Color(0.88f, 0.68f, 0.34f) : bMid;
                AddIrregularCrumb(b, new Vector3(Mathf.Cos(a) * r, -0.02f, Mathf.Sin(a) * r),
                    new Vector3(sz * 1.2f, sz * 0.65f, sz), bDark, mid, bTop, seed + i * 23);
            }
            return b.ToMesh("CandyCrumb_" + variant);
        }

        internal static Mesh BuildRealChocoRiverMesh(BiomeWorldLayout.LavaRiverPath river, int seed)
        {
            var b = new SceneryMeshBuilder();
            if (river.Points == null || river.Points.Length < 2) return b.ToMesh("ChocoRiverReal");

            var pts = river.Points;
            int n = pts.Length;
            const int cols = 5; // across width for smooth thick flowing wave profile!
            float halfW = river.HalfWidth * 1.24f;

            var grid = new Vector3[n, cols];
            var uvs  = new Vector2[n, cols];
            var colsV = new Color[n, cols];
            var norms = new Vector3[n, cols];

            Color deepChoc  = new Color(0.22f, 0.105f, 0.055f); // rich dark molten couverture
            Color crestChoc = new Color(0.39f, 0.210f, 0.110f); // glossy sunlit chocolate wave crest
            Color bankSwirl = new Color(0.46f, 0.265f, 0.135f); // warm milk-chocolate/caramel bank eddy

            float runAlong = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) runAlong += Vector3.Distance(pts[i], pts[i - 1]);
                Vector3 tang = i == 0 ? (pts[1] - pts[0])
                    : (i == n - 1 ? (pts[n - 1] - pts[n - 2]) : (pts[i + 1] - pts[i - 1]));
                tang.y = 0f;
                if (tang.sqrMagnitude < 0.001f) tang = Vector3.forward;
                tang.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, tang).normalized;

                float wMul = 0.88f + 0.24f * Mathf.Sin(i * 0.85f);
                float surfY = pts[i].y - 0.50f;

                for (int c = 0; c < cols; c++)
                {
                    float s = (c / (float)(cols - 1)) * 2f - 1f; // -1..+1
                    float lat = s * halfW * wMul;
                    float edgeFade = 1f - s * s; // 0 at banks, 1 in center
                    // Thick slow viscous chocolate waves flowing gently along the river
                    float waveA = Mathf.Sin(runAlong * 0.42f + s * 1.65f + seed * 0.13f);
                    float waveB = Mathf.Cos(runAlong * 0.24f - s * 2.30f - seed * 0.29f);
                    float waveH = (waveA * 0.095f + waveB * 0.055f) * (0.25f + 0.75f * edgeFade);

                    grid[i, c] = new Vector3(pts[i].x + right.x * lat, surfY + waveH, pts[i].z + right.z * lat);
                    uvs[i, c] = new Vector2(lat, runAlong);
                    float crestT = Mathf.Clamp01(0.5f + waveA * 0.35f + waveB * 0.20f);
                    Color baseC = Color.Lerp(deepChoc, crestChoc, crestT);
                    colsV[i, c] = Color.Lerp(bankSwirl, baseC, Mathf.Clamp01(edgeFade * 1.4f));
                }
            }

            // Compute smooth vertex normals from neighbouring wave heights so sun specular glides across slow ripples!
            for (int i = 0; i < n; i++)
            {
                int iPrev = Mathf.Max(0, i - 1);
                int iNext = Mathf.Min(n - 1, i + 1);
                for (int c = 0; c < cols; c++)
                {
                    int cPrev = Mathf.Max(0, c - 1);
                    int cNext = Mathf.Min(cols - 1, c + 1);
                    Vector3 dAlong = grid[iNext, c] - grid[iPrev, c];
                    Vector3 dAcross = grid[i, cNext] - grid[i, cPrev];
                    Vector3 nrm = Vector3.Cross(dAlong, dAcross);
                    if (nrm.y < 0f) nrm = -nrm;
                    norms[i, c] = nrm.sqrMagnitude > 1e-6f ? nrm.normalized : Vector3.up;
                }
            }

            SetSurf(b, RealLook.Chocolate, 0.68f, false, 0.0f);
            for (int i = 0; i < n - 1; i++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    AddSmoothOutwardQuadUV(b,
                        grid[i, c], grid[i + 1, c], grid[i + 1, c + 1], grid[i, c + 1],
                        norms[i, c], norms[i + 1, c], norms[i + 1, c + 1], norms[i, c + 1],
                        colsV[i, c], colsV[i + 1, c], colsV[i + 1, c + 1], colsV[i, c + 1],
                        uvs[i, c], uvs[i + 1, c], uvs[i + 1, c + 1], uvs[i, c + 1],
                        Vector3.up);
                }
            }

            return b.ToMesh("ChocoRiverReal");
        }

        internal static Mesh BuildRealChocoPoolMesh(BiomeWorldLayout.BasinSite pool, int seed)
        {
            var b = new SceneryMeshBuilder();
            const int segs = 20;
            const int rings = 3;
            float rx = pool.RadiusX * 1.24f;
            float rz = pool.RadiusZ * 1.24f;
            float[] rFracs = { 0.36f, 0.72f, 1.00f };

            Color deepChoc  = new Color(0.22f, 0.105f, 0.055f);
            Color crestChoc = new Color(0.38f, 0.205f, 0.108f);
            Color rimChoc   = new Color(0.45f, 0.260f, 0.130f);

            var pts = new Vector3[rings, segs];
            var nrms = new Vector3[rings, segs];
            var cols = new Color[rings, segs];

            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float wob = 1f + 0.11f * Mathf.Sin(a * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a * 5f - seed * 0.23f);
                    float lx = Mathf.Cos(a) * rx * rFracs[r] * wob;
                    float lz = Mathf.Sin(a) * rz * rFracs[r] * wob;
                    float ripple = Mathf.Sin(rFracs[r] * 7.5f + a * 2f + seed * 0.2f) * (r == rings - 1 ? 0.01f : 0.085f);
                    pts[r, j] = BiomeWorldLayout.BasinWorldPoint(pool, lx, lz, pool.SurfaceY + ripple);
                    float slope = Mathf.Cos(rFracs[r] * 7.5f + a * 2f + seed * 0.2f) * (r == rings - 1 ? 0.03f : 0.22f);
                    Vector3 radW = (pts[r, j] - new Vector3(pool.Center.x, pts[r, j].y, pool.Center.z)).normalized;
                    nrms[r, j] = (Vector3.up - radW * slope).normalized;
                    cols[r, j] = r == rings - 1 ? rimChoc : Color.Lerp(deepChoc, crestChoc, 0.5f + ripple * 5f);
                }
            }

            SetSurf(b, RealLook.Chocolate, 0.68f, false, 0.0f);
            Vector3 centerP = new Vector3(pool.Center.x, pool.SurfaceY + 0.06f, pool.Center.z);
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                AddOutwardTri(b, centerP, pts[0, jNext], pts[0, j], crestChoc, cols[0, jNext], cols[0, j], Vector3.up);
            }
            for (int r = 0; r < rings - 1; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Vector3 p0 = pts[r, j];
                    Vector3 p1 = pts[r + 1, j];
                    Vector3 p2 = pts[r + 1, jNext];
                    Vector3 p3 = pts[r, jNext];
                    AddSmoothOutwardQuadUV(b, p0, p1, p2, p3,
                        nrms[r, j], nrms[r + 1, j], nrms[r + 1, jNext], nrms[r, jNext],
                        cols[r, j], cols[r + 1, j], cols[r + 1, jNext], cols[r, jNext],
                        new Vector2(p0.x, p0.z), new Vector2(p1.x, p1.z), new Vector2(p2.x, p2.z), new Vector2(p3.x, p3.z),
                        Vector3.up);
                }
            }

            return b.ToMesh("ChocoPoolReal");
        }

        static Mesh BuildRealChocoPoolSwirlRim(BiomeWorldLayout.BasinSite pool, int seed)
        {
            var b = new SceneryMeshBuilder();
            Color caramel = new Color(0.76f, 0.46f, 0.18f);
            Color cream   = new Color(0.95f, 0.89f, 0.76f);
            Color chocWet = new Color(0.32f, 0.17f, 0.085f);

            const int segs = 32;
            float y = pool.SurfaceY + 0.024f;

            SetSurf(b, RealLook.Icing, 0.32f, false, 0.06f);
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                float w0 = 1f + 0.11f * Mathf.Sin(a0 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a0 * 5f - seed * 0.23f);
                float w1 = 1f + 0.11f * Mathf.Sin(a1 * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a1 * 5f - seed * 0.23f);
                float outerW0 = w0 * (1.03f + 0.08f * Mathf.Sin(a0 * 7f + seed * 0.61f));
                float outerW1 = w1 * (1.03f + 0.08f * Mathf.Sin(a1 * 7f + seed * 0.61f));

                Vector3 in0  = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a0) * pool.RadiusX * 0.82f * w0, Mathf.Sin(a0) * pool.RadiusZ * 0.82f * w0, y);
                Vector3 out0 = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a0) * pool.RadiusX * 1.04f * outerW0, Mathf.Sin(a0) * pool.RadiusZ * 1.04f * outerW0, y + 0.032f);
                Vector3 in1  = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a1) * pool.RadiusX * 0.82f * w1, Mathf.Sin(a1) * pool.RadiusZ * 0.82f * w1, y);
                Vector3 out1 = BiomeWorldLayout.BasinWorldPoint(pool, Mathf.Cos(a1) * pool.RadiusX * 1.04f * outerW1, Mathf.Sin(a1) * pool.RadiusZ * 1.04f * outerW1, y + 0.032f);

                Color edgeC = (j % 4 == 0) ? cream : caramel;
                AddSmoothOutwardQuadUV(b, in0, in1, out1, out0,
                    Vector3.up, Vector3.up, Vector3.up, Vector3.up,
                    chocWet, chocWet, edgeC, edgeC,
                    new Vector2(in0.x, in0.z), new Vector2(in1.x, in1.z), new Vector2(out1.x, out1.z), new Vector2(out0.x, out0.z),
                    Vector3.up);
            }

            return b.ToMesh("ChocoPoolRim");
        }

        // =====================================================================================
        //  REAL-LOOK ROBOTFACTORY & STEEL YARD MESH BUILDERS (Working Plant After Rain)
        // =====================================================================================

        static readonly Color PlantSteelDark  = new Color(0.20f, 0.22f, 0.25f);
        static readonly Color PlantSteelMid   = new Color(0.38f, 0.41f, 0.45f);
        static readonly Color PlantSteelLight = new Color(0.54f, 0.58f, 0.62f);
        static readonly Color PlantRustDark   = new Color(0.36f, 0.15f, 0.08f);
        static readonly Color PlantRustMid    = new Color(0.66f, 0.30f, 0.14f); // rich iron-oxide rust
        static readonly Color PlantRustLight  = new Color(0.78f, 0.39f, 0.18f);
        static readonly Color PlantBrickDk    = new Color(0.46f, 0.20f, 0.13f); // warm aged red brick
        static readonly Color PlantBrickLit   = new Color(0.76f, 0.36f, 0.22f);
        static readonly Color PlantGreen      = new Color(0.22f, 0.48f, 0.28f); // classic industrial machinery green
        static readonly Color PlantGreenDk    = new Color(0.11f, 0.27f, 0.15f);
        static readonly Color PlantOrange     = new Color(0.88f, 0.40f, 0.13f); // weathered machinery orange
        static readonly Color PlantOrangeDk   = new Color(0.54f, 0.23f, 0.07f);
        static readonly Color PlantTeal       = new Color(0.20f, 0.49f, 0.50f); // weathered industrial teal
        static readonly Color PlantTealDk     = new Color(0.11f, 0.29f, 0.31f);
        static readonly Color PlantYellow     = new Color(0.92f, 0.72f, 0.16f); // bold weathered safety yellow
        static readonly Color PlantYellowDk   = new Color(0.58f, 0.42f, 0.09f);
        static readonly Color PlantOchre      = new Color(0.76f, 0.60f, 0.34f); // warm ochre plaster/paint
        static readonly Color PlantConcreteDk = new Color(0.34f, 0.35f, 0.34f); // rain-damp concrete base
        static readonly Color PlantConcrete   = new Color(0.54f, 0.54f, 0.51f);
        static readonly Color PlantGlassDark  = new Color(0.11f, 0.15f, 0.17f); // dirty rain-streaked glass
        static readonly Color PlantGlassMid   = new Color(0.20f, 0.26f, 0.28f);

        static void AddRealWindowBandZ(SceneryMeshBuilder b, float x0, float x1, float y0, float y1,
                                       float zWall, float outSign, int panes)
        {
            float zGlass = zWall + outSign * 0.020f;
            float zGrime = zWall + outSign * 0.056f;
            float zMin = outSign > 0f ? zWall - 0.04f : zWall - 0.18f;
            float zMax = outSign > 0f ? zWall + 0.18f : zWall + 0.04f;
            float lintelMin = outSign > 0f ? zWall - 0.04f : zWall - 0.24f;
            float lintelMax = outSign > 0f ? zWall + 0.24f : zWall + 0.04f;
            float sillMin = outSign > 0f ? zWall - 0.04f : zWall - 0.26f;
            float sillMax = outSign > 0f ? zWall + 0.26f : zWall + 0.04f;
            Vector3 outN = new Vector3(0f, 0f, outSign);

            // 1. Deeply recessed dirty dark glass backing (visible on all unlit dark panes!)
            SetSurf(b, RealLook.None, 0f, false, 0.42f);
            AddOutwardQuad(b,
                new Vector3(x0, y0, zGlass), new Vector3(x0, y1, zGlass),
                new Vector3(x1, y1, zGlass), new Vector3(x1, y0, zGlass),
                PlantGlassDark, PlantGlassMid, PlantGlassMid, PlantGlassDark, outN);

            // 2. Opaque rain-soot & grime edge strips sitting in front of lit glass (zGrime > zLit = 0.036)
            //    so every lit window shows genuine dirty weathered edges rather than clean flat rectangles!
            SetSurf(b, RealLook.StainedWall, 0.26f, false, 0.52f);
            Color grimeDk = new Color(0.08f, 0.09f, 0.10f);
            Color grimeLt = new Color(0.16f, 0.17f, 0.16f);
            float topDirt = Mathf.Min(0.24f, (y1 - y0) * 0.13f);
            float botDirt = Mathf.Min(0.18f, (y1 - y0) * 0.10f);
            float sideDirt = 0.15f;
            AddOutwardQuad(b, new Vector3(x0, y1 - topDirt, zGrime), new Vector3(x0, y1, zGrime),
                new Vector3(x1, y1, zGrime), new Vector3(x1, y1 - topDirt, zGrime), grimeLt, grimeDk, grimeDk, grimeLt, outN);
            AddOutwardQuad(b, new Vector3(x0, y0, zGrime), new Vector3(x0, y0 + botDirt, zGrime),
                new Vector3(x1, y0 + botDirt, zGrime), new Vector3(x1, y0, zGrime), grimeDk, grimeLt, grimeLt, grimeDk, outN);
            AddOutwardQuad(b, new Vector3(x0, y0, zGrime), new Vector3(x0, y1, zGrime),
                new Vector3(x0 + sideDirt, y1, zGrime), new Vector3(x0 + sideDirt, y0, zGrime), grimeDk, grimeDk, grimeLt, grimeLt, outN);
            AddOutwardQuad(b, new Vector3(x1 - sideDirt, y0, zGrime), new Vector3(x1 - sideDirt, y1, zGrime),
                new Vector3(x1, y1, zGrime), new Vector3(x1, y0, zGrime), grimeLt, grimeLt, grimeDk, grimeDk, outN);

            // 3. Protruding concrete/stone sill + deep overhanging steel lintel
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(b, x0 - 0.12f, x1 + 0.12f, y0 - 0.16f, y0 + 0.04f, sillMin, sillMax,
                PlantConcreteDk, PlantConcrete, PlantConcrete, includeBottom: true);

            SetSurf(b, RealLook.RustMetal, 0.54f, false, 0.28f);
            GreenWorldMeshes.AddAxisBox(b, x0 - 0.10f, x1 + 0.10f, y1 - 0.04f, y1 + 0.16f, lintelMin, lintelMax,
                PlantSteelDark, PlantRustMid, PlantSteelMid, includeBottom: true);

            // 4. Industrial steel-sash grid: 2 horizontal glazing transoms + primary mullions + secondary muntin bars!
            SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.28f);
            float yBar1 = Mathf.Lerp(y0, y1, 0.34f);
            float yBar2 = Mathf.Lerp(y0, y1, 0.68f);
            GreenWorldMeshes.AddAxisBox(b, x0, x1, yBar1 - 0.045f, yBar1 + 0.045f, zMin, zMax, PlantSteelDark, PlantSteelMid, PlantSteelLight);
            GreenWorldMeshes.AddAxisBox(b, x0, x1, yBar2 - 0.045f, yBar2 + 0.045f, zMin, zMax, PlantSteelDark, PlantSteelMid, PlantSteelLight);

            int totalCols = Mathf.Max(1, panes) * 2;
            for (int c = 0; c <= totalCols; c++)
            {
                float mx = Mathf.Lerp(x0, x1, c / (float)totalCols);
                bool outer = (c == 0 || c == totalCols);
                bool major = (c & 1) == 0;
                float hw = outer ? 0.10f : (major ? 0.055f : 0.028f);
                float barMin = major ? zMin : (outSign > 0f ? zWall + 0.04f : zWall - 0.12f);
                float barMax = major ? zMax : (outSign > 0f ? zWall + 0.12f : zWall - 0.04f);
                GreenWorldMeshes.AddAxisBox(b, mx - hw, mx + hw, y0, y1, barMin, barMax,
                    PlantSteelDark, PlantSteelMid, PlantSteelLight);
            }
        }

        static void AddRealWindowBandX(SceneryMeshBuilder b, float z0, float z1, float y0, float y1,
                                       float xWall, float outSign, int panes)
        {
            float xGlass = xWall + outSign * 0.020f;
            float xGrime = xWall + outSign * 0.056f;
            float xMin = outSign > 0f ? xWall - 0.04f : xWall - 0.18f;
            float xMax = outSign > 0f ? xWall + 0.18f : xWall + 0.04f;
            float lintelMin = outSign > 0f ? xWall - 0.04f : xWall - 0.24f;
            float lintelMax = outSign > 0f ? xWall + 0.24f : xWall + 0.04f;
            float sillMin = outSign > 0f ? xWall - 0.04f : xWall - 0.26f;
            float sillMax = outSign > 0f ? xWall + 0.26f : xWall + 0.04f;
            Vector3 outN = new Vector3(outSign, 0f, 0f);

            SetSurf(b, RealLook.None, 0f, false, 0.42f);
            AddOutwardQuad(b,
                new Vector3(xGlass, y0, z0), new Vector3(xGlass, y1, z0),
                new Vector3(xGlass, y1, z1), new Vector3(xGlass, y0, z1),
                PlantGlassDark, PlantGlassMid, PlantGlassMid, PlantGlassDark, outN);

            // Opaque rain-soot & grime edge borders in front of recessed lit glass
            SetSurf(b, RealLook.StainedWall, 0.26f, false, 0.52f);
            Color grimeDk = new Color(0.08f, 0.09f, 0.10f);
            Color grimeLt = new Color(0.16f, 0.17f, 0.16f);
            float topDirt = Mathf.Min(0.24f, (y1 - y0) * 0.13f);
            float botDirt = Mathf.Min(0.18f, (y1 - y0) * 0.10f);
            float sideDirt = 0.15f;
            AddOutwardQuad(b, new Vector3(xGrime, y1 - topDirt, z0), new Vector3(xGrime, y1, z0),
                new Vector3(xGrime, y1, z1), new Vector3(xGrime, y1 - topDirt, z1), grimeLt, grimeDk, grimeDk, grimeLt, outN);
            AddOutwardQuad(b, new Vector3(xGrime, y0, z0), new Vector3(xGrime, y0 + botDirt, z0),
                new Vector3(xGrime, y0 + botDirt, z1), new Vector3(xGrime, y0, z1), grimeDk, grimeLt, grimeLt, grimeDk, outN);
            AddOutwardQuad(b, new Vector3(xGrime, y0, z0), new Vector3(xGrime, y1, z0),
                new Vector3(xGrime, y1, z0 + sideDirt), new Vector3(xGrime, y0, z0 + sideDirt), grimeDk, grimeDk, grimeLt, grimeLt, outN);
            AddOutwardQuad(b, new Vector3(xGrime, y0, z1 - sideDirt), new Vector3(xGrime, y1, z1 - sideDirt),
                new Vector3(xGrime, y1, z1), new Vector3(xGrime, y0, z1), grimeLt, grimeLt, grimeDk, grimeDk, outN);

            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(b, sillMin, sillMax, y0 - 0.16f, y0 + 0.04f, z0 - 0.12f, z1 + 0.12f,
                PlantConcreteDk, PlantConcrete, PlantConcrete, includeBottom: true);

            SetSurf(b, RealLook.RustMetal, 0.54f, false, 0.28f);
            GreenWorldMeshes.AddAxisBox(b, lintelMin, lintelMax, y1 - 0.04f, y1 + 0.16f, z0 - 0.10f, z1 + 0.10f,
                PlantSteelDark, PlantRustMid, PlantSteelMid, includeBottom: true);

            SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.28f);
            float yBar1 = Mathf.Lerp(y0, y1, 0.34f);
            float yBar2 = Mathf.Lerp(y0, y1, 0.68f);
            GreenWorldMeshes.AddAxisBox(b, xMin, xMax, yBar1 - 0.045f, yBar1 + 0.045f, z0, z1, PlantSteelDark, PlantSteelMid, PlantSteelLight);
            GreenWorldMeshes.AddAxisBox(b, xMin, xMax, yBar2 - 0.045f, yBar2 + 0.045f, z0, z1, PlantSteelDark, PlantSteelMid, PlantSteelLight);

            int totalCols = Mathf.Max(1, panes) * 2;
            for (int c = 0; c <= totalCols; c++)
            {
                float mz = Mathf.Lerp(z0, z1, c / (float)totalCols);
                bool outer = (c == 0 || c == totalCols);
                bool major = (c & 1) == 0;
                float hw = outer ? 0.10f : (major ? 0.055f : 0.028f);
                float barMin = major ? xMin : (outSign > 0f ? xWall + 0.04f : xWall - 0.12f);
                float barMax = major ? xMax : (outSign > 0f ? xWall + 0.12f : xWall - 0.04f);
                GreenWorldMeshes.AddAxisBox(b, barMin, barMax, y0, y1, mz - hw, mz + hw,
                    PlantSteelDark, PlantSteelMid, PlantSteelLight);
            }
        }

        static void AddRealSlattedCrate(SceneryMeshBuilder b, Vector3 baseCenter, float w, float h, float d)
        {
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            Color woodDark = new Color(0.34f, 0.25f, 0.15f);
            Color woodMid  = new Color(0.56f, 0.43f, 0.26f);
            Color woodLit  = new Color(0.68f, 0.54f, 0.34f);

            // Recessed inner plank crate body
            SetSurf(b, RealLook.Planks, 0.58f, false, 0.26f);
            GreenWorldMeshes.AddAxisBox(b,
                baseCenter.x - hw + 0.06f, baseCenter.x + hw - 0.06f,
                baseCenter.y, baseCenter.y + h - 0.04f,
                baseCenter.z - hd + 0.06f, baseCenter.z + hd - 0.06f,
                woodDark, woodMid, woodLit);

            // Protruding perimeter wooden battens & top lid rails
            SetSurf(b, RealLook.Planks, 0.56f, false, 0.10f);
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw, baseCenter.x + hw, baseCenter.y, baseCenter.y + 0.14f, baseCenter.z - hd, baseCenter.z + hd, woodDark, woodMid, woodLit);
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw, baseCenter.x + hw, baseCenter.y + h - 0.14f, baseCenter.y + h, baseCenter.z - hd, baseCenter.z + hd, woodDark, woodMid, woodLit);

            // 4 corner vertical wood posts + rusted iron corner straps
            SetSurf(b, RealLook.Planks, 0.56f, turn: true, shade: 0.12f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float cx = baseCenter.x + sx * (hw - 0.07f);
                    float cz = baseCenter.z + sz * (hd - 0.07f);
                    GreenWorldMeshes.AddAxisBox(b, cx - 0.075f, cx + 0.075f, baseCenter.y + 0.12f, baseCenter.y + h - 0.12f, cz - 0.075f, cz + 0.075f, woodDark, woodLit, woodLit);
                }
            }

            // Diagonal wooden brace slat on +Z and -Z faces + rusted iron strapping bands
            SetSurf(b, RealLook.Planks, 0.56f, false, 0.08f);
            GreenWorldMeshes.AddOrientedBeam(b,
                new Vector3(baseCenter.x - hw + 0.12f, baseCenter.y + 0.14f, baseCenter.z + hd - 0.02f),
                new Vector3(baseCenter.x + hw - 0.12f, baseCenter.y + h - 0.14f, baseCenter.z + hd - 0.02f),
                0.06f, 0.035f, woodDark, woodLit, Vector3.forward);
            SetSurf(b, RealLook.RustMetal, 0.65f, false, 0.18f);
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw - 0.015f, baseCenter.x + hw + 0.015f,
                baseCenter.y + h - 0.20f, baseCenter.y + h - 0.13f,
                baseCenter.z - hd - 0.015f, baseCenter.z + hd + 0.015f, PlantRustDark, PlantRustMid, PlantRustLight);
        }

        static void AddRealRustedDrum(SceneryMeshBuilder b, Vector3 basePos, Quaternion rot,
                                      float radius, float height, Color paintCol, int segs)
        {
            Vector3 up = rot * Vector3.up;
            Color paintDk = Palette.Darker(paintCol, 0.34f);

            // Painted weathered steel drum body with rain-darkened foot
            SetSurf(b, RealLook.PaintedSteel, 0.20f, false, 0.18f);
            AddSmoothWrappedCylinder(b, basePos, basePos + up * (height * 0.45f), radius, radius, segs, paintDk, paintCol, false, false);
            SetSurf(b, RealLook.PaintedSteel, 0.20f, false, 0.06f);
            AddSmoothWrappedCylinder(b, basePos + up * (height * 0.45f), basePos + up * height, radius, radius, segs, paintCol, paintCol, true, false);

            // Protruding rolled steel chime ribs + rusted upper rim collar & bung cap!
            SetSurf(b, RealLook.RustMetal, 0.66f, false, 0.18f);
            float[] hoopFracs = { 0.04f, 0.34f, 0.66f, 0.96f };
            for (int h = 0; h < hoopFracs.Length; h++)
            {
                float hy = height * hoopFracs[h];
                float hr = radius + (h == 0 || h == 3 ? 0.035f : 0.025f);
                AddSmoothWrappedCylinder(b, basePos + up * (hy - 0.03f), basePos + up * (hy + 0.03f),
                    hr, hr, segs, PlantRustDark, PlantRustMid, h == 3, false);
            }
            // Top bung plug
            Vector3 bungPos = basePos + up * (height + 0.01f) + (rot * new Vector3(radius * 0.42f, 0f, 0.08f));
            AddSmoothWrappedCylinder(b, bungPos, bungPos + up * 0.06f, 0.055f, 0.055f, 5, PlantSteelDark, PlantSteelLight, true, false);
        }

        static void AddRealCableTray(SceneryMeshBuilder b, Vector3 a, Vector3 end, float halfW)
        {
            Vector3 d = end - a;
            float len = d.magnitude;
            if (len < 0.2f) return;
            Vector3 fwd = d / len;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            if (right.sqrMagnitude < 1e-4f) right = Vector3.right;
            right.Normalize();

            // Galvanized/rusted perforated steel side channels
            SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.24f);
            GreenWorldMeshes.AddOrientedBeam(b, a - right * halfW, end - right * halfW, 0.035f, 0.075f, PlantSteelDark, PlantRustMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(b, a + right * halfW, end + right * halfW, 0.035f, 0.075f, PlantSteelDark, PlantRustMid, Vector3.up);

            // Transverse ladder rungs
            int rungs = Mathf.Clamp(Mathf.RoundToInt(len / 1.15f), 2, 8);
            for (int r = 0; r <= rungs; r++)
            {
                Vector3 rp = Vector3.Lerp(a, end, r / (float)rungs) - Vector3.up * 0.045f;
                GreenWorldMeshes.AddOrientedBeam(b, rp - right * halfW, rp + right * halfW, 0.03f, 0.02f, PlantSteelDark, PlantSteelMid, Vector3.up);
            }

            // 3 heavy dark rubber cables routed inside the tray
            SetSurf(b, RealLook.RubberTile, 0.40f, false, 0.22f);
            Color cabCol = new Color(0.14f, 0.15f, 0.17f);
            for (int c = -1; c <= 1; c++)
            {
                Vector3 off = right * (c * halfW * 0.54f) + Vector3.up * 0.015f;
                GreenWorldMeshes.AddOrientedBeam(b, a + off, end + off, 0.038f, 0.038f, new Color(0.08f, 0.09f, 0.10f), cabCol, Vector3.up);
            }
        }

        static void AddRealCraneHook(SceneryMeshBuilder b, Vector3 blockCenter, float sc)
        {
            // Heavy sheave pulley block (chipped yellow-black hazard cheek plates + central axle pin + pulley wheel)
            SetSurf(b, RealLook.PaintedSteel, 0.30f, false, 0.16f);
            GreenWorldMeshes.AddAxisBox(b,
                blockCenter.x - 0.52f * sc, blockCenter.x + 0.52f * sc,
                blockCenter.y - 0.42f * sc, blockCenter.y + 0.42f * sc,
                blockCenter.z - 0.26f * sc, blockCenter.z + 0.26f * sc,
                PlantYellowDk, PlantYellow, PlantYellow, includeBottom: true);
            // Black hazard side stripe bands & protruding pulley axle pin
            SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(b,
                blockCenter.x - 0.54f * sc, blockCenter.x + 0.54f * sc,
                blockCenter.y - 0.14f * sc, blockCenter.y + 0.14f * sc,
                blockCenter.z - 0.28f * sc, blockCenter.z + 0.28f * sc,
                PlantSteelDark, PlantSteelDark, PlantSteelMid);
            AddSmoothWrappedCylinder(b, blockCenter - Vector3.forward * (0.34f * sc), blockCenter + Vector3.forward * (0.34f * sc),
                0.15f * sc, 0.15f * sc, 6, PlantSteelDark, PlantSteelLight, true, true);

            // Forged steel swivel collar + curved C-hook shank -> saddle -> tapered upward bill + safety latch!
            Vector3 p0 = blockCenter + Vector3.down * (0.42f * sc);
            Vector3 p1 = blockCenter + new Vector3(0.00f, -0.78f, 0f) * sc;
            Vector3 p2 = blockCenter + new Vector3(0.32f, -1.16f, 0f) * sc;
            Vector3 p3 = blockCenter + new Vector3(0.18f, -1.62f, 0f) * sc;
            Vector3 p4 = blockCenter + new Vector3(-0.32f, -1.68f, 0f) * sc;
            Vector3 p5 = blockCenter + new Vector3(-0.56f, -1.28f, 0f) * sc;
            Vector3 p6 = blockCenter + new Vector3(-0.42f, -0.96f, 0f) * sc;

            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.14f);
            Color forgeDk = new Color(0.16f, 0.17f, 0.19f);
            Color forgeLt = new Color(0.36f, 0.37f, 0.39f);
            AddSmoothWrappedCylinder(b, p1, p0, 0.16f * sc, 0.19f * sc, 6, forgeDk, forgeLt, true, false);
            GreenWorldMeshes.AddOrientedBeam(b, p1, p2, 0.14f * sc, 0.12f * sc, forgeDk, forgeLt, Vector3.forward);
            GreenWorldMeshes.AddOrientedBeam(b, p2, p3, 0.17f * sc, 0.14f * sc, forgeDk, forgeLt, Vector3.forward);
            GreenWorldMeshes.AddOrientedBeam(b, p3, p4, 0.19f * sc, 0.16f * sc, forgeDk, forgeLt, Vector3.forward);
            GreenWorldMeshes.AddOrientedBeam(b, p4, p5, 0.15f * sc, 0.13f * sc, forgeDk, forgeLt, Vector3.forward);
            GreenWorldMeshes.AddOrientedBeam(b, p5, p6, 0.10f * sc, 0.09f * sc, forgeDk, forgeLt, Vector3.forward);
            // Thin safety latch clip closing the hook throat
            SetSurf(b, RealLook.PaintedSteel, 0.28f, false, 0.12f);
            GreenWorldMeshes.AddOrientedBeam(b, p1 + new Vector3(-0.08f, -0.05f, 0f) * sc, p6, 0.045f * sc, 0.04f * sc, PlantYellowDk, PlantYellow, Vector3.forward);
        }

        static Mesh BuildRealFactoryHall(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            float w = variant == 0 ? 18.0f : (variant == 1 ? 15.0f : 21.0f);
            float d = variant == 0 ? 14.0f : (variant == 1 ? 12.0f : 15.0f);
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = variant == 1 ? 6.6f : 7.8f;
            int sawBays = variant == 2 ? 4 : 3;
            float sawH = 2.85f;
            float bayW = w / sawBays;

            // 1. Damp rain-darkened concrete foundation plinth sunk -0.60 m
            SetSurf(b, RealLook.ConcreteFloor, 0.65f, false, 0.36f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.28f, hw + 0.28f, -0.60f, 0.92f, -hd - 0.28f, hd + 0.28f,
                PlantConcreteDk, PlantConcrete, PlantConcrete);

            // 2. Lower masonry section: warm aged RedBrick (var 0, 2) or brick base + warm ochre StainedWall (var 1)
            float lowerTop = variant == 1 ? 3.25f : 3.55f;
            if (variant == 1)
            {
                SetSurf(b, RealLook.RedBrick, 0.38f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, 0.88f, 1.95f, -hd, hd, PlantBrickDk, PlantBrickLit, PlantBrickLit);
                SetSurf(b, RealLook.StainedWall, 0.42f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, 1.92f, lowerTop, -hd, hd,
                    Palette.Darker(PlantOchre, 0.26f), PlantOchre, PlantConcrete);
            }
            else
            {
                SetSurf(b, RealLook.RedBrick, 0.38f, false, 0.20f);
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, 0.88f, lowerTop, -hd, hd,
                    PlantBrickDk, PlantBrickLit, new Color(0.64f, 0.34f, 0.22f));
            }

            // Stone/concrete belt course separating masonry base from upper corrugated steel siding
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.12f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.10f, hw + 0.10f, lowerTop - 0.04f, lowerTop + 0.18f, -hd - 0.10f, hd + 0.10f,
                PlantConcreteDk, PlantConcrete, PlantConcrete, includeBottom: true);

            // 3. Upper Corrugated steel cladding with distinct working-plant paint hues + rust runs!
            Color corrBot, corrTop;
            if (variant == 0)
            {
                corrBot = PlantGreenDk;                      // classic olive/industrial green corrugated hall
                corrTop = PlantGreen;
            }
            else if (variant == 1)
            {
                corrBot = new Color(0.46f, 0.22f, 0.13f);    // weathered oxide-red / rust iron cladding
                corrTop = new Color(0.68f, 0.34f, 0.18f);
            }
            else
            {
                corrBot = PlantTealDk;                       // industrial petrol-teal corrugated cladding
                corrTop = PlantTeal;
            }
            SetSurf(b, RealLook.Corrugated, 0.30f, turn: true, shade: 0.10f);
            GreenWorldMeshes.AddAxisBox(b, -hw, hw, lowerTop + 0.16f, wallH, -hd, hd, corrBot, corrTop, PlantRustMid);

            // Weathered fascia band beneath overhanging roof eaves (bold yellow, green or machinery orange!)
            Color trimMain = variant == 0 ? PlantYellow : (variant == 1 ? PlantGreen : PlantOrange);
            Color trimDark = variant == 0 ? PlantYellowDk : (variant == 1 ? PlantGreenDk : PlantOrangeDk);
            SetSurf(b, RealLook.PaintedSteel, 0.20f, false, 0.18f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.12f, hw + 0.12f, wallH - 0.72f, wallH - 0.08f, -hd - 0.12f, hd + 0.12f,
                trimDark, trimMain, PlantRustMid, includeBottom: true);

            // 4. Overhanging Asymmetric Saw-Tooth Roof Bays with steel mullions, gutters & shadowed undersides!
            float overZ = far ? 0.22f : 0.44f;
            float overX = far ? 0.16f : 0.32f;
            for (int bay = 0; bay < sawBays; bay++)
            {
                float x0 = -hw + bay * bayW;
                float x1 = x0 + bayW;
                float xPeak = x0 + bayW * 0.22f;
                float yBase = wallH;
                float yPeak = wallH + sawH;

                float xL = bay == 0 ? (x0 - overX) : x0;
                float xR = bay == sawBays - 1 ? (x1 + overX) : x1;
                Vector3 lb0 = new Vector3(xL, yBase - 0.06f, -hd - overZ);
                Vector3 lb1 = new Vector3(xL, yBase - 0.06f,  hd + overZ);
                Vector3 pk0 = new Vector3(xPeak, yPeak, -hd - overZ);
                Vector3 pk1 = new Vector3(xPeak, yPeak,  hd + overZ);
                Vector3 rb0 = new Vector3(xR, yBase - 0.06f, -hd - overZ);
                Vector3 rb1 = new Vector3(xR, yBase - 0.06f,  hd + overZ);

                // Steep north-light dirty clerestory skylight
                SetSurf(b, RealLook.None, 0f, false, 0.24f);
                b.AddFlatQuad(lb0, lb1, pk1, pk0, PlantGlassDark, PlantGlassDark, PlantGlassMid, PlantGlassMid);

                // Long weathered Corrugated iron back slope (alternating rusted oxide & galvanized sheets!)
                bool rustyBay = ((bay + variant) & 1) == 1;
                SetSurf(b, rustyBay ? RealLook.RustMetal : RealLook.Corrugated, rustyBay ? 0.52f : 0.48f, false, 0.08f);
                Color roofHi = rustyBay ? PlantRustLight : PlantSteelLight;
                Color roofLo = rustyBay ? PlantRustDark : PlantSteelDark;
                b.AddFlatQuad(pk0, pk1, rb1, rb0, roofHi, roofHi, roofLo, roofLo);
                if (!far)
                {
                    Vector3 th = Vector3.down * 0.16f;
                    SetSurf(b, RealLook.RustMetal, 0.60f, false, 0.44f);
                    b.AddFlatQuad(pk0 + th, rb0 + th, rb1 + th, pk1 + th, PlantSteelDark, PlantSteelDark, PlantSteelDark, PlantSteelDark);

                    // Steel mullions dividing the north-light skylight
                    SetSurf(b, RealLook.PaintedSteel, 0.45f, false, 0.18f);
                    for (int m = 1; m <= 3; m++)
                    {
                        float mz = Mathf.Lerp(-hd, hd, m / 4f);
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yBase, mz), new Vector3(xPeak, yPeak, mz),
                            0.06f, 0.08f, PlantSteelDark, PlantSteelMid, Vector3.right);
                    }

                    // Rusting box gutter along roof valley + rust streak running down the corrugated wall below!
                    SetSurf(b, RealLook.RustMetal, 0.68f, false, 0.26f);
                    GreenWorldMeshes.AddAxisBox(b, x0 - 0.14f, x0 + 0.14f, yBase - 0.22f, yBase + 0.04f, -hd - overZ, hd + overZ,
                        PlantRustDark, PlantRustMid, PlantRustMid);
                }

                // Front (+Z) & Back (-Z) Corrugated gable end cheeks
                SetSurf(b, RealLook.Corrugated, 0.56f, turn: true, shade: 0.16f);
                b.AddFlatTriangle(new Vector3(x1, yBase,  hd), new Vector3(xPeak, yPeak,  hd), new Vector3(x0, yBase,  hd), corrBot, corrTop, corrBot);
                b.AddFlatTriangle(new Vector3(x0, yBase, -hd), new Vector3(xPeak, yPeak, -hd), new Vector3(x1, yBase, -hd), corrBot, corrTop, corrBot);
            }

            if (!far)
            {
                // 5. Structural steel H-pilasters with bolted baseplates & vertical rust runs
                for (int p = 0; p <= sawBays; p++)
                {
                    float px = -hw + p * bayW;
                    bool blocksDoor = Mathf.Abs(px) < 3.45f;
                    SetSurf(b, RealLook.PaintedSteel, 0.46f, turn: true, shade: 0.16f);
                    if (!blocksDoor)
                        GreenWorldMeshes.AddAxisBox(b, px - 0.20f, px + 0.20f, 0.65f, wallH,  hd - 0.04f,  hd + 0.30f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.20f, px + 0.20f, 0.65f, wallH, -hd - 0.30f, -hd + 0.04f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
                    // Rust streak plate right under gutter downspouts at bay corners
                    if (p == 0 || p == sawBays)
                    {
                        SetSurf(b, RealLook.RustMetal, 0.70f, false, 0.22f);
                        AddSmoothWrappedCylinder(b, new Vector3(px + (p == 0 ? -0.34f : 0.34f), 0.10f, hd + 0.20f),
                            new Vector3(px + (p == 0 ? -0.34f : 0.34f), wallH - 0.10f, hd + 0.20f),
                            0.10f, 0.10f, 5, PlantRustDark, PlantRustMid, false, false);
                    }
                    else if (!blocksDoor)
                    {
                        // Subtle rust run dripping beneath roof valley on corrugated siding
                        SetSurf(b, RealLook.RustMetal, 0.70f, turn: true, shade: 0.18f);
                        AddOutwardQuad(b,
                            new Vector3(px - 0.48f, lowerTop + 0.35f, hd + 0.020f),
                            new Vector3(px - 0.48f, wallH - 0.72f, hd + 0.020f),
                            new Vector3(px + 0.48f, wallH - 0.72f, hd + 0.020f),
                            new Vector3(px + 0.48f, lowerTop + 0.35f, hd + 0.020f),
                            PlantRustDark, PlantRustMid, PlantRustMid, PlantRustDark, Vector3.forward);
                    }
                }

                // 6. Dirty industrial window bands with steel frames & mullions (front flanks + sides + back)
                float winY0 = lowerTop + 0.32f;
                float winY1 = wallH - 0.96f;
                if (winY1 - winY0 > 1.1f)
                {
                    if (hw > 5.4f)
                    {
                        AddRealWindowBandZ(b, -hw + 0.65f, -3.95f, winY0, winY1, hd, 1f, 3);
                        AddRealWindowBandZ(b,  3.95f,  hw - 0.65f, winY0, winY1, hd, 1f, 3);
                    }
                    AddRealWindowBandZ(b, -hw + 1.0f, hw - 1.0f, winY0, winY1, -hd, -1f, 6);
                    AddRealWindowBandX(b, -hd + 1.1f, hd - 1.1f, winY0, winY1,  hw,  1f, 5);
                    AddRealWindowBandX(b, -hd + 1.1f, hd - 1.1f, winY0, winY1, -hw, -1f, 5);
                }

                // 7. Recessed Roller-Shutter Loading Bay + Steel Jambs + Overhanging Canopy + Sodium Lamp Hood!
                // Heavy steel safety portal frame (bold weathered orange or safety yellow!)
                Color doorFrameMain = variant == 2 ? PlantYellow : PlantOrange;
                Color doorFrameDk   = variant == 2 ? PlantYellowDk : PlantOrangeDk;
                SetSurf(b, RealLook.PaintedSteel, 0.20f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -3.22f, -2.72f, 0.0f, 4.72f, hd - 0.05f, hd + 0.36f, doorFrameDk, doorFrameMain, doorFrameMain);
                GreenWorldMeshes.AddAxisBox(b,  2.72f,  3.22f, 0.0f, 4.72f, hd - 0.05f, hd + 0.36f, doorFrameDk, doorFrameMain, doorFrameMain);
                GreenWorldMeshes.AddAxisBox(b, -3.26f,  3.26f, 4.32f, 4.80f, hd - 0.05f, hd + 0.40f, doorFrameDk, doorFrameMain, PlantRustMid, includeBottom: true);

                // Recessed corrugated Shutter door (oil-grimed lower edge!)
                SetSurf(b, RealLook.Shutter, 0.56f, false, 0.34f);
                GreenWorldMeshes.AddAxisBox(b, -2.72f, 2.72f, 0.0f, 4.34f, hd - 0.02f, hd + 0.14f,
                    new Color(0.24f, 0.25f, 0.27f), new Color(0.46f, 0.49f, 0.52f), PlantSteelMid);

                // Sloped overhanging corrugated loading canopy + tie rods + sodium lamp reflector hood
                SetSurf(b, RealLook.Corrugated, 0.60f, false, 0.38f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 5.22f, hd + 0.05f), new Vector3(0f, 4.88f, hd + 1.75f),
                    3.55f, 0.10f, PlantRustDark, PlantSteelMid, Vector3.up);
                SetSurf(b, RealLook.RustMetal, 0.60f, false, 0.20f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-3.1f, 6.25f, hd + 0.06f), new Vector3(-3.1f, 4.95f, hd + 1.55f), 0.05f, 0.05f, PlantSteelDark, PlantRustMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 3.1f, 6.25f, hd + 0.06f), new Vector3( 3.1f, 4.95f, hd + 1.55f), 0.05f, 0.05f, PlantSteelDark, PlantRustMid, Vector3.right);
                // Metal hood over loading-bay sodium lamp
                GreenWorldMeshes.AddAxisBox(b, -1.65f, 1.65f, 4.84f, 5.06f, hd + 0.18f, hd + 0.62f, PlantSteelDark, PlantRustMid, PlantSteelMid, includeBottom: true);
                // Wheel-guard steel bumper bollards flanking the bay
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    SetSurf(b, RealLook.PaintedSteel, 0.30f, false, 0.20f);
                    AddSmoothWrappedCylinder(b, new Vector3(sx * 3.48f, -0.10f, hd + 0.52f), new Vector3(sx * 3.48f, 1.02f, hd + 0.52f),
                        0.15f, 0.14f, 6, PlantYellowDk, PlantYellow, true, false);
                }

                // 8. Exterior lagged steam pipe with flanges + side cable tray along +X wall!
                AddFlangedPipe(b, new Vector3(hw + 0.48f, 0.20f, -hd * 0.42f), new Vector3(hw + 0.48f, wallH + 1.85f, -hd * 0.42f),
                    0.32f, 6, RealLook.RustMetal, 0.64f, PlantRustDark, PlantRustMid, flangeCount: 3, lagged: true, lagCol: new Color(0.68f, 0.66f, 0.61f));
                AddRealCableTray(b, new Vector3(hw + 0.28f, lowerTop + 0.10f, -hd + 0.6f), new Vector3(hw + 0.28f, lowerTop + 0.10f, hd - 0.6f), 0.22f);
            }

            return b.ToMesh((far ? "FactoryHallFar_" : "FactoryHall_") + variant);
        }

        static Mesh BuildRealFactoryHallLights(int variant)
        {
            // Bright sodium lamp emitters ONLY (loading-bay floodlamp + rooftop beacons).
            // Window panes use dedicated dim & medium-warm RealLook.Glow tiers (FactoryHallLightsDim / Mid)
            // recessed behind the 3D steel-sash frames, cross-bars and soot grime borders so Neon Moto GP
            // night windows show real pane-to-pane brightness variation instead of flat yellow rectangles!
            var b = new SceneryMeshBuilder();
            float w = variant == 0 ? 18.0f : (variant == 1 ? 15.0f : 21.0f);
            float d = variant == 0 ? 14.0f : (variant == 1 ? 12.0f : 15.0f);
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = variant == 1 ? 6.6f : 7.8f;

            // Loading-bay sodium floodlamp emitter tucked cleanly inside the metal lamp hood
            GreenWorldMeshes.AddAxisBox(b, -1.42f, 1.42f, 4.74f, 4.86f, hd + 0.24f, hd + 0.54f,
                Color.white, Color.white, Color.white, includeBottom: true);

            // Compact rooftop corner warning beacons
            for (int sx = -1; sx <= 1; sx += 2)
                AddSmoothWrappedCylinder(b, new Vector3(sx * (hw - 0.45f), wallH + 0.15f, hd - 0.30f),
                    new Vector3(sx * (hw - 0.45f), wallH + 0.52f, hd - 0.30f), 0.14f, 0.12f, 6, Color.white, Color.white, true, false);

            return b.ToMesh("FactoryHallLights_" + variant);
        }

        static Mesh BuildRealFactoryHallWindowTier(int variant, bool brightTier)
        {
            var b = new SceneryMeshBuilder();
            float w = variant == 0 ? 18.0f : (variant == 1 ? 15.0f : 21.0f);
            float d = variant == 0 ? 14.0f : (variant == 1 ? 12.0f : 15.0f);
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = variant == 1 ? 6.6f : 7.8f;
            float lowerTop = variant == 1 ? 3.25f : 3.55f;
            float winY0 = lowerTop + 0.34f;
            float winY1 = wallH - 0.98f;
            int sawBays = variant == 2 ? 4 : 3;
            float bayW = w / sawBays;

            Color paneCol = brightTier ? new Color(1.00f, 0.80f, 0.46f) : new Color(0.84f, 0.56f, 0.26f);

            // Recessed at zWall +/- 0.036 m (behind the 0.056 m grime strips and 0.18 m steel-sash bars!)
            if (winY1 - winY0 > 1.0f)
            {
                if (hw > 5.4f)
                {
                    AddLitWindowPanesZ(b, -hw + 0.65f, -3.95f, winY0, winY1, hd + 0.036f, 1f, 3, variant * 17 + 1, brightTier, paneCol);
                    AddLitWindowPanesZ(b,  3.95f,  hw - 0.65f, winY0, winY1, hd + 0.036f, 1f, 3, variant * 17 + 5, brightTier, paneCol);
                }
                AddLitWindowPanesZ(b, -hw + 1.0f, hw - 1.0f, winY0, winY1, -hd - 0.036f, -1f, 6, variant * 19 + 9, brightTier, paneCol);
                AddLitWindowPanesX(b, -hd + 1.1f, hd - 1.1f, winY0, winY1,  hw + 0.036f,  1f, 5, variant * 23 + 3, brightTier, paneCol);
                AddLitWindowPanesX(b, -hd + 1.1f, hd - 1.1f, winY0, winY1, -hw - 0.036f, -1f, 5, variant * 29 + 7, brightTier, paneCol);
            }

            // Saw-tooth skylight bays: one dimmer bay + one brighter bay (inset behind skylight steel mullions!)
            int litBay = (variant + (brightTier ? 0 : 2)) % sawBays;
            float bx0 = -hw + litBay * bayW;
            float bxPeak = bx0 + bayW * 0.22f;
            float xStart = litBay == 0 ? (bx0 - 0.32f) : bx0;
            Vector3 slopeA = new Vector3(xStart, wallH - 0.06f, 0f);
            Vector3 slopeB = new Vector3(bxPeak, wallH + 2.85f, 0f);
            Vector3 slopeDir = (slopeB - slopeA).normalized;
            Vector3 slopeOut = new Vector3(-slopeDir.y, slopeDir.x, 0f).normalized;
            Vector3 lo = Vector3.Lerp(slopeA, slopeB, 0.16f) + slopeOut * 0.032f;
            Vector3 hi = Vector3.Lerp(slopeA, slopeB, 0.84f) + slopeOut * 0.032f;
            float zA = brightTier ? (-hd * 0.44f) : (-hd * 0.16f);
            float zB = brightTier ? ( hd * 0.28f) : ( hd * 0.48f);
            AddOutwardQuad(b,
                new Vector3(lo.x, lo.y, zA), new Vector3(lo.x, lo.y, zB),
                new Vector3(hi.x, hi.y, zB), new Vector3(hi.x, hi.y, zA),
                paneCol, paneCol, paneCol, paneCol, slopeOut);

            return b.ToMesh((brightTier ? "FactoryHallWinMid_" : "FactoryHallWinDim_") + variant);
        }

        static void AddLitWindowPanesZ(SceneryMeshBuilder b, float x0, float x1, float y0, float y1,
                                       float z, float outSign, int panes, int seed, bool brightTier, Color col)
        {
            // Divide each window band into 3 rows x (panes * 2) individual steel-sash sub-panes:
            // ~40% dark, ~32% dim amber workshop light, ~28% brighter warm interior light!
            float[] rowY = { y0 + 0.04f, Mathf.Lerp(y0, y1, 0.34f), Mathf.Lerp(y0, y1, 0.68f), y1 - 0.04f };
            int cols = Mathf.Max(1, panes) * 2;
            Vector3 outN = new Vector3(0f, 0f, outSign);

            for (int c = 0; c < cols; c++)
            {
                // Room-level correlation plus per-pane variation so adjacent panes feel like real factory rooms.
                float roomH = SceneryNoise.Hash(c / 2, seed, 7);
                float px0 = Mathf.Lerp(x0, x1, c / (float)cols) + 0.035f;
                float px1 = Mathf.Lerp(x0, x1, (c + 1) / (float)cols) - 0.035f;
                if (px1 <= px0) continue;

                for (int r = 0; r < 3; r++)
                {
                    float paneH = SceneryNoise.Hash(c * 7 + r, seed, 19);
                    float level = roomH * 0.62f + paneH * 0.38f;
                    if (level < 0.40f) continue; // dark unlit dirty pane
                    bool isBright = level >= 0.72f;
                    if (isBright != brightTier) continue;

                    float py0 = rowY[r] + 0.035f;
                    float py1 = rowY[r + 1] - 0.035f;
                    if (py1 <= py0) continue;
                    AddOutwardQuad(b, new Vector3(px0, py0, z), new Vector3(px0, py1, z),
                        new Vector3(px1, py1, z), new Vector3(px1, py0, z), col, col, col, col, outN);
                }
            }
        }

        static void AddLitWindowPanesX(SceneryMeshBuilder b, float z0, float z1, float y0, float y1,
                                       float x, float outSign, int panes, int seed, bool brightTier, Color col)
        {
            float[] rowY = { y0 + 0.04f, Mathf.Lerp(y0, y1, 0.34f), Mathf.Lerp(y0, y1, 0.68f), y1 - 0.04f };
            int cols = Mathf.Max(1, panes) * 2;
            Vector3 outN = new Vector3(outSign, 0f, 0f);

            for (int c = 0; c < cols; c++)
            {
                float roomH = SceneryNoise.Hash(c / 2, seed, 11);
                float pz0 = Mathf.Lerp(z0, z1, c / (float)cols) + 0.035f;
                float pz1 = Mathf.Lerp(z0, z1, (c + 1) / (float)cols) - 0.035f;
                if (pz1 <= pz0) continue;

                for (int r = 0; r < 3; r++)
                {
                    float paneH = SceneryNoise.Hash(c * 7 + r, seed, 23);
                    float level = roomH * 0.62f + paneH * 0.38f;
                    if (level < 0.42f) continue; // dark unlit dirty pane
                    bool isBright = level >= 0.73f;
                    if (isBright != brightTier) continue;

                    float py0 = rowY[r] + 0.035f;
                    float py1 = rowY[r + 1] - 0.035f;
                    if (py1 <= py0) continue;
                    AddOutwardQuad(b, new Vector3(x, py0, pz0), new Vector3(x, py1, pz0),
                        new Vector3(x, py1, pz1), new Vector3(x, py0, pz1), col, col, col, col, outN);
                }
            }
        }

        static Mesh BuildRealFactoryChimney(int variant, bool includeSteam)
        {
            var b = new SceneryMeshBuilder();
            float totalH = variant == 0 ? 18.5f : 15.0f;
            float rBot = variant == 0 ? 1.85f : 1.55f;
            float rTop = variant == 0 ? 1.05f : 0.92f;

            // 1. Concrete footing + aged warm RedBrick boiler base + iron inspection door + flue duct!
            SetSurf(b, RealLook.ConcreteFloor, 0.62f, false, 0.32f);
            GreenWorldMeshes.AddAxisBox(b, -rBot * 1.32f, rBot * 1.32f, -0.60f, 0.55f, -rBot * 1.32f, rBot * 1.32f,
                PlantConcreteDk, PlantConcrete, PlantConcrete);

            bool brickStack = variant == 0;
            SetSurf(b, RealLook.RedBrick, 0.38f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(b, -rBot * 1.18f, rBot * 1.18f, 0.50f, 2.45f, -rBot * 1.18f, rBot * 1.18f,
                PlantBrickDk, PlantBrickLit, PlantBrickLit);

            // Stone cap ledge + rusty iron soot-cleanout door + horizontal flue duct entering rear
            SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.12f);
            GreenWorldMeshes.AddAxisBox(b, -rBot * 1.24f, rBot * 1.24f, 2.40f, 2.62f, -rBot * 1.24f, rBot * 1.24f,
                PlantConcreteDk, PlantConcrete, PlantConcrete, includeBottom: true);
            SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.24f);
            GreenWorldMeshes.AddAxisBox(b, -0.48f, 0.48f, 0.65f, 1.85f, rBot * 1.14f, rBot * 1.28f, PlantRustDark, PlantRustMid, PlantRustLight);
            AddFlangedPipe(b, new Vector3(0f, 1.75f, -rBot * 1.10f), new Vector3(0f, 1.75f, -rBot * 2.10f),
                0.56f, 6, RealLook.RustMetal, 0.58f, PlantRustDark, PlantRustMid, flangeCount: 2, lagged: false, lagCol: PlantConcrete);

            // 2. Tapered industrial stack (warm aged RedBrick or rich oxide-rusted steel) with bolted tension hoops!
            int stackSurf = brickStack ? RealLook.RedBrick : RealLook.RustMetal;
            Color stBot = brickStack ? PlantBrickDk : PlantRustDark;
            Color stMid = brickStack ? PlantBrickLit : PlantRustMid;

            float ySplit = totalH * 0.68f;
            float rSplit = Mathf.Lerp(rBot, rTop, 0.68f);
            SetSurf(b, stackSurf, brickStack ? 0.38f : 0.48f, false, 0.14f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 2.45f, 0f), new Vector3(0f, ySplit, 0f), rBot, rSplit, 10, stBot, stMid, false, false);

            // Weathered aviation warning bands near top (orange / safety yellow + pale plaster)
            float yB1 = totalH * 0.79f;
            float yB2 = totalH * 0.89f;
            float rB1 = Mathf.Lerp(rBot, rTop, 0.79f);
            float rB2 = Mathf.Lerp(rBot, rTop, 0.89f);
            SetSurf(b, RealLook.PaintedSteel, 0.20f, false, 0.10f);
            Color bandDk = brickStack ? PlantOrangeDk : PlantYellowDk;
            Color bandLt = brickStack ? PlantOrange : PlantYellow;
            AddSmoothWrappedCylinder(b, new Vector3(0f, ySplit, 0f), new Vector3(0f, yB1, 0f), rSplit + 0.02f, rB1 + 0.02f, 10, bandDk, bandLt, false, false);
            SetSurf(b, RealLook.WornPlaster, 0.50f, false, 0.08f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, yB1, 0f), new Vector3(0f, yB2, 0f), rB1 + 0.02f, rB2 + 0.02f, 10, new Color(0.64f, 0.62f, 0.58f), new Color(0.80f, 0.78f, 0.72f), false, false);
            // Soot-darkened flared cast-iron crown rim
            SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.36f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, yB2, 0f), new Vector3(0f, totalH, 0f), rB2 + 0.03f, rTop + 0.18f, 10, PlantRustDark, new Color(0.18f, 0.15f, 0.14f), true, false);

            // Protruding bolted steel tension rings around the stack
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.20f);
            for (int ring = 1; ring <= 4; ring++)
            {
                float frac = ring * 0.16f;
                float ry = Mathf.Lerp(2.45f, totalH, frac);
                float rr = Mathf.Lerp(rBot, rTop, frac) + 0.08f;
                AddSmoothWrappedCylinder(b, new Vector3(0f, ry - 0.08f, 0f), new Vector3(0f, ry + 0.08f, 0f),
                    rr, rr, 10, PlantRustDark, PlantRustMid, true, true);
            }

            // Side vertical steel access ladder climbing +X flank
            Vector3 lBotA = new Vector3(rBot + 0.16f, 2.55f, -0.22f);
            Vector3 lTopA = new Vector3(rTop + 0.18f, totalH - 0.4f, -0.22f);
            Vector3 lBotB = new Vector3(rBot + 0.16f, 2.55f,  0.22f);
            Vector3 lTopB = new Vector3(rTop + 0.18f, totalH - 0.4f,  0.22f);
            GreenWorldMeshes.AddOrientedBeam(b, lBotA, lTopA, 0.04f, 0.04f, PlantSteelDark, PlantRustMid, Vector3.right);
            GreenWorldMeshes.AddOrientedBeam(b, lBotB, lTopB, 0.04f, 0.04f, PlantSteelDark, PlantRustMid, Vector3.right);
            for (int sr = 0; sr < 7; sr++)
            {
                float su = (sr + 0.5f) / 7f;
                GreenWorldMeshes.AddOrientedBeam(b, Vector3.Lerp(lBotA, lTopA, su), Vector3.Lerp(lBotB, lTopB, su),
                    0.03f, 0.03f, PlantSteelDark, PlantSteelMid, Vector3.up);
            }

            // Real look deliberately omits any solid steam mesh (replaced by RealSmoke.Plume particles!).
            return b.ToMesh("FactoryChimney_" + variant);
        }

        static Mesh BuildRealGantryCraneMesh(float halfWidth, int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            float legX = halfWidth + 4.45f;
            float bridgeY = 10.8f;
            float topY = 12.6f;
            float tX = (variant & 1) == 0 ? (halfWidth * 0.34f) : (-halfWidth * 0.34f);

            if (glowPass)
            {
                // Under-bridge sodium work floodlights tucked cleanly inside metal lamp hoods + compact rooftop beacons!
                for (int side = -1; side <= 1; side += 2)
                {
                    AddSmoothWrappedCylinder(b, new Vector3(side * legX, topY + 0.18f, 0f),
                        new Vector3(side * legX, topY + 0.56f, 0f), 0.18f, 0.15f, 6, Color.white, Color.white, true, false);
                    GreenWorldMeshes.AddAxisBox(b, side * (legX - 2.4f) - 0.65f, side * (legX - 2.4f) + 0.65f,
                        bridgeY - 0.34f, bridgeY - 0.22f, -0.26f, 0.26f, Color.white, Color.white, Color.white, includeBottom: true);
                }
                GreenWorldMeshes.AddAxisBox(b, tX - 0.75f, tX + 0.75f, bridgeY - 0.54f, bridgeY - 0.42f,
                    -0.32f, 0.32f, Color.white, Color.white, Color.white, includeBottom: true);
                return b.ToMesh("GantryGlow_" + variant);
            }

            Color beamMain = (variant & 1) == 0 ? PlantOrange : PlantGreen;
            Color beamDark = (variant & 1) == 0 ? PlantOrangeDk : PlantGreenDk;

            // 1. Bolted concrete footings + steel A-frame gantry legs + cross bracing + access ladder
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * legX;
                SetSurf(b, RealLook.ConcreteFloor, 0.64f, false, 0.38f);
                GreenWorldMeshes.AddAxisBox(b, x - 1.22f, x + 1.22f, -0.60f, 1.20f, -2.40f, 2.40f,
                    PlantConcreteDk, PlantConcrete, PlantConcrete);
                // Bolted rusted steel base gusset plates
                SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, x - 0.95f, x + 0.95f, 1.18f, 1.38f, -2.20f, -1.45f, PlantRustDark, PlantRustMid, PlantRustMid);
                GreenWorldMeshes.AddAxisBox(b, x - 0.95f, x + 0.95f, 1.18f, 1.38f,  1.45f,  2.20f, PlantRustDark, PlantRustMid, PlantRustMid);

                // Heavy splayed steel A-frame legs
                SetSurf(b, RealLook.PaintedSteel, 0.44f, false, 0.16f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 1.25f, -1.85f), new Vector3(x, topY, -0.68f), 0.30f, 0.32f, PlantSteelDark, PlantSteelMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 1.25f,  1.85f), new Vector3(x, topY,  0.68f), 0.30f, 0.32f, PlantSteelDark, PlantSteelMid, Vector3.right);
                // Horizontal cross-ties & X-brace struts
                SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.18f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 4.8f, -1.42f), new Vector3(x, 4.8f, 1.42f), 0.16f, 0.20f, beamDark, beamMain, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 8.6f, -1.02f), new Vector3(x, 8.6f, 1.02f), 0.16f, 0.20f, beamDark, beamMain, Vector3.up);
                SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.22f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 1.4f, -1.78f), new Vector3(x, 4.8f, 1.38f), 0.08f, 0.08f, PlantSteelDark, PlantRustMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 4.8f, -1.38f), new Vector3(x, 8.6f, 0.98f), 0.08f, 0.08f, PlantSteelDark, PlantRustMid, Vector3.right);

                // Under-bridge metal sodium lamp reflector hood
                GreenWorldMeshes.AddAxisBox(b, side * (legX - 2.4f) - 0.78f, side * (legX - 2.4f) + 0.78f,
                    bridgeY - 0.24f, bridgeY + 0.02f, -0.36f, 0.36f, PlantSteelDark, PlantRustMid, PlantSteelMid, includeBottom: true);
            }

            // 2. Twin flanged box-girders + diagonal lattice truss + TreadPlate service catwalk with handrails!
            SetSurf(b, RealLook.PaintedSteel, 0.20f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.45f, legX + 1.45f, bridgeY, bridgeY + 0.54f, -1.16f, 1.16f,
                beamDark, beamMain, PlantRustMid, includeBottom: true);
            SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.12f);
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.45f, legX + 1.45f, topY - 0.44f, topY + 0.10f, -0.96f, 0.96f,
                PlantRustDark, PlantRustMid, PlantRustLight, includeBottom: true);

            // Narrow TreadPlate service walkway & yellow safety handrail along +Z face of overhead bridge
            SetSurf(b, RealLook.TreadPlate, 0.58f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(b, -legX + 0.4f, legX - 0.4f, bridgeY + 0.46f, bridgeY + 0.60f, 1.14f, 1.92f,
                PlantSteelDark, PlantSteelMid, PlantSteelLight, includeBottom: true);
            SetSurf(b, RealLook.PaintedSteel, 0.18f, false, 0.10f);
            GreenWorldMeshes.AddAxisBox(b, -legX + 0.4f, legX - 0.4f, bridgeY + 1.48f, bridgeY + 1.56f, 1.84f, 1.92f, PlantYellowDk, PlantYellow, PlantYellow);
            GreenWorldMeshes.AddAxisBox(b, -legX + 0.4f, legX - 0.4f, bridgeY + 1.02f, bridgeY + 1.08f, 1.84f, 1.92f, PlantYellowDk, PlantYellow, PlantYellow);

            int trussSteps = Mathf.Max(6, Mathf.RoundToInt((legX * 2f) / 3.4f));
            SetSurf(b, RealLook.PaintedSteel, 0.20f, false, 0.14f);
            for (int t = 0; t < trussSteps; t++)
            {
                float x0 = Mathf.Lerp(-legX, legX, t / (float)trussSteps);
                float x1 = Mathf.Lerp(-legX, legX, (t + 1) / (float)trussSteps);
                float yA = (t & 1) == 0 ? bridgeY + 0.42f : topY - 0.34f;
                float yB = (t & 1) == 0 ? topY - 0.34f : bridgeY + 0.42f;
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA,  0.86f), new Vector3(x1, yB,  0.86f), 0.10f, 0.10f, beamDark, beamMain, Vector3.forward);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA, -0.86f), new Vector3(x1, yB, -0.86f), 0.10f, 0.10f, beamDark, beamMain, Vector3.forward);
                if ((t & 1) == 0)
                    GreenWorldMeshes.AddAxisBox(b, x0 - 0.04f, x0 + 0.04f, bridgeY + 0.56f, bridgeY + 1.56f, 1.84f, 1.92f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
            }

            // Sagging black rubber festoon power cable looping from tower across girder to hoist trolley!
            float festStart = tX >= 0f ? -legX + 0.6f : legX - 0.6f;
            const int loops = 3;
            for (int l = 0; l < loops; l++)
            {
                float lx0 = Mathf.Lerp(festStart, tX, l / (float)loops);
                float lx1 = Mathf.Lerp(festStart, tX, (l + 1) / (float)loops);
                AddSaggingCable(b, new Vector3(lx0, bridgeY + 0.12f, -1.24f), new Vector3(lx1, bridgeY + 0.12f, -1.24f),
                    sag: 0.72f, radius: 0.055f, segs: 4, col: new Color(0.14f, 0.15f, 0.17f));
            }

            // 3. Weathered hoist winch trolley + 4 taut wire ropes + REAL FORGED CRANE HOOK (clearance >= 8.35 m)!
            SetSurf(b, RealLook.PaintedSteel, 0.18f, false, 0.14f);
            GreenWorldMeshes.AddAxisBox(b, tX - 1.50f, tX + 1.50f, bridgeY - 0.42f, bridgeY + 0.92f, -1.26f, 1.26f,
                PlantYellowDk, PlantYellow, PlantRustMid, includeBottom: true);
            // Winch drum & drive motor atop trolley
            SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.16f);
            AddSmoothWrappedCylinder(b, new Vector3(tX - 0.72f, bridgeY + 1.18f, 0f), new Vector3(tX + 0.72f, bridgeY + 1.18f, 0f),
                0.42f, 0.42f, 7, PlantSteelDark, PlantRustMid, true, true);
            // 4 taut steel hoist wire ropes
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    AddSmoothWrappedCylinder(b, new Vector3(tX + sx * 0.36f, bridgeY - 1.38f, sz * 0.14f),
                        new Vector3(tX + sx * 0.42f, bridgeY - 0.38f, sz * 0.18f), 0.045f, 0.045f, 4, PlantSteelDark, PlantSteelLight, false, false);
                }
            }
            // Genuine sculpted pulley sheave block + forged C-hook + safety latch (lowest point ~8.5 m!)
            AddRealCraneHook(b, new Vector3(tX, bridgeY - 1.52f, 0f), sc: 0.86f);

            return b.ToMesh("GantryBody_" + variant);
        }

        static Mesh BuildRealCatwalkPipeBay(int variant)
        {
            var b = new SceneryMeshBuilder();
            float len = CatwalkBayLength;
            float deckY = variant == 0 ? 3.85f : 4.55f;

            // 1. Concrete footings + steel H-columns + diagonal knee braces
            for (int end = 0; end < 2; end++)
            {
                float z = end == 0 ? 0.35f : len - 0.35f;
                SetSurf(b, RealLook.ConcreteFloor, 0.65f, false, 0.36f);
                GreenWorldMeshes.AddAxisBox(b, -1.02f, -0.42f, -0.50f, 0.35f, z - 0.32f, z + 0.32f, PlantConcreteDk, PlantConcrete, PlantConcrete);
                GreenWorldMeshes.AddAxisBox(b,  0.42f,  1.02f, -0.50f, 0.35f, z - 0.32f, z + 0.32f, PlantConcreteDk, PlantConcrete, PlantConcrete);

                SetSurf(b, RealLook.PaintedSteel, 0.48f, false, 0.22f);
                GreenWorldMeshes.AddAxisBox(b, -0.82f, -0.58f, 0.30f, deckY + 0.08f, z - 0.14f, z + 0.14f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
                GreenWorldMeshes.AddAxisBox(b,  0.58f,  0.82f, 0.30f, deckY + 0.08f, z - 0.14f, z + 0.14f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
                GreenWorldMeshes.AddAxisBox(b, -0.96f,  0.96f, deckY - 0.36f, deckY - 0.08f, z - 0.16f, z + 0.16f, PlantSteelDark, PlantSteelMid, PlantSteelLight, includeBottom: true);
                // Diagonal knee braces stiffening the pipe rack
                SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.24f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.68f, deckY - 1.35f, z), new Vector3(-0.18f, deckY - 0.32f, z), 0.06f, 0.06f, PlantSteelDark, PlantRustMid, Vector3.forward);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3( 0.68f, deckY - 1.35f, z), new Vector3( 0.18f, deckY - 0.32f, z), 0.06f, 0.06f, PlantSteelDark, PlantRustMid, Vector3.forward);
            }

            // 2. Real TreadPlate steel walkway deck + yellow toe kickboards + tubular safety railings!
            SetSurf(b, RealLook.TreadPlate, 0.62f, false, 0.16f);
            GreenWorldMeshes.AddAxisBox(b, -0.94f, 0.94f, deckY - 0.08f, deckY + 0.12f, 0f, len,
                PlantSteelDark, PlantSteelMid, PlantSteelLight, includeBottom: true);
            for (int side = -1; side <= 1; side += 2)
            {
                float rx = side * 0.88f;
                // Toe-board kickplate + mid-rail + top-rail in bold industrial safety yellow
                SetSurf(b, RealLook.PaintedSteel, 0.18f, false, 0.12f);
                GreenWorldMeshes.AddAxisBox(b, rx - 0.03f, rx + 0.03f, deckY + 0.12f, deckY + 0.26f, 0f, len, PlantYellowDk, PlantYellow, PlantYellow);
                GreenWorldMeshes.AddAxisBox(b, rx - 0.035f, rx + 0.035f, deckY + 0.56f, deckY + 0.63f, 0f, len, PlantYellowDk, PlantYellow, PlantYellow);
                GreenWorldMeshes.AddAxisBox(b, rx - 0.045f, rx + 0.045f, deckY + 1.04f, deckY + 1.13f, 0f, len, PlantYellowDk, PlantYellow, PlantYellow);
                SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.16f);
                for (int st = 0; st <= 3; st++)
                {
                    float sz = (st / 3f) * len;
                    GreenWorldMeshes.AddAxisBox(b, rx - 0.045f, rx + 0.045f, deckY + 0.10f, deckY + 1.14f, sz - 0.045f, sz + 0.045f, PlantRustDark, PlantRustMid, PlantRustLight);
                }
            }

            // 3. Heavy industrial pipes with REAL FLANGES & INSULATION LAGGING + side CABLE TRAY!
            AddFlangedPipe(b, new Vector3(0.00f, deckY - 1.24f, 0f), new Vector3(0.00f, deckY - 1.24f, len),
                0.31f, 7, RealLook.RustMetal, 0.54f, PlantRustDark, PlantRustMid, flangeCount: 3, lagged: true, lagCol: new Color(0.74f, 0.70f, 0.63f));
            AddFlangedPipe(b, new Vector3(-0.46f, deckY - 0.68f, 0f), new Vector3(-0.46f, deckY - 0.68f, len),
                0.22f, 6, RealLook.PaintedSteel, 0.20f, PlantGreenDk, PlantGreen, flangeCount: 2, lagged: false, lagCol: PlantConcrete);
            AddFlangedPipe(b, new Vector3( 0.46f, deckY - 0.68f, 0f), new Vector3( 0.46f, deckY - 0.68f, len),
                0.20f, 6, RealLook.PaintedSteel, 0.20f, PlantOrangeDk, PlantOrange, flangeCount: 2, lagged: false, lagCol: PlantConcrete);

            // Side-mounted perforated steel cable tray with heavy power cables
            AddRealCableTray(b, new Vector3(0.96f, deckY - 0.42f, 0f), new Vector3(0.96f, deckY - 0.42f, len), 0.22f);

            return b.ToMesh("CatwalkPipe_" + variant);
        }

        static Mesh BuildRealConveyorWithCrates(int variant)
        {
            var b = new SceneryMeshBuilder();
            float len = variant == 0 ? 11.5f : 9.0f;
            float hl = len * 0.5f;
            float beltY = 1.65f;
            float beltHW = 1.15f;

            // 1. Cross-braced weathered steel frame legs + bolted foot pads
            int supports = variant == 0 ? 3 : 2;
            for (int s = 0; s < supports; s++)
            {
                float sz = Mathf.Lerp(-hl + 1.1f, hl - 1.1f, supports == 1 ? 0.5f : s / (float)(supports - 1));
                SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.32f);
                GreenWorldMeshes.AddAxisBox(b, -beltHW - 0.26f, -beltHW + 0.24f, -0.45f, 0.14f, sz - 0.28f, sz + 0.28f, PlantRustDark, PlantRustMid, PlantRustMid);
                GreenWorldMeshes.AddAxisBox(b,  beltHW - 0.24f,  beltHW + 0.26f, -0.45f, 0.14f, sz - 0.28f, sz + 0.28f, PlantRustDark, PlantRustMid, PlantRustMid);
                SetSurf(b, RealLook.PaintedSteel, 0.46f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -beltHW - 0.12f, -beltHW + 0.12f, 0.10f, beltY, sz - 0.14f, sz + 0.14f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
                GreenWorldMeshes.AddAxisBox(b,  beltHW - 0.12f,  beltHW + 0.12f, 0.10f, beltY, sz - 0.14f, sz + 0.14f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
                GreenWorldMeshes.AddAxisBox(b, -beltHW, beltHW, 0.58f, 0.80f, sz - 0.10f, sz + 0.10f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
            }

            // 2. Weathered steel trough side channels + RubberTile ribbed belt + drive drums + side electric motor!
            SetSurf(b, RealLook.PaintedSteel, 0.38f, false, 0.16f);
            GreenWorldMeshes.AddAxisBox(b, -beltHW - 0.22f, -beltHW + 0.04f, beltY - 0.28f, beltY + 0.24f, -hl, hl, PlantTealDk, PlantTeal, PlantSteelLight, includeBottom: true);
            GreenWorldMeshes.AddAxisBox(b,  beltHW - 0.04f,  beltHW + 0.22f, beltY - 0.28f, beltY + 0.24f, -hl, hl, PlantTealDk, PlantTeal, PlantSteelLight, includeBottom: true);

            SetSurf(b, RealLook.RubberTile, 0.56f, false, 0.18f);
            Color beltCol = new Color(0.15f, 0.16f, 0.18f);
            GreenWorldMeshes.AddAxisBox(b, -beltHW, beltHW, beltY - 0.18f, beltY + 0.08f, -hl, hl, new Color(0.09f, 0.10f, 0.11f), beltCol, new Color(0.20f, 0.21f, 0.24f), includeBottom: true);

            // Steel end drive drums & underside return rollers
            SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.18f);
            AddSmoothWrappedCylinder(b, new Vector3(-beltHW, beltY - 0.06f, -hl), new Vector3(beltHW, beltY - 0.06f, -hl), 0.24f, 0.24f, 7, PlantRustDark, PlantRustMid, true, true);
            AddSmoothWrappedCylinder(b, new Vector3(-beltHW, beltY - 0.06f,  hl), new Vector3(beltHW, beltY - 0.06f,  hl), 0.24f, 0.24f, 7, PlantRustDark, PlantRustMid, true, true);
            // Electric drive motor & gearbox bolted on side of front roller
            SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.14f);
            AddSmoothWrappedCylinder(b, new Vector3(beltHW + 0.22f, beltY - 0.08f, hl - 0.75f), new Vector3(beltHW + 0.88f, beltY - 0.08f, hl - 0.75f),
                0.32f, 0.30f, 7, PlantOrangeDk, PlantOrange, true, true);

            // 3. Real slatted wooden crates & rusted 55-gallon steel drums riding along the belt!
            int cargoCount = variant == 0 ? 4 : 3;
            for (int c = 0; c < cargoCount; c++)
            {
                float cz = Mathf.Lerp(-hl + 1.55f, hl - 1.55f, c / (float)Mathf.Max(1, cargoCount - 1));
                if ((c & 1) == 0)
                {
                    float cw = (c == 0) ? 1.55f : 1.32f;
                    float ch = (c == 0) ? 1.32f : 1.08f;
                    AddRealSlattedCrate(b, new Vector3(0f, beltY + 0.08f, cz), cw, ch, cw * 0.94f);
                }
                else
                {
                    Color drumPaint = (c == 1) ? PlantOrange : PlantTeal;
                    AddRealRustedDrum(b, new Vector3(-0.34f, beltY + 0.08f, cz - 0.18f), Quaternion.identity, 0.38f, 1.12f, drumPaint, 7);
                    AddRealRustedDrum(b, new Vector3( 0.42f, beltY + 0.08f, cz + 0.22f), Quaternion.Euler(0f, 20f, 0f), 0.36f, 1.08f, PlantRustMid, 7);
                }
            }

            return b.ToMesh("Conveyor_" + variant);
        }

        static Mesh BuildRealStackedContainers(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color[] cols =
            {
                new Color(0.20f, 0.48f, 0.28f), // industrial enamel green
                new Color(0.76f, 0.33f, 0.15f), // weathered oxide rust-orange
                new Color(0.84f, 0.64f, 0.18f), // industrial safety ochre-yellow
                new Color(0.20f, 0.46f, 0.50f)  // weathered maritime teal
            };

            const float cw = 2.65f;
            const float ch = 2.65f;
            const float cl = 6.80f;

            AddRealCorrugatedContainer(b, new Vector3(-cw * 0.56f, -0.10f, 0f), cw, ch, cl, cols[variant % 4], isGround: true);
            AddRealCorrugatedContainer(b, new Vector3( cw * 0.56f, -0.10f, 0.45f), cw, ch, cl, cols[(variant + 1) % 4], isGround: true);
            AddRealCorrugatedContainer(b, new Vector3(variant == 1 ? -cw * 0.52f : 0.15f, ch - 0.12f, -0.35f), cw, ch, cl, cols[(variant + 2) % 4], isGround: false);
            if (variant == 2)
                AddRealCorrugatedContainer(b, new Vector3(0.35f, ch * 2f - 0.14f, 0.15f), cw, ch, cl * 0.88f, cols[3], isGround: false);

            return b.ToMesh("Containers_" + variant);
        }

        static void AddRealCorrugatedContainer(SceneryMeshBuilder b, Vector3 baseCenter, float w, float h, float l, Color bodyCol, bool isGround)
        {
            float hw = w * 0.5f;
            float hl = l * 0.5f;
            Color darkCol = Palette.Darker(bodyCol, 0.34f);
            Color topCol  = Palette.Lighter(bodyCol, 0.10f);

            // Main corrugated steel shell (Corrugated photo surface supplies genuine ribs & normal relief!)
            SetSurf(b, RealLook.Corrugated, 0.26f, turn: true, shade: isGround ? 0.18f : 0.12f);
            GreenWorldMeshes.AddAxisBox(b,
                baseCenter.x - hw, baseCenter.x + hw,
                baseCenter.y, baseCenter.y + h,
                baseCenter.z - hl, baseCenter.z + hl,
                darkCol, bodyCol, topCol, includeBottom: !isGround);

            // Welded steel perimeter frame rails & corner twist-lock castings (RustMetal wear!)
            SetSurf(b, RealLook.RustMetal, 0.62f, false, isGround ? 0.34f : 0.22f);
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw - 0.06f, baseCenter.x + hw + 0.06f,
                baseCenter.y - 0.02f, baseCenter.y + 0.18f, baseCenter.z - hl - 0.06f, baseCenter.z + hl + 0.06f,
                PlantRustDark, PlantRustMid, PlantSteelMid);
            SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.14f);
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - hw - 0.06f, baseCenter.x + hw + 0.06f,
                baseCenter.y + h - 0.18f, baseCenter.y + h + 0.04f, baseCenter.z - hl - 0.06f, baseCenter.z + hl + 0.06f,
                PlantSteelDark, PlantRustMid, PlantRustLight);

            // 4 vertical corner posts
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float cx = baseCenter.x + sx * (hw - 0.04f);
                    float cz = baseCenter.z + sz * (hl - 0.04f);
                    GreenWorldMeshes.AddAxisBox(b, cx - 0.10f, cx + 0.10f, baseCenter.y + 0.16f, baseCenter.y + h - 0.16f, cz - 0.10f, cz + 0.10f,
                        PlantRustDark, PlantSteelMid, PlantRustLight);
                }
            }

            // Recessed front (+Z) double cargo doors + vertical steel locking bars (zero text!)
            float doorZ = baseCenter.z + hl + 0.03f;
            SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.24f);
            AddOutwardQuad(b,
                new Vector3(baseCenter.x - hw + 0.16f, baseCenter.y + 0.20f, doorZ),
                new Vector3(baseCenter.x - hw + 0.16f, baseCenter.y + h - 0.20f, doorZ),
                new Vector3(baseCenter.x + hw - 0.16f, baseCenter.y + h - 0.20f, doorZ),
                new Vector3(baseCenter.x + hw - 0.16f, baseCenter.y + 0.20f, doorZ),
                darkCol, bodyCol, bodyCol, darkCol, Vector3.forward);
            // Center door split seam & 4 galvanized locking bars
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(b, baseCenter.x - 0.03f, baseCenter.x + 0.03f,
                baseCenter.y + 0.20f, baseCenter.y + h - 0.20f, doorZ - 0.02f, doorZ + 0.05f,
                PlantSteelDark, PlantSteelDark, PlantSteelDark);
            float[] barXs = { -0.62f, -0.28f, 0.28f, 0.62f };
            for (int r = 0; r < barXs.Length; r++)
            {
                float bx = baseCenter.x + barXs[r] * hw;
                GreenWorldMeshes.AddAxisBox(b, bx - 0.032f, bx + 0.032f,
                    baseCenter.y + 0.22f, baseCenter.y + h - 0.22f, doorZ, doorZ + 0.075f,
                    PlantSteelDark, PlantSteelLight, PlantSteelLight);
            }
        }

        static Mesh BuildRealRobotArmSculpture(int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            float reachSign = variant == 0 ? 1f : -1f;
            Vector3 shoulder = new Vector3(0f, 2.55f, 0f);
            Vector3 elbow = new Vector3(reachSign * 1.15f, 6.25f, 1.35f);
            Vector3 wrist = new Vector3(reachSign * 0.55f, 7.15f, 4.75f);

            if (glowPass)
            {
                // Compact realistic industrial status beacon on turret + gripper optical sensor emitter!
                AddSmoothWrappedCylinder(b, new Vector3(0f, 3.24f, -0.78f), new Vector3(0f, 3.52f, -0.78f), 0.14f, 0.12f, 6, Color.white, Color.white, true, false);
                AddSmoothWrappedCylinder(b, wrist + Vector3.forward * 0.36f, wrist + Vector3.forward * 0.52f, 0.16f, 0.13f, 6, Color.white, Color.white, true, false);
                return b.ToMesh("RobotArmGlow_" + variant);
            }

            // 1. Concrete pad + octagonal TreadPlate steel flange + hex anchor bolts + side electrical cabinet!
            SetSurf(b, RealLook.ConcreteFloor, 0.65f, false, 0.38f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, -0.50f, 0f), new Vector3(0f, 0.32f, 0f), 2.28f, 2.18f, 8, PlantConcreteDk, PlantConcrete, true, false);
            SetSurf(b, RealLook.TreadPlate, 0.62f, false, 0.26f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 0.30f, 0f), new Vector3(0f, 0.78f, 0f), 2.02f, 1.90f, 8, PlantSteelDark, PlantSteelMid, true, false);
            // 6 heavy anchor bolt heads around the steel base flange
            SetSurf(b, RealLook.RustMetal, 0.65f, false, 0.24f);
            for (int k = 0; k < 6; k++)
            {
                float a = (k / 6f) * (Mathf.PI * 2f) + 0.26f;
                Vector3 bp = new Vector3(Mathf.Cos(a) * 1.72f, 0.74f, Mathf.Sin(a) * 1.72f);
                AddSmoothWrappedCylinder(b, bp, bp + Vector3.up * 0.14f, 0.10f, 0.10f, 6, PlantRustDark, PlantRustMid, true, false);
            }
            // Side steel junction / PLC control box bolted onto the base
            SetSurf(b, RealLook.PaintedSteel, 0.42f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -2.18f, -1.35f, 0.25f, 1.55f, -0.52f, 0.48f, PlantSteelDark, PlantSteelMid, PlantSteelLight);

            // 2. Heavy cast-steel slewing ring + worn PaintedSteel turret + rear counterweight & servo motor!
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.26f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 0.76f, 0f), new Vector3(0f, 1.18f, 0f), 1.46f, 1.42f, 8, PlantRustDark, PlantRustMid, true, false);
            SetSurf(b, RealLook.PaintedSteel, 0.18f, false, 0.14f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 1.15f, 0f), new Vector3(0f, 2.28f, 0f), 1.30f, 1.16f, 8, PlantGreenDk, PlantGreen, true, false);
            GreenWorldMeshes.AddAxisBox(b, -1.06f, 1.06f, 1.98f, 3.24f, -1.32f, 0.96f, PlantOrangeDk, PlantOrange, PlantRustMid, includeBottom: true);
            // Rear cylindrical electric servo drive motor + dark counterweight housing
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.20f);
            AddSmoothWrappedCylinder(b, new Vector3(-0.72f, 2.55f, -1.55f), new Vector3(0.72f, 2.55f, -1.55f), 0.56f, 0.56f, 7, PlantSteelDark, PlantRustMid, true, true);

            // 3. Heavy boxed lower boom (worn PaintedSteel + chipped RustMetal shoulder drum) + TWO-STAGE HYDRAULIC CYLINDER!
            SetSurf(b, RealLook.RustMetal, 0.54f, false, 0.20f);
            AddSmoothWrappedCylinder(b, shoulder - Vector3.right * 1.18f, shoulder + Vector3.right * 1.18f, 0.74f, 0.74f, 8, PlantRustDark, PlantRustMid, true, true);
            SetSurf(b, RealLook.PaintedSteel, 0.18f, false, 0.12f);
            GreenWorldMeshes.AddOrientedBeam(b, shoulder, elbow, 0.46f, 0.54f, PlantOrangeDk, PlantOrange, Vector3.right);
            // Worn chipped dark-steel reinforcement plate flanking lower boom
            SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.24f);
            GreenWorldMeshes.AddOrientedBeam(b, Vector3.Lerp(shoulder, elbow, 0.15f), Vector3.Lerp(shoulder, elbow, 0.82f), 0.50f, 0.22f, PlantSteelDark, PlantRustMid, Vector3.right);

            // Two-stage hydraulic cylinder: dark outer barrel + gleaming machined steel hydraulic piston rod!
            Vector3 pisA = shoulder + new Vector3(0f, -0.32f, 0.98f);
            Vector3 pisMid = Vector3.Lerp(pisA, Vector3.Lerp(shoulder, elbow, 0.74f) + new Vector3(0f, -0.18f, 0.62f), 0.56f);
            Vector3 pisB = Vector3.Lerp(shoulder, elbow, 0.74f) + new Vector3(0f, -0.18f, 0.62f);
            SetSurf(b, RealLook.PaintedSteel, 0.42f, false, 0.22f);
            AddSmoothWrappedCylinder(b, pisA, pisMid, 0.22f, 0.21f, 6, PlantSteelDark, PlantSteelMid, true, true);
            // Gleaming bare chrome/machined steel hydraulic piston rod!
            SetSurf(b, RealLook.PaintedSteel, 0.10f, false, 0.02f);
            AddSmoothWrappedCylinder(b, pisMid, pisB, 0.11f, 0.11f, 6, new Color(0.64f, 0.67f, 0.70f), new Color(0.84f, 0.87f, 0.90f), true, false);

            // 4. Bolted elbow gearbox + forearm + secondary hydraulic piston rod!
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.20f);
            AddSmoothWrappedCylinder(b, elbow - Vector3.right * 0.80f, elbow + Vector3.right * 0.80f, 0.68f, 0.68f, 8, PlantRustDark, PlantRustMid, true, true);
            SetSurf(b, RealLook.PaintedSteel, 0.18f, false, 0.12f);
            GreenWorldMeshes.AddOrientedBeam(b, elbow, wrist, 0.34f, 0.40f, PlantOrangeDk, PlantOrange, Vector3.up);
            // Forearm secondary hydraulic cylinder & rod
            Vector3 fPisA = elbow + new Vector3(0f, 0.52f, 0.22f);
            Vector3 fPisM = Vector3.Lerp(fPisA, wrist + new Vector3(0f, 0.36f, -0.45f), 0.55f);
            Vector3 fPisB = wrist + new Vector3(0f, 0.36f, -0.45f);
            SetSurf(b, RealLook.PaintedSteel, 0.44f, false, 0.20f);
            AddSmoothWrappedCylinder(b, fPisA, fPisM, 0.15f, 0.14f, 5, PlantSteelDark, PlantSteelMid, true, true);
            SetSurf(b, RealLook.PaintedSteel, 0.10f, false, 0.02f);
            AddSmoothWrappedCylinder(b, fPisM, fPisB, 0.08f, 0.08f, 5, new Color(0.66f, 0.69f, 0.72f), new Color(0.86f, 0.88f, 0.90f), true, false);

            // 5. Flexible sagging black rubber hydraulic HOSES looping across shoulder & elbow joints!
            Color hoseCol = new Color(0.14f, 0.15f, 0.17f);
            AddSaggingCable(b, new Vector3(-0.78f, 2.25f, -0.65f), elbow + new Vector3(-0.62f, 0.15f, -0.35f), sag: 0.78f, radius: 0.075f, segs: 5, col: hoseCol);
            AddSaggingCable(b, new Vector3( 0.78f, 2.25f, -0.55f), elbow + new Vector3( 0.62f, 0.20f, -0.25f), sag: 0.62f, radius: 0.068f, segs: 5, col: hoseCol);
            AddSaggingCable(b, elbow + new Vector3(-0.55f, 0.25f, 0.15f), wrist + new Vector3(-0.32f, 0.15f, -0.35f), sag: 0.46f, radius: 0.058f, segs: 4, col: hoseCol);

            // 6. Machined steel wrist collar & heavy 3-jaw industrial clamp gripper with worn yellow jaws!
            SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.20f);
            AddSmoothWrappedCylinder(b, wrist - Vector3.forward * 0.36f, wrist + Vector3.forward * 0.40f, 0.52f, 0.44f, 8, PlantSteelDark, PlantSteelLight, true, true);
            for (int f = 0; f < 3; f++)
            {
                float ang = (f / 3f) * (Mathf.PI * 2f) + 0.52f;
                Vector3 rad = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                Vector3 knuckle = wrist + Vector3.forward * 0.95f + rad * 0.84f;
                Vector3 tip = wrist + Vector3.forward * 1.84f + rad * 0.34f;
                SetSurf(b, RealLook.PaintedSteel, 0.30f, false, 0.16f);
                GreenWorldMeshes.AddOrientedBeam(b, wrist + Vector3.forward * 0.34f + rad * 0.32f, knuckle, 0.13f, 0.13f, PlantYellowDk, PlantYellow, Vector3.up);
                SetSurf(b, RealLook.TreadPlate, 0.60f, false, 0.22f);
                GreenWorldMeshes.AddOrientedBeam(b, knuckle, tip, 0.11f, 0.11f, PlantSteelDark, PlantSteelLight, Vector3.up);
            }

            return b.ToMesh("RobotArm_" + variant);
        }

        static Mesh BuildRealHalfBuriedGear(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color rimMain = variant == 0 ? PlantSteelMid : (variant == 1 ? PlantRustMid : PlantTeal);
            Color rimDark = Palette.Darker(rimMain, 0.38f);
            Color rimWorn = Palette.Lighter(rimMain, 0.16f);

            float outerR = variant == 0 ? 3.25f : (variant == 1 ? 2.55f : 3.85f);
            float innerR = outerR * 0.68f;
            float hubR   = outerR * 0.28f;
            float thick  = 0.54f;
            int teeth    = variant == 1 ? 10 : 12;

            Quaternion tilt = Quaternion.Euler(variant == 1 ? 68f : 78f, variant * 28f, variant == 2 ? 14f : -12f);
            Vector3 center = new Vector3(0f, outerR * 0.22f, 0f);
            Vector3 up = tilt * Vector3.up;

            // Thick outer forged steel rim + recessed shaded inner web plate + heavy bolted hub!
            SetSurf(b, RealLook.RustMetal, 0.64f, false, 0.18f);
            AddSmoothWrappedCylinder(b, center - up * (thick * 0.50f), center + up * (thick * 0.50f), outerR * 0.86f, outerR * 0.86f, teeth, rimDark, rimMain, true, true);
            SetSurf(b, RealLook.RustMetal, 0.68f, false, 0.38f);
            AddSmoothWrappedCylinder(b, center - up * (thick * 0.22f), center + up * (thick * 0.22f), innerR, innerR, 10, PlantRustDark, PlantSteelDark, true, true);
            SetSurf(b, RealLook.PaintedSteel, 0.48f, false, 0.16f);
            AddSmoothWrappedCylinder(b, center - up * (thick * 0.76f), center + up * (thick * 0.76f), hubR, hubR, 8, PlantSteelDark, PlantSteelLight, true, true);

            // Chamfered industrial gear teeth with worn bright flanks
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.14f);
            for (int t = 0; t < teeth; t++)
            {
                float a = (t / (float)teeth) * (Mathf.PI * 2f);
                Vector3 dirLocal = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 pIn  = center + tilt * (dirLocal * (outerR * 0.78f));
                Vector3 pOut = center + tilt * (dirLocal * (outerR * 1.12f));
                GreenWorldMeshes.AddOrientedBeam(b, pIn, pOut, outerR * 0.12f, thick * 0.44f, rimDark, rimWorn, up);
            }

            // 5 heavy cast spokes + hub flange bolts
            SetSurf(b, RealLook.RustMetal, 0.64f, false, 0.24f);
            for (int s = 0; s < 5; s++)
            {
                float a = (s / 5f) * (Mathf.PI * 2f) + 0.35f;
                Vector3 dirLocal = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                GreenWorldMeshes.AddOrientedBeam(b, center + tilt * (dirLocal * hubR), center + tilt * (dirLocal * innerR),
                    0.20f, thick * 0.34f, PlantSteelDark, PlantRustMid, up);
            }

            // Broken concrete rubble / soil mounds banking around where the gear cuts into the yard floor!
            SetSurf(b, RealLook.ConcreteFloor, 0.66f, false, 0.34f);
            AddIrregularCrumb(b, new Vector3(-outerR * 0.42f, 0.04f, 0.62f), new Vector3(0.85f, 0.42f, 0.68f), PlantConcreteDk, PlantConcrete, PlantConcrete, 86100 + variant * 19);
            AddIrregularCrumb(b, new Vector3( outerR * 0.38f, 0.04f, -0.58f), new Vector3(0.76f, 0.36f, 0.62f), PlantConcreteDk, PlantConcrete, PlantConcrete, 86137 + variant * 23);

            return b.ToMesh("BuriedGear_" + variant);
        }

        static Mesh BuildRealWarningBollardBody()
        {
            var b = new SceneryMeshBuilder();
            // Bolted rusted steel baseplate with 4 corner anchor bolts
            SetSurf(b, RealLook.RustMetal, 0.64f, false, 0.36f);
            GreenWorldMeshes.AddAxisBox(b, -0.34f, 0.34f, -0.35f, 0.10f, -0.34f, 0.34f, PlantRustDark, PlantRustMid, PlantSteelMid);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddSmoothWrappedCylinder(b, new Vector3(sx * 0.24f, 0.08f, sz * 0.24f), new Vector3(sx * 0.24f, 0.17f, sz * 0.24f),
                        0.04f, 0.04f, 5, PlantSteelDark, PlantSteelLight, true, false);

            // Chipped weathered yellow & dark-steel bollard post
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.20f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.42f, 0f), 0.26f, 0.22f, 7, PlantRustDark, PlantRustMid, true, false);
            SetSurf(b, RealLook.PaintedSteel, 0.18f, false, 0.12f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 0.40f, 0f), new Vector3(0f, 0.90f, 0f), 0.21f, 0.21f, 7, new Color(0.14f, 0.15f, 0.17f), new Color(0.22f, 0.23f, 0.25f), false, false);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 0.88f, 0f), new Vector3(0f, 1.38f, 0f), 0.21f, 0.21f, 7, PlantYellowDk, PlantYellow, false, false);
            // Flanged lamp collar + protective steel cage bars around the sodium beacon dome!
            SetSurf(b, RealLook.RustMetal, 0.62f, false, 0.18f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 1.36f, 0f), new Vector3(0f, 1.58f, 0f), 0.25f, 0.22f, 7, PlantSteelDark, PlantRustMid, true, false);
            for (int k = 0; k < 4; k++)
            {
                float a = k * (Mathf.PI * 0.5f) + 0.4f;
                Vector3 off = new Vector3(Mathf.Cos(a) * 0.19f, 0f, Mathf.Sin(a) * 0.19f);
                GreenWorldMeshes.AddOrientedBeam(b, off + Vector3.up * 1.56f, off + Vector3.up * 1.98f, 0.022f, 0.022f, PlantSteelDark, PlantSteelLight, Vector3.right);
            }
            AddSmoothWrappedCylinder(b, new Vector3(0f, 1.96f, 0f), new Vector3(0f, 2.02f, 0f), 0.20f, 0.16f, 7, PlantSteelDark, PlantRustMid, true, true);
            return b.ToMesh("WarnBollardBody");
        }

        static Mesh BuildRealWarningBollardLamp()
        {
            var b = new SceneryMeshBuilder();
            AddSmoothWrappedCylinder(b, new Vector3(0f, 1.58f, 0f), new Vector3(0f, 1.95f, 0f), 0.14f, 0.12f, 6, Color.white, Color.white, true, false);
            return b.ToMesh("WarnBollardLamp");
        }

        static Mesh BuildRealFactoryVergeProp(int variant)
        {
            var b = new SceneryMeshBuilder();
            if (variant == 0)
            {
                // Weathered timber-plank industrial cable spool with rusted steel hub & heavy wound rubber cable!
                Color woodDk = new Color(0.36f, 0.27f, 0.17f);
                Color woodLt = new Color(0.60f, 0.46f, 0.30f);
                SetSurf(b, RealLook.Planks, 0.62f, false, 0.18f);
                AddSmoothWrappedCylinder(b, new Vector3(-0.48f, 0.78f, 0f), new Vector3(-0.34f, 0.78f, 0f), 0.78f, 0.78f, 8, woodDk, woodLt, true, true);
                AddSmoothWrappedCylinder(b, new Vector3( 0.34f, 0.78f, 0f), new Vector3( 0.48f, 0.78f, 0f), 0.78f, 0.78f, 8, woodDk, woodLt, true, true);
                // Wound dark heavy RubberTile power cable drum core
                SetSurf(b, RealLook.RubberTile, 0.45f, false, 0.24f);
                AddSmoothWrappedCylinder(b, new Vector3(-0.34f, 0.78f, 0f), new Vector3(0.34f, 0.78f, 0f), 0.56f, 0.56f, 8, new Color(0.12f, 0.13f, 0.15f), new Color(0.20f, 0.21f, 0.23f), false, false);
                // Rusted steel center axle flange
                SetSurf(b, RealLook.RustMetal, 0.65f, false, 0.20f);
                AddSmoothWrappedCylinder(b, new Vector3(-0.52f, 0.78f, 0f), new Vector3(0.52f, 0.78f, 0f), 0.18f, 0.18f, 6, PlantRustDark, PlantRustMid, true, true);
            }
            else if (variant == 1)
            {
                // Pair of weathered 55-gallon rusted steel oil drums (machinery orange & industrial green!)
                AddRealRustedDrum(b, new Vector3(-0.44f, -0.05f, 0.16f), Quaternion.identity, 0.38f, 1.15f, PlantOrange, 7);
                AddRealRustedDrum(b, new Vector3( 0.44f, -0.05f, -0.18f), Quaternion.Euler(4f, 25f, -5f), 0.38f, 1.12f, PlantGreen, 7);
            }
            else if (variant == 2)
            {
                // Ground-mounted flanged & lagged industrial pipe manifold + spoked red cast-iron gate valve handwheel!
                AddFlangedPipe(b, new Vector3(-0.65f, -0.15f, 0f), new Vector3(-0.65f, 0.90f, 0f), 0.22f, 6, RealLook.RustMetal, 0.64f, PlantRustDark, PlantRustMid, 1, false, PlantConcrete);
                AddFlangedPipe(b, new Vector3( 0.65f, -0.15f, 0f), new Vector3( 0.65f, 0.90f, 0f), 0.22f, 6, RealLook.RustMetal, 0.64f, PlantRustDark, PlantRustMid, 1, false, PlantConcrete);
                AddFlangedPipe(b, new Vector3(-0.68f, 0.85f, 0f), new Vector3(0.68f, 0.85f, 0f), 0.22f, 6, RealLook.RustMetal, 0.60f, PlantSteelDark, PlantRustMid, 2, true, new Color(0.70f, 0.68f, 0.62f));
                // Valve bonnet & real spoked red cast-iron handwheel (4 spokes + octagonal rim!)
                SetSurf(b, RealLook.RustMetal, 0.60f, false, 0.18f);
                AddSmoothWrappedCylinder(b, new Vector3(0f, 1.04f, 0f), new Vector3(0f, 1.42f, 0f), 0.075f, 0.065f, 5, PlantSteelDark, PlantSteelLight, true, false);
                SetSurf(b, RealLook.PaintedSteel, 0.24f, false, 0.14f);
                Color valveRed = new Color(0.68f, 0.17f, 0.14f);
                Color valveDk  = new Color(0.40f, 0.09f, 0.08f);
                const int wSegs = 8;
                float wR = 0.34f;
                for (int w = 0; w < wSegs; w++)
                {
                    float a0 = (w / (float)wSegs) * (Mathf.PI * 2f);
                    float a1 = ((w + 1) / (float)wSegs) * (Mathf.PI * 2f);
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * wR, 1.40f, Mathf.Sin(a0) * wR);
                    Vector3 p1 = new Vector3(Mathf.Cos(a1) * wR, 1.40f, Mathf.Sin(a1) * wR);
                    GreenWorldMeshes.AddOrientedBeam(b, p0, p1, 0.035f, 0.035f, valveDk, valveRed, Vector3.up);
                    if ((w & 1) == 0)
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 1.40f, 0f), p0, 0.025f, 0.025f, valveDk, valveRed, Vector3.up);
                }
            }
            else
            {
                // Weathered slatted wooden factory supply crate + rusted steel corrugated parts bin!
                AddRealSlattedCrate(b, new Vector3(-0.22f, -0.04f, 0f), 1.24f, 1.08f, 1.18f);
                SetSurf(b, RealLook.RustMetal, 0.68f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, 0.44f, 1.24f, -0.04f, 0.80f, -0.44f, 0.46f, PlantRustDark, PlantRustMid, PlantRustLight);
                SetSurf(b, RealLook.PaintedSteel, 0.46f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, 0.40f, 1.28f, 0.76f, 0.86f, -0.48f, 0.50f, PlantSteelDark, PlantSteelMid, PlantSteelLight);
            }
            return b.ToMesh("FactoryVerge_" + variant);
        }

        static Mesh BuildSodiumYardLampBody()
        {
            var b = new SceneryMeshBuilder();
            // Concrete footing + weathered galvanized tapered steel pole + junction hatch + gooseneck arm + sodium reflector hood!
            SetSurf(b, RealLook.ConcreteFloor, 0.65f, false, 0.36f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, -0.45f, 0f), new Vector3(0f, 0.45f, 0f), 0.36f, 0.30f, 6, PlantConcreteDk, PlantConcrete, true, false);
            SetSurf(b, RealLook.RustMetal, 0.58f, false, 0.22f);
            AddSmoothWrappedCylinder(b, new Vector3(0f, 0.40f, 0f), new Vector3(0f, 6.20f, 0f), 0.15f, 0.095f, 6, PlantSteelDark, PlantSteelMid, true, false);
            // Junction box hatch near base
            GreenWorldMeshes.AddAxisBox(b, -0.14f, 0.14f, 1.05f, 1.65f, 0.10f, 0.24f, PlantSteelDark, PlantRustMid, PlantSteelMid);
            // Angled gooseneck arm reaching +Z over the yard
            Vector3 elbow = new Vector3(0f, 6.72f, 0.55f);
            Vector3 head  = new Vector3(0f, 6.84f, 1.68f);
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 6.10f, 0f), elbow, 0.06f, 0.06f, PlantSteelDark, PlantRustMid, Vector3.right);
            GreenWorldMeshes.AddOrientedBeam(b, elbow, head, 0.055f, 0.055f, PlantSteelDark, PlantRustMid, Vector3.right);
            // Industrial sheet-metal sodium lamp housing hood (dark shadowed underside!)
            SetSurf(b, RealLook.PaintedSteel, 0.44f, false, 0.24f);
            GreenWorldMeshes.AddAxisBox(b, -0.34f, 0.34f, head.y - 0.10f, head.y + 0.16f, head.z - 0.22f, head.z + 0.54f,
                PlantSteelDark, PlantSteelMid, PlantRustMid, includeBottom: true);
            return b.ToMesh("SodiumYardLampBody");
        }

        static Mesh BuildSodiumYardLampGlow()
        {
            var b = new SceneryMeshBuilder();
            GreenWorldMeshes.AddAxisBox(b, -0.26f, 0.26f, 6.66f, 6.75f, 1.54f, 2.12f,
                Color.white, Color.white, Color.white, includeBottom: true);
            return b.ToMesh("SodiumYardLampGlow");
        }

        internal static Mesh BuildRealOilPuddleMesh(BiomeWorldLayout.BasinSite puddle, int seed)
        {
            var b = new SceneryMeshBuilder();
            const int segs = 20;
            float rx = puddle.RadiusX * 1.22f;
            float rz = puddle.RadiusZ * 1.22f;
            float y = puddle.SurfaceY;

            var inner = new Vector3[segs];
            var outer = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float wob = 1f + 0.11f * Mathf.Sin(a * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(a * 5f - seed * 0.23f);
                inner[j] = BiomeWorldLayout.BasinWorldPoint(puddle, Mathf.Cos(a) * rx * 0.80f * wob, Mathf.Sin(a) * rz * 0.80f * wob, y);
                outer[j] = BiomeWorldLayout.BasinWorldPoint(puddle, Mathf.Cos(a) * rx * 1.14f * wob, Mathf.Sin(a) * rz * 1.14f * wob, y - 0.012f);
            }

            // Outer rain-damp stained concrete halo ring
            SetSurf(b, RealLook.ConcreteFloor, 0.60f, false, 0.28f);
            Color dampEdge = new Color(0.26f, 0.27f, 0.27f);
            Color oilRim   = new Color(0.11f, 0.12f, 0.14f);
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                AddOutwardQuad(b, inner[j], inner[jNext], outer[jNext], outer[j], oilRim, oilRim, dampEdge, dampEdge, Vector3.up);
            }

            // Inner dark iridescent slick oil core (SmoothAsphalt photo micro-texture + dark petrol sheen tints!)
            SetSurf(b, RealLook.SmoothAsphalt, 0.18f, false, 0.16f);
            Vector3 cPos = new Vector3(puddle.Center.x, y + 0.004f, puddle.Center.z);
            Color oilCore = new Color(0.06f, 0.07f, 0.09f);
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float sheen = SceneryNoise.Hash(j, seed, 29);
                Color sheenCol = sheen < 0.33f ? new Color(0.07f, 0.11f, 0.13f) // dark petrol teal
                    : (sheen < 0.66f ? new Color(0.11f, 0.08f, 0.13f)           // dark oil violet
                                     : new Color(0.11f, 0.10f, 0.07f));         // dark motor-oil amber
                AddOutwardTri(b, cPos, inner[jNext], inner[j], oilCore, sheenCol, oilRim, Vector3.up);
            }

            return b.ToMesh("OilPuddleReal");
        }
    }
}
