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
            Mesh mesh;
            if (Cache.TryGetValue(key, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "CandyFactory_" + key;
                Cache[key] = mesh;
            }
            return mesh;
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

        // =====================================================================================
        //  1. CANDYCANYON MESHES (crafted confectionery with distinct saturated pastel palette)
        // =====================================================================================

        static Mesh BuildLayeredCakeCliff(int variant, bool far)
        {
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
            var b = new SceneryMeshBuilder();
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.62f, 0f), new Vector3(0f, 1.98f, 0f), 0.17f, 0.14f, 6, Color.white, Color.white, true, false);
            return b.ToMesh("WarnBollardLamp");
        }

        static Mesh BuildFactoryVergeProp(int variant)
        {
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
                Vector3 l0 = start + fwd * a0 - right * hw;
                Vector3 l1 = start + fwd * a1 - right * hw;
                Vector3 r0 = start + fwd * b0 + right * hw;
                Vector3 r1 = start + fwd * b1 + right * hw;

                if (hasLeft && hasRight)
                    AddFloorQuad(b, l0, l1, r1, r0, col, liftY);
                else if (hasLeft)
                    AddFloorTriangle(b, l0, l1, r0, col, liftY);
                else
                    AddFloorTriangle(b, l0, r1, r0, col, liftY);
            }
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
                    Vector3 p0 = start + fwd * s    - right * hw;
                    Vector3 p1 = start + fwd * sEnd - right * hw;
                    Vector3 p2 = start + fwd * sEnd + right * hw;
                    Vector3 p3 = start + fwd * s    + right * hw;
                    AddFloorQuad(b, p0, p1, p2, p3, col, liftY);
                }
            }
            else
            {
                int segs = Mathf.Max(1, Mathf.CeilToInt(len / 4.5f));
                for (int k = 0; k < segs; k++)
                {
                    float s0 = (k / (float)segs) * len;
                    float s1 = ((k + 1) / (float)segs) * len;
                    Vector3 midPt = start + fwd * ((s0 + s1) * 0.5f);
                    if (field != null && (!field.IsClearOfRoad(midPt, roadPad) || !field.IsClearOfShortcut(midPt, 3.2f)))
                        continue;
                    Vector3 p0 = start + fwd * s0 - right * hw;
                    Vector3 p1 = start + fwd * s1 - right * hw;
                    Vector3 p2 = start + fwd * s1 + right * hw;
                    Vector3 p3 = start + fwd * s0 + right * hw;
                    AddFloorQuad(b, p0, p1, p2, p3, col, liftY);
                }
            }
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
    }
}
