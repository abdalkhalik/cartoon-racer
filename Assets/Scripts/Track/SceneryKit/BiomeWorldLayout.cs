using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Shared deterministic spatial layouts and placement utilities for Dunes, Beach, Glacier
    /// and Volcano so <see cref="TrackTerrain"/>, <see cref="DunesBeachDecorator"/>,
    /// <see cref="GlacierVolcanoDecorator"/> and <see cref="SceneryHorizon"/> agree 1:1 on
    /// basins, coastlines, frozen lakes, lava channels, jungle edge pockets and landmarks.
    /// </summary>
    public static class BiomeWorldLayout
    {
        public struct BasinSite
        {
            public Vector3 Center;
            public float RadiusX;
            public float RadiusZ;
            public float YawRad;
            public float SurfaceY;
            public float BedDepth;
        }

        public struct CampSite
        {
            public bool Valid;
            public Vector3 Center;
            public Vector3 Forward;
            public float Radius;
        }

        public struct PierSite
        {
            public bool Valid;
            public Vector3 ShorePos;
            public Vector3 OutDir;
            public float Length;
            public float DeckY;
        }

        public struct LavaRiverPath
        {
            public Vector3[] Points;
            public float HalfWidth;
            public float BedDepth;
            public int BridgePointIndex;
        }

        public struct JunglePatchSite
        {
            public Vector3 Center;
            public float Radius;
        }

        public struct DunesLayoutData
        {
            public BasinSite Oasis;
            public bool HasOasis;
            public CampSite Camp;
            public int Seed;
        }

        public struct BeachLayoutData
        {
            public float SeaY;
            public Vector3[] Centers;
            public Vector3[] OutwardDirs;
            public BasinSite Lagoon;
            public bool HasLagoon;
            public PierSite HeroPier;
            public PierSite SecondJetty;
            public int Seed;
        }

        public struct GlacierLayoutData
        {
            public List<BasinSite> FrozenLakes;
            public int Seed;
        }

        public struct VolcanoLayoutData
        {
            public LavaRiverPath MainRiver;
            public LavaRiverPath SecondRiver;
            public List<BasinSite> LavaPools;
            public List<JunglePatchSite> JunglePatches;
            public int Seed;
        }

        public static int LayoutSeed(TrackDefinition def)
        {
            string name = def != null ? def.Name : null;
            TrackTheme theme = def != null ? def.Theme : TrackTheme.Dunes;
            return (name != null ? name.GetHashCode() : 29) ^ ((int)theme * 8191);
        }

        // =====================================================================================
        //  SHARED ELLIPTICAL BASIN SAMPLER (Oasis, Lagoon, Frozen Lakes, Lava Pools)
        // =====================================================================================

        public static float SampleBasinFactor(BasinSite site, float x, float z, float rimFeather, int seed)
        {
            float dx = x - site.Center.x;
            float dz = z - site.Center.z;
            float c = Mathf.Cos(site.YawRad);
            float s = Mathf.Sin(site.YawRad);
            float lx = dx * c + dz * s;
            float lz = -dx * s + dz * c;

            float nx = lx / Mathf.Max(2f, site.RadiusX);
            float nz = lz / Mathf.Max(2f, site.RadiusZ);
            float r = Mathf.Sqrt(nx * nx + nz * nz);
            if (r > 1.85f) return 0f;

            float ang = Mathf.Atan2(nz, nx);
            float wobble = 0.11f * Mathf.Sin(ang * 3f + seed * 0.37f)
                         + 0.065f * Mathf.Cos(ang * 5f - seed * 0.23f);
            float effR = r / (1f + wobble);
            float outer = 1f + rimFeather / Mathf.Max(4f, Mathf.Min(site.RadiusX, site.RadiusZ));
            return 1f - SceneryNoise.SmoothStep(0.72f, outer, effR);
        }

        public static float SampleBasinSignedDepthMeters(BasinSite site, float x, float z, int seed)
        {
            float dx = x - site.Center.x;
            float dz = z - site.Center.z;
            float c = Mathf.Cos(site.YawRad);
            float s = Mathf.Sin(site.YawRad);
            float lx = dx * c + dz * s;
            float lz = -dx * s + dz * c;

            float rx = Mathf.Max(2f, site.RadiusX);
            float rz = Mathf.Max(2f, site.RadiusZ);
            float nx = lx / rx;
            float nz = lz / rz;
            float r = Mathf.Sqrt(nx * nx + nz * nz);
            if (r > 2.25f) return -45f;

            float ang = Mathf.Atan2(nz, nx);
            float wobble = 0.11f * Mathf.Sin(ang * 3f + seed * 0.37f)
                         + 0.065f * Mathf.Cos(ang * 5f - seed * 0.23f);
            float effR = r / (1f + wobble);
            float avgR = (rx + rz) * 0.5f;
            return (1.0f - effR) * avgR;
        }

        public static Vector3 BasinWorldPoint(BasinSite site, float lx, float lz, float y)
        {
            float c = Mathf.Cos(site.YawRad);
            float s = Mathf.Sin(site.YawRad);
            return new Vector3(site.Center.x + lx * c - lz * s, y, site.Center.z + lx * s + lz * c);
        }

        // =====================================================================================
        //  1. DUNES LAYOUT — wind-swept erg waves, palm oasis & camel-free caravan camp
        // =====================================================================================

        /// <summary>
        /// Evaluates asymmetric wind-swept erg sand dune waves with sharp knife-edge crests,
        /// returning height in [0, 1], sunlit-vs-shadow slope indicator in [-1, 1], and ripple wave in [0, 1].
        /// </summary>
        public static float SampleDuneErg(float x, float z, int seed, out float sunlitFace, out float rippleBand)
        {
            // Prevailing desert wind blowing from WSW toward ENE (0.78, 0.625).
            const float wx = 0.78f;
            const float wz = 0.625f;
            const float px = -wz;
            const float pz = wx;

            float along = x * wx + z * wz;
            float across = x * px + z * pz;

            // Organic domain warp turns straight dune lines into sweeping Sahara barchan & sinuous erg crests.
            float warpA = (SceneryNoise.Fbm2D(x * 0.0045f + 11.3f, z * 0.0045f - 7.9f, 2, seed + 101) - 0.5f) * 58f;
            float warpB = (SceneryNoise.Fbm2D(x * 0.0095f - 19.4f, z * 0.0095f + 23.1f, 2, seed + 173) - 0.5f) * 20f;

            // Primary sweeping dune chains (~95 m wavelength) + secondary cross-dunes (~52 m wavelength).
            float phase1 = (along + warpA + Mathf.Sin(across * 0.015f) * 16f) / 92f;
            float f1 = phase1 - Mathf.Floor(phase1);
            // Asymmetric sharp crest: gentle sunlit windward rise (0..0.72), steeper shaded slip-face (0.72..1.0).
            float h1 = f1 < 0.72f
                ? Mathf.Pow(f1 / 0.72f, 1.15f)
                : Mathf.Pow((1f - f1) / 0.28f, 0.85f);
            float slope1 = f1 < 0.72f ? 0.85f : -1.0f;

            float phase2 = (along * 0.82f + across * 0.57f + warpB) / 54f;
            float f2 = phase2 - Mathf.Floor(phase2);
            float h2 = f2 < 0.68f ? (f2 / 0.68f) : ((1f - f2) / 0.32f);
            float slope2 = f2 < 0.68f ? 0.65f : -0.85f;

            // Modulate dune height across the desert so towering erg crests breathe with open sandy troughs.
            float ergEnv = 0.55f + 0.45f * SceneryNoise.Fbm2D(x * 0.0042f - 31.2f, z * 0.0042f + 17.5f, 2, seed + 251);
            float height = Mathf.Clamp01((h1 * 0.68f + h2 * 0.32f) * ergEnv);

            sunlitFace = Mathf.Clamp(slope1 * 0.72f + slope2 * 0.28f, -1f, 1f);

            // Fine wind-blown sand ripple bands (~7.5 m period for clean readability at 4.5 m grid spacing).
            float ripWave = Mathf.Sin((along + warpB * 0.35f) * 0.84f + Mathf.Sin(across * 0.08f) * 1.4f);
            rippleBand = ripWave * 0.5f + 0.5f;
            return height;
        }

        public static DunesLayoutData ComputeDunesLayout(TrackField field, List<Vector3> centers, List<Vector3> rights, int seed)
        {
            var data = new DunesLayoutData { Seed = seed };
            if (field == null || centers == null || centers.Count < 16) return data;

            int n = centers.Count;
            float half = field.HalfWidth;
            int probeWp = 24 % n;
            Vector3 toMid = field.TrackMid - centers[probeWp];
            toMid.y = 0f;
            int infieldSide = Vector3.Dot(rights[probeWp], toMid) >= 0f ? 1 : -1;

            // 1. Place the Palm Oasis in a prominent infield pocket visible from opening chase views & SE aerial.
            BasinSite? oasis = FindClearBasinNearWaypoint(field, centers, rights,
                startWp: 20 % n, endWp: 58 % n, preferredSide: infieldSide,
                minOff: 28f, maxOff: 64f, rx: 19.5f, rz: 14.5f, roadPad: half + 17f, seed: seed + 311);
            if (!oasis.HasValue)
            {
                Vector3 mid = field.TrackMid + new Vector3(18f, 0f, -10f);
                if (field.IsClearOfRoad(mid, half + 26f) && field.IsClearOfShortcut(mid, 24f))
                {
                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(mid.x, mid.z, out dist, out baseY, out nearWp);
                    oasis = new BasinSite
                    {
                        Center = new Vector3(mid.x, baseY - 0.10f, mid.z),
                        RadiusX = 19.0f,
                        RadiusZ = 14.0f,
                        YawRad = 0.42f,
                        SurfaceY = baseY - 0.58f,
                        BedDepth = 1.45f
                    };
                }
            }
            if (oasis.HasValue)
            {
                var o = oasis.Value;
                o.SurfaceY = o.Center.y - 0.46f;
                o.BedDepth = 1.45f;
                data.Oasis = o;
                data.HasOasis = true;
            }

            // 2. Place the Camel-Free Caravan Camp in a sheltered sandy hollow near the oasis / infield-west
            //    so both chase cameras AND the aerial overview showcase the oasis and the striped-tent camp!
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            Vector2[] campCandidates =
            {
                new Vector2(-0.18f,  0.14f),
                new Vector2( 0.22f,  0.22f),
                new Vector2(-0.30f, -0.06f),
                new Vector2( 0.04f, -0.18f),
                new Vector2( 0.32f, -0.08f)
            };
            for (int c = 0; c < campCandidates.Length; c++)
            {
                Vector3 cand = field.TrackMid + new Vector3(campCandidates[c].x * halfSpanX, 0f, campCandidates[c].y * halfSpanZ);
                if (!field.IsClearOfRoad(cand, half + 24f) || !field.IsClearOfShortcut(cand, 22f)) continue;
                if (data.HasOasis)
                {
                    float dOasis = Vector2.Distance(new Vector2(cand.x, cand.z), new Vector2(data.Oasis.Center.x, data.Oasis.Center.z));
                    if (dOasis < 44f) continue;
                }
                float dist, baseY;
                int nearWp;
                field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);
                Vector3 dirToOasis = data.HasOasis ? (data.Oasis.Center - cand) : (centers[0] - cand);
                dirToOasis.y = 0f;
                if (dirToOasis.sqrMagnitude < 0.1f) dirToOasis = Vector3.forward;
                data.Camp = new CampSite
                {
                    Valid = true,
                    Center = new Vector3(cand.x, baseY - 0.10f, cand.z),
                    Forward = dirToOasis.normalized,
                    Radius = 21f
                };
                break;
            }

            return data;
        }

        // =====================================================================================
        //  2. BEACH LAYOUT — tropical island coastline, coves, infield lagoon & pier/lighthouse
        // =====================================================================================

        public static BeachLayoutData ComputeBeachLayout(TrackField field, List<Vector3> centers, List<Vector3> rights, int seed)
        {
            var data = new BeachLayoutData
            {
                SeaY = field != null ? (field.SlabTopY - 0.68f) : -0.78f,
                Seed = seed
            };
            if (field == null || centers == null || centers.Count < 16) return data;

            int n = centers.Count;
            float half = field.HalfWidth;
            data.Centers = centers.ToArray();
            data.OutwardDirs = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                Vector3 fromMid = centers[i] - field.TrackMid;
                fromMid.y = 0f;
                float outSign = Vector3.Dot(rights[i], fromMid) >= 0f ? 1f : -1f;
                Vector3 outVec = rights[i] * outSign;
                outVec.y = 0f;
                data.OutwardDirs[i] = outVec.sqrMagnitude > 0.001f ? outVec.normalized : Vector3.right;
            }

            // 1. Large sheltered turquoise swimming lagoon in the sunny infield so aerial & chase views sparkle.
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            Vector2[] lagoonSlots =
            {
                new Vector2( 0.04f,  0.04f),
                new Vector2(-0.14f,  0.10f),
                new Vector2( 0.16f, -0.08f),
                new Vector2(-0.16f, -0.10f)
            };
            Vector2[] lagoonSizes =
            {
                new Vector2(46f, 30f),
                new Vector2(36f, 24f),
                new Vector2(28f, 20f)
            };
            for (int szIdx = 0; szIdx < lagoonSizes.Length && !data.HasLagoon; szIdx++)
            {
                float lRx = lagoonSizes[szIdx].x;
                float lRz = lagoonSizes[szIdx].y;
                float clearNeed = half + Mathf.Max(lRx, lRz) + 12f;
                for (int sIdx = 0; sIdx < lagoonSlots.Length; sIdx++)
                {
                    Vector3 cand = field.TrackMid + new Vector3(lagoonSlots[sIdx].x * halfSpanX, 0f, lagoonSlots[sIdx].y * halfSpanZ);
                    if (!field.IsClearOfRoad(cand, clearNeed) || !field.IsClearOfShortcut(cand, Mathf.Max(lRx, lRz) + 10f))
                        continue;
                    data.Lagoon = new BasinSite
                    {
                        Center = new Vector3(cand.x, data.SeaY, cand.z),
                        RadiusX = lRx,
                        RadiusZ = lRz,
                        YawRad = 0.28f + sIdx * 0.35f,
                        SurfaceY = data.SeaY,
                        BedDepth = 2.15f
                    };
                    data.HasLagoon = true;
                    break;
                }
            }

            // 2. Hero Wooden Pier + Red-and-White Striped Lighthouse placed directly ahead-right of the
            //    opening chase view (~wp 34-42) along the close coastal bay so it reads unmistakably from
            //    both the road AND the SE aerial overview!
            int roadPierWp = Mathf.Clamp(36, 18, Mathf.Max(18, n / 4)) % n;
            PierSite roadPier = BuildPierSiteAt(field, data, roadPierWp, pierLength: 42f);
            if (roadPier.Valid)
            {
                data.HeroPier = roadPier;
            }
            else
            {
                int fallbackPierWp = FindCoastWaypointByDirection(centers, field.TrackMid, new Vector3(0.55f, 0f, -0.84f).normalized);
                data.HeroPier = BuildPierSiteAt(field, data, fallbackPierWp, pierLength: 42f);
            }

            // 3. Secondary cozy wooden fishing jetty on the far outer cove for aerial balance.
            int secondWp = FindCoastWaypointByDirection(centers, field.TrackMid, new Vector3(-0.72f, 0f, 0.69f).normalized);
            data.SecondJetty = BuildPierSiteAt(field, data, secondWp, pierLength: 28f);

            return data;
        }

        static int FindCoastWaypointByDirection(List<Vector3> centers, Vector3 trackMid, Vector3 targetDir)
        {
            int best = 0;
            float bestDot = float.MinValue;
            for (int i = 0; i < centers.Count; i++)
            {
                Vector3 d = centers[i] - trackMid;
                d.y = 0f;
                if (d.sqrMagnitude < 1f) continue;
                float score = Vector3.Dot(d.normalized, targetDir);
                if (score > bestDot)
                {
                    bestDot = score;
                    best = i;
                }
            }
            return best;
        }

        static PierSite BuildPierSiteAt(TrackField field, BeachLayoutData data, int wp, float pierLength)
        {
            if (data.Centers == null || wp < 0 || wp >= data.Centers.Length)
                return default(PierSite);

            Vector3 c = data.Centers[wp];
            Vector3 outDir = data.OutwardDirs[wp];
            float half = field.HalfWidth;
            float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
            float beachW = BeachMarginMeters(half, ang, data.Seed);

            // Anchor pier cleanly on the dry sandy shore just before the waterline and extend out into sea.
            Vector3 shore = c + outDir * (beachW - 3.5f);
            if (!field.IsClearOfRoad(shore, half + 11.5f))
                shore = c + outDir * (half + 15f);

            return new PierSite
            {
                Valid = true,
                ShorePos = new Vector3(shore.x, data.SeaY + 1.45f, shore.z),
                OutDir = outDir,
                Length = pierLength,
                DeckY = data.SeaY + 1.45f
            };
        }

        /// <summary>
        /// Organic outer beach width (from track centerline to shoreline) modulated into curving
        /// sandy coves and jutting rocky headlands. Hugs close (20-44 m from the road edge) across
        /// more than half the lap (especially South/East bays) while keeping the track corridor dry.
        /// </summary>
        public static float BeachMarginMeters(float halfWidth, float angleFromCenter, int seed)
        {
            float p1 = SceneryNoise.Hash(seed, 3, 11) * 6.28f;
            float p2 = SceneryNoise.Hash(seed, 7, 19) * 6.28f;
            float closeCoastBias = 0.5f + 0.5f * Mathf.Cos(angleFromCenter + 0.95f);
            float baseBeachW = Mathf.Lerp(39.0f, 25.0f, closeCoastBias);
            float coves = 9.5f * Mathf.Sin(angleFromCenter * 5f + p1)
                        + 6.2f * Mathf.Cos(angleFromCenter * 9f - p2)
                        + 3.2f * Mathf.Sin(angleFromCenter * 14f + p1 * 0.5f);
            return Mathf.Max(halfWidth + 19.5f, halfWidth + baseBeachW + coves);
        }

        /// <summary>
        /// Positive when the coastline bulges outward into a rocky coastal headland point.
        /// </summary>
        public static float BeachHeadlandStrength(float angleFromCenter, int seed)
        {
            float p1 = SceneryNoise.Hash(seed, 3, 11) * 6.28f;
            float p2 = SceneryNoise.Hash(seed, 7, 19) * 6.28f;
            float coves = 9.5f * Mathf.Sin(angleFromCenter * 5f + p1)
                        + 6.2f * Mathf.Cos(angleFromCenter * 9f - p2)
                        + 3.2f * Mathf.Sin(angleFromCenter * 14f + p1 * 0.5f);
            return SceneryNoise.SmoothStep(5.5f, 14.5f, coves);
        }

        /// <summary>
        /// Returns signed sea distance in metres: negative = dry sandy land, 0 = exact shoreline,
        /// positive = distance out into the turquoise sea (or inside the infield cove lagoon).
        /// </summary>
        public static float SampleBeachSeaDepthMeters(BeachLayoutData layout, TrackField field,
                                                      float x, float z, float trackDist, int nearestWp)
        {
            float half = field.HalfWidth;
            float seaDist = -42f;

            if (layout.Centers != null && nearestWp >= 0 && nearestWp < layout.Centers.Length)
            {
                Vector3 c = layout.Centers[nearestWp];
                Vector3 outDir = layout.OutwardDirs[nearestWp];
                float signedOut = (x - c.x) * outDir.x + (z - c.z) * outDir.z;

                // Only transition to outer open ocean on the outside of the track loop!
                if (signedOut > 0f && trackDist > half + 9.5f)
                {
                    float ang = Mathf.Atan2(z - field.TrackMid.z, x - field.TrackMid.x);
                    float coastDist = BeachMarginMeters(half, ang, layout.Seed);
                    // Blend signedOut smoothly near corners so coastline has zero kinks.
                    float outBlend = SceneryNoise.SmoothStep(2.0f, 11.0f, signedOut);
                    float rawSea = (trackDist - coastDist) * outBlend - (1f - outBlend) * 18f;
                    seaDist = Mathf.Max(seaDist, rawSea);
                }
            }

            if (layout.HasLagoon && trackDist > half + 11.0f)
            {
                float lagoonSigned = SampleBasinSignedDepthMeters(layout.Lagoon, x, z, layout.Seed + 419);
                seaDist = Mathf.Max(seaDist, lagoonSigned);
            }

            return seaDist;
        }

        /// <summary>
        /// Evaluates directional alpine snow wind-ridges (sastrugi) and drift shading for Glacier:
        /// returns ridge height factor in [0, 1], sunlit-vs-shadow drift contrast in [-1, 1], and fine drift lines in [0, 1].
        /// </summary>
        public static float SampleGlacierDrift(float x, float z, int seed, out float sunlitDrift, out float driftLines)
        {
            // Prevailing alpine ridge wind blowing WNW -> ESE.
            const float wx = 0.83f;
            const float wz = 0.558f;
            const float px = -wz;
            const float pz = wx;

            float along = x * wx + z * wz;
            float across = x * px + z * pz;

            float warpA = (SceneryNoise.Fbm2D(x * 0.0065f + 13.7f, z * 0.0065f - 9.2f, 2, seed + 401) - 0.5f) * 34f;
            float warpB = (SceneryNoise.Fbm2D(x * 0.015f - 17.3f, z * 0.015f + 21.8f, 2, seed + 467) - 0.5f) * 12f;

            // Broad undulating wind snow-drifts (~58 m wavelength) + crisp secondary sastrugi (~24 m).
            float p1 = (along + warpA + Mathf.Sin(across * 0.022f) * 9f) / 58f;
            float f1 = p1 - Mathf.Floor(p1);
            float h1 = f1 < 0.66f ? Mathf.Pow(f1 / 0.66f, 1.10f) : Mathf.Pow((1f - f1) / 0.34f, 0.90f);
            float sl1 = f1 < 0.66f ? 0.82f : -0.95f;

            float p2 = (along * 0.90f + across * 0.44f + warpB) / 26f;
            float f2 = p2 - Mathf.Floor(p2);
            float h2 = f2 < 0.62f ? (f2 / 0.62f) : ((1f - f2) / 0.38f);
            float sl2 = f2 < 0.62f ? 0.65f : -0.80f;

            sunlitDrift = Mathf.Clamp(sl1 * 0.68f + sl2 * 0.32f, -1f, 1f);

            // Fine wind-streaked snow drift lines visible across the snowfield & aerial views.
            float streak = Mathf.Sin((along * 0.58f + warpB * 0.45f) + Mathf.Sin(across * 0.09f) * 1.6f);
            float fineStreak = SceneryNoise.Value2D(along * 0.042f, across * 0.125f, seed + 523);
            driftLines = Mathf.Clamp01((streak * 0.5f + 0.5f) * 0.62f + fineStreak * 0.38f);
            return Mathf.Clamp01(h1 * 0.65f + h2 * 0.35f);
        }

        // =====================================================================================
        //  3. GLACIER LAYOUT — frozen alpine lakes & wind-sculpted snowdrifts
        // =====================================================================================

        public static GlacierLayoutData ComputeGlacierLayout(TrackField field, List<Vector3> centers, List<Vector3> rights, int seed)
        {
            var data = new GlacierLayoutData
            {
                FrozenLakes = new List<BasinSite>(6),
                Seed = seed
            };
            if (field == null || centers == null || centers.Count < 16) return data;

            int n = centers.Count;
            float half = field.HalfWidth;

            // 3 roadside-visible alpine frozen lakes staggered around the loop (views 1, 2, 3).
            int[] lakeWps = { 22 % n, 68 % n, 118 % n };
            int[] lakeSides = { 1, -1, 1 };
            for (int k = 0; k < lakeWps.Length; k++)
            {
                float rx = 14.5f + k * 1.5f;
                float rz = 10.5f + (k % 2) * 1.8f;
                BasinSite? found = FindClearBasinNearWaypoint(field, centers, rights,
                    startWp: lakeWps[k], endWp: (lakeWps[k] + 18) % n, preferredSide: lakeSides[k],
                    minOff: 22f, maxOff: 46f, rx: rx, rz: rz, roadPad: half + 13.5f, seed: seed + 601 + k * 37);
                if (!found.HasValue)
                {
                    found = FindClearBasinNearWaypoint(field, centers, rights,
                        startWp: lakeWps[k], endWp: (lakeWps[k] + 20) % n, preferredSide: -lakeSides[k],
                        minOff: 22f, maxOff: 48f, rx: rx * 0.9f, rz: rz * 0.9f, roadPad: half + 13.5f, seed: seed + 701 + k * 37);
                }
                if (found.HasValue && IsBasinClearOfAll(data.FrozenLakes, found.Value, 16f))
                {
                    var site = found.Value;
                    site.SurfaceY = site.Center.y - 0.30f;
                    site.BedDepth = 0.85f;
                    data.FrozenLakes.Add(site);
                }
            }

            // 2 prominent frozen alpine lakes inside the infield basin (hero skating lake + companion tarn)
            // so the aerial overview immediately showcases shimmering scratched alpine ice!
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            Vector2[] infieldSlots =
            {
                new Vector2(-0.08f,  0.04f),
                new Vector2( 0.28f, -0.14f),
                new Vector2(-0.30f, -0.16f)
            };
            for (int i = 0; i < infieldSlots.Length && data.FrozenLakes.Count < 5; i++)
            {
                Vector3 cand = field.TrackMid + new Vector3(infieldSlots[i].x * spanX * 0.72f, 0f, infieldSlots[i].y * spanZ * 0.72f);
                bool heroLake = (i == 0);
                float tryRx = heroLake ? 30.0f : (18.0f + i * 1.5f);
                float tryRz = heroLake ? 21.0f : (13.0f + (i % 2) * 2.0f);
                if (!field.IsClearOfRoad(cand, half + tryRx * 0.92f + 10f) || !field.IsClearOfShortcut(cand, tryRx * 0.85f + 8f))
                {
                    tryRx *= 0.72f;
                    tryRz *= 0.72f;
                    if (!field.IsClearOfRoad(cand, half + tryRx + 8f) || !field.IsClearOfShortcut(cand, tryRx + 6f))
                        continue;
                }
                float dist, baseY;
                int nearWp;
                field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);
                var site = new BasinSite
                {
                    Center = new Vector3(cand.x, baseY - 0.10f, cand.z),
                    RadiusX = tryRx,
                    RadiusZ = tryRz,
                    YawRad = SceneryNoise.Hash(i, seed, 83) * Mathf.PI,
                    SurfaceY = baseY - 0.40f,
                    BedDepth = 0.95f
                };
                if (IsBasinClearOfAll(data.FrozenLakes, site, 16f))
                    data.FrozenLakes.Add(site);
            }

            return data;
        }

        // =====================================================================================
        //  4. VOLCANO LAYOUT — glowing lava rivers (with rope-bridge site), pools & jungle edges
        // =====================================================================================

        public static VolcanoLayoutData ComputeVolcanoLayout(TrackField field, List<Vector3> centers, List<Vector3> rights, int seed)
        {
            var data = new VolcanoLayoutData
            {
                LavaPools = new List<BasinSite>(10),
                JunglePatches = new List<JunglePatchSite>(8),
                Seed = seed
            };
            if (field == null || centers == null || centers.Count < 24) return data;

            int n = centers.Count;
            float half = field.HalfWidth;

            // 1. Main winding glowing lava river running right beside the opening-to-mid straight
            //    on the infield side, with a guaranteed decorative rope-bridge crossing visible from the road!
            data.MainRiver = ComputeLavaRiver(field, centers, rights,
                startWp: 12 % n, spanWps: Mathf.Min(82, n / 2), baseOffset: 24f, meanderAmp: 7.5f,
                halfWidth: 4.8f, seed: seed + 101);

            // 2. Second glowing lava river winding along the opposite back-straight infield flank.
            data.SecondRiver = ComputeLavaRiver(field, centers, rights,
                startWp: (n * 54) / 100, spanWps: Mathf.Min(74, (n * 42) / 100), baseOffset: 26f, meanderAmp: 8.5f,
                halfWidth: 5.2f, seed: seed + 307);

            // 3. 7+ glowing lava pools scattered in both near-field roadside pockets & outer volcanic flats.
            int[] poolWps = { 18 % n, 52 % n, 92 % n, 128 % n, (n * 42) / 100, (n * 66) / 100, (n * 84) / 100 };
            int[] poolSides = { -1, 1, -1, 1, 1, -1, 1 };
            for (int k = 0; k < poolWps.Length; k++)
            {
                bool nearRoadPool = (k < 4);
                float rx = nearRoadPool ? (8.2f + SceneryNoise.Hash(k, seed, 17) * 3.8f) : (10.5f + SceneryNoise.Hash(k, seed, 17) * 5.0f);
                float rz = nearRoadPool ? (6.4f + SceneryNoise.Hash(k, seed, 29) * 3.0f) : (8.2f + SceneryNoise.Hash(k, seed, 29) * 4.2f);
                float pMinOff = nearRoadPool ? 14.5f : 20f;
                float pMaxOff = nearRoadPool ? 32f : 48f;
                float pRoadPad = nearRoadPool ? (half + 10.5f) : (half + 13.5f);
                BasinSite? found = FindClearBasinNearWaypoint(field, centers, rights,
                    startWp: poolWps[k], endWp: (poolWps[k] + 18) % n, preferredSide: poolSides[k],
                    minOff: pMinOff, maxOff: pMaxOff, rx: rx, rz: rz, roadPad: pRoadPad, seed: seed + 501 + k * 41);
                if (!found.HasValue && nearRoadPool)
                {
                    found = FindClearBasinNearWaypoint(field, centers, rights,
                        startWp: poolWps[k], endWp: (poolWps[k] + 18) % n, preferredSide: -poolSides[k],
                        minOff: pMinOff, maxOff: pMaxOff, rx: rx, rz: rz, roadPad: pRoadPad, seed: seed + 587 + k * 41);
                }
                if (found.HasValue && IsBasinClearOfAll(data.LavaPools, found.Value, 12f))
                {
                    var site = found.Value;
                    if (!IsNearLavaRiver(data.MainRiver, site.Center.x, site.Center.z, rx + 4f)
                        && !IsNearLavaRiver(data.SecondRiver, site.Center.x, site.Center.z, rx + 4f))
                    {
                        site.SurfaceY = site.Center.y - 0.36f;
                        site.BedDepth = 1.05f;
                        data.LavaPools.Add(site);
                    }
                }
            }

            // 2 central infield magma calderas for dramatic aerial views.
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            Vector2[] infieldPools = { new Vector2(-0.08f, 0.04f), new Vector2(0.26f, 0.16f) };
            for (int i = 0; i < infieldPools.Length; i++)
            {
                Vector3 cand = field.TrackMid + new Vector3(infieldPools[i].x * spanX * 0.65f, 0f, infieldPools[i].y * spanZ * 0.65f);
                if (!field.IsClearOfRoad(cand, half + 20f) || !field.IsClearOfShortcut(cand, 18f)) continue;
                if (IsNearLavaRiver(data.MainRiver, cand.x, cand.z, 16f) || IsNearLavaRiver(data.SecondRiver, cand.x, cand.z, 16f)) continue;
                float dist, baseY;
                int nearWp;
                field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);
                var site = new BasinSite
                {
                    Center = new Vector3(cand.x, baseY - 0.10f, cand.z),
                    RadiusX = 14.5f,
                    RadiusZ = 11.5f,
                    YawRad = SceneryNoise.Hash(i, seed, 97) * Mathf.PI,
                    SurfaceY = baseY - 0.46f,
                    BedDepth = 1.10f
                };
                if (IsBasinClearOfAll(data.LavaPools, site, 16f))
                    data.LavaPools.Add(site);
            }

            // 4. Tropical jungle patches around the outer edges of the volcanic island (vivid green contrast!).
            //    Placed outside the loop (away from lava rivers & pools) so the outer flanks burst with tropical palms & giant ferns.
            int jungleSlots = 7;
            for (int j = 0; j < jungleSlots; j++)
            {
                int wp = ((j * n) / jungleSlots + 16) % n;
                Vector3 c = centers[wp];
                Vector3 fromMid = c - field.TrackMid;
                fromMid.y = 0f;
                float outSign = Vector3.Dot(rights[wp], fromMid) >= 0f ? 1f : -1f;
                Vector3 outDir = rights[wp] * outSign;
                float distOff = half + 32f + SceneryNoise.Hash(j, seed, 61) * 26f;
                Vector3 cand = c + outDir * distOff;

                if (!field.IsClearOfRoad(cand, half + 22f)) continue;
                if (IsNearLavaRiver(data.MainRiver, cand.x, cand.z, 26f) || IsNearLavaRiver(data.SecondRiver, cand.x, cand.z, 26f)) continue;
                bool nearPool = false;
                for (int p = 0; p < data.LavaPools.Count; p++)
                {
                    float pr = Mathf.Max(data.LavaPools[p].RadiusX, data.LavaPools[p].RadiusZ) + 22f;
                    float dx = cand.x - data.LavaPools[p].Center.x;
                    float dz = cand.z - data.LavaPools[p].Center.z;
                    if (dx * dx + dz * dz < pr * pr) { nearPool = true; break; }
                }
                if (nearPool) continue;

                data.JunglePatches.Add(new JunglePatchSite
                {
                    Center = cand,
                    Radius = 26f + SceneryNoise.Hash(j, seed, 73) * 14f
                });
            }

            return data;
        }

        static LavaRiverPath ComputeLavaRiver(TrackField field, List<Vector3> centers, List<Vector3> rights,
                                              int startWp, int spanWps, float baseOffset, float meanderAmp,
                                              float halfWidth, int seed)
        {
            var path = new LavaRiverPath
            {
                Points = new Vector3[0],
                HalfWidth = halfWidth,
                BedDepth = 1.15f,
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

                if (!field.IsClearOfRoad(cand, half + 15.5f) || !field.IsClearOfShortcut(cand, 13.5f))
                {
                    Vector3 pull = field.TrackMid - centers[wp];
                    pull.y = 0f;
                    if (pull.sqrMagnitude > 1f)
                        cand = centers[wp] + pull.normalized * (half + 28f);
                }

                if (!field.IsClearOfRoad(cand, half + 14.5f) || !field.IsClearOfShortcut(cand, 12.5f))
                    continue;
                if (pts.Count > 0 && Vector3.Distance(pts[pts.Count - 1], cand) > 44f)
                    continue;

                float dist, baseY;
                int nearWp;
                field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);
                cand.y = baseY - 0.10f;
                pts.Add(cand);
            }

            if (pts.Count < 4) return path;

            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = 1; i < pts.Count - 1; i++)
                {
                    Vector3 sm = (pts[i - 1] + pts[i] * 2f + pts[i + 1]) * 0.25f;
                    if (field.IsClearOfRoad(sm, half + 14.0f) && field.IsClearOfShortcut(sm, 12.0f))
                        pts[i] = sm;
                }
            }

            path.Points = pts.ToArray();
            path.BridgePointIndex = Mathf.Clamp(pts.Count / 3, 1, pts.Count - 2);
            return path;
        }

        public static float QueryLavaRiverDistance(LavaRiverPath river, float x, float z, out float localSurfaceY)
        {
            localSurfaceY = 0f;
            if (river.Points == null || river.Points.Length < 2) return 9999f;

            float bestD2 = float.MaxValue;
            float bestY = river.Points[0].y;
            var pts = river.Points;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                float abx = b.x - a.x;
                float abz = b.z - a.z;
                float len2 = abx * abx + abz * abz;
                float t = len2 > 1e-6f ? Mathf.Clamp01(((x - a.x) * abx + (z - a.z) * abz) / len2) : 0f;
                float dx = x - (a.x + abx * t);
                float dz = z - (a.z + abz * t);
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2)
                {
                    bestD2 = d2;
                    bestY = Mathf.Lerp(a.y, b.y, t);
                }
            }
            localSurfaceY = bestY;
            return Mathf.Sqrt(bestD2);
        }

        public static bool IsNearLavaRiver(LavaRiverPath river, float x, float z, float pad)
        {
            if (river.Points == null || river.Points.Length < 2) return false;
            float _;
            return QueryLavaRiverDistance(river, x, z, out _) < river.HalfWidth + pad;
        }

        public static float SampleJunglePatchFactor(List<JunglePatchSite> patches, float x, float z, int seed)
        {
            if (patches == null || patches.Count == 0) return 0f;
            float best = 0f;
            for (int i = 0; i < patches.Count; i++)
            {
                float dx = x - patches[i].Center.x;
                float dz = z - patches[i].Center.z;
                float r = patches[i].Radius;
                float d2 = dx * dx + dz * dz;
                if (d2 > (r * 1.45f) * (r * 1.45f)) continue;
                float d = Mathf.Sqrt(d2);
                float wobble = 0.86f + 0.28f * SceneryNoise.Value2D(x * 0.045f, z * 0.045f, seed + i * 31);
                float f = 1f - SceneryNoise.SmoothStep(r * 0.42f * wobble, r * 1.12f * wobble, d);
                if (f > best) best = f;
            }
            return best;
        }

        // =====================================================================================
        //  INTERNAL BASIN SEARCH HELPERS
        // =====================================================================================

        static BasinSite? FindClearBasinNearWaypoint(TrackField field, List<Vector3> centers, List<Vector3> rights,
                                                     int startWp, int endWp, int preferredSide,
                                                     float minOff, float maxOff, float rx, float rz,
                                                     float roadPad, int seed)
        {
            int n = centers.Count;
            float half = field.HalfWidth;
            int steps = ((endWp - startWp) % n + n) % n;
            if (steps < 4) steps = Mathf.Min(24, n / 4);

            for (int k = 0; k <= steps; k += 2)
            {
                int wp = (startWp + k) % n;
                for (float off = minOff; off <= maxOff; off += 5f)
                {
                    Vector3 cand = centers[wp] + rights[wp] * (preferredSide * (half + off));
                    float maxR = Mathf.Max(rx, rz);
                    if (!field.IsClearOfRoad(cand, roadPad + maxR * 0.50f)) continue;
                    if (!field.IsClearOfShortcut(cand, 15f + maxR * 0.50f)) continue;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);

                    float yaw = SceneryNoise.Hash(wp, seed, 13) * Mathf.PI;
                    float cosY = Mathf.Cos(yaw);
                    float sinY = Mathf.Sin(yaw);
                    bool rimClear = true;
                    float crx = rx * 1.25f;
                    float crz = rz * 1.25f;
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
                        if (!field.IsClearOfRoad(rp, half + 9.5f) || !field.IsClearOfShortcut(rp, 11f))
                        {
                            rimClear = false;
                            break;
                        }
                    }
                    if (!rimClear) continue;

                    return new BasinSite
                    {
                        Center = new Vector3(cand.x, baseY - 0.10f, cand.z),
                        RadiusX = rx,
                        RadiusZ = rz,
                        YawRad = yaw,
                        SurfaceY = baseY - 0.42f,
                        BedDepth = 1.15f
                    };
                }
            }
            return null;
        }

        static bool IsBasinClearOfAll(List<BasinSite> existing, BasinSite cand, float gap)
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

    // =========================================================================================
    //  SHARED SCENERY PLACEMENT & SPATIAL CHUNK BAKER FOR BIOME DECORATORS
    // =========================================================================================

    internal struct BiomeFootprint
    {
        public float X;
        public float Z;
        public float Radius;

        public BiomeFootprint(float x, float z, float radius)
        {
            X = x;
            Z = z;
            Radius = radius;
        }
    }

    internal static class BiomePlaceUtil
    {
        public static bool HasSpace(List<BiomeFootprint> placed, float x, float z, float radius)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                float dx = x - placed[i].X;
                float dz = z - placed[i].Z;
                float minD = radius + placed[i].Radius;
                if (dx * dx + dz * dz < minD * minD) return false;
            }
            return true;
        }

        public static bool IsInsideAnyBasin(List<BiomeWorldLayout.BasinSite> basins, float x, float z, float pad)
        {
            if (basins == null) return false;
            for (int i = 0; i < basins.Count; i++)
            {
                float r = Mathf.Max(basins[i].RadiusX, basins[i].RadiusZ) + pad;
                if (r <= 0.5f) continue;
                float dx = x - basins[i].Center.x;
                float dz = z - basins[i].Center.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        public static TrackField GetOrBuildField(TrackDefinition def, List<Vector3> centers)
        {
            var f = TrackTerrain.CurrentField;
            if (f != null && f.CenterCount == centers.Count && f.TrackName == def.Name)
                return f;
            return new TrackField(def, centers);
        }

        public static GameObject PlaceSceneryMesh(string name, Transform parent, Mesh mesh, Material mat,
                                                  Vector3 pos, Quaternion rot, Vector3 scale, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.isStatic = true;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mesh != null && (SceneryMeshBuilder.BakeSurfaces || RealMesh.HasLeaves(mesh)))
                RealMesh.SetMaterials(mr, mesh, mat);
            else
                mr.sharedMaterial = mat;
            bool isLight = LightWorldHelper.IsLight;
            mr.shadowCastingMode = (!isLight && castShadows) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (isLight) mr.receiveShadows = false;
            return go;
        }

        public static void AddSimpleBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
        }

        public static void AddSimpleCapsuleCollider(GameObject go, Vector3 center, float radius, float height)
        {
            var col = go.AddComponent<CapsuleCollider>();
            col.center = center;
            col.radius = radius;
            col.height = height;
            col.direction = 1;
        }

        public static Vector3[] ExtractWallPolyline(Transform sceneryRoot, string wallName,
                                                    List<Vector3> centers, List<Vector3> rights, float fallbackOffset)
        {
            int n = centers.Count;
            var line = new Vector3[n];

            Transform wallTr = (sceneryRoot != null && sceneryRoot.parent != null)
                ? sceneryRoot.parent.Find("Walls/" + wallName)
                : null;
            if (wallTr != null)
            {
                var mf = wallTr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var verts = mf.sharedMesh.vertices;
                    if (verts != null && verts.Length == n * 2)
                    {
                        for (int i = 0; i < n; i++)
                            line[i] = verts[i * 2];
                        return line;
                    }
                }
            }

            for (int i = 0; i < n; i++)
                line[i] = centers[i] + rights[i] * fallbackOffset;
            return line;
        }

        public static Vector3 OutwardDir(Vector3 point, Vector3 center, Vector3 right, int sideSign)
        {
            Vector3 d = point - center;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = right * sideSign;
            return d.normalized;
        }

        public static Vector3 SampleWallLineOutward(Vector3[] wallLine, List<Vector3> centers, List<Vector3> rights,
                                                    float wpFloat, int sideSign, float outwardPush)
        {
            int n = wallLine.Length;
            int i0 = ((Mathf.FloorToInt(wpFloat) % n) + n) % n;
            int i1 = (i0 + 1) % n;
            float frac = wpFloat - Mathf.Floor(wpFloat);

            Vector3 p = Vector3.Lerp(wallLine[i0], wallLine[i1], frac);
            Vector3 c = Vector3.Lerp(centers[i0], centers[i1], frac);
            Vector3 outDir = p - c;
            outDir.y = 0f;
            if (outDir.sqrMagnitude < 0.01f)
                outDir = Vector3.Lerp(rights[i0], rights[i1], frac) * sideSign;
            outDir.Normalize();
            return p + outDir * outwardPush;
        }

        public static int ModHash(int seed, int mod)
        {
            uint h = (uint)(seed * 374761393);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (int)((h ^ (h >> 16)) % (uint)mod);
        }

        /// <summary>
        /// Computes per-vertex outward miter unit directions (average of neighbouring segment outward
        /// normals) along a closed wall polyline so adjacent wall pieces share the same end-face plane
        /// across bends without wedge gaps or top-edge notches.
        /// </summary>
        public static void ComputeWallMiters(Vector3[] line, List<Vector3> centers, List<Vector3> rights,
                                             int sideSign, out Vector3[] miterOuts)
        {
            int n = line.Length;
            miterOuts = new Vector3[n];
            var segOuts = new Vector3[n];

            for (int i = 0; i < n; i++)
            {
                int iNext = (i + 1) % n;
                Vector3 seg = line[iNext] - line[i];
                seg.y = 0f;
                Vector3 fwd = seg.sqrMagnitude > 1e-6f ? seg.normalized : Vector3.forward;
                Vector3 rawOut = OutwardDir(
                    (line[i] + line[iNext]) * 0.5f,
                    (centers[i] + centers[iNext]) * 0.5f,
                    (rights[i] + rights[iNext]) * 0.5f, sideSign);

                Vector3 nOut = Vector3.Cross(Vector3.up, fwd).normalized;
                if (Vector3.Dot(nOut, rawOut) < 0f) nOut = -nOut;
                segOuts[i] = nOut;
            }

            for (int k = 0; k < n; k++)
            {
                int prev = (k - 1 + n) % n;
                Vector3 sum = segOuts[prev] + segOuts[k];
                miterOuts[k] = sum.sqrMagnitude > 1e-4f ? sum.normalized : segOuts[k];
            }
        }

        /// <summary>
        /// Appends a single wall segment whose start and end faces are turned to the neighbouring
        /// miter directions (<paramref name="miterOut0"/>, <paramref name="miterOut1"/>), automatically
        /// extending outer bend corners by <c>halfWidth * tan(halfBend) + extraOverlap</c> with zero
        /// lengthwise top taper (eliminating bend wedge gaps and joint top-edge notches).
        /// </summary>
        public static void AddMiteredWallBlock(SceneryMeshBuilder b,
                                               Vector3 p0, Vector3 p1,
                                               float yBot0, float yTop0, float yBot1, float yTop1,
                                               Vector3 miterOut0, Vector3 miterOut1,
                                               float halfWidthBot, float halfWidthTop, float extraOverlap,
                                               bool extendStart, bool extendEnd,
                                               Color sideCol, Color topCol, Color baseAOCol,
                                               bool capStart = false, bool capEnd = false)
        {
            Vector3 seg = p1 - p0;
            seg.y = 0f;
            float segLen = seg.magnitude;
            if (segLen < 0.05f) return;
            Vector3 fwd = seg / segLen;

            Vector3 rightSide = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 segOut = rightSide;
            if (Vector3.Dot(segOut, miterOut0 + miterOut1) < 0f) segOut = -rightSide;
            float outToRight = Vector3.Dot(segOut, rightSide) >= 0f ? 1f : -1f;

            Vector3 m0 = extendStart ? miterOut0 : segOut;
            Vector3 m1 = extendEnd ? miterOut1 : segOut;
            float invCos0 = 1f / Mathf.Clamp(Vector3.Dot(m0, segOut), 0.48f, 1.0f);
            float invCos1 = 1f / Mathf.Clamp(Vector3.Dot(m1, segOut), 0.48f, 1.0f);

            float ext0 = extendStart ? extraOverlap : 0f;
            float ext1 = extendEnd ? extraOverlap : 0f;
            float slopeBot = (yBot1 - yBot0) / segLen;
            float slopeTop = (yTop1 - yTop0) / segLen;

            Vector3 c0 = new Vector3(p0.x, 0f, p0.z) - fwd * ext0;
            Vector3 c1 = new Vector3(p1.x, 0f, p1.z) + fwd * ext1;
            float yb0 = yBot0 - slopeBot * ext0;
            float yt0 = yTop0 - slopeTop * ext0;
            float yb1 = yBot1 + slopeBot * ext1;
            float yt1 = yTop1 + slopeTop * ext1;

            Vector3 r0 = m0 * outToRight;
            Vector3 r1 = m1 * outToRight;
            float wb0 = halfWidthBot * invCos0;
            float wt0 = halfWidthTop * invCos0;
            float wb1 = halfWidthBot * invCos1;
            float wt1 = halfWidthTop * invCos1;

            Vector3 lBot0 = c0 - r0 * wb0 + Vector3.up * yb0;
            Vector3 rBot0 = c0 + r0 * wb0 + Vector3.up * yb0;
            Vector3 lTop0 = c0 - r0 * wt0 + Vector3.up * yt0;
            Vector3 rTop0 = c0 + r0 * wt0 + Vector3.up * yt0;

            Vector3 lBot1 = c1 - r1 * wb1 + Vector3.up * yb1;
            Vector3 rBot1 = c1 + r1 * wb1 + Vector3.up * yb1;
            Vector3 lTop1 = c1 - r1 * wt1 + Vector3.up * yt1;
            Vector3 rTop1 = c1 + r1 * wt1 + Vector3.up * yt1;

            // Top (+Y), Right (+r), Left (-r); optional end caps on genuine open wall ends / step breaks.
            b.AddFlatQuad(lTop0, lTop1, rTop1, rTop0, topCol, topCol, topCol, topCol);
            b.AddFlatQuad(rBot0, rTop0, rTop1, rBot1, baseAOCol, sideCol, sideCol, baseAOCol);
            b.AddFlatQuad(lBot1, lTop1, lTop0, lBot0, baseAOCol, sideCol, sideCol, baseAOCol);
            if (capStart)
                b.AddFlatQuad(lBot0, lTop0, rTop0, rBot0, baseAOCol, sideCol, sideCol, baseAOCol);
            if (capEnd)
                b.AddFlatQuad(rBot1, rTop1, lTop1, lBot1, baseAOCol, sideCol, sideCol, baseAOCol);
        }
    }

    internal sealed class BiomeSpatialChunkBaker
    {
        sealed class UnpackedMesh
        {
            public Vector3[] Verts;
            public Vector3[] Norms;
            public Color32[] Colors;
            public Vector4[] Uvs;
            public int[] Tris;

            public Vector3[] LeafVerts;
            public Vector3[] LeafNorms;
            public Color32[] LeafColors;
            public Vector4[] LeafUvs;
            public int[] LeafTris;

            public RealGround.Shape Shape;
        }

        sealed class LeafChunkAccumulator
        {
            readonly List<Vector3> _verts = new List<Vector3>(256);
            readonly List<Vector3> _norms = new List<Vector3>(256);
            readonly List<Color32> _colors = new List<Color32>(256);
            readonly List<Vector4> _uvs = new List<Vector4>(256);
            readonly List<int> _tris = new List<int>(384);

            public int TriangleCount => _tris.Count / 3;

            public void AddTransformed(Vector3[] srcVerts, Vector3[] srcNorms, Color32[] srcColors,
                                       Vector4[] srcUvs, int[] srcTris, Vector3 pos, Quaternion rot, Vector3 scale)
            {
                if (srcVerts == null || srcTris == null || srcTris.Length == 0) return;
                int vCount = srcVerts.Length;
                bool hasNorms = srcNorms != null && srcNorms.Length == vCount;
                bool hasCols = srcColors != null && srcColors.Length == vCount;
                bool hasUvs = srcUvs != null && srcUvs.Length == vCount;

                float invSx = Mathf.Abs(scale.x) > 1e-5f ? (1f / scale.x) : 1f;
                float invSy = Mathf.Abs(scale.y) > 1e-5f ? (1f / scale.y) : 1f;
                float invSz = Mathf.Abs(scale.z) > 1e-5f ? (1f / scale.z) : 1f;
                Vector3 invScale = new Vector3(invSx, invSy, invSz);
                bool flipWinding = (scale.x * scale.y * scale.z) < 0f;

                int baseIdx = _verts.Count;
                Color32 white32 = new Color32(255, 255, 255, 255);
                for (int i = 0; i < vCount; i++)
                {
                    _verts.Add(pos + rot * Vector3.Scale(srcVerts[i], scale));
                    if (hasNorms)
                    {
                        Vector3 n = rot * Vector3.Scale(srcNorms[i], invScale);
                        _norms.Add(n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up);
                    }
                    else
                    {
                        _norms.Add(Vector3.up);
                    }
                    _colors.Add(hasCols ? srcColors[i] : white32);
                    _uvs.Add(hasUvs ? srcUvs[i] : Vector4.zero);
                }

                if (!flipWinding)
                {
                    for (int i = 0; i < srcTris.Length; i++)
                        _tris.Add(baseIdx + srcTris[i]);
                }
                else
                {
                    for (int i = 0; i < srcTris.Length; i += 3)
                    {
                        _tris.Add(baseIdx + srcTris[i]);
                        _tris.Add(baseIdx + srcTris[i + 2]);
                        _tris.Add(baseIdx + srcTris[i + 1]);
                    }
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.indexFormat = _verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(_verts);
                mesh.SetNormals(_norms);
                mesh.SetColors(_colors);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        readonly float _minX;
        readonly float _minZ;
        readonly float _invSpanX;
        readonly float _invSpanZ;
        readonly int _grid;
        readonly bool _bakeReal;
        readonly SceneryMeshBuilder[] _cells;
        readonly LeafChunkAccumulator[] _leafCells;
        readonly Dictionary<Mesh, UnpackedMesh> _cache = new Dictionary<Mesh, UnpackedMesh>();

        public BiomeSpatialChunkBaker(float minX, float maxX, float minZ, float maxZ, int grid = 4)
        {
            _minX = minX;
            _minZ = minZ;
            _invSpanX = 1f / Mathf.Max(1f, maxX - minX);
            _invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);
            _grid = Mathf.Max(1, grid);
            _bakeReal = SceneryMeshBuilder.BakeSurfaces;
            _cells = new SceneryMeshBuilder[_grid * _grid];
            _leafCells = _bakeReal ? new LeafChunkAccumulator[_grid * _grid] : null;
        }

        static void CompactSubmesh(Vector3[] srcVerts, Vector3[] srcNorms, Color32[] srcCols, Vector4[] srcUvs,
                                   int[] subTris, out Vector3[] outVerts, out Vector3[] outNorms,
                                   out Color32[] outCols, out Vector4[] outUvs, out int[] outTris)
        {
            int srcCount = srcVerts.Length;
            var remap = new int[srcCount];
            for (int i = 0; i < srcCount; i++) remap[i] = -1;

            bool hasNorms = srcNorms != null && srcNorms.Length == srcCount;
            bool hasCols = srcCols != null && srcCols.Length == srcCount;
            bool hasUvs = srcUvs != null && srcUvs.Length == srcCount;

            int used = 0;
            for (int i = 0; i < subTris.Length; i++)
            {
                int idx = subTris[i];
                if (remap[idx] < 0) remap[idx] = used++;
            }

            outVerts = new Vector3[used];
            outNorms = hasNorms ? new Vector3[used] : null;
            outCols  = hasCols ? new Color32[used] : null;
            outUvs   = hasUvs ? new Vector4[used] : null;
            outTris  = new int[subTris.Length];

            for (int i = 0; i < srcCount; i++)
            {
                int dst = remap[i];
                if (dst < 0) continue;
                outVerts[dst] = srcVerts[i];
                if (hasNorms) outNorms[dst] = srcNorms[i];
                if (hasCols) outCols[dst] = srcCols[i];
                if (hasUvs) outUvs[dst] = srcUvs[i];
            }
            for (int i = 0; i < subTris.Length; i++)
                outTris[i] = remap[subTris[i]];
        }

        public void Add(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, float normalUpBias = 0.20f,
                        GroundFit fit = GroundFit.None, RealGround.HeightAt ground = null)
        {
            if (mesh == null) return;
            if (LightWorldHelper.IsLight)
            {
                if (LightWorldHelper.IsTreeMesh(mesh) && !LightWorldHelper.KeepTreeOnLight()) return;
                if (LightWorldHelper.IsMicroClutterMesh(mesh) && !LightWorldHelper.KeepClutterOnLight()) return;
            }
            UnpackedMesh data;
            if (!_cache.TryGetValue(mesh, out data))
            {
                if (!_bakeReal)
                {
                    data = new UnpackedMesh
                    {
                        Verts = mesh.vertices,
                        Norms = mesh.normals,
                        Colors = mesh.colors32,
                        Tris = mesh.triangles
                    };
                }
                else
                {
                    Vector3[] verts = mesh.vertices;
                    Vector3[] norms = mesh.normals;
                    Color32[] cols = mesh.colors32;
                    Vector4[] uvs = null;
                    if (verts != null && verts.Length > 0)
                    {
                        var uvList = new List<Vector4>(verts.Length);
                        mesh.GetUVs(0, uvList);
                        if (uvList.Count == verts.Length)
                            uvs = uvList.ToArray();
                    }

                    data = new UnpackedMesh();
                    if (verts != null && verts.Length > 0)
                    {
                        if (mesh.subMeshCount > 1)
                        {
                            int[] sub0 = mesh.GetTriangles(0);
                            if (sub0 != null && sub0.Length > 0)
                            {
                                CompactSubmesh(verts, norms, cols, uvs, sub0,
                                    out data.Verts, out data.Norms, out data.Colors, out data.Uvs, out data.Tris);
                            }

                            int[] sub1 = mesh.GetTriangles(1);
                            if (sub1 != null && sub1.Length > 0)
                            {
                                CompactSubmesh(verts, norms, cols, uvs, sub1,
                                    out data.LeafVerts, out data.LeafNorms, out data.LeafColors, out data.LeafUvs, out data.LeafTris);
                            }
                        }
                        else if (uvs != null && uvs.Length > 0 && uvs[0].z >= 99.5f)
                        {
                            data.LeafVerts = verts;
                            data.LeafNorms = norms;
                            data.LeafColors = cols;
                            data.LeafUvs = uvs;
                            data.LeafTris = mesh.triangles;
                        }
                        else
                        {
                            data.Verts = verts;
                            data.Norms = norms;
                            data.Colors = cols;
                            data.Uvs = uvs;
                            data.Tris = mesh.triangles;
                        }
                    }
                }
                _cache[mesh] = data;
            }

            bool hasSolid = data.Verts != null && data.Tris != null && data.Tris.Length > 0;
            bool hasLeaf = _bakeReal && data.LeafVerts != null && data.LeafTris != null && data.LeafTris.Length > 0;
            if (!hasSolid && !hasLeaf) return;

            int cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - _minX) * _invSpanX * _grid), 0, _grid - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - _minZ) * _invSpanZ * _grid), 0, _grid - 1);
            int cellIdx = cz * _grid + cx;

            Vector3[] pv = data.Verts, pn = data.Norms, leafVerts = data.LeafVerts;
            Vector4[] pu = data.Uvs;
            if (_bakeReal && fit != GroundFit.None)
            {
                if (hasSolid && data.Shape == null) data.Shape = RealGround.Describe(pv, pn, pu, data.Tris);
                if (hasLeaf && fit == GroundFit.Drape) leafVerts = RealGround.DrapeLeaves(leafVerts, pos, rot, scale, ground);
                RealGround.FitPiece(fit, data.Shape, ref pos, ref rot, scale, ref pv, ref pn, ref pu, ground);
            }

            if (hasSolid)
            {
                SceneryMeshBuilder b = _cells[cellIdx];
                if (b == null)
                {
                    b = new SceneryMeshBuilder();
                    _cells[cellIdx] = b;
                }
                if (_bakeReal)
                    b.AddTransformedMesh(pv, pn, data.Colors, data.Tris, pos, rot, scale, normalUpBias, pu);
                else
                    b.AddTransformedMesh(data.Verts, data.Norms, data.Colors, data.Tris, pos, rot, scale, normalUpBias);
            }

            if (hasLeaf)
            {
                LeafChunkAccumulator lb = _leafCells[cellIdx];
                if (lb == null)
                {
                    lb = new LeafChunkAccumulator();
                    _leafCells[cellIdx] = lb;
                }
                lb.AddTransformed(leafVerts, data.LeafNorms, data.LeafColors, data.LeafUvs, data.LeafTris, pos, rot, scale);
            }
        }

        public void Emit(string prefix, Transform parent, Material mat, bool castShadows)
        {
            Material leafMat = _bakeReal ? RealLook.Leaves() : null;
            for (int cz = 0; cz < _grid; cz++)
            {
                for (int cx = 0; cx < _grid; cx++)
                {
                    int cellIdx = cz * _grid + cx;
                    SceneryMeshBuilder b = _cells[cellIdx];
                    if (b != null && b.TriangleCount > 0)
                    {
                        string chunkName = prefix + "_" + cx + "_" + cz;
                        BiomePlaceUtil.PlaceSceneryMesh(chunkName, parent, b.ToMesh(chunkName), mat,
                            Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                    }

                    if (_leafCells != null)
                    {
                        LeafChunkAccumulator lb = _leafCells[cellIdx];
                        if (lb != null && lb.TriangleCount > 0)
                        {
                            string leafName = prefix + "_" + cx + "_" + cz + "_Leaves";
                            BiomePlaceUtil.PlaceSceneryMesh(leafName, parent, lb.ToMesh(leafName), leafMat,
                                Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                        }
                    }
                }
            }
        }
    }
}
