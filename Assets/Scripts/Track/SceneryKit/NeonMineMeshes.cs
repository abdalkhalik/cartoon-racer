using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural vertex-coloured mesh kits for NEONCITY (<see cref="TrackTheme.NeonCity"/>)
    /// and MINE (<see cref="TrackTheme.Mine"/>). Crafted toy-like architectural and geological
    /// forms with real material variation, baked shading and paired emissive Glow meshes (since
    /// <see cref="MatFactory.Glow"/> uses a uniform emission colour without vertex colours), plus
    /// photographic real-look (<see cref="SceneryMeshBuilder.BakeSurfaces"/>) counterparts cached
    /// under <c>"|R"</c> keys. Zero <see cref="UnityEngine.Random"/> calls; strictly zero text,
    /// letters, numbers, flags or religious symbols anywhere.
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

        public struct TrafficLightSet
        {
            public Mesh Body;
            public Mesh GlowRed;
            public Mesh GlowAmber;
            public Mesh GlowGreen;
        }

        public struct ShopStallSet
        {
            public Mesh Body;
            public Mesh WinGlow;
            public Mesh NeonGlow;
            public float HalfW;
            public float Height;
        }

        // =====================================================================================
        //  CACHED DICTIONARIES (keyed with "|R" while SceneryMeshBuilder.BakeSurfaces is active)
        // =====================================================================================

        static readonly Dictionary<string, Mesh> _meshCache = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, SkyscraperSet> _skyscraperCache = new Dictionary<string, SkyscraperSet>();
        static readonly Dictionary<string, NeonSignSet> _neonSignCache = new Dictionary<string, NeonSignSet>();
        static readonly Dictionary<string, BillboardSet> _billboardCache = new Dictionary<string, BillboardSet>();
        static readonly Dictionary<string, PairedMesh> _pairedCache = new Dictionary<string, PairedMesh>();
        static readonly Dictionary<string, ParkedCarSet> _parkedCarCache = new Dictionary<string, ParkedCarSet>();
        static readonly Dictionary<string, TrafficLightSet> _trafficLightCache = new Dictionary<string, TrafficLightSet>();
        static readonly Dictionary<string, ShopStallSet> _shopStallCache = new Dictionary<string, ShopStallSet>();

        public static void ClearCache()
        {
            _meshCache.Clear();
            _skyscraperCache.Clear();
            _neonSignCache.Clear();
            _billboardCache.Clear();
            _pairedCache.Clear();
            _parkedCarCache.Clear();
            _trafficLightCache.Clear();
            _shopStallCache.Clear();
        }

        static string Key(string baseKey) => SceneryMeshBuilder.BakeSurfaces
            ? (LookSettings.Current == LookTier.Balanced ? (baseKey + "|RB") : (baseKey + "|R"))
            : baseKey;

        static int Mod(int v, int m) => ((v % m) + m) % m;

        static void SetSurf(SceneryMeshBuilder b, int surface, float tint = 0.55f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        // =====================================================================================
        //  PART 1: NEONCITY MESHES
        // =====================================================================================

        public static SkyscraperSet GetSkyscraper(int variant)
        {
            int v = Mod(variant, 6);
            string k = Key("Skyscraper_" + v);
            SkyscraperSet res;
            if (_skyscraperCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealRow1Skyscraper(v, roadOnZ: true, neonColorIdx: v)
                : BuildSkyscraper(v, isFar: false);
            _skyscraperCache[k] = res;
            return res;
        }

        public static SkyscraperSet GetRealRow1Skyscraper(int variant, bool roadOnZ, int neonColorIdx)
        {
            int v = Mod(variant, 6);
            int nc = Mod(neonColorIdx, 4);
            string k = Key("SkyRow1_" + v + (roadOnZ ? "_Z_" : "_X_") + nc);
            SkyscraperSet res;
            if (_skyscraperCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = BuildRealRow1Skyscraper(v, roadOnZ, nc);
            _skyscraperCache[k] = res;
            return res;
        }

        public static SkyscraperSet GetRealMidSkyscraper(int variant, int awayFace, int neonColorIdx)
        {
            int v = Mod(variant, 6);
            int af = Mod(awayFace, 4);
            int nc = Mod(neonColorIdx, 4);
            string k = Key("SkyMid_" + v + "_A" + af + "_C" + nc);
            SkyscraperSet res;
            if (_skyscraperCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = BuildRealMidSkyscraper(v, af, nc);
            _skyscraperCache[k] = res;
            return res;
        }

        public static SkyscraperSet GetFarSkyscraper(int variant)
        {
            int v = Mod(variant, 4);
            string k = Key("FarSkyscraper_" + v);
            SkyscraperSet res;
            if (_skyscraperCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealFarSkyscraper(v, awayFace: 1)
                : BuildSkyscraper(v + 10, isFar: true);
            _skyscraperCache[k] = res;
            return res;
        }

        public static SkyscraperSet GetRealFarSkyscraper(int variant, int awayFace)
        {
            int v = Mod(variant, 6);
            int af = Mod(awayFace, 4);
            string k = Key("SkyFar_" + v + "_A" + af);
            SkyscraperSet res;
            if (_skyscraperCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = BuildRealFarSkyscraper(v, af);
            _skyscraperCache[k] = res;
            return res;
        }

        public static NeonSignSet GetNeonSign(int variant)
        {
            int v = Mod(variant, SceneryMeshBuilder.BakeSurfaces ? 6 : 5);
            string k = Key("NeonSign_" + v);
            NeonSignSet res;
            if (_neonSignCache.TryGetValue(k, out res) && res.Frame != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealNeonShapeSign(v, colorPairIdx: v)
                : BuildNeonShapeSign(v);
            _neonSignCache[k] = res;
            return res;
        }

        public static NeonSignSet GetRealNeonSign(int variant, int colorPairIdx)
        {
            int v = Mod(variant, 6);
            int cp = Mod(colorPairIdx, 4);
            string k = Key("NeonSign_" + v + "_C" + cp);
            NeonSignSet res;
            if (_neonSignCache.TryGetValue(k, out res) && res.Frame != null) return res;
            res = BuildRealNeonShapeSign(v, cp);
            _neonSignCache[k] = res;
            return res;
        }

        public static BillboardSet GetBillboard(int variant)
        {
            int v = Mod(variant, 4);
            string k = Key("Billboard_" + v);
            BillboardSet res;
            if (_billboardCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealBillboard(v)
                : BuildAbstractBillboard(v);
            _billboardCache[k] = res;
            return res;
        }

        public static PairedMesh GetStreetLamp()
        {
            string k = Key("StreetLamp");
            PairedMesh res;
            if (_pairedCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealStreetLamp()
                : BuildStreetLamp();
            _pairedCache[k] = res;
            return res;
        }

        public static ParkedCarSet GetParkedCar(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("ParkedCar_" + v);
            ParkedCarSet res;
            if (_parkedCarCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealParkedCar(v)
                : BuildParkedCar(v);
            _parkedCarCache[k] = res;
            return res;
        }

        public static PairedMesh GetMonorailTrain()
        {
            string k = Key("MonorailTrain");
            PairedMesh res;
            if (_pairedCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealMonorailTrain()
                : BuildMonorailTrain();
            _pairedCache[k] = res;
            return res;
        }

        public static Mesh GetUrbanVergeProp(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("UrbanVergeProp_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces
                ? BuildRealUrbanVergeProp(v)
                : BuildUrbanVergeProp(v);
            _meshCache[k] = res;
            return res;
        }

        // ---- Real-only Neon street furniture accessors ----

        public static PairedMesh GetRealBusShelter(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("BusShelter_" + v);
            PairedMesh res;
            if (_pairedCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = BuildRealBusShelter(v);
            _pairedCache[k] = res;
            return res;
        }

        public static TrafficLightSet GetRealTrafficLight(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("TrafficLight_" + v);
            TrafficLightSet res;
            if (_trafficLightCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = BuildRealTrafficLight(v);
            _trafficLightCache[k] = res;
            return res;
        }

        public static Mesh GetRealStreetBinCluster(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("StreetBinCluster_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealStreetBinCluster(v);
            _meshCache[k] = res;
            return res;
        }

        public static ShopStallSet GetRealShopStall(int variant)
        {
            int v = Mod(variant, 5);
            string k = Key("ShopStall_" + v);
            ShopStallSet res;
            if (_shopStallCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = BuildRealShopStall(v);
            _shopStallCache[k] = res;
            return res;
        }

        public static Mesh GetRealStreetBench(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("StreetBench_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealStreetBench(v);
            _meshCache[k] = res;
            return res;
        }

        public static Mesh GetRealBikeStand(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("BikeStand_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealBikeStand(v);
            _meshCache[k] = res;
            return res;
        }

        public static Mesh GetRealPowerBox(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("PowerBox_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealPowerBox(v);
            _meshCache[k] = res;
            return res;
        }

        public static Mesh GetRealSteamGrate()
        {
            string k = Key("SteamGrate");
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealSteamGrate();
            _meshCache[k] = res;
            return res;
        }

        public static Mesh GetRealCoveredCar(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("CoveredCar_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealCoveredCar(v);
            _meshCache[k] = res;
            return res;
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
            int v = Mod(variant, 4);
            string k = Key("CavernWall_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealCavernWall(v) : BuildCavernWall(v);
            _meshCache[k] = res;
            return res;
        }

        public static PairedMesh GetCrystalCluster(int variant)
        {
            int v = Mod(variant, 4);
            string k = Key("CrystalCluster_" + v);
            PairedMesh res;
            if (_pairedCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealCrystalCluster(v) : BuildCrystalCluster(v);
            _pairedCache[k] = res;
            return res;
        }

        public static Mesh GetSmallCrystalShard(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("SmallCrystalShard_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealSmallCrystalShard(v) : BuildSmallCrystalShard(v);
            _meshCache[k] = res;
            return res;
        }

        public static PairedMesh GetMineCart(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("MineCart_" + v);
            PairedMesh res;
            if (_pairedCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealMineCart(v) : BuildMineCart(v);
            _pairedCache[k] = res;
            return res;
        }

        public static Mesh GetTimberSupport(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("TimberSupport_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealTimberSupport(v) : BuildTimberSupport(v);
            _meshCache[k] = res;
            return res;
        }

        public static Mesh GetScaffoldingTower(int variant)
        {
            int v = Mod(variant, 2);
            string k = Key("ScaffoldingTower_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealScaffoldingTower(v) : BuildScaffoldingTower(v);
            _meshCache[k] = res;
            return res;
        }

        public static PairedMesh GetHangingLantern()
        {
            string k = Key("HangingLantern");
            PairedMesh res;
            if (_pairedCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealHangingLantern() : BuildHangingLantern();
            _pairedCache[k] = res;
            return res;
        }

        public static PairedMesh GetOrePile(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("OrePile_" + v);
            PairedMesh res;
            if (_pairedCache.TryGetValue(k, out res) && res.Body != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealOrePile(v) : BuildOrePile(v);
            _pairedCache[k] = res;
            return res;
        }

        public static Mesh GetMineVergeProp(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("MineVergeProp_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = SceneryMeshBuilder.BakeSurfaces ? BuildRealMineVergeProp(v) : BuildMineVergeProp(v);
            _meshCache[k] = res;
            return res;
        }

        // ---- Real-only Mine prop accessors ----

        public static Mesh GetRealDripstoneCluster(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("DripstoneCluster_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealDripstoneCluster(v);
            _meshCache[k] = res;
            return res;
        }

        public static Mesh GetRealCaveFloorPuddle(int variant)
        {
            int v = Mod(variant, 3);
            string k = Key("CaveFloorPuddle_" + v);
            Mesh res;
            if (_meshCache.TryGetValue(k, out res) && res != null) return res;
            res = BuildRealCaveFloorPuddle(v);
            _meshCache[k] = res;
            return res;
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

        // =====================================================================================
        //  PART 3: REAL-LOOK SHARED HELPERS & NEONCITY REAL MESH BUILDERS
        // =====================================================================================

        internal static void AddSaggingCable(SceneryMeshBuilder b, Vector3 pA, Vector3 pB, float sag,
                                             float radius, Color col, int segs = 7)
        {
            Vector3 span = pB - pA;
            Vector3 horiz = new Vector3(span.x, 0f, span.z);
            Vector3 side = horiz.sqrMagnitude > 1e-6f
                ? Vector3.Cross(Vector3.up, horiz.normalized).normalized
                : Vector3.forward;

            Vector3[] offs =
            {
                Vector3.up * radius,
                (-Vector3.up * 0.5f + side * 0.866f) * radius,
                (-Vector3.up * 0.5f - side * 0.866f) * radius
            };
            Color colDark = Palette.Darker(col, 0.28f);

            for (int s = 0; s < segs; s++)
            {
                float u0 = s / (float)segs;
                float u1 = (s + 1) / (float)segs;
                Vector3 a = Vector3.Lerp(pA, pB, u0) - Vector3.up * (Mathf.Sin(u0 * Mathf.PI) * sag);
                Vector3 c = Vector3.Lerp(pA, pB, u1) - Vector3.up * (Mathf.Sin(u1 * Mathf.PI) * sag);
                for (int k = 0; k < 3; k++)
                {
                    int kNext = (k + 1) % 3;
                    Color ck = (k == 0) ? col : colDark;
                    b.AddFlatQuad(a + offs[k], c + offs[k], c + offs[kNext], a + offs[kNext], ck, ck, ck, ck);
                }
            }
        }

        internal static void AddFlangedPipe(SceneryMeshBuilder b, Vector3 bot, Vector3 top, float radius,
                                            int flanges, Color colDark, Color colLight)
        {
            FoliageMeshes.AddCylinder(b, bot, top, radius, radius, 6, colDark, colLight, true, false);
            if (flanges <= 0) return;
            Vector3 dir = top - bot;
            float len = dir.magnitude;
            if (len < 0.25f) return;
            Vector3 up = dir / len;
            for (int f = 1; f <= flanges; f++)
            {
                float u = f / (float)(flanges + 1);
                Vector3 fc = Vector3.Lerp(bot, top, u);
                FoliageMeshes.AddCylinder(b, fc - up * 0.045f, fc + up * 0.045f,
                    radius * 1.42f, radius * 1.42f, 6, colDark, colLight, true, true);
            }
        }

        internal static void AddBrokenRockBlock(SceneryMeshBuilder b, Vector3 baseCenter, Vector3 fwd,
                                                float rx, float height, float rz,
                                                Color botCol, Color midCol, Color topCol, int seed, int sides = 6)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;

            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            var top = new Vector3[sides];
            float phase = SceneryNoise.Hash(seed, 5, 11) * 6.283f;

            for (int j = 0; j < sides; j++)
            {
                float a = phase + (j / (float)sides) * (Mathf.PI * 2f) + (SceneryNoise.Hash(seed, j, 3) - 0.5f) * 0.24f;
                float jr = 0.78f + 0.42f * SceneryNoise.Hash(seed, j, 17);
                float ca = Mathf.Cos(a) * rx * jr;
                float sa = Mathf.Sin(a) * rz * jr;
                bot[j] = baseCenter + r * ca + f * sa;

                float midMul = 0.84f + 0.26f * SceneryNoise.Hash(seed, j, 29);
                float midH = height * (0.44f + 0.24f * SceneryNoise.Hash(seed, j, 41));
                mid[j] = baseCenter + r * (ca * midMul) + f * (sa * midMul) + Vector3.up * midH;

                float topMul = 0.46f + 0.30f * SceneryNoise.Hash(seed, j, 53);
                float topH = height * (0.76f + 0.26f * SceneryNoise.Hash(seed, j, 67));
                top[j] = baseCenter + r * (ca * topMul) + f * (sa * topMul) + Vector3.up * topH;
            }

            Vector3 cap = baseCenter
                + r * ((SceneryNoise.Hash(seed, 9, 71) - 0.5f) * rx * 0.25f)
                + f * ((SceneryNoise.Hash(seed, 13, 83) - 0.5f) * rz * 0.25f)
                + Vector3.up * (height * (0.94f + 0.14f * SceneryNoise.Hash(seed, 17, 97)));

            for (int j = 0; j < sides; j++)
            {
                int jn = (j + 1) % sides;
                Vector3 outH = ((bot[j] + bot[jn]) * 0.5f - baseCenter);
                outH.y = 0f;
                if (outH.sqrMagnitude < 1e-6f) outH = Vector3.forward;

                float fShade = 0.88f + 0.24f * SceneryNoise.Hash(seed, j, 113);
                Color mb = FoliageMeshes.ScaleRgb(botCol, fShade);
                Color mm = FoliageMeshes.ScaleRgb(midCol, fShade);
                Color mt = FoliageMeshes.ScaleRgb(topCol, fShade);

                AddOutwardFaceQuad(b, bot[j], bot[jn], mid[jn], mid[j], outH, mm, mb, mm);
                AddOutwardFaceQuad(b, mid[j], mid[jn], top[jn], top[j], outH + Vector3.up * 0.3f, mt, mm, mt);

                Vector3 tn = Vector3.Cross(top[j] - cap, top[jn] - cap);
                if (tn.y >= 0f)
                    b.AddFlatTriangle(cap, top[j], top[jn], topCol, mt, mt);
                else
                    b.AddFlatTriangle(cap, top[jn], top[j], topCol, mt, mt);
            }
        }

        internal static void AddRealDripstone(SceneryMeshBuilder b, Vector3 basePos, Vector3 dir,
                                              float length, float baseR, int seed)
        {
            Vector3 up = dir.normalized;
            Vector3 refV = Mathf.Abs(up.y) < 0.90f ? Vector3.up : Vector3.right;
            Vector3 uAxis = Vector3.Cross(refV, up).normalized;
            Vector3 vAxis = Vector3.Cross(up, uAxis).normalized;

            const int segs = 5;
            const int rings = 3;
            float[] hFrac = { 0.00f, 0.38f, 0.78f };
            float[] rFrac = { 1.00f, 0.60f, 0.24f };

            Color wetDark = new Color(0.24f, 0.23f, 0.22f);
            Color calciteMid = new Color(0.42f, 0.39f, 0.35f);
            Color calciteTip = new Color(0.54f, 0.50f, 0.44f);

            var rPts = new Vector3[rings * segs];
            for (int r = 0; r < rings; r++)
            {
                float bulge = 1.0f + (r == 1 ? 0.14f : 0f);
                Vector3 c = basePos + up * (length * hFrac[r]);
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * Mathf.PI * 2f + r * 0.26f;
                    float jit = 0.84f + 0.30f * SceneryNoise.Hash(j + r * 11, seed, 19);
                    float rad = baseR * rFrac[r] * bulge * jit;
                    rPts[r * segs + j] = c + (uAxis * Mathf.Cos(a) + vAxis * Mathf.Sin(a)) * rad;
                }
            }

            Vector3 tip = basePos + up * length;
            for (int r = 0; r < rings - 1; r++)
            {
                Color cBot = r == 0 ? wetDark : calciteMid;
                Color cTop = r == 0 ? calciteMid : calciteTip;
                Vector3 cMid = basePos + up * (length * (hFrac[r] + hFrac[r + 1]) * 0.5f);
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    Vector3 p0 = rPts[r * segs + j];
                    Vector3 p1 = rPts[r * segs + jn];
                    Vector3 p2 = rPts[(r + 1) * segs + jn];
                    Vector3 p3 = rPts[(r + 1) * segs + j];
                    Vector3 outH = ((p0 + p1) * 0.5f - cMid);
                    AddOutwardFaceQuad(b, p0, p1, p2, p3, outH, cTop, cBot, cTop);
                }
            }

            int lastR = (rings - 1) * segs;
            Vector3 lastC = basePos + up * (length * hFrac[rings - 1]);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                Vector3 a = rPts[lastR + j];
                Vector3 c = rPts[lastR + jn];
                Vector3 outH = ((a + c) * 0.5f - lastC).normalized + up * 0.5f;
                Vector3 tn = Vector3.Cross(c - a, tip - a);
                if (Vector3.Dot(tn, outH) >= 0f)
                    b.AddFlatTriangle(a, c, tip, calciteMid, calciteMid, calciteTip);
                else
                    b.AddFlatTriangle(c, a, tip, calciteMid, calciteMid, calciteTip);
            }
        }

        /// <summary>
        /// A pool of the real mine for <see cref="RealFalls.CavePoolMaterial"/>: colour R = depth, G = foam, which only
        /// lies where a waterfall lands (<paramref name="plunge"/>, 0 radius = no waterfall).
        /// </summary>
        public static Mesh BuildCavePool(BiomeWorldLayout.BasinSite site, int seed, Vector3 plunge, float plungeRadius)
        {
            int rings = plungeRadius > 0f ? 10 : 4;
            int segs = plungeRadius > 0f ? 36 : 24;
            var verts = new Vector3[1 + rings * segs];
            var norms = new Vector3[verts.Length];
            var cols = new Color[verts.Length];
            var tris = new int[segs * 3 + (rings - 1) * segs * 6];
            float cosY = Mathf.Cos(site.YawRad), sinY = Mathf.Sin(site.YawRad);
            for (int i = 0; i < verts.Length; i++)
            {
                float f = i == 0 ? 0f : ((i - 1) / segs + 1) / (float)rings;
                float ang = i == 0 ? 0f : (i - 1) % segs / (float)segs * (Mathf.PI * 2f);
                float wobble = 1f + 0.11f * Mathf.Sin(ang * 3f + seed * 0.37f) + 0.065f * Mathf.Cos(ang * 5f - seed * 0.23f);
                float lx = Mathf.Cos(ang) * site.RadiusX * 1.28f * f * wobble;
                float lz = Mathf.Sin(ang) * site.RadiusZ * 1.28f * f * wobble;
                verts[i] = new Vector3(site.Center.x + lx * cosY - lz * sinY, site.SurfaceY, site.Center.z + lx * sinY + lz * cosY);
                norms[i] = Vector3.up;
                float foam = 0f;
                if (plungeRadius > 0f)
                {
                    float dx = verts[i].x - plunge.x, dz = verts[i].z - plunge.z;
                    // Boiling where the water lands, then broken rings that run outwards.
                    foam = 0.74f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(dx * dx + dz * dz) / (plungeRadius * 1.7f)));
                }
                cols[i] = new Color(Mathf.Clamp01(1.15f * (1f - f * f)), Mathf.Clamp01(foam), 0f, 0f);
            }
            int t = 0;
            for (int j = 0; j < segs; j++)
            {
                int next = (j + 1) % segs;
                tris[t++] = 0; tris[t++] = 1 + next; tris[t++] = 1 + j;
                for (int r = 0; r < rings - 1; r++)
                {
                    int a = 1 + r * segs + j, b = 1 + r * segs + next, c = a + segs, d = b + segs;
                    tris[t++] = a; tris[t++] = b; tris[t++] = d;
                    tris[t++] = a; tris[t++] = d; tris[t++] = c;
                }
            }
            var mesh = new Mesh { name = "MineRealPool" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // -------------------------------------------------------------------------------------
        //  3A. Real Glass Neon Tubes (3 cm white-hot core + coloured glow halo + clips + gaps),
        //      Soft Wall-Wash Glow Gradients & 9 Shape-Only Geometric Icons (ZERO text/numbers!)
        // -------------------------------------------------------------------------------------

        internal static Color NeonPaletteColor(int idx)
        {
            switch (Mod(idx, 4))
            {
                case 0: return new Color(1.00f, 0.24f, 0.68f); // vivid hot pink
                case 1: return new Color(0.18f, 0.92f, 1.00f); // electric cyan
                case 2: return new Color(0.72f, 0.34f, 1.00f); // neon violet
                default: return new Color(1.00f, 0.68f, 0.18f); // warm neon amber
            }
        }

        /// <summary>
        /// Draws one realistic glass neon tube segment: a 3 cm almost-white hot core standing
        /// proud in front of a coloured outer glow collar (pink/cyan/violet/amber via vertex colour),
        /// with optional small dark metal mounting clips gripping back to the wall.
        /// Ultra-lean (12 verts/segment welded) with zero hidden back faces.
        /// </summary>
        internal static void AddRealNeonTube(SceneryMeshBuilder glowB, SceneryMeshBuilder clipBody,
                                             Vector3 a, Vector3 b, Vector3 faceNormal, Color tubeCol,
                                             bool withClips = false, float coreHalfW = 0.016f, float haloHalfW = 0.056f)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.03f) return;
            Vector3 dir = d / len;
            Vector3 nrm = faceNormal.sqrMagnitude > 1e-6f ? faceNormal.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(nrm, dir);
            if (side.sqrMagnitude < 1e-6f)
                side = Vector3.Cross(Vector3.up, dir);
            if (side.sqrMagnitude < 1e-6f)
                side = Vector3.right;
            side.Normalize();
            // Ensure nrm is orthogonal to both dir and side so the 3 cm core always stands proud!
            nrm = Vector3.Cross(dir, side).normalized;
            if (Vector3.Dot(nrm, faceNormal) < 0f)
            {
                nrm = -nrm;
                side = -side;
            }

            // 3 cm almost-white blazing glass core (15% tinted with neon hue so bloom keeps its colour).
            Color coreCol = Color.Lerp(Color.white, tubeCol, 0.14f);
            // Rich coloured outer glow collar fading slightly toward its outer edge.
            Color haloInner = new Color(
                Mathf.Clamp01(tubeCol.r * 0.96f),
                Mathf.Clamp01(tubeCol.g * 0.96f),
                Mathf.Clamp01(tubeCol.b * 0.96f), 1f);
            Color haloOuter = new Color(
                Mathf.Clamp01(tubeCol.r * 0.52f),
                Mathf.Clamp01(tubeCol.g * 0.52f),
                Mathf.Clamp01(tubeCol.b * 0.52f), 1f);

            // Core front strip proud by +0.016 m along nrm.
            Vector3 cOff = nrm * 0.016f;
            Vector3 sCore = side * coreHalfW;
            Vector3 sHalo = side * haloHalfW;
            Vector3 hBack = -nrm * 0.008f;

            // Center 3 cm almost-white core ribbon.
            AddOutwardFaceQuad(glowB, a - sCore + cOff, b - sCore + cOff, b + sCore + cOff, a + sCore + cOff, nrm, coreCol);
            // Left and right angled coloured glow halo wings flanking the core!
            AddOutwardFaceQuad(glowB, a - sHalo + hBack, b - sHalo + hBack, b - sCore + cOff, a - sCore + cOff,
                (nrm - side * 0.45f).normalized, haloInner, haloOuter, haloInner);
            AddOutwardFaceQuad(glowB, a + sCore + cOff, b + sCore + cOff, b + sHalo + hBack, a + sHalo + hBack,
                (nrm + side * 0.45f).normalized, haloInner, haloInner, haloOuter);

            // Small dark metal mounting clips gripping the glass tube every ~2.4 m!
            if (withClips && clipBody != null && len >= 0.65f)
            {
                int clipCount = Mathf.Clamp(Mathf.RoundToInt(len / 2.4f), 1, 4);
                Color clipDark = new Color(0.11f, 0.13f, 0.17f);
                Color clipMid  = new Color(0.24f, 0.27f, 0.33f);
                SetSurf(clipBody, RealLook.RustMetal, 0.35f, false, 0.24f);
                for (int c = 0; c < clipCount; c++)
                {
                    float u = (c + 0.5f) / clipCount;
                    Vector3 cp = Vector3.Lerp(a, b, u);
                    Vector3 ca = cp - dir * 0.032f;
                    Vector3 cb = cp + dir * 0.032f;
                    Vector3 cr = side * (coreHalfW * 1.45f);
                    Vector3 cf = nrm * 0.024f;
                    Vector3 ck = -nrm * 0.055f;
                    AddOutwardFaceQuad(clipBody, ca - cr + cf, cb - cr + cf, cb + cr + cf, ca + cr + cf, nrm, clipMid);
                    AddOutwardFaceQuad(clipBody, ca - cr + ck, cb - cr + ck, cb - cr + cf, ca - cr + cf, -side, clipDark);
                    AddOutwardFaceQuad(clipBody, ca + cr + cf, cb + cr + cf, cb + cr + ck, ca + cr + ck,  side, clipDark);
                }
            }
        }

        /// <summary>
        /// Splits a long straight neon line into realistic glass tube segments (~segLen m each)
        /// with small physical gaps (~0.18 m), dark rubber end-boots, and metal mounting clips.
        /// </summary>
        internal static void AddRealNeonTubeChain(SceneryMeshBuilder glowB, SceneryMeshBuilder clipBody,
                                                  Vector3 a, Vector3 b, Vector3 faceNormal, Color tubeCol,
                                                  float segLen = 3.1f, float gapLen = 0.18f,
                                                  float coreHalfW = 0.016f, float haloHalfW = 0.058f,
                                                  bool addClips = true)
        {
            Vector3 span = b - a;
            float total = span.magnitude;
            if (total < 0.25f) return;
            Vector3 dir = span / total;
            int count = Mathf.Max(1, Mathf.RoundToInt(total / segLen));
            float step = total / count;
            float halfGap = count > 1 ? Mathf.Min(gapLen * 0.5f, step * 0.12f) : 0f;

            for (int s = 0; s < count; s++)
            {
                float d0 = s * step + (s == 0 ? 0.04f : halfGap);
                float d1 = (s + 1) * step - (s == count - 1 ? 0.04f : halfGap);
                if (d1 - d0 < 0.15f) continue;
                AddRealNeonTube(glowB, clipBody, a + dir * d0, a + dir * d1, faceNormal, tubeCol,
                    withClips: addClips, coreHalfW: coreHalfW, haloHalfW: haloHalfW);
            }
        }

        /// <summary>
        /// 3x3 subdivided wall panel with a smooth radial vertex-colour glow shine at the center
        /// fading out to the natural wall colour at the edges (zero alpha blend, zero dark seams!).
        /// </summary>
        internal static void AddWallGlowGrid(SceneryMeshBuilder b, Vector3 center, Vector3 right, Vector3 up,
                                             Vector3 normal, float halfW, float halfH,
                                             Color wallCol, Color glowCol, float peakBlend, int surf)
        {
            float[] us = { -1.0f, -0.42f, 0.42f, 1.0f };
            float[] vs = { -1.0f, -0.42f, 0.42f, 1.0f };
            float[] fw = {  0.0f,  1.00f, 1.00f, 0.0f };

            var pts = new Vector3[16];
            var cols = new Color[16];
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int idx = r * 4 + c;
                    pts[idx] = center + right * (us[c] * halfW) + up * (vs[r] * halfH);
                    float w = fw[r] * fw[c] * peakBlend;
                    cols[idx] = Color.Lerp(wallCol, glowCol, w);
                }
            }

            SetSurf(b, surf, peakBlend > 0.25f ? 0.14f : 0.35f, false, 0.08f);
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int i00 = r * 4 + c;
                    int i10 = r * 4 + c + 1;
                    int i11 = (r + 1) * 4 + c + 1;
                    int i01 = (r + 1) * 4 + c;
                    Vector3 n = Vector3.Cross(pts[i10] - pts[i00], pts[i11] - pts[i00]);
                    if (Vector3.Dot(n, normal) >= 0f)
                        b.AddFlatQuad(pts[i00], pts[i10], pts[i11], pts[i01], cols[i00], cols[i10], cols[i11], cols[i01]);
                    else
                        b.AddFlatQuad(pts[i00], pts[i01], pts[i11], pts[i10], cols[i00], cols[i01], cols[i11], cols[i10]);
                }
            }
        }

        /// <summary>
        /// Draws any of 9 pure geometric glass-tube neon shapes (ZERO letters, numbers or brands):
        /// 0=Arrows, 1=Fish, 2=Waves, 3=Star, 4=Cup, 5=Bicycle, 6=Bread, 7=Flower, 8=Scissors.
        /// </summary>
        internal static void AddShapeNeonIcon(SceneryMeshBuilder glowB, SceneryMeshBuilder clipBody,
                                              Vector3 center, Vector3 right, Vector3 up, Vector3 faceNormal,
                                              float scale, int shapeKind, Color colA, Color colB, bool withClips = false)
        {
            float cR = Mathf.Clamp(0.015f * scale, 0.008f, 0.020f);
            float hR = Mathf.Clamp(0.048f * scale, 0.022f, 0.064f);
            Vector3 P(float x, float y) => center + right * (x * scale) + up * (y * scale);
            void Seg(Vector3 a, Vector3 b, Color col, bool clip = false) =>
                AddRealNeonTube(glowB, clip ? clipBody : null, a, b, faceNormal, col, clip, cR, hR);
            void Ring(Vector3 cPt, float r, int sides, Color col, float phase = 0f)
            {
                for (int s = 0; s < sides; s++)
                {
                    float a0 = phase + (s / (float)sides) * Mathf.PI * 2f;
                    float a1 = phase + ((s + 1) / (float)sides) * Mathf.PI * 2f;
                    Seg(cPt + right * (Mathf.Cos(a0) * r * scale) + up * (Mathf.Sin(a0) * r * scale),
                        cPt + right * (Mathf.Cos(a1) * r * scale) + up * (Mathf.Sin(a1) * r * scale), col);
                }
            }

            int kind = Mod(shapeKind, 9);
            if (kind == 0)
            {
                // 0: Triple Chevron Arrows (>>>) + top/bottom guide rails
                Seg(P(-1.55f, 0.85f), P(1.55f, 0.85f), colB, withClips);
                Seg(P(-1.55f,-0.85f), P(1.55f,-0.85f), colB, withClips);
                for (int k = -1; k <= 1; k++)
                {
                    float cx = k * 0.92f;
                    Seg(P(cx - 0.30f, 0.62f), P(cx + 0.34f, 0.00f), colA);
                    Seg(P(cx - 0.30f,-0.62f), P(cx + 0.34f, 0.00f), colA);
                }
            }
            else if (kind == 1)
            {
                // 1: Neon Fish (curved body, tail fin, gill, eye, rising bubbles)
                float[] xs = { -1.35f, -0.68f, 0.20f, 0.85f, 1.48f };
                float[] ys = {  0.00f,  0.54f, 0.58f, 0.14f, 0.58f };
                for (int s = 0; s < xs.Length - 1; s++)
                {
                    Seg(P(xs[s],  ys[s]), P(xs[s + 1],  ys[s + 1]), colA, withClips && s == 1);
                    Seg(P(xs[s], -ys[s]), P(xs[s + 1], -ys[s + 1]), colA);
                }
                Seg(P(xs[4], ys[4]), P(xs[4], -ys[4]), colA);
                Seg(P(-0.46f, 0.34f), P(-0.34f, 0.00f), colB);
                Seg(P(-0.34f, 0.00f), P(-0.46f,-0.34f), colB);
                Ring(P(-0.84f, 0.14f), 0.10f, 6, colB);
                Ring(P(-1.60f, 0.44f), 0.11f, 6, colB);
                Ring(P(-1.72f, 0.74f), 0.08f, 6, colB);
            }
            else if (kind == 2)
            {
                // 2: Twin Flowing Waves
                const int segs = 10;
                for (int w = 0; w < 2; w++)
                {
                    Color wc = w == 0 ? colA : colB;
                    float ys = w == 0 ? 0.34f : -0.34f;
                    for (int s = 0; s < segs; s++)
                    {
                        float u0 = s / (float)segs;
                        float u1 = (s + 1) / (float)segs;
                        float x0 = Mathf.Lerp(-1.55f, 1.55f, u0);
                        float x1 = Mathf.Lerp(-1.55f, 1.55f, u1);
                        float y0 = ys + Mathf.Sin(u0 * Mathf.PI * 3.0f) * 0.42f;
                        float y1 = ys + Mathf.Sin(u1 * Mathf.PI * 3.0f) * 0.42f;
                        Seg(P(x0, y0), P(x1, y1), wc, withClips && s == 5);
                    }
                }
            }
            else if (kind == 3)
            {
                // 3: 5-Pointed Star inside octagonal halo
                Ring(P(0f, 0f), 1.15f, 8, colB, Mathf.PI * 0.125f);
                const int pts = 10;
                for (int s = 0; s < pts; s++)
                {
                    float a0 = Mathf.PI * 0.5f + (s / (float)pts) * Mathf.PI * 2f;
                    float a1 = Mathf.PI * 0.5f + ((s + 1) / (float)pts) * Mathf.PI * 2f;
                    float r0 = (s & 1) == 0 ? 0.96f : 0.39f;
                    float r1 = ((s + 1) & 1) == 0 ? 0.96f : 0.39f;
                    Seg(P(Mathf.Cos(a0) * r0, Mathf.Sin(a0) * r0), P(Mathf.Cos(a1) * r1, Mathf.Sin(a1) * r1), colA);
                }
            }
            else if (kind == 4)
            {
                // 4: Steaming Cup (cup + D-handle + saucer + 2 wavy steam wisps)
                Seg(P(-0.78f, 0.18f), P(0.62f, 0.18f), colA, withClips);
                Seg(P(-0.78f, 0.18f), P(-0.56f,-0.80f), colA);
                Seg(P( 0.62f, 0.18f), P( 0.40f,-0.80f), colA);
                Seg(P(-0.56f,-0.80f), P( 0.40f,-0.80f), colA);
                Seg(P( 0.62f, 0.04f), P( 1.04f,-0.10f), colA);
                Seg(P( 1.04f,-0.10f), P( 1.00f,-0.56f), colA);
                Seg(P( 1.00f,-0.56f), P( 0.48f,-0.64f), colA);
                Seg(P(-0.98f,-0.98f), P( 0.84f,-0.98f), colB, withClips);
                for (int st = 0; st < 2; st++)
                {
                    float sx = st == 0 ? -0.34f : 0.20f;
                    Seg(P(sx, 0.34f), P(sx + 0.14f, 0.66f), colB);
                    Seg(P(sx + 0.14f, 0.66f), P(sx - 0.10f, 0.96f), colB);
                    Seg(P(sx - 0.10f, 0.96f), P(sx + 0.08f, 1.24f), colB);
                }
            }
            else if (kind == 5)
            {
                // 5: Neon Bicycle (twin wheels, diamond frame, fork, handlebars, saddle)
                Ring(P(-0.88f, -0.34f), 0.52f, 8, colA);
                Ring(P( 0.88f, -0.34f), 0.52f, 8, colA);
                // Diamond frame + front fork + rear stays
                Seg(P(-0.88f, -0.34f), P(-0.10f, -0.34f), colB);
                Seg(P(-0.88f, -0.34f), P(-0.34f,  0.40f), colB, withClips);
                Seg(P(-0.10f, -0.34f), P(-0.34f,  0.40f), colB);
                Seg(P(-0.10f, -0.34f), P( 0.54f,  0.42f), colB);
                Seg(P(-0.34f,  0.40f), P( 0.54f,  0.42f), colB, withClips);
                Seg(P( 0.88f, -0.34f), P( 0.50f,  0.66f), colA);
                // Handlebars & saddle
                Seg(P( 0.36f,  0.66f), P( 0.72f,  0.64f), colA);
                Seg(P(-0.52f,  0.54f), P(-0.16f,  0.54f), colA);
                Seg(P(-0.34f,  0.40f), P(-0.34f,  0.54f), colB);
            }
            else if (kind == 6)
            {
                // 6: Scored Bakery Bread Loaf (oval dome + flat base + 3 diagonal crust scores)
                Seg(P(-1.05f, -0.36f), P( 1.05f, -0.36f), colA, withClips);
                Seg(P(-1.05f, -0.36f), P(-0.96f,  0.18f), colA);
                Seg(P(-0.96f,  0.18f), P(-0.46f,  0.54f), colA);
                Seg(P(-0.46f,  0.54f), P( 0.46f,  0.54f), colA);
                Seg(P( 0.46f,  0.54f), P( 0.96f,  0.18f), colA);
                Seg(P( 0.96f,  0.18f), P( 1.05f, -0.36f), colA);
                // 3 diagonal bakery crust slash marks
                Seg(P(-0.56f, 0.36f), P(-0.32f, -0.02f), colB);
                Seg(P(-0.08f, 0.40f), P( 0.16f, -0.02f), colB);
                Seg(P( 0.40f, 0.36f), P( 0.64f, -0.02f), colB);
            }
            else if (kind == 7)
            {
                // 7: 5-Petal Neon Flower + stem + twin leaves
                Ring(P(0f, 0.38f), 0.22f, 6, colB);
                for (int pt = 0; pt < 5; pt++)
                {
                    float a = Mathf.PI * 0.5f + (pt / 5f) * Mathf.PI * 2f;
                    Vector3 pc = P(Mathf.Cos(a) * 0.48f, 0.38f + Mathf.Sin(a) * 0.48f);
                    Ring(pc, 0.24f, 6, colA);
                }
                Seg(P(0f, 0.04f), P(0f, -0.96f), colB);
                Seg(P(0f, -0.46f), P(-0.44f, -0.24f), colB);
                Seg(P(0f, -0.60f), P( 0.44f, -0.38f), colB);
            }
            else
            {
                // 8: Neon Scissors (crossed blades + twin finger loops)
                Ring(P(-0.54f, -0.58f), 0.28f, 6, colB);
                Ring(P( 0.54f, -0.58f), 0.28f, 6, colB);
                Seg(P(-0.34f, -0.36f), P( 0.64f, 0.86f), colA);
                Seg(P( 0.34f, -0.36f), P(-0.64f, 0.86f), colA);
            }
        }

        // Helper: emits ONLY the visible faces of a building tier (skips hidden bottom AND awayFace!).
        static void AddVisibleTierBox(SceneryMeshBuilder b, float x0, float x1, float y0, float y1, float z0, float z1,
                                      int awayFace, Color botCol, Color midCol, Color topCol, bool addRoof)
        {
            // awayFace: 0=+Z, 1=-Z, 2=+X, 3=-X, -1=keep all 4 sides
            if (awayFace != 0)
                AddOutwardFaceQuad(b, new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), Vector3.forward, midCol, botCol, topCol);
            if (awayFace != 1)
                AddOutwardFaceQuad(b, new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), Vector3.back, midCol, botCol, topCol);
            if (awayFace != 2)
                AddOutwardFaceQuad(b, new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), Vector3.right, midCol, botCol, topCol);
            if (awayFace != 3)
                AddOutwardFaceQuad(b, new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), Vector3.left, midCol, botCol, topCol);
            if (addRoof)
                AddOutwardFaceQuad(b, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up, topCol);
        }

        // -------------------------------------------------------------------------------------
        //  3B. Row-1 Hero Real Skyscrapers — 3.2 m Floors, 12 cm Recessed Depth Windows with
        //      Ceiling-to-Floor Gradients + Blinds/Curtains/Plants/Shelves, Track-Facing Shopfronts,
        //      Glass Neon Roof/Corner Tubes on 1/3 of Towers & Wall-Mounted Neon Shape Signs
        // -------------------------------------------------------------------------------------

        static SkyscraperSet BuildRealRow1Skyscraper(int variant, bool roadOnZ, int neonColorIdx)
        {
            int v = Mod(variant, 6);
            int seed = 7103 + variant * 641 + (roadOnZ ? 0 : 97);
            bool isBalanced = LookSettings.Current == LookTier.Balanced;
            var body = new SceneryMeshBuilder();
            var winAll = new SceneryMeshBuilder(); // ALL warm & cool gradient rooms (brightness 0.4..1.4)
            var neonB = new SceneryMeshBuilder();  // ALL 3 cm core + coloured glow glass neon tubes

            // Exact same footprints & heights as 1.3 so layout & colliders remain identical.
            float[] widths  = { 12.6f,  9.8f, 14.4f, 11.4f, 15.0f, 10.6f };
            float[] depths  = { 11.4f,  9.4f, 11.8f, 11.2f, 12.0f, 10.4f };
            float[] heights = { 36.0f, 44.0f, 27.0f, 52.0f, 31.0f, 48.0f };

            float w0 = widths[v];
            float d0 = depths[v];
            float totalH = heights[v];

            const float floorH = 3.2f;
            float groundH = 3.8f;
            int podUpperFloors = Mathf.Max(1, Mathf.RoundToInt((Mathf.Clamp(totalH * 0.24f, 6.2f, 10.5f) - groundH) / floorH));
            float podH = groundH + podUpperFloors * floorH;
            int midFloors = Mathf.Max(3, Mathf.RoundToInt((totalH * (v == 2 ? 0.56f : 0.48f)) / floorH));
            float midH = midFloors * floorH;
            float remH = Mathf.Max(floorH * 2f, totalH - podH - midH);
            int topFloors = Mathf.Max(2, Mathf.RoundToInt(remH / floorH));
            float topH = topFloors * floorH;

            // Track-facing face: +Z (face 0) when roadOnZ, +X (face 2) when !roadOnZ.
            // Away face facing away from track: -Z (face 1) when roadOnZ, -X (face 3) when !roadOnZ.
            int roadFace = roadOnZ ? 0 : 2;
            int awayFace = roadOnZ ? 1 : 3;

            int[] mainSurfs = { RealLook.StainedWall, RealLook.RedBrick, RealLook.Plaster, RealLook.PaintedSteel, RealLook.RedBrick, RealLook.WornPlaster };
            int[] podSurfs  = { RealLook.StoneBlock,  RealLook.StainedWall, RealLook.StainedWall, RealLook.ConcreteFloor, RealLook.StainedWall, RealLook.ConcreteFloor };
            int[] topSurfs  = { RealLook.StainedWall, RealLook.Plaster, RealLook.WornPlaster, RealLook.PaintedSteel, RealLook.StainedWall, RealLook.PaintedSteel };

            Color[] facadeTints =
            {
                new Color(0.47f, 0.48f, 0.60f), // rain-darkened concrete slate
                new Color(0.60f, 0.40f, 0.42f), // wet dark brick
                new Color(0.55f, 0.52f, 0.62f), // rain-streaked plaster
                new Color(0.36f, 0.44f, 0.60f), // dark painted steel curtain wall
                new Color(0.57f, 0.42f, 0.43f), // weathered red-brown brick
                new Color(0.50f, 0.50f, 0.62f)  // dark slate plaster
            };
            Color baseCol   = facadeTints[v];
            Color darkCol   = Palette.Darker(baseCol, 0.36f);
            Color wetFoot   = Palette.Darker(baseCol, 0.50f);
            Color topCol    = Palette.Lighter(baseCol, 0.14f);
            Color ledgeCol  = new Color(0.28f, 0.30f, 0.36f);
            Color ledgeDark = new Color(0.16f, 0.18f, 0.23f);
            Color steelDark = new Color(0.14f, 0.17f, 0.22f);
            Color steelMid  = new Color(0.26f, 0.30f, 0.37f);

            Color neonA = NeonPaletteColor(neonColorIdx);
            Color neonCol2 = NeonPaletteColor(neonColorIdx + 1);
            bool hasTowerNeon = (v == 0 || v == 3); // 1/3 of towers get roof + vertical corner neon tubes!

            float hw0 = w0 * 0.5f;
            float hd0 = d0 * 0.5f;

            // Tier 1: Ground podium (skip hidden bottom face; keep away face bare single quad).
            SetSurf(body, podSurfs[v], 0.48f, false, 0.18f);
            AddVisibleTierBox(body, -hw0, hw0, -0.6f, podH, -hd0, hd0, awayFace: -1, wetFoot, baseCol, topCol, addRoof: true);

            // Projecting podium cornice ledge (only on the 3 visible sides, no hidden underside inside wall).
            SetSurf(body, RealLook.ConcreteFloor, 0.45f, false, 0.24f);
            GreenWorldMeshes.AddAxisBox(body, -(hw0 + 0.26f), hw0 + 0.26f, podH - 0.34f, podH + 0.12f,
                -(hd0 + 0.26f), hd0 + 0.26f, ledgeDark, ledgeCol, topCol, includeBottom: false);

            // Track-facing street-level shopfronts ONLY (with doors, steps, awnings, lit gradient show windows + icons!).
            AddRealStreetShopfrontFace(body, winAll, neonB, hw0, hd0, groundH, roadFace, seed + 31, v, neonA, neonCol2);

            // Tier 2: Main shaft (exact 3.2 m floors, NO hidden bottom face!).
            float hw1 = hw0 * (v == 1 ? 0.86f : 0.82f);
            float hd1 = hd0 * (v == 4 ? 0.86f : 0.82f);
            float offX1 = (v == 2) ? hw0 * 0.10f : ((v == 4) ? -hw0 * 0.08f : 0f);
            float y1 = podH;
            float y2 = podH + midH;

            SetSurf(body, mainSurfs[v], 0.50f, false, 0.06f);
            AddVisibleTierBox(body, offX1 - hw1, offX1 + hw1, y1, y2, -hd1, hd1, awayFace: -1, darkCol, baseCol, topCol, addRoof: true);

            // Subtle cornice setback ledge between Tier 2 and Tier 3.
            Color midCorniceCol = hasTowerNeon ? Color.Lerp(ledgeCol, neonA, 0.36f) : ledgeCol;
            SetSurf(body, RealLook.ConcreteFloor, hasTowerNeon ? 0.22f : 0.45f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(body, offX1 - hw1 - 0.24f, offX1 + hw1 + 0.24f, y2 - 0.30f, y2 + 0.16f,
                -(hd1 + 0.24f), hd1 + 0.24f, ledgeDark, midCorniceCol, topCol, includeBottom: false);

            // Tier 3: Upper setback crown (NO hidden bottom face!).
            float hw2 = hw1 * (v == 5 ? 0.62f : 0.72f);
            float hd2 = hd1 * (v == 5 ? 0.62f : 0.72f);
            float offX2 = offX1 + ((v == 0 || v == 3) ? 0f : (v == 2 ? -hw1 * 0.14f : hw1 * 0.10f));
            float y3 = y2 + topH;

            Color crownTopWall = hasTowerNeon ? Color.Lerp(topCol, neonA, 0.42f) : topCol;
            SetSurf(body, topSurfs[v], hasTowerNeon ? 0.28f : 0.50f, false, 0.04f);
            AddVisibleTierBox(body, offX2 - hw2, offX2 + hw2, y2, y3, -hd2, hd2, awayFace: -1, darkCol, baseCol, crownTopWall, addRoof: true);

            // Compact parapet fascia around roof edge (coloured neon wall-wash gradient when hasTowerNeon!).
            float parH = 0.85f;
            Color parFace = hasTowerNeon ? Color.Lerp(ledgeCol, neonA, 0.52f) : ledgeCol;
            SetSurf(body, RealLook.ConcreteFloor, hasTowerNeon ? 0.18f : 0.48f, false, 0.16f);
            AddVisibleTierBox(body, offX2 - hw2 - 0.06f, offX2 + hw2 + 0.06f, y3, y3 + parH, -hd2 - 0.06f, hd2 + 0.06f,
                awayFace: -1, ledgeDark, parFace, parFace, addRoof: false);

            // Tier 1 & Tier 2: REAL 12 cm recessed windows with frames, sash bars, vertical room gradients (0.4..1.4),
            // half-drawn blinds, curtain edges, potted plants & shelves — STRICTLY skipping awayFace!
            AddRealRecessedWindows(body, winAll, 0f, hw0, hd0, groundH, podH, floorH, awayFace, roadFace, seed + 17, isBalanced, withAC: true);
            AddRealRecessedWindows(body, winAll, offX1, hw1, hd1, y1, y2, floorH, awayFace, roadFace, seed + 131, isBalanced, withAC: !isBalanced);
            // Tier 3 (> 22 m up): lean grouped lit window bands (zero frames/sills, skips awayFace!).
            AddGroupedWindowsForTier(winAll, offX2, hw2, hd2, y2 + 0.6f, y3 - 0.4f, floorH, awayFace, seed + 257);

            // Real Glass Neon Tubes round roof edges & track-facing corners on 1/3 of towers (v == 0 || v == 3)!
            if (hasTowerNeon)
            {
                float ny = y3 + parH * 0.55f;
                float ox = hw2 + 0.10f;
                float oz = hd2 + 0.10f;
                // Segmented glass neon tubes round visible roof parapet edges!
                if (awayFace != 0) AddRealNeonTubeChain(neonB, body, new Vector3(offX2 - ox, ny,  oz), new Vector3(offX2 + ox, ny,  oz), Vector3.forward, neonA, 3.6f, 0.20f, 0.022f, 0.078f, !isBalanced);
                if (awayFace != 1) AddRealNeonTubeChain(neonB, body, new Vector3(offX2 + ox, ny, -oz), new Vector3(offX2 - ox, ny, -oz), Vector3.back,    neonA, 3.6f, 0.20f, 0.022f, 0.078f, !isBalanced);
                if (awayFace != 2) AddRealNeonTubeChain(neonB, body, new Vector3(offX2 + ox, ny,  oz), new Vector3(offX2 + ox, ny, -oz), Vector3.right,   neonA, 3.6f, 0.20f, 0.022f, 0.078f, !isBalanced);
                if (awayFace != 3) AddRealNeonTubeChain(neonB, body, new Vector3(offX2 - ox, ny, -oz), new Vector3(offX2 - ox, ny,  oz), Vector3.left,    neonA, 3.6f, 0.20f, 0.022f, 0.078f, !isBalanced);

                // Vertical glass neon tubes running down the two track-facing corners of the main shaft!
                if (roadOnZ)
                {
                    AddRealNeonTubeChain(neonB, body, new Vector3(offX1 - hw1 - 0.08f, y1 + 0.6f, hd1 + 0.08f), new Vector3(offX1 - hw1 - 0.08f, y2 - 0.4f, hd1 + 0.08f),
                        new Vector3(-0.7f, 0f, 0.7f), neonCol2, 4.2f, 0.22f, 0.020f, 0.072f, false);
                    AddRealNeonTubeChain(neonB, body, new Vector3(offX1 + hw1 + 0.08f, y1 + 0.6f, hd1 + 0.08f), new Vector3(offX1 + hw1 + 0.08f, y2 - 0.4f, hd1 + 0.08f),
                        new Vector3( 0.7f, 0f, 0.7f), neonCol2, 4.2f, 0.22f, 0.020f, 0.072f, false);
                }
                else
                {
                    AddRealNeonTubeChain(neonB, body, new Vector3(offX1 + hw1 + 0.08f, y1 + 0.6f, -hd1 - 0.08f), new Vector3(offX1 + hw1 + 0.08f, y2 - 0.4f, -hd1 - 0.08f),
                        new Vector3(0.7f, 0f, -0.7f), neonCol2, 4.2f, 0.22f, 0.020f, 0.072f, false);
                    AddRealNeonTubeChain(neonB, body, new Vector3(offX1 + hw1 + 0.08f, y1 + 0.6f,  hd1 + 0.08f), new Vector3(offX1 + hw1 + 0.08f, y2 - 0.4f,  hd1 + 0.08f),
                        new Vector3(0.7f, 0f,  0.7f), neonCol2, 4.2f, 0.22f, 0.020f, 0.072f, false);
                }
            }

            // Big facade-mounted neon shape sign (arrow, fish, wave, star, cup, bicycle) on track-facing front of half the Row-1 towers!
            if (v == 0 || v == 2 || v == 4)
            {
                int shapeKind = Mod(v + neonColorIdx * 2, 6);
                float signY = podH + 2.4f;
                Vector3 sCtr, sRgt, sNrm;
                if (roadOnZ)
                {
                    sNrm = Vector3.forward;
                    sRgt = Vector3.right;
                    sCtr = new Vector3(offX1, signY, hd1 + 0.04f);
                }
                else
                {
                    sNrm = Vector3.right;
                    sRgt = Vector3.back;
                    sCtr = new Vector3(offX1 + hw1 + 0.04f, signY, 0f);
                }
                // Soft coloured shine on the wall right behind the big neon shape sign (3x3 vertex colour gradient)!
                AddWallGlowGrid(body, sCtr + sNrm * 0.02f, sRgt, Vector3.up, sNrm, 2.55f, 1.95f, baseCol, neonA, 0.56f, mainSurfs[v]);
                AddShapeNeonIcon(neonB, body, sCtr + sNrm * 0.16f, sRgt, Vector3.up, sNrm, 1.15f, shapeKind, neonA, neonCol2, withClips: !isBalanced);
            }

            // Rainwater downspout on one visible corner + external steel fire escape on variants 1 & 4!
            if (!isBalanced)
            {
                SetSurf(body, RealLook.RustMetal, 0.35f, false, 0.18f);
                Vector3 pipeBot = roadOnZ ? new Vector3(hw0 + 0.07f, 0.15f, hd0 - 0.45f) : new Vector3(hw0 - 0.45f, 0.15f, hd0 + 0.07f);
                AddFlangedPipe(body, pipeBot, pipeBot + Vector3.up * (podH - 0.30f), 0.07f, 2, steelDark, steelMid);
            }
            if (v == 1 || v == 4)
            {
                // Keep fire escape on a flanking side visible from the track (never on awayFace!).
                int fireLevels = Mathf.Min(isBalanced ? 2 : 3, midFloors - 1);
                if (roadOnZ)
                    AddRealFireEscape(body, offX1 + hw1, y1 + floorH, fireLevels, floorH, hd1 * 0.50f);
            }

            // Rooftop penthouse, water tank & mast.
            float roofTop = y3 + parH;
            float mechW = hw2 * 0.44f;
            float mechD = hd2 * 0.40f;
            float mechH = 2.2f + (v % 3) * 0.45f;
            SetSurf(body, RealLook.StainedWall, 0.48f, false, 0.16f);
            AddVisibleTierBox(body, offX2 - mechW, offX2 + mechW * 0.6f, y3, y3 + mechH, -mechD, mechD * 0.6f, -1, ledgeDark, ledgeCol, topCol, true);

            if (v == 0 || v == 2 || v == 4)
            {
                AddRealRooftopWaterTank(body, new Vector3(offX2 + hw2 * 0.32f, y3, hd2 * 0.24f), scale: 0.96f, segs: isBalanced ? 6 : 8);
                roofTop = Mathf.Max(roofTop, y3 + 6.2f);
            }
            if (v == 1 || v == 3 || v == 5)
            {
                float mastH = (v == 3 || v == 5) ? 9.8f : 7.0f;
                AddRealRooftopMast(body, neonB, new Vector3(offX2 - hw2 * 0.18f, y3 + mechH, -hd2 * 0.12f), mastH);
                roofTop = Mathf.Max(roofTop, y3 + mechH + mastH);
            }

            return new SkyscraperSet
            {
                Body = body.ToMesh("SkyRow1Body_" + v + "|R"),
                WinWarm = winAll.TriangleCount > 0 ? winAll.ToMesh("SkyRow1Win_" + v + "|R") : null,
                WinCool = null, // All warm & cool rooms unified in WinWarm via vertex colours!
                AccentNeon = neonB.TriangleCount > 0 ? neonB.ToMesh("SkyRow1Neon_" + v + "|R") : null,
                HalfW = hw0,
                HalfD = hd0,
                TotalH = roofTop
            };
        }

        // -------------------------------------------------------------------------------------
        //  3C. Mid-Row & Far Skyscrapers (Behind Row 1 & >60 m):
        //      1 quad per visible side, grouped lit window quads, ZERO frames/sills,
        //      NOTHING on awayFace facing away from track, ZERO hidden faces! (~85-160 verts!)
        // -------------------------------------------------------------------------------------

        static SkyscraperSet BuildRealMidSkyscraper(int variant, int awayFace, int neonColorIdx)
        {
            int v = Mod(variant, 6);
            int seed = 7919 + v * 521 + awayFace * 37;
            var body = new SceneryMeshBuilder();
            var winAll = new SceneryMeshBuilder();
            var neonB = new SceneryMeshBuilder();

            float[] widths  = { 12.6f,  9.8f, 14.4f, 11.4f, 15.0f, 10.6f };
            float[] depths  = { 11.4f,  9.4f, 11.8f, 11.2f, 12.0f, 10.4f };
            float[] heights = { 36.0f, 44.0f, 27.0f, 52.0f, 31.0f, 48.0f };
            int[] surfs = { RealLook.StainedWall, RealLook.RedBrick, RealLook.Plaster, RealLook.PaintedSteel, RealLook.RedBrick, RealLook.WornPlaster };
            Color[] tints =
            {
                new Color(0.43f, 0.44f, 0.57f), new Color(0.54f, 0.37f, 0.40f),
                new Color(0.50f, 0.48f, 0.58f), new Color(0.33f, 0.41f, 0.57f),
                new Color(0.52f, 0.39f, 0.41f), new Color(0.46f, 0.46f, 0.58f)
            };

            float hw0 = widths[v] * 0.5f;
            float hd0 = depths[v] * 0.5f;
            float totalH = heights[v];
            float y1 = totalH * 0.62f;
            float hw1 = hw0 * 0.74f;
            float hd1 = hd0 * 0.74f;
            float offX1 = (v == 2) ? hw0 * 0.10f : ((v == 4) ? -hw0 * 0.08f : 0f);

            Color baseCol = tints[v];
            Color darkCol = Palette.Darker(baseCol, 0.38f);
            Color topCol  = Palette.Lighter(baseCol, 0.14f);
            Color neonA   = NeonPaletteColor(neonColorIdx);
            bool hasRoofNeon = (v == 0 || v == 3); // 1/3 of towers!
            Color crownCol = hasRoofNeon ? Color.Lerp(topCol, neonA, 0.38f) : topCol;

            // Literally 1 quad per visible side per tier — NOTHING on awayFace, NO hidden bottom faces!
            SetSurf(body, surfs[v], 0.48f, false, 0.12f);
            AddVisibleTierBox(body, -hw0, hw0, -0.5f, y1, -hd0, hd0, awayFace, darkCol, baseCol, topCol, addRoof: true);
            AddVisibleTierBox(body, offX1 - hw1, offX1 + hw1, y1, totalH, -hd1, hd1, awayFace, darkCol, baseCol, crownCol, addRoof: true);

            // Grouped lit window bands (1 quad per whole lit window group — zero frames/sills!).
            AddGroupedWindowsForTier(winAll, 0f, hw0, hd0, 3.6f, y1 - 0.8f, 3.2f, awayFace, seed + 19);
            AddGroupedWindowsForTier(winAll, offX1, hw1, hd1, y1 + 0.8f, totalH - 0.8f, 3.2f, awayFace, seed + 83);

            // Sleek rooftop neon edge glass tube on 1/3 of mid-city towers!
            if (hasRoofNeon)
            {
                float ny = totalH - 0.18f;
                float ox = hw1 + 0.08f;
                float oz = hd1 + 0.08f;
                if (awayFace != 0) AddRealNeonTube(neonB, null, new Vector3(offX1 - ox, ny,  oz), new Vector3(offX1 + ox, ny,  oz), Vector3.forward, neonA, false, 0.028f, 0.10f);
                if (awayFace != 1) AddRealNeonTube(neonB, null, new Vector3(offX1 + ox, ny, -oz), new Vector3(offX1 - ox, ny, -oz), Vector3.back,    neonA, false, 0.028f, 0.10f);
                if (awayFace != 2) AddRealNeonTube(neonB, null, new Vector3(offX1 + ox, ny,  oz), new Vector3(offX1 + ox, ny, -oz), Vector3.right,   neonA, false, 0.028f, 0.10f);
                if (awayFace != 3) AddRealNeonTube(neonB, null, new Vector3(offX1 - ox, ny, -oz), new Vector3(offX1 - ox, ny,  oz), Vector3.left,    neonA, false, 0.028f, 0.10f);
            }

            return new SkyscraperSet
            {
                Body = body.ToMesh("SkyMidBody_" + v + "|R"),
                WinWarm = winAll.TriangleCount > 0 ? winAll.ToMesh("SkyMidWin_" + v + "|R") : null,
                WinCool = null,
                AccentNeon = neonB.TriangleCount > 0 ? neonB.ToMesh("SkyMidNeon_" + v + "|R") : null,
                HalfW = hw0,
                HalfD = hd0,
                TotalH = totalH
            };
        }

        static SkyscraperSet BuildRealFarSkyscraper(int variant, int awayFace)
        {
            int v = Mod(variant, 6);
            int seed = 8629 + v * 419 + awayFace * 29;
            var body = new SceneryMeshBuilder();
            var winAll = new SceneryMeshBuilder();
            var neonB = new SceneryMeshBuilder();

            float[] widths  = { 12.6f,  9.8f, 14.4f, 11.4f, 15.0f, 10.6f };
            float[] depths  = { 11.4f,  9.4f, 11.8f, 11.2f, 12.0f, 10.4f };
            float[] heights = { 36.0f, 44.0f, 27.0f, 52.0f, 31.0f, 48.0f };
            int[] surfs = { RealLook.StainedWall, RealLook.RedBrick, RealLook.Plaster, RealLook.PaintedSteel, RealLook.StainedWall, RealLook.WornPlaster };

            float hw = widths[v] * 0.5f;
            float hd = depths[v] * 0.5f;
            float totalH = heights[v];
            Color baseCol = new Color(0.40f, 0.41f, 0.55f);
            Color darkCol = new Color(0.26f, 0.27f, 0.39f);
            Color topCol  = new Color(0.48f, 0.49f, 0.62f);

            // Ultra-lean single tower box: 1 quad per visible side (3 sides + roof = 4 quads = 16 verts!).
            SetSurf(body, surfs[v], 0.45f, false, 0.16f);
            AddVisibleTierBox(body, -hw, hw, -0.8f, totalH, -hd, hd, awayFace, darkCol, baseCol, topCol, addRoof: true);

            // Grouped lit window bands (only ~6-9 quads per far tower!).
            AddGroupedWindowsForTier(winAll, 0f, hw, hd, 4.5f, totalH - 1.5f, 4.8f, awayFace, seed + 13);

            // Slim neon rooftop crown bar on 1/3 of far skyline towers!
            if (v == 0 || v == 3)
            {
                Color nc = NeonPaletteColor(v == 0 ? 0 : 1);
                float ny = totalH - 0.25f;
                float ox = hw + 0.10f;
                float oz = hd + 0.10f;
                if (awayFace != 0) AddOutwardFaceQuad(neonB, new Vector3(-ox, ny - 0.14f,  oz), new Vector3( ox, ny - 0.14f,  oz), new Vector3( ox, ny + 0.14f,  oz), new Vector3(-ox, ny + 0.14f,  oz), Vector3.forward, nc);
                if (awayFace != 1) AddOutwardFaceQuad(neonB, new Vector3( ox, ny - 0.14f, -oz), new Vector3(-ox, ny - 0.14f, -oz), new Vector3(-ox, ny + 0.14f, -oz), new Vector3( ox, ny + 0.14f, -oz), Vector3.back,    nc);
                if (awayFace != 2) AddOutwardFaceQuad(neonB, new Vector3( ox, ny - 0.14f,  oz), new Vector3( ox, ny - 0.14f, -oz), new Vector3( ox, ny + 0.14f, -oz), new Vector3( ox, ny + 0.14f,  oz), Vector3.right,   nc);
                if (awayFace != 3) AddOutwardFaceQuad(neonB, new Vector3(-ox, ny - 0.14f, -oz), new Vector3(-ox, ny - 0.14f,  oz), new Vector3(-ox, ny + 0.14f,  oz), new Vector3(-ox, ny + 0.14f, -oz), Vector3.left,    nc);
            }

            return new SkyscraperSet
            {
                Body = body.ToMesh("SkyFarBody_" + v + "|R"),
                WinWarm = winAll.TriangleCount > 0 ? winAll.ToMesh("SkyFarWin_" + v + "|R") : null,
                WinCool = null,
                AccentNeon = neonB.TriangleCount > 0 ? neonB.ToMesh("SkyFarNeon_" + v + "|R") : null,
                HalfW = hw,
                HalfD = hd,
                TotalH = totalH
            };
        }

        // Grouped lit window bands for Mid/Far/Upper tiers: 1 quad covers a whole lit group of rooms!
        static void AddGroupedWindowsForTier(SceneryMeshBuilder winB, float centerX, float halfW, float halfD,
                                             float minY, float maxY, float stepY, int awayFace, int seed)
        {
            if (maxY - minY < 2.2f) return;
            int rows = Mathf.Max(1, Mathf.FloorToInt((maxY - minY) / stepY));
            float winH = Mathf.Min(1.65f, stepY * 0.48f);
            SetSurf(winB, RealLook.Shutter, 0.12f, false, 0.0f);

            for (int f = 0; f < 4; f++)
            {
                if (f == awayFace) continue;
                bool onZ = (f == 0 || f == 1);
                float sgn = (f == 0 || f == 2) ? 1f : -1f;
                Vector3 nrm = f == 0 ? Vector3.forward : (f == 1 ? Vector3.back : (f == 2 ? Vector3.right : Vector3.left));
                float halfSpan = onZ ? halfW : halfD;
                float wallPos = onZ ? (sgn * halfD) : (centerX + sgn * halfW);

                for (int r = 0; r < rows; r++)
                {
                    float rowH = SceneryNoise.Hash(r + f * 31, seed, 17);
                    if (rowH < 0.36f) continue; // ~64% of rows have 1 lit group covering ~50% width => ~32-35% total lit!

                    float y0 = minY + r * stepY + 0.65f;
                    float y1 = Mathf.Min(maxY - 0.25f, y0 + winH);
                    if (y1 - y0 < 0.65f) continue;

                    float uStart = Mathf.Lerp(-halfSpan + 0.7f, 0.0f, SceneryNoise.Hash(r, f * 13, seed + 41));
                    float groupW = Mathf.Lerp(halfSpan * 0.55f, halfSpan * 1.15f, SceneryNoise.Hash(r, f * 19, seed + 59));
                    float uEnd = Mathf.Min(halfSpan - 0.7f, uStart + groupW);
                    if (uEnd - uStart < 1.2f) continue;

                    Color ceilCol, floorCol;
                    PickRealRoomGradient(SceneryNoise.Hash(r * 7, f * 11, seed + 97), SceneryNoise.Hash(r * 3, f * 17, seed + 131), out ceilCol, out floorCol);

                    if (onZ)
                    {
                        float z = wallPos + sgn * 0.05f;
                        AddOutwardFaceQuad(winB,
                            new Vector3(centerX + uStart, y0, z), new Vector3(centerX + uEnd, y0, z),
                            new Vector3(centerX + uEnd,   y1, z), new Vector3(centerX + uStart, y1, z),
                            nrm, ceilCol, floorCol, ceilCol);
                    }
                    else
                    {
                        float x = wallPos + sgn * 0.05f;
                        AddOutwardFaceQuad(winB,
                            new Vector3(x, y0, uStart), new Vector3(x, y0, uEnd),
                            new Vector3(x, y1, uEnd),   new Vector3(x, y1, uStart),
                            nrm, ceilCol, floorCol, ceilCol);
                    }
                }
            }
            winB.Surface = 0;
        }

        // Track-facing street-level shopfront on Row-1 skyscrapers: recessed door, entrance steps,
        // sloped wet Linen awning, lit show window with gradient + geometric shape icon (cup/bread/flower/bicycle/scissors)!
        static void AddRealStreetShopfrontFace(SceneryMeshBuilder body, SceneryMeshBuilder winB, SceneryMeshBuilder neonB,
                                               float hw, float hd, float groundH, int roadFace, int seed, int variant,
                                               Color neonA, Color neonCol2)
        {
            bool onZ = (roadFace == 0);
            Vector3 nrm = onZ ? Vector3.forward : Vector3.right;
            Vector3 rgt = onZ ? Vector3.right : Vector3.back;
            float halfSpan = onZ ? hw : hd;
            float wallOut = onZ ? hd : hw;

            Color frameDark  = new Color(0.11f, 0.13f, 0.18f);
            Color frameMid   = new Color(0.24f, 0.27f, 0.34f);
            Color stepCol    = new Color(0.32f, 0.33f, 0.37f);
            Color stepDark   = new Color(0.18f, 0.19f, 0.23f);
            Color doorCol    = new Color(0.14f, 0.12f, 0.12f);
            Color shutterTop = new Color(0.34f, 0.37f, 0.43f);
            Color shutterBot = new Color(0.20f, 0.22f, 0.27f);
            Color[] awningCols =
            {
                new Color(0.46f, 0.14f, 0.18f), // burgundy
                new Color(0.12f, 0.30f, 0.36f), // deep teal
                new Color(0.16f, 0.20f, 0.36f), // navy
                new Color(0.40f, 0.28f, 0.14f)  // warm ochre
            };

            Vector3 WPt(float u, float y, float d) => rgt * u + Vector3.up * y + nrm * (wallOut + d);

            int bays = Mathf.Clamp(Mathf.RoundToInt((halfSpan * 2f) / 4.2f), 2, 3);
            float baySpan = (halfSpan * 2f - 1.0f) / bays;
            // Shop icon kinds: 4=Cup, 6=Bread, 7=Flower, 5=Bicycle, 8=Scissors!
            int[] shopIcons = { 4, 6, 7, 5, 8 };

            for (int bIdx = 0; bIdx < bays; bIdx++)
            {
                float u0 = -halfSpan + 0.5f + bIdx * baySpan + 0.14f;
                float u1 = -halfSpan + 0.5f + (bIdx + 1) * baySpan - 0.14f;
                float bayW = u1 - u0;
                float roll = SceneryNoise.Hash(bIdx, variant, seed + 7);
                bool closed = roll < 0.22f; // ~78% open glowing street shops!

                // Plain dark metal shop fascia header (no text!).
                SetSurf(body, RealLook.PaintedSteel, 0.34f, false, 0.18f);
                AddOutwardFaceQuad(body, WPt(u0, groundH - 0.58f, 0.14f), WPt(u1, groundH - 0.58f, 0.14f),
                    WPt(u1, groundH - 0.14f, 0.14f), WPt(u0, groundH - 0.14f, 0.14f), nrm, frameMid, frameDark, frameMid);

                if (closed)
                {
                    SetSurf(body, RealLook.Shutter, 0.50f, false, 0.16f);
                    AddOutwardFaceQuad(body, WPt(u0, 0.12f, 0.03f), WPt(u1, 0.12f, 0.03f),
                        WPt(u1, groundH - 0.58f, 0.03f), WPt(u0, groundH - 0.58f, 0.03f), nrm, shutterTop, shutterBot, shutterTop);
                    continue;
                }

                // Split bay: entrance door + concrete step on right (0.95 m), large lit show window on left!
                float doorU0 = u1 - Mathf.Min(1.02f, bayW * 0.32f);
                float winU1  = doorU0 - 0.12f;

                // Recessed shop entrance door + 2 concrete entrance steps meeting pavement!
                SetSurf(body, RealLook.Planks, 0.35f, true, 0.28f);
                AddOutwardFaceQuad(body, WPt(doorU0 + 0.04f, 0.26f, 0.02f), WPt(u1 - 0.04f, 0.26f, 0.02f),
                    WPt(u1 - 0.04f, 2.38f, 0.02f), WPt(doorU0 + 0.04f, 2.38f, 0.02f), nrm, doorCol);
                // Small warm transom pane over door.
                AddOutwardFaceQuad(winB, WPt(doorU0 + 0.06f, 2.46f, 0.03f), WPt(u1 - 0.06f, 2.46f, 0.03f),
                    WPt(u1 - 0.06f, groundH - 0.66f, 0.03f), WPt(doorU0 + 0.06f, groundH - 0.66f, 0.03f),
                    nrm, new Color(0.95f, 0.80f, 0.58f), new Color(0.65f, 0.52f, 0.38f), new Color(0.95f, 0.80f, 0.58f));
                // Concrete entrance steps projecting out onto pavement.
                SetSurf(body, RealLook.StoneBlock, 0.45f, false, 0.20f);
                AddOutwardFaceQuad(body, WPt(doorU0, 0.26f, 0.02f), WPt(u1, 0.26f, 0.02f), WPt(u1, 0.26f, 0.36f), WPt(doorU0, 0.26f, 0.36f), Vector3.up, stepCol);
                AddOutwardFaceQuad(body, WPt(doorU0, 0.00f, 0.36f), WPt(u1, 0.00f, 0.36f), WPt(u1, 0.26f, 0.36f), WPt(doorU0, 0.26f, 0.36f), nrm, stepDark);
                AddOutwardFaceQuad(body, WPt(doorU0, 0.13f, 0.36f), WPt(u1, 0.13f, 0.36f), WPt(u1, 0.13f, 0.62f), WPt(doorU0, 0.13f, 0.62f), Vector3.up, stepCol);
                AddOutwardFaceQuad(body, WPt(doorU0, 0.00f, 0.62f), WPt(u1, 0.00f, 0.62f), WPt(u1, 0.13f, 0.62f), WPt(doorU0, 0.13f, 0.62f), nrm, stepDark);

                // Recessed lit shop show window (ceiling warm/cool gradient + dark stall riser underneath!).
                bool warmShop = SceneryNoise.Hash(bIdx, variant * 7, seed + 41) > 0.28f;
                Color sCeil  = warmShop ? new Color(1.00f, 0.88f, 0.68f) : new Color(0.76f, 0.90f, 1.00f);
                Color sFloor = warmShop ? new Color(0.62f, 0.48f, 0.34f) : new Color(0.46f, 0.56f, 0.66f);
                AddOutwardFaceQuad(winB, WPt(u0 + 0.05f, 0.52f, 0.02f), WPt(winU1 - 0.05f, 0.52f, 0.02f),
                    WPt(winU1 - 0.05f, groundH - 0.66f, 0.02f), WPt(u0 + 0.05f, groundH - 0.66f, 0.02f),
                    nrm, sCeil, sFloor, sCeil);

                // 12 cm shopframe reveal sill + side jambs around the show window!
                SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.22f);
                AddOutwardFaceQuad(body, WPt(u0, 0.52f, 0.02f), WPt(winU1, 0.52f, 0.02f), WPt(winU1, 0.52f, 0.16f), WPt(u0, 0.52f, 0.16f), Vector3.up, frameMid);
                AddOutwardFaceQuad(body, WPt(u0, 0.05f, 0.16f), WPt(winU1, 0.05f, 0.16f), WPt(winU1, 0.52f, 0.16f), WPt(u0, 0.52f, 0.16f), nrm, frameDark);
                AddOutwardFaceQuad(body, WPt(u0, 0.52f, 0.02f), WPt(u0, 0.52f, 0.14f), WPt(u0, groundH - 0.62f, 0.14f), WPt(u0, groundH - 0.62f, 0.02f), rgt, frameDark);
                AddOutwardFaceQuad(body, WPt(winU1, 0.52f, 0.14f), WPt(winU1, 0.52f, 0.02f), WPt(winU1, groundH - 0.62f, 0.02f), WPt(winU1, groundH - 0.62f, 0.14f), -rgt, frameDark);

                // Crisp hanging neon shape icon inside the shop show window (cup, bread, flower, bicycle, scissors)!
                int iconKind = shopIcons[Mod(variant + bIdx * 2, shopIcons.Length)];
                Vector3 iconCtr = WPt((u0 + winU1) * 0.5f, 1.82f, 0.08f);
                AddShapeNeonIcon(neonB, null, iconCtr, rgt, Vector3.up, nrm, 0.42f, iconKind, neonA, neonCol2, withClips: false);

                // Sloped wet fabric shop awning projecting over the sidewalk!
                Color awCol  = awningCols[Mod(variant + bIdx, awningCols.Length)];
                Color awDark = Palette.Darker(awCol, 0.34f);
                float awTopY   = groundH - 0.58f;
                float awFrontY = awTopY - 0.54f;
                SetSurf(body, RealLook.Linen, 0.15f, false, 0.08f);
                AddOutwardFaceQuad(body, WPt(u0, awTopY, 0.04f), WPt(u1, awTopY, 0.04f), WPt(u1, awFrontY, 1.18f), WPt(u0, awFrontY, 1.18f),
                    (Vector3.up + nrm * 0.5f).normalized, awCol, awDark, awCol);
                SetSurf(body, RealLook.Linen, 0.15f, false, 0.44f);
                AddOutwardFaceQuad(body, WPt(u0, awTopY, 0.04f), WPt(u0, awFrontY, 1.18f), WPt(u1, awFrontY, 1.18f), WPt(u1, awTopY, 0.04f),
                    (Vector3.down - nrm * 0.3f).normalized, awDark);
                SetSurf(body, RealLook.Linen, 0.15f, false, 0.16f);
                AddOutwardFaceQuad(body, WPt(u0, awFrontY - 0.22f, 1.18f), WPt(u1, awFrontY - 0.22f, 1.18f),
                    WPt(u1, awFrontY, 1.18f), WPt(u0, awFrontY, 1.18f), nrm, awDark);
            }
        }

        // 12 cm recessed windows on Row-1 buildings (visible faces ONLY, zero hidden faces!):
        // vertical ceiling-to-floor brightness gradient (0.4..1.4), ~35% lit in warm & cool tones,
        // sash frame bars, half-drawn blinds, curtain edges, potted plant & shelf silhouettes!
        static void AddRealRecessedWindows(SceneryMeshBuilder body, SceneryMeshBuilder winB,
                                           float centerX, float halfW, float halfD,
                                           float minY, float maxY, float floorH,
                                           int awayFace, int roadFace, int seed, bool isBalanced, bool withAC)
        {
            if (maxY - minY < 2.2f) return;
            int floors = Mathf.Max(1, Mathf.FloorToInt((maxY - minY) / floorH));
            float bayPitch = isBalanced ? 3.55f : 3.25f;

            Color frameCol  = new Color(0.11f, 0.13f, 0.18f);
            Color sillCol   = new Color(0.30f, 0.32f, 0.38f);
            Color jambCol   = new Color(0.17f, 0.19f, 0.24f);
            Color darkGlass = new Color(0.04f, 0.06f, 0.11f);
            Color blindCol  = new Color(0.24f, 0.25f, 0.29f);
            Color curtCol   = new Color(0.28f, 0.21f, 0.19f);
            Color silDark   = new Color(0.08f, 0.09f, 0.11f);
            Color acDark    = new Color(0.17f, 0.19f, 0.24f);
            Color acLight   = new Color(0.35f, 0.37f, 0.42f);

            const float recessD = 0.12f; // Exact 12 cm architectural window recess!

            for (int f = 0; f < 4; f++)
            {
                if (f == awayFace) continue; // NOTHING on sides facing away from the track!
                bool isHeroFace = (f == roadFace);
                bool onZ = (f == 0 || f == 1);
                float sgn = (f == 0 || f == 2) ? 1f : -1f;
                Vector3 nrm = f == 0 ? Vector3.forward : (f == 1 ? Vector3.back : (f == 2 ? Vector3.right : Vector3.left));
                Vector3 rgt = f == 0 ? Vector3.right   : (f == 1 ? Vector3.left : (f == 2 ? Vector3.back  : Vector3.forward));
                float halfSpan = onZ ? halfW : halfD;
                Vector3 faceBase = onZ ? new Vector3(centerX, 0f, sgn * halfD) : new Vector3(centerX + sgn * halfW, 0f, 0f);

                int cols = Mathf.Max(2, Mathf.FloorToInt((halfSpan * 2f - 1.2f) / bayPitch));
                float pad = 0.65f;
                float span = (halfSpan * 2f - pad * 2f) / cols;
                float winW = span * 0.58f;
                float winH = 1.72f;

                Vector3 Pt(float u, float y, float d) => faceBase + rgt * u + Vector3.up * y + nrm * d;

                for (int r = 0; r < floors; r++)
                {
                    float y0 = minY + r * floorH + 0.84f;
                    float y1 = Mathf.Min(maxY - 0.30f, y0 + winH);
                    if (y1 - y0 < 0.80f) continue;

                    float floorAct = SceneryNoise.Hash(r, seed + f * 7, 19);

                    for (int c = 0; c < cols; c++)
                    {
                        float uc = -halfSpan + pad + (c + 0.5f) * span;
                        float u0 = uc - winW * 0.5f;
                        float u1 = uc + winW * 0.5f;

                        // ~35% lit rooms (thresholds average ~0.65 -> 35% lit).
                        float hLit = SceneryNoise.Hash(c + f * 37, r * 13, seed + 71);
                        float thresh = Mathf.Lerp(0.75f, 0.55f, floorAct);
                        bool isLit = hLit > thresh;

                        // Full 12 cm 3D recessed pocket on hero face + all lit windows on flanks!
                        bool fullRecess = isHeroFace || (isLit && !isBalanced);

                        if (fullRecess)
                        {
                            // Top shaded lintel soffit (12 cm deep, facing down)
                            SetSurf(body, RealLook.ConcreteFloor, 0.42f, false, 0.48f);
                            AddOutwardFaceQuad(body, Pt(u0, y1, 0.005f), Pt(u1, y1, 0.005f), Pt(u1, y1, recessD), Pt(u0, y1, recessD), Vector3.down, frameCol);
                            // Projecting bottom concrete sill (13.5 cm deep, facing up + front nose)
                            SetSurf(body, RealLook.ConcreteFloor, 0.46f, false, 0.14f);
                            AddOutwardFaceQuad(body, Pt(u0 - 0.05f, y0, 0.005f), Pt(u1 + 0.05f, y0, 0.005f), Pt(u1 + 0.05f, y0, recessD + 0.015f), Pt(u0 - 0.05f, y0, recessD + 0.015f), Vector3.up, sillCol);
                            AddOutwardFaceQuad(body, Pt(u0 - 0.05f, y0 - 0.07f, recessD + 0.015f), Pt(u1 + 0.05f, y0 - 0.07f, recessD + 0.015f), Pt(u1 + 0.05f, y0, recessD + 0.015f), Pt(u0 - 0.05f, y0, recessD + 0.015f), nrm, sillCol, frameCol, sillCol);
                            // Left & right 12 cm inner jamb reveals
                            SetSurf(body, RealLook.PaintedSteel, 0.30f, false, 0.30f);
                            AddOutwardFaceQuad(body, Pt(u0, y0, 0.005f), Pt(u0, y0, recessD), Pt(u0, y1, recessD), Pt(u0, y1, 0.005f),  rgt, jambCol);
                            AddOutwardFaceQuad(body, Pt(u1, y0, recessD), Pt(u1, y0, 0.005f), Pt(u1, y1, 0.005f), Pt(u1, y1, recessD), -rgt, jambCol);
                        }
                        else
                        {
                            // Lean 1-quad dark frame backing for secondary unlit flank windows
                            SetSurf(body, RealLook.PaintedSteel, 0.30f, false, 0.32f);
                            AddOutwardFaceQuad(body, Pt(u0 - 0.05f, y0 - 0.05f, 0.010f), Pt(u1 + 0.05f, y0 - 0.05f, 0.010f),
                                Pt(u1 + 0.05f, y1 + 0.05f, 0.010f), Pt(u0 - 0.05f, y1 + 0.05f, 0.010f), nrm, frameCol);
                        }

                        if (isLit)
                        {
                            // Lit room glass set 12 cm back inside reveal with vertical ceiling-to-floor gradient (0.4..1.4)!
                            Color ceilCol, floorCol;
                            PickRealRoomGradient(SceneryNoise.Hash(c * 3 + f * 17, r * 7, seed + 211),
                                SceneryNoise.Hash(c * 5 + f * 11, r * 13, seed + 263), out ceilCol, out floorCol);
                            AddOutwardFaceQuad(winB, Pt(u0, y0, 0.014f), Pt(u1, y0, 0.014f), Pt(u1, y1, 0.014f), Pt(u0, y1, 0.014f),
                                nrm, ceilCol, floorCol, ceilCol);

                            // Sash window bars: vertical center mullion + optional horizontal transom bar!
                            SetSurf(body, RealLook.PaintedSteel, 0.25f, false, 0.32f);
                            AddOutwardFaceQuad(body, Pt(uc - 0.03f, y0, 0.048f), Pt(uc + 0.03f, y0, 0.048f),
                                Pt(uc + 0.03f, y1, 0.048f), Pt(uc - 0.03f, y1, 0.048f), nrm, frameCol);
                            if (((c + r) & 1) == 0)
                            {
                                float ym = Mathf.Lerp(y0, y1, 0.62f);
                                AddOutwardFaceQuad(body, Pt(u0, ym - 0.026f, 0.048f), Pt(u1, ym - 0.026f, 0.048f),
                                    Pt(u1, ym + 0.026f, 0.048f), Pt(u0, ym + 0.026f, 0.048f), nrm, frameCol);
                            }

                            // Interior lived-in silhouettes right inside the glass (blinds, curtain edge, plant, or shelf)!
                            float intRoll = SceneryNoise.Hash(c + f * 29, r * 11, seed + 307);
                            if (intRoll < 0.26f)
                            {
                                // Half-drawn venetian blinds covering top 36..58%
                                float drop = 0.36f + (intRoll / 0.26f) * 0.22f;
                                float bBot = Mathf.Lerp(y1, y0, drop);
                                SetSurf(body, RealLook.Shutter, 0.30f, false, 0.28f);
                                AddOutwardFaceQuad(body, Pt(u0 + 0.02f, bBot, 0.030f), Pt(u1 - 0.02f, bBot, 0.030f),
                                    Pt(u1 - 0.02f, y1 - 0.01f, 0.030f), Pt(u0 + 0.02f, y1 - 0.01f, 0.030f), nrm, blindCol);
                            }
                            else if (intRoll < 0.46f)
                            {
                                // Curtain edges flanking left & right inside window
                                float cw = winW * 0.25f;
                                SetSurf(body, RealLook.Linen, 0.14f, false, 0.30f);
                                AddOutwardFaceQuad(body, Pt(u0 + 0.01f, y0 + 0.01f, 0.030f), Pt(u0 + cw, y0 + 0.01f, 0.030f),
                                    Pt(u0 + cw * 0.82f, y1 - 0.01f, 0.030f), Pt(u0 + 0.01f, y1 - 0.01f, 0.030f), nrm, curtCol);
                                AddOutwardFaceQuad(body, Pt(u1 - cw, y0 + 0.01f, 0.030f), Pt(u1 - 0.01f, y0 + 0.01f, 0.030f),
                                    Pt(u1 - 0.01f, y1 - 0.01f, 0.030f), Pt(u1 - cw * 0.82f, y1 - 0.01f, 0.030f), nrm, curtCol);
                            }
                            else if (intRoll < 0.58f && isHeroFace)
                            {
                                // Potted plant dark silhouette sitting on the inner window sill!
                                float pu = u0 + winW * 0.26f;
                                SetSurf(body, 0, 0f, false, 0.45f);
                                AddOutwardFaceQuad(body, Pt(pu - 0.10f, y0 + 0.01f, 0.032f), Pt(pu + 0.10f, y0 + 0.01f, 0.032f),
                                    Pt(pu + 0.13f, y0 + 0.24f, 0.032f), Pt(pu - 0.13f, y0 + 0.24f, 0.032f), nrm, silDark);
                                // Two crisp leaf frond triangles rising out of the pot
                                body.AddFlatTriangle(Pt(pu, y0 + 0.22f, 0.032f), Pt(pu - 0.24f, y0 + 0.56f, 0.032f), Pt(pu + 0.06f, y0 + 0.48f, 0.032f), silDark, silDark, silDark);
                                body.AddFlatTriangle(Pt(pu, y0 + 0.22f, 0.032f), Pt(pu - 0.04f, y0 + 0.54f, 0.032f), Pt(pu + 0.26f, y0 + 0.62f, 0.032f), silDark, silDark, silDark);
                            }
                            else if (intRoll < 0.68f && isHeroFace)
                            {
                                // Interior shelf & books dark silhouette across lower third of lit room!
                                SetSurf(body, 0, 0f, false, 0.45f);
                                float shY = y0 + 0.34f;
                                AddOutwardFaceQuad(body, Pt(u0 + 0.06f, shY - 0.04f, 0.032f), Pt(u1 - 0.06f, shY - 0.04f, 0.032f),
                                    Pt(u1 - 0.06f, shY + 0.02f, 0.032f), Pt(u0 + 0.06f, shY + 0.02f, 0.032f), nrm, silDark);
                                AddOutwardFaceQuad(body, Pt(u0 + 0.12f, shY + 0.02f, 0.032f), Pt(u0 + 0.46f, shY + 0.02f, 0.032f),
                                    Pt(u0 + 0.46f, shY + 0.28f, 0.032f), Pt(u0 + 0.12f, shY + 0.28f, 0.032f), nrm, silDark);
                                AddOutwardFaceQuad(body, Pt(u1 - 0.42f, shY + 0.02f, 0.032f), Pt(u1 - 0.14f, shY + 0.02f, 0.032f),
                                    Pt(u1 - 0.14f, shY + 0.22f, 0.032f), Pt(u1 - 0.42f, shY + 0.22f, 0.032f), nrm, silDark);
                            }
                        }
                        else
                        {
                            // Unlit recessed dark night glass pane + thin center bar on hero face
                            SetSurf(body, 0, 0f, false, 0.32f);
                            AddOutwardFaceQuad(body, Pt(u0, y0, 0.016f), Pt(u1, y0, 0.016f), Pt(u1, y1, 0.016f), Pt(u0, y1, 0.016f), nrm, darkGlass);
                            if (isHeroFace && !isBalanced)
                            {
                                AddOutwardFaceQuad(body, Pt(uc - 0.028f, y0, 0.044f), Pt(uc + 0.028f, y0, 0.044f),
                                    Pt(uc + 0.028f, y1, 0.044f), Pt(uc - 0.028f, y1, 0.044f), nrm, frameCol);
                            }
                        }

                        // Window air-conditioner box under ~10% of hero-face windows
                        if (withAC && isHeroFace && SceneryNoise.Hash(c + f * 41, r * 17, seed + 409) > 0.89f)
                        {
                            Vector3 acC = Pt(u0 + 0.36f, y0 - 0.32f, 0.22f);
                            SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.22f);
                            GreenWorldMeshes.AddOrientedBeam(body, acC - rgt * 0.30f, acC + rgt * 0.30f, 0.20f, 0.20f, acDark, acLight, Vector3.up);
                        }
                    }
                }
            }
        }

        // Produces varied warm & cool lit room ceiling/floor sRGB vertex colours so under
        // RealLook.Glow(Color.white, 1.45f) effective emission spans 0.4..1.4 with ceiling brighter than floor!
        static void PickRealRoomGradient(float hHue, float hBright, out Color ceilCol, out Color floorCol)
        {
            Color baseHue;
            if (hHue < 0.24f)      baseHue = new Color(1.00f, 0.86f, 0.62f); // warm tungsten lamp
            else if (hHue < 0.44f) baseHue = new Color(0.98f, 0.72f, 0.44f); // warm amber domestic
            else if (hHue < 0.60f) baseHue = new Color(1.00f, 0.94f, 0.80f); // soft cream living room
            else if (hHue < 0.78f) baseHue = new Color(0.78f, 0.92f, 1.00f); // cool office fluorescent
            else if (hHue < 0.91f) baseHue = new Color(0.60f, 0.84f, 0.98f); // cool TV/screen cyan-blue
            else                   baseHue = new Color(0.84f, 0.74f, 0.96f); // soft night violet-white

            // Linear emission target = 0.40..1.40 -> with material strength 1.45, sRGB scale = 0.66..0.99!
            float ceilMul  = Mathf.Lerp(0.68f, 0.99f, hBright);
            float floorMul = ceilMul * Mathf.Lerp(0.58f, 0.72f, hHue);
            ceilCol  = new Color(baseHue.r * ceilMul,  baseHue.g * ceilMul,  baseHue.b * ceilMul,  1f);
            floorCol = new Color(baseHue.r * floorMul, baseHue.g * floorMul, baseHue.b * floorMul, 1f);
        }

        static void AddRealFireEscape(SceneryMeshBuilder b, float wallX, float startY, int levels, float floorH, float halfSpanZ)
        {
            Color ironDark = new Color(0.11f, 0.13f, 0.17f);
            Color ironMid  = new Color(0.20f, 0.23f, 0.29f);
            float x0 = wallX;
            float x1 = wallX + 1.05f;
            float zA = -Mathf.Min(2.4f, halfSpanZ);
            float zB =  Mathf.Min(2.4f, halfSpanZ);

            for (int lv = 0; lv < levels; lv++)
            {
                float y = startY + lv * floorH;
                SetSurf(b, RealLook.TreadPlate, 0.45f, false, 0.32f);
                GreenWorldMeshes.AddAxisBox(b, x0, x1, y - 0.10f, y + 0.04f, zA, zB, ironDark, ironMid, ironMid, true);
                SetSurf(b, RealLook.RustMetal, 0.30f, false, 0.20f);
                GreenWorldMeshes.AddAxisBox(b, x1 - 0.05f, x1 + 0.03f, y + 0.92f, y + 1.00f, zA, zB, ironDark, ironMid, ironMid, true);
                GreenWorldMeshes.AddAxisBox(b, x1 - 0.05f, x1 + 0.03f, y, y + 1.00f, zA, zA + 0.07f, ironDark, ironMid, ironMid);
                GreenWorldMeshes.AddAxisBox(b, x1 - 0.05f, x1 + 0.03f, y, y + 1.00f, zB - 0.07f, zB, ironDark, ironMid, ironMid);

                if (lv < levels - 1)
                {
                    float zFrom = (lv & 1) == 0 ? (zA + 0.4f) : (zB - 0.4f);
                    float zTo   = (lv & 1) == 0 ? (zB - 0.4f) : (zA + 0.4f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x1 - 0.28f, y + 0.02f, zFrom),
                        new Vector3(x1 - 0.28f, y + floorH + 0.02f, zTo), 0.16f, 0.08f, ironDark, ironMid, Vector3.right);
                }
            }
        }

        static void AddRealRooftopWaterTank(SceneryMeshBuilder b, Vector3 basePos, float scale, int segs = 8)
        {
            Color steelDark = new Color(0.14f, 0.16f, 0.21f);
            Color steelMid  = new Color(0.25f, 0.28f, 0.34f);
            Color woodBot   = new Color(0.26f, 0.20f, 0.16f);
            Color woodTop   = new Color(0.38f, 0.30f, 0.24f);
            Color roofCol   = new Color(0.24f, 0.27f, 0.32f);

            float legH = 2.0f * scale;
            float r = 1.12f * scale;
            float tankH = 2.55f * scale;

            SetSurf(b, RealLook.RustMetal, 0.40f, false, 0.26f);
            for (int k = 0; k < 4; k++)
            {
                float ang = (k * 0.5f + 0.25f) * Mathf.PI;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 foot = basePos + dir * (r * 0.96f);
                Vector3 head = basePos + Vector3.up * legH + dir * (r * 0.72f);
                GreenWorldMeshes.AddOrientedBeam(b, foot, head, 0.09f * scale, 0.09f * scale, steelDark, steelMid, Vector3.up);
            }
            Vector3 cylBot = basePos + Vector3.up * legH;
            Vector3 cylTop = cylBot + Vector3.up * tankH;
            SetSurf(b, RealLook.Planks, 0.52f, turn: true, shade: 0.14f);
            FoliageMeshes.AddCylinder(b, cylBot, cylTop, r, r * 0.96f, segs, woodBot, woodTop, false, true);

            SetSurf(b, RealLook.RustMetal, 0.45f, false, 0.18f);
            FoliageMeshes.AddCylinder(b, cylBot + Vector3.up * (tankH * 0.25f), cylBot + Vector3.up * (tankH * 0.25f + 0.08f * scale),
                r * 1.03f, r * 1.03f, segs, steelDark, steelMid, false, false);
            FoliageMeshes.AddCylinder(b, cylBot + Vector3.up * (tankH * 0.72f), cylBot + Vector3.up * (tankH * 0.72f + 0.08f * scale),
                r * 1.03f, r * 1.03f, segs, steelDark, steelMid, false, false);
            SetSurf(b, RealLook.Corrugated, 0.45f, false, 0.12f);
            FoliageMeshes.AddCylinder(b, cylTop - Vector3.up * (0.06f * scale), cylTop + Vector3.up * (1.12f * scale),
                r * 1.18f, 0.08f * scale, segs, roofCol, steelMid, true, true);
        }

        static void AddRealRooftopMast(SceneryMeshBuilder b, SceneryMeshBuilder glowB, Vector3 basePos, float height)
        {
            Color steelDark = new Color(0.16f, 0.19f, 0.25f);
            Color steelTop  = new Color(0.32f, 0.36f, 0.44f);
            SetSurf(b, RealLook.RustMetal, 0.40f, false, 0.16f);

            Vector3 topPos = basePos + Vector3.up * height;
            FoliageMeshes.AddCylinder(b, basePos, topPos, 0.16f, 0.06f, 5, steelDark, steelTop, true, false);
            for (int g = 0; g < 3; g++)
            {
                float ga = g * (Mathf.PI * 2f / 3f);
                Vector3 foot = basePos + new Vector3(Mathf.Cos(ga) * 1.45f, 0f, Mathf.Sin(ga) * 1.45f);
                GreenWorldMeshes.AddOrientedBeam(b, foot, basePos + Vector3.up * (height * 0.42f),
                    0.05f, 0.05f, steelDark, steelTop, Vector3.up);
            }
            // Four short arms close together: clearly an antenna.
            for (int c = 0; c < 4; c++)
            {
                float cy = height * (0.60f + c * 0.10f);
                float arm = 0.98f - c * 0.16f;
                Vector3 cp = basePos + Vector3.up * cy;
                GreenWorldMeshes.AddOrientedBeam(b, cp - Vector3.right * arm, cp + Vector3.right * arm,
                    0.045f, 0.045f, steelDark, steelTop, Vector3.up);
            }
            // Small red aviation warning beacon lamp at tip!
            Color redBeacon = new Color(1.00f, 0.18f, 0.14f);
            GreenWorldMeshes.AddAxisBox(glowB, topPos.x - 0.18f, topPos.x + 0.18f,
                topPos.y - 0.08f, topPos.y + 0.32f, topPos.z - 0.18f, topPos.z + 0.18f,
                redBeacon, redBeacon, redBeacon, true);
        }

        // -------------------------------------------------------------------------------------
        //  3D. Real Roadside Big Neon Signs — 6 Shapes:
        //      0=Arrows, 1=Fish, 2=Waves, 3=Star, 4=Cup, 5=Bicycle (ZERO text or numbers!)
        //      Real 3 cm white-core glass tubes + coloured glow + metal clips + 3x3 wall shine!
        // -------------------------------------------------------------------------------------

        static NeonSignSet BuildRealNeonShapeSign(int variant, int colorPairIdx)
        {
            int v = Mod(variant, 6);
            var frame = new SceneryMeshBuilder();
            var glowA = new SceneryMeshBuilder();
            var glowB = new SceneryMeshBuilder();

            Color steelDark = new Color(0.11f, 0.13f, 0.18f);
            Color steelMid  = new Color(0.22f, 0.25f, 0.32f);
            Color backDark  = new Color(0.08f, 0.09f, 0.13f);
            Color rustCol   = new Color(0.28f, 0.22f, 0.19f);

            Color colA = NeonPaletteColor(colorPairIdx);
            Color colB = NeonPaletteColor(colorPairIdx + 1);

            float signW = (v == 0 || v == 1 || v == 2 || v == 5) ? 5.6f : 4.2f;
            float signH = (v == 0 || v == 1 || v == 2 || v == 5) ? 2.8f : 4.0f;
            float hw = signW * 0.5f;
            float hh = signH * 0.5f;
            float centerY = 4.6f + hh;

            // Bolted steel base + flanged pole + transformer box.
            SetSurf(frame, RealLook.RustMetal, 0.45f, false, 0.24f);
            GreenWorldMeshes.AddAxisBox(frame, -0.40f, 0.40f, -0.20f, 0.14f, -0.40f, 0.40f, steelDark, rustCol, steelMid);
            AddFlangedPipe(frame, new Vector3(0f, 0.12f, 0f), new Vector3(0f, centerY - hh + 0.16f, 0f), 0.17f, 2, steelDark, steelMid);
            SetSurf(frame, RealLook.PaintedSteel, 0.35f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(frame, -0.32f, 0.32f, centerY - hh - 0.74f, centerY - hh - 0.16f, -0.24f, 0.24f, steelDark, steelMid, steelMid, true);

            // Angle-iron outer bezel frame.
            GreenWorldMeshes.AddAxisBox(frame, -hw - 0.14f, hw + 0.14f, centerY + hh + 0.02f, centerY + hh + 0.14f, -0.14f, 0.14f, steelDark, steelMid, steelMid, true);
            GreenWorldMeshes.AddAxisBox(frame, -hw - 0.14f, hw + 0.14f, centerY - hh - 0.14f, centerY - hh - 0.02f, -0.14f, 0.14f, steelDark, steelMid, steelMid, true);
            GreenWorldMeshes.AddAxisBox(frame, -hw - 0.14f, -hw - 0.02f, centerY - hh, centerY + hh, -0.14f, 0.14f, steelDark, steelMid, steelMid);
            GreenWorldMeshes.AddAxisBox(frame,  hw + 0.02f,  hw + 0.14f, centerY - hh, centerY + hh, -0.14f, 0.14f, steelDark, steelMid, steelMid);

            // 3x3 subdivided dark corrugated backing panels on BOTH sides with soft coloured neon shine!
            AddWallGlowGrid(frame, new Vector3(0f, centerY,  0.07f), Vector3.right, Vector3.up, Vector3.forward, hw - 0.02f, hh - 0.02f, backDark, colA, 0.58f, RealLook.Corrugated);
            AddWallGlowGrid(frame, new Vector3(0f, centerY, -0.07f), Vector3.left,  Vector3.up, Vector3.back,    hw - 0.02f, hh - 0.02f, backDark, colA, 0.58f, RealLook.Corrugated);

            // Real glass neon tubes (3 cm near-white core + coloured outer glow + metal clips) on front & back!
            float iconScale = (v == 3 || v == 4) ? 1.48f : 1.52f;
            AddShapeNeonIcon(glowA, frame, new Vector3(0f, centerY,  0.19f), Vector3.right, Vector3.up, Vector3.forward, iconScale, v, colA, colB, withClips: true);
            AddShapeNeonIcon(glowA, frame, new Vector3(0f, centerY, -0.19f), Vector3.left,  Vector3.up, Vector3.back,    iconScale, v, colA, colB, withClips: false);

            // Outer slim accent neon frame bar on GlowB (so select signs can smoothly flicker their frame!).
            AddRealNeonTube(glowB, frame, new Vector3(-hw + 0.10f, centerY + hh - 0.08f,  0.19f), new Vector3(hw - 0.10f, centerY + hh - 0.08f,  0.19f), Vector3.forward, colB, true, 0.014f, 0.046f);
            AddRealNeonTube(glowB, frame, new Vector3(-hw + 0.10f, centerY - hh + 0.08f,  0.19f), new Vector3(hw - 0.10f, centerY - hh + 0.08f,  0.19f), Vector3.forward, colB, true, 0.014f, 0.046f);
            AddRealNeonTube(glowB, null,  new Vector3( hw - 0.10f, centerY + hh - 0.08f, -0.19f), new Vector3(-hw + 0.10f, centerY + hh - 0.08f, -0.19f), Vector3.back,    colB, false, 0.014f, 0.046f);

            return new NeonSignSet
            {
                Frame = frame.ToMesh("NeonSignFrame_" + v + "_C" + colorPairIdx + "|R"),
                GlowA = glowA.ToMesh("NeonSignGlowA_" + v + "_C" + colorPairIdx + "|R"),
                GlowB = glowB.ToMesh("NeonSignGlowB_" + v + "_C" + colorPairIdx + "|R"),
                HalfW = hw + 0.25f,
                Height = centerY + hh + 0.25f
            };
        }

        // -------------------------------------------------------------------------------------
        //  3C. Real Steel-Frame Urban Billboard (ZERO text, overhead floodlights, catwalk)
        // -------------------------------------------------------------------------------------

        static BillboardSet BuildRealBillboard(int variant)
        {
            var body = new SceneryMeshBuilder();
            var glowBorder = new SceneryMeshBuilder();

            Color steelDark = new Color(0.11f, 0.13f, 0.18f);
            Color steelMid  = new Color(0.22f, 0.25f, 0.32f);
            Color rustDark  = new Color(0.24f, 0.19f, 0.16f);

            float boardW = 9.4f;
            float boardH = 4.6f;
            float hw = boardW * 0.5f;
            float botY = 4.8f;
            float topY = botY + boardH;

            // Bolted steel H-pylons + cross bracing + rear support struts.
            SetSurf(body, RealLook.RustMetal, 0.45f, false, 0.22f);
            float pOff = hw * 0.58f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * pOff;
                GreenWorldMeshes.AddAxisBox(body, px - 0.46f, px + 0.46f, -0.4f, 0.22f, -0.46f, 0.46f, steelDark, rustDark, steelMid);
                GreenWorldMeshes.AddAxisBox(body, px - 0.26f, px + 0.26f, 0.2f, botY + 0.35f, -0.26f, 0.26f, steelDark, steelMid, steelMid);
                GreenWorldMeshes.AddOrientedBeam(body, new Vector3(px, botY - 1.3f, 0f), new Vector3(px, topY - 0.4f, -0.58f),
                    0.10f, 0.10f, steelDark, steelMid, Vector3.up);
            }
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(-pOff, 1.0f, 0f), new Vector3(pOff, botY - 0.4f, 0f), 0.08f, 0.08f, steelDark, steelMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(pOff, 1.0f, 0f), new Vector3(-pOff, botY - 0.4f, 0f), 0.08f, 0.08f, steelDark, steelMid, Vector3.up);

            // Treadplate steel service catwalk + slim railing posts along bottom front.
            SetSurf(body, RealLook.TreadPlate, 0.45f, false, 0.30f);
            GreenWorldMeshes.AddAxisBox(body, -hw - 0.15f, hw + 0.15f, botY - 0.26f, botY - 0.06f, 0.26f, 1.08f, steelDark, steelMid, steelMid, true);
            SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(body, -hw - 0.12f, hw + 0.12f, botY + 0.68f, botY + 0.76f, 1.00f, 1.08f, steelDark, steelMid, steelMid, true);
            for (int rp = -2; rp <= 2; rp++)
            {
                float rx = rp * (hw * 0.45f);
                GreenWorldMeshes.AddAxisBox(body, rx - 0.04f, rx + 0.04f, botY - 0.08f, botY + 0.74f, 1.00f, 1.08f, steelDark, steelMid, steelMid);
            }

            // Corrugated steel outer bezel & backing.
            SetSurf(body, RealLook.Corrugated, 0.42f, false, 0.24f);
            GreenWorldMeshes.AddAxisBox(body, -hw - 0.22f, hw + 0.22f, botY - 0.22f, topY + 0.22f, -0.32f, 0.24f, steelDark, steelMid, steelMid, true);

            // 3 overhead gooseneck floodlight arms + glowing lamp lenses illuminating the billboard!
            for (int fl = -1; fl <= 1; fl++)
            {
                float fx = fl * 2.85f;
                SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.15f);
                GreenWorldMeshes.AddOrientedBeam(body, new Vector3(fx, topY + 0.12f, 0.12f), new Vector3(fx, topY + 0.52f, 1.15f),
                    0.05f, 0.05f, steelDark, steelMid, Vector3.up);
                GreenWorldMeshes.AddAxisBox(body, fx - 0.26f, fx + 0.26f, topY + 0.38f, topY + 0.56f, 0.98f, 1.36f, steelDark, steelMid, steelMid, true);
                GreenWorldMeshes.AddAxisBox(glowBorder, fx - 0.20f, fx + 0.20f, topY + 0.30f, topY + 0.40f, 1.02f, 1.32f, Color.white, Color.white, Color.white, true);
            }

            // Rain-washed dark abstract geometric graphic art on both faces (ZERO text!).
            Color cNavy   = new Color(0.08f, 0.10f, 0.18f);
            Color cCyan   = new Color(0.14f, 0.52f, 0.62f);
            Color cPink   = new Color(0.62f, 0.18f, 0.42f);
            Color cAmber  = new Color(0.72f, 0.50f, 0.18f);
            Color cSlate  = new Color(0.20f, 0.24f, 0.34f);

            SetSurf(body, RealLook.Plaster, 0.18f, false, 0.10f);
            for (int side = -1; side <= 1; side += 2)
            {
                float zf = side * 0.27f;
                float zOut = side * 0.30f;
                Vector3 nrm = side > 0 ? Vector3.forward : Vector3.back;
                AddBillboardRect(body, -hw, hw, botY, topY, zf, nrm, cNavy);

                if (variant == 0)
                {
                    AddBillboardRect(body, -hw + 0.3f, -0.6f, botY + 0.3f, topY - 0.3f, zOut, nrm, cCyan);
                    AddBillboardRect(body, -0.3f, 2.4f, botY + 1.8f, topY - 0.3f, zOut, nrm, cPink);
                    AddBillboardRect(body, 2.7f, hw - 0.3f, botY + 0.3f, topY - 0.3f, zOut, nrm, cSlate);
                }
                else if (variant == 1)
                {
                    AddBillboardRect(body, -hw + 0.3f, hw - 0.3f, botY + 0.3f, botY + 2.0f, zOut, nrm, cSlate);
                    AddBillboardRect(body, -hw + 0.3f, hw - 0.3f, botY + 2.2f, topY - 0.3f, zOut, nrm, cPink);
                    AddBillboardDisc(body, new Vector3(-1.3f, botY + boardH * 0.55f, zOut + side * 0.03f), 1.35f, 10, nrm, cAmber);
                }
                else if (variant == 2)
                {
                    AddBillboardRect(body, -hw + 0.3f, -1.2f, botY + 0.3f, topY - 0.3f, zOut, nrm, cSlate);
                    AddBillboardRect(body, -0.9f, 2.1f, botY + 0.3f, topY - 0.3f, zOut, nrm, cAmber);
                    AddBillboardRect(body, 2.4f, hw - 0.3f, botY + 0.3f, topY - 0.3f, zOut, nrm, cCyan);
                }
                else
                {
                    AddBillboardRect(body, -hw + 0.3f, hw - 0.3f, botY + 0.3f, topY - 0.3f, zOut, nrm, cSlate);
                    AddBillboardDisc(body, new Vector3(0f, botY + boardH * 0.5f, zOut + side * 0.03f), 1.55f, 10, nrm, cPink);
                    AddBillboardDisc(body, new Vector3(0f, botY + boardH * 0.5f, zOut + side * 0.05f), 0.82f, 10, nrm, cCyan);
                }

                // Subtle thin glowing neon accent wave/bar inside the billboard (NOT a heavy full border).
                float zTube = side * 0.35f;
                AddTubeSegment(glowBorder, new Vector3(-hw + 0.55f, botY + 0.65f, zTube), new Vector3(hw - 0.55f, botY + 0.65f, zTube), 0.048f);
            }

            return new BillboardSet
            {
                Body = body.ToMesh("AbstractBillboardBody_" + variant + "|R"),
                GlowBorder = glowBorder.ToMesh("AbstractBillboardGlow_" + variant + "|R"),
                HalfW = hw + 0.35f,
                Height = topY + 0.60f
            };
        }

        // -------------------------------------------------------------------------------------
        //  3D. Real Street Lamp, Parked Cars, Monorail Train, Urban Verge Props & Street Furniture
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildRealStreetLamp()
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color poleDark = new Color(0.11f, 0.13f, 0.17f);
            Color poleMid  = new Color(0.22f, 0.25f, 0.32f);
            Color rustCol  = new Color(0.24f, 0.21f, 0.20f);

            // Bolted base flange + access-door plinth + tapered steel pole with collar rings.
            SetSurf(body, RealLook.RustMetal, 0.40f, false, 0.25f);
            GreenWorldMeshes.AddAxisBox(body, -0.34f, 0.34f, -0.25f, 0.10f, -0.34f, 0.34f, poleDark, rustCol, poleMid);
            SetSurf(body, RealLook.PaintedSteel, 0.40f, false, 0.16f);
            FoliageMeshes.AddCylinder(body, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 1.05f, 0f), 0.24f, 0.18f, 8, poleDark, poleMid, true, false);
            // Small raised electrical access door on lower pole.
            GreenWorldMeshes.AddAxisBox(body, -0.09f, 0.09f, 0.28f, 0.78f, 0.17f, 0.23f, poleDark, poleMid, poleMid);
            // Main tapered column + cast collar ring.
            FoliageMeshes.AddCylinder(body, new Vector3(0f, 1.02f, 0f), new Vector3(0f, 5.75f, 0f), 0.15f, 0.095f, 8, poleDark, poleMid, true, false);
            FoliageMeshes.AddCylinder(body, new Vector3(0f, 1.00f, 0f), new Vector3(0f, 1.14f, 0f), 0.21f, 0.21f, 8, poleDark, poleMid, true, true);

            // Smooth 3-segment curved gooseneck cantilever arm (+Z toward track) + tie strut.
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 5.62f, 0f), new Vector3(0f, 6.18f, 0.72f), 0.075f, 0.075f, poleDark, poleMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 6.16f, 0.68f), new Vector3(0f, 6.32f, 1.45f), 0.070f, 0.070f, poleDark, poleMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 6.30f, 1.42f), new Vector3(0f, 6.20f, 2.02f), 0.068f, 0.068f, poleDark, poleMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 5.10f, 0f), new Vector3(0f, 6.08f, 0.88f), 0.038f, 0.038f, poleDark, poleMid, Vector3.up);

            // Tapered cobra-head luminaire hood + recessed glowing lens underneath.
            GreenWorldMeshes.AddAxisBox(body, -0.32f, 0.32f, 6.08f, 6.28f, 1.56f, 2.34f, poleDark, poleMid, poleMid, true);
            GreenWorldMeshes.AddAxisBox(body, -0.22f, 0.22f, 6.26f, 6.35f, 1.66f, 2.24f, poleDark, poleDark, poleMid);
            GreenWorldMeshes.AddAxisBox(glow, -0.24f, 0.24f, 5.96f, 6.10f, 1.64f, 2.26f, Color.white, Color.white, Color.white, true);

            return new PairedMesh
            {
                Body = body.ToMesh("NeonStreetLampBody|R"),
                Glow = glow.ToMesh("NeonStreetLampGlow|R")
            };
        }

        static ParkedCarSet BuildRealParkedCar(int variant)
        {
            var body = new SceneryMeshBuilder();
            var head = new SceneryMeshBuilder();
            var tail = new SceneryMeshBuilder();

            // Rain-darkened real metallic car finishes (not plastic neon!).
            Color[] paintCols =
            {
                new Color(0.14f, 0.26f, 0.34f), // dark slate-teal sedan
                new Color(0.36f, 0.14f, 0.20f), // deep wet burgundy hatchback
                new Color(0.24f, 0.26f, 0.31f)  // dark gunmetal metallic coupe
            };
            Color paint    = paintCols[Mod(variant, paintCols.Length)];
            Color paintTop = Palette.Lighter(paint, 0.16f);
            Color paintBot = Palette.Darker(paint, 0.34f);
            Color glass    = new Color(0.05f, 0.07f, 0.12f);
            Color bumper   = new Color(0.10f, 0.11f, 0.14f);
            Color tire     = new Color(0.08f, 0.09f, 0.10f);
            Color rim      = new Color(0.46f, 0.50f, 0.56f);

            float len = variant == 1 ? 3.85f : 4.40f;
            float wid = 1.92f;
            float hl = len * 0.5f;
            float hw = wid * 0.5f;
            float deckY = variant == 1 ? 0.94f : 0.84f;
            float roofY = variant == 1 ? 1.62f : 1.40f;

            // Main lower chassis with gently sloped hood (+Z) & rear deck.
            SetSurf(body, RealLook.PaintedSteel, 0.14f, false, 0.08f);
            GreenWorldMeshes.AddAxisBox(body, -hw, hw, 0.30f, deckY - 0.04f, -hl + 0.15f, hl - 0.15f, paintBot, paint, paintTop, true);
            // Slightly tapered front nose & hood slope.
            Vector3 nh0 = new Vector3(-hw * 0.94f, deckY - 0.14f, hl);
            Vector3 nh1 = new Vector3( hw * 0.94f, deckY - 0.14f, hl);
            Vector3 nh2 = new Vector3( hw, deckY - 0.04f, hl - 0.18f);
            Vector3 nh3 = new Vector3(-hw, deckY - 0.04f, hl - 0.18f);
            AddOutwardFaceQuad(body, nh3, nh2, nh1, nh0, Vector3.up + Vector3.forward * 0.3f, paintTop);

            // Front/rear bumpers & dark radiator grille.
            SetSurf(body, RealLook.RubberTile, 0.25f, false, 0.24f);
            GreenWorldMeshes.AddAxisBox(body, -(hw + 0.03f), hw + 0.03f, 0.24f, 0.46f, hl - 0.16f, hl + 0.08f, bumper, bumper, bumper, true);
            GreenWorldMeshes.AddAxisBox(body, -(hw + 0.03f), hw + 0.03f, 0.24f, 0.48f, -(hl + 0.08f), -(hl - 0.16f), bumper, bumper, bumper, true);
            // Dark front grille recess.
            SetSurf(body, RealLook.Shutter, 0.30f, false, 0.35f);
            GreenWorldMeshes.AddAxisBox(body, -hw * 0.48f, hw * 0.48f, 0.48f, 0.68f, hl - 0.04f, hl + 0.04f, bumper, bumper, bumper);

            // Cabin greenhouse: dark wet glass + painted roof panel + thin A/B/C pillars & side mirrors!
            float cabF = variant == 1 ? hl * 0.52f : hl * 0.34f;
            float cabB = variant == 1 ? -hl * 0.78f : -hl * 0.58f;
            float cabW = hw * 0.85f;
            float roofW = cabW * 0.80f;
            float roofF = cabF - 0.48f;
            float roofB = cabB + (variant == 1 ? 0.18f : 0.42f);

            Vector3 b00 = new Vector3(-cabW, deckY - 0.04f, cabB);
            Vector3 b10 = new Vector3( cabW, deckY - 0.04f, cabB);
            Vector3 b11 = new Vector3( cabW, deckY - 0.04f, cabF);
            Vector3 b01 = new Vector3(-cabW, deckY - 0.04f, cabF);
            Vector3 t00 = new Vector3(-roofW, roofY, roofB);
            Vector3 t10 = new Vector3( roofW, roofY, roofB);
            Vector3 t11 = new Vector3( roofW, roofY, roofF);
            Vector3 t01 = new Vector3(-roofW, roofY, roofF);

            SetSurf(body, RealLook.PaintedSteel, 0.14f, false, 0.04f);
            AddOutwardFaceQuad(body, t00, t01, t11, t10, Vector3.up, paintTop);
            // Side mirrors.
            for (int sx = -1; sx <= 1; sx += 2)
                GreenWorldMeshes.AddAxisBox(body, sx * cabW, sx * (cabW + 0.16f), deckY - 0.02f, deckY + 0.10f, cabF - 0.24f, cabF - 0.06f, paintBot, paint, paintTop, true);

            // Glass windows (no photo, glossy dark night glass).
            SetSurf(body, 0, 0f, false, 0.15f);
            AddOutwardFaceQuad(body, b01, b11, t11, t01, Vector3.forward, glass);
            AddOutwardFaceQuad(body, b10, b00, t00, t10, Vector3.back,    glass);
            AddOutwardFaceQuad(body, b11, b10, t10, t11, Vector3.right,   glass);
            AddOutwardFaceQuad(body, b00, b01, t01, t00, Vector3.left,    glass);

            // Four rubber tyres with recessed alloy rims.
            float[] wz = { -hl * 0.58f, hl * 0.58f };
            for (int iz = 0; iz < 2; iz++)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    SetSurf(body, RealLook.RubberTile, 0.35f, false, 0.30f);
                    FoliageMeshes.AddCylinder(body, new Vector3(sx * (hw - 0.16f), 0.36f, wz[iz]),
                        new Vector3(sx * (hw + 0.09f), 0.36f, wz[iz]), 0.36f, 0.36f, 10, tire, tire, true, true);
                    SetSurf(body, RealLook.PaintedSteel, 0.25f, false, 0.10f);
                    FoliageMeshes.AddCylinder(body, new Vector3(sx * (hw + 0.08f), 0.36f, wz[iz]),
                        new Vector3(sx * (hw + 0.12f), 0.36f, wz[iz]), 0.21f, 0.21f, 8, rim, rim, true, false);
                }
            }

            // Headlights (+Z) & crisp twin taillights (-Z).
            GreenWorldMeshes.AddAxisBox(head, -hw + 0.12f, -hw + 0.46f, 0.54f, 0.70f, hl - 0.02f, hl + 0.05f, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(head,  hw - 0.46f,  hw - 0.12f, 0.54f, 0.70f, hl - 0.02f, hl + 0.05f, Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(tail, -hw + 0.14f, -hw + 0.54f, 0.56f, 0.70f, -(hl + 0.05f), -(hl - 0.02f), Color.white, Color.white, Color.white, true);
            GreenWorldMeshes.AddAxisBox(tail,  hw - 0.54f,  hw - 0.14f, 0.56f, 0.70f, -(hl + 0.05f), -(hl - 0.02f), Color.white, Color.white, Color.white, true);

            return new ParkedCarSet
            {
                Body = body.ToMesh("ParkedCarBody_" + variant + "|R"),
                Headlights = head.ToMesh("ParkedCarHead_" + variant + "|R"),
                Taillights = tail.ToMesh("ParkedCarTail_" + variant + "|R")
            };
        }

        static PairedMesh BuildRealMonorailTrain()
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color hullDark  = new Color(0.16f, 0.19f, 0.26f);
            Color hullMid   = new Color(0.32f, 0.36f, 0.44f);
            Color hullLight = new Color(0.48f, 0.52f, 0.60f);
            Color skirtCol  = new Color(0.11f, 0.13f, 0.18f);
            Color rubCol    = new Color(0.08f, 0.09f, 0.11f);

            const float carLen = 9.2f;
            const float gap = 0.7f;
            const float hw = 1.65f;

            for (int c = -1; c <= 1; c++)
            {
                float cz = c * (carLen + gap);
                float z0 = cz - carLen * 0.5f;
                float z1 = cz + carLen * 0.5f;

                // Treadplate bogie straddle skirt + PaintedSteel commuter car body + Corrugated roof HVAC pods.
                SetSurf(body, RealLook.TreadPlate, 0.45f, false, 0.34f);
                GreenWorldMeshes.AddAxisBox(body, -hw * 0.92f, hw * 0.92f, -0.35f, 0.65f, z0 + 0.2f, z1 - 0.2f, skirtCol, hullDark, hullDark, true);
                SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.08f);
                GreenWorldMeshes.AddAxisBox(body, -hw, hw, 0.62f, 2.74f, z0, z1, hullDark, hullMid, hullLight, true);
                SetSurf(body, RealLook.Corrugated, 0.40f, false, 0.16f);
                GreenWorldMeshes.AddAxisBox(body, -hw * 0.62f, hw * 0.62f, 2.72f, 3.06f, cz - 2.6f, cz + 2.6f, hullDark, hullMid, hullLight);

                // Rubber inter-car accordion gangways.
                if (c < 1)
                {
                    SetSurf(body, RealLook.RubberTile, 0.35f, false, 0.32f);
                    GreenWorldMeshes.AddAxisBox(body, -hw * 0.78f, hw * 0.78f, 0.72f, 2.58f, z1, z1 + gap, rubCol, rubCol, rubCol, true);
                }

                // Aerodynamic cab ends with front headlights.
                SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.10f);
                if (c == 1)
                {
                    GreenWorldMeshes.AddAxisBox(body, -hw * 0.86f, hw * 0.86f, 0.68f, 2.22f, z1, z1 + 1.50f, hullDark, hullMid, hullLight, true);
                    GreenWorldMeshes.AddAxisBox(glow, -hw * 0.72f, -hw * 0.26f, 1.04f, 1.32f, z1 + 1.44f, z1 + 1.58f, Color.white, Color.white, Color.white, true);
                    GreenWorldMeshes.AddAxisBox(glow,  hw * 0.26f,  hw * 0.72f, 1.04f, 1.32f, z1 + 1.44f, z1 + 1.58f, Color.white, Color.white, Color.white, true);
                }
                else if (c == -1)
                {
                    GreenWorldMeshes.AddAxisBox(body, -hw * 0.86f, hw * 0.86f, 0.68f, 2.22f, z0 - 1.50f, z0, hullDark, hullMid, hullLight, true);
                    GreenWorldMeshes.AddAxisBox(glow, -hw * 0.72f, -hw * 0.26f, 1.04f, 1.32f, z0 - 1.58f, z0 - 1.44f, Color.white, Color.white, Color.white, true);
                    GreenWorldMeshes.AddAxisBox(glow,  hw * 0.26f,  hw * 0.72f, 1.04f, 1.32f, z0 - 1.58f, z0 - 1.44f, Color.white, Color.white, Color.white, true);
                }

                // Segmented warm/cool lit passenger windows (4 bays per car with dark mullions between them!).
                const int winBays = 4;
                float span = (carLen - 1.4f) / winBays;
                for (int wb = 0; wb < winBays; wb++)
                {
                    float wz0 = z0 + 0.7f + wb * span + 0.14f;
                    float wz1 = z0 + 0.7f + (wb + 1) * span - 0.14f;
                    GreenWorldMeshes.AddAxisBox(glow, hw - 0.02f, hw + 0.05f, 1.48f, 2.26f, wz0, wz1, Color.white, Color.white, Color.white, true);
                    GreenWorldMeshes.AddAxisBox(glow, -(hw + 0.05f), -(hw - 0.02f), 1.48f, 2.26f, wz0, wz1, Color.white, Color.white, Color.white, true);
                }
            }

            return new PairedMesh
            {
                Body = body.ToMesh("MonorailTrainBody|R"),
                Glow = glow.ToMesh("MonorailTrainGlow|R")
            };
        }

        static Mesh BuildRealUrbanVergeProp(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color concDark = new Color(0.18f, 0.20f, 0.24f);
            Color concTop  = new Color(0.32f, 0.34f, 0.39f);
            Color steelDark = new Color(0.14f, 0.17f, 0.21f);
            Color steelMid  = new Color(0.26f, 0.30f, 0.36f);
            Color rustCol   = new Color(0.28f, 0.22f, 0.18f);

            if (variant == 0)
            {
                // Concrete plinth + bolted steel electrical utility cabinet with louver slats + street metal bin!
                SetSurf(b, RealLook.ConcreteFloor, 0.50f, false, 0.28f);
                GreenWorldMeshes.AddAxisBox(b, -0.88f, 0.88f, -0.15f, 0.12f, -0.60f, 0.60f, concDark, concTop, concTop);
                SetSurf(b, RealLook.PaintedSteel, 0.42f, false, 0.14f);
                GreenWorldMeshes.AddAxisBox(b, -0.74f, 0.42f, 0.10f, 1.44f, -0.46f, 0.46f, steelDark, steelMid, concTop);
                // Slightly overhanging rain cap + louver shutter face.
                SetSurf(b, RealLook.RustMetal, 0.35f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -0.78f, 0.46f, 1.42f, 1.52f, -0.50f, 0.50f, steelDark, rustCol, steelMid, true);
                SetSurf(b, RealLook.Shutter, 0.45f, false, 0.26f);
                AddOutwardFaceQuad(b, new Vector3(-0.56f, 0.78f, 0.48f), new Vector3(0.24f, 0.78f, 0.48f),
                    new Vector3(0.24f, 1.24f, 0.48f), new Vector3(-0.56f, 1.24f, 0.48f), Vector3.forward, steelMid);
                // Street trash bin tucked right beside the cabinet.
                SetSurf(b, RealLook.Corrugated, 0.40f, false, 0.22f);
                FoliageMeshes.AddCylinder(b, new Vector3(0.78f, 0.0f, 0.06f), new Vector3(0.78f, 0.88f, 0.06f),
                    0.24f, 0.27f, 8, steelDark, steelMid, true, false);
                SetSurf(b, RealLook.PaintedSteel, 0.35f, false, 0.18f);
                FoliageMeshes.AddCylinder(b, new Vector3(0.78f, 0.86f, 0.06f), new Vector3(0.78f, 0.94f, 0.06f),
                    0.29f, 0.25f, 8, steelDark, steelMid, true, false);
            }
            else if (variant == 1)
            {
                // Weathered concrete street planter with wet dark soil + REAL evergreen shrub via AddLeafCard (submesh 1)!
                SetSurf(b, RealLook.ConcreteFloor, 0.52f, false, 0.26f);
                GreenWorldMeshes.AddAxisBox(b, -1.14f, 1.14f, -0.15f, 0.62f, -0.66f, 0.66f, concDark, concTop, concTop);
                // Overhanging mitered stone coping lip.
                SetSurf(b, RealLook.StoneBlock, 0.50f, false, 0.16f);
                GreenWorldMeshes.AddAxisBox(b, -1.20f, 1.20f, 0.58f, 0.70f, -0.72f, 0.72f, concDark, concTop, concTop, true);
                // Dark rain-soaked soil bed inside planter.
                SetSurf(b, RealLook.SandyGround, 0.35f, false, 0.40f);
                GreenWorldMeshes.AddAxisBox(b, -1.04f, 1.04f, 0.60f, 0.66f, -0.56f, 0.56f,
                    new Color(0.14f, 0.12f, 0.10f), new Color(0.18f, 0.15f, 0.12f), new Color(0.18f, 0.15f, 0.12f));

                // 16 crossed angled leaf cards (cards 3 & 4 = LargeLeaves/SmallLeaves, dark wet night urban evergreen).
                Vector3 normalCentre = new Vector3(0f, 0.86f, 0f);
                for (int k = 0; k < 16; k++)
                {
                    float hx = SceneryNoise.Hash(k, 94101, 7) * 2f - 1f;
                    float hz = SceneryNoise.Hash(k, 94101, 13) * 2f - 1f;
                    float az = SceneryNoise.Hash(k, 94101, 19) * Mathf.PI * 2f;
                    Vector3 foot = new Vector3(hx * 0.84f, 0.62f, hz * 0.38f);
                    float cardH = 0.54f + 0.26f * SceneryNoise.Hash(k, 94101, 29);
                    float cardW = 0.52f + 0.22f * SceneryNoise.Hash(k, 94101, 37);
                    Vector3 tilt = new Vector3(Mathf.Cos(az) * 0.26f, 1.0f, Mathf.Sin(az) * 0.26f).normalized;
                    Vector3 upVec = tilt * cardH;
                    Vector3 sideVec = new Vector3(-Mathf.Sin(az), 0f, Mathf.Cos(az)) * cardW;
                    int card = (k % 3 == 0) ? 3 : 4;
                    float tone = 0.84f + 0.32f * SceneryNoise.Hash(k, 94101, 53);
                    Color leafTint = new Color(0.24f * tone, 0.36f * tone, 0.25f * tone, 1f);
                    b.AddLeafCard(foot, upVec, sideVec, card, leafTint, normalCentre, 0.04f, 0.22f, shade: 0.15f, bend: 1);
                }
            }
            else
            {
                // Bolted painted-steel sidewalk bollards + corrugated street litter bin!
                SetSurf(b, RealLook.PaintedSteel, 0.40f, false, 0.18f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float bx = sx * 0.56f;
                    GreenWorldMeshes.AddAxisBox(b, bx - 0.18f, bx + 0.18f, -0.10f, 0.06f, -0.18f, 0.18f, steelDark, steelMid, steelMid);
                    FoliageMeshes.AddCylinder(b, new Vector3(bx, 0.04f, 0f), new Vector3(bx, 0.94f, 0f), 0.11f, 0.105f, 8, steelDark, steelMid, true, false);
                    FoliageMeshes.AddCylinder(b, new Vector3(bx, 0.72f, 0f), new Vector3(bx, 0.82f, 0f), 0.116f, 0.116f, 8,
                        new Color(0.55f, 0.62f, 0.68f), new Color(0.68f, 0.74f, 0.80f), false, false);
                }
                // Slatted street bin between bollards.
                SetSurf(b, RealLook.RustMetal, 0.42f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, -0.26f, 0.26f, -0.04f, 0.86f, -0.24f, 0.24f, steelDark, rustCol, steelMid);
                GreenWorldMeshes.AddAxisBox(b, -0.30f, 0.30f, 0.84f, 0.96f, -0.28f, 0.28f, steelDark, steelMid, steelMid, true);
            }
            return b.ToMesh("UrbanVergeProp_" + variant + "|R");
        }

        // -------------------------------------------------------------------------------------
        //  3E. Real-Only Neon Street Furniture: Bus Shelters, Traffic Lights & Street Bins
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildRealBusShelter(int variant)
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color steelDark = new Color(0.11f, 0.13f, 0.18f);
            Color steelMid  = new Color(0.24f, 0.28f, 0.35f);
            Color glassTint = new Color(0.08f, 0.11f, 0.16f);
            Color woodDark  = new Color(0.22f, 0.16f, 0.11f);
            Color woodMid   = new Color(0.36f, 0.26f, 0.18f);

            const float hw = 2.15f;
            const float roofH = 2.55f;

            // Back posts + bolted base plates + slanted overhanging rain roof (Corrugated + PaintedSteel fascia).
            SetSurf(body, RealLook.PaintedSteel, 0.40f, false, 0.16f);
            float[] postXs = { -hw, 0f, hw };
            for (int p = 0; p < postXs.Length; p++)
            {
                float px = postXs[p];
                GreenWorldMeshes.AddAxisBox(body, px - 0.14f, px + 0.14f, -0.15f, 0.08f, -0.90f, -0.62f, steelDark, steelMid, steelMid);
                GreenWorldMeshes.AddAxisBox(body, px - 0.06f, px + 0.06f, 0.06f, roofH, -0.82f, -0.70f, steelDark, steelMid, steelMid);
                // Cantilever roof support arm projecting toward road (+Z).
                GreenWorldMeshes.AddOrientedBeam(body, new Vector3(px, roofH - 0.04f, -0.76f), new Vector3(px, roofH + 0.14f, 0.92f),
                    0.055f, 0.065f, steelDark, steelMid, Vector3.up);
            }

            // Slanted overhanging roof panel (underside shaded!).
            SetSurf(body, RealLook.Corrugated, 0.40f, false, 0.12f);
            Vector3 rBL = new Vector3(-hw - 0.22f, roofH - 0.02f, -0.96f);
            Vector3 rBR = new Vector3( hw + 0.22f, roofH - 0.02f, -0.96f);
            Vector3 rFR = new Vector3( hw + 0.22f, roofH + 0.18f,  1.02f);
            Vector3 rFL = new Vector3(-hw - 0.22f, roofH + 0.18f,  1.02f);
            AddOutwardFaceQuad(body, rBL, rBR, rFR, rFL, Vector3.up, steelMid, steelDark, steelMid);
            SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.45f);
            AddOutwardFaceQuad(body, rBL, rFL, rFR, rBR, Vector3.down, steelDark);
            // Front roof fascia trim bar.
            SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.14f);
            GreenWorldMeshes.AddAxisBox(body, -hw - 0.22f, hw + 0.22f, roofH + 0.04f, roofH + 0.22f, 0.94f, 1.04f, steelDark, steelMid, steelMid, true);

            // Back glass windbreak panel (left & center bays).
            SetSurf(body, 0, 0f, false, 0.25f);
            AddOutwardFaceQuad(body, new Vector3(-hw + 0.08f, 0.26f, -0.75f), new Vector3(hw - 0.08f, 0.26f, -0.75f),
                new Vector3(hw - 0.08f, roofH - 0.16f, -0.75f), new Vector3(-hw + 0.08f, roofH - 0.16f, -0.75f), Vector3.forward, glassTint);
            AddOutwardFaceQuad(body, new Vector3(hw - 0.08f, 0.26f, -0.77f), new Vector3(-hw + 0.08f, 0.26f, -0.77f),
                new Vector3(-hw + 0.08f, roofH - 0.16f, -0.77f), new Vector3(hw - 0.08f, roofH - 0.16f, -0.77f), Vector3.back, glassTint);

            // Side illuminated ad/map lightbox panel on one end (abstract graphic colour block, NO text!).
            float boxX = variant == 0 ? hw : -hw;
            SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.18f);
            GreenWorldMeshes.AddAxisBox(body, boxX - 0.12f, boxX + 0.12f, 0.24f, roofH - 0.10f, -0.76f, 0.68f, steelDark, steelMid, steelMid, true);
            GreenWorldMeshes.AddAxisBox(glow, boxX - 0.14f, boxX + 0.14f, 0.42f, roofH - 0.28f, -0.60f, 0.52f,
                new Color(0.84f, 0.92f, 0.98f), new Color(0.84f, 0.92f, 0.98f), new Color(0.84f, 0.92f, 0.98f), true);

            // Overhead ceiling fluorescent strip tube inside shelter.
            GreenWorldMeshes.AddAxisBox(glow, -hw * 0.72f, hw * 0.72f, roofH - 0.04f, roofH + 0.05f, -0.10f, 0.14f,
                Color.white, Color.white, Color.white, true);

            // Slatted wooden waiting bench (3 individual plank boards with visible gaps!).
            SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.28f);
            for (int sx = -1; sx <= 1; sx += 2)
                GreenWorldMeshes.AddAxisBox(body, sx * 1.15f - 0.06f, sx * 1.15f + 0.06f, -0.05f, 0.48f, -0.58f, -0.14f, steelDark, steelMid, steelMid);
            SetSurf(body, RealLook.Planks, 0.48f, false, 0.14f);
            for (int pl = 0; pl < 3; pl++)
            {
                float pz = -0.56f + pl * 0.16f;
                GreenWorldMeshes.AddAxisBox(body, -1.55f, 1.55f, 0.46f, 0.53f, pz, pz + 0.12f, woodDark, woodMid, woodMid, true);
            }

            return new PairedMesh
            {
                Body = body.ToMesh("NeonBusShelterBody_" + variant + "|R"),
                Glow = glow.ToMesh("NeonBusShelterGlow_" + variant + "|R")
            };
        }

        static TrafficLightSet BuildRealTrafficLight(int variant)
        {
            var body  = new SceneryMeshBuilder();
            var red   = new SceneryMeshBuilder();
            var amber = new SceneryMeshBuilder();
            var green = new SceneryMeshBuilder();

            Color steelDark = new Color(0.11f, 0.13f, 0.17f);
            Color steelMid  = new Color(0.22f, 0.25f, 0.31f);
            Color hoodDark  = new Color(0.08f, 0.09f, 0.12f);
            Color darkLens  = new Color(0.06f, 0.07f, 0.09f);

            // Bolted vertical mast + high horizontal cantilever arm (+Z extends over road edge at y=6.6 m!).
            SetSurf(body, RealLook.RustMetal, 0.40f, false, 0.24f);
            GreenWorldMeshes.AddAxisBox(body, -0.34f, 0.34f, -0.25f, 0.12f, -0.34f, 0.34f, steelDark, steelMid, steelMid);
            SetSurf(body, RealLook.PaintedSteel, 0.40f, false, 0.16f);
            FoliageMeshes.AddCylinder(body, new Vector3(0f, 0.10f, 0f), new Vector3(0f, 6.75f, 0f), 0.16f, 0.11f, 8, steelDark, steelMid, true, false);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 6.52f, 0f), new Vector3(0f, 6.66f, 3.65f), 0.09f, 0.09f, steelDark, steelMid, Vector3.up);
            GreenWorldMeshes.AddOrientedBeam(body, new Vector3(0f, 5.72f, 0f), new Vector3(0f, 6.56f, 1.45f), 0.05f, 0.05f, steelDark, steelMid, Vector3.up);

            // Suspended 3-lens signal head facing oncoming traffic (-X) & opposite (+X) at z = 2.85 m, plus pole head!
            int activeLens = Mod(variant, 3); // 0 = red, 1 = amber, 2 = green
            Vector3[] headPos = { new Vector3(0f, 5.75f, 2.95f), new Vector3(0f, 3.55f, 0.24f) };
            for (int h = 0; h < headPos.Length; h++)
            {
                Vector3 hp = headPos[h];
                SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.22f);
                GreenWorldMeshes.AddAxisBox(body, hp.x - 0.22f, hp.x + 0.22f, hp.y - 0.56f, hp.y + 0.56f, hp.z - 0.22f, hp.z + 0.22f, hoodDark, steelMid, steelMid, true);

                float[] lensYs = { hp.y + 0.34f, hp.y, hp.y - 0.34f };
                for (int l = 0; l < 3; l++)
                {
                    float ly = lensYs[l];
                    // Protective curved visor hood over each lens on both -X and +X traffic faces.
                    for (int fx = -1; fx <= 1; fx += 2)
                    {
                        float xFace = hp.x + fx * 0.23f;
                        float xVis0 = Mathf.Min(xFace, xFace + fx * 0.20f);
                        float xVis1 = Mathf.Max(xFace, xFace + fx * 0.20f);
                        SetSurf(body, RealLook.PaintedSteel, 0.30f, false, 0.28f);
                        GreenWorldMeshes.AddAxisBox(body, xVis0, xVis1, ly + 0.09f, ly + 0.14f, hp.z - 0.14f, hp.z + 0.14f, hoodDark, hoodDark, hoodDark, true);

                        Vector3 nrm = fx > 0 ? Vector3.right : Vector3.left;
                        SceneryMeshBuilder target = (l == activeLens)
                            ? (l == 0 ? red : (l == 1 ? amber : green))
                            : body;
                        Color lc = (l == activeLens) ? Color.white : darkLens;
                        if (target == body) SetSurf(body, 0, 0f, false, 0.35f);
                        AddOutwardFaceQuad(target,
                            new Vector3(xFace, ly - 0.10f, hp.z - 0.10f), new Vector3(xFace, ly - 0.10f, hp.z + 0.10f),
                            new Vector3(xFace, ly + 0.10f, hp.z + 0.10f), new Vector3(xFace, ly + 0.10f, hp.z - 0.10f),
                            nrm, lc);
                    }
                }
            }

            return new TrafficLightSet
            {
                Body = body.ToMesh("NeonTrafficLightBody_" + variant + "|R"),
                GlowRed = red.TriangleCount > 0 ? red.ToMesh("NeonTrafficRed_" + variant + "|R") : null,
                GlowAmber = amber.TriangleCount > 0 ? amber.ToMesh("NeonTrafficAmber_" + variant + "|R") : null,
                GlowGreen = green.TriangleCount > 0 ? green.ToMesh("NeonTrafficGreen_" + variant + "|R") : null
            };
        }

        static Mesh BuildRealStreetBinCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color binDark = new Color(0.11f, 0.16f, 0.14f);
            Color binMid  = new Color(0.18f, 0.27f, 0.22f);
            Color steelDk = new Color(0.14f, 0.16f, 0.20f);
            Color steelMd = new Color(0.28f, 0.31f, 0.36f);
            Color rustMd  = new Color(0.30f, 0.23f, 0.18f);

            // Pair of municipal wheelie bins / metal trash cans & cardboard/crate stack beside wall.
            SetSurf(b, RealLook.PaintedSteel, 0.32f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -0.34f, 0.30f, 0.04f, 1.02f, -0.32f, 0.32f, binDark, binMid, binMid);
            GreenWorldMeshes.AddAxisBox(b, -0.38f, 0.34f, 1.00f, 1.12f, -0.36f, 0.36f, binDark, steelDk, steelMd, true);
            if (variant != 1)
            {
                SetSurf(b, RealLook.Corrugated, 0.42f, false, 0.24f);
                FoliageMeshes.AddCylinder(b, new Vector3(0.68f, -0.04f, 0.06f), new Vector3(0.68f, 0.86f, 0.06f),
                    0.26f, 0.29f, 8, steelDk, rustMd, true, false);
                FoliageMeshes.AddCylinder(b, new Vector3(0.68f, 0.84f, 0.06f), new Vector3(0.68f, 0.94f, 0.06f),
                    0.31f, 0.24f, 8, steelDk, steelMd, true, false);
            }
            else
            {
                SetSurf(b, RealLook.PaintedSteel, 0.32f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, 0.42f, 1.04f, 0.04f, 0.98f, -0.28f, 0.34f, steelDk, steelMd, steelMd);
                GreenWorldMeshes.AddAxisBox(b, 0.38f, 1.08f, 0.96f, 1.08f, -0.32f, 0.38f, steelDk, steelDk, steelMd, true);
            }
            return b.ToMesh("NeonStreetBinCluster_" + variant + "|R");
        }

        // Standalone low-rise street-level shopfront stall (tucked between Row-1 gaps along the sidewalk!):
        // steps, recessed door, sloped awning, lit gradient show window, shape icon (cup/bread/flower/bicycle/scissors),
        // rooftop neon glass tube + wall shine!
        static ShopStallSet BuildRealShopStall(int variant)
        {
            int v = Mod(variant, 5);
            var body = new SceneryMeshBuilder();
            var winB = new SceneryMeshBuilder();
            var neonB = new SceneryMeshBuilder();

            int[] wallSurfs = { RealLook.RedBrick, RealLook.Plaster, RealLook.StainedWall, RealLook.WornPlaster, RealLook.RedBrick };
            Color[] wallCols =
            {
                new Color(0.42f, 0.27f, 0.25f), new Color(0.36f, 0.36f, 0.40f),
                new Color(0.30f, 0.32f, 0.38f), new Color(0.38f, 0.34f, 0.32f),
                new Color(0.38f, 0.26f, 0.26f)
            };
            Color[] awCols =
            {
                new Color(0.48f, 0.14f, 0.18f), new Color(0.14f, 0.34f, 0.38f),
                new Color(0.42f, 0.30f, 0.14f), new Color(0.18f, 0.22f, 0.40f),
                new Color(0.34f, 0.16f, 0.36f)
            };
            int[] iconKinds = { 4, 6, 7, 5, 8 }; // Cup, Bread, Flower, Bicycle, Scissors!

            Color wCol = wallCols[v];
            Color wDark = Palette.Darker(wCol, 0.38f);
            Color wTop = Palette.Lighter(wCol, 0.12f);
            Color frameDark = new Color(0.11f, 0.13f, 0.18f);
            Color frameMid  = new Color(0.24f, 0.27f, 0.34f);
            Color stepCol   = new Color(0.33f, 0.34f, 0.38f);
            Color neonA = NeonPaletteColor(v);
            Color neonBCol = NeonPaletteColor(v + 1);

            const float hw = 2.65f;
            const float hd = 1.65f;
            const float h  = 3.85f;

            // Main single-storey shop box (skip away back face -Z? Keep all 4 sides cleanly since stalls sit on sidewalk corners).
            SetSurf(body, wallSurfs[v], 0.48f, false, 0.12f);
            AddVisibleTierBox(body, -hw, hw, -0.15f, h, -hd, hd, awayFace: 1, wDark, wCol, wTop, addRoof: true);

            // Upper parapet band with soft coloured neon wall shine on +Z front!
            AddWallGlowGrid(body, new Vector3(0f, h - 0.32f, hd + 0.02f), Vector3.right, Vector3.up, Vector3.forward,
                hw, 0.36f, frameDark, neonA, 0.62f, RealLook.StainedWall);
            AddRealNeonTubeChain(neonB, body, new Vector3(-hw + 0.12f, h - 0.18f, hd + 0.12f),
                new Vector3(hw - 0.12f, h - 0.18f, hd + 0.12f), Vector3.forward, neonA, 2.6f, 0.16f, 0.016f, 0.056f, true);

            // Recessed door + 2 concrete entrance steps on right (+X)
            SetSurf(body, RealLook.Planks, 0.36f, true, 0.26f);
            AddOutwardFaceQuad(body, new Vector3(1.36f, 0.24f, hd + 0.02f), new Vector3(2.38f, 0.24f, hd + 0.02f),
                new Vector3(2.38f, 2.38f, hd + 0.02f), new Vector3(1.36f, 2.38f, hd + 0.02f), Vector3.forward, new Color(0.16f, 0.12f, 0.10f));
            SetSurf(body, RealLook.StoneBlock, 0.45f, false, 0.20f);
            AddOutwardFaceQuad(body, new Vector3(1.30f, 0.24f, hd + 0.02f), new Vector3(2.44f, 0.24f, hd + 0.02f),
                new Vector3(2.44f, 0.24f, hd + 0.40f), new Vector3(1.30f, 0.24f, hd + 0.40f), Vector3.up, stepCol);
            AddOutwardFaceQuad(body, new Vector3(1.30f, 0.00f, hd + 0.40f), new Vector3(2.44f, 0.00f, hd + 0.40f),
                new Vector3(2.44f, 0.24f, hd + 0.40f), new Vector3(1.30f, 0.24f, hd + 0.40f), Vector3.forward, frameDark);
            AddOutwardFaceQuad(body, new Vector3(1.30f, 0.12f, hd + 0.40f), new Vector3(2.44f, 0.12f, hd + 0.40f),
                new Vector3(2.44f, 0.12f, hd + 0.68f), new Vector3(1.30f, 0.12f, hd + 0.68f), Vector3.up, stepCol);
            AddOutwardFaceQuad(body, new Vector3(1.30f, 0.00f, hd + 0.68f), new Vector3(2.44f, 0.00f, hd + 0.68f),
                new Vector3(2.44f, 0.12f, hd + 0.68f), new Vector3(1.30f, 0.12f, hd + 0.68f), Vector3.forward, frameDark);

            // Large recessed lit show window on left (-2.38..+1.16) with warm/cool room gradient + geometric neon icon!
            bool warm = (v != 3);
            Color sCeil  = warm ? new Color(1.00f, 0.88f, 0.66f) : new Color(0.76f, 0.90f, 1.00f);
            Color sFloor = warm ? new Color(0.60f, 0.46f, 0.32f) : new Color(0.46f, 0.56f, 0.66f);
            AddOutwardFaceQuad(winB, new Vector3(-2.36f, 0.58f, hd + 0.02f), new Vector3(1.14f, 0.58f, hd + 0.02f),
                new Vector3(1.14f, 2.74f, hd + 0.02f), new Vector3(-2.36f, 2.74f, hd + 0.02f), Vector3.forward, sCeil, sFloor, sCeil);

            // 12 cm show-window reveal sill + side jambs
            SetSurf(body, RealLook.PaintedSteel, 0.35f, false, 0.22f);
            AddOutwardFaceQuad(body, new Vector3(-2.40f, 0.58f, hd + 0.02f), new Vector3(1.18f, 0.58f, hd + 0.02f),
                new Vector3(1.18f, 0.58f, hd + 0.16f), new Vector3(-2.40f, 0.58f, hd + 0.16f), Vector3.up, frameMid);
            AddOutwardFaceQuad(body, new Vector3(-2.40f, 0.02f, hd + 0.16f), new Vector3(1.18f, 0.02f, hd + 0.16f),
                new Vector3(1.18f, 0.58f, hd + 0.16f), new Vector3(-2.40f, 0.58f, hd + 0.16f), Vector3.forward, frameDark);

            // Hanging neon shape icon inside the show window (cup, bread, flower, bicycle, scissors — NO text!)
            AddShapeNeonIcon(neonB, null, new Vector3(-0.62f, 1.72f, hd + 0.09f), Vector3.right, Vector3.up, Vector3.forward,
                0.52f, iconKinds[v], neonA, neonBCol, false);

            // Sloped wet Linen awning overhanging the sidewalk!
            Color awCol = awCols[v];
            Color awDk  = Palette.Darker(awCol, 0.32f);
            SetSurf(body, RealLook.Linen, 0.15f, false, 0.08f);
            AddOutwardFaceQuad(body, new Vector3(-hw + 0.08f, 3.04f, hd + 0.04f), new Vector3(hw - 0.08f, 3.04f, hd + 0.04f),
                new Vector3(hw - 0.08f, 2.46f, hd + 1.24f), new Vector3(-hw + 0.08f, 2.46f, hd + 1.24f), new Vector3(0f, 0.85f, 0.52f), awCol, awDk, awCol);
            SetSurf(body, RealLook.Linen, 0.15f, false, 0.44f);
            AddOutwardFaceQuad(body, new Vector3(-hw + 0.08f, 3.04f, hd + 0.04f), new Vector3(-hw + 0.08f, 2.46f, hd + 1.24f),
                new Vector3(hw - 0.08f, 2.46f, hd + 1.24f), new Vector3(hw - 0.08f, 3.04f, hd + 0.04f), new Vector3(0f, -0.85f, -0.52f), awDk);
            SetSurf(body, RealLook.Linen, 0.15f, false, 0.16f);
            AddOutwardFaceQuad(body, new Vector3(-hw + 0.08f, 2.24f, hd + 1.24f), new Vector3(hw - 0.08f, 2.24f, hd + 1.24f),
                new Vector3(hw - 0.08f, 2.46f, hd + 1.24f), new Vector3(-hw + 0.08f, 2.46f, hd + 1.24f), Vector3.forward, awDk);

            return new ShopStallSet
            {
                Body = body.ToMesh("NeonShopStallBody_" + v + "|R"),
                WinGlow = winB.ToMesh("NeonShopStallWin_" + v + "|R"),
                NeonGlow = neonB.ToMesh("NeonShopStallNeon_" + v + "|R"),
                HalfW = hw,
                Height = h
            };
        }

        static Mesh BuildRealStreetBench(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color ironDark = new Color(0.10f, 0.12f, 0.16f);
            Color ironMid  = new Color(0.20f, 0.23f, 0.29f);
            Color woodDark = variant == 0 ? new Color(0.24f, 0.17f, 0.11f) : new Color(0.20f, 0.22f, 0.24f);
            Color woodMid  = variant == 0 ? new Color(0.39f, 0.27f, 0.17f) : new Color(0.32f, 0.34f, 0.37f);

            // Cast-iron side frames + armrests.
            SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.22f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * 0.78f;
                GreenWorldMeshes.AddAxisBox(b, x - 0.04f, x + 0.04f, -0.04f, 0.56f, -0.26f, 0.26f, ironDark, ironMid, ironMid);
                GreenWorldMeshes.AddAxisBox(b, x - 0.04f, x + 0.04f,  0.44f, 0.88f, -0.32f, -0.20f, ironDark, ironMid, ironMid);
            }
            // Individual seat & backrest wooden slats with gaps!
            SetSurf(b, RealLook.Planks, 0.50f, false, 0.14f);
            for (int pl = 0; pl < 3; pl++)
            {
                float pz = -0.22f + pl * 0.16f;
                GreenWorldMeshes.AddAxisBox(b, -0.92f, 0.92f, 0.43f, 0.48f, pz, pz + 0.11f, woodDark, woodMid, woodMid, true);
            }
            for (int pl = 0; pl < 2; pl++)
            {
                float py = 0.58f + pl * 0.16f;
                GreenWorldMeshes.AddAxisBox(b, -0.92f, 0.92f, py, py + 0.11f, -0.29f, -0.22f, woodDark, woodMid, woodMid, true);
            }
            return b.ToMesh("NeonStreetBench_" + variant + "|R");
        }

        static Mesh BuildRealBikeStand(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color concDark = new Color(0.18f, 0.20f, 0.24f);
            Color concTop  = new Color(0.32f, 0.34f, 0.39f);
            Color steelDk  = new Color(0.14f, 0.17f, 0.22f);
            Color steelMd  = new Color(0.32f, 0.36f, 0.42f);
            Color bikeCol  = variant == 0 ? new Color(0.18f, 0.40f, 0.46f) : new Color(0.46f, 0.20f, 0.24f);
            Color tireCol  = new Color(0.08f, 0.09f, 0.11f);

            // Low concrete anchor curb + 3 inverted-U tubular steel bike hoops!
            SetSurf(b, RealLook.ConcreteFloor, 0.48f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -1.05f, 1.05f, -0.06f, 0.08f, -0.44f, 0.44f, concDark, concTop, concTop);
            SetSurf(b, RealLook.PaintedSteel, 0.36f, false, 0.14f);
            for (int h = -1; h <= 1; h++)
            {
                float hx = h * 0.72f;
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hx, 0.06f, -0.32f), new Vector3(hx, 0.80f, -0.32f), 0.028f, 0.028f, steelDk, steelMd, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hx, 0.06f,  0.32f), new Vector3(hx, 0.80f,  0.32f), 0.028f, 0.028f, steelDk, steelMd, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hx, 0.80f, -0.32f), new Vector3(hx, 0.80f,  0.32f), 0.028f, 0.028f, steelDk, steelMd, Vector3.up);
            }

            // Parked city bicycle resting against one hoop on variant 1!
            if (variant == 1)
            {
                float bx = 0.24f;
                SetSurf(b, RealLook.RubberTile, 0.30f, false, 0.26f);
                FoliageMeshes.AddCylinder(b, new Vector3(bx - 0.03f, 0.34f, -0.52f), new Vector3(bx + 0.03f, 0.34f, -0.52f), 0.33f, 0.33f, 8, tireCol, tireCol, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3(bx - 0.03f, 0.34f,  0.54f), new Vector3(bx + 0.03f, 0.34f,  0.54f), 0.33f, 0.33f, 8, tireCol, tireCol, true, true);
                SetSurf(b, RealLook.PaintedSteel, 0.25f, false, 0.14f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(bx, 0.34f, -0.52f), new Vector3(bx, 0.76f, -0.14f), 0.024f, 0.024f, bikeCol, bikeCol, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(bx, 0.76f, -0.14f), new Vector3(bx, 0.78f,  0.34f), 0.024f, 0.024f, bikeCol, bikeCol, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(bx, 0.34f,  0.54f), new Vector3(bx, 0.94f,  0.30f), 0.024f, 0.024f, bikeCol, bikeCol, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(bx - 0.26f, 0.94f, 0.30f), new Vector3(bx + 0.26f, 0.94f, 0.30f), 0.022f, 0.022f, steelDk, steelMd, Vector3.up);
            }
            return b.ToMesh("NeonBikeStand_" + variant + "|R");
        }

        static Mesh BuildRealPowerBox(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color concDark  = new Color(0.18f, 0.20f, 0.24f);
            Color concTop   = new Color(0.32f, 0.34f, 0.39f);
            Color boxDark   = variant == 0 ? new Color(0.14f, 0.19f, 0.17f) : new Color(0.17f, 0.19f, 0.23f);
            Color boxMid    = variant == 0 ? new Color(0.24f, 0.31f, 0.28f) : new Color(0.30f, 0.33f, 0.38f);
            Color rustMid   = new Color(0.30f, 0.22f, 0.17f);

            SetSurf(b, RealLook.ConcreteFloor, 0.50f, false, 0.26f);
            GreenWorldMeshes.AddAxisBox(b, -0.72f, 0.72f, -0.12f, 0.18f, -0.52f, 0.52f, concDark, concTop, concTop);
            SetSurf(b, RealLook.PaintedSteel, 0.42f, false, 0.16f);
            GreenWorldMeshes.AddAxisBox(b, -0.60f, 0.60f, 0.16f, 1.54f, -0.40f, 0.40f, boxDark, boxMid, boxMid);
            SetSurf(b, RealLook.RustMetal, 0.40f, false, 0.18f);
            GreenWorldMeshes.AddAxisBox(b, -0.65f, 0.65f, 1.52f, 1.62f, -0.45f, 0.45f, boxDark, rustMid, boxMid, true);
            // Louver vents on front + flanged vertical conduit pipe on side!
            SetSurf(b, RealLook.Shutter, 0.45f, false, 0.26f);
            AddOutwardFaceQuad(b, new Vector3(-0.46f, 0.86f, 0.42f), new Vector3(0.46f, 0.86f, 0.42f),
                new Vector3(0.46f, 1.34f, 0.42f), new Vector3(-0.46f, 1.34f, 0.42f), Vector3.forward, boxMid);
            SetSurf(b, RealLook.RustMetal, 0.42f, false, 0.22f);
            AddFlangedPipe(b, new Vector3(0.66f, 0.16f, 0.0f), new Vector3(0.66f, 1.32f, 0.0f), 0.055f, 2, boxDark, rustMid);
            return b.ToMesh("NeonPowerBox_" + variant + "|R");
        }

        static Mesh BuildRealSteamGrate()
        {
            var b = new SceneryMeshBuilder();
            Color frameCol = new Color(0.16f, 0.18f, 0.22f);
            Color pitDark  = new Color(0.03f, 0.04f, 0.06f);
            Color ironTop  = new Color(0.28f, 0.30f, 0.35f);

            // Concrete kerb surround + dark recessed shaft + iron treadplate grate bars!
            SetSurf(b, RealLook.ConcreteFloor, 0.46f, false, 0.24f);
            AddOutwardFaceQuad(b, new Vector3(-0.78f, 0.03f, -0.52f), new Vector3(-0.78f, 0.03f, 0.52f),
                new Vector3(0.78f, 0.03f, 0.52f), new Vector3(0.78f, 0.03f, -0.52f), Vector3.up, frameCol);
            SetSurf(b, 0, 0f, false, 0.48f);
            AddOutwardFaceQuad(b, new Vector3(-0.62f, 0.042f, -0.38f), new Vector3(-0.62f, 0.042f, 0.38f),
                new Vector3(0.62f, 0.042f, 0.38f), new Vector3(0.62f, 0.042f, -0.38f), Vector3.up, pitDark);
            SetSurf(b, RealLook.TreadPlate, 0.45f, false, 0.16f);
            for (int k = -3; k <= 3; k++)
            {
                float gx = k * 0.17f;
                AddOutwardFaceQuad(b, new Vector3(gx - 0.032f, 0.052f, -0.40f), new Vector3(gx - 0.032f, 0.052f, 0.40f),
                    new Vector3(gx + 0.032f, 0.052f, 0.40f), new Vector3(gx + 0.032f, 0.052f, -0.40f), Vector3.up, ironTop);
            }
            return b.ToMesh("NeonSteamGrate|R");
        }

        // Parked car draped under a rain-damp woven tarpaulin cover (Linen, sagging folds, exposed lower tyres)!
        static Mesh BuildRealCoveredCar(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color[] tarpCols =
            {
                new Color(0.28f, 0.31f, 0.36f), // rain-darkened silver-grey cover
                new Color(0.24f, 0.29f, 0.25f), // dark olive-slate tarp
                new Color(0.26f, 0.24f, 0.30f)  // charcoal canvas tarp
            };
            Color tarpTop  = tarpCols[Mod(variant, tarpCols.Length)];
            Color tarpMid  = Palette.Darker(tarpTop, 0.22f);
            Color tarpHem  = Palette.Darker(tarpTop, 0.44f);
            Color tireCol  = new Color(0.07f, 0.08f, 0.10f);

            const float hw = 0.98f;
            const float hl = 2.18f;

            // Four dark rubber tyres peeking out beneath the hem of the cover!
            SetSurf(b, RealLook.RubberTile, 0.32f, false, 0.34f);
            float[] wz = { -1.28f, 1.28f };
            for (int iz = 0; iz < 2; iz++)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    FoliageMeshes.AddCylinder(b, new Vector3(sx * (hw - 0.20f), 0.32f, wz[iz]),
                        new Vector3(sx * (hw + 0.04f), 0.32f, wz[iz]), 0.32f, 0.32f, 8, tireCol, tireCol, true, true);
                }
            }

            // Sculpted 5-section draped tarpaulin hull (front bumper -> hood -> windshield -> roof -> trunk -> rear)!
            float[] zs = { -hl, -hl * 0.72f, -hl * 0.42f,  hl * 0.18f,  hl * 0.56f,  hl };
            float[] ys = { 0.80f, 0.94f,     1.46f,        1.48f,       0.92f,       0.72f };
            float[] ws = { 0.90f, 0.98f,     0.78f,        0.78f,       0.96f,       0.86f };
            float hemY = 0.28f;

            SetSurf(b, RealLook.Linen, 0.28f, false, 0.14f);
            for (int s = 0; s < zs.Length - 1; s++)
            {
                float z0 = zs[s], z1 = zs[s + 1];
                float y0 = ys[s], y1 = ys[s + 1];
                float w0 = ws[s], w1 = ws[s + 1];
                // Top draped sheet over hood/windshield/roof/trunk
                AddOutwardFaceQuad(b, new Vector3(-w0, y0, z0), new Vector3(-w1, y1, z1),
                    new Vector3(w1, y1, z1), new Vector3(w0, y0, z0), Vector3.up, tarpTop, tarpMid, tarpTop);
                // Gently flared hanging skirt drapes on left & right sides (hem slightly wider/billowed)
                float hW0 = hw + (s == 2 ? 0.05f : 0.01f);
                float hW1 = hw + (s == 1 ? 0.05f : 0.01f);
                AddOutwardFaceQuad(b, new Vector3(hW0, hemY, z0), new Vector3(hW1, hemY, z1),
                    new Vector3(w1, y1, z1), new Vector3(w0, y0, z0), Vector3.right, tarpMid, tarpHem, tarpTop);
                AddOutwardFaceQuad(b, new Vector3(-hW1, hemY, z1), new Vector3(-hW0, hemY, z0),
                    new Vector3(-w0, y0, z0), new Vector3(-w1, y1, z1), Vector3.left, tarpMid, tarpHem, tarpTop);
            }
            // Draped front (+Z) & rear (-Z) end flaps
            AddOutwardFaceQuad(b, new Vector3(-hw, hemY, hl), new Vector3(hw, hemY, hl),
                new Vector3(ws[5], ys[5], hl), new Vector3(-ws[5], ys[5], hl), Vector3.forward, tarpMid, tarpHem, tarpTop);
            AddOutwardFaceQuad(b, new Vector3(hw, hemY, -hl), new Vector3(-hw, hemY, -hl),
                new Vector3(-ws[0], ys[0], -hl), new Vector3(ws[0], ys[0], -hl), Vector3.back, tarpMid, tarpHem, tarpTop);

            return b.ToMesh("NeonCoveredCar_" + variant + "|R");
        }

        // =====================================================================================
        //  PART 4: MINE (DEEP DELVE) REAL MESH BUILDERS
        //  Surfaces used strictly from Mine's 18 loaded layers:
        //  Rock, Cliff, Rubble, StonyDirt, DirtRoad, Bark, TreadPlate, ConcreteFloor,
        //  MossyRock, Soil, Corrugated, WornPlaster, StoneBlock, Planks, SandyGround,
        //  Linen, Leather, RustMetal.
        // =====================================================================================

        /// <summary>
        /// Real 6-sided natural quartz prism: cloudy milky foot (0..36%) grading into clear sharp
        /// upper facets and an asymmetric natural rhombohedral crystal point.
        /// When <paramref name="cloudyFootTarget"/> is supplied (e.g. non-emissive rock/mineral body),
        /// the lower 36% milky hexagonal foot goes there (opaque lit mineral, zero glow) while the
        /// upper 64% clear prism + tip goes into <paramref name="glowTipTarget"/> (weak quartz glow).
        /// </summary>
        internal static void AddHexQuartzSpire(SceneryMeshBuilder b, Vector3 baseCenter, Vector3 axisDir,
                                               float length, float radius, int seed)
        {
            AddHexQuartzSpireSplit(b, b, baseCenter, axisDir, length, radius, seed);
        }

        static void AddHexQuartzSpireSplit(SceneryMeshBuilder cloudyFootTarget, SceneryMeshBuilder glowTipTarget,
                                           Vector3 baseCenter, Vector3 axisDir, float length, float radius, int seed)
        {
            const int sides = 6;
            Vector3 up = axisDir.normalized;
            Vector3 refV = Mathf.Abs(up.y) < 0.90f ? Vector3.up : Vector3.right;
            Vector3 uAxis = Vector3.Cross(refV, up).normalized;
            Vector3 vAxis = Vector3.Cross(up, uAxis).normalized;

            float cloudyH = length * 0.35f;
            float shaftH  = length * 0.76f;
            Vector3 midCenter = baseCenter + up * cloudyH;
            Vector3 shdCenter = baseCenter + up * shaftH;
            // Slightly off-axis natural quartz termination apex.
            Vector3 apexOff = (uAxis * (SceneryNoise.Hash(seed, 3, 7) - 0.5f)
                             + vAxis * (SceneryNoise.Hash(seed, 5, 11) - 0.5f)) * (radius * 0.32f);
            Vector3 tip = baseCenter + up * length + apexOff;

            var bot = new Vector3[sides];
            var mid = new Vector3[sides];
            var shd = new Vector3[sides];
            float rotPhase = SceneryNoise.Hash(seed, 1, 13) * 1.047f;

            for (int j = 0; j < sides; j++)
            {
                float a = rotPhase + (j / (float)sides) * Mathf.PI * 2f;
                // Real quartz has slightly unequal alternating prism widths.
                float sideMul = ((j & 1) == 0 ? 1.05f : 0.95f) * (0.94f + 0.12f * SceneryNoise.Hash(seed, j, 19));
                Vector3 radial = uAxis * Mathf.Cos(a) + vAxis * Mathf.Sin(a);
                bot[j] = baseCenter + radial * (radius * 0.98f * sideMul);
                mid[j] = midCenter  + radial * (radius * 1.00f * sideMul);
                float shdJit = ((j & 1) == 0 ? 0.04f : -0.04f) * length;
                shd[j] = shdCenter + up * shdJit + radial * (radius * 0.93f * sideMul);
            }

            // The colour comes from the glow material; here only how much light each part lets through:
            // dark where the crystal grows out of the rock, clear and bright at the shoulders and the tip.
            glowTipTarget.Surface = 0;
            for (int j = 0; j < sides; j++)
            {
                int jn = (j + 1) % sides;
                Vector3 outDir = ((mid[j] + mid[jn]) * 0.5f - midCenter).normalized;
                // Neighbouring facets differ a lot, as cut glass does; one edge of each facet is lighter.
                float facet = (j % 3 == 0 ? 1.00f : (j % 3 == 1 ? 0.62f : 0.80f)) * (0.86f + 0.28f * SceneryNoise.Hash(seed, j, 41));
                Color F(float a) { a = Mathf.Clamp01(a); return new Color(a, a, a, 1f); }
                Color b0 = F(0.20f * facet), b1 = F(0.30f * facet);
                Color m0 = F(0.46f * facet), m1 = F(0.68f * facet);
                Color s0 = F(0.74f * facet), s1 = F(0.98f * facet);
                Color tp = F(0.88f + 0.12f * facet);

                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
                {
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), outDir) >= 0f) glowTipTarget.AddFlatQuad(a, b, c, d, ca, cb, cc, cd);
                    else glowTipTarget.AddFlatQuad(a, d, c, b, ca, cd, cc, cb);
                }
                Quad(bot[j], bot[jn], mid[jn], mid[j], b0, b1, m1, m0);
                Quad(mid[j], mid[jn], shd[jn], shd[j], m0, m1, s1, s0);

                Vector3 triOut = (outDir + up * 0.65f).normalized;
                if (Vector3.Dot(Vector3.Cross(shd[jn] - shd[j], tip - shd[j]), triOut) >= 0f)
                    glowTipTarget.AddFlatTriangle(shd[j], shd[jn], tip, F(0.92f * facet), F(1.0f * facet), tp);
                else
                    glowTipTarget.AddFlatTriangle(shd[jn], shd[j], tip, F(1.0f * facet), F(0.92f * facet), tp);
            }
            cloudyFootTarget.SurfaceShade = 0f;
            glowTipTarget.SurfaceShade = 0f;
        }

        // -------------------------------------------------------------------------------------
        //  4A. Real Rough Wet Cavern Walls & Rock Pillars (Rock, Cliff, wet dark tint, real relief)
        // -------------------------------------------------------------------------------------

        static Mesh BuildRealCavernWall(int variant)
        {
            int seed = 8819 + variant * 577;
            bool isBalanced = LookSettings.Current == LookTier.Balanced;
            var b = new SceneryMeshBuilder();

            int segs = isBalanced ? 10 : 11;
            int rings = isBalanced ? 5 : 6;
            float baseRx = variant == 0 ? 7.6f : (variant == 1 ? 6.0f : (variant == 2 ? 4.4f : 9.2f));
            float baseRz = variant == 0 ? 5.8f : (variant == 1 ? 4.8f : (variant == 2 ? 4.2f : 6.4f));
            float height = variant == 0 ? 15.5f : (variant == 1 ? 11.8f : (variant == 2 ? 17.5f : 13.0f));

            float[] hFrac = isBalanced
                ? new[] { -0.06f, 0.22f, 0.52f, 0.78f, 1.00f }
                : new[] { -0.06f, 0.17f, 0.42f, 0.65f, 0.86f, 1.00f };
            // Stepped overhangs and undercut fracture shelves for real cavern rock relief!
            float[] rMul = isBalanced
                ? (variant == 2
                    ? new[] { 1.18f, 0.94f, 0.96f, 0.78f, 0.50f }
                    : new[] { 1.16f, 0.95f, 0.90f, 0.72f, 0.48f })
                : (variant == 2
                    ? new[] { 1.18f, 0.92f, 0.98f, 0.86f, 0.74f, 0.50f }
                    : new[] { 1.16f, 0.96f, 0.88f, 0.93f, 0.68f, 0.48f });

            // Wet dark cavern slate, damp ironstone & deep wet crevice shading (never cartoonish bright purple).
            Color[] stripBot =
            {
                new Color(0.27f, 0.28f, 0.33f), // wet damp basal rock
                new Color(0.36f, 0.37f, 0.43f), // dark wet slate
                new Color(0.45f, 0.38f, 0.34f), // damp iron-ochre mineral seam
                new Color(0.35f, 0.37f, 0.43f), // wet dark cliff face
                new Color(0.42f, 0.43f, 0.49f)  // upper fractured shale
            };
            Color[] stripTop =
            {
                new Color(0.36f, 0.37f, 0.43f),
                new Color(0.44f, 0.42f, 0.46f),
                new Color(0.52f, 0.44f, 0.38f),
                new Color(0.43f, 0.45f, 0.51f),
                new Color(0.51f, 0.52f, 0.57f)
            };

            var verts = new Vector3[rings * segs];
            for (int r = 0; r < rings; r++)
            {
                float y = height * hFrac[r];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * Mathf.PI * 2f + (SceneryNoise.Hash(j, r, seed + 5) - 0.5f) * 0.16f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    // Deeper craggy rib relief than legacy smooth loft!
                    float ridge = 0.68f + 0.58f * SceneryNoise.Ridged2D(ca * 2.2f + r * 0.85f, sa * 2.2f - r * 0.6f, 2, seed);
                    float rx = baseRx * rMul[r] * ridge;
                    float rz = baseRz * rMul[r] * ridge;
                    float ledgeY = y + (SceneryNoise.Hash(j, r, seed + 19) - 0.5f) * 1.15f;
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
                    float jit = 0.88f + 0.24f * SceneryNoise.Hash(j, s, seed + 47);
                    botCols[s * segs + j] = FoliageMeshes.ScaleRgb(stripBot[s], jit);
                    topCols[s * segs + j] = FoliageMeshes.ScaleRgb(stripTop[s], jit);
                }
            }

            // Main fractured cavern mass using Cliff photo surface with sharp fracture creases.
            SetSurf(b, RealLook.Cliff, 0.55f, false, 0.18f);
            b.AddStratifiedLoft(verts, rings, segs, botCols, topCols,
                capTop: true, capCenter: new Vector3(0f, height * 1.05f, 0f),
                capCenterCol: new Color(0.48f, 0.49f, 0.54f), capEdgeCol: new Color(0.37f, 0.38f, 0.44f),
                creaseCos: 0.56f);

            // Broken angular wet Rock basal spur(s) anchoring the cliff foot!
            SetSurf(b, RealLook.Rock, 0.55f, false, 0.28f);
            AddBrokenRockBlock(b, new Vector3(baseRx * 0.60f, -0.45f, baseRz * 0.34f),
                new Vector3(0.7f, 0f, 0.7f).normalized,
                baseRx * 0.44f, height * 0.32f, baseRz * 0.38f,
                stripBot[0], stripBot[1], stripTop[1], seed + 71, sides: 5);
            if (!isBalanced)
            {
                SetSurf(b, RealLook.MossyRock, 0.45f, false, 0.32f);
                AddBrokenRockBlock(b, new Vector3(-baseRx * 0.52f, -0.45f, -baseRz * 0.40f),
                    new Vector3(-0.6f, 0f, -0.8f).normalized,
                    baseRx * 0.34f, height * 0.24f, baseRz * 0.32f,
                    stripBot[0], stripBot[1], stripTop[2], seed + 109, sides: 5);
            }

            return b.ToMesh("CavernWall_" + variant + "|R");
        }

        // -------------------------------------------------------------------------------------
        //  4B. Real Quartz Crystal Clusters — 6-Sided, Varied Lengths, Cloudy Foot -> Clear Tip
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildRealCrystalCluster(int variant)
        {
            int seed = 9311 + variant * 409;
            bool isBalanced = LookSettings.Current == LookTier.Balanced;
            var rockBase = new SceneryMeshBuilder();
            var glowCrystals = new SceneryMeshBuilder();

            Color rockBot = new Color(0.24f, 0.25f, 0.30f);
            Color rockMid = new Color(0.36f, 0.37f, 0.43f);
            Color rockTop = new Color(0.45f, 0.46f, 0.52f);
            Color milkyFoot = new Color(0.62f, 0.65f, 0.70f);
            Color milkyTip  = new Color(0.78f, 0.81f, 0.85f);

            float socketR = variant == 0 ? 2.45f : (variant == 1 ? 1.70f : (variant == 2 ? 1.60f : 1.08f));
            float socketH = variant == 0 ? 1.25f : (variant == 1 ? 0.92f : (variant == 2 ? 0.88f : 0.56f));

            // Fractured wet dark host rock socket (broken rock block, never a smooth cylinder!).
            SetSurf(rockBase, RealLook.Rock, 0.55f, false, 0.26f);
            AddBrokenRockBlock(rockBase, new Vector3(0f, -0.28f, 0f), Vector3.forward,
                socketR, socketH, socketR * 0.92f, rockBot, rockMid, rockTop, seed + 3, sides: 6);

            // Cloudy milky-quartz mineral root collar hugging the crystal feet on Best tier!
            if (!isBalanced)
            {
                SetSurf(rockBase, RealLook.WornPlaster, 0.08f, false, 0.18f);
                AddBrokenRockBlock(rockBase, new Vector3(0f, socketH * 0.32f, 0f), new Vector3(0.4f, 0f, 0.9f).normalized,
                    socketR * 0.60f, socketH * 0.64f, socketR * 0.56f, rockMid, milkyFoot, milkyTip, seed + 31, sides: 5);
            }

            // Six-sided natural quartz prisms of widely varied lengths: cloudy milky foot in Body,
            // clear faceted upper shaft + crystal tip in Glow (weak mineral glow)!
            int spireCount = isBalanced
                ? (variant == 0 ? 6 : (variant == 1 ? 5 : (variant == 2 ? 4 : 3)))
                : (variant == 0 ? 8 : (variant == 1 ? 6 : (variant == 2 ? 5 : 4)));
            for (int k = 0; k < spireCount; k++)
            {
                bool isHero = (k == 0);
                bool isBaby = (k >= spireCount - 2);
                float az = (k / (float)Mathf.Max(1, spireCount - 1)) * Mathf.PI * 2f + SceneryNoise.Hash(k, seed, 7) * 0.72f;
                float tiltDeg = isHero
                    ? (3f + SceneryNoise.Hash(k, seed, 13) * 8f)
                    : (isBaby ? (34f + SceneryNoise.Hash(k, seed, 19) * 24f) : (14f + SceneryNoise.Hash(k, seed, 19) * 26f));

                float len;
                float rad;
                if (variant == 0)
                {
                    len = isHero ? 5.7f : (isBaby ? Mathf.Lerp(1.1f, 2.0f, SceneryNoise.Hash(k, seed, 29)) : Mathf.Lerp(2.3f, 4.6f, SceneryNoise.Hash(k, seed, 29)));
                    rad = isHero ? 0.64f : (isBaby ? Mathf.Lerp(0.20f, 0.32f, SceneryNoise.Hash(k, seed, 37)) : Mathf.Lerp(0.32f, 0.52f, SceneryNoise.Hash(k, seed, 37)));
                }
                else if (variant == 1)
                {
                    len = isHero ? 3.9f : (isBaby ? Mathf.Lerp(0.85f, 1.45f, SceneryNoise.Hash(k, seed, 29)) : Mathf.Lerp(1.8f, 3.2f, SceneryNoise.Hash(k, seed, 29)));
                    rad = isHero ? 0.48f : (isBaby ? Mathf.Lerp(0.16f, 0.26f, SceneryNoise.Hash(k, seed, 37)) : Mathf.Lerp(0.25f, 0.40f, SceneryNoise.Hash(k, seed, 37)));
                }
                else if (variant == 2)
                {
                    len = isHero ? 5.2f : (isBaby ? Mathf.Lerp(1.1f, 1.9f, SceneryNoise.Hash(k, seed, 29)) : Mathf.Lerp(2.5f, 4.3f, SceneryNoise.Hash(k, seed, 29)));
                    rad = isHero ? 0.40f : (isBaby ? Mathf.Lerp(0.16f, 0.24f, SceneryNoise.Hash(k, seed, 37)) : Mathf.Lerp(0.22f, 0.34f, SceneryNoise.Hash(k, seed, 37)));
                }
                else
                {
                    len = isHero ? 1.95f : (isBaby ? Mathf.Lerp(0.55f, 0.95f, SceneryNoise.Hash(k, seed, 29)) : Mathf.Lerp(1.05f, 1.65f, SceneryNoise.Hash(k, seed, 29)));
                    rad = isHero ? 0.30f : (isBaby ? Mathf.Lerp(0.12f, 0.18f, SceneryNoise.Hash(k, seed, 37)) : Mathf.Lerp(0.18f, 0.26f, SceneryNoise.Hash(k, seed, 37)));
                }

                float tiltRad = tiltDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(
                    Mathf.Cos(az) * Mathf.Sin(tiltRad),
                    Mathf.Cos(tiltRad),
                    Mathf.Sin(az) * Mathf.Sin(tiltRad)).normalized;
                Vector3 rootPt = isHero
                    ? new Vector3(0f, socketH * 0.22f, 0f)
                    : new Vector3(Mathf.Cos(az) * socketR * (isBaby ? 0.46f : 0.34f), socketH * 0.20f, Mathf.Sin(az) * socketR * (isBaby ? 0.46f : 0.34f));

                AddHexQuartzSpireSplit(rockBase, glowCrystals, rootPt, dir, len, rad, seed + k * 53);
            }

            return new PairedMesh
            {
                Body = rockBase.ToMesh("CrystalBase_" + variant + "|R"),
                Glow = glowCrystals.ToMesh("CrystalSpire_" + variant + "|R")
            };
        }

        static Mesh BuildRealSmallCrystalShard(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 9551 + variant * 137;
            AddHexQuartzSpire(b, new Vector3(0f, -0.10f, 0f), new Vector3(0.08f, 0.99f, 0.06f).normalized,
                variant == 0 ? 1.48f : 1.08f, variant == 0 ? 0.24f : 0.20f, seed + 1);
            AddHexQuartzSpire(b, new Vector3(0.20f, -0.10f, 0.14f), new Vector3(0.46f, 0.86f, 0.22f).normalized,
                variant == 0 ? 0.92f : 0.68f, variant == 0 ? 0.16f : 0.14f, seed + 19);
            AddHexQuartzSpire(b, new Vector3(-0.18f, -0.10f, -0.12f), new Vector3(-0.38f, 0.89f, -0.24f).normalized,
                variant == 0 ? 0.72f : 0.54f, variant == 0 ? 0.14f : 0.12f, seed + 43);
            if (variant == 0)
            {
                AddHexQuartzSpire(b, new Vector3(0.06f, -0.10f, -0.22f), new Vector3(0.18f, 0.78f, -0.60f).normalized,
                    0.56f, 0.12f, seed + 71);
            }
            return b.ToMesh("SmallCrystalShard_" + variant + "|R");
        }

        // -------------------------------------------------------------------------------------
        //  4C. Real Riveted Steel Ore Carts (TreadPlate & RustMetal, ribs, rivets, couplings)
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildRealMineCart(int variant)
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color steelDark  = new Color(0.14f, 0.15f, 0.18f);
            Color steelMid   = variant == 0 ? new Color(0.26f, 0.28f, 0.32f) : new Color(0.30f, 0.24f, 0.21f);
            Color steelLight = new Color(0.40f, 0.42f, 0.46f);
            Color rustDark   = new Color(0.28f, 0.18f, 0.13f);
            Color rustMid    = new Color(0.42f, 0.27f, 0.18f);
            Color woodDark   = new Color(0.24f, 0.16f, 0.10f);
            Color woodMid    = new Color(0.38f, 0.26f, 0.16f);
            Color oreDark    = new Color(0.13f, 0.14f, 0.17f);
            Color oreMid     = new Color(0.24f, 0.24f, 0.27f);
            Color oreCopper  = new Color(0.42f, 0.28f, 0.17f);

            // Narrow-gauge flanged steel wheelsets (0.96 m gauge) + axle journal boxes!
            SetSurf(body, RealLook.RustMetal, 0.45f, false, 0.24f);
            float[] wz = { -0.68f, 0.68f };
            for (int iz = 0; iz < 2; iz++)
            {
                FoliageMeshes.AddCylinder(body, new Vector3(-0.56f, 0.28f, wz[iz]), new Vector3(0.56f, 0.28f, wz[iz]),
                    0.065f, 0.065f, 6, steelDark, steelLight, false, false);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    // Main wheel tread + inner larger rail flange disc + axle hub cap!
                    FoliageMeshes.AddCylinder(body, new Vector3(sx * 0.42f, 0.28f, wz[iz]), new Vector3(sx * 0.55f, 0.28f, wz[iz]),
                        0.27f, 0.27f, 10, steelDark, steelLight, true, true);
                    FoliageMeshes.AddCylinder(body, new Vector3(sx * 0.39f, 0.28f, wz[iz]), new Vector3(sx * 0.43f, 0.28f, wz[iz]),
                        0.31f, 0.31f, 10, steelDark, rustMid, true, true);
                    FoliageMeshes.AddCylinder(body, new Vector3(sx * 0.54f, 0.28f, wz[iz]), new Vector3(sx * 0.60f, 0.28f, wz[iz]),
                        0.10f, 0.09f, 6, rustDark, steelLight, true, false);
                }
            }

            // Heavy riveted steel channel chassis + wooden end buffer beams + iron coupling hooks!
            SetSurf(body, RealLook.RustMetal, 0.48f, false, 0.28f);
            GreenWorldMeshes.AddAxisBox(body, -0.64f, 0.64f, 0.34f, 0.52f, -1.16f, 1.16f, steelDark, rustDark, steelMid, true);
            SetSurf(body, RealLook.Planks, 0.50f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(body, -0.60f, 0.60f, 0.36f, 0.54f,  1.14f,  1.26f, woodDark, woodMid, woodMid, true);
            GreenWorldMeshes.AddAxisBox(body, -0.60f, 0.60f, 0.36f, 0.54f, -1.26f, -1.14f, woodDark, woodMid, woodMid, true);
            SetSurf(body, RealLook.RustMetal, 0.45f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(body, -0.14f, 0.14f, 0.39f, 0.49f,  1.24f,  1.42f, steelDark, steelLight, steelLight, true);
            GreenWorldMeshes.AddAxisBox(body, -0.14f, 0.14f, 0.39f, 0.49f, -1.42f, -1.24f, steelDark, steelLight, steelLight, true);

            // Flared riveted steel plate hopper tub (TreadPlate / RustMetal)!
            float bW = 0.60f, tW = 0.82f;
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

            SetSurf(body, variant == 0 ? RealLook.TreadPlate : RealLook.RustMetal, 0.45f, false, 0.16f);
            AddOutwardFaceQuad(body, b01, b11, t11, t01, Vector3.forward, steelMid, steelDark, steelLight);
            AddOutwardFaceQuad(body, b10, b00, t00, t10, Vector3.back,    steelMid, steelDark, steelLight);
            AddOutwardFaceQuad(body, b11, b10, t10, t11, Vector3.right,   steelMid, steelDark, steelLight);
            AddOutwardFaceQuad(body, b00, b01, t01, t00, Vector3.left,    steelMid, steelDark, steelLight);

            // Rolled heavy angle-iron rim lip + external vertical riveted steel stiffening ribs + rivet studs!
            SetSurf(body, RealLook.RustMetal, 0.48f, false, 0.20f);
            GreenWorldMeshes.AddAxisBox(body, -tW - 0.06f, tW + 0.06f, yT - 0.07f, yT + 0.07f,  tL - 0.06f,  tL + 0.06f, steelDark, rustMid, steelLight, true);
            GreenWorldMeshes.AddAxisBox(body, -tW - 0.06f, tW + 0.06f, yT - 0.07f, yT + 0.07f, -tL - 0.06f, -tL + 0.06f, steelDark, rustMid, steelLight, true);
            GreenWorldMeshes.AddAxisBox(body,  tW - 0.06f, tW + 0.06f, yT - 0.07f, yT + 0.07f, -tL, tL, steelDark, rustMid, steelLight, true);
            GreenWorldMeshes.AddAxisBox(body, -tW - 0.06f,-tW + 0.06f, yT - 0.07f, yT + 0.07f, -tL, tL, steelDark, rustMid, steelLight, true);

            // 3 vertical external stiffening ribs & crisp steel rivet heads along each side plate!
            float[] ribZs = { -0.74f, 0.0f, 0.74f };
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Vector3 outN = sx > 0 ? Vector3.right : Vector3.left;
                for (int r = 0; r < ribZs.Length; r++)
                {
                    float rz = ribZs[r];
                    Vector3 rbBot = new Vector3(sx * (bW + 0.02f), yB + 0.04f, rz);
                    Vector3 rbTop = new Vector3(sx * (tW + 0.02f), yT - 0.04f, rz);
                    GreenWorldMeshes.AddOrientedBeam(body, rbBot, rbTop, 0.048f, 0.036f, steelDark, rustMid, Vector3.forward);
                    // Pair of bright steel rivet buttons on outer face of stiffening rib!
                    for (int rv = 0; rv < 2; rv++)
                    {
                        Vector3 rp = Vector3.Lerp(rbBot, rbTop, rv == 0 ? 0.30f : 0.70f) + outN * 0.045f;
                        AddOutwardFaceQuad(body,
                            new Vector3(rp.x, rp.y - 0.035f, rp.z - 0.035f), new Vector3(rp.x, rp.y - 0.035f, rp.z + 0.035f),
                            new Vector3(rp.x, rp.y + 0.035f, rp.z + 0.035f), new Vector3(rp.x, rp.y + 0.035f, rp.z - 0.035f),
                            outN, steelLight);
                    }
                }
            }

            // Heaped fractured angular wet iron/copper ore chunks (NO diamond puffs!) + 6-sided quartz shards!
            SetSurf(body, RealLook.Rubble, 0.55f, false, 0.24f);
            AddBrokenRockBlock(body, new Vector3(0f, yT - 0.32f, 0f), Vector3.forward, 0.68f, 0.48f, 0.96f, oreDark, oreMid, oreCopper, 511 + variant * 29, sides: 6);
            SetSurf(body, RealLook.Rock, 0.55f, false, 0.16f);
            AddBrokenRockBlock(body, new Vector3(-0.24f, yT - 0.05f, 0.32f), new Vector3(0.6f, 0f, 0.8f).normalized, 0.36f, 0.34f, 0.38f, oreDark, oreMid, oreCopper, 541 + variant * 29, sides: 5);
            AddBrokenRockBlock(body, new Vector3( 0.26f, yT - 0.06f,-0.34f), new Vector3(-0.7f, 0f, 0.7f).normalized, 0.34f, 0.32f, 0.36f, oreDark, oreCopper, oreMid, 577 + variant * 29, sides: 5);

            AddHexQuartzSpire(glow, new Vector3(0.06f, yT + 0.02f, 0.18f), new Vector3(0.24f, 0.94f, 0.24f).normalized, 0.86f, 0.18f, 601 + variant * 17);
            AddHexQuartzSpire(glow, new Vector3(-0.24f, yT - 0.02f, -0.26f), new Vector3(-0.32f, 0.92f, -0.20f).normalized, 0.72f, 0.16f, 619 + variant * 17);
            AddHexQuartzSpire(glow, new Vector3(0.28f, yT - 0.02f, -0.05f), new Vector3(0.42f, 0.88f, -0.22f).normalized, 0.62f, 0.14f, 643 + variant * 17);

            return new PairedMesh
            {
                Body = body.ToMesh("MineCartBody_" + variant + "|R"),
                Glow = glow.ToMesh("MineCartGlow_" + variant + "|R")
            };
        }

        // -------------------------------------------------------------------------------------
        //  4D. Real Timber Props with Iron Straps, Scaffolding Planks with Gaps & Caged Work Lamp
        // -------------------------------------------------------------------------------------

        static Mesh BuildRealTimberSupport(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.22f, 0.15f, 0.09f);
            Color woodMid   = new Color(0.35f, 0.24f, 0.15f);
            Color woodLight = new Color(0.46f, 0.33f, 0.21f);
            Color ironDark  = new Color(0.13f, 0.14f, 0.17f);
            Color rustMid   = new Color(0.34f, 0.22f, 0.15f);

            if (variant == 0)
            {
                // Rough-hewn vertical timber pit-prop + stacked base crib timbers + bolted iron straps!
                SetSurf(b, RealLook.Planks, 0.52f, turn: true, shade: 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -0.24f, 0.24f, -0.30f, 4.95f, -0.24f, 0.24f, woodDark, woodMid, woodLight);
                // Base stone/timber crib + lower iron collar strap.
                SetSurf(b, RealLook.Planks, 0.50f, false, 0.30f);
                GreenWorldMeshes.AddAxisBox(b, -0.46f, 0.46f, -0.20f, 0.18f, -0.42f, 0.42f, woodDark, woodMid, woodLight);
                GreenWorldMeshes.AddAxisBox(b, -0.38f, 0.38f,  0.16f, 0.44f, -0.46f, 0.46f, woodDark, woodMid, woodLight);
                // Rusted iron U-straps & bolts clamping top joint and mid shaft.
                SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.22f);
                GreenWorldMeshes.AddAxisBox(b, -0.28f, 0.28f, 4.38f, 4.62f, -0.28f, 0.28f, ironDark, rustMid, rustMid, true);
                GreenWorldMeshes.AddAxisBox(b, -0.28f, 0.28f, 3.06f, 3.24f, -0.28f, 0.28f, ironDark, rustMid, rustMid, true);
                // Heavy cantilevered horizontal cross-beam + rough Bark diagonal knee brace!
                SetSurf(b, RealLook.Planks, 0.52f, false, 0.16f);
                GreenWorldMeshes.AddAxisBox(b, -0.19f, 0.19f, 4.56f, 4.94f, -0.46f, 1.98f, woodDark, woodMid, woodLight, true);
                SetSurf(b, RealLook.Bark, 0.55f, false, 0.22f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 3.16f, 0.18f), new Vector3(0f, 4.62f, 1.50f),
                    0.12f, 0.12f, woodDark, woodMid, Vector3.up);
                // Iron strap binding cantilever tip & lantern hook bracket.
                SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.20f);
                GreenWorldMeshes.AddAxisBox(b, -0.22f, 0.22f, 4.52f, 4.97f, 1.44f, 1.66f, ironDark, rustMid, rustMid, true);
            }
            else
            {
                // Heavy twin-post mine set frame: upright timbers + bark knee braces + bolted iron corner straps
                // + individual overhead lagging planks of DIFFERENT lengths with gaps!
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float px = sx * 1.45f;
                    SetSurf(b, RealLook.Planks, 0.52f, turn: true, shade: 0.20f);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.22f, px + 0.22f, -0.30f, 4.64f, -0.22f, 0.22f, woodDark, woodMid, woodLight);
                    SetSurf(b, RealLook.Bark, 0.55f, false, 0.22f);
                    GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 3.28f, 0f), new Vector3(px - sx * 0.96f, 4.48f, 0f),
                        0.11f, 0.11f, woodDark, woodMid, Vector3.up);
                    // Rusted iron strap collars at post top & brace foot!
                    SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.22f);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.26f, px + 0.26f, 4.30f, 4.54f, -0.26f, 0.26f, ironDark, rustMid, rustMid, true);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.26f, px + 0.26f, 3.16f, 3.34f, -0.26f, 0.26f, ironDark, rustMid, rustMid, true);
                }
                SetSurf(b, RealLook.Planks, 0.52f, false, 0.18f);
                GreenWorldMeshes.AddAxisBox(b, -2.02f, 2.02f, 4.48f, 4.92f, -0.26f, 0.26f, woodDark, woodMid, woodLight, true);

                // 6 individual rough lagging planks of varied lengths with visible gaps resting over the lintel!
                float[] plankXs = { -1.58f, -0.96f, -0.34f, 0.30f, 0.94f, 1.56f };
                float[] plankLens = { 0.92f, 1.14f, 0.86f, 1.08f, 0.96f, 1.12f };
                for (int p = 0; p < plankXs.Length; p++)
                {
                    float px = plankXs[p];
                    float hl = plankLens[p];
                    float shadeMul = 0.88f + 0.24f * SceneryNoise.Hash(p, 419, 7);
                    Color pm = FoliageMeshes.ScaleRgb(woodMid, shadeMul);
                    Color pl = FoliageMeshes.ScaleRgb(woodLight, shadeMul);
                    SetSurf(b, RealLook.Planks, 0.50f, false, 0.14f);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.24f, px + 0.24f, 4.91f, 5.05f, -hl, hl, woodDark, pm, pl, true);
                }
            }
            return b.ToMesh("MineTimberSupport_" + variant + "|R");
        }

        static Mesh BuildRealScaffoldingTower(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.21f, 0.14f, 0.09f);
            Color woodMid   = new Color(0.35f, 0.24f, 0.14f);
            Color woodLight = new Color(0.47f, 0.33f, 0.20f);
            Color ironDark  = new Color(0.13f, 0.14f, 0.17f);
            Color rustMid   = new Color(0.35f, 0.23f, 0.15f);
            Color tinDark   = new Color(0.18f, 0.20f, 0.23f);
            Color tinMid    = new Color(0.30f, 0.32f, 0.35f);

            int tiers = variant == 0 ? 2 : 3;
            float tierH = 3.2f;
            float hw = 2.6f;
            float hd = 1.45f;
            float totalH = tiers * tierH + 1.15f;

            // Four rough timber vertical posts with rusted iron collar straps at every deck join!
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float px = sx * hw;
                    float pz = sz * hd;
                    SetSurf(b, RealLook.Planks, 0.52f, turn: true, shade: 0.20f);
                    GreenWorldMeshes.AddAxisBox(b, px - 0.17f, px + 0.17f, -0.45f, totalH, pz - 0.17f, pz + 0.17f, woodDark, woodMid, woodLight);
                    SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.24f);
                    for (int t = 1; t <= tiers; t++)
                    {
                        float dy = t * tierH;
                        GreenWorldMeshes.AddAxisBox(b, px - 0.21f, px + 0.21f, dy - 0.24f, dy - 0.06f, pz - 0.21f, pz + 0.21f, ironDark, rustMid, rustMid, true);
                    }
                }
            }

            // Tiered individual catwalk planks (different lengths, clear gaps, shaded undersides!) + rails + X-bracing.
            for (int t = 1; t <= tiers; t++)
            {
                float deckY = t * tierH;
                // Under-deck ledger joists.
                SetSurf(b, RealLook.Planks, 0.50f, false, 0.34f);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.12f, hw + 0.12f, deckY - 0.28f, deckY - 0.12f, -hd + 0.05f, -hd + 0.25f, woodDark, woodMid, woodMid, true);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.12f, hw + 0.12f, deckY - 0.28f, deckY - 0.12f,  hd - 0.25f,  hd - 0.05f, woodDark, woodMid, woodMid, true);

                // 4 individual planks per deck (3 on Balanced) with different lengths & clear gaps!
                int plankCount = LookSettings.Current == LookTier.Balanced ? 3 : 4;
                float plankStep = (hd * 2f) / plankCount;
                for (int pl = 0; pl < plankCount; pl++)
                {
                    float pz0 = -hd + pl * plankStep + 0.04f;
                    float pz1 = pz0 + plankStep - 0.11f;
                    float overhangL = 0.14f + 0.26f * SceneryNoise.Hash(pl, t * 7 + variant, 13);
                    float overhangR = 0.14f + 0.26f * SceneryNoise.Hash(pl, t * 11 + variant, 29);
                    float tone = 0.86f + 0.28f * SceneryNoise.Hash(pl, t * 5, 41);
                    SetSurf(b, RealLook.Planks, 0.52f, false, 0.16f);
                    GreenWorldMeshes.AddAxisBox(b, -hw - overhangL, hw + overhangR, deckY - 0.12f, deckY + 0.02f, pz0, pz1,
                        woodDark, FoliageMeshes.ScaleRgb(woodMid, tone), FoliageMeshes.ScaleRgb(woodLight, tone), true);
                }

                // Handrails & toe kickboard on front & sides.
                float railY = deckY + 0.96f;
                SetSurf(b, RealLook.Planks, 0.50f, false, 0.14f);
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, railY - 0.07f, railY + 0.07f, hd - 0.07f, hd + 0.07f, woodDark, woodMid, woodLight, true);
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, deckY + 0.02f, deckY + 0.18f, hd - 0.05f, hd + 0.03f, woodDark, woodMid, woodLight, true);
                GreenWorldMeshes.AddAxisBox(b, -hw - 0.07f, -hw + 0.07f, railY - 0.07f, railY + 0.07f, -hd, hd, woodDark, woodMid, woodLight, true);
                GreenWorldMeshes.AddAxisBox(b,  hw - 0.07f,  hw + 0.07f, railY - 0.07f, railY + 0.07f, -hd, hd, woodDark, woodMid, woodLight, true);

                // Diagonal Bark timber X-bracing.
                float prevY = (t - 1) * tierH;
                SetSurf(b, RealLook.Bark, 0.54f, false, 0.24f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw, prevY, -hd), new Vector3(hw, deckY, -hd), 0.085f, 0.085f, woodDark, woodMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hw, prevY, -hd), new Vector3(-hw, deckY, -hd), 0.085f, 0.085f, woodDark, woodMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(hw, prevY, -hd), new Vector3(hw, deckY, hd), 0.075f, 0.075f, woodDark, woodMid, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-hw, prevY, hd), new Vector3(-hw, deckY, -hd), 0.075f, 0.075f, woodDark, woodMid, Vector3.up);
            }

            // Wooden ladder ascending front-right + iron-strapped wooden supply crate on deck 1!
            float ladX = hw * 0.52f;
            SetSurf(b, RealLook.Planks, 0.50f, turn: true, shade: 0.16f);
            GreenWorldMeshes.AddAxisBox(b, ladX - 0.34f, ladX - 0.24f, -0.2f, tiers * tierH + 0.72f, hd + 0.08f, hd + 0.19f, woodDark, woodMid, woodLight);
            GreenWorldMeshes.AddAxisBox(b, ladX + 0.24f, ladX + 0.34f, -0.2f, tiers * tierH + 0.72f, hd + 0.08f, hd + 0.19f, woodDark, woodMid, woodLight);
            SetSurf(b, RealLook.Planks, 0.48f, false, 0.18f);
            int rungs = tiers * 5;
            for (int rg = 1; rg <= rungs; rg++)
            {
                float ry = rg * 0.62f;
                GreenWorldMeshes.AddAxisBox(b, ladX - 0.28f, ladX + 0.28f, ry - 0.035f, ry + 0.035f, hd + 0.10f, hd + 0.17f, woodDark, woodLight, woodLight, true);
            }

            // Strapped wooden supply crate on tier 1.
            SetSurf(b, RealLook.Planks, 0.52f, false, 0.16f);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.45f, -hw + 1.42f, tierH + 0.02f, tierH + 0.90f, -0.44f, 0.44f, woodDark, woodMid, woodLight);
            SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.22f);
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.43f, -hw + 1.44f, tierH + 0.78f, tierH + 0.92f, -0.46f, 0.46f, ironDark, rustMid, rustMid, true);

            // Slanted corrugated tin tool-shelter lean-to roof over left half of top deck!
            float topY = tiers * tierH;
            SetSurf(b, RealLook.Planks, 0.50f, turn: true, shade: 0.18f);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.08f, -hw + 0.08f, topY, topY + 2.15f, -hd - 0.08f, -hd + 0.08f, woodDark, woodMid, woodLight);
            GreenWorldMeshes.AddAxisBox(b, -0.08f, 0.08f, topY, topY + 2.15f, -hd - 0.08f, -hd + 0.08f, woodDark, woodMid, woodLight);
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.08f, -hw + 0.08f, topY, topY + 1.85f,  hd - 0.08f,  hd + 0.08f, woodDark, woodMid, woodLight);
            GreenWorldMeshes.AddAxisBox(b, -0.08f, 0.08f, topY, topY + 1.85f,  hd - 0.08f,  hd + 0.08f, woodDark, woodMid, woodLight);
            SetSurf(b, RealLook.Corrugated, 0.48f, false, 0.18f);
            Vector3 cBL = new Vector3(-hw - 0.30f, topY + 2.20f, -hd - 0.28f);
            Vector3 cBR = new Vector3( 0.24f,      topY + 2.20f, -hd - 0.28f);
            Vector3 cFR = new Vector3( 0.24f,      topY + 1.80f,  hd + 0.30f);
            Vector3 cFL = new Vector3(-hw - 0.30f, topY + 1.80f,  hd + 0.30f);
            AddOutwardFaceQuad(b, cBL, cBR, cFR, cFL, Vector3.up, tinMid, tinDark, tinMid);
            SetSurf(b, RealLook.Corrugated, 0.48f, false, 0.45f);
            AddOutwardFaceQuad(b, cBL, cFL, cFR, cBR, Vector3.down, tinDark);

            return b.ToMesh("MineScaffolding_" + variant + "|R");
        }

        static PairedMesh BuildRealHangingLantern()
        {
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color cordDark  = new Color(0.09f, 0.10f, 0.12f);
            Color ironDark  = new Color(0.14f, 0.15f, 0.18f);
            Color rustMid   = new Color(0.32f, 0.24f, 0.18f);
            Color shadeIn   = new Color(0.74f, 0.62f, 0.42f); // warm lit inner enamel reflector!

            // Industrial caged mine work lamp hanging from power cable drop at origin (0,0,0)!
            SetSurf(body, RealLook.RustMetal, 0.42f, false, 0.22f);
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -0.56f, 0f), new Vector3(0f, 0.08f, 0f), 0.032f, 0.032f, 5, cordDark, ironDark, true, false);
            // Porcelain/iron socket collar.
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -0.72f, 0f), new Vector3(0f, -0.54f, 0f), 0.13f, 0.10f, 8, ironDark, rustMid, true, true);
            // Wide flared dark-enamel industrial reflector shade (top & bright inner cone).
            SetSurf(body, RealLook.Corrugated, 0.38f, false, 0.16f);
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -0.92f, 0f), new Vector3(0f, -0.68f, 0f), 0.48f, 0.13f, 10, ironDark, rustMid, true, false);
            SetSurf(body, 0, 0f, false, 0.0f);
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -0.93f, 0f), new Vector3(0f, -0.71f, 0f), 0.45f, 0.11f, 8, shadeIn, shadeIn, false, true);

            // Protective wire guard cage (4 curved ribs + bottom guard ring) around the bulb!
            SetSurf(body, RealLook.RustMetal, 0.45f, false, 0.20f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * (Mathf.PI * 0.5f) + 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                GreenWorldMeshes.AddOrientedBeam(body, dir * 0.24f + Vector3.up * -1.40f, dir * 0.26f + Vector3.up * -0.88f,
                    0.024f, 0.024f, ironDark, rustMid, Vector3.right);
            }
            FoliageMeshes.AddCylinder(body, new Vector3(0f, -1.44f, 0f), new Vector3(0f, -1.36f, 0f), 0.18f, 0.24f, 8, ironDark, rustMid, true, true);

            // Warm glowing frosted work-lamp bulb inside the cage!
            FoliageMeshes.AddCylinder(glow, new Vector3(0f, -1.32f, 0f), new Vector3(0f, -0.86f, 0f), 0.16f, 0.19f, 8,
                Color.white, new Color(1.0f, 0.94f, 0.80f), true, true);

            return new PairedMesh
            {
                Body = body.ToMesh("MineLanternBody|R"),
                Glow = glow.ToMesh("MineLanternGlow|R")
            };
        }

        // -------------------------------------------------------------------------------------
        //  4E. Real Ore Piles, Mine Verge Props, Dripstone Clusters & Cave Floor Puddles
        // -------------------------------------------------------------------------------------

        static PairedMesh BuildRealOrePile(int variant)
        {
            int seed = 9833 + variant * 317;
            var body = new SceneryMeshBuilder();
            var glow = new SceneryMeshBuilder();

            Color slateDark = new Color(0.13f, 0.14f, 0.17f);
            Color slateMid  = new Color(0.22f, 0.23f, 0.27f);
            Color copperOre = new Color(0.44f, 0.28f, 0.17f);
            Color ironOre   = new Color(0.32f, 0.26f, 0.22f);

            float rad = variant == 0 ? 2.65f : (variant == 1 ? 2.10f : 1.65f);
            float h   = variant == 0 ? 1.75f : (variant == 1 ? 1.42f : 1.15f);

            // Crushed wet dark rubble base mound.
            SetSurf(body, RealLook.Rubble, 0.56f, false, 0.24f);
            AddBrokenRockBlock(body, new Vector3(0f, -0.22f, 0f), Vector3.forward,
                rad, h, rad * 0.92f, slateDark, slateMid, slateMid, seed, sides: 7);

            // Fractured angular ore rock chunks (NO diamond puffs!).
            int chunks = 5 + variant;
            for (int k = 0; k < chunks; k++)
            {
                float a = (k / (float)chunks) * Mathf.PI * 2f + SceneryNoise.Hash(k, seed, 9) * 0.45f;
                float dist = rad * (0.28f + 0.54f * SceneryNoise.Hash(k, seed, 17));
                float cy = h * (0.06f + 0.48f * (1f - dist / (rad + 0.1f)));
                float cr = 0.34f + 0.26f * SceneryNoise.Hash(k, seed, 23);
                Color oreC = (k % 3 == 0) ? copperOre : ((k % 2 == 0) ? ironOre : slateMid);
                SetSurf(body, (k & 1) == 0 ? RealLook.Rock : RealLook.Rubble, 0.52f, false, 0.18f);
                AddBrokenRockBlock(body, new Vector3(Mathf.Cos(a) * dist, cy, Mathf.Sin(a) * dist),
                    new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)),
                    cr * 1.15f, cr * 0.92f, cr * 0.95f, slateDark, oreC, Palette.Lighter(oreC, 0.12f), seed + k * 37, sides: 5);
            }

            // 2-3 small 6-sided quartz shards gleaming out of the ore pile!
            int glintCount = variant == 2 ? 2 : 3;
            for (int g = 0; g < glintCount; g++)
            {
                float ga = g * 2.15f + variant * 0.7f;
                Vector3 gp = new Vector3(Mathf.Cos(ga) * rad * 0.42f, h * 0.58f, Mathf.Sin(ga) * rad * 0.42f);
                Vector3 gd = new Vector3(Mathf.Cos(ga) * 0.38f, 0.90f, Mathf.Sin(ga) * 0.38f).normalized;
                AddHexQuartzSpire(glow, gp, gd, 0.68f + (g == 0 ? 0.26f : 0f), 0.15f, seed + 200 + g * 29);
            }

            return new PairedMesh
            {
                Body = body.ToMesh("MineOrePileBody_" + variant + "|R"),
                Glow = glow.ToMesh("MineOrePileGlow_" + variant + "|R")
            };
        }

        static Mesh BuildRealMineVergeProp(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color slateDark = new Color(0.13f, 0.14f, 0.18f);
            Color slateMid  = new Color(0.24f, 0.25f, 0.29f);
            Color slateTop  = new Color(0.32f, 0.33f, 0.38f);
            Color woodDark  = new Color(0.22f, 0.15f, 0.09f);
            Color woodMid   = new Color(0.36f, 0.25f, 0.15f);
            Color woodLight = new Color(0.48f, 0.34f, 0.20f);
            Color ironDark  = new Color(0.14f, 0.15f, 0.18f);
            Color rustMid   = new Color(0.34f, 0.22f, 0.15f);

            if (variant == 0)
            {
                // Fractured dark wet slate boulder cluster (broken edges, NO diamond puffs!).
                SetSurf(b, RealLook.Rock, 0.56f, false, 0.22f);
                AddBrokenRockBlock(b, new Vector3(0f, -0.10f, 0f), Vector3.forward, 0.86f, 0.74f, 0.72f, slateDark, slateMid, slateTop, 7101, sides: 6);
                SetSurf(b, RealLook.MossyRock, 0.48f, false, 0.28f);
                AddBrokenRockBlock(b, new Vector3(0.64f, -0.10f, 0.28f), Vector3.right, 0.52f, 0.48f, 0.46f, slateDark, slateMid, slateTop, 7129, sides: 5);
                SetSurf(b, RealLook.Rubble, 0.52f, false, 0.30f);
                AddBrokenRockBlock(b, new Vector3(-0.48f, -0.10f, 0.36f), new Vector3(-0.7f, 0f, 0.7f).normalized, 0.36f, 0.30f, 0.34f, slateDark, slateMid, slateTop, 7159, sides: 5);
            }
            else if (variant == 1)
            {
                // Hand-built slatted wooden miner supply crate (individual boards with gaps + iron corner straps, ZERO text!)
                // plus spare heavy timber block beside it.
                SetSurf(b, RealLook.Planks, 0.52f, false, 0.18f);
                // Inner shadow core slightly inset so gaps between horizontal slats read dark.
                GreenWorldMeshes.AddAxisBox(b, -0.46f, 0.46f, 0.0f, 0.86f, -0.46f, 0.46f, woodDark, woodDark, woodDark);
                // 3 horizontal slatted planks with clear gaps around all 4 sides + top lid boards.
                for (int sl = 0; sl < 3; sl++)
                {
                    float y0 = 0.04f + sl * 0.29f;
                    float y1 = y0 + 0.24f;
                    GreenWorldMeshes.AddAxisBox(b, -0.52f, 0.52f, y0, y1, -0.52f, 0.52f, woodDark, woodMid, woodLight);
                }
                // Corner vertical framing battens + rusted iron corner straps.
                SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.22f);
                GreenWorldMeshes.AddAxisBox(b, -0.54f, 0.54f, 0.84f, 0.94f, -0.54f, 0.54f, ironDark, rustMid, rustMid, true);
                GreenWorldMeshes.AddAxisBox(b, -0.54f, 0.54f, 0.00f, 0.10f, -0.54f, 0.54f, ironDark, rustMid, rustMid);
                // Companion loose timber sleepers beside crate.
                SetSurf(b, RealLook.Planks, 0.52f, false, 0.20f);
                GreenWorldMeshes.AddAxisBox(b, 0.62f, 1.56f, -0.04f, 0.16f, -0.42f, -0.14f, woodDark, woodMid, woodLight, true);
                GreenWorldMeshes.AddAxisBox(b, 0.66f, 1.48f, -0.04f, 0.16f,  0.02f,  0.34f, woodDark, woodMid, woodLight, true);
                GreenWorldMeshes.AddAxisBox(b, 0.72f, 1.50f,  0.15f, 0.34f, -0.22f,  0.14f, woodDark, woodMid, woodLight, true);
            }
            else
            {
                // Stacked rough Bark-covered round timber pit-props of different lengths bound by rusted iron straps!
                SetSurf(b, RealLook.Bark, 0.55f, false, 0.22f);
                FoliageMeshes.AddCylinder(b, new Vector3(-1.02f, 0.16f, -0.22f), new Vector3(0.96f, 0.16f, -0.22f), 0.17f, 0.16f, 7, woodDark, woodMid, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3(-0.92f, 0.16f,  0.22f), new Vector3(1.04f, 0.16f,  0.22f), 0.18f, 0.16f, 7, woodDark, woodMid, true, true);
                FoliageMeshes.AddCylinder(b, new Vector3(-0.86f, 0.45f,  0.00f), new Vector3(0.90f, 0.45f,  0.00f), 0.16f, 0.15f, 7, woodDark, woodMid, true, true);
                // Twin rusted iron binding straps wrapping the log bundle.
                SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(b, -0.54f, -0.46f, 0.02f, 0.63f, -0.42f, 0.42f, ironDark, rustMid, rustMid, true);
                GreenWorldMeshes.AddAxisBox(b,  0.46f,  0.54f, 0.02f, 0.63f, -0.42f, 0.42f, ironDark, rustMid, rustMid, true);
            }
            return b.ToMesh("MineVergeProp_" + variant + "|R");
        }

        static Mesh BuildRealDripstoneCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 8117 + variant * 211;
            Color wetRock = new Color(0.18f, 0.19f, 0.22f);
            Color dampCap = new Color(0.32f, 0.31f, 0.30f);

            // Damp mineral calcite mound + 2..4 varied wet bumpy stalagmites!
            SetSurf(b, RealLook.Rock, 0.50f, false, 0.24f);
            AddBrokenRockBlock(b, new Vector3(0f, -0.14f, 0f), Vector3.forward, 0.95f, 0.36f, 0.85f, wetRock, dampCap, dampCap, seed, sides: 5);

            SetSurf(b, RealLook.WornPlaster, 0.35f, false, 0.18f);
            int count = (LookSettings.Current == LookTier.Balanced ? 2 : 3) + (variant % 2);
            for (int k = 0; k < count; k++)
            {
                bool main = (k == 0);
                float a = (k / (float)Mathf.Max(1, count - 1)) * Mathf.PI * 2f + variant * 0.8f;
                float rOff = main ? 0f : (0.32f + 0.28f * SceneryNoise.Hash(k, seed, 11));
                float len = main ? (1.85f + variant * 0.35f) : (0.72f + 0.78f * SceneryNoise.Hash(k, seed, 23));
                float rad = main ? 0.34f : (0.16f + 0.12f * SceneryNoise.Hash(k, seed, 37));
                Vector3 bp = new Vector3(Mathf.Cos(a) * rOff, 0.10f, Mathf.Sin(a) * rOff);
                Vector3 lean = new Vector3(Mathf.Cos(a) * 0.08f, 1.0f, Mathf.Sin(a) * 0.08f).normalized;
                AddRealDripstone(b, bp, lean, len, rad, seed + k * 41);
            }
            return b.ToMesh("MineDripstoneCluster_" + variant + "|R");
        }

        /// <summary>A small puddle for <see cref="RealFalls.CavePoolMaterial"/>: colour R = depth.</summary>
        static Mesh BuildRealCaveFloorPuddle(int variant)
        {
            const int segs = 14;
            int seed = 8423 + variant * 179;
            float rx = 1.65f + variant * 0.45f;
            float rz = 1.25f + (variant % 2) * 0.35f;

            var verts = new Vector3[1 + segs * 2];
            var norms = new Vector3[verts.Length];
            var cols = new Color[verts.Length];
            var tris = new int[segs * 9];
            for (int i = 0; i < verts.Length; i++)
            {
                float f = i == 0 ? 0f : (i <= segs ? 0.62f : 1f);
                float a = i == 0 ? 0f : (i - 1) % segs / (float)segs * (Mathf.PI * 2f);
                float wob = 1f + 0.16f * Mathf.Sin(a * 3f + seed * 0.3f) + 0.08f * Mathf.Cos(a * 5f - seed * 0.2f);
                verts[i] = new Vector3(Mathf.Cos(a) * rx * f * wob, 0.03f - 0.025f * f, Mathf.Sin(a) * rz * f * wob);
                norms[i] = Vector3.up;
                cols[i] = new Color(0.55f * (1f - f * f), 0f, 0f, 0f);
            }
            int t = 0;
            for (int j = 0; j < segs; j++)
            {
                int a = 1 + j, b = 1 + (j + 1) % segs, c = a + segs, d = b + segs;
                tris[t++] = 0; tris[t++] = b; tris[t++] = a;
                tris[t++] = a; tris[t++] = b; tris[t++] = d;
                tris[t++] = a; tris[t++] = d; tris[t++] = c;
            }
            var mesh = new Mesh { name = "MineRealPuddle_" + variant };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
