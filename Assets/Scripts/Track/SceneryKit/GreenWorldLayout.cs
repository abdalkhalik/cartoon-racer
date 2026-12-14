using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Shared deterministic spatial features for the four stylized green worlds (SunnyMeadow,
    /// Forest, Farm, Swamp) so <see cref="TrackTerrain"/> and <see cref="GreenWorldDecorator"/>
    /// agree on the exact positions of ponds, forest streams, swamp basins and crop parcels.
    /// Every water basin or stream strictly respects the road corridor and shortcuts so drivable
    /// surfaces are never disturbed.
    /// </summary>
    public static class GreenWorldLayout
    {
        public struct PondSite
        {
            public Vector3 Center;
            public float RadiusX;
            public float RadiusZ;
            public float YawRad;
            public float WaterY;
            public float BedDepth;
        }

        public struct StreamPath
        {
            public Vector3[] Points;
            public float HalfWidth;
            public float WaterY;
            public float BedDepth;
            public int BridgePointIndexA;
            public int BridgePointIndexB;
        }

        public struct MeadowLanePath
        {
            public Vector3[] Points;
            public float HalfWidth;
        }

        public const float MeadowPaddockCos = 0.9135f; // ~24 deg rotation for natural countryside fields
        public const float MeadowPaddockSin = 0.4067f;
        public const float MeadowPaddockW = 84f;
        public const float MeadowPaddockH = 68f;
        public const float SwampWaterOffsetBelowFlat = 0.24f;

        /// <summary>
        /// Deterministic layout seed shared by <see cref="TrackTerrain"/> and <see cref="GreenWorldDecorator"/>
        /// so carved water channels, forest clearings, meadow paddocks and prop scatter agree 1:1.
        /// </summary>
        public static int LayoutSeed(TrackDefinition def)
        {
            string name = def != null ? def.Name : null;
            TrackTheme theme = def != null ? def.Theme : TrackTheme.SunnyMeadow;
            return (name != null ? name.GetHashCode() : 17) ^ ((int)theme * 7919);
        }

        /// <summary>
        /// Evaluates a smooth elliptical pond factor in [0, 1] (1 inside core, 0 outside rim + feather).
        /// Uses mild organic perimeter wobble so ponds read as natural pools, never rigid ovals.
        /// </summary>
        public static float SamplePondFactor(PondSite pond, float x, float z, float rimFeather, int seed)
        {
            float dx = x - pond.Center.x;
            float dz = z - pond.Center.z;
            float c = Mathf.Cos(pond.YawRad);
            float s = Mathf.Sin(pond.YawRad);
            float lx = dx * c + dz * s;
            float lz = -dx * s + dz * c;

            float nx = lx / Mathf.Max(2f, pond.RadiusX);
            float nz = lz / Mathf.Max(2f, pond.RadiusZ);
            float r = Mathf.Sqrt(nx * nx + nz * nz);
            if (r > 1.75f) return 0f;

            float ang = Mathf.Atan2(nz, nx);
            float wobble = 0.10f * Mathf.Sin(ang * 3f + seed * 0.37f)
                         + 0.06f * Mathf.Cos(ang * 5f - seed * 0.19f);
            float effR = r / (1f + wobble);
            float outer = 1f + rimFeather / Mathf.Max(4f, Mathf.Min(pond.RadiusX, pond.RadiusZ));
            return 1f - SceneryNoise.SmoothStep(0.74f, outer, effR);
        }

        /// <summary>
        /// Selects 2 scenic duck pond sites for SunnyMeadow — both positioned prominently in clear
        /// infield/near-meadow basins so both chase views and the aerial overview read two rich ponds.
        /// </summary>
        public static List<PondSite> ComputeMeadowPonds(TrackField field, List<Vector3> centers, List<Vector3> rights)
        {
            var ponds = new List<PondSite>(2);
            if (field == null || centers == null || centers.Count < 16) return ponds;

            int n = centers.Count;
            float half = field.HalfWidth;

            // Determine which side (-1 or +1) faces the infield at the opening stretch.
            int probeWp = 24 % n;
            Vector3 toMid = field.TrackMid - centers[probeWp];
            toMid.y = 0f;
            int infieldSide = Vector3.Dot(rights[probeWp], toMid) >= 0f ? 1 : -1;

            // Pond 1: scenic meadow duck pond on the infield side of the opening stretch (wp 20..46).
            PondSite? p1 = FindClearPondNearWaypoint(field, centers, rights,
                startWp: 20 % n, endWp: 46 % n, preferredSide: infieldSide,
                minOff: 22f, maxOff: 46f, rx: 14.5f, rz: 10.5f, roadPad: half + 15f, seed: 311);
            if (!p1.HasValue)
            {
                p1 = FindClearPondNearWaypoint(field, centers, rights,
                    startWp: 18 % n, endWp: 52 % n, preferredSide: -infieldSide,
                    minOff: 22f, maxOff: 48f, rx: 13.5f, rz: 10.0f, roadPad: half + 14f, seed: 317);
            }
            if (p1.HasValue) ponds.Add(p1.Value);

            // Pond 2: second prominent pastoral duck pond on the opposite infield side so the aerial view shows both.
            int backProbe = (n * 58) / 100;
            Vector3 toMidBack = field.TrackMid - centers[backProbe];
            toMidBack.y = 0f;
            int backInfieldSide = Vector3.Dot(rights[backProbe], toMidBack) >= 0f ? 1 : -1;

            PondSite? p2 = FindClearPondNearWaypoint(field, centers, rights,
                startWp: (n * 50) / 100, endWp: (n * 76) / 100, preferredSide: backInfieldSide,
                minOff: 22f, maxOff: 52f, rx: 13.5f, rz: 10.0f, roadPad: half + 14.5f, seed: 523);
            if (p2.HasValue && !IsPondFarFromAll(ponds, p2.Value, 62f))
                p2 = null;

            // Explicit infield quadrant fallbacks guarantee a second pond in aerial view on every meadow track.
            if (!p2.HasValue)
            {
                float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
                float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
                Vector2[] infieldSlots =
                {
                    new Vector2(-0.34f,  0.22f),
                    new Vector2( 0.32f,  0.22f),
                    new Vector2(-0.30f, -0.18f),
                    new Vector2( 0.28f, -0.18f),
                    new Vector2( 0.00f,  0.24f)
                };
                for (int s = 0; s < infieldSlots.Length; s++)
                {
                    Vector3 cand = field.TrackMid + new Vector3(infieldSlots[s].x * halfSpanX, 0f, infieldSlots[s].y * halfSpanZ);
                    float rx = 13.0f;
                    float rz = 9.5f;
                    if (!field.IsClearOfRoad(cand, half + 20f) || !field.IsClearOfShortcut(cand, 20f)) continue;
                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);
                    var site = new PondSite
                    {
                        Center = new Vector3(cand.x, baseY - 0.10f, cand.z),
                        RadiusX = rx,
                        RadiusZ = rz,
                        YawRad = SceneryNoise.Hash(s, 541, 17) * Mathf.PI,
                        WaterY = baseY - 0.34f,
                        BedDepth = 1.15f
                    };
                    if (IsPondFarFromAll(ponds, site, 62f))
                    {
                        p2 = site;
                        break;
                    }
                }
            }

            if (!p2.HasValue)
            {
                PondSite? outerFallback = FindClearPondNearWaypoint(field, centers, rights,
                    startWp: (n * 42) / 100, endWp: (n * 72) / 100, preferredSide: -backInfieldSide,
                    minOff: 24f, maxOff: 50f, rx: 12.5f, rz: 9.2f, roadPad: half + 14f, seed: 557);
                if (outerFallback.HasValue && IsPondFarFromAll(ponds, outerFallback.Value, 54f))
                    p2 = outerFallback;
            }

            if (p2.HasValue) ponds.Add(p2.Value);
            return ponds;
        }

        static bool IsPondFarFromAll(List<PondSite> ponds, PondSite cand, float minCenterDist)
        {
            for (int i = 0; i < ponds.Count; i++)
            {
                float d = Vector2.Distance(
                    new Vector2(ponds[i].Center.x, ponds[i].Center.z),
                    new Vector2(cand.Center.x, cand.Center.z));
                if (d < minCenterDist) return false;
            }
            return true;
        }

        /// <summary>
        /// Computes a gentle S-curving rural country dirt lane winding across the SunnyMeadow infield,
        /// steering around duck ponds and staying strictly clear of the race track and shortcuts.
        /// </summary>
        public static MeadowLanePath ComputeMeadowCountryLane(TrackField field, List<Vector3> centers, List<Vector3> rights,
                                                              List<PondSite> ponds, int seed)
        {
            var lane = new MeadowLanePath { Points = new Vector3[0], HalfWidth = 3.0f };
            if (field == null || centers == null || centers.Count < 16) return lane;

            float half = field.HalfWidth;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            bool xMajor = spanX >= spanZ;
            Vector3 majorAxis = xMajor ? Vector3.right : Vector3.forward;
            Vector3 minorAxis = xMajor ? Vector3.forward : Vector3.right;
            float majorSpan = xMajor ? spanX : spanZ;
            float minorSpan = xMajor ? spanZ : spanX;

            const int samples = 22;
            var bestRun = new List<Vector3>(samples);
            var curRun = new List<Vector3>(samples);
            float phase = SceneryNoise.Hash(seed, 19, 31) * 1.4f + 0.35f;

            for (int i = 0; i < samples; i++)
            {
                float u = Mathf.Lerp(-0.74f, 0.74f, i / (float)(samples - 1));
                float bend = Mathf.Sin(u * Mathf.PI * 1.55f + phase) * minorSpan * 0.25f
                           + Mathf.Cos(u * Mathf.PI * 0.85f) * minorSpan * 0.08f;
                Vector3 pt = field.TrackMid + majorAxis * (u * majorSpan) + minorAxis * bend;

                // Gently steer around any duck pond so the lane curves gracefully past the water.
                if (ponds != null)
                {
                    for (int p = 0; p < ponds.Count; p++)
                    {
                        float rx = Mathf.Max(ponds[p].RadiusX, ponds[p].RadiusZ) + 7.5f;
                        Vector2 diff = new Vector2(pt.x - ponds[p].Center.x, pt.z - ponds[p].Center.z);
                        float d = diff.magnitude;
                        if (d < rx)
                        {
                            Vector2 push = d > 0.5f ? diff / d : new Vector2(minorAxis.x, minorAxis.z);
                            pt.x = ponds[p].Center.x + push.x * (rx + 1.5f);
                            pt.z = ponds[p].Center.z + push.y * (rx + 1.5f);
                        }
                    }
                }

                bool clear = field.IsClearOfRoad(pt, half + 11.5f) && field.IsClearOfShortcut(pt, 10.5f);
                if (clear)
                {
                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(pt.x, pt.z, out dist, out baseY, out nearWp);
                    pt.y = baseY - 0.10f;
                    curRun.Add(pt);
                    if (curRun.Count > bestRun.Count)
                    {
                        bestRun.Clear();
                        bestRun.AddRange(curRun);
                    }
                }
                else
                {
                    curRun.Clear();
                }
            }

            if (bestRun.Count < 4) return lane;

            // Two gentle Laplacian smoothing passes for natural country-lane curves.
            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = 1; i < bestRun.Count - 1; i++)
                {
                    Vector3 sm = (bestRun[i - 1] + bestRun[i] * 2f + bestRun[i + 1]) * 0.25f;
                    bool pondSafe = true;
                    if (ponds != null)
                    {
                        for (int p = 0; p < ponds.Count; p++)
                        {
                            float pr = Mathf.Max(ponds[p].RadiusX, ponds[p].RadiusZ) + 6.0f;
                            float dx = sm.x - ponds[p].Center.x;
                            float dz = sm.z - ponds[p].Center.z;
                            if (dx * dx + dz * dz < pr * pr) { pondSafe = false; break; }
                        }
                    }
                    if (pondSafe && field.IsClearOfRoad(sm, half + 11.0f) && field.IsClearOfShortcut(sm, 10.0f))
                        bestRun[i] = sm;
                }
            }

            lane.Points = bestRun.ToArray();
            lane.HalfWidth = 3.0f;
            return lane;
        }

        /// <summary>Returns XZ distance from (x, z) to the SunnyMeadow country lane polyline.</summary>
        public static float QueryLaneDistance(MeadowLanePath lane, float x, float z)
        {
            if (lane.Points == null || lane.Points.Length < 2) return 9999f;

            float bestD2 = float.MaxValue;
            var pts = lane.Points;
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
                if (d2 < bestD2) bestD2 = d2;
            }
            return Mathf.Sqrt(bestD2);
        }

        /// <summary>
        /// Evaluates SunnyMeadow's rotated pastoral paddock grid so terrain colouring and field
        /// hedgerows agree on exact meadow boundaries.
        /// </summary>
        public static void SampleMeadowPaddock(float x, float z, int seed, out int paddockId, out float edgeDistMeters)
        {
            float rx = x * MeadowPaddockCos - z * MeadowPaddockSin;
            float rz = x * MeadowPaddockSin + z * MeadowPaddockCos;

            float gx = rx / MeadowPaddockW;
            float gz = rz / MeadowPaddockH;
            int ix = Mathf.FloorToInt(gx);
            int iz = Mathf.FloorToInt(gz);
            float fx = gx - ix;
            float fz = gz - iz;

            float distX = Mathf.Min(fx, 1f - fx) * MeadowPaddockW;
            float distZ = Mathf.Min(fz, 1f - fz) * MeadowPaddockH;
            edgeDistMeters = Mathf.Min(distX, distZ);
            paddockId = Mathf.FloorToInt(SceneryNoise.Hash(ix * 19 + 5, iz * 37 + 11, seed + 307) * 8f);
        }

        /// <summary>
        /// Smooth deterministic sunlit wildflower-meadow mask [0, 1] (~28% of open meadow space).
        /// </summary>
        public static float SampleMeadowFlowerPatch(float x, float z, int seed)
        {
            float n = SceneryNoise.Fbm2D(x * 0.014f + 29.4f, z * 0.014f - 18.7f, 3, seed + 743);
            return SceneryNoise.SmoothStep(0.52f, 0.62f, n);
        }

        /// <summary>
        /// Organic woodland clearing mask [0, 1] for Forest: ~82% of the land stays under continuous
        /// mixed canopy (value near 0) while ~18% opens into sunlit glades (value near 1).
        /// </summary>
        public static float SampleForestClearing(float x, float z, int seed)
        {
            float wx = x * 0.012f + (SceneryNoise.Fbm2D(x * 0.007f, z * 0.007f, 2, seed + 419) - 0.5f) * 1.4f;
            float wz = z * 0.012f + (SceneryNoise.Fbm2D(x * 0.007f + 23.1f, z * 0.007f - 17.9f, 2, seed + 461) - 0.5f) * 1.4f;
            float n = SceneryNoise.Fbm2D(wx, wz, 3, seed + 509);
            return SceneryNoise.SmoothStep(0.56f, 0.66f, n);
        }

        static PondSite? FindClearPondNearWaypoint(TrackField field, List<Vector3> centers, List<Vector3> rights,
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
                    if (!field.IsClearOfRoad(cand, roadPad + maxR * 0.45f)) continue;
                    if (!field.IsClearOfShortcut(cand, 15f + maxR * 0.45f)) continue;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);

                    // Verify 4 rotated cardinal rim samples (including water tuck margin) stay clear of road corridor.
                    float yaw = SceneryNoise.Hash(wp, seed, 13) * Mathf.PI;
                    float cosY = Mathf.Cos(yaw);
                    float sinY = Mathf.Sin(yaw);
                    bool rimClear = true;
                    float crx = rx * 1.28f;
                    float crz = rz * 1.28f;
                    Vector2[] localRim =
                    {
                        new Vector2( crx, 0f), new Vector2(-crx, 0f),
                        new Vector2( 0f,  crz), new Vector2( 0f, -crz)
                    };
                    for (int r = 0; r < localRim.Length; r++)
                    {
                        float lx = localRim[r].x;
                        float lz = localRim[r].y;
                        Vector3 rp = cand + new Vector3(lx * cosY - lz * sinY, 0f, lx * sinY + lz * cosY);
                        if (!field.IsClearOfRoad(rp, half + 9.5f) || !field.IsClearOfShortcut(rp, 11f))
                        {
                            rimClear = false;
                            break;
                        }
                    }
                    if (!rimClear) continue;

                    return new PondSite
                    {
                        Center = new Vector3(cand.x, baseY - 0.10f, cand.z),
                        RadiusX = rx,
                        RadiusZ = rz,
                        YawRad = yaw,
                        WaterY = baseY - 0.34f,
                        BedDepth = 1.15f
                    };
                }
            }
            return null;
        }

        /// <summary>
        /// Computes 7-9 organic bayou lily-pad pond basins for Swamp (both infield and outer marshland),
        /// with a guaranteed hero pond visible near the opening stretch for chase shots.
        /// </summary>
        public static List<PondSite> ComputeSwampPonds(TrackField field, List<Vector3> centers, List<Vector3> rights, int seed)
        {
            var ponds = new List<PondSite>(10);
            if (field == null || centers == null || centers.Count < 16) return ponds;

            int n = centers.Count;
            float half = field.HalfWidth;

            // Hero swamp ponds staggered around the loop so chase views 1, 2, 3 and overview all catch glistening pools.
            int[] anchorWps = { 22 % n, 66 % n, 114 % n, (n * 42) / 100, (n * 62) / 100, (n * 82) / 100 };
            int[] anchorSides = { 1, -1, 1, -1, 1, -1 };

            for (int a = 0; a < anchorWps.Length; a++)
            {
                int wp = anchorWps[a];
                float rx = 12.0f + SceneryNoise.Hash(a, seed, 7) * 6.5f;
                float rz = 9.0f + SceneryNoise.Hash(a, seed, 19) * 5.0f;

                PondSite? found = FindClearPondNearWaypoint(field, centers, rights,
                    startWp: wp, endWp: (wp + 16) % n, preferredSide: anchorSides[a],
                    minOff: 18f, maxOff: 42f, rx: rx, rz: rz, roadPad: half + 12f, seed: seed + a * 41);
                if (!found.HasValue)
                {
                    found = FindClearPondNearWaypoint(field, centers, rights,
                        startWp: wp, endWp: (wp + 18) % n, preferredSide: -anchorSides[a],
                        minOff: 18f, maxOff: 44f, rx: rx * 0.9f, rz: rz * 0.9f, roadPad: half + 12f, seed: seed + a * 53);
                }
                if (found.HasValue && IsPondClearOfOthers(ponds, found.Value, 12f))
                {
                    var p = found.Value;
                    p.WaterY = p.Center.y - SwampWaterOffsetBelowFlat;
                    p.BedDepth = 1.05f;
                    ponds.Add(p);
                }
            }

            // 3 broad infield bayou pools so the central swamp basin gleams with lily-pad lagoons.
            Vector3 mid = field.TrackMid;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            Vector2[] infieldSlots =
            {
                new Vector2( 0.04f,  0.02f),
                new Vector2(-0.34f,  0.18f),
                new Vector2( 0.30f, -0.20f)
            };
            for (int i = 0; i < infieldSlots.Length; i++)
            {
                Vector3 cand = mid + new Vector3(infieldSlots[i].x * spanX * 0.72f, 0f, infieldSlots[i].y * spanZ * 0.72f);
                float rx = 16.0f + i * 2.0f;
                float rz = 12.5f + (i % 2) * 2.5f;
                if (!field.IsClearOfRoad(cand, half + 20f) || !field.IsClearOfShortcut(cand, 18f)) continue;

                float dist, baseY;
                int nearWp;
                field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);
                var site = new PondSite
                {
                    Center = new Vector3(cand.x, baseY - 0.10f, cand.z),
                    RadiusX = rx,
                    RadiusZ = rz,
                    YawRad = SceneryNoise.Hash(i, seed, 91) * Mathf.PI,
                    WaterY = (baseY - 0.10f) - SwampWaterOffsetBelowFlat,
                    BedDepth = 1.05f
                };
                if (IsPondClearOfOthers(ponds, site, 14f))
                    ponds.Add(site);
            }

            return ponds;
        }

        static bool IsPondClearOfOthers(List<PondSite> existing, PondSite cand, float gap)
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

        /// <summary>
        /// Computes a winding decorative woodland stream ribbon running through a clear glade inside
        /// the Forest infield/valley (guaranteed clear of the road and shortcut), with 2 marked bridge sites.
        /// </summary>
        public static StreamPath ComputeForestStream(TrackField field, List<Vector3> centers, List<Vector3> rights)
        {
            var path = new StreamPath { Points = new Vector3[0], HalfWidth = 4.2f, WaterY = -0.32f, BedDepth = 1.05f, BridgePointIndexA = -1, BridgePointIndexB = -1 };
            if (field == null || centers == null || centers.Count < 24) return path;

            int n = centers.Count;
            float half = field.HalfWidth;

            // Trace a smooth meandering stream parallel to the opening-to-mid infield glade (waypoints 14..78),
            // staying safely offset inside the hollow (~24-38 m from the road edge) so chase views 1 & 2 see it!
            var pts = new List<Vector3>(20);
            int startWp = 14 % n;
            int spanWps = Mathf.Min(76, n / 2);

            // Pick whichever side faces toward TrackMid (the hollow infield) at wp 24.
            int probeWp = (startWp + 12) % n;
            Vector3 toMid = field.TrackMid - centers[probeWp];
            toMid.y = 0f;
            int infieldSign = Vector3.Dot(rights[probeWp], toMid) >= 0f ? 1 : -1;

            float sumBaseY = 0f;
            int validCount = 0;

            for (int k = 0; k <= spanWps; k += 4)
            {
                int wp = (startWp + k) % n;
                float u = k / (float)Mathf.Max(1, spanWps);
                float meander = Mathf.Sin(u * Mathf.PI * 3.0f) * 7.0f;
                float off = 24f + meander;

                Vector3 cand = centers[wp] + rights[wp] * (infieldSign * (half + off));
                if (!field.IsClearOfRoad(cand, half + 15.5f) || !field.IsClearOfShortcut(cand, 13f))
                {
                    // Pull slightly further toward the infield centre if the road bends inward.
                    Vector3 pullDir = (field.TrackMid - centers[wp]);
                    pullDir.y = 0f;
                    if (pullDir.sqrMagnitude > 1f)
                    {
                        cand = centers[wp] + pullDir.normalized * (half + 28f);
                    }
                }

                if (!field.IsClearOfRoad(cand, half + 14.5f) || !field.IsClearOfShortcut(cand, 12f))
                    continue;

                // Keep stream segment continuous (avoid jumping wildly across the map).
                if (pts.Count > 0 && Vector3.Distance(pts[pts.Count - 1], cand) > 42f)
                    continue;

                float dist, baseY;
                int nearWp;
                field.QueryTrack(cand.x, cand.z, out dist, out baseY, out nearWp);
                cand.y = baseY - 0.10f;
                pts.Add(cand);
                sumBaseY += baseY;
                validCount++;
            }

            if (pts.Count < 4) return path;

            // Smooth internal points gently for natural S-bends.
            for (int iter = 0; iter < 2; iter++)
            {
                for (int i = 1; i < pts.Count - 1; i++)
                {
                    Vector3 sm = (pts[i - 1] + pts[i] * 2f + pts[i + 1]) * 0.25f;
                    if (field.IsClearOfRoad(sm, half + 14f) && field.IsClearOfShortcut(sm, 11.5f))
                        pts[i] = sm;
                }
            }

            float avgY = sumBaseY / Mathf.Max(1, validCount);
            path.Points = pts.ToArray();
            path.HalfWidth = 4.2f;
            path.WaterY = avgY - 0.34f;
            path.BedDepth = 1.05f;
            path.BridgePointIndexA = Mathf.Clamp(pts.Count / 4, 1, pts.Count - 2);
            path.BridgePointIndexB = Mathf.Clamp((pts.Count * 3) / 4, 1, pts.Count - 2);
            if (path.BridgePointIndexB == path.BridgePointIndexA) path.BridgePointIndexB = -1;
            return path;
        }

        /// <summary>
        /// Evaluates distance in XZ to the forest stream polyline, plus local stream bed elevation.
        /// </summary>
        public static float QueryStreamDistance(StreamPath stream, float x, float z, out float localSurfaceY)
        {
            localSurfaceY = stream.WaterY;
            if (stream.Points == null || stream.Points.Length < 2) return 9999f;

            float bestD2 = float.MaxValue;
            float bestY = stream.WaterY;
            var pts = stream.Points;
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

        /// <summary>
        /// Evaluates which Farm agricultural parcel a world (x, z) falls inside (tilted 54 m rural grid
        /// with grassy hedgerow border strips between fields), returning parcel kind (0..3), furrow stripe
        /// value [0, 1], and interior mask [0, 1] (0 on hedgerow border, 1 inside field).
        /// </summary>
        public static void SampleFarmField(float x, float z, int seed,
                                           out int cropKind, out float stripe, out float fieldMask)
        {
            // Rotate field grid by ~19 degrees so parcels feel organic against the track loop.
            const float cosA = 0.9455f;
            const float sinA = 0.3256f;
            float rx = x * cosA - z * sinA;
            float rz = x * sinA + z * cosA;

            const float cellW = 62f;
            const float cellH = 52f;
            float gx = rx / cellW;
            float gz = rz / cellH;
            int ix = Mathf.FloorToInt(gx);
            int iz = Mathf.FloorToInt(gz);
            float fx = gx - ix;
            float fz = gz - iz;

            // Keep an 8-10% grassy margin around each parcel border.
            float edgeDist = Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fz, 1f - fz));
            fieldMask = SceneryNoise.SmoothStep(0.05f, 0.14f, edgeDist);

            float h = SceneryNoise.Hash(ix * 17 + 3, iz * 31 + 7, seed + 211);
            // 0 = golden wheat rows, 1 = leafy green vegetable/corn rows, 2 = ploughed loam rows, 3 = lush mown hay
            cropKind = h < 0.30f ? 0 : (h < 0.60f ? 1 : (h < 0.78f ? 2 : 3));

            // Alternate row direction across adjacent fields (along X vs along Z) with ~10.5 m period
            // so furrows read crisply at 4.5 m terrain grid spacing with zero aliasing.
            bool alongX = ((ix + iz) & 1) == 0;
            float coord = alongX ? rz : rx;
            float phase = SceneryNoise.Hash(ix, iz, seed + 401) * 6.28f;
            float wave = Mathf.Sin(coord * 0.60f + phase) * 0.5f + 0.5f;
            stripe = SceneryNoise.SmoothStep(0.22f, 0.78f, wave);
        }

        /// <summary>
        /// Deterministic swamp water-channel and marsh-pool network in [0, 1].
        /// Combines sinuous braided water channels (~34%) with broad marsh pools (~15%) so roughly
        /// 44-48% of off-road marshland is dark reflective water threading between raised green islands.
        /// </summary>
        public static float SampleSwampWetness(float x, float z, int seed)
        {
            // 1. Winding braided bayou channels via domain-warped zero-crossing ridges.
            float warpX = x * 0.0135f + (SceneryNoise.Fbm2D(x * 0.0085f, z * 0.0085f, 2, seed + 107) - 0.5f) * 2.15f;
            float warpZ = z * 0.0135f + (SceneryNoise.Fbm2D(x * 0.0085f + 27.3f, z * 0.0085f - 14.9f, 2, seed + 163) - 0.5f) * 2.15f;
            float chanN = SceneryNoise.Fbm2D(warpX, warpZ, 3, seed + 229);
            float channel = 1f - SceneryNoise.SmoothStep(0.055f, 0.145f, Mathf.Abs(chanN * 2f - 1f));

            // 2. Broad organic marsh pools and lagoons linked into the channel maze.
            float pWarpX = x * 0.012f + (SceneryNoise.Fbm2D(x * 0.007f - 19.2f, z * 0.007f + 33.1f, 2, seed + 281) - 0.5f) * 1.6f;
            float pWarpZ = z * 0.012f + (SceneryNoise.Fbm2D(x * 0.007f + 11.7f, z * 0.007f - 29.5f, 2, seed + 313) - 0.5f) * 1.6f;
            float poolN = SceneryNoise.Fbm2D(pWarpX, pWarpZ, 3, seed + 353);
            float pool = 1f - SceneryNoise.SmoothStep(0.35f, 0.435f, poolN);

            return Mathf.Clamp01(Mathf.Max(channel, pool));
        }

        /// <summary>Alias for <see cref="SampleSwampWetness"/> used by terrain water painting.</summary>
        public static float SampleSwampWaterPatch(float x, float z, int seed)
        {
            return SampleSwampWetness(x, z, seed);
        }
    }
}
