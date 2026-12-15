using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Shared deterministic spatial layouts for the four fantastical/stylised worlds:
    /// CandyCanyon, RobotFactory, NeonCity and Mine. Computed before terrain mesh generation so
    /// <see cref="TrackTerrain"/>, <see cref="CandyFactoryDecorator"/>, <see cref="NeonMineDecorator"/>
    /// and <see cref="SceneryHorizon"/> agree 1:1 on chocolate rivers/pools, factory metal-plate grids
    /// and oil puddles, neon downtown blocks/overpasses/monorail/puddles, and mine waterfall pool &amp;
    /// rock tunnel arches. Never touches <see cref="UnityEngine.Random"/>.
    /// </summary>
    public static class FantasyWorldLayout
    {
        public struct CandyLayoutData
        {
            public BiomeWorldLayout.LavaRiverPath MainChocoRiver;
            public BiomeWorldLayout.LavaRiverPath SecondChocoRiver;
            public List<BiomeWorldLayout.BasinSite> ChocoPools;
            public int Seed;
        }

        public struct FactoryLayoutData
        {
            public List<BiomeWorldLayout.BasinSite> OilPuddles;
            public int[] GantryWaypoints;
            public int Seed;
        }

        public struct NeonLayoutData
        {
            public List<BiomeWorldLayout.BasinSite> Puddles;
            public int[] OverpassWaypoints;
            public Vector3[] MonorailPoints;
            public int Seed;
        }

        public struct MineLayoutData
        {
            public BiomeWorldLayout.BasinSite WaterfallPool;
            public bool HasWaterfallPool;
            public Vector3 WaterfallCliffDir;
            public List<BiomeWorldLayout.BasinSite> GlowPools;
            public int[] TunnelArchWaypoints;
            public int Seed;
        }

        public static int LayoutSeed(TrackDefinition def)
        {
            string name = def != null ? def.Name : null;
            TrackTheme theme = def != null ? def.Theme : TrackTheme.CandyCanyon;
            return (name != null ? name.GetHashCode() : 47) ^ ((int)theme * 9209);
        }

        // =====================================================================================
        //  1. CANDYCANYON — winding glossy chocolate rivers (with wafer bridges) & chocolate pools
        // =====================================================================================

        public static CandyLayoutData ComputeCandyLayout(TrackField field, List<Vector3> centers,
                                                         List<Vector3> rights, int seed)
        {
            var data = new CandyLayoutData
            {
                ChocoPools = new List<BiomeWorldLayout.BasinSite>(8),
                Seed = seed
            };
            if (field == null || centers == null || centers.Count < 24) return data;

            int n = centers.Count;
            float half = field.HalfWidth;

            // 1. Primary winding chocolate river flanking the opening-to-mid straight (with wafer bridge!).
            data.MainChocoRiver = ComputeWindingRiver(field, centers, rights,
                startWp: 14 % n, spanWps: Mathf.Min(78, n / 2), baseOffset: 24f, meanderAmp: 7.2f,
                halfWidth: 4.8f, bedDepth: 1.05f, seed: seed + 101);

            // 2. Second chocolate river along the far infield straight (with a second wafer bridge!).
            data.SecondChocoRiver = ComputeWindingRiver(field, centers, rights,
                startWp: (n * 54) / 100, spanWps: Mathf.Min(70, (n * 40) / 100), baseOffset: 25f, meanderAmp: 7.8f,
                halfWidth: 4.6f, bedDepth: 1.05f, seed: seed + 313);

            // 3. Roadside & infield glossy chocolate pools.
            int[] poolWps = { 24 % n, 64 % n, 114 % n, (n * 42) / 100, (n * 76) / 100 };
            int[] poolSides = { -1, 1, -1, 1, -1 };
            for (int k = 0; k < poolWps.Length; k++)
            {
                float rx = 9.5f + SceneryNoise.Hash(k, seed, 17) * 4.5f;
                float rz = 7.4f + SceneryNoise.Hash(k, seed, 29) * 3.4f;
                BiomeWorldLayout.BasinSite? found = FindClearSiteNearWp(field, centers, rights,
                    startWp: poolWps[k], spanWps: 18, preferredSide: poolSides[k],
                    minOff: 17f, maxOff: 44f, rx: rx, rz: rz, roadPad: half + 12.0f, seed: seed + 503 + k * 43);
                if (!found.HasValue)
                {
                    found = FindClearSiteNearWp(field, centers, rights,
                        startWp: poolWps[k], spanWps: 18, preferredSide: -poolSides[k],
                        minOff: 17f, maxOff: 46f, rx: rx, rz: rz, roadPad: half + 12.0f, seed: seed + 607 + k * 43);
                }
                if (found.HasValue && IsClearOfBasins(data.ChocoPools, found.Value, 12f))
                {
                    var site = found.Value;
                    if (!BiomeWorldLayout.IsNearLavaRiver(data.MainChocoRiver, site.Center.x, site.Center.z, rx + 5f)
                        && !BiomeWorldLayout.IsNearLavaRiver(data.SecondChocoRiver, site.Center.x, site.Center.z, rx + 5f))
                    {
                        site.SurfaceY = site.Center.y - 0.34f;
                        site.BedDepth = 0.98f;
                        data.ChocoPools.Add(site);
                    }
                }
            }

            // Central infield hero chocolate lagoon for rich aerial colour contrast.
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            Vector2[] infieldSlots = { new Vector2(0.05f, 0.06f), new Vector2(-0.22f, -0.10f) };
            for (int m = 0; m < infieldSlots.Length; m++)
            {
                Vector3 cand = field.TrackMid + new Vector3(infieldSlots[m].x * spanX * 0.65f, 0f, infieldSlots[m].y * spanZ * 0.65f);
                if (!field.IsClearOfRoad(cand, half + 21f) || !field.IsClearOfShortcut(cand, 19f)) continue;
                if (BiomeWorldLayout.IsNearLavaRiver(data.MainChocoRiver, cand.x, cand.z, 17f)
                    || BiomeWorldLayout.IsNearLavaRiver(data.SecondChocoRiver, cand.x, cand.z, 17f)) continue;
                float qDist, qBaseY;
                int qWp;
                field.QueryTrack(cand.x, cand.z, out qDist, out qBaseY, out qWp);
                var site = new BiomeWorldLayout.BasinSite
                {
                    Center = new Vector3(cand.x, qBaseY - 0.10f, cand.z),
                    RadiusX = 16.0f,
                    RadiusZ = 12.0f,
                    YawRad = SceneryNoise.Hash(m, seed, 97) * Mathf.PI,
                    SurfaceY = qBaseY - 0.44f,
                    BedDepth = 1.05f
                };
                if (IsClearOfBasins(data.ChocoPools, site, 14f))
                    data.ChocoPools.Add(site);
            }

            return data;
        }

        public static bool IsInsideCandyChocolate(CandyLayoutData layout, float x, float z, float pad)
        {
            if (BiomeWorldLayout.IsNearLavaRiver(layout.MainChocoRiver, x, z, pad)) return true;
            if (BiomeWorldLayout.IsNearLavaRiver(layout.SecondChocoRiver, x, z, pad)) return true;
            if (BiomePlaceUtil.IsInsideAnyBasin(layout.ChocoPools, x, z, pad)) return true;
            return false;
        }

        // =====================================================================================
        //  2. ROBOTFACTORY — industrial steel floor-plate grid, hazard stripes, gantries & oil puddles
        // =====================================================================================

        public static FactoryLayoutData ComputeFactoryLayout(TrackField field, List<Vector3> centers,
                                                             List<Vector3> rights, int seed)
        {
            var data = new FactoryLayoutData
            {
                OilPuddles = new List<BiomeWorldLayout.BasinSite>(14),
                GantryWaypoints = new int[0],
                Seed = seed
            };
            if (field == null || centers == null || centers.Count < 24) return data;

            int n = centers.Count;
            float half = field.HalfWidth;

            // Pick 6 straightaway gantry crane crossing waypoints (ahead of chase views 12, 60, 110; never start zone!).
            data.GantryWaypoints = PickCrossingWaypoints(centers, new[] { 24, 72, 122, (n * 42) / 100, (n * 66) / 100, (n * 84) / 100 });

            // 10 glossy dark oil puddle patches beside roadside walls, loading zones & infield bays.
            for (int k = 0; k < 10; k++)
            {
                int wp = ((k * n) / 10 + 16) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 6.5f + SceneryNoise.Hash(k, seed, 11) * 18.0f;
                Vector3 cand = centers[wp] + rights[wp] * (side * off);
                if (!field.IsClearOfRoad(cand, half + 5.2f) || !field.IsClearOfShortcut(cand, 6.5f)) continue;

                float rx = 2.8f + SceneryNoise.Hash(k, seed, 23) * 3.4f;
                float rz = 2.2f + SceneryNoise.Hash(k, seed, 31) * 2.6f;
                float qDist, qBaseY;
                int qWp;
                field.QueryTrack(cand.x, cand.z, out qDist, out qBaseY, out qWp);
                var puddle = new BiomeWorldLayout.BasinSite
                {
                    Center = new Vector3(cand.x, qBaseY - 0.10f, cand.z),
                    RadiusX = rx,
                    RadiusZ = rz,
                    YawRad = SceneryNoise.Hash(k, seed, 41) * Mathf.PI,
                    SurfaceY = qBaseY - 0.06f,
                    BedDepth = 0f
                };
                if (IsClearOfBasins(data.OilPuddles, puddle, 6f))
                    data.OilPuddles.Add(puddle);
            }

            return data;
        }

        /// <summary>
        /// Evaluates rotated industrial riveted metal floor plates and painted yellow-black hazard
        /// stripe pads for <see cref="TrackTerrain"/> in RobotFactory.
        /// </summary>
        public static void SampleFactoryFloorPattern(float x, float z, float trackDist, float halfWidth, int seed,
                                                     out float plateTone, out float seamFactor,
                                                     out float hazardMask, out float hazardYellow)
        {
            // Slight 14-degree yard rotation avoids axis-aligned pixel aliasing.
            const float cosA = 0.9703f;
            const float sinA = 0.2419f;
            float rx = x * cosA - z * sinA;
            float rz = x * sinA + z * cosA;

            const float plateW = 14.0f;
            const float plateH = 10.0f;
            int px = Mathf.FloorToInt(rx / plateW);
            int pz = Mathf.FloorToInt(rz / plateH);
            float fx = (rx / plateW) - px;
            float fz = (rz / plateH) - pz;

            plateTone = SceneryNoise.Hash(px, pz, seed + 17);

            // Crisp dark panel expansion seam along plate boundaries.
            float edgeDist = Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fz, 1f - fz));
            seamFactor = 1f - SceneryNoise.SmoothStep(0.02f, 0.11f, edgeDist);

            // Crisp diagonal yellow-black hazard stripe zones along yard loading aprons & work bays!
            float bandNear = SceneryNoise.SmoothStep(halfWidth + 2.5f, halfWidth + 4.8f, trackDist)
                           * (1f - SceneryNoise.SmoothStep(halfWidth + 7.5f, halfWidth + 11.5f, trackDist));
            // Only selected loading-bay cells get hazard pads so it reads intentional, not noisy.
            float baySelect = SceneryNoise.Hash(px >> 1, pz >> 1, seed + 83);
            float infieldPad = (baySelect > 0.78f && edgeDist > 0.14f && trackDist > halfWidth + 16f && trackDist < 95f) ? 1f : 0f;
            float roadApron = (SceneryNoise.Hash(px, pz, seed + 47) > 0.56f) ? bandNear : 0f;
            hazardMask = Mathf.Clamp01(Mathf.Max(roadApron, infieldPad * 0.88f));

            float diagWave = Mathf.Sin((rx + rz) * 1.15f);
            hazardYellow = diagWave >= 0f ? 1f : 0f;
        }

        // =====================================================================================
        //  3. NEONCITY — downtown blocks, reflective puddles, overpasses & elevated monorail
        // =====================================================================================

        public static NeonLayoutData ComputeNeonLayout(TrackField field, List<Vector3> centers,
                                                       List<Vector3> rights, int seed)
        {
            var data = new NeonLayoutData
            {
                Puddles = new List<BiomeWorldLayout.BasinSite>(20),
                OverpassWaypoints = new int[0],
                MonorailPoints = new Vector3[0],
                Seed = seed
            };
            if (field == null || centers == null || centers.Count < 24) return data;

            int n = centers.Count;
            float half = field.HalfWidth;

            // 1. Two urban highway overpasses positioned cleanly ahead of chase views (never wp 0 / camera spots).
            data.OverpassWaypoints = PickCrossingWaypoints(centers, new[] { 26, 76 });

            // 2. Reflective smooth dark puddle patches scattered along sidewalks & urban plazas.
            for (int k = 0; k < 16; k++)
            {
                int wp = ((k * n) / 16 + 8) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 4.5f + SceneryNoise.Hash(k, seed, 13) * 14.5f;
                Vector3 cand = centers[wp] + rights[wp] * (side * off);
                if (!field.IsClearOfRoad(cand, half + 3.8f) || !field.IsClearOfShortcut(cand, 5.0f)) continue;

                float rx = 2.6f + SceneryNoise.Hash(k, seed, 29) * 3.8f;
                float rz = 2.0f + SceneryNoise.Hash(k, seed, 37) * 2.8f;
                float qDist, qBaseY;
                int qWp;
                field.QueryTrack(cand.x, cand.z, out qDist, out qBaseY, out qWp);
                var puddle = new BiomeWorldLayout.BasinSite
                {
                    Center = new Vector3(cand.x, qBaseY - 0.10f, cand.z),
                    RadiusX = rx,
                    RadiusZ = rz,
                    YawRad = SceneryNoise.Hash(k, seed, 43) * Mathf.PI,
                    SurfaceY = qBaseY - 0.055f,
                    BedDepth = 0f
                };
                if (IsClearOfBasins(data.Puddles, puddle, 5.5f))
                    data.Puddles.Add(puddle);
            }

            // 3. Elevated sweeping monorail guideway arcing across downtown & passing high over the circuit!
            Vector3 mid = field.TrackMid;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            const int railSegs = 28;
            var railPts = new Vector3[railSegs];
            for (int s = 0; s < railSegs; s++)
            {
                float u = s / (float)(railSegs - 1);
                float t = u * 2f - 1f;
                float mx = mid.x + t * (spanX + 105f);
                float mz = mid.z + Mathf.Sin(t * Mathf.PI * 0.95f + 0.35f) * (spanZ * 0.62f) + 18f;
                float qDist, qBaseY;
                int qWp;
                field.QueryTrack(mx, mz, out qDist, out qBaseY, out qWp);
                // Keep monorail girder deck generously elevated (>= 13.5 m above road surface!).
                railPts[s] = new Vector3(mx, Mathf.Max(qBaseY, field.SlabTopY) + 13.8f, mz);
            }
            data.MonorailPoints = railPts;

            return data;
        }

        // =====================================================================================
        //  4. MINE — subterranean glowing waterfall pool, crystal pools & rock tunnel arches
        // =====================================================================================

        public static MineLayoutData ComputeMineLayout(TrackField field, List<Vector3> centers,
                                                       List<Vector3> rights, int seed)
        {
            var data = new MineLayoutData
            {
                GlowPools = new List<BiomeWorldLayout.BasinSite>(6),
                TunnelArchWaypoints = new int[0],
                Seed = seed
            };
            if (field == null || centers == null || centers.Count < 24) return data;

            int n = centers.Count;
            float half = field.HalfWidth;

            // 1. Five dramatic decorative rock tunnel arch zones placed cleanly ahead of chase views
            //    (NEVER on start zone wp 0, NEVER directly on LookCapture camera waypoints 12, 60, 110!).
            data.TunnelArchWaypoints = PickCrossingWaypoints(centers, new[] { 24, 72, 122, (n * 50) / 100, (n * 78) / 100 });

            // 2. Hero subterranean waterfall pouring into a glowing cyan crystal pool!
            int probeWp = 32 % n;
            Vector3 toMid = field.TrackMid - centers[probeWp];
            toMid.y = 0f;
            int infieldSign = Vector3.Dot(rights[probeWp], toMid) >= 0f ? 1 : -1;

            BiomeWorldLayout.BasinSite? wfSite = FindClearSiteNearWp(field, centers, rights,
                startWp: 26 % n, spanWps: 36, preferredSide: infieldSign,
                minOff: 22f, maxOff: 52f, rx: 14.5f, rz: 11.5f, roadPad: half + 13.5f, seed: seed + 211);
            if (!wfSite.HasValue)
            {
                Vector3 cand = field.TrackMid + new Vector3(10f, 0f, 8f);
                if (field.IsClearOfRoad(cand, half + 20f) && field.IsClearOfShortcut(cand, 18f))
                {
                    float qDist, qBaseY;
                    int qWp;
                    field.QueryTrack(cand.x, cand.z, out qDist, out qBaseY, out qWp);
                    wfSite = new BiomeWorldLayout.BasinSite
                    {
                        Center = new Vector3(cand.x, qBaseY - 0.10f, cand.z),
                        RadiusX = 14.0f,
                        RadiusZ = 11.0f,
                        YawRad = 0.35f,
                        SurfaceY = qBaseY - 0.42f,
                        BedDepth = 1.15f
                    };
                }
            }
            if (wfSite.HasValue)
            {
                var wf = wfSite.Value;
                wf.SurfaceY = wf.Center.y - 0.38f;
                wf.BedDepth = 1.15f;
                data.WaterfallPool = wf;
                data.HasWaterfallPool = true;
                // Place waterfall cliff on the NW/far side of the pool so both SE aerial & road views see it!
                Vector3 cliffDir = new Vector3(-0.65f, 0f, 0.76f).normalized;
                data.WaterfallCliffDir = cliffDir;
            }

            // 3. Three secondary glowing cavern pools scattered around the mine floor.
            int[] poolWps = { 54 % n, 102 % n, (n * 68) / 100 };
            int[] poolSides = { -1, 1, -1 };
            for (int k = 0; k < poolWps.Length; k++)
            {
                float rx = 8.5f + SceneryNoise.Hash(k, seed, 19) * 3.8f;
                float rz = 6.8f + SceneryNoise.Hash(k, seed, 27) * 3.0f;
                BiomeWorldLayout.BasinSite? found = FindClearSiteNearWp(field, centers, rights,
                    startWp: poolWps[k], spanWps: 20, preferredSide: poolSides[k],
                    minOff: 16f, maxOff: 42f, rx: rx, rz: rz, roadPad: half + 11.5f, seed: seed + 409 + k * 53);
                if (!found.HasValue) continue;
                var site = found.Value;
                if (data.HasWaterfallPool)
                {
                    float dWf = Vector2.Distance(
                        new Vector2(site.Center.x, site.Center.z),
                        new Vector2(data.WaterfallPool.Center.x, data.WaterfallPool.Center.z));
                    if (dWf < 32f) continue;
                }
                if (IsClearOfBasins(data.GlowPools, site, 14f))
                {
                    site.SurfaceY = site.Center.y - 0.34f;
                    site.BedDepth = 0.95f;
                    data.GlowPools.Add(site);
                }
            }

            return data;
        }

        public static bool IsInsideMinePool(MineLayoutData layout, float x, float z, float pad)
        {
            if (layout.HasWaterfallPool)
            {
                float r = Mathf.Max(layout.WaterfallPool.RadiusX, layout.WaterfallPool.RadiusZ) + pad;
                float dx = x - layout.WaterfallPool.Center.x;
                float dz = z - layout.WaterfallPool.Center.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return BiomePlaceUtil.IsInsideAnyBasin(layout.GlowPools, x, z, pad);
        }

        // =====================================================================================
        //  SHARED INTERNAL LAYOUT HELPERS
        // =====================================================================================

        static int[] PickCrossingWaypoints(List<Vector3> centers, int[] desiredWps)
        {
            int n = centers.Count;
            var picked = new List<int>(desiredWps.Length);
            for (int idx = 0; idx < desiredWps.Length; idx++)
            {
                int target = ((desiredWps[idx] % n) + n) % n;
                int bestWp = -1;
                float bestTurn = 999f;

                // Search +/- 8 waypoints around target for the straightest clear span outside start zone.
                for (int off = -8; off <= 8; off++)
                {
                    int cand = ((target + off) % n + n) % n;
                    // Never touch start/finish arch or start grid (wp 0 +/- 16) or LookCapture camera spots!
                    if (cand < 18 || cand > n - 24) continue;
                    if (Mathf.Abs(cand - 12) <= 4 || Mathf.Abs(cand - 60) <= 4 || Mathf.Abs(cand - 110) <= 4) continue;

                    bool tooClose = false;
                    for (int p = 0; p < picked.Count; p++)
                    {
                        int gap = Mathf.Abs(cand - picked[p]);
                        if (gap > n / 2) gap = n - gap;
                        if (gap < 18) { tooClose = true; break; }
                    }
                    if (tooClose) continue;

                    Vector3 a = centers[cand] - centers[(cand - 3 + n) % n];
                    Vector3 b = centers[(cand + 3) % n] - centers[cand];
                    a.y = 0f; b.y = 0f;
                    float turn = (a.sqrMagnitude > 0.01f && b.sqrMagnitude > 0.01f) ? Vector3.Angle(a, b) : 45f;
                    if (turn < bestTurn)
                    {
                        bestTurn = turn;
                        bestWp = cand;
                    }
                }

                if (bestWp >= 0 && bestTurn < 34f)
                    picked.Add(bestWp);
            }
            return picked.ToArray();
        }

        static BiomeWorldLayout.LavaRiverPath ComputeWindingRiver(TrackField field, List<Vector3> centers,
                                                                  List<Vector3> rights, int startWp, int spanWps,
                                                                  float baseOffset, float meanderAmp,
                                                                  float halfWidth, float bedDepth, int seed)
        {
            var path = new BiomeWorldLayout.LavaRiverPath
            {
                Points = new Vector3[0],
                HalfWidth = halfWidth,
                BedDepth = bedDepth,
                BridgePointIndex = -1
            };

            int n = centers.Count;
            float half = field.HalfWidth;
            int probeWp = (startWp + 12) % n;
            Vector3 toMid = field.TrackMid - centers[probeWp];
            toMid.y = 0f;
            int infieldSign = Vector3.Dot(rights[probeWp], toMid) >= 0f ? 1 : -1;

            var pts = new List<Vector3>(24);
            for (int k = 0; k <= spanWps; k += 4)
            {
                int wp = (startWp + k) % n;
                float u = k / (float)Mathf.Max(1, spanWps);
                float off = baseOffset + Mathf.Sin(u * Mathf.PI * 3.0f + SceneryNoise.Hash(seed, 5, 11)) * meanderAmp;
                Vector3 cand = centers[wp] + rights[wp] * (infieldSign * (half + off));

                if (!field.IsClearOfRoad(cand, half + 15.0f) || !field.IsClearOfShortcut(cand, 13.0f))
                {
                    Vector3 pull = field.TrackMid - centers[wp];
                    pull.y = 0f;
                    if (pull.sqrMagnitude > 1f)
                        cand = centers[wp] + pull.normalized * (half + 26f);
                }

                if (!field.IsClearOfRoad(cand, half + 14.0f) || !field.IsClearOfShortcut(cand, 12.0f))
                    continue;
                if (pts.Count > 0 && Vector3.Distance(pts[pts.Count - 1], cand) > 42f)
                    continue;

                float qDist, qBaseY;
                int qWp;
                field.QueryTrack(cand.x, cand.z, out qDist, out qBaseY, out qWp);
                cand.y = qBaseY - 0.10f;
                pts.Add(cand);
            }

            if (pts.Count < 4) return path;

            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = 1; i < pts.Count - 1; i++)
                {
                    Vector3 sm = (pts[i - 1] + pts[i] * 2f + pts[i + 1]) * 0.25f;
                    if (field.IsClearOfRoad(sm, half + 13.5f) && field.IsClearOfShortcut(sm, 11.5f))
                        pts[i] = sm;
                }
            }

            path.Points = pts.ToArray();
            path.BridgePointIndex = Mathf.Clamp(pts.Count / 3, 1, pts.Count - 2);
            return path;
        }

        static BiomeWorldLayout.BasinSite? FindClearSiteNearWp(TrackField field, List<Vector3> centers,
                                                               List<Vector3> rights, int startWp, int spanWps,
                                                               int preferredSide, float minOff, float maxOff,
                                                               float rx, float rz, float roadPad, int seed)
        {
            int n = centers.Count;
            float half = field.HalfWidth;
            float maxR = Mathf.Max(rx, rz);

            for (int k = 0; k <= spanWps; k += 2)
            {
                int wp = (startWp + k) % n;
                for (float off = minOff; off <= maxOff; off += 5f)
                {
                    Vector3 cand = centers[wp] + rights[wp] * (preferredSide * (half + off));
                    if (!field.IsClearOfRoad(cand, roadPad + maxR * 0.48f)) continue;
                    if (!field.IsClearOfShortcut(cand, 14f + maxR * 0.48f)) continue;

                    float qDist, qBaseY;
                    int qWp;
                    field.QueryTrack(cand.x, cand.z, out qDist, out qBaseY, out qWp);

                    float yaw = SceneryNoise.Hash(wp, seed, 13) * Mathf.PI;
                    float cosY = Mathf.Cos(yaw);
                    float sinY = Mathf.Sin(yaw);
                    bool rimClear = true;
                    float crx = rx * 1.22f;
                    float crz = rz * 1.22f;
                    Vector2[] rim =
                    {
                        new Vector2( crx, 0f), new Vector2(-crx, 0f),
                        new Vector2( 0f,  crz), new Vector2( 0f, -crz)
                    };
                    for (int r = 0; r < rim.Length; r++)
                    {
                        float lx = rim[r].x;
                        float lz = rim[r].y;
                        Vector3 rp = cand + new Vector3(lx * cosY - lz * sinY, 0f, lx * sinY + lz * cosY);
                        if (!field.IsClearOfRoad(rp, half + 9.0f) || !field.IsClearOfShortcut(rp, 10.5f))
                        {
                            rimClear = false;
                            break;
                        }
                    }
                    if (!rimClear) continue;

                    return new BiomeWorldLayout.BasinSite
                    {
                        Center = new Vector3(cand.x, qBaseY - 0.10f, cand.z),
                        RadiusX = rx,
                        RadiusZ = rz,
                        YawRad = yaw,
                        SurfaceY = qBaseY - 0.36f,
                        BedDepth = 1.0f
                    };
                }
            }
            return null;
        }

        static bool IsClearOfBasins(List<BiomeWorldLayout.BasinSite> existing, BiomeWorldLayout.BasinSite cand, float gap)
        {
            float cr = Mathf.Max(cand.RadiusX, cand.RadiusZ);
            for (int i = 0; i < existing.Count; i++)
            {
                float er = Mathf.Max(existing[i].RadiusX, existing[i].RadiusZ);
                float d = Vector2.Distance(
                    new Vector2(existing[i].Center.x, existing[i].Center.z),
                    new Vector2(cand.Center.x, cand.Center.z));
                if (d < cr + er + gap) return false;
            }
            return true;
        }
    }
}
