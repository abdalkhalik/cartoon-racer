using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural vertex-coloured mesh kits for NEONCITY (<see cref="TrackTheme.NeonCity"/>)
    /// and MINE (<see cref="TrackTheme.Mine"/>). Crafted toy-like architectural and geological
    /// forms with real material variation, baked shading and paired emissive Glow meshes (since
    /// <see cref="MatFactory.Glow"/> uses a uniform emission colour without vertex colours).
    /// Zero <see cref="UnityEngine.Random"/> calls; strictly zero text, letters, numbers, flags
    /// or religious symbols anywhere.
    /// </summary>
    internal static class NeonMineMeshes
    {
        // =====================================================================================
        //  PUBLIC STRUCTS FOR PAIRED SCENERY + GLOW MESHES
        // =====================================================================================

        public struct SkyscraperSet
        {
            public Mesh Body;
            public Mesh WinWarm;
            public Mesh WinCool;
            public Mesh AccentNeon;
            public float HalfW;
            public float HalfD;
            public float TotalH;
        }

        public struct NeonSignSet
        {
            public Mesh Frame;
            public Mesh GlowA;
            public Mesh GlowB;
            public float HalfW;
            public float Height;
        }

        public struct BillboardSet
        {
            public Mesh Body;
            public Mesh GlowBorder;
            public float HalfW;
            public float Height;
        }

        public struct PairedMesh
        {
            public Mesh Body;
            public Mesh Glow;
        }

        public struct ParkedCarSet
        {
            public Mesh Body;
            public Mesh Headlights;
            public Mesh Taillights;
        }

        // =====================================================================================
        //  CACHED ARRAYS
        // =====================================================================================

        static SkyscraperSet[] _skyscrapers;
        static SkyscraperSet[] _farSkyscrapers;
        static NeonSignSet[] _neonSigns;
        static BillboardSet[] _billboards;
        static PairedMesh _streetLamp;
        static bool _streetLampBuilt;
        static ParkedCarSet[] _parkedCars;
        static PairedMesh _monorailTrain;
        static bool _monorailTrainBuilt;
        static Mesh[] _urbanVergeProps;

        static Mesh[] _cavernWalls;
        static PairedMesh[] _crystalClusters;
        static Mesh[] _smallCrystalShards;
        static PairedMesh[] _mineCarts;
        static Mesh[] _timberSupports;
        static Mesh[] _scaffoldingTowers;
        static PairedMesh _hangingLantern;
        static bool _lanternBuilt;
        static PairedMesh[] _orePiles;
        static Mesh[] _mineVergeProps;

        // =====================================================================================
        //  PART 1: NEONCITY MESHES
        // =====================================================================================

        public static SkyscraperSet GetSkyscraper(int variant)
        {
            if (_skyscrapers == null)
            {
                _skyscrapers = new SkyscraperSet[6];
                for (int i = 0; i < _skyscrapers.Length; i++)
                    _skyscrapers[i] = BuildSkyscraper(i, isFar: false);
            }
            return _skyscrapers[Mathf.Abs(variant) % _skyscrapers.Length];
        }

        public static SkyscraperSet GetFarSkyscraper(int variant)
        {
            if (_farSkyscrapers == null)
            {
                _farSkyscrapers = new SkyscraperSet[4];
                for (int i = 0; i < _farSkyscrapers.Length; i++)
                    _farSkyscrapers[i] = BuildSkyscraper(i + 10, isFar: true);
            }
            return _farSkyscrapers[Mathf.Abs(variant) % _farSkyscrapers.Length];
        }

        public static NeonSignSet GetNeonSign(int variant)
        {
            if (_neonSigns == null)
            {
                _neonSigns = new NeonSignSet[5];
                for (int i = 0; i < _neonSigns.Length; i++)
                    _neonSigns[i] = BuildNeonShapeSign(i);
            }
            return _neonSigns[Mathf.Abs(variant) % _neonSigns.Length];
        }

        public static BillboardSet GetBillboard(int variant)
        {
            if (_billboards == null)
            {
                _billboards = new BillboardSet[4];
                for (int i = 0; i < _billboards.Length; i++)
                    _billboards[i] = BuildAbstractBillboard(i);
            }
            return _billboards[Mathf.Abs(variant) % _billboards.Length];
        }

        public static PairedMesh GetStreetLamp()
        {
            if (!_streetLampBuilt)
            {
                _streetLamp = BuildStreetLamp();
                _streetLampBuilt = true;
            }
            return _streetLamp;
        }

        public static ParkedCarSet GetParkedCar(int variant)
        {
            if (_parkedCars == null)
            {
                _parkedCars = new ParkedCarSet[3];
                for (int i = 0; i < _parkedCars.Length; i++)
                    _parkedCars[i] = BuildParkedCar(i);
            }
            return _parkedCars[Mathf.Abs(variant) % _parkedCars.Length];
        }

        public static PairedMesh GetMonorailTrain()
        {
            if (!_monorailTrainBuilt)
            {
                _monorailTrain = BuildMonorailTrain();
                _monorailTrainBuilt = true;
            }
            return _monorailTrain;
        }

        public static Mesh GetUrbanVergeProp(int variant)
        {
            if (_urbanVergeProps == null)
            {
                _urbanVergeProps = new Mesh[3];
                for (int i = 0; i < _urbanVergeProps.Length; i++)
                    _urbanVergeProps[i] = BuildUrbanVergeProp(i);
            }
            return _urbanVergeProps[Mathf.Abs(variant) % _urbanVergeProps.Length];
        }

        // -------------------------------------------------------------------------------------
        //  1A. Varied Skyscrapers with Setbacks, Irregular Window Grids, Antennas & Water Tanks
        // -------------------------------------------------------------------------------------

        static SkyscraperSet BuildSkyscraper(int variant, bool isFar)
        {
            int v = variant % 6;
            int seed = 7103 + variant * 641;
            var body = new SceneryMeshBuilder();
            var winWarm = new SceneryMeshBuilder();
            var winCool = new SceneryMeshBuilder();
            var accent = new SceneryMeshBuilder();

            // Distinct night architectural masonry/steel palettes (cool midnight blues, slate purples, dark charcoal)
            // so towers stand out crisply against the midnight sky without turning flat black.
            Color[] wallBases =
            {
                new Color(0.16f, 0.18f, 0.27f),
                new Color(0.19f, 0.17f, 0.28f),
                new Color(0.14f, 0.20f, 0.28f),
                new Color(0.21f, 0.20f, 0.26f),
                new Color(0.15f, 0.17f, 0.24f),
                new Color(0.18f, 0.21f, 0.30f)
            };
            Color baseCol  = wallBases[v];
            Color darkCol  = Palette.Darker(baseCol, 0.28f);
            Color midCol   = baseCol;
            Color topCol   = Palette.Lighter(baseCol, 0.18f);
            Color trimCol  = Palette.Lighter(baseCol, 0.28f);
            Color trimDark = Palette.Darker(baseCol, 0.12f);

            // Six unmistakably distinct setback tower footprints & heights.
            float[] widths  = { 12.6f,  9.8f, 14.4f, 11.4f, 15.0f, 10.6f };
            float[] depths  = { 11.4f,  9.4f, 11.8f, 11.2f, 12.0f, 10.4f };
            float[] heights = { 36.0f, 44.0f, 27.0f, 52.0f, 31.0f, 48.0f };

            float w0 = widths[v];
            float d0 = depths[v];
            float totalH = heights[v];

            float podH = Mathf.Clamp(totalH * 0.24f, 6.2f, 10.5f);
            float midH = totalH * (v == 2 ? 0.56f : 0.48f);
            float topH = totalH - podH - midH;

            // Tier 1: Ground podium with darker plinth & crisp cornice ledge.
            float hw0 = w0 * 0.5f;
            float hd0 = d0 * 0.5f;
            GreenWorldMeshes.AddAxisBox(body, -hw0, hw0, -0.8f, podH, -hd0, hd0, darkCol, midCol, topCol);
            GreenWorldMeshes.AddAxisBox(body, -(hw0 + 0.32f), hw0 + 0.32f, podH - 0.55f, podH + 0.18f,
                -(hd0 + 0.32f), hd0 + 0.32f, trimDark, trimCol, topCol);

            // Ground-floor dark arcade recesses on near towers so street level reads crafted.
            if (!isFar)
            {
                Color recessCol = new Color(0.07f, 0.08f, 0.14f);
                int baysX = Mathf.Max(2, Mathf.RoundToInt(w0 / 3.4f));
                float baySpan = (w0 - 1.4f) / baysX;
                for (int b = 0; b < baysX; b++)
                {
                    float bx0 = -hw0 + 0.7f + b * baySpan + 0.28f;
                    float bx1 = -hw0 + 0.7f + (b + 1) * baySpan - 0.28f;
                    AddOutwardFaceQuad(body, new Vector3(bx0, 0.2f, hd0 + 0.06f), new Vector3(bx1, 0.2f, hd0 + 0.06f),
                        new Vector3(bx1, 3.6f, hd0 + 0.06f), new Vector3(bx0, 3.6f, hd0 + 0.06f), Vector3.forward, recessCol);
                    AddOutwardFaceQuad(body, new Vector3(bx1, 0.2f, -hd0 - 0.06f), new Vector3(bx0, 0.2f, -hd0 - 0.06f),
                        new Vector3(bx0, 3.6f, -hd0 - 0.06f), new Vector3(bx1, 3.6f, -hd0 - 0.06f), Vector3.back, recessCol);
                }
            }

            // Tier 2: Main mid shaft (set back from podium, slightly offset on variants 2 & 4).
            float hw1 = hw0 * (v == 1 ? 0.86f : 0.82f);
            float hd1 = hd0 * (v == 4 ? 0.86f : 0.82f);
            float offX1 = (v == 2) ? hw0 * 0.10f : ((v == 4) ? -hw0 * 0.08f : 0f);
            float y1 = podH;
            float y2 = podH + midH;
            GreenWorldMeshes.AddAxisBox(body, offX1 - hw1, offX1 + hw1, y1, y2, -hd1, hd1, midCol, topCol, topCol);

            // Architectural vertical corner pilasters on near towers for silhouette depth.
            if (!isFar)
            {
                float pW = 0.42f;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        float px = offX1 + sx * (hw1 - 0.12f);
                        float pz = sz * (hd1 - 0.12f);
                        GreenWorldMeshes.AddAxisBox(body, px - pW, px + pW, y1, y2 + 0.35f, pz - pW, pz + pW,
                            trimDark, trimCol, trimCol);
                    }
                }
            }

            // Cornice parapet between Tier 2 and Tier 3.
            GreenWorldMeshes.AddAxisBox(body, offX1 - hw1 - 0.28f, offX1 + hw1 + 0.28f, y2 - 0.48f, y2 + 0.22f,
                -(hd1 + 0.28f), hd1 + 0.28f, trimDark, trimCol, topCol);

            // Tier 3: Upper setback crown.
            float hw2 = hw1 * (v == 5 ? 0.62f : 0.72f);
            float hd2 = hd1 * (v == 5 ? 0.62f : 0.72f);
            float offX2 = offX1 + ((v == 0 || v == 3) ? 0f : (v == 2 ? -hw1 * 0.14f : hw1 * 0.10f));
            float y3 = y2 + topH;
            GreenWorldMeshes.AddAxisBox(body, offX2 - hw2, offX2 + hw2, y2, y3, -hd2, hd2, midCol, topCol, trimCol);

            // Raised rooftop parapet walls around top deck.
            float parH = 0.85f;
            float parT = 0.38f;
            GreenWorldMeshes.AddAxisBox(body, offX2 - hw2, offX2 + hw2, y3, y3 + parH, hd2 - parT, hd2, trimDark, trimCol, trimCol);
            GreenWorldMeshes.AddAxisBox(body, offX2 - hw2, offX2 + hw2, y3, y3 + parH, -hd2, -hd2 + parT, trimDark, trimCol, trimCol);
            GreenWorldMeshes.AddAxisBox(body, offX2 - hw2, offX2 - hw2 + parT, y3, y3 + parH, -hd2, hd2, trimDark, trimCol, trimCol);
            GreenWorldMeshes.AddAxisBox(body, offX2 + hw2 - parT, offX2 + hw2, y3, y3 + parH, -hd2, hd2, trimDark, trimCol, trimCol);

            // Irregular lit window grids on Tier 1, Tier 2 and Tier 3!
            float winStepY = isFar ? 4.4f : 2.9f;
            float winStepX = isFar ? 3.2f : 2.15f;
            AddIrregularWindowsForBox(winWarm, winCool, 0f, hw0, hd0, 4.2f, podH - 0.9f, winStepX, winStepY, seed + 17, isFar);
            AddIrregularWindowsForBox(winWarm, winCool, offX1, hw1, hd1, y1 + 1.1f, y2 - 0.9f, winStepX, winStepY, seed + 131, isFar);
            AddIrregularWindowsForBox(winWarm, winCool, offX2, hw2, hd2, y2 + 1.0f, y3 - 0.9f, winStepX, winStepY, seed + 257, isFar);

            // Crisp neon crown trim ribbon along upper setback parapet (and vertical accent strip on tall towers).
            float stripY = y3 + parH * 0.62f;
            float stripHalf = 0.16f;
            AddNeonRimLoop(accent, offX2, stripY, hw2 + 0.10f, hd2 + 0.10f, stripHalf);
            if (v == 1 || v == 3 || v == 5)
            {
                // Sleek mid-setback neon accent bar too.
                AddNeonRimLoop(accent, offX1, y2 + 0.12f, hw1 + 0.34f, hd1 + 0.34f, 0.14f);
            }

            // Rooftop mechanical penthouse + iconic rooftop water tank OR radio antenna tower!
            float roofTop = y3;
            if (!isFar)
            {
                // Mechanical elevator penthouse.
                float mechW = hw2 * 0.44f;
                float mechD = hd2 * 0.42f;
                float mechH = 2.2f + (v % 3) * 0.55f;
                GreenWorldMeshes.AddAxisBox(body, offX2 - mechW, offX2 + mechW * 0.6f, y3, y3 + mechH,
                    -mechD, mechD * 0.65f, darkCol, midCol, topCol);

                bool hasWaterTank = (v == 0 || v == 2 || v == 4);
                bool hasAntenna   = (v == 1 || v == 3 || v == 5 || v == 0);

                if (hasWaterTank)
                {
                    Vector3 tankBase = new Vector3(offX2 + hw2 * 0.34f, y3, hd2 * 0.28f);
                    AddRooftopWaterTank(body, tankBase, scale: (v == 4 ? 1.18f : 0.96f));
                    roofTop = Mathf.Max(roofTop, y3 + 6.4f);
                }

                if (hasAntenna)
                {
                    float mastH = (v == 3 || v == 5) ? 10.5f : 7.4f;
                    Vector3 mastBase = new Vector3(offX2 - hw2 * 0.18f, y3 + mechH, -hd2 * 0.12f);
                    AddRooftopAntenna(body, accent, mastBase, mastH);
                    roofTop = Mathf.Max(roofTop, y3 + mechH + mastH);
                }
            }
            else if (v == 1 || v == 3 || v == 5)
            {
                // Simple distant spire on far tall towers for a dramatic horizon/aerial silhouette.
                Vector3 spireBot = new Vector3(offX2, y3, 0f);
                Vector3 spireTop = new Vector3(offX2, y3 + 8.5f, 0f);
                FoliageMeshes.AddCylinder(body, spireBot, spireTop, 0.36f, 0.08f, 4, trimDark, trimCol, true, false);
                GreenWorldMeshes.AddAxisBox(accent, offX2 - 0.34f, offX2 + 0.34f, y3 + 8.0f, y3 + 8.85f, -0.34f, 0.34f,
                    Color.white, Color.white, Color.white, true);
                roofTop = y3 + 8.8f;
            }

            return new SkyscraperSet
            {
                Body = body.ToMesh((isFar ? "FarSkyscraper_" : "Skyscraper_") + variant),
                WinWarm = winWarm.TriangleCount > 0 ? winWarm.ToMesh("SkyWinWarm_" + variant) : null,
                WinCool = winCool.TriangleCount > 0 ? winCool.ToMesh("SkyWinCool_" + variant) : null,
                AccentNeon = accent.TriangleCount > 0 ? accent.ToMesh("SkyAccent_" + variant) : null,
                HalfW = hw0,
                HalfD = hd0,
                TotalH = roofTop
            };
        }

        static void AddIrregularWindowsForBox(SceneryMeshBuilder warmB, SceneryMeshBuilder coolB,
                                              float centerX, float halfW, float halfD,
                                              float minY, float maxY, float stepX, float stepY,
                                              int seed, bool isFar)
        {
            if (maxY - minY < 1.6f) return;
            int rows = Mathf.Max(1, Mathf.FloorToInt((maxY - minY) / stepY));
            int colsX = Mathf.Max(2, Mathf.FloorToInt((halfW * 2f - 1.2f) / stepX));
            int colsZ = Mathf.Max(2, Mathf.FloorToInt((halfD * 2f - 1.2f) / stepX));

            float padX = 0.65f;
            float spanX = (halfW * 2f - padX * 2f) / colsX;
            float spanZ = (halfD * 2f - padX * 2f) / colsZ;
            float winW_X = spanX * (isFar ? 0.64f : 0.56f);
            float winW_Z = spanZ * (isFar ? 0.64f : 0.56f);
            float winH   = stepY * (isFar ? 0.52f : 0.46f);
            const float outPush = 0.08f;

            // Hash each floor with an office-activity density so some floors are busy, some dark,
            // and individual rooms flick on/off irregularly (NEVER uniform horizontal bands!).
            for (int r = 0; r < rows; r++)
            {
                float floorAct = SceneryNoise.Hash(r, seed, 19);
                if (floorAct < 0.18f) continue; // occasional dark mechanical/empty floor
                float y0 = minY + r * stepY + (stepY - winH) * 0.45f;
                float y1 = y0 + winH;
                bool floorWarmBias = SceneryNoise.Hash(r, seed, 43) > 0.46f;

                // Front (+Z) and Back (-Z) facades
                for (int face = 0; face < 2; face++)
                {
                    float zPos = face == 0 ? (halfD + outPush) : -(halfD + outPush);
                    Vector3 nrm = face == 0 ? Vector3.forward : Vector3.back;
                    for (int c = 0; c < colsX; c++)
                    {
                        float hLit = SceneryNoise.Hash(c + face * 37, r * 13, seed + 71);
                        float thresh = Mathf.Lerp(0.68f, 0.36f, floorAct);
                        if (hLit < thresh) continue;

                        // Occasional double-wide lit corner suite for organic variation.
                        float cx = centerX - halfW + padX + (c + 0.5f) * spanX;
                        float x0 = cx - winW_X * 0.5f;
                        float x1 = cx + winW_X * 0.5f;

                        bool isWarm = (SceneryNoise.Hash(c, r, seed + 109 + face * 17) > (floorWarmBias ? 0.28f : 0.72f));
                        SceneryMeshBuilder target = isWarm ? warmB : coolB;

                        if (face == 0)
                            AddOutwardFaceQuad(target, new Vector3(x0, y0, zPos), new Vector3(x1, y0, zPos),
                                new Vector3(x1, y1, zPos), new Vector3(x0, y1, zPos), nrm, Color.white);
                        else
                            AddOutwardFaceQuad(target, new Vector3(x1, y0, zPos), new Vector3(x0, y0, zPos),
                                new Vector3(x0, y1, zPos), new Vector3(x1, y1, zPos), nrm, Color.white);
                    }
                }

                // Right (+X) and Left (-X) facades
                for (int face = 0; face < 2; face++)
                {
                    float xPos = centerX + (face == 0 ? (halfW + outPush) : -(halfW + outPush));
                    Vector3 nrm = face == 0 ? Vector3.right : Vector3.left;
                    for (int c = 0; c < colsZ; c++)
                    {
                        float hLit = SceneryNoise.Hash(c + face * 53, r * 19, seed + 193);
                        float thresh = Mathf.Lerp(0.68f, 0.36f, floorAct);
                        if (hLit < thresh) continue;

                        float cz = -halfD + padX + (c + 0.5f) * spanZ;
                        float z0 = cz - winW_Z * 0.5f;
                        float z1 = cz + winW_Z * 0.5f;

                        bool isWarm = (SceneryNoise.Hash(c, r, seed + 227 + face * 29) > (floorWarmBias ? 0.28f : 0.72f));
                        SceneryMeshBuilder target = isWarm ? warmB : coolB;

                        if (face == 0)
                            AddOutwardFaceQuad(target, new Vector3(xPos, y0, z1), new Vector3(xPos, y0, z0),
                                new Vector3(xPos, y1, z0), new Vector3(xPos, y1, z1), nrm, Color.white);
                        else
                            AddOutwardFaceQuad(target, new Vector3(xPos, y0, z0), new Vector3(xPos, y0, z1),
                                new Vector3(xPos, y1, z1), new Vector3(xPos, y1, z0), nrm, Color.white);
                    }
                }
            }
        }

        static void AddNeonRimLoop(SceneryMeshBuilder b, float cx, float y, float hw, float hd, float halfThick)
        {
            GreenWorldMeshes.AddAxisBox(b, cx - hw, cx + hw, y - halfThick, y + halfThick, hd - halfThick, hd + halfThick, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(b, cx - hw, cx + hw, y - halfThick, y + halfThick, -hd - halfThick, -hd + halfThick, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(b, cx + hw - halfThick, cx + hw + halfThick, y - halfThick, y + halfThick, -hd, hd, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(b, cx - hw - halfThick, cx - hw + halfThick, y - halfThick, y + halfThick, -hd, hd, Color.white, Color.white, Color.white, true);
        }

        static void AddRooftopWaterTank(SceneryMeshBuilder b, Vector3 basePos, float scale)
        {
            Color legDark   = new Color(0.14f, 0.16f, 0.22f);
            Color legLight  = new Color(0.24f, 0.27f, 0.35f);
            Color barrelBot = new Color(0.28f, 0.21f, 0.17f);
            Color barrelTop = new Color(0.39f, 0.30f, 0.23f);
            Color bandCol   = new Color(0.18f, 0.20f, 0.26f);
            Color roofCol   = new Color(0.22f, 0.25f, 0.32f);

            float legH = 2.0f * scale;
            float r = 1.15f * scale;
            float tankH = 2.55f * scale;

            // Four slightly splayed steel trestle legs + cross-braces.
            for (int k = 0; k < 4; k++)
            {
                float ang = (k * 0.5f + 0.25f) * Mathf.PI;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 foot = basePos + dir * (r * 0.96f);
                Vector3 head = basePos + Vector3.up * legH + dir * (r * 0.72f);
                GreenWorldMeshes.AddOrientedBeam(b, foot, head, 0.10f * scale, 0.10f * scale, legDark, legLight, Vector3.up);
            }

            // Wooden stave cylinder tank with two dark iron tension hoops + conical metal roof cap.
            Vector3 cylBot = basePos + Vector3.up * legH;
            Vector3 cylTop = cylBot + Vector3.up * tankH;
            FoliageMeshes.AddCylinder(b, cylBot, cylTop, r, r * 0.97f, 8, barrelBot, barrelTop, false, true);
            FoliageMeshes.AddCylinder(b, cylBot + Vector3.up * (tankH * 0.28f), cylBot + Vector3.up * (tankH * 0.36f),
                r * 1.03f, r * 1.03f, 8, bandCol, bandCol, false, false);
            FoliageMeshes.AddCylinder(b, cylBot + Vector3.up * (tankH * 0.70f), cylBot + Vector3.up * (tankH * 0.78f),
                r * 1.01f, r * 1.01f, 8, bandCol, bandCol, false, false);
            FoliageMeshes.AddCylinder(b, cylTop, cylTop + Vector3.up * (1.05f * scale),
                r * 1.12f, 0.08f * scale, 8, roofCol, legLight, true, false);
        }

        static void AddRooftopAntenna(SceneryMeshBuilder b, SceneryMeshBuilder glowB, Vector3 basePos, float height)
        {
            Color steelDark = new Color(0.16f, 0.19f, 0.26f);
            Color steelTop  = new Color(0.32f, 0.36f, 0.44f);

            // Tapered tubular radio tower + 3 angled base guy-struts + 2 horizontal dipole cross-arms.
            Vector3 topPos = basePos + Vector3.up * height;
            FoliageMeshes.AddCylinder(b, basePos, topPos, 0.24f, 0.06f, 5, steelDark, steelTop, true, false);
            for (int g = 0; g < 3; g++)
            {
                float ga = g * (Mathf.PI * 2f / 3f);
                Vector3 foot = basePos + new Vector3(Mathf.Cos(ga) * 1.35f, 0f, Mathf.Sin(ga) * 1.35f);
                GreenWorldMeshes.AddOrientedBeam(b, foot, basePos + Vector3.up * (height * 0.38f),
                    0.07f, 0.07f, steelDark, steelTop, Vector3.up);
            }
            for (int c = 0; c < 2; c++)
            {
                float cy = height * (0.58f + c * 0.22f);
                float arm = 1.45f - c * 0.45f;
                Vector3 cp = basePos + Vector3.up * cy;
                GreenWorldMeshes.AddOrientedBeam(b, cp - Vector3.right * arm, cp + Vector3.right * arm,
                    0.06f, 0.06f, steelDark, steelTop, Vector3.up);
            }

            // Glowing aircraft warning beacon bulb at spire tip!
            GreenWorldMeshes.AddAxisBox(glowB, topPos.x - 0.24f, topPos.x + 0.24f,
                topPos.y - 0.12f, topPos.y + 0.42f, topPos.z - 0.24f, topPos.z + 0.24f,
                Color.white, Color.white, Color.white, true);
        }

        // -------------------------------------------------------------------------------------
        //  1B. Neon Tube Signs — SHAPES ONLY (Arrows, Circles, Waves, Stars, Diamonds — NO TEXT!)
        // -------------------------------------------------------------------------------------

        static NeonSignSet BuildNeonShapeSign(int variant)
        {
            var frame = new SceneryMeshBuilder();
            var glowA = new SceneryMeshBuilder();
            var glowB = new SceneryMeshBuilder();

            Color metalDark  = new Color(0.11f, 0.12f, 0.18f);
            Color metalMid   = new Color(0.18f, 0.20f, 0.28f);
            Color panelDark  = new Color(0.06f, 0.07f, 0.12f);

            float signW = (variant == 0 || variant == 2) ? 5.6f : 4.2f;
            float signH = (variant == 0 || variant == 2) ? 2.8f : 4.0f;
            float hw = signW * 0.5f;
            float hh = signH * 0.5f;
            float centerY = 4.6f + hh;

            // Sturdy steel mounting post + dark thin backing plate (zero letters or numbers!).
            FoliageMeshes.AddCylinder(frame, new Vector3(0f, -0.3f, 0f), new Vector3(0f, centerY - hh + 0.2f, 0f),
                0.24f, 0.20f, 6, metalDark, metalMid, false, false);
            GreenWorldMeshes.AddAxisBox(frame, -hw - 0.18f, hw + 0.18f, centerY - hh - 0.18f, centerY + hh + 0.18f,
                -0.16f, 0.16f, metalDark, metalMid, metalMid, true);
            GreenWorldMeshes.AddAxisBox(frame, -hw + 0.04f, hw - 0.04f, centerY - hh + 0.04f, centerY + hh - 0.04f,
                -0.19f, 0.19f, panelDark, panelDark, panelDark, true);

            // Place the glowing 3D neon tubes cleanly on BOTH front (+Z) and back (-Z) faces!
            for (int side = -1; side <= 1; side += 2)
            {
                float zTube = side * 0.27f;
                const float rTube = 0.10f;

                if (variant == 0)
                {
                    // SHAPE 0: Triple Glowing Chevron Arrows (>>>) inside glowing border rail!
                    AddTubeSegment(glowB, new Vector3(-hw, centerY + hh, zTube), new Vector3(hw, centerY + hh, zTube), rTube * 0.85f);
                    AddTubeSegment(glowB, new Vector3(-hw, centerY - hh, zTube), new Vector3(hw, centerY - hh, zTube), rTube * 0.85f);
                    for (int k = -1; k <= 1; k++)
                    {
                        float cx = k * 1.48f;
                        Vector3 tip = new Vector3(cx + 0.55f, centerY, zTube);
                        Vector3 top = new Vector3(cx - 0.45f, centerY + hh * 0.68f, zTube);
                        Vector3 bot = new Vector3(cx - 0.45f, centerY - hh * 0.68f, zTube);
                        AddTubeSegment(glowA, top, tip, rTube * 1.15f);
                        AddTubeSegment(glowA, bot, tip, rTube * 1.15f);
                    }
                }
                else if (variant == 1)
                {
                    // SHAPE 1: Concentric Neon Circles (3 nested glowing rings + outer glow dots)
                    AddNeonPolygonRing(glowA, new Vector3(0f, centerY, zTube), hh * 0.84f, 12, rTube * 1.05f, 0f);
                    AddNeonPolygonRing(glowB, new Vector3(0f, centerY, zTube), hh * 0.54f, 10, rTube * 1.00f, 0.2f);
                    AddNeonPolygonRing(glowA, new Vector3(0f, centerY, zTube), hh * 0.24f, 8,  rTube * 0.95f, 0f);
                }
                else if (variant == 2)
                {
                    // SHAPE 2: Twin Parallel Sinusoidal Neon Waves!
                    const int segs = 10;
                    for (int w = 0; w < 2; w++)
                    {
                        SceneryMeshBuilder wb = (w == 0) ? glowA : glowB;
                        float yShift = (w == 0) ? 0.42f : -0.42f;
                        for (int s = 0; s < segs; s++)
                        {
                            float u0 = s / (float)segs;
                            float u1 = (s + 1) / (float)segs;
                            float x0 = Mathf.Lerp(-hw + 0.38f, hw - 0.38f, u0);
                            float x1 = Mathf.Lerp(-hw + 0.38f, hw - 0.38f, u1);
                            float wy0 = centerY + yShift + Mathf.Sin(u0 * Mathf.PI * 3.0f) * 0.62f;
                            float wy1 = centerY + yShift + Mathf.Sin(u1 * Mathf.PI * 3.0f) * 0.62f;
                            AddTubeSegment(wb, new Vector3(x0, wy0, zTube), new Vector3(x1, wy1, zTube), rTube * 1.10f);
                        }
                    }
                }
                else if (variant == 3)
                {
                    // SHAPE 3: 5-Pointed Geometric Star inside an octagonal halo!
                    AddNeonPolygonRing(glowB, new Vector3(0f, centerY, zTube), hh * 0.88f, 8, rTube * 0.85f, Mathf.PI * 0.125f);
                    const int pts = 10;
                    float outerR = hh * 0.72f;
                    float innerR = hh * 0.30f;
                    for (int s = 0; s < pts; s++)
                    {
                        float a0 = Mathf.PI * 0.5f + (s / (float)pts) * Mathf.PI * 2f;
                        float a1 = Mathf.PI * 0.5f + ((s + 1) / (float)pts) * Mathf.PI * 2f;
                        float r0 = (s & 1) == 0 ? outerR : innerR;
                        float r1 = ((s + 1) & 1) == 0 ? outerR : innerR;
                        Vector3 p0 = new Vector3(Mathf.Cos(a0) * r0, centerY + Mathf.Sin(a0) * r0, zTube);
                        Vector3 p1 = new Vector3(Mathf.Cos(a1) * r1, centerY + Mathf.Sin(a1) * r1, zTube);
                        AddTubeSegment(glowA, p0, p1, rTube * 1.05f);
                    }
                }
                else
                {
                    // SHAPE 4: Nested Geometric Diamonds + flanking speed-bars!
                    AddNeonPolygonRing(glowA, new Vector3(0f, centerY, zTube), hh * 0.82f, 4, rTube * 1.10f, 0f);
                    AddNeonPolygonRing(glowB, new Vector3(0f, centerY, zTube), hh * 0.48f, 4, rTube * 1.00f, 0f);
                    AddTubeSegment(glowB, new Vector3(-hw + 0.32f, centerY + 0.45f, zTube), new Vector3(-hw + 0.95f, centerY + 0.45f, zTube), rTube);
                    AddTubeSegment(glowB, new Vector3(-hw + 0.32f, centerY - 0.45f, zTube), new Vector3(-hw + 0.95f, centerY - 0.45f, zTube), rTube);
                    AddTubeSegment(glowB, new Vector3(hw - 0.95f, centerY + 0.45f, zTube), new Vector3(hw - 0.32f, centerY + 0.45f, zTube), rTube);
                    AddTubeSegment(glowB, new Vector3(hw - 0.95f, centerY - 0.45f, zTube), new Vector3(hw - 0.32f, centerY - 0.45f, zTube), rTube);
                }
            }

            return new NeonSignSet
            {
                Frame = frame.ToMesh("NeonSignFrame_" + variant),
                GlowA = glowA.ToMesh("NeonSignGlowA_" + variant),
                GlowB = glowB.ToMesh("NeonSignGlowB_" + variant),
                HalfW = hw + 0.25f,
                Height = centerY + hh + 0.25f
            };
        }

        static void AddNeonPolygonRing(SceneryMeshBuilder b, Vector3 center, float radius, int sides, float tubeR, float phaseRad)
        {
            for (int s = 0; s < sides; s++)
            {
                float a0 = phaseRad + (s / (float)sides) * Mathf.PI * 2f;
                float a1 = phaseRad + ((s + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, 0f);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, 0f);
                AddTubeSegment(b, p0, p1, tubeR);
            }
        }

        static void AddTubeSegment(SceneryMeshBuilder b, Vector3 a, Vector3 end, float halfThick)
        {
            GreenWorldMeshes.AddOrientedBeam(b, a, end, halfThick, halfThick, Color.white, Color.white, Vector3.forward);
        }

        // -------------------------------------------------------------------------------------
        //  1C. Billboards with Abstract Colour Blocks (ZERO text, ZERO letters, ZERO numbers!)
        // -------------------------------------------------------------------------------------

        static BillboardSet BuildAbstractBillboard(int variant)
        {
            var body = new SceneryMeshBuilder();
            var glowBorder = new SceneryMeshBuilder();

            Color steelDark  = new Color(0.11f, 0.13f, 0.19f);
            Color steelMid   = new Color(0.20f, 0.23f, 0.31f);
            Color frameDark  = new Color(0.08f, 0.09f, 0.14f);

            float boardW = 9.4f;
            float boardH = 4.6f;
            float hw = boardW * 0.5f;
            float botY = 4.8f;
            float topY = botY + boardH;

            // Twin sturdy steel H-pylons + horizontal catwalk service bar + rear brace struts.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw * 0.58f);
                GreenWorldMeshes.AddAxisBox(body, px - 0.32f, px + 0.32f, -0.4f, botY + 0.4f, -0.32f, 0.32f, steelDark, steelMid, steelMid);
                GreenWorldMeshes.AddOrientedBeam(body, new Vector3(px, botY - 1.2f, 0f), new Vector3(px, topY - 0.5f, -0.55f),
                    0.12f, 0.12f, steelDark, steelMid, Vector3.up);
            }
            // Service catwalk ledge along bottom front of billboard.
            GreenWorldMeshes.AddAxisBox(body, -hw - 0.2f, hw + 0.2f, botY - 0.28f, botY - 0.04f, 0.25f, 1.05f, steelDark, steelMid, steelMid, true);

            // Outer steel casing box.
            GreenWorldMeshes.AddAxisBox(body, -hw - 0.26f, hw + 0.26f, botY - 0.26f, topY + 0.26f, -0.34f, 0.28f, frameDark, steelMid, steelMid, true);

            // Bold abstract geometric colour blocks on BOTH front (+Z) and back (-Z) faces!
            Color cCyan   = new Color(0.10f, 0.88f, 0.96f);
            Color cPink   = new Color(0.98f, 0.20f, 0.64f);
            Color cViolet = new Color(0.56f, 0.24f, 0.96f);
            Color cGold   = new Color(0.99f, 0.78f, 0.18f);
            Color cNavy   = new Color(0.08f, 0.11f, 0.26f);
            Color cMint   = new Color(0.16f, 0.90f, 0.68f);

            Color[] pal = variant == 0
                ? new[] { cNavy, cCyan, cPink, cGold, cViolet }
                : (variant == 1
                    ? new[] { cNavy, cPink, cGold, cCyan, cMint }
                    : (variant == 2
                        ? new[] { cNavy, cViolet, cMint, cPink, cGold }
                        : new[] { cNavy, cGold, cCyan, cViolet, cPink }));

            for (int side = -1; side <= 1; side += 2)
            {
                float zf = side * 0.31f;
                float zOut = side * 0.35f;
                Vector3 nrm = side > 0 ? Vector3.forward : Vector3.back;

                // Full navy background canvas.
                AddBillboardRect(body, -hw, hw, botY, topY, zf, nrm, pal[0]);

                if (variant == 0)
                {
                    // Abstract horizontal synthwave stripes + bold colour squares.
                    AddBillboardRect(body, -hw + 0.25f, -0.8f, botY + 0.25f, topY - 0.25f, zOut, nrm, pal[1]);
                    AddBillboardRect(body, -0.5f, 2.2f, botY + 1.85f, topY - 0.25f, zOut, nrm, pal[2]);
                    AddBillboardRect(body, -0.5f, 2.2f, botY + 0.25f, botY + 1.55f, zOut, nrm, pal[3]);
                    AddBillboardRect(body, 2.5f, hw - 0.25f, botY + 0.25f, topY - 0.25f, zOut, nrm, pal[4]);
                }
                else if (variant == 1)
                {
                    // Stepped retro-sunset horizontal gradient bars + geometric octagon sun disc.
                    for (int bar = 0; bar < 4; bar++)
                    {
                        float by0 = botY + 0.25f + bar * 1.04f;
                        float by1 = by0 + 0.82f;
                        AddBillboardRect(body, -hw + 0.25f, hw - 0.25f, by0, by1, zOut, nrm, pal[1 + bar]);
                    }
                    AddBillboardDisc(body, new Vector3(-1.4f, botY + boardH * 0.54f, zOut + side * 0.03f), 1.45f, 8, nrm, cGold);
                }
                else if (variant == 2)
                {
                    // Mondrian-style stepped abstract colour blocks.
                    AddBillboardRect(body, -hw + 0.25f, -1.6f, botY + 2.1f, topY - 0.25f, zOut, nrm, pal[1]);
                    AddBillboardRect(body, -hw + 0.25f, -1.6f, botY + 0.25f, botY + 1.8f, zOut, nrm, pal[2]);
                    AddBillboardRect(body, -1.3f, 1.8f, botY + 0.25f, topY - 0.25f, zOut, nrm, pal[3]);
                    AddBillboardRect(body, 2.1f, hw - 0.25f, botY + 1.5f, topY - 0.25f, zOut, nrm, pal[4]);
                    AddBillboardRect(body, 2.1f, hw - 0.25f, botY + 0.25f, botY + 1.2f, zOut, nrm, pal[2]);
                }
                else
                {
                    // Bold vertical colour-field columns + twin abstract circles.
                    float colW = (boardW - 0.8f) / 4f;
                    for (int c = 0; c < 4; c++)
                    {
                        float cx0 = -hw + 0.4f + c * colW + 0.12f;
                        float cx1 = cx0 + colW - 0.24f;
                        AddBillboardRect(body, cx0, cx1, botY + 0.28f, topY - 0.28f, zOut, nrm, pal[1 + c]);
                    }
                    AddBillboardDisc(body, new Vector3(0f, botY + boardH * 0.5f, zOut + side * 0.03f), 1.32f, 8, nrm, pal[0]);
                    AddBillboardDisc(body, new Vector3(0f, botY + boardH * 0.5f, zOut + side * 0.06f), 0.72f, 8, nrm, cCyan);
                }
            }

            // Crisp glowing outer neon border frame around the billboard bezel.
            float bT = 0.14f;
            GreenWorldMeshes.AddAxisBox(glowBorder, -hw - 0.30f, hw + 0.30f, topY + 0.18f, topY + 0.18f + bT * 2f, -0.36f, 0.36f, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(glowBorder, -hw - 0.30f, hw + 0.30f, botY - 0.18f - bT * 2f, botY - 0.18f, -0.36f, 0.36f, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(glowBorder, -hw - 0.30f - bT, -hw - 0.18f, botY - 0.24f, topY + 0.24f, -0.36f, 0.36f, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(glowBorder, hw + 0.18f, hw + 0.30f + bT, botY - 0.24f, topY + 0.24f, -0.36f, 0.36f, Color.white, Color.white, Color.white, true);

            return new BillboardSet
            {
                Body = body.ToMesh("AbstractBillboardBody_" + variant),
                GlowBorder = glowBorder.ToMesh("AbstractBillboardGlow_" + variant),
                HalfW = hw + 0.35f,
                Height = topY + 0.45f
            };
        }

        static void AddBillboardRect(SceneryMeshBuilder b, float x0, float x1, float y0, float y1,
                                     float z, Vector3 nrm, Color col)
        {
            if (nrm.z >= 0f)
                AddOutwardFaceQuad(b, new Vector3(x0, y0, z), new Vector3(x1, y0, z),
                    new Vector3(x1, y1, z), new Vector3(x0, y1, z), nrm, col);
            else
                AddOutwardFaceQuad(b, new Vector3(x1, y0, z), new Vector3(x0, y0, z),
                    new Vector3(x0, y1, z), new Vector3(x1, y1, z), nrm, col);
        }

        static void AddBillboardDisc(SceneryMeshBuilder b, Vector3 center, float r, int segs, Vector3 nrm, Color col)
        {
            for (int s = 0; s < segs; s++)
            {
                float a0 = (s / (float)segs) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)segs) * Mathf.PI * 2f;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0f);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0f);
                Vector3 testN = Vector3.Cross(p0 - center, p1 - center);
                if (Vector3.Dot(testN, nrm) >= 0f)
                    b.AddFlatTriangle(center, p0, p1, col, col, col, normalUpBias: 0.15f);
                else
                    b.AddFlatTriangle(center, p1, p0, col, col, col, normalUpBias: 0.15f);
            }
        }

        // -------------------------------------------------------------------------------------
        //  1D. Street Lamp, Parked Cars, Monorail Train & Urban Verge Props
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildStreetLamp()
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color poleDark = new Color(0.11f, 0.13f, 0.19f);
            Color poleMid  = new Color(0.22f, 0.25f, 0.34f);
            Color hoodCol  = new Color(0.16f, 0.19f, 0.27f);

            // Base plinth, tapered octagonal column, arched gooseneck arm (+Z points toward track!).
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -0.25f, 0f), new Vector3(0f, 0.85f, 0f), 0.32f, 0.22f, 6, poleDark, poleMid, true, false);
            FoliageMeshes.AddCylinder(body, new Vector3(0f, 0.80f, 0f), new Vector3(0f, 5.75f, 0f), 0.18f, 0.11f, 6, poleDark, poleMid, true, false);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 5.65f, 0f), new Vector3(0f, 6.28f, 1.05f), 0.09f, 0.09f, poleDark, poleMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 6.26f, 1.00f), new Vector3(0f, 6.18f, 1.95f), 0.09f, 0.08f, poleDark, poleMid, Vector3.up);
            // Diagonal under-brace.
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 5.10f, 0f), new Vector3(0f, 6.08f, 0.90f), 0.05f, 0.05f, poleDark, poleMid, Vector3.up);

            // Sleek luminaire hood + glowing diffuser lens underneath.
            GreenWorldMeshes.AddAxisBox(body, -0.34f, 0.34f, 6.04f, 6.28f, 1.48f, 2.32f, poleDark, hoodCol, poleMid, true);
            GreenWorldMeshes.AddAxisBox(glow, -0.28f, 0.28f, 5.88f, 6.08f, 1.54f, 2.26f, Color.white, Color.white, Color.white, true);

            return new PairedMesh
            {
                Body = body.ToMesh("NeonStreetLampBody"),
                Glow = glow.ToMesh("NeonStreetLampGlow")
            };
        }

        static ParkedCarSet BuildParkedCar(int variant)
        {
            var body = new SceneryMeshBuilder();
            var head = new SceneryMeshBuilder();
            var tail = new SceneryMeshBuilder();

            Color[] paintCols =
            {
                new Color(0.12f, 0.42f, 0.56f), // cyber teal-blue coupe
                new Color(0.62f, 0.18f, 0.42f), // retro magenta-plum hatchback
                new Color(0.32f, 0.36f, 0.46f)  // metallic graphite cyber-sedan
            };
            Color paint    = paintCols[variant % paintCols.Length];
            Color paintTop = Palette.Lighter(paint, 0.18f);
            Color paintBot = Palette.Darker(paint, 0.28f);
            Color glass    = new Color(0.08f, 0.12f, 0.20f);
            Color bumper   = new Color(0.11f, 0.12f, 0.16f);
            Color tire     = new Color(0.07f, 0.08f, 0.10f);
            Color rim      = new Color(0.54f, 0.58f, 0.66f);

            float len = variant == 1 ? 3.8f : 4.4f;
            float wid = 1.92f;
            float hl = len * 0.5f;
            float hw = wid * 0.5f;
            float deckY = variant == 1 ? 0.96f : 0.84f;
            float roofY = variant == 1 ? 1.66f : 1.42f;

            // Lower chassis body + bumpers.
            GreenWorldMeshes.AddAxisBox(body, -hw, hw, 0.32f, deckY, -hl, hl, paintBot, paint, paintTop, true);
            GreenWorldMeshes.AddAxisBox(body, -(hw + 0.04f), hw + 0.04f, 0.24f, 0.48f, hl - 0.18f, hl + 0.08f, bumper, bumper, bumper, true);
            GreenWorldMeshes.AddAxisBox(body, -(hw + 0.04f), hw + 0.04f, 0.24f, 0.48f, -(hl + 0.08f), -(hl - 0.18f), bumper, bumper, bumper, true);

            // Sloped upper cabin greenhouse (crafted tapered trapezoid roof).
            float cabF = variant == 1 ? hl * 0.55f : hl * 0.36f;
            float cabB = variant == 1 ? -hl * 0.78f : -hl * 0.56f;
            float cabW = hw * 0.84f;
            float roofW = cabW * 0.84f;
            float roofF = cabF - 0.42f;
            float roofB = cabB + (variant == 1 ? 0.18f : 0.38f);

            Vector3 b00 = new Vector3(-cabW, deckY, cabB);
            Vector3 b10 = new Vector3( cabW, deckY, cabB);
            Vector3 b11 = new Vector3( cabW, deckY, cabF);
            Vector3 b01 = new Vector3(-cabW, deckY, cabF);

            Vector3 t00 = new Vector3(-roofW, roofY, roofB);
            Vector3 t10 = new Vector3( roofW, roofY, roofB);
            Vector3 t11 = new Vector3( roofW, roofY, roofF);
            Vector3 t01 = new Vector3(-roofW, roofY, roofF);

            AddOutwardFaceQuad(body, t00, t01, t11, t10, Vector3.up,      paintTop); // roof (+Y)
            AddOutwardFaceQuad(body, b01, b11, t11, t01, Vector3.forward, glass);    // windshield (+Z)
            AddOutwardFaceQuad(body, b10, b00, t00, t10, Vector3.back,    glass);    // rear glass (-Z)
            AddOutwardFaceQuad(body, b11, b10, t10, t11, Vector3.right,   glass);    // right window (+X)
            AddOutwardFaceQuad(body, b00, b01, t01, t00, Vector3.left,    glass);    // left window (-X)

            // Four chunky wheels with alloy hubcaps.
            float[] wz = { -hl * 0.58f, hl * 0.58f };
            for (int iz = 0; iz < 2; iz++)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Vector3 inner = new Vector3(sx * (hw - 0.16f), 0.38f, wz[iz]);
                    Vector3 outer = new Vector3(sx * (hw + 0.10f), 0.38f, wz[iz]);
                    FoliageMeshes.AddCylinder(body, inner, outer, 0.38f, 0.38f, 8, tire, tire, true, true);
                    Vector3 hubIn = new Vector3(sx * (hw + 0.09f), 0.38f, wz[iz]);
                    Vector3 hubOut = new Vector3(sx * (hw + 0.13f), 0.38f, wz[iz]);
                    FoliageMeshes.AddCylinder(body, hubIn, hubOut, 0.20f, 0.20f, 6, rim, rim, true, false);
                }
            }

            // Crisp twin glowing headlights (+Z) & full-width retro cyber taillight bar (-Z).
            GreenWorldMeshes.AddAxisBox(head, -hw + 0.14f, -hw + 0.52f, 0.54f, 0.74f, hl - 0.02f, hl + 0.07f, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(head,  hw - 0.52f,  hw - 0.14f, 0.54f, 0.74f, hl - 0.02f, hl + 0.07f, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(tail, -hw + 0.16f,  hw - 0.16f, 0.58f, 0.74f, -(hl + 0.07f), -(hl - 0.02f), Color.white, Color.white, Color.white, true);

            return new ParkedCarSet
            {
                Body = body.ToMesh("ParkedCarBody_" + variant),
                Headlights = head.ToMesh("ParkedCarHead_" + variant),
                Taillights = tail.ToMesh("ParkedCarTail_" + variant)
            };
        }

        static PairedMesh BuildMonorailTrain()
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color hullDark  = new Color(0.14f, 0.17f, 0.24f);
            Color hullMid   = new Color(0.28f, 0.32f, 0.42f);
            Color hullLight = new Color(0.46f, 0.51f, 0.62f);
            Color skirtCol  = new Color(0.10f, 0.12f, 0.17f);

            // Sleek 3-car articulated futuristic monorail straddling the elevated concrete beam (+Z forward).
            const float carLen = 9.2f;
            const float gap = 0.7f;
            const float hw = 1.65f;
            for (int c = -1; c <= 1; c++)
            {
                float cz = c * (carLen + gap);
                float z0 = cz - carLen * 0.5f;
                float z1 = cz + carLen * 0.5f;

                // Lower straddle skirt gripping the beam + streamlined body shell + roof fin.
                GreenWorldMeshes.AddAxisBox(body, -hw * 0.92f, hw * 0.92f, -0.35f, 0.65f, z0 + 0.2f, z1 - 0.2f, skirtCol, hullDark, hullDark, true);
                GreenWorldMeshes.AddAxisBox(body, -hw, hw, 0.62f, 2.72f, z0, z1, hullDark, hullMid, hullLight, true);
                GreenWorldMeshes.AddAxisBox(body, -hw * 0.76f, hw * 0.76f, 2.70f, 3.02f, z0 + 0.4f, z1 - 0.4f, hullMid, hullLight, hullLight);

                // Tapered aerodynamic nose cones on front (+1) and rear (-1) cars!
                if (c == 1)
                {
                    GreenWorldMeshes.AddAxisBox(body, -hw * 0.84f, hw * 0.84f, 0.68f, 2.18f, z1, z1 + 1.55f, hullDark, hullMid, hullLight, true);
                    GreenWorldMeshes.AddAxisBox(glow, -hw * 0.76f, hw * 0.76f, 1.38f, 1.86f, z1 + 1.48f, z1 + 1.64f, Color.white, Color.white, Color.white, true);
                }
                else if (c == -1)
                {
                    GreenWorldMeshes.AddAxisBox(body, -hw * 0.84f, hw * 0.84f, 0.68f, 2.18f, z0 - 1.55f, z0, hullDark, hullMid, hullLight, true);
                    GreenWorldMeshes.AddAxisBox(glow, -hw * 0.76f, hw * 0.76f, 1.38f, 1.86f, z0 - 1.64f, z0 - 1.48f, Color.white, Color.white, Color.white, true);
                }

                // Continuous glowing cyan passenger window ribbon along BOTH sides of every car!
                GreenWorldMeshes.AddAxisBox(glow, hw - 0.02f, hw + 0.08f, 1.44f, 2.28f, z0 + 0.65f, z1 - 0.65f, Color.white, Color.white, Color.white, true);
                GreenWorldMeshes.AddAxisBox(glow, -(hw + 0.08f), -(hw - 0.02f), 1.44f, 2.28f, z0 + 0.65f, z1 - 0.65f, Color.white, Color.white, Color.white, true);
            }

            return new PairedMesh
            {
                Body = body.ToMesh("MonorailTrainBody"),
                Glow = glow.ToMesh("MonorailTrainGlow")
            };
        }

        static Mesh BuildUrbanVergeProp(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color concDark = new Color(0.14f, 0.16f, 0.22f);
            Color concTop  = new Color(0.26f, 0.29f, 0.37f);
            Color steelCol = new Color(0.20f, 0.24f, 0.32f);
            Color accent   = variant == 0 ? new Color(0.12f, 0.64f, 0.72f) : new Color(0.76f, 0.22f, 0.54f);

            if (variant == 0)
            {
                // Urban utility transformer box with angled vent louvers & teal trim stripe.
                GreenWorldMeshes.AddAxisBox(b, -0.78f, 0.78f, -0.15f, 1.45f, -0.52f, 0.52f, concDark, steelCol, concTop);
                GreenWorldMeshes.AddAxisBox(b, -0.82f, 0.82f, 1.12f, 1.28f, -0.56f, 0.56f, accent, accent, accent);
            }
            else if (variant == 1)
            {
                // Concrete sidewalk planter box with soft rounded lumpy stylized dark-teal clipped hedge (never a box!).
                GreenWorldMeshes.AddAxisBox(b, -1.15f, 1.15f, -0.15f, 0.68f, -0.68f, 0.68f, concDark, concTop, concTop);
                Color hDark = new Color(0.06f, 0.22f, 0.24f);
                Color hMid  = new Color(0.13f, 0.42f, 0.40f);
                Color hTop  = new Color(0.22f, 0.56f, 0.50f);
                Vector3 crownC = new Vector3(0f, 0.92f, 0f);
                Vector3 crownR = new Vector3(1.12f, 0.48f, 0.62f);
                // 3 overlapping varied-size smooth UnitOct1 mounds (96 hedge tris + 10 planter = 106 tris <= 220).
                FoliageMeshes.AddSmoothCrownLobe(b, new Vector3( 0.00f, 0.94f, 0.00f), new Vector3(0.62f, 0.44f, 0.54f),
                    highDetail: false, scallopAmp: 0.14f, seed: 94101,
                    crownC, crownR, minY: 0.62f, maxY: 1.40f,
                    swayMinY: 0.66f, swayMaxY: 1.40f, maxSwayWeight: 0.30f, hDark, hMid, hTop);
                FoliageMeshes.AddSmoothCrownLobe(b, new Vector3(-0.56f, 0.88f, 0.02f), new Vector3(0.48f, 0.38f, 0.48f),
                    highDetail: false, scallopAmp: 0.14f, seed: 94157,
                    crownC, crownR, minY: 0.62f, maxY: 1.40f,
                    swayMinY: 0.66f, swayMaxY: 1.40f, maxSwayWeight: 0.30f, hDark, hMid, hTop);
                FoliageMeshes.AddSmoothCrownLobe(b, new Vector3( 0.56f, 0.90f, -0.02f), new Vector3(0.50f, 0.40f, 0.48f),
                    highDetail: false, scallopAmp: 0.14f, seed: 94219,
                    crownC, crownR, minY: 0.62f, maxY: 1.40f,
                    swayMinY: 0.66f, swayMaxY: 1.40f, maxSwayWeight: 0.30f, hDark, hMid, hTop);
            }
            else
            {
                // Sidewalk traffic bollard pair + rooftop-style HVAC exhaust vent cabinet.
                FoliageMeshes.AddCylinder(b, new Vector3(-0.55f, -0.1f, 0f), new Vector3(-0.55f, 0.95f, 0f), 0.16f, 0.15f, 6, concDark, steelCol, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3( 0.55f, -0.1f, 0f), new Vector3( 0.55f, 0.95f, 0f), 0.16f, 0.15f, 6, concDark, steelCol, true, false);
                GreenWorldMeshes.AddAxisBox(b, -0.34f, 0.34f, 0.0f, 0.62f, -0.34f, 0.34f, concDark, accent, concTop);
            }
            return b.ToMesh("UrbanVergeProp_" + variant);
        }

        // =====================================================================================
        //  PART 2: MINE MESHES (Cavern Walls, Hex Crystal Clusters, Carts, Timber, Lanterns, Ore)
        // =====================================================================================

        public static Mesh GetCavernWall(int variant)
        {
            if (_cavernWalls == null)
            {
                _cavernWalls = new Mesh[4];
                for (int i = 0; i < _cavernWalls.Length; i++)
                    _cavernWalls[i] = BuildCavernWall(i);
            }
            return _cavernWalls[Mathf.Abs(variant) % _cavernWalls.Length];
        }

        public static PairedMesh GetCrystalCluster(int variant)
        {
            if (_crystalClusters == null)
            {
                _crystalClusters = new PairedMesh[4];
                for (int i = 0; i < _crystalClusters.Length; i++)
                    _crystalClusters[i] = BuildCrystalCluster(i);
            }
            return _crystalClusters[Mathf.Abs(variant) % _crystalClusters.Length];
        }

        public static Mesh GetSmallCrystalShard(int variant)
        {
            if (_smallCrystalShards == null)
            {
                _smallCrystalShards = new Mesh[2];
                for (int i = 0; i < _smallCrystalShards.Length; i++)
                    _smallCrystalShards[i] = BuildSmallCrystalShard(i);
            }
            return _smallCrystalShards[Mathf.Abs(variant) % _smallCrystalShards.Length];
        }

        public static PairedMesh GetMineCart(int variant)
        {
            if (_mineCarts == null)
            {
                _mineCarts = new PairedMesh[2];
                for (int i = 0; i < _mineCarts.Length; i++)
                    _mineCarts[i] = BuildMineCart(i);
            }
            return _mineCarts[Mathf.Abs(variant) % _mineCarts.Length];
        }

        public static Mesh GetTimberSupport(int variant)
        {
            if (_timberSupports == null)
            {
                _timberSupports = new Mesh[2];
                for (int i = 0; i < _timberSupports.Length; i++)
                    _timberSupports[i] = BuildTimberSupport(i);
            }
            return _timberSupports[Mathf.Abs(variant) % _timberSupports.Length];
        }

        public static Mesh GetScaffoldingTower(int variant)
        {
            if (_scaffoldingTowers == null)
            {
                _scaffoldingTowers = new Mesh[2];
                for (int i = 0; i < _scaffoldingTowers.Length; i++)
                    _scaffoldingTowers[i] = BuildScaffoldingTower(i);
            }
            return _scaffoldingTowers[Mathf.Abs(variant) % _scaffoldingTowers.Length];
        }

        public static PairedMesh GetHangingLantern()
        {
            if (!_lanternBuilt)
            {
                _hangingLantern = BuildHangingLantern();
                _lanternBuilt = true;
            }
            return _hangingLantern;
        }

        public static PairedMesh GetOrePile(int variant)
        {
            if (_orePiles == null)
            {
                _orePiles = new PairedMesh[3];
                for (int i = 0; i < _orePiles.Length; i++)
                    _orePiles[i] = BuildOrePile(i);
            }
            return _orePiles[Mathf.Abs(variant) % _orePiles.Length];
        }

        public static Mesh GetMineVergeProp(int variant)
        {
            if (_mineVergeProps == null)
            {
                _mineVergeProps = new Mesh[3];
                for (int i = 0; i < _mineVergeProps.Length; i++)
                    _mineVergeProps[i] = BuildMineVergeProp(i);
            }
            return _mineVergeProps[Mathf.Abs(variant) % _mineVergeProps.Length];
        }

        // -------------------------------------------------------------------------------------
        //  2A. Stratified Cavern Walls & Rock Pillars
        // -------------------------------------------------------------------------------------

        static Mesh BuildCavernWall(int variant)
        {
            int seed = 8819 + variant * 577;
            var b = new SceneryMeshBuilder();

            const int segs = 11;
            const int rings = 6;
            float baseRx = variant == 0 ? 7.6f : (variant == 1 ? 6.0f : (variant == 2 ? 4.4f : 9.2f));
            float baseRz = variant == 0 ? 5.8f : (variant == 1 ? 4.8f : (variant == 2 ? 4.2f : 6.4f));
            float height = variant == 0 ? 15.5f : (variant == 1 ? 11.8f : (variant == 2 ? 17.5f : 13.0f));

            float[] hFrac = { -0.06f, 0.16f, 0.40f, 0.64f, 0.85f, 1.00f };
            float[] rMul  = variant == 2
                ? new[] { 1.15f, 0.96f, 0.88f, 0.94f, 0.76f, 0.56f }
                : new[] { 1.12f, 0.98f, 0.92f, 0.80f, 0.68f, 0.52f };

            // Dim-but-readable geological strata: deep charcoal slate, cool ironstone, warm copper vein & dusty quartz ledge!
            Color[] stripBot =
            {
                new Color(0.14f, 0.15f, 0.21f),
                new Color(0.21f, 0.22f, 0.30f),
                new Color(0.32f, 0.24f, 0.22f), // warm copper-ore mineral stratum
                new Color(0.20f, 0.23f, 0.32f),
                new Color(0.34f, 0.37f, 0.46f)  // dusty quartz/limestone shelf
            };
            Color[] stripTop =
            {
                new Color(0.20f, 0.21f, 0.28f),
                new Color(0.28f, 0.26f, 0.32f),
                new Color(0.42f, 0.31f, 0.26f),
                new Color(0.29f, 0.32f, 0.42f),
                new Color(0.42f, 0.45f, 0.54f)
            };

            var verts = new Vector3[rings * segs];
            for (int r = 0; r < rings; r++)
            {
                float y = height * hFrac[r];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float crag = 0.78f + 0.42f * SceneryNoise.Value2D(ca * 2.4f + r * 0.7f, sa * 2.4f - r * 0.5f, seed);
                    float rx = baseRx * rMul[r] * crag;
                    float rz = baseRz * rMul[r] * crag;
                    float ledgeY = y + (SceneryNoise.Hash(j, r, seed + 19) - 0.5f) * 0.75f;
                    verts[r * segs + j] = new Vector3(ca * rx, ledgeY, sa * rz);
                }
            }

            int strips = rings - 1;
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    botCols[s * segs + j] = stripBot[s];
                    topCols[s * segs + j] = stripTop[s];
                }
            }

            b.AddStratifiedLoft(verts, rings, segs, botCols, topCols,
                capTop: true, capCenter: new Vector3(0f, height * 1.04f, 0f),
                capCenterCol: new Color(0.44f, 0.47f, 0.56f), capEdgeCol: new Color(0.32f, 0.35f, 0.44f),
                creaseCos: 0.74f);

            // Secondary craggy basal buttress spur so every rock cliff sits anchored naturally.
            Vector3 spurBase = new Vector3(baseRx * 0.62f, -0.4f, baseRz * 0.36f);
            b.AddStoneBlock(spurBase, new Vector3(0.7f, 0f, 0.7f).normalized,
                baseRx * 0.42f, height * 0.34f, baseRz * 0.38f, 0.68f,
                stripBot[1], stripTop[2], stripBot[0]);

            return b.ToMesh("CavernWall_" + variant);
        }

        // -------------------------------------------------------------------------------------
        //  2B. Glowing Crystal Clusters — True 6-Sided Prismatic Hexagonal Quartz Spires!
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildCrystalCluster(int variant)
        {
            int seed = 9311 + variant * 409;
            var rockBase = new SceneryMeshBuilder();
            var glowCrystals = new SceneryMeshBuilder();

            Color rockBot = new Color(0.14f, 0.15f, 0.21f);
            Color rockMid = new Color(0.22f, 0.24f, 0.32f);
            Color rockTop = new Color(0.30f, 0.33f, 0.42f);

            // Rugged dark mineral socket holding the crystal cluster.
            float socketR = variant == 0 ? 2.4f : (variant == 1 ? 1.65f : (variant == 2 ? 1.55f : 1.05f));
            float socketH = variant == 0 ? 1.25f : (variant == 1 ? 0.90f : (variant == 2 ? 0.85f : 0.55f));
            bAddRockSocket(rockBase, socketR, socketH, rockBot, rockMid, rockTop, seed);

            // Prismatic hexagonal spires fanning outward in realistic natural quartz clusters!
            int spireCount = variant == 0 ? 8 : (variant == 1 ? 5 : (variant == 2 ? 4 : 4));
            for (int k = 0; k < spireCount; k++)
            {
                bool isHero = (k == 0);
                float az = (k / (float)Mathf.Max(1, spireCount - 1)) * Mathf.PI * 2f + SceneryNoise.Hash(k, seed, 7) * 0.6f;
                float tiltDeg = isHero
                    ? (4f + SceneryNoise.Hash(k, seed, 13) * 8f)
                    : (16f + SceneryNoise.Hash(k, seed, 19) * 28f);

                float len;
                float rad;
                if (variant == 0)
                {
                    len = isHero ? 5.6f : Mathf.Lerp(2.4f, 4.5f, SceneryNoise.Hash(k, seed, 29));
                    rad = isHero ? 0.72f : Mathf.Lerp(0.36f, 0.58f, SceneryNoise.Hash(k, seed, 37));
                }
                else if (variant == 1)
                {
                    len = isHero ? 3.8f : Mathf.Lerp(1.8f, 3.1f, SceneryNoise.Hash(k, seed, 29));
                    rad = isHero ? 0.52f : Mathf.Lerp(0.28f, 0.44f, SceneryNoise.Hash(k, seed, 37));
                }
                else if (variant == 2)
                {
                    len = isHero ? 5.1f : Mathf.Lerp(2.8f, 4.3f, SceneryNoise.Hash(k, seed, 29));
                    rad = isHero ? 0.44f : Mathf.Lerp(0.26f, 0.38f, SceneryNoise.Hash(k, seed, 37));
                }
                else
                {
                    len = isHero ? 1.85f : Mathf.Lerp(0.95f, 1.55f, SceneryNoise.Hash(k, seed, 29));
                    rad = isHero ? 0.34f : Mathf.Lerp(0.20f, 0.30f, SceneryNoise.Hash(k, seed, 37));
                }

                float tiltRad = tiltDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(
                    Mathf.Cos(az) * Mathf.Sin(tiltRad),
                    Mathf.Cos(tiltRad),
                    Mathf.Sin(az) * Mathf.Sin(tiltRad)).normalized;
                Vector3 rootPt = isHero
                    ? new Vector3(0f, socketH * 0.25f, 0f)
                    : new Vector3(Mathf.Cos(az) * socketR * 0.38f, socketH * 0.22f, Mathf.Sin(az) * socketR * 0.38f);

                AddHexCrystalSpire(glowCrystals, rootPt, dir, len, rad);
            }

            return new PairedMesh
            {
                Body = rockBase.ToMesh("CrystalBase_" + variant),
                Glow = glowCrystals.ToMesh("CrystalSpire_" + variant)
            };
        }

        static Mesh BuildSmallCrystalShard(int variant)
        {
            var b = new SceneryMeshBuilder();
            AddHexCrystalSpire(b, new Vector3(0f, -0.12f, 0f), new Vector3(0.10f, 0.99f, 0.06f).normalized,
                variant == 0 ? 1.45f : 1.05f, variant == 0 ? 0.26f : 0.22f);
            AddHexCrystalSpire(b, new Vector3(0.22f, -0.10f, 0.14f), new Vector3(0.45f, 0.86f, 0.22f).normalized,
                variant == 0 ? 0.98f : 0.72f, variant == 0 ? 0.18f : 0.16f);
            if (variant == 0)
            {
                AddHexCrystalSpire(b, new Vector3(-0.20f, -0.10f, -0.10f), new Vector3(-0.38f, 0.89f, -0.24f).normalized,
                    0.84f, 0.17f);
            }
            return b.ToMesh("SmallCrystalShard_" + variant);
        }

        static void bAddRockSocket(SceneryMeshBuilder b, float r, float h, Color bot, Color mid, Color top, int seed)
        {
            const int segs = 7;
            var botRing = new Vector3[segs];
            var topRing = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * Mathf.PI * 2f;
                float jit = 0.82f + 0.34f * SceneryNoise.Hash(j, seed, 5);
                botRing[j] = new Vector3(Mathf.Cos(a) * r * jit, -0.28f, Mathf.Sin(a) * r * jit);
                topRing[j] = new Vector3(Mathf.Cos(a) * r * 0.68f * jit, h * (0.82f + 0.28f * SceneryNoise.Hash(j, seed, 11)), Mathf.Sin(a) * r * 0.68f * jit);
            }
            Vector3 capCtr = new Vector3(0f, h * 0.95f, 0f);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                // Outward-facing side quad: Cross(top[j]-bot[j], bot[jn]-bot[j])? Let's verify:
                // Angle increases CCW from +X toward +Z: bot[jn] - bot[j] points CCW (-Z at +X).
                // Cross(+Y, -Z) = -X (INWARD). So Cross(bot[jn]-bot[j], top[j]-bot[j]) = Cross(-Z, +Y) = +X (OUTWARD)!
                // Wait: AddFlatQuad(a, b, c, d) computes Cross(b - a, c - a).
                // For (bot[j], top[j], top[jn], bot[jn]): b-a = +Y, c-a = +Y + (-Z). Cross(+Y, -Z) = -X (INWARD)!
                // Let's check FoliageMeshes.AddCylinder! In AddCylinder: right=Cross(up, up?) No: right=Cross(forward, up) = +X; fwd=Cross(+X, +Y) = +Z? Wait: Cross(X, Y) = +Z!
                // Actually let's test normal explicitly so it is 100% mathematically guaranteed outward!
                Vector3 outHint = (botRing[j] + botRing[jn]) * 0.5f;
                outHint.y = 0f;
                AddOutwardFaceQuad(b, botRing[j], botRing[jn], topRing[jn], topRing[j], outHint, mid, bot, top);
                Vector3 tN = Vector3.Cross(topRing[j] - capCtr, topRing[jn] - capCtr);
                if (tN.y >= 0f)
                    b.AddFlatTriangle(capCtr, topRing[j], topRing[jn], top, top, top);
                else
                    b.AddFlatTriangle(capCtr, topRing[jn], topRing[j], top, top, top);
            }
        }

        /// <summary>
        /// Builds a true 6-sided faceted hexagonal crystal prism topped by a crisp 6-sided pyramid point.
        /// Uses explicit outward-dot winding checks so every facet faces strictly outward!
        /// </summary>
        public static void AddHexCrystalSpire(SceneryMeshBuilder b, Vector3 baseCenter, Vector3 axisDir,
                                              float length, float radius)
        {
            const int sides = 6;
            Vector3 up = axisDir.normalized;
            Vector3 refV = Mathf.Abs(up.y) < 0.90f ? Vector3.up : Vector3.right;
            Vector3 uAxis = Vector3.Cross(refV, up).normalized;
            Vector3 vAxis = Vector3.Cross(up, uAxis).normalized;

            float shaftLen = length * 0.74f;
            Vector3 shoulderCenter = baseCenter + up * shaftLen;
            Vector3 tip = baseCenter + up * length;

            var bot = new Vector3[sides];
            var shd = new Vector3[sides];
            for (int j = 0; j < sides; j++)
            {
                float a = (j / (float)sides) * Mathf.PI * 2f;
                Vector3 radial = uAxis * Mathf.Cos(a) + vAxis * Mathf.Sin(a);
                bot[j] = baseCenter + radial * (radius * 0.88f);
                shd[j] = shoulderCenter + radial * radius;
            }

            for (int j = 0; j < sides; j++)
            {
                int jn = (j + 1) % sides;
                Vector3 outDir = ((shd[j] + shd[jn]) * 0.5f - shoulderCenter).normalized;
                AddOutwardFaceQuad(b, bot[j], bot[jn], shd[jn], shd[j], outDir, Color.white);

                Vector3 triOut = (outDir + up * 0.65f).normalized;
                Vector3 tn = Vector3.Cross(shd[jn] - shd[j], tip - shd[j]);
                if (Vector3.Dot(tn, triOut) >= 0f)
                    b.AddFlatTriangle(shd[j], shd[jn], tip, Color.white, Color.white, Color.white);
                else
                    b.AddFlatTriangle(shd[jn], shd[j], tip, Color.white, Color.white, Color.white);
            }
        }

        // -------------------------------------------------------------------------------------
        //  2C. Mine Carts (on narrow-gauge rails, loaded with ore & glowing crystal chunks!)
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildMineCart(int variant)
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color woodDark  = new Color(0.28f, 0.18f, 0.11f);
            Color woodLight = new Color(0.44f, 0.30f, 0.19f);
            Color ironDark  = new Color(0.14f, 0.16f, 0.20f);
            Color ironLight = new Color(0.32f, 0.36f, 0.42f);
            Color oreDark   = new Color(0.16f, 0.17f, 0.22f);
            Color oreCopper = new Color(0.56f, 0.35f, 0.18f);

            // Narrow-gauge steel wheelsets (gauge ~0.95 m, length ~2.25 m along +Z).
            float[] wz = { -0.68f, 0.68f };
            for (int iz = 0; iz < 2; iz++)
            {
                FoliageMeshes.AddCylinder(body, new Vector3(-0.56f, 0.28f, wz[iz]), new Vector3(0.56f, 0.28f, wz[iz]),
                    0.07f, 0.07f, 6, ironDark, ironLight, false, false);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    FoliageMeshes.AddCylinder(body,
                        new Vector3(sx * 0.42f, 0.28f, wz[iz]), new Vector3(sx * 0.56f, 0.28f, wz[iz]),
                        0.28f, 0.28f, 8, ironDark, ironLight, true, true);
                }
            }

            // Heavy riveted chassis frame.
            GreenWorldMeshes.AddAxisBox(body, -0.62f, 0.62f, 0.34f, 0.52f, -1.16f, 1.16f, ironDark, ironLight, ironLight, true);

            // Flared trapezoidal mining hopper tub (crafted timber planks + iron corner straps).
            float bW = 0.60f, tW = 0.80f;
            float bL = 1.02f, tL = 1.24f;
            float yB = 0.52f, yT = 1.48f;
            Vector3 b00 = new Vector3(-bW, yB, -bL);
            Vector3 b10 = new Vector3( bW, yB, -bL);
            Vector3 b11 = new Vector3( bW, yB,  bL);
            Vector3 b01 = new Vector3(-bW, yB,  bL);
            Vector3 t00 = new Vector3(-tW, yT, -tL);
            Vector3 t10 = new Vector3( tW, yT, -tL);
            Vector3 t11 = new Vector3( tW, yT,  tL);
            Vector3 t01 = new Vector3(-tW, yT,  tL);

            Color tubBot = variant == 0 ? woodDark : ironDark;
            Color tubTop = variant == 0 ? woodLight : ironLight;
            AddOutwardFaceQuad(body, b01, b11, t11, t01, Vector3.forward, tubTop, tubBot, tubTop);
            AddOutwardFaceQuad(body, b10, b00, t00, t10, Vector3.back,    tubTop, tubBot, tubTop);
            AddOutwardFaceQuad(body, b11, b10, t10, t11, Vector3.right,   tubTop, tubBot, tubTop);
            AddOutwardFaceQuad(body, b00, b01, t01, t00, Vector3.left,    tubTop, tubBot, tubTop);

            // Top rolled iron rim rails around the flared tub lip + vertical iron corner straps.
            GreenWorldMeshes.AddAxisBox(body, -tW - 0.05f, tW + 0.05f, yT - 0.08f, yT + 0.07f, tL - 0.06f, tL + 0.06f, ironDark, ironLight, ironLight, true);
            GreenWorldMeshes.AddAxisBox(body, -tW - 0.05f, tW + 0.05f, yT - 0.08f, yT + 0.07f, -tL - 0.06f, -tL + 0.06f, ironDark, ironLight, ironLight, true);
            GreenWorldMeshes.AddAxisBox(body, tW - 0.06f, tW + 0.06f, yT - 0.08f, yT + 0.07f, -tL, tL, ironDark, ironLight, ironLight, true);
            GreenWorldMeshes.AddAxisBox(body, -tW - 0.06f, -tW + 0.06f, yT - 0.08f, yT + 0.07f, -tL, tL, ironDark, ironLight, ironLight, true);

            // Heaped ore mound inside the hopper + protruding glowing crystal chunks!
            GreenWorldMeshes.AddAxisBox(body, -0.66f, 0.66f, yT - 0.28f, yT + 0.16f, -0.96f, 0.96f, oreDark, oreDark, oreCopper);
            FoliageMeshes.AddDiamondPuff(body, new Vector3(-0.22f, yT + 0.16f, 0.25f), new Vector3(0.42f, 0.28f, 0.45f), oreDark, oreDark, oreCopper);
            FoliageMeshes.AddDiamondPuff(body, new Vector3( 0.24f, yT + 0.14f, -0.32f), new Vector3(0.38f, 0.26f, 0.42f), oreCopper, oreDark, oreCopper);

            AddHexCrystalSpire(glow, new Vector3(0.05f, yT + 0.05f, 0.18f), new Vector3(0.24f, 0.94f, 0.24f).normalized, 0.88f, 0.20f);
            AddHexCrystalSpire(glow, new Vector3(-0.24f, yT + 0.02f, -0.26f), new Vector3(-0.32f, 0.92f, -0.20f).normalized, 0.74f, 0.18f);
            AddHexCrystalSpire(glow, new Vector3(0.28f, yT + 0.02f, -0.05f), new Vector3(0.42f, 0.88f, -0.22f).normalized, 0.64f, 0.16f);

            return new PairedMesh
            {
                Body = body.ToMesh("MineCartBody_" + variant),
                Glow = glow.ToMesh("MineCartGlow_" + variant)
            };
        }

        // -------------------------------------------------------------------------------------
        //  2D. Timber Supports, Scaffolding Towers & Hanging Amber Lanterns
        // -------------------------------------------------------------------------------------

        static Mesh BuildTimberSupport(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.26f, 0.17f, 0.10f);
            Color woodMid   = new Color(0.42f, 0.28f, 0.16f);
            Color woodLight = new Color(0.54f, 0.38f, 0.23f);
            Color ironCol   = new Color(0.16f, 0.18f, 0.22f);

            if (variant == 0)
            {
                // Braced roadside timber gallows pit-prop (+Z arm overhangs slightly for hanging lantern!).
                GreenWorldMeshes.AddAxisBox(b, -0.26f, 0.26f, -0.30f, 4.95f, -0.26f, 0.26f, woodDark, woodMid, woodLight);
                // Timber base crib & iron collar.
                GreenWorldMeshes.AddAxisBox(b, -0.44f, 0.44f, -0.20f, 0.42f, -0.44f, 0.44f, woodDark, woodMid, woodLight);
                GreenWorldMeshes.AddAxisBox(b, -0.30f, 0.30f, 4.35f, 4.58f, -0.30f, 0.30f, ironCol, ironCol, ironCol);
                // Cantilever top beam extending forward +Z with diagonal knee brace.
                GreenWorldMeshes.AddAxisBox(b, -0.20f, 0.20f, 4.55f, 4.92f, -0.42f, 1.95f, woodDark, woodMid, woodLight, true);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 3.25f, 0.18f), new Vector3(0f, 4.62f, 1.48f),
                    0.13f, 0.13f, woodDark, woodLight, Vector3.up);
            }
            else
            {
                // Twin-post heavy timber mine crib frame with overhead lintel beam & double knee braces!
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float px = sx * 1.45f;
                    GreenWorldMeshes.AddAxisBox(b, px - 0.24f, px + 0.24f, -0.30f, 4.65f, -0.24f, 0.24f, woodDark, woodMid, woodLight);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 3.30f, 0f), new Vector3(px - sx * 0.95f, 4.48f, 0f),
                        0.12f, 0.12f, woodDark, woodLight, Vector3.up);
                }
                GreenWorldMeshes.AddAxisBox(b, -1.95f, 1.95f, 4.48f, 4.92f, -0.28f, 0.28f, woodDark, woodMid, woodLight, true);
                // Short top timber lagging planks resting over the lintel.
                for (int p = -1; p <= 1; p++)
                    GreenWorldMeshes.AddAxisBox(b, p * 1.15f - 0.32f, p * 1.15f + 0.32f, 4.90f, 5.06f, -0.95f, 0.95f, woodDark, woodLight, woodLight, true);
            }
            return b.ToMesh("MineTimberSupport_" + variant);
        }

        static Mesh BuildScaffoldingTower(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.25f, 0.16f, 0.10f);
            Color woodMid   = new Color(0.41f, 0.27f, 0.16f);
            Color woodLight = new Color(0.53f, 0.37f, 0.22f);
            Color crateCol  = new Color(0.56f, 0.41f, 0.24f);

            int tiers = variant == 0 ? 2 : 3;
            float tierH = 3.2f;
            float hw = 2.6f;
            float hd = 1.45f;
            float totalH = tiers * tierH + 1.1f;

            // Four corner vertical timber posts.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float px = sx * hw;
                    float pz = sz * hd;
                    GreenWorldMeshes.AddAxisBox(b, px - 0.18f, px + 0.18f, -0.45f, totalH, pz - 0.18f, pz + 0.18f, woodDark, woodMid, woodLight);
                }
            }

            // Tiered plank catwalk decks, guardrails & X-bracing struts!
            for (int t = 1; t <= tiers; t++)
            {
                float deckY = t * tierH;
                // Plank deck (4 slightly separated heavy timber boards).
                for (int pl = 0; pl < 4; pl++)
                {
                    float pz0 = -hd + pl * (hd * 0.50f) + 0.04f;
                    float pz1 = pz0 + hd * 0.44f;
                    GreenWorldMeshes.AddAxisBox(b, -hw - 0.24f, hw + 0.24f, deckY - 0.14f, deckY + 0.04f, pz0, pz1, woodDark, woodMid, woodLight, true);
                }
                // Guardrail on front (+Z) & sides.
                float railY = deckY + 0.96f;
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, railY - 0.08f, railY + 0.08f, hd - 0.08f, hd + 0.08f, woodDark, woodLight, woodLight, true);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.08f, -hw + 0.08f, railY - 0.08f, railY + 0.08f, -hd, hd, woodDark, woodLight, woodLight, true);
                GreenWorldMeshes.AddAxisBox(b,  hw - 0.08f,  hw + 0.08f, railY - 0.08f, railY + 0.08f, -hd, hd, woodDark, woodLight, woodLight, true);

                // Diagonal X-bracing on back (-Z) & side bays.
                float prevY = (t - 1) * tierH;
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw, prevY, -hd), new Vector3(hw, deckY, -hd), 0.09f, 0.09f, woodDark, woodMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hw, prevY, -hd), new Vector3(-hw, deckY, -hd), 0.09f, 0.09f, woodDark, woodMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hw, prevY, -hd), new Vector3(hw, deckY, hd), 0.08f, 0.08f, woodDark, woodMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw, prevY, hd), new Vector3(-hw, deckY, -hd), 0.08f, 0.08f, woodDark, woodMid, Vector3.up);
            }

            // Wooden mine ladder ascending the front-right side + plain wooden supply crate on deck 1.
            float ladX = hw * 0.52f;
            GreenWorldMeshes.AddAxisBox(b, ladX - 0.34f, ladX - 0.24f, -0.2f, tiers * tierH + 0.7f, hd + 0.08f, hd + 0.20f, woodDark, woodLight, woodLight);
            GreenWorldMeshes.AddAxisBox(b, ladX + 0.24f, ladX + 0.34f, -0.2f, tiers * tierH + 0.7f, hd + 0.08f, hd + 0.20f, woodDark, woodLight, woodLight);
            int rungs = tiers * 5;
            for (int rg = 1; rg <= rungs; rg++)
            {
                float ry = rg * 0.62f;
                GreenWorldMeshes.AddAxisBox(b, ladX - 0.28f, ladX + 0.28f, ry - 0.04f, ry + 0.04f, hd + 0.10f, hd + 0.18f, woodDark, woodLight, woodLight, true);
            }
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.45f, -hw + 1.45f, tierH + 0.04f, tierH + 0.96f, -0.45f, 0.45f, woodDark, crateCol, woodLight);

            return b.ToMesh("MineScaffolding_" + variant);
        }

        static PairedMesh BuildHangingLantern()
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color ironDark = new Color(0.11f, 0.12f, 0.16f);
            Color ironMid  = new Color(0.24f, 0.26f, 0.32f);

            // Origin (0,0,0) is the top suspension hook so lanterns hang cleanly below beams/arches!
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -0.58f, 0f), new Vector3(0f, 0.06f, 0f), 0.045f, 0.045f, 5, ironDark, ironMid, true, false);
            // Flared conical metal hood.
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -0.78f, 0f), new Vector3(0f, -0.52f, 0f), 0.44f, 0.12f, 6, ironDark, ironMid, true, true);
            // Bottom iron cup & finial.
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -1.52f, 0f), new Vector3(0f, -1.34f, 0f), 0.18f, 0.32f, 6, ironDark, ironMid, true, true);
            // Four protective vertical cage bars around the glowing amber core.
            for (int k = 0; k < 4; k++)
            {
                float a = k * (Mathf.PI * 0.5f) + 0.4f;
                Vector3 off = new Vector3(Mathf.Cos(a) * 0.28f, 0f, Mathf.Sin(a) * 0.28f);
                GreenWorldMeshes.AddOrientedBeam(body, off + Vector3.up * -1.36f, off + Vector3.up * -0.76f, 0.03f, 0.03f, ironDark, ironMid, Vector3.right);
            }

            // Warm glowing amber lantern core!
            FoliageMeshes.AddCylinder(glow, new Vector3(0f, -1.36f, 0f), new Vector3(0f, -0.78f, 0f), 0.22f, 0.24f, 6, Color.white, Color.white, true, true);

            return new PairedMesh
            {
                Body = body.ToMesh("MineLanternBody"),
                Glow = glow.ToMesh("MineLanternGlow")
            };
        }

        // -------------------------------------------------------------------------------------
        //  2E. Ore Piles & Mine Verge Props
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildOrePile(int variant)
        {
            int seed = 9833 + variant * 317;
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color slateDark = new Color(0.15f, 0.16f, 0.22f);
            Color slateMid  = new Color(0.24f, 0.26f, 0.34f);
            Color copperOre = new Color(0.58f, 0.36f, 0.18f);
            Color goldOre   = new Color(0.76f, 0.56f, 0.20f);

            float rad = variant == 0 ? 2.65f : (variant == 1 ? 2.10f : 1.65f);
            float h   = variant == 0 ? 1.75f : (variant == 1 ? 1.42f : 1.15f);

            // Faceted central rubble mound.
            bAddRockSocket(body, rad, h, slateDark, slateMid, slateMid, seed);

            // Studded metallic copper & gold-flecked ore boulders tucked around the mound.
            int chunks = 6 + variant * 2;
            for (int k = 0; k < chunks; k++)
            {
                float a = (k / (float)chunks) * Mathf.PI * 2f + SceneryNoise.Hash(k, seed, 9) * 0.4f;
                float dist = rad * (0.28f + 0.56f * SceneryNoise.Hash(k, seed, 17));
                float cy = h * (0.15f + 0.60f * (1f - dist / (rad + 0.1f)));
                float cr = 0.32f + 0.28f * SceneryNoise.Hash(k, seed, 23);
                Color oreC = (k % 3 == 0) ? goldOre : ((k % 2 == 0) ? copperOre : slateMid);
                FoliageMeshes.AddDiamondPuff(body, new Vector3(Mathf.Cos(a) * dist, cy, Mathf.Sin(a) * dist),
                    new Vector3(cr * 1.15f, cr * 0.85f, cr), oreC, slateDark, Palette.Lighter(oreC, 0.16f));
            }

            // 2-3 raw crystal nuggets gleaming out of the ore pile!
            int glintCount = variant == 2 ? 2 : 3;
            for (int g = 0; g < glintCount; g++)
            {
                float ga = g * 2.15f + variant * 0.7f;
                Vector3 gp = new Vector3(Mathf.Cos(ga) * rad * 0.42f, h * 0.62f, Mathf.Sin(ga) * rad * 0.42f);
                Vector3 gd = new Vector3(Mathf.Cos(ga) * 0.38f, 0.90f, Mathf.Sin(ga) * 0.38f).normalized;
                AddHexCrystalSpire(glow, gp, gd, 0.68f + (g == 0 ? 0.28f : 0f), 0.16f);
            }

            return new PairedMesh
            {
                Body = body.ToMesh("MineOrePileBody_" + variant),
                Glow = glow.ToMesh("MineOrePileGlow_" + variant)
            };
        }

        static Mesh BuildMineVergeProp(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color slateDark = new Color(0.15f, 0.16f, 0.22f);
            Color slateTop  = new Color(0.28f, 0.30f, 0.38f);
            Color woodDark  = new Color(0.26f, 0.17f, 0.10f);
            Color woodLight = new Color(0.46f, 0.32f, 0.19f);

            if (variant == 0)
            {
                // Loose dark slate rock cluster.
                FoliageMeshes.AddDiamondPuff(b, new Vector3(0f, 0.36f, 0f), new Vector3(0.88f, 0.56f, 0.76f), slateTop, slateDark, slateTop);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(0.62f, 0.24f, 0.30f), new Vector3(0.52f, 0.36f, 0.48f), slateDark, slateDark, slateTop);
            }
            else if (variant == 1)
            {
                // Plain wooden miner supply crate & stacked timber beams (zero text/logos!).
                GreenWorldMeshes.AddAxisBox(b, -0.52f, 0.52f, -0.05f, 0.92f, -0.52f, 0.52f, woodDark, woodLight, woodLight);
                GreenWorldMeshes.AddAxisBox(b, 0.58f, 1.48f, -0.05f, 0.32f, -0.45f, 0.45f, woodDark, woodLight, woodLight);
            }
            else
            {
                // Stacked round timber pit-props ready for installation.
                FoliageMeshes.AddCylinder(b, new Vector3(-0.95f, 0.16f, -0.22f), new Vector3(0.95f, 0.16f, -0.22f), 0.18f, 0.17f, 6, woodDark, woodLight, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3(-0.95f, 0.16f,  0.22f), new Vector3(0.95f, 0.16f,  0.22f), 0.18f, 0.17f, 6, woodDark, woodLight, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3(-0.88f, 0.46f,  0.00f), new Vector3(0.88f, 0.46f,  0.00f), 0.17f, 0.16f, 6, woodDark, woodLight, true, true);
            }
            return b.ToMesh("MineVergeProp_" + variant);
        }

        // =====================================================================================
        //  SHARED WINDING-SAFE QUAD HELPER
        // =====================================================================================

        public static void AddOutwardFaceQuad(SceneryMeshBuilder b,
                                              Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                                              Vector3 outwardHint, Color col)
        {
            AddOutwardFaceQuad(b, p0, p1, p2, p3, outwardHint, col, col, col);
        }

        public static void AddOutwardFaceQuad(SceneryMeshBuilder b,
                                              Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                                              Vector3 outwardHint, Color midCol, Color botCol, Color topCol)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (Vector3.Dot(n, outwardHint) >= 0f)
                b.AddFlatQuad(p0, p1, p2, p3, botCol, botCol, topCol, topCol);
            else
                b.AddFlatQuad(p0, p3, p2, p1, botCol, topCol, topCol, botCol);
        }
    }
}
