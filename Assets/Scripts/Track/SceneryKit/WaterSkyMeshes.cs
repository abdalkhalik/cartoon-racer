using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    public struct WaterFoamSpot
    {
        public Vector2 Pos;
        public float FoamRadius;
        public float ShallowRadius;

        public WaterFoamSpot(float x, float z, float foamRadius, float shallowRadius)
        {
            Pos = new Vector2(x, z);
            FoamRadius = foamRadius;
            ShallowRadius = shallowRadius;
        }
    }

    /// <summary>
    /// Cached procedural vertex-coloured meshes for the four water levels (Candy Bay, Choco Rapids,
    /// Sugar Sprint, Thunder Bay) and two sky levels (Sky Meadow, Sky Factory).
    /// All scenery props share the single SceneryLit material (plus Glow for lights/gates/thrusters
    /// and CartoonRacer/Water for water surfaces). Strictly zero text, letters, numbers, flags or
    /// religious symbols. Never touches <see cref="UnityEngine.Random"/>.
    /// </summary>
    public static class WaterSkyMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Cache.Clear();
        }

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
                mesh.name = "WaterSky_" + key;
                Cache[key] = mesh;
            }
            return mesh;
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        // =====================================================================================
        //  PUBLIC ACCESSORS — WATER PROPS & COASTAL LANDMARKS
        // =====================================================================================

        public static Mesh ChannelBuoyBody(int variant, bool candyStyle) =>
            GetOrCreate((candyStyle ? "CandyBuoy_" : "SeaBuoy_") + Mod(variant, 2), () => BuildChannelBuoyBody(Mod(variant, 2), candyStyle));

        public static Mesh ChannelBuoyLight() =>
            GetOrCreate("BuoyLight", BuildChannelBuoyLight);

        public static Mesh LollipopPalm(int variant) =>
            GetOrCreate("LollipopPalm_" + Mod(variant, 4), () => BuildLollipopPalm(Mod(variant, 4)));

        public static Mesh CandyBeachHut(int variant) =>
            GetOrCreate("CandyBeachHut_" + Mod(variant, 3), () => BuildCandyBeachHut(Mod(variant, 3)));

        public static Mesh WaferPier(float length)
        {
            int rounded = Mathf.Clamp(Mathf.RoundToInt(length), 12, 42);
            return GetOrCreate("WaferPier_" + rounded, () => BuildWaferPierMesh(rounded));
        }

        public static Mesh CandyIslet(int variant) =>
            GetOrCreate("CandyIslet_" + Mod(variant, 3), () => BuildIsletBase(Mod(variant, 3), candyStyle: true));

        public static Mesh TemperateIslet(int variant) =>
            GetOrCreate("TempIslet_" + Mod(variant, 3), () => BuildIsletBase(Mod(variant, 3), candyStyle: false));

        public static Mesh TemperateHeadlandCliff(int variant, bool far)
        {
            bool useFar = far || LightWorldHelper.IsLight;
            return GetOrCreate((useFar ? "TempHeadlandFar_" : "TempHeadland_") + Mod(variant, 4),
                () => BuildTemperateHeadlandCliff(Mod(variant, 4), useFar));
        }

        public static Mesh CoastalPine(int variant) =>
            LightWorldHelper.IsLight
                ? FoliageMeshes.ForestFarTree(true, variant)
                : GetOrCreate("CoastalPine_" + Mod(variant, 3), () => BuildCoastalPine(Mod(variant, 3)));

        public static Mesh MooredBoat(int variant) =>
            GetOrCreate("MooredBoat_" + Mod(variant, 3), () => BuildMooredBoat(Mod(variant, 3)));

        public static Mesh HarbourCottage(int variant) =>
            GetOrCreate("HarbourCottage_" + Mod(variant, 2), () => BuildHarbourCottage(Mod(variant, 2)));

        public static Mesh RainShaft(int variant) =>
            GetOrCreate("RainShaft_" + Mod(variant, 3), () => BuildRainShaft(Mod(variant, 3)));

        // =====================================================================================
        //  PUBLIC ACCESSORS — CLOUDS & SKY LEVEL LANDMARKS
        // =====================================================================================

        public static Mesh CumulusCloud(int variant, bool towering, bool moody)
        {
            int v = Mod(variant, 4);
            string tag = (towering ? "TowerCloud_" : "Cumulus_") + (moody ? "Moody_" : "Sun_") + v;
            return GetOrCreate(tag, () => BuildCumulusCloud(v, towering, moody, industrial: false));
        }

        public static Mesh IndustrialCumulusCloud(int variant, bool towering)
        {
            int v = Mod(variant, 4);
            string tag = (towering ? "TowerCloudInd_" : "CumulusInd_") + v;
            return GetOrCreate(tag, () => BuildCumulusCloud(v, towering, moody: false, industrial: true));
        }

        public static Mesh CloudBankPuff(int variant, bool moody, bool industrial = false)
        {
            int v = Mod(variant, 3);
            string styleTag = moody ? "Moody_" : (industrial ? "Ind_" : "Sun_");
            return GetOrCreate("CloudBankPuff_" + styleTag + v, () => BuildCloudBankPuff(v, moody, industrial));
        }

        public static Mesh CloudWisp(int variant, bool industrial = false)
        {
            int v = Mod(variant, 2);
            return GetOrCreate((industrial ? "CloudWispInd_" : "CloudWispSun_") + v, () => BuildCloudWisp(v, industrial));
        }

        public static Mesh SkyRingGateBody(float halfWidth, int variant, bool factoryStyle)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            int v = Mod(variant, 2);
            return GetOrCreate((factoryStyle ? "SkyGateFact_" : "SkyGateMdw_") + hwKey + "_" + v,
                () => BuildSkyRingGate(halfWidth, v, factoryStyle, glowPass: false));
        }

        public static Mesh SkyRingGateGlow(float halfWidth, int variant, bool factoryStyle)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            int v = Mod(variant, 2);
            return GetOrCreate((factoryStyle ? "SkyGateFactGlow_" : "SkyGateMdwGlow_") + hwKey + "_" + v,
                () => BuildSkyRingGate(halfWidth, v, factoryStyle, glowPass: true));
        }

        public static Mesh FloatingIsland(int variant, bool withWaterfall, bool factoryStyle)
        {
            int v = Mod(variant, 3);
            string tag = (factoryStyle ? "FloatIslFact_" : "FloatIslMdw_") + (withWaterfall ? "WF_" : "Dry_") + v;
            return GetOrCreate(tag, () => BuildFloatingIsland(v, withWaterfall, factoryStyle));
        }

        public static Mesh HotAirBalloon(int variant) =>
            GetOrCreate("HotAirBalloon_" + Mod(variant, 4), () => BuildHotAirBalloon(Mod(variant, 4)));

        public static Mesh AirshipBody(int variant) =>
            GetOrCreate("AirshipBody_" + Mod(variant, 3), () => BuildAirship(Mod(variant, 3), glowPass: false));

        public static Mesh AirshipGlow(int variant) =>
            GetOrCreate("AirshipGlow_" + Mod(variant, 3), () => BuildAirship(Mod(variant, 3), glowPass: true));

        public static Mesh FloatingCargoPlatformBody(int variant) =>
            GetOrCreate("CargoPlatBody_" + Mod(variant, 3), () => BuildFloatingCargoPlatform(Mod(variant, 3), glowPass: false));

        public static Mesh FloatingCargoPlatformGlow(int variant) =>
            GetOrCreate("CargoPlatGlow_" + Mod(variant, 3), () => BuildFloatingCargoPlatform(Mod(variant, 3), glowPass: true));

        public static Mesh FloatingGantryBody(float halfWidth, int variant)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            return GetOrCreate("FloatGantryBody_" + hwKey + "_" + Mod(variant, 2),
                () => BuildFloatingGantry(halfWidth, Mod(variant, 2), glowPass: false));
        }

        public static Mesh FloatingGantryGlow(float halfWidth, int variant)
        {
            int hwKey = Mathf.RoundToInt(halfWidth * 10f);
            return GetOrCreate("FloatGantryGlow_" + hwKey + "_" + Mod(variant, 2),
                () => BuildFloatingGantry(halfWidth, Mod(variant, 2), glowPass: true));
        }

        // =====================================================================================
        //  1. WATER SURFACE MESHES (CartoonRacer/Water: R=depth, G=foam, B=waveAmp, A=chocoAccent)
        // =====================================================================================

        public static float SampleWaterHeight(List<Vector3> centers, float halfWidth, float minY, float x, float z, out float minDist)
        {
            int n = centers.Count;
            float bestD2 = float.MaxValue;
            int bestIdx = 0;
            // Stride-2 coarse search then refine neighbours for fast deterministic evaluation.
            for (int i = 0; i < n; i += 2)
            {
                float dx = x - centers[i].x;
                float dz = z - centers[i].z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; bestIdx = i; }
            }
            for (int off = -2; off <= 2; off++)
            {
                int idx = ((bestIdx + off) % n + n) % n;
                float dx = x - centers[idx].x;
                float dz = z - centers[idx].z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; bestIdx = idx; }
            }

            minDist = Mathf.Sqrt(bestD2);
            float trackY = centers[bestIdx].y;
            float farSeaY = minY - 0.14f;
            float t = SceneryNoise.SmoothStep(halfWidth + 10f, halfWidth + 125f, minDist);
            return Mathf.Lerp(trackY, farSeaY, t);
        }

        /// <summary>
        /// Subdivided closed racing water channel spanning cleanly between the clamped left/right
        /// wall polylines with an extra outer skirt tucked under the shores.
        /// Encodes depth (R), channel-edge foam (G), wave mask (B) and chocolate mouth accent (A).
        /// </summary>
        public static Mesh BuildWaterChannelMesh(Vector3[] lineL, Vector3[] lineR,
                                                 List<Vector3> centers, List<Vector3> rights,
                                                 bool isChocoRapids, Vector3 chocoMouthPos, float chocoMouthRadius)
        {
            int n = centers.Count;
            // 11 cross-section columns: outer-left tuck, left foam edge, left shallow, mid-left,
            // deep-left, deep-center, deep-right, mid-right, right shallow, right foam edge, outer-right tuck.
            const int cols = 11;
            float[] uCol     = { -0.11f, 0.00f, 0.07f, 0.18f, 0.34f, 0.50f, 0.66f, 0.82f, 0.93f, 1.00f, 1.11f };
            float[] depthCol = {  0.00f, 0.04f, 0.24f, 0.62f, 0.92f, 1.00f, 0.92f, 0.62f, 0.24f, 0.04f, 0.00f };
            float[] foamCol  = {  1.00f, 0.92f, 0.42f, 0.00f, 0.00f, 0.00f, 0.00f, 0.00f, 0.42f, 0.92f, 1.00f };
            float[] waveCol  = {  0.22f, 0.45f, 0.78f, 0.96f, 1.00f, 1.00f, 1.00f, 0.96f, 0.78f, 0.45f, 0.22f };

            int vertCount = n * cols;
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var colors = new Color[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new int[n * (cols - 1) * 6];

            float distAlong = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 pL = lineL[i];
                Vector3 pR = lineR[i];
                Vector3 outL = BiomePlaceUtil.OutwardDir(pL, centers[i], rights[i], -1);
                Vector3 outR = BiomePlaceUtil.OutwardDir(pR, centers[i], rights[i],  1);
                float baseY = centers[i].y + 0.02f;

                for (int c = 0; c < cols; c++)
                {
                    Vector3 pos;
                    if (c == 0)
                        pos = pL + outL * 2.8f;
                    else if (c == cols - 1)
                        pos = pR + outR * 2.8f;
                    else
                        pos = Vector3.Lerp(pL, pR, uCol[c]);

                    pos.y = (c == 0 || c == cols - 1) ? (baseY - 0.04f) : baseY;

                    float foam = foamCol[c];
                    float accent = 0f;
                    if (isChocoRapids && chocoMouthRadius > 1f)
                    {
                        float dMouth = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(chocoMouthPos.x, chocoMouthPos.z));
                        if (dMouth < chocoMouthRadius * 1.4f)
                        {
                            float swirl = 1f - SceneryNoise.SmoothStep(chocoMouthRadius * 0.25f, chocoMouthRadius * 1.35f, dMouth);
                            accent = swirl * 0.85f;
                            foam = Mathf.Clamp01(foam + swirl * (1f - swirl) * 2.2f);
                        }
                    }

                    int vi = i * cols + c;
                    verts[vi] = pos;
                    norms[vi] = Vector3.up;
                    uvs[vi] = new Vector2(c / (float)(cols - 1), distAlong * 0.1f);
                    colors[vi] = new Color(depthCol[c], foam, waveCol[c], accent);
                }

                distAlong += Vector3.Distance(centers[i], centers[(i + 1) % n]);
            }

            int ti = 0;
            for (int i = 0; i < n; i++)
            {
                int iNext = (i + 1) % n;
                int r0 = i * cols;
                int r1 = iNext * cols;
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r0 + c;
                    int b = r0 + c + 1;
                    int c2 = r1 + c;
                    int d = r1 + c + 1;
                    // Upward +Y winding: cross(c2-a (+fwd), b-a (+right)) = +Y!
                    tris[ti++] = a; tris[ti++] = c2; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c2; tris[ti++] = d;
                }
            }

            var mesh = new Mesh { name = "WaterChannel" };
            mesh.indexFormat = vertCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Open sea mesh covering the bay around the track and extending 880 m to the horizon,
        /// smoothly matching local water elevation near shores and ducking cleanly below the racing
        /// channel so there is zero z-fighting and zero horizon void.
        /// </summary>
        public static Mesh BuildOpenSeaMesh(List<Vector3> centers, float halfWidth, Vector3 trackMin, Vector3 trackMax,
                                            List<WaterFoamSpot> foamSpots,
                                            bool isChocoRapids, Vector3 chocoMouthPos, float chocoMouthRadius)
        {
            Vector3 mid = (trackMin + trackMax) * 0.5f;
            float innerHalfX = (trackMax.x - trackMin.x) * 0.5f + 165f;
            float innerHalfZ = (trackMax.z - trackMin.z) * 0.5f + 165f;
            float outerHalfX = innerHalfX + 760f;
            float outerHalfZ = innerHalfZ + 760f;
            float minY = trackMin.y;

            const int innerSegs = 68;
            int ivPerSide = innerSegs + 1;
            int innerVertCount = ivPerSide * ivPerSide;

            // Outer ocean ring (4 sides x 4 rings) connecting inner grid perimeter smoothly to 925 m horizon!
            const int outerRings = 4;
            int perimCount = innerSegs * 4;
            int outerVertCount = perimCount * (outerRings + 1);
            int totalVerts = innerVertCount + outerVertCount;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var colors = new Color[totalVerts];
            var uvs = new Vector2[totalVerts];

            int innerTriCount = innerSegs * innerSegs * 6;
            int outerTriCount = perimCount * outerRings * 6;
            var tris = new int[innerTriCount + outerTriCount];

            // ---- Inner high-resolution sea grid ----
            for (int iz = 0; iz < ivPerSide; iz++)
            {
                float vz = iz / (float)innerSegs;
                float z = Mathf.Lerp(mid.z - innerHalfZ, mid.z + innerHalfZ, vz);
                for (int ix = 0; ix < ivPerSide; ix++)
                {
                    float ux = ix / (float)innerSegs;
                    float x = Mathf.Lerp(mid.x - innerHalfX, mid.x + innerHalfX, ux);

                    float distTrack;
                    float waterY = SampleWaterHeight(centers, halfWidth, minY, x, z, out distTrack);

                    // Duck underneath the opaque racing channel so they never z-fight.
                    float duck = 1f - SceneryNoise.SmoothStep(halfWidth + 1.8f, halfWidth + 4.8f, distTrack);
                    float y = waterY - 0.04f - duck * 0.65f;

                    float depth = SceneryNoise.SmoothStep(halfWidth + 2.5f, halfWidth + 32f, distTrack);
                    float foam = 1f - SceneryNoise.SmoothStep(halfWidth + 1.5f, halfWidth + 7.5f, distTrack);
                    float waveMask = Mathf.Lerp(0.45f, 1.0f, depth);
                    float accent = 0f;

                    // Paint shallow turquoise halos and lapping foam rings around every islet, pier and cliff!
                    if (foamSpots != null)
                    {
                        for (int fi = 0; fi < foamSpots.Count; fi++)
                        {
                            WaterFoamSpot sp = foamSpots[fi];
                            float sdx = x - sp.Pos.x;
                            float sdz = z - sp.Pos.y;
                            float d2 = sdx * sdx + sdz * sdz;
                            float maxR = sp.ShallowRadius;
                            if (d2 >= maxR * maxR) continue;
                            float d = Mathf.Sqrt(d2);
                            float localDepth = SceneryNoise.SmoothStep(sp.FoamRadius * 0.72f, sp.ShallowRadius, d);
                            depth = Mathf.Min(depth, localDepth);
                            float localFoam = 1f - SceneryNoise.SmoothStep(sp.FoamRadius * 0.62f, sp.FoamRadius * 1.22f, d);
                            foam = Mathf.Max(foam, localFoam);
                        }
                    }

                    if (isChocoRapids && chocoMouthRadius > 1f)
                    {
                        float dMouth = Vector2.Distance(new Vector2(x, z), new Vector2(chocoMouthPos.x, chocoMouthPos.z));
                        if (dMouth < chocoMouthRadius * 1.5f)
                        {
                            float sw = 1f - SceneryNoise.SmoothStep(chocoMouthRadius * 0.25f, chocoMouthRadius * 1.45f, dMouth);
                            accent = sw * 0.90f;
                            foam = Mathf.Max(foam, sw * (1f - sw) * 2.1f);
                        }
                    }

                    int idx = iz * ivPerSide + ix;
                    verts[idx] = new Vector3(x, y, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(ux * 16f, vz * 16f);
                    colors[idx] = new Color(depth, foam, waveMask, accent);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < innerSegs; iz++)
            {
                int r0 = iz * ivPerSide;
                int r1 = r0 + ivPerSide;
                for (int ix = 0; ix < innerSegs; ix++)
                {
                    int p00 = r0 + ix;
                    int p10 = p00 + 1;
                    int p01 = r1 + ix;
                    int p11 = p01 + 1;
                    // +Y upward winding: Cross(p01-p00 (+Z), p11-p00 (+X+Z)) = +Y!
                    tris[ti++] = p00; tris[ti++] = p01; tris[ti++] = p11;
                    tris[ti++] = p00; tris[ti++] = p11; tris[ti++] = p10;
                }
            }

            // ---- Outer horizon ocean skirt (clockwise perimeter around inner grid) ----
            // Perimeter order: bottom (+X), right (+Z), top (-X), left (-Z) so moving outward keeps +Y normal cleanly!
            var perimBase = new Vector3[perimCount];
            var perimDir = new Vector2[perimCount];
            int pk = 0;
            for (int ix = 0; ix < innerSegs; ix++)
            {
                Vector3 v = verts[ix];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }
            for (int iz = 0; iz < innerSegs; iz++)
            {
                Vector3 v = verts[iz * ivPerSide + innerSegs];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }
            for (int ix = innerSegs; ix > 0; ix--)
            {
                Vector3 v = verts[innerSegs * ivPerSide + ix];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }
            for (int iz = innerSegs; iz > 0; iz--)
            {
                Vector3 v = verts[iz * ivPerSide];
                perimBase[pk] = v;
                perimDir[pk] = new Vector2((v.x - mid.x) / innerHalfX, (v.z - mid.z) / innerHalfZ);
                pk++;
            }

            float farSeaY = minY - 0.18f;
            float[] ringFracs = { 0f, 0.14f, 0.36f, 0.66f, 1.00f };
            for (int r = 0; r <= outerRings; r++)
            {
                float rf = ringFracs[r];
                for (int k = 0; k < perimCount; k++)
                {
                    int idx = innerVertCount + r * perimCount + k;
                    Vector3 bPt = perimBase[k];
                    float wx = Mathf.Lerp(bPt.x, mid.x + perimDir[k].x * outerHalfX, rf);
                    float wz = Mathf.Lerp(bPt.z, mid.z + perimDir[k].y * outerHalfZ, rf);
                    float wy = Mathf.Lerp(bPt.y, farSeaY, rf);
                    verts[idx] = new Vector3(wx, wy, wz);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(wx * 0.02f, wz * 0.02f);
                    colors[idx] = new Color(1.0f, 0.0f, Mathf.Lerp(1.0f, 0.35f, rf), 0f);
                }
            }

            for (int r = 0; r < outerRings; r++)
            {
                int row0 = innerVertCount + r * perimCount;
                int row1 = innerVertCount + (r + 1) * perimCount;
                for (int k = 0; k < perimCount; k++)
                {
                    int kNext = (k + 1) % perimCount;
                    int a = row0 + k;
                    int b = row0 + kNext;
                    int c = row1 + kNext;
                    int d = row1 + k;
                    // On bottom edge (z=-innerHalfZ), b-a = +X, d-a = -Z. Cross(+X, -Z) = +Y!
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var mesh = new Mesh { name = "OpenSea" };
            mesh.indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  2. WATER PROPS (Banded Buoys, Lollipop Palms, Candy Huts, Wafer Piers, Cliffs, Boats)
        // =====================================================================================

        static Mesh BuildChannelBuoyBody(int variant, bool candyStyle)
        {
            var b = new SceneryMeshBuilder();
            Color stripeA = candyStyle
                ? (variant == 0 ? new Color(0.95f, 0.22f, 0.42f) : new Color(0.16f, 0.80f, 0.68f))
                : (variant == 0 ? new Color(0.88f, 0.20f, 0.16f) : new Color(0.94f, 0.56f, 0.12f));
            Color stripeADark = Palette.Darker(stripeA, 0.32f);
            Color stripeWht   = new Color(0.94f, 0.95f, 0.96f);
            Color whtShd      = new Color(0.74f, 0.78f, 0.82f);
            Color rimDark     = candyStyle ? new Color(0.32f, 0.16f, 0.08f) : new Color(0.20f, 0.24f, 0.28f);
            Color cageCol     = candyStyle ? new Color(0.96f, 0.88f, 0.68f) : new Color(0.34f, 0.38f, 0.42f);

            const int segs = 8;
            // Submerged float skirt & thick waterline collar so the buoy sits solidly in waves.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.55f, 0f), new Vector3(0f, 0.24f, 0f), 0.78f, 0.86f, segs, rimDark, stripeADark, true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0.46f, 0f), 0.92f, 0.88f, segs, rimDark, stripeA, true, false);
            // Banded tapered maritime buoy body (3 bold horizontal bands).
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.45f, 0f), new Vector3(0f, 1.02f, 0f), 0.72f, 0.60f, segs, stripeADark, stripeA, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.02f, 0f), new Vector3(0f, 1.56f, 0f), 0.60f, 0.48f, segs, whtShd, stripeWht, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 1.56f, 0f), new Vector3(0f, 1.98f, 0f), 0.48f, 0.38f, segs, stripeADark, stripeA, true, false);

            // Tripod metal/wafer beacon lattice supporting the glowing top lantern.
            for (int leg = 0; leg < 3; leg++)
            {
                float a = leg * (Mathf.PI * 2f / 3f) + 0.3f;
                Vector3 bot = new Vector3(Mathf.Cos(a) * 0.30f, 1.92f, Mathf.Sin(a) * 0.30f);
                Vector3 top = new Vector3(Mathf.Cos(a) * 0.16f, 2.52f, Mathf.Sin(a) * 0.16f);
                GreenWorldMeshes.AddOrientedBeam(b, bot, top, 0.045f, 0.045f, rimDark, cageCol, Vector3.right);
            }
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.48f, 0f), new Vector3(0f, 2.62f, 0f), 0.25f, 0.23f, 6, rimDark, cageCol, true, true);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.98f, 0f), new Vector3(0f, 3.12f, 0f), 0.22f, 0.06f, 6, stripeADark, stripeA, true, false);

            return b.ToMesh((candyStyle ? "CandyBuoy_" : "SeaBuoy_") + variant);
        }

        static Mesh BuildChannelBuoyLight()
        {
            var b = new SceneryMeshBuilder();
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.60f, 0f), new Vector3(0f, 3.00f, 0f), 0.18f, 0.16f, 6, Color.white, Color.white, true, true);
            return b.ToMesh("BuoyLight");
        }

        static Mesh BuildLollipopPalm(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 91100 + variant * 283;
            var rng = new System.Random(seed);

            // Candy-striped curving palm trunk (wafer caramel + pastel icing rings) + vibrant candy palm fronds!
            Color barkA = variant % 2 == 0 ? new Color(0.86f, 0.64f, 0.36f) : new Color(0.96f, 0.88f, 0.78f);
            Color barkB = variant == 0
                ? new Color(0.95f, 0.38f, 0.56f)
                : (variant == 1 ? new Color(0.24f, 0.82f, 0.72f) : (variant == 2 ? new Color(0.96f, 0.68f, 0.22f) : new Color(0.70f, 0.48f, 0.92f)));
            Color frondBase = variant == 0
                ? new Color(0.18f, 0.78f, 0.62f) // mint palm fronds
                : (variant == 1 ? new Color(0.94f, 0.36f, 0.58f) // strawberry pink fronds
                : (variant == 2 ? new Color(0.28f, 0.76f, 0.38f) // lime candy fronds
                : new Color(0.24f, 0.72f, 0.94f))); // blueberry aqua fronds
            Color frondTip  = Palette.Lighter(frondBase, 0.22f);
            Color frondDark = Palette.Darker(frondBase, 0.28f);
            Color dropCol   = variant % 2 == 0 ? new Color(0.98f, 0.82f, 0.20f) : new Color(0.96f, 0.30f, 0.48f);

            float height = SceneryNoise.Range(rng, 7.6f, 10.4f);
            float leanX  = SceneryNoise.Range(rng, 1.3f, 2.5f) * (variant % 2 == 0 ? 1f : -1f);
            float leanZ  = SceneryNoise.Range(rng, -0.9f, 0.9f);
            const int rings = 9;
            Vector3 crownPos = Vector3.zero;

            for (int r = 0; r < rings; r++)
            {
                float u0 = r / (float)rings;
                float u1 = (r + 1) / (float)rings;
                Vector3 p0 = new Vector3(leanX * u0 * u0, Mathf.Lerp(-0.65f, height, u0), leanZ * u0 * u0);
                Vector3 p1 = new Vector3(leanX * u1 * u1, Mathf.Lerp(-0.65f, height, u1), leanZ * u1 * u1);
                float rad0 = Mathf.Lerp(0.42f, 0.21f, u0);
                float rad1 = Mathf.Lerp(0.42f, 0.21f, u1);
                Color ringCol = (r & 1) == 0 ? barkA : barkB;
                FoliageMeshes.AddSmoothCylinder(b, p0, p1, rad0 * 0.94f, rad1 * 1.06f, 6, Palette.Darker(ringCol, 0.20f), ringCol, r == rings - 1, false);
                crownPos = p1;
            }

            // Three glossy rounded candy-drop coconuts tucked beneath the fronds (60 tris).
            for (int c = 0; c < 3; c++)
            {
                float a = c * 2.094f + variant * 0.5f;
                Vector3 cp = crownPos + new Vector3(Mathf.Cos(a) * 0.44f, -0.34f, Mathf.Sin(a) * 0.44f);
                FoliageMeshes.AddSmoothBerryOrNut(b, cp, new Vector3(0.28f, 0.30f, 0.28f),
                    Palette.Darker(dropCol, 0.28f), dropCol, Palette.Lighter(dropCol, 0.20f), sway01: 0.14f);
            }

            // 10 lush smooth 5-segment arching candy palm fronds (400 tris -> 574 tris total <= 900)!
            const int frondCount = 10;
            Vector3 crownCenter = crownPos + Vector3.up * 0.35f;
            for (int f = 0; f < frondCount; f++)
            {
                float az = (f / (float)frondCount) * (Mathf.PI * 2f) + variant * 0.35f + SceneryNoise.Range(rng, -0.14f, 0.14f);
                bool upper = (f & 1) == 0;
                float len = upper ? SceneryNoise.Range(rng, 2.85f, 3.55f) : SceneryNoise.Range(rng, 3.35f, 4.15f);
                float lift = upper ? 1.48f : 0.85f;
                float drop = upper ? -0.22f : -1.28f;
                FoliageMeshes.AddSmoothPalmFrond(b, crownPos + Vector3.up * (upper ? 0.18f : 0.04f), az,
                    len, lift, drop, upper ? 0.78f : 0.88f, segs: 5, baseSway: 0.15f, tipSway: 0.88f,
                    frondBase, frondTip, frondDark, crownCenter);
            }

            return b.ToMesh("LollipopPalm_" + variant);
        }

        static Mesh BuildCandyBeachHut(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color waferDark = new Color(0.56f, 0.34f, 0.16f);
            Color waferMid  = new Color(0.86f, 0.64f, 0.34f);
            Color waferSun  = new Color(0.95f, 0.78f, 0.48f);
            Color wallCol = variant == 0
                ? new Color(0.98f, 0.88f, 0.90f) // strawberry milk pastel
                : (variant == 1 ? new Color(0.76f, 0.95f, 0.89f) : new Color(0.99f, 0.95f, 0.76f)); // mint or lemon cream
            Color wallShd = Palette.Darker(wallCol, 0.20f);
            Color stripeA = variant == 0
                ? new Color(0.95f, 0.28f, 0.48f)
                : (variant == 1 ? new Color(0.18f, 0.78f, 0.72f) : new Color(0.96f, 0.56f, 0.16f));
            Color stripeB = new Color(0.98f, 0.97f, 0.94f);
            Color doorCol = new Color(0.32f, 0.16f, 0.09f);

            const float deckY = 1.65f;
            const float hw = 2.35f;
            const float hd = 2.25f;
            const float porchZ = 1.35f;

            // 6 wafer-biscuit pilings plunging -2.6 m so huts stand cleanly on sloped pastel beaches or shallow water.
            float[] sxList = { -hw + 0.25f, hw - 0.25f };
            float[] szList = { -hd + 0.25f, 0.20f, hd + porchZ - 0.22f };
            for (int ix = 0; ix < sxList.Length; ix++)
            {
                for (int iz = 0; iz < szList.Length; iz++)
                {
                    FoliageMeshes.AddCylinder(b, new Vector3(sxList[ix], -2.60f, szList[iz]),
                        new Vector3(sxList[ix], deckY, szList[iz]), 0.17f, 0.14f, 5, waferDark, waferMid, false, false);
                }
            }

            // Crispy wafer porch deck + front wooden steps.
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.18f, hw + 0.18f, deckY - 0.22f, deckY, -hd - 0.16f, hd + porchZ,
                waferDark, waferMid, waferSun, includeBottom: true);
            for (int st = 0; st < 3; st++)
            {
                float sy = deckY - (st + 1) * 0.44f;
                float sz = hd + porchZ + 0.15f + st * 0.42f;
                GreenWorldMeshes.AddAxisBox(b, -0.75f, 0.75f, sy - 0.08f, sy + 0.06f, sz - 0.16f, sz + 0.16f, waferDark, waferMid, waferSun);
            }
            // Candy-striped porch posts.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw - 0.14f);
                FoliageMeshes.AddCylinder(b, new Vector3(px, deckY, hd + porchZ - 0.18f),
                    new Vector3(px, deckY + 2.38f, hd + porchZ - 0.18f), 0.11f, 0.10f, 5, stripeA, stripeB, true, false);
            }

            // Pastel clapboard hut body + chocolate door + cheerful window trim.
            float wallTop = deckY + 2.55f;
            float peakY = wallTop + 2.15f;
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.22f, hw - 0.22f, deckY, wallTop, -hd + 0.18f, hd - 0.12f, wallShd, wallCol, wallCol);
            GreenWorldMeshes.AddAxisBox(b, -0.58f, 0.58f, deckY, deckY + 2.02f, hd - 0.12f, hd + 0.05f, doorCol, doorCol, stripeA);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float wx = sx * (hw - 0.20f);
                GreenWorldMeshes.AddAxisBox(b, sx > 0 ? wx - 0.04f : wx - 0.14f, sx > 0 ? wx + 0.14f : wx + 0.04f,
                    deckY + 0.90f, deckY + 1.85f, -0.60f, 0.60f, Palette.Darker(stripeA, 0.20f), stripeA, stripeB);
            }

            // Front & back gable triangles.
            b.AddFlatTriangle(new Vector3( hw - 0.22f, wallTop,  hd - 0.12f), new Vector3(0f, peakY,  hd - 0.12f), new Vector3(-hw + 0.22f, wallTop,  hd - 0.12f), wallShd, wallCol, wallShd);
            b.AddFlatTriangle(new Vector3(-hw + 0.22f, wallTop, -hd + 0.18f), new Vector3(0f, peakY, -hd + 0.18f), new Vector3( hw - 0.22f, wallTop, -hd + 0.18f), wallShd, wallCol, wallShd);

            // Bold candy-striped gabled beach roof overhanging the porch!
            float eaveX = hw + 0.64f;
            float eaveY = wallTop - 0.36f;
            float z0 = -hd - 0.45f;
            float z1 = hd + porchZ + 0.42f;
            const int stripes = 6;
            for (int s = 0; s < stripes; s++)
            {
                float sz0 = Mathf.Lerp(z0, z1, s / (float)stripes);
                float sz1 = Mathf.Lerp(z0, z1, (s + 1) / (float)stripes);
                Color rc = (s & 1) == 0 ? stripeA : stripeB;
                Color rcShd = Palette.Darker(rc, 0.24f);

                Vector3 l0 = new Vector3(-eaveX, eaveY, sz0);
                Vector3 l1 = new Vector3(-eaveX, eaveY, sz1);
                Vector3 p0 = new Vector3(0f, peakY + 0.18f, sz0);
                Vector3 p1 = new Vector3(0f, peakY + 0.18f, sz1);
                Vector3 r0 = new Vector3( eaveX, eaveY, sz0);
                Vector3 r1 = new Vector3( eaveX, eaveY, sz1);

                b.AddFlatQuad(l0, l1, p1, p0, rcShd, rcShd, rc, rc);
                b.AddFlatQuad(p0, p1, r1, r0, rc, rc, rcShd, rcShd);
                b.AddFlatQuad(l0 - Vector3.up * 0.18f, p0 - Vector3.up * 0.18f, p1 - Vector3.up * 0.18f, l1 - Vector3.up * 0.18f, rcShd, rcShd, rcShd, rcShd);
                b.AddFlatQuad(p0 - Vector3.up * 0.18f, r0 - Vector3.up * 0.18f, r1 - Vector3.up * 0.18f, p1 - Vector3.up * 0.18f, rcShd, rcShd, rcShd, rcShd);
            }
            GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, peakY + 0.20f, z0), new Vector3(0f, peakY + 0.20f, z1), 0.14f, 0.14f, waferDark, stripeB, Vector3.up);

            return b.ToMesh("CandyBeachHut_" + variant);
        }

        static Mesh BuildWaferPierMesh(float length)
        {
            var b = new SceneryMeshBuilder();
            Color chocDark  = new Color(0.26f, 0.13f, 0.06f);
            Color waferMid  = new Color(0.88f, 0.66f, 0.34f);
            Color waferSun  = new Color(0.96f, 0.81f, 0.48f);
            Color candyRed  = new Color(0.95f, 0.24f, 0.42f);
            Color icingWht  = new Color(0.98f, 0.96f, 0.92f);
            Color taffyRope = new Color(0.32f, 0.84f, 0.78f);

            const float hw = 2.55f;
            float clampedLen = Mathf.Clamp(length, 12f, 42f);

            // Chocolate-cream girder beams underneath the wafer deck.
            GreenWorldMeshes.AddAxisBox(b, -hw + 0.25f, -hw + 0.52f, -0.34f, -0.02f, -2.0f, clampedLen, chocDark, chocDark, chocDark);
            GreenWorldMeshes.AddAxisBox(b,  hw - 0.52f,  hw - 0.25f, -0.34f, -0.02f, -2.0f, clampedLen, chocDark, chocDark, chocDark);

            // Crispy golden wafer planks along the pier.
            const float plankStep = 1.25f;
            int plankCount = Mathf.CeilToInt((clampedLen + 2.0f) / plankStep);
            for (int p = 0; p < plankCount; p++)
            {
                float z0 = -2.0f + p * plankStep;
                float z1 = Mathf.Min(clampedLen, z0 + plankStep * 0.90f);
                Color pc = (p & 1) == 0 ? waferSun : waferMid;
                GreenWorldMeshes.AddAxisBox(b, -hw, hw, -0.04f, 0.14f, z0, z1, chocDark, pc, Palette.Lighter(pc, 0.08f));
            }

            // Chocolate pilings plunged -4.4 m into the seabed + candy-striped bollards & taffy ropes!
            const float pileStep = 4.6f;
            int pileRows = Mathf.FloorToInt(clampedLen / pileStep);
            for (int r = 0; r <= pileRows; r++)
            {
                float pz = r * pileStep;
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (hw - 0.20f);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, -4.40f, pz), new Vector3(px, 0.25f, pz),
                        0.24f, 0.20f, 6, chocDark, waferMid, false, false);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, 0.24f, pz), new Vector3(px, 0.68f, pz),
                        0.19f, 0.19f, 6, candyRed, candyRed, false, false);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, 0.68f, pz), new Vector3(px, 1.08f, pz),
                        0.19f, 0.17f, 6, icingWht, icingWht, true, false);

                    if (r < pileRows)
                    {
                        float nextZ = (r + 1) * pileStep;
                        float midZ = (pz + nextZ) * 0.5f;
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 0.88f, pz), new Vector3(px, 0.66f, midZ), 0.045f, 0.045f, Palette.Darker(taffyRope, 0.25f), taffyRope, Vector3.up);
                        GreenWorldMeshes.AddOrientedBeam(b, new Vector3(px, 0.66f, midZ), new Vector3(px, 0.88f, nextZ), 0.045f, 0.045f, Palette.Darker(taffyRope, 0.25f), taffyRope, Vector3.up);
                    }
                }
            }

            // Wide wafer T-head pier platform at the seaward tip.
            GreenWorldMeshes.AddAxisBox(b, -hw - 1.7f, hw + 1.7f, -0.10f, 0.16f, clampedLen - 2.6f, clampedLen + 3.4f, chocDark, waferMid, waferSun);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                FoliageMeshes.AddCylinder(b, new Vector3(sx * (hw + 1.3f), -4.40f, clampedLen + 3.0f),
                    new Vector3(sx * (hw + 1.3f), 1.15f, clampedLen + 3.0f), 0.24f, 0.20f, 6, chocDark, candyRed, true, false);
            }

            return b.ToMesh("WaferPier_" + Mathf.RoundToInt(clampedLen));
        }

        static Mesh BuildIsletBase(int variant, bool candyStyle)
        {
            var b = new SceneryMeshBuilder();
            int seed = (candyStyle ? 92100 : 92600) + variant * 313;

            Color wetBase, midCol, topCol;
            if (candyStyle)
            {
                wetBase = new Color(0.76f, 0.58f, 0.36f); // wet caramel sand
                midCol  = new Color(0.95f, 0.84f, 0.66f); // pastel biscuit beach sand
                topCol  = variant == 0
                    ? new Color(0.98f, 0.78f, 0.86f) // strawberry frosting crest
                    : (variant == 1 ? new Color(0.74f, 0.94f, 0.84f) : new Color(0.99f, 0.92f, 0.70f)); // mint or cream crest
            }
            else
            {
                wetBase = new Color(0.18f, 0.22f, 0.24f); // wet coastal tide granite
                midCol  = new Color(0.42f, 0.44f, 0.43f); // grey sea rock
                topCol  = variant == 1 ? new Color(0.32f, 0.52f, 0.28f) : new Color(0.40f, 0.58f, 0.30f); // temperate turf cap
            }

            const int segs = 10;
            float rx = variant == 0 ? 5.6f : (variant == 1 ? 6.8f : 4.8f);
            float rz = variant == 0 ? 4.8f : (variant == 1 ? 5.2f : 5.4f);
            float h  = variant == 0 ? 2.4f : (variant == 1 ? 3.2f : 2.1f);

            float[] yFrac  = { -1.35f, -0.08f, 0.45f, 0.88f, 1.00f };
            float[] rScale = {  1.45f,  1.18f, 0.96f, 0.76f, 0.58f };
            Color[] stripBot = { wetBase, wetBase, midCol, topCol };
            Color[] stripTop = { wetBase, midCol,  topCol, Palette.Lighter(topCol, 0.10f) };

            int ringCount = yFrac.Length;
            int strips = ringCount - 1;
            var ringVerts = new Vector3[ringCount * segs];
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];

            for (int r = 0; r < ringCount; r++)
            {
                float y = yFrac[r] * h;
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.4f;
                    float lobe = 0.84f + 0.22f * Mathf.Sin(a * 3f + variant) + 0.14f * SceneryNoise.Hash(j * 7 + r * 13, seed, 5);
                    ringVerts[r * segs + j] = new Vector3(
                        Mathf.Cos(a) * rx * rScale[r] * lobe,
                        y,
                        Mathf.Sin(a) * rz * rScale[r] * lobe);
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
                capTop: true, capCenter: new Vector3(0f, h * 1.12f, 0f),
                capCenterCol: Palette.Lighter(topCol, 0.12f), capEdgeCol: topCol, creaseCos: 0.72f);

            return b.ToMesh((candyStyle ? "CandyIslet_" : "TempIslet_") + variant);
        }

        static Mesh BuildTemperateHeadlandCliff(int variant, bool far)
        {
            var b = new SceneryMeshBuilder();
            int seed = 93100 + variant * 419 + (far ? 800 : 0);

            // Rugged dark slate coastal sea cliff crowned with lush temperate emerald-olive headland turf!
            Color tideWet   = new Color(0.16f, 0.20f, 0.22f);
            Color rockDark  = new Color(0.30f, 0.33f, 0.35f);
            Color rockMid   = new Color(0.44f, 0.46f, 0.47f);
            Color rockBand  = new Color(0.56f, 0.56f, 0.53f);
            Color turfEdge  = new Color(0.28f, 0.46f, 0.24f);
            Color turfMid   = new Color(0.36f, 0.56f, 0.28f);
            Color turfSun   = new Color(0.46f, 0.65f, 0.34f);

            int segs = far ? 9 : 13;
            float rx = variant == 0 ? 12.5f : (variant == 1 ? 15.0f : (variant == 2 ? 11.0f : 13.8f));
            float rz = variant == 0 ? 8.2f  : (variant == 1 ? 9.5f  : (variant == 2 ? 7.6f  : 8.8f));
            float height = variant == 0 ? 12.8f : (variant == 1 ? 16.5f : (variant == 2 ? 10.4f : 14.5f));

            var poly = new Vector2[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.32f;
                float lobe = 1.0f + 0.18f * Mathf.Sin(a * 3f + variant) + 0.10f * Mathf.Cos(a * 5f - variant);
                lobe *= 0.90f + 0.20f * SceneryNoise.Hash(j, seed, 11);
                poly[j] = new Vector2(Mathf.Cos(a) * rx * lobe, Mathf.Sin(a) * rz * lobe);
            }

            float[] yFrac   = { -0.32f, 0.04f, 0.28f, 0.55f, 0.78f, 0.91f, 1.00f };
            float[] rScale  = {  1.52f, 1.24f, 1.05f, 0.96f, 0.92f, 0.86f, 0.72f };
            Color[] stripBot = { tideWet, rockDark, rockMid,  rockDark, rockBand, turfEdge };
            Color[] stripTop = { rockDark, rockMid, rockBand, rockMid,  turfEdge, turfMid  };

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
                    float jr = 0.92f + 0.16f * SceneryNoise.Hash(r * 17 + j, seed, 23);
                    float yJit = r >= ringCount - 2 ? (SceneryNoise.Hash(j, seed, 37) - 0.5f) * 1.1f : 0f;
                    ringVerts[r * segs + j] = new Vector3(poly[j].x * rScale[r] * jr, y + yJit, poly[j].y * rScale[r] * jr);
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
                capTop: true, capCenter: new Vector3(0f, height + 2.2f, 0f),
                capCenterCol: turfSun, capEdgeCol: turfMid, creaseCos: 0.70f);

            // Lower rocky cliff shoulder terrace on near cliffs for dramatic coastal silhouette.
            if (!far)
            {
                Vector3 shOff = new Vector3((variant % 2 == 0 ? 1f : -1f) * rx * 0.58f, -1.8f, rz * 0.26f);
                FoliageMeshes.AddOrganicCanopyLobe(b, shOff + Vector3.up * (height * 0.28f),
                    new Vector3(rx * 0.48f, height * 0.34f, rz * 0.54f),
                    segs: 8, rings: 2, noiseAmp: 0.18f, seed: seed + 173,
                    minY: -2.5f, maxY: height * 0.65f, tideWet, rockMid, turfMid);
            }

            return b.ToMesh((far ? "TempHeadlandFar_" : "TempHeadland_") + variant);
        }

        static Mesh BuildCoastalPine(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 94100 + variant * 211;
            Color barkDark = new Color(0.24f, 0.17f, 0.12f);
            Color barkMid  = new Color(0.40f, 0.30f, 0.22f);
            Color leafDark = new Color(0.11f, 0.25f, 0.16f);
            Color leafMid  = new Color(0.18f, 0.38f, 0.22f);
            Color leafSun  = new Color(0.29f, 0.52f, 0.29f);

            float h = variant == 0 ? 9.5f : (variant == 1 ? 11.4f : 8.2f);
            float leanX = variant == 1 ? 0.85f : (variant == 2 ? -0.65f : 0.45f);
            float leanZ = variant == 0 ? 0.32f : -0.28f;

            // Smooth curved wind-swept coastal pine trunk + 2 angled branches (68 tris, alpha = 1).
            var trunkPts = new[]
            {
                new Vector3(0f, -0.50f, 0f),
                new Vector3(leanX * 0.22f, h * 0.26f, leanZ * 0.22f),
                new Vector3(leanX * 0.62f, h * 0.54f, leanZ * 0.62f),
                new Vector3(leanX, h * 0.80f, leanZ)
            };
            var trunkRads = new[] { 0.46f, 0.34f, 0.24f, 0.13f };
            FoliageMeshes.AddSmoothTaperedLimb(b, trunkPts, trunkRads, segs: 6, barkMid, barkDark, seed,
                shadeTopUnderCanopy: true, capTip: false);

            Vector3 fork = trunkPts[2];
            FoliageMeshes.AddSmoothTaperedLimb(b,
                new[] { fork, fork + new Vector3(leanX * 0.55f + 0.85f, h * 0.12f, 0.45f), fork + new Vector3(leanX * 0.85f + 1.55f, h * 0.18f, 0.72f) },
                new[] { 0.18f, 0.12f, 0.06f }, segs: 4, barkMid, barkDark, seed + 41, shadeTopUnderCanopy: true, capTip: false);
            FoliageMeshes.AddSmoothTaperedLimb(b,
                new[] { fork + Vector3.up * 0.45f, fork + new Vector3(-0.75f, h * 0.16f, -0.55f), fork + new Vector3(-1.35f, h * 0.24f, -0.88f) },
                new[] { 0.16f, 0.11f, 0.05f }, segs: 4, barkMid, barkDark, seed + 79, shadeTopUnderCanopy: true, capTip: false);

            // 7 varied-size smooth wind-sculpted umbrella pine bough clusters (7 x 80 = 560 tris -> 628 tris total <= 900)!
            Vector3 crownCenter = new Vector3(leanX * 0.82f, h * 0.72f, leanZ * 0.75f);
            Vector3 crownRadii = new Vector3(3.8f, h * 0.36f, 3.6f);
            float minY = h * 0.36f;
            float maxY = h * 1.06f;

            Vector3[] offsets =
            {
                new Vector3(leanX * 0.92f, h * 0.88f, leanZ * 0.82f),                         // high sunlit crown umbrella
                new Vector3(leanX * 0.98f + 1.65f, h * 0.72f, leanZ * 0.65f + 0.85f),         // wind-pushed outer bough
                new Vector3(leanX * 0.62f - 1.55f, h * 0.76f, leanZ * 0.60f - 0.95f),         // counter-shoulder bough
                new Vector3(leanX * 0.78f + 0.45f, h * 0.66f, leanZ * 0.85f - 1.55f),         // mid back-side cushion
                new Vector3(leanX * 0.72f - 0.55f, h * 0.62f, leanZ * 0.75f + 1.48f),         // mid front-side cushion
                new Vector3(leanX * 0.50f + 1.40f, h * 0.48f, leanZ * 0.45f - 0.45f),         // low coastal wind-swept skirt
                new Vector3(leanX * 0.88f - 0.35f, h * 0.96f, leanZ * 0.80f + 0.30f)          // top sunlit crest puff
            };
            Vector3[] rads =
            {
                new Vector3(2.45f, 1.15f, 2.30f),
                new Vector3(1.95f, 0.92f, 1.82f),
                new Vector3(1.78f, 0.88f, 1.72f),
                new Vector3(1.65f, 0.84f, 1.58f),
                new Vector3(1.58f, 0.82f, 1.52f),
                new Vector3(1.82f, 0.78f, 1.68f),
                new Vector3(1.32f, 0.72f, 1.28f)
            };

            for (int k = 0; k < offsets.Length; k++)
            {
                FoliageMeshes.AddSmoothCrownLobe(b, offsets[k], rads[k],
                    highDetail: true, scallopAmp: 0.16f, seed: seed + k * 53,
                    crownCenter, crownRadii, minY, maxY,
                    swayMinY: h * 0.34f, swayMaxY: maxY, maxSwayWeight: 0.82f,
                    leafDark, leafMid, leafSun);
            }

            return b.ToMesh("CoastalPine_" + variant);
        }

        static Mesh BuildMooredBoat(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Crafted wooden harbour trawler / coastal fishing boat / mast skiff — ZERO flags, ZERO letters/numbers!
            Color hullBot = variant == 0
                ? new Color(0.16f, 0.28f, 0.42f) // navy hull
                : (variant == 1 ? new Color(0.72f, 0.20f, 0.18f) : new Color(0.18f, 0.42f, 0.34f)); // harbour red or forest green
            Color hullTop = new Color(0.92f, 0.91f, 0.86f);
            Color deckCol = new Color(0.68f, 0.54f, 0.36f);
            Color deckDk  = new Color(0.42f, 0.31f, 0.19f);
            Color cabinCol = new Color(0.90f, 0.90f, 0.87f);
            Color roofCol  = variant == 1 ? new Color(0.22f, 0.34f, 0.46f) : new Color(0.74f, 0.26f, 0.20f);
            Color windowDk = new Color(0.14f, 0.19f, 0.24f);
            Color mastCol  = new Color(0.56f, 0.44f, 0.28f);

            float halfL = variant == 0 ? 4.4f : (variant == 1 ? 3.8f : 3.2f);
            float halfW = variant == 0 ? 1.55f : 1.32f;

            // Tapered hull body box + pointed prow wedge.
            GreenWorldMeshes.AddAxisBox(b, -halfW, halfW, -0.55f, 0.15f, -halfL * 0.85f, halfL * 0.42f, Palette.Darker(hullBot, 0.28f), hullBot, deckDk, includeBottom: false);
            GreenWorldMeshes.AddAxisBox(b, -halfW * 1.04f, halfW * 1.04f, 0.14f, 0.68f, -halfL * 0.86f, halfL * 0.42f, hullBot, hullTop, deckCol);

            // Pointed bow prow (verified outward port/starboard/top winding).
            Vector3 bowBot = new Vector3(0f, -0.45f, halfL * 1.12f);
            Vector3 bowTop = new Vector3(0f,  0.82f, halfL * 1.18f);
            Vector3 lBot   = new Vector3(-halfW, -0.50f, halfL * 0.42f);
            Vector3 rBot   = new Vector3( halfW, -0.50f, halfL * 0.42f);
            Vector3 lTop   = new Vector3(-halfW * 1.04f, 0.68f, halfL * 0.42f);
            Vector3 rTop   = new Vector3( halfW * 1.04f, 0.68f, halfL * 0.42f);
            b.AddFlatQuad(lBot, bowBot, bowTop, lTop, hullBot, hullBot, hullTop, hullTop);
            b.AddFlatQuad(bowBot, rBot, rTop, bowTop, hullBot, hullBot, hullTop, hullTop);
            b.AddFlatTriangle(lTop, bowTop, rTop, deckCol, deckCol, deckCol);

            // Wooden wheelhouse cabin on trawler variants (0 and 1); plain timber mast & boom on variant 2 (zero flags!).
            if (variant < 2)
            {
                float cw = halfW * 0.68f;
                GreenWorldMeshes.AddAxisBox(b, -cw, cw, 0.65f, 2.25f, -halfL * 0.35f, halfL * 0.28f, Palette.Darker(cabinCol, 0.22f), cabinCol, cabinCol);
                GreenWorldMeshes.AddAxisBox(b, -cw * 1.08f, cw * 1.08f, 2.20f, 2.46f, -halfL * 0.42f, halfL * 0.35f, Palette.Darker(roofCol, 0.25f), roofCol, roofCol);
                // Dark wheelhouse bridge windows.
                GreenWorldMeshes.AddAxisBox(b, -cw * 0.82f, cw * 0.82f, 1.48f, 1.98f, halfL * 0.24f, halfL * 0.31f, windowDk, windowDk, windowDk);
                // Plain radio/derrick mast (no pennant/flag!).
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.40f, -0.25f), new Vector3(0f, 4.45f, -0.35f), 0.08f, 0.05f, 5, deckDk, mastCol, true, false);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(-0.75f, 3.65f, -0.32f), new Vector3(0.75f, 3.65f, -0.32f), 0.04f, 0.04f, deckDk, mastCol, Vector3.up);
            }
            else
            {
                // Coastal sailboat hull with plain bare mast & boom + furled canvas roll (zero flags!).
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.65f, 0.20f), new Vector3(0f, 5.45f, 0.20f), 0.09f, 0.055f, 6, deckDk, mastCol, true, false);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(0f, 1.55f, 0.20f), new Vector3(0f, 1.62f, -halfL * 0.78f), 0.07f, 0.07f, deckDk, hullTop, Vector3.up);
            }

            return b.ToMesh("MooredBoat_" + variant);
        }

        static Mesh BuildHarbourCottage(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color stoneBase = new Color(0.36f, 0.38f, 0.40f);
            Color wallCol   = variant == 0 ? new Color(0.86f, 0.85f, 0.80f) : new Color(0.68f, 0.72f, 0.74f);
            Color wallShd   = Palette.Darker(wallCol, 0.24f);
            Color slateDk   = new Color(0.20f, 0.24f, 0.30f);
            Color slateMid  = new Color(0.32f, 0.37f, 0.44f);
            Color trimCol   = variant == 0 ? new Color(0.18f, 0.34f, 0.48f) : new Color(0.64f, 0.22f, 0.18f);
            Color winWarm   = new Color(0.92f, 0.78f, 0.44f); // cozy lit cottage window tint

            float hw = variant == 0 ? 3.6f : 4.2f;
            float hd = variant == 0 ? 2.8f : 3.1f;
            float wallH = 3.4f;
            float peakH = 5.9f;

            // Stone seawall foundation sunk -2.2 m into coastal headland rock.
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.25f, hw + 0.25f, -2.20f, 0.55f, -hd - 0.25f, hd + 0.25f, Palette.Darker(stoneBase, 0.28f), stoneBase, stoneBase);
            GreenWorldMeshes.AddAxisBox(b, -hw, hw, 0.50f, wallH, -hd, hd, wallShd, wallCol, wallCol);

            // Front door & cozy glowing warm-tinted window shutters.
            GreenWorldMeshes.AddAxisBox(b, -0.58f, 0.58f, 0.50f, 2.45f, hd - 0.05f, hd + 0.12f, Palette.Darker(trimCol, 0.25f), trimCol, trimCol);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float wx = sx * (hw * 0.58f);
                GreenWorldMeshes.AddAxisBox(b, wx - 0.52f, wx + 0.52f, 1.40f, 2.38f, hd - 0.04f, hd + 0.10f, trimCol, winWarm, winWarm);
            }

            // Steep coastal slate gable roof + stone chimney.
            b.AddFlatTriangle(new Vector3( hw, wallH,  hd), new Vector3(0f, peakH,  hd), new Vector3(-hw, wallH,  hd), wallShd, wallCol, wallShd);
            b.AddFlatTriangle(new Vector3(-hw, wallH, -hd), new Vector3(0f, peakH, -hd), new Vector3( hw, wallH, -hd), wallShd, wallCol, wallShd);

            float eaveX = hw + 0.55f;
            float eaveY = wallH - 0.34f;
            float z0 = -hd - 0.45f;
            float z1 =  hd + 0.45f;
            b.AddFlatQuad(new Vector3(-eaveX, eaveY, z0), new Vector3(-eaveX, eaveY, z1), new Vector3(0f, peakH + 0.15f, z1), new Vector3(0f, peakH + 0.15f, z0), slateDk, slateDk, slateMid, slateMid);
            b.AddFlatQuad(new Vector3(0f, peakH + 0.15f, z0), new Vector3(0f, peakH + 0.15f, z1), new Vector3(eaveX, eaveY, z1), new Vector3(eaveX, eaveY, z0), slateMid, slateMid, slateDk, slateDk);

            // Stone chimney stack.
            GreenWorldMeshes.AddAxisBox(b, hw * 0.42f, hw * 0.42f + 0.95f, wallH + 0.4f, peakH + 1.15f, -0.45f, 0.45f, Palette.Darker(stoneBase, 0.24f), stoneBase, wallCol);

            return b.ToMesh("HarbourCottage_" + variant);
        }

        static Mesh BuildRainShaft(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95100 + variant * 137;
            // Distant slender angled misty rain streaks falling from heavy storm-cloud undersides into far coastal mist.
            // Coloured to sit naturally in Thunder Bay's moody fog (zero lightning, shared SceneryLit!).
            Color topCol = new Color(0.46f, 0.53f, 0.61f);
            Color midCol = new Color(0.54f, 0.61f, 0.68f);
            Color botCol = new Color(0.50f, 0.58f, 0.66f);

            const int ribbons = 7;
            for (int r = 0; r < ribbons; r++)
            {
                float ox = (r - (ribbons - 1) * 0.5f) * 5.2f + (SceneryNoise.Hash(r, seed, 3) - 0.5f) * 3.0f;
                float oz = (SceneryNoise.Hash(r, seed, 7) - 0.5f) * 14f;
                float dropH = 52f + SceneryNoise.Hash(r, seed, 11) * 18f;
                float slantX = 6.5f + variant * 1.4f;
                float w = 0.42f + SceneryNoise.Hash(r, seed, 17) * 0.35f;

                Vector3 tL = new Vector3(ox - w, 0f, oz);
                Vector3 tR = new Vector3(ox + w, 0f, oz);
                Vector3 bL = new Vector3(ox + slantX - w * 1.2f, -dropH, oz);
                Vector3 bR = new Vector3(ox + slantX + w * 1.2f, -dropH, oz);

                // Two crossed thin vertical strips so the distant rain shaft reads from any azimuth.
                b.AddFlatQuad(bL, tL, tR, bR, botCol, topCol, topCol, botCol, normalUpBias: 0.75f);
                b.AddFlatQuad(bR, tR, tL, bL, botCol, topCol, topCol, botCol, normalUpBias: 0.75f);

                Vector3 tF = new Vector3(ox, 0f, oz - w);
                Vector3 tB = new Vector3(ox, 0f, oz + w);
                Vector3 bF = new Vector3(ox + slantX, -dropH, oz - w * 1.2f);
                Vector3 bB = new Vector3(ox + slantX, -dropH, oz + w * 1.2f);
                b.AddFlatQuad(bF, tF, tB, bB, midCol, topCol, topCol, midCol, normalUpBias: 0.75f);
                b.AddFlatQuad(bB, tB, tF, bF, midCol, topCol, topCol, midCol, normalUpBias: 0.75f);
            }

            return b.ToMesh("RainShaft_" + variant);
        }

        // =====================================================================================
        //  3. SMOOTH PUFFY CUMULUS CLOUDS & BILLOWING CLOUD-DECK FLIGHT LANE
        // =====================================================================================

        sealed class SmoothMeshBuilder
        {
            readonly List<Vector3> _verts = new List<Vector3>(1024);
            readonly List<Vector3> _norms = new List<Vector3>(1024);
            readonly List<Color> _cols = new List<Color>(1024);
            readonly List<Vector2> _uvs = new List<Vector2>(1024);
            readonly List<int> _tris = new List<int>(2048);

            public void AddSmoothIndexed(Vector3[] verts, Vector3[] norms, Color[] cols, Vector2[] uvs, int[] tris)
            {
                int vBase = _verts.Count;
                for (int i = 0; i < verts.Length; i++)
                {
                    _verts.Add(verts[i]);
                    _norms.Add(norms[i]);
                    _cols.Add(cols[i]);
                    _uvs.Add(uvs[i]);
                }
                for (int i = 0; i < tris.Length; i++)
                    _tris.Add(vBase + tris[i]);
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName };
                mesh.indexFormat = _verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.vertices = _verts.ToArray();
                mesh.normals = _norms.ToArray();
                mesh.colors = _cols.ToArray();
                mesh.uv = _uvs.ToArray();
                mesh.triangles = _tris.ToArray();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        struct CloudPalette
        {
            public Color BaseCol;
            public Color MidCol;
            public Color CrownCol;
            public Color WarmRimCol;
            public float RimStrength;
        }

        // Cloud meshes bake their warm sun-side rim along local +Z/+Y; WaterSkyDecorator aligns cloud yaw toward the world sun.
        static readonly Vector3 CloudLocalSunDir = new Vector3(0f, 0.56f, 0.828f).normalized;

        static CloudPalette GetCloudPalette(bool moody, bool industrial)
        {
            if (moody)
            {
                // Thunder Bay storm clouds: brooding slate-grey flat bases rising to lighter silver-grey tops.
                return new CloudPalette
                {
                    BaseCol     = new Color(0.26f, 0.32f, 0.41f),
                    MidCol      = new Color(0.47f, 0.54f, 0.63f),
                    CrownCol    = new Color(0.76f, 0.81f, 0.87f),
                    WarmRimCol  = new Color(0.88f, 0.91f, 0.95f),
                    RimStrength = 0.40f
                };
            }
            if (industrial)
            {
                // Sky Factory accent clouds: soft cool slate-blue bases, bright silver-white crowns, gentle warm rim.
                return new CloudPalette
                {
                    BaseCol     = new Color(0.47f, 0.56f, 0.69f),
                    MidCol      = new Color(0.75f, 0.81f, 0.89f),
                    CrownCol    = new Color(0.92f, 0.95f, 0.98f),
                    WarmRimCol  = new Color(0.99f, 0.94f, 0.84f),
                    RimStrength = 0.55f
                };
            }
            // Sunlit sky cumulus: soft powder blue-grey bases, bright white crowns, warm creamy rim on the sun side.
            return new CloudPalette
            {
                BaseCol     = new Color(0.54f, 0.65f, 0.80f),
                MidCol      = new Color(0.81f, 0.87f, 0.94f),
                CrownCol    = new Color(0.95f, 0.97f, 0.99f),
                WarmRimCol  = new Color(1.00f, 0.95f, 0.83f),
                RimStrength = 0.66f
            };
        }

        static float SampleCloudBump(Vector3 dir, float bumpAmp, int seed)
        {
            float n = SceneryNoise.Fbm3D(dir.x * 1.15f + 2.3f, dir.y * 1.15f - 1.7f, dir.z * 1.15f + 4.1f, 2, seed);
            float wave = Mathf.Sin(dir.x * 2.3f + seed * 0.17f) * Mathf.Cos(dir.z * 2.1f - seed * 0.13f);
            return 1f + ((n - 0.5f) * 1.70f + wave * 0.14f) * bumpAmp;
        }

        static Vector3 EvaluateCloudLobeVertex(Vector3 center, Vector3 radii, Vector3 dir,
                                               float bumpAmp, int seed, float flatBaseY, float flatBand)
        {
            float disp = SampleCloudBump(dir, bumpAmp, seed);
            float yCompress = dir.y < 0f ? Mathf.Lerp(1f, 0.68f, -dir.y) : 1f;
            Vector3 p = center + new Vector3(
                dir.x * radii.x * disp,
                dir.y * radii.y * disp * yCompress,
                dir.z * radii.z * disp);

            // C1-smooth monotonic soft-floor clamp flattens cloud bottoms cleanly without hard creases or inverted tris.
            float yRef = flatBaseY + flatBand;
            if (p.y < yRef)
            {
                float below = yRef - p.y;
                p.y = yRef - flatBand * (below / (flatBand + 0.95f * below));
            }
            return p;
        }

        /// <summary>
        /// Dedicated smooth puffy cloud lobe builder: ellipsoid with at least 14 segments and 8 rings,
        /// smooth shared area-weighted normals, gentle low-frequency organic bumps, flattened base,
        /// and height + sun-side warm rim vertex colouring.
        /// </summary>
        static void AddSmoothCloudLobe(SmoothMeshBuilder b, Vector3 center, Vector3 radii,
                                       int segs, int rings, float bumpAmp, int seed,
                                       float flatBaseY, float flatBand, float minY, float maxY,
                                       Vector3 cloudCenter, Vector3 cloudExtent, CloudPalette pal)
        {
            int sCount = Mathf.Max(14, segs);
            int rCount = Mathf.Max(8, rings);
            int totalVerts = rCount * sCount + 2;
            int botIdx = 0;
            int topIdx = totalVerts - 1;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var cols  = new Color[totalVerts];
            var uvs   = new Vector2[totalVerts];

            verts[botIdx] = EvaluateCloudLobeVertex(center, radii, Vector3.down, bumpAmp, seed, flatBaseY, flatBand);
            uvs[botIdx]   = new Vector2(0.5f, 0f);

            for (int r = 0; r < rCount; r++)
            {
                float vFrac = (r + 1) / (float)(rCount + 1);
                float elev = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, vFrac);
                float ce = Mathf.Cos(elev);
                float se = Mathf.Sin(elev);

                for (int j = 0; j < sCount; j++)
                {
                    float az = (j / (float)sCount) * (Mathf.PI * 2f);
                    Vector3 dir = new Vector3(Mathf.Cos(az) * ce, se, Mathf.Sin(az) * ce);
                    int vIdx = 1 + r * sCount + j;
                    verts[vIdx] = EvaluateCloudLobeVertex(center, radii, dir, bumpAmp, seed, flatBaseY, flatBand);
                    uvs[vIdx]   = new Vector2(j / (float)sCount, vFrac);
                }
            }

            verts[topIdx] = EvaluateCloudLobeVertex(center, radii, Vector3.up, bumpAmp, seed, flatBaseY, flatBand);
            uvs[topIdx]   = new Vector2(0.5f, 1f);

            var tris = new int[2 * rCount * sCount * 3];
            int ti = 0;

            // Bottom cap (-Y outward)
            for (int j = 0; j < sCount; j++)
            {
                int jNext = (j + 1) % sCount;
                tris[ti++] = botIdx;
                tris[ti++] = 1 + j;
                tris[ti++] = 1 + jNext;
            }

            // Middle latitude strips (verified radial outward)
            for (int r = 0; r < rCount - 1; r++)
            {
                int row0 = 1 + r * sCount;
                int row1 = 1 + (r + 1) * sCount;
                for (int j = 0; j < sCount; j++)
                {
                    int jNext = (j + 1) % sCount;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;
                    tris[ti++] = p00; tris[ti++] = p10; tris[ti++] = p11;
                    tris[ti++] = p00; tris[ti++] = p11; tris[ti++] = p01;
                }
            }

            // Top cap (+Y outward)
            int lastRow = 1 + (rCount - 1) * sCount;
            for (int j = 0; j < sCount; j++)
            {
                int jNext = (j + 1) % sCount;
                tris[ti++] = topIdx;
                tris[ti++] = lastRow + jNext;
                tris[ti++] = lastRow + j;
            }

            // Smooth shared area-weighted vertex normals across the entire lobe.
            for (int k = 0; k < tris.Length; k += 3)
            {
                int i0 = tris[k];
                int i1 = tris[k + 1];
                int i2 = tris[k + 2];
                Vector3 faceN = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += faceN;
                norms[i1] += faceN;
                norms[i2] += faceN;
            }

            float ySpan = Mathf.Max(0.5f, maxY - minY);
            float invEx = 1f / Mathf.Max(0.5f, cloudExtent.x);
            float invEy = 1f / Mathf.Max(0.5f, cloudExtent.y);
            float invEz = 1f / Mathf.Max(0.5f, cloudExtent.z);

            for (int vi = 0; vi < totalVerts; vi++)
            {
                Vector3 p = verts[vi];
                Vector3 geomN = norms[vi].sqrMagnitude > 1e-8f ? norms[vi].normalized : Vector3.up;
                Vector3 rel = p - cloudCenter;
                Vector3 hullN = new Vector3(rel.x * invEx, rel.y * invEy, rel.z * invEz);
                if (hullN.sqrMagnitude > 1e-8f)
                    hullN.Normalize();
                else
                    hullN = geomN;

                // Blend gently with the cohesive cloud-envelope normal so overlapping lobes read as one soft volume.
                Vector3 smoothN = Vector3.Lerp(geomN, hullN, 0.24f).normalized;
                norms[vi] = smoothN;

                float hNorm = Mathf.Clamp01((p.y - minY) / ySpan);
                float upFactor = Mathf.Clamp01(smoothN.y * 0.50f + 0.50f);
                float shadeT = Mathf.Clamp01(hNorm * 0.62f + upFactor * 0.38f);
                if (smoothN.y < -0.15f)
                    shadeT *= Mathf.Lerp(1f, 0.42f, Mathf.Clamp01((-smoothN.y - 0.15f) / 0.65f));

                Color col = shadeT < 0.48f
                    ? Color.Lerp(pal.BaseCol, pal.MidCol, shadeT / 0.48f)
                    : Color.Lerp(pal.MidCol, pal.CrownCol, (shadeT - 0.48f) / 0.52f);

                // Warm rim on the sun-facing upper flank & crown.
                float sunAlign = Mathf.Clamp01(Vector3.Dot(smoothN, CloudLocalSunDir));
                float sunPosBias = Mathf.Clamp01((Vector3.Dot(rel, CloudLocalSunDir) * invEz) * 0.45f + 0.55f);
                float rimMask = Mathf.Pow(sunAlign, 1.35f) * SceneryNoise.SmoothStep(0.28f, 0.88f, hNorm) * sunPosBias;
                col = Color.Lerp(col, pal.WarmRimCol, Mathf.Clamp01(rimMask * pal.RimStrength));

                // Soft cool shadow enrichment on the anti-sun underside flank.
                float backShadow = Mathf.Clamp01(-Vector3.Dot(smoothN, CloudLocalSunDir)) * (1f - hNorm * 0.55f);
                col = Color.Lerp(col, pal.BaseCol, backShadow * 0.24f);

                cols[vi] = col;
            }

            b.AddSmoothIndexed(verts, norms, cols, uvs, tris);
        }

        static Mesh BuildCumulusCloud(int variant, bool towering, bool moody, bool industrial)
        {
            var b = new SmoothMeshBuilder();
            int seed = 96100 + variant * 353 + (towering ? 1200 : 0) + (moody ? 2500 : 0) + (industrial ? 3900 : 0);
            var rng = new System.Random(seed);
            CloudPalette pal = GetCloudPalette(moody, industrial);

            if (!towering)
            {
                // 4 larger overlapping smooth lobes with a flattened cumulus base (~960 tris total).
                float flatBaseY = -1.05f;
                float flatBand  = 1.65f;
                float minY      = -1.05f;
                float maxY      = 4.65f;
                Vector3 cloudCenter = new Vector3(0f, 1.15f, 0f);
                Vector3 cloudExtent = new Vector3(6.2f, 3.2f, 4.6f);

                float crownShiftX = variant == 0 ? -0.75f : (variant == 1 ? 0.85f : (variant == 2 ? -0.25f : 1.05f));
                float crownShiftZ = (variant & 1) == 0 ? 0.35f : -0.35f;

                // Broad flattened base pillow.
                AddSmoothCloudLobe(b, new Vector3(0f, -0.05f, 0f),
                    new Vector3(5.3f + SceneryNoise.Range(rng, -0.3f, 0.4f), 2.05f, 3.9f + SceneryNoise.Range(rng, -0.2f, 0.3f)),
                    segs: 16, rings: 8, bumpAmp: 0.085f, seed: seed + 11,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Lofty central-offset crown puff.
                AddSmoothCloudLobe(b, new Vector3(crownShiftX, SceneryNoise.Range(rng, 1.75f, 2.20f), crownShiftZ),
                    new Vector3(SceneryNoise.Range(rng, 3.2f, 3.7f), SceneryNoise.Range(rng, 2.35f, 2.75f), SceneryNoise.Range(rng, 2.85f, 3.30f)),
                    segs: 16, rings: 8, bumpAmp: 0.095f, seed: seed + 47,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Left billowing shoulder puff.
                AddSmoothCloudLobe(b, new Vector3(SceneryNoise.Range(rng, -3.7f, -2.9f), SceneryNoise.Range(rng, 0.65f, 1.25f), SceneryNoise.Range(rng, -0.7f, 0.7f)),
                    new Vector3(SceneryNoise.Range(rng, 2.65f, 3.15f), SceneryNoise.Range(rng, 1.75f, 2.15f), SceneryNoise.Range(rng, 2.40f, 2.85f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 83,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Right billowing shoulder puff.
                AddSmoothCloudLobe(b, new Vector3(SceneryNoise.Range(rng, 2.9f, 3.8f), SceneryNoise.Range(rng, 0.55f, 1.15f), SceneryNoise.Range(rng, -0.7f, 0.7f)),
                    new Vector3(SceneryNoise.Range(rng, 2.60f, 3.20f), SceneryNoise.Range(rng, 1.65f, 2.10f), SceneryNoise.Range(rng, 2.35f, 2.80f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 127,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                return b.ToMesh("Cumulus_" + variant);
            }
            else
            {
                // Grand towering cumulus horizon cloud / stormhead built from 5 large overlapping smooth lobes (~1,184 tris total).
                float flatBaseY = -1.6f;
                float flatBand  = 3.4f;
                float minY      = -1.6f;
                float maxY      = 20.6f;
                Vector3 cloudCenter = new Vector3(0f, 7.2f, 0f);
                Vector3 cloudExtent = new Vector3(16.5f, 12.5f, 11.5f);

                float summitShift = variant == 0 ? 1.8f : (variant == 1 ? -2.2f : (variant == 2 ? 0.6f : -1.2f));

                // Wide flat-bottomed cloud base shelf.
                AddSmoothCloudLobe(b, new Vector3(0f, 0.6f, 0f),
                    new Vector3(14.6f, 4.7f, 10.4f),
                    segs: 16, rings: 8, bumpAmp: 0.085f, seed: seed + 19,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Left & right billowing mid-level shoulders.
                AddSmoothCloudLobe(b, new Vector3(-8.2f + SceneryNoise.Range(rng, -0.8f, 0.8f), SceneryNoise.Range(rng, 3.8f, 5.1f), SceneryNoise.Range(rng, 0.4f, 2.2f)),
                    new Vector3(SceneryNoise.Range(rng, 7.8f, 9.0f), SceneryNoise.Range(rng, 4.8f, 5.6f), SceneryNoise.Range(rng, 7.0f, 8.0f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 61,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                AddSmoothCloudLobe(b, new Vector3(8.5f + SceneryNoise.Range(rng, -0.8f, 0.8f), SceneryNoise.Range(rng, 3.4f, 4.8f), SceneryNoise.Range(rng, -2.2f, -0.3f)),
                    new Vector3(SceneryNoise.Range(rng, 8.0f, 9.2f), SceneryNoise.Range(rng, 4.6f, 5.4f), SceneryNoise.Range(rng, 7.2f, 8.2f)),
                    segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 109,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Grand billowing cauliflower main dome.
                AddSmoothCloudLobe(b, new Vector3(summitShift, SceneryNoise.Range(rng, 9.2f, 10.4f), 0.4f),
                    new Vector3(SceneryNoise.Range(rng, 7.4f, 8.4f), SceneryNoise.Range(rng, 6.3f, 7.2f), SceneryNoise.Range(rng, 6.6f, 7.5f)),
                    segs: 16, rings: 8, bumpAmp: 0.095f, seed: seed + 173,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                // Sunlit crowning summit turret.
                float turretOffX = (variant & 1) == 0 ? -1.4f : 1.6f;
                AddSmoothCloudLobe(b, new Vector3(summitShift + turretOffX, SceneryNoise.Range(rng, 14.6f, 16.0f), -0.3f),
                    new Vector3(SceneryNoise.Range(rng, 5.0f, 5.8f), SceneryNoise.Range(rng, 4.6f, 5.4f), SceneryNoise.Range(rng, 4.7f, 5.4f)),
                    segs: 14, rings: 8, bumpAmp: 0.100f, seed: seed + 241,
                    flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

                return b.ToMesh("TowerCloud_" + variant);
            }
        }

        static Mesh BuildCloudBankPuff(int variant, bool moody, bool industrial)
        {
            var b = new SmoothMeshBuilder();
            int seed = 96800 + variant * 277 + (moody ? 1400 : 0) + (industrial ? 2900 : 0);
            var rng = new System.Random(seed);
            CloudPalette pal = GetCloudPalette(moody, industrial);

            // Compact 3-lobe smooth flattened cloud bank puff (~672 tris) that dissolves the cloud-deck lane edge!
            float flatBaseY = -1.25f;
            float flatBand  = 1.45f;
            float minY      = -1.25f;
            float maxY      = 3.10f;
            Vector3 cloudCenter = new Vector3(0f, 0.55f, 0f);
            Vector3 cloudExtent = new Vector3(4.5f, 2.4f, 3.6f);

            float shiftX = variant == 0 ? -0.95f : (variant == 1 ? 1.05f : -0.35f);

            AddSmoothCloudLobe(b, new Vector3(0f, -0.10f, 0f),
                new Vector3(3.65f, 1.65f, 3.10f),
                segs: 14, rings: 8, bumpAmp: 0.085f, seed: seed + 13,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            AddSmoothCloudLobe(b, new Vector3(shiftX, SceneryNoise.Range(rng, 0.95f, 1.35f), 0.35f),
                new Vector3(SceneryNoise.Range(rng, 2.45f, 2.85f), SceneryNoise.Range(rng, 1.65f, 2.00f), SceneryNoise.Range(rng, 2.25f, 2.65f)),
                segs: 14, rings: 8, bumpAmp: 0.090f, seed: seed + 53,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            AddSmoothCloudLobe(b, new Vector3(-shiftX * 1.25f, SceneryNoise.Range(rng, 0.45f, 0.85f), -0.50f),
                new Vector3(SceneryNoise.Range(rng, 2.25f, 2.65f), SceneryNoise.Range(rng, 1.35f, 1.65f), SceneryNoise.Range(rng, 2.05f, 2.45f)),
                segs: 14, rings: 8, bumpAmp: 0.085f, seed: seed + 97,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            return b.ToMesh("CloudBankPuff_" + variant);
        }

        static Mesh BuildCloudWisp(int variant, bool industrial)
        {
            var b = new SmoothMeshBuilder();
            int seed = 96950 + variant * 193 + (industrial ? 1700 : 0);
            CloudPalette pal = GetCloudPalette(moody: false, industrial: industrial);

            // Airy 2-lobe smooth flattened cloud wisp (~448 tris).
            float flatBaseY = -0.65f;
            float flatBand  = 0.85f;
            float minY      = -0.65f;
            float maxY      = 1.85f;
            Vector3 cloudCenter = new Vector3(0f, 0.30f, 0f);
            Vector3 cloudExtent = new Vector3(4.2f, 1.4f, 2.6f);

            float dirSign = variant == 0 ? 1f : -1f;
            AddSmoothCloudLobe(b, new Vector3(-1.15f * dirSign, 0.08f, -0.15f),
                new Vector3(3.05f, 1.12f, 2.15f),
                segs: 14, rings: 8, bumpAmp: 0.080f, seed: seed + 17,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            AddSmoothCloudLobe(b, new Vector3(1.35f * dirSign, 0.42f, 0.22f),
                new Vector3(2.35f, 1.22f, 1.90f),
                segs: 14, rings: 8, bumpAmp: 0.085f, seed: seed + 67,
                flatBaseY, flatBand, minY, maxY, cloudCenter, cloudExtent, pal);

            return b.ToMesh("CloudWisp_" + variant);
        }

        static float SmoothMax(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(a, b, h) + k * h * (1f - h);
        }

        /// <summary>
        /// Smooth C1 cellular billowing mound field in [0, 1] for the sky cloud-deck lane:
        /// broad rounded cumulus pillows (~8.4 m spacing) separated by soft curved hollows.
        /// </summary>
        static float SampleLaneBillow(float x, float z, int seed)
        {
            const float cellSize = 8.4f;
            int gx = Mathf.FloorToInt(x / cellSize);
            int gz = Mathf.FloorToInt(z / cellSize);

            float best = 0f;
            for (int dz = -1; dz <= 1; dz++)
            {
                int cz = gz + dz;
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = gx + dx;
                    float jx = 0.18f + 0.64f * SceneryNoise.Hash(cx * 31 + 7, cz * 17 + 13, seed);
                    float jz = 0.18f + 0.64f * SceneryNoise.Hash(cx * 19 + 11, cz * 37 + 5, seed + 43);
                    float px = (cx + jx) * cellSize;
                    float pz = (cz + jz) * cellSize;

                    float rad = cellSize * (0.62f + 0.24f * SceneryNoise.Hash(cx * 13 + cz * 29, seed, 71));
                    float amp = 0.80f + 0.22f * SceneryNoise.Hash(cx * 23 - cz * 11, seed, 97);

                    float ddx = x - px;
                    float ddz = z - pz;
                    float u2 = (ddx * ddx + ddz * ddz) / (rad * rad);
                    if (u2 < 1f)
                    {
                        float s = 1f - u2;
                        float dome = s * s * amp;
                        best = SmoothMax(best, dome, 0.22f);
                    }
                }
            }

            float broadSwell = SceneryNoise.Fbm2D(x * 0.028f + 3.1f, z * 0.028f - 5.4f, 2, seed + 137);
            return Mathf.Clamp01(best * 0.82f + broadSwell * 0.24f - 0.04f);
        }

        /// <summary>
        /// Smooth, visibly lumpy billowing cumulus cloud deck underneath the flight lane:
        /// gentle rolling mounds (&lt;= 0.15 m vertical variation inside the driving width so plane
        /// clearance is unaffected), larger organic billows just outside the edges, smooth shared
        /// normals, soft blue-grey hollows between mounds, and sunlit crowns.
        /// </summary>
        public static Mesh BuildCloudDeckLaneMesh(Vector3[] lineL, Vector3[] lineR,
                                                  List<Vector3> centers, List<Vector3> rights,
                                                  bool factoryStyle, int seed)
        {
            int n = centers.Count;
            const int sub = 2;
            int rows = n * sub;
            const int prof = 21; // 0..3 left outer/shoulder, 4..14 lane interior (11 pts), 15..18 right shoulder/outer, 19..20 belly

            Color topBright = factoryStyle ? new Color(0.90f, 0.92f, 0.95f) : new Color(0.92f, 0.94f, 0.97f);
            Color warmCrest = factoryStyle ? new Color(0.94f, 0.93f, 0.90f) : new Color(0.96f, 0.95f, 0.91f);
            Color topMid    = factoryStyle ? new Color(0.72f, 0.78f, 0.87f) : new Color(0.75f, 0.82f, 0.91f);
            Color hollowCol = factoryStyle ? new Color(0.52f, 0.61f, 0.74f) : new Color(0.56f, 0.67f, 0.82f);
            Color rimShade  = factoryStyle ? new Color(0.49f, 0.58f, 0.70f) : new Color(0.55f, 0.66f, 0.80f);
            Color underCol  = factoryStyle ? new Color(0.38f, 0.46f, 0.58f) : new Color(0.45f, 0.56f, 0.72f);

            // Match WorldLook sun direction for Sky Meadow vs Sky Factory so sunlit mound crests align with the directional sun.
            Vector3 worldSunDir = -(Quaternion.Euler(factoryStyle ? 32f : 30f, factoryStyle ? -42f : 42f, 0f) * Vector3.forward);
            int billowSeed = seed + 51;

            int vertCount = rows * prof;
            var verts   = new Vector3[vertCount];
            var norms   = new Vector3[vertCount];
            var cols    = new Color[vertCount];
            var uvs     = new Vector2[vertCount];
            var billows = new float[vertCount];

            for (int rIdx = 0; rIdx < rows; rIdx++)
            {
                int i0 = rIdx / sub;
                int i1 = (i0 + 1) % n;
                float frac = (rIdx % sub) / (float)sub;
                float sIdx = i0 + frac;
                float loopAng = (sIdx / (float)n) * (Mathf.PI * 2f);

                Vector3 pL = Vector3.Lerp(lineL[i0], lineL[i1], frac);
                Vector3 pR = Vector3.Lerp(lineR[i0], lineR[i1], frac);
                Vector3 cen = Vector3.Lerp(centers[i0], centers[i1], frac);
                Vector3 rgt = Vector3.Lerp(rights[i0], rights[i1], frac);
                if (rgt.sqrMagnitude > 1e-6f) rgt.Normalize();
                else rgt = rights[i0];

                Vector3 outL = BiomePlaceUtil.OutwardDir(pL, cen, rgt, -1);
                Vector3 outR = BiomePlaceUtil.OutwardDir(pR, cen, rgt,  1);
                float baseY = cen.y;

                // Seamless periodic outer-edge cloud bank modulation + world-space cellular billows.
                float fL1 = Mathf.Sin(loopAng * 13f + seed * 0.13f);
                float fL2 = Mathf.Cos(loopAng * 27f - seed * 0.21f);
                float fR1 = Mathf.Sin(loopAng * 11f + 2.1f + seed * 0.17f);
                float fR2 = Mathf.Cos(loopAng * 25f + 1.3f - seed * 0.19f);

                Vector3 probeCrestL = pL + outL * 2.1f;
                Vector3 probeCrestR = pR + outR * 2.1f;
                float bCrestL = SampleLaneBillow(probeCrestL.x, probeCrestL.z, billowSeed);
                float bCrestR = SampleLaneBillow(probeCrestR.x, probeCrestR.z, billowSeed);

                float crestOutL = 1.75f + 0.85f * bCrestL;
                float crestOutR = 1.75f + 0.85f * bCrestR;
                float edgePushL = Mathf.Max(crestOutL + 1.35f, 4.7f + 1.55f * fL1 + 0.70f * fL2 + 1.35f * bCrestL);
                float edgePushR = Mathf.Max(crestOutR + 1.35f, 4.7f + 1.55f * fR1 + 0.70f * fR2 + 1.35f * bCrestR);

                float ridgeHL = 0.48f + 0.88f * bCrestL + 0.34f * fL1 + 0.16f * fL2;
                float ridgeHR = 0.48f + 0.88f * bCrestR + 0.34f * fR1 + 0.16f * fR2;
                float bellyDepth = 4.6f + 1.15f * Mathf.Sin(loopAng * 9f + 0.8f);

                int rowBase = rIdx * prof;

                // 0: outer-left lower curl tucked under the cloud edge.
                verts[rowBase + 0] = new Vector3(pL.x + outL.x * (edgePushL + 1.75f), baseY - 1.60f - bCrestL * 0.30f, pL.z + outL.z * (edgePushL + 1.75f));
                billows[rowBase + 0] = 0f;

                // 1: outer-left billowing flank.
                verts[rowBase + 1] = new Vector3(pL.x + outL.x * (edgePushL + 0.45f), baseY + ridgeHL * 0.50f, pL.z + outL.z * (edgePushL + 0.45f));
                billows[rowBase + 1] = bCrestL * 0.45f;

                // 2: outer-left raised cloud bank crest (larger billows just outside the lane edge!).
                verts[rowBase + 2] = new Vector3(pL.x + outL.x * crestOutL, baseY + ridgeHL, pL.z + outL.z * crestOutL);
                billows[rowBase + 2] = bCrestL;

                // 3: left edge shoulder just outside Wall_L.
                Vector3 shL = pL + outL * 0.40f;
                float bShL = SampleLaneBillow(shL.x, shL.z, billowSeed);
                verts[rowBase + 3] = new Vector3(shL.x, baseY - 0.10f + bShL * 0.30f, shL.z);
                billows[rowBase + 3] = bShL;

                // 4..14: 11 interior lane stations — gentle rolling cloud mounds strictly <= 0.142 m variation
                //        and strictly below baseY - 0.10 m so planes' clearance is completely unaffected!
                for (int k = 0; k < 11; k++)
                {
                    float u = Mathf.Lerp(0.04f, 0.96f, k / 10f);
                    Vector3 lp = Vector3.Lerp(pL, pR, u);
                    float bVal = SampleLaneBillow(lp.x, lp.z, billowSeed);
                    float yOff = -0.250f + bVal * 0.142f; // [-0.250 m .. -0.108 m], max variation 0.142 m <= 0.15 m
                    verts[rowBase + 4 + k] = new Vector3(lp.x, baseY + yOff, lp.z);
                    billows[rowBase + 4 + k] = bVal;
                }

                // 15: right edge shoulder just outside Wall_R.
                Vector3 shR = pR + outR * 0.40f;
                float bShR = SampleLaneBillow(shR.x, shR.z, billowSeed);
                verts[rowBase + 15] = new Vector3(shR.x, baseY - 0.10f + bShR * 0.30f, shR.z);
                billows[rowBase + 15] = bShR;

                // 16: outer-right raised cloud bank crest.
                verts[rowBase + 16] = new Vector3(pR.x + outR.x * crestOutR, baseY + ridgeHR, pR.z + outR.z * crestOutR);
                billows[rowBase + 16] = bCrestR;

                // 17: outer-right billowing flank.
                verts[rowBase + 17] = new Vector3(pR.x + outR.x * (edgePushR + 0.45f), baseY + ridgeHR * 0.50f, pR.z + outR.z * (edgePushR + 0.45f));
                billows[rowBase + 17] = bCrestR * 0.45f;

                // 18: outer-right lower curl.
                verts[rowBase + 18] = new Vector3(pR.x + outR.x * (edgePushR + 1.75f), baseY - 1.60f - bCrestR * 0.30f, pR.z + outR.z * (edgePushR + 1.75f));
                billows[rowBase + 18] = 0f;

                // 19 & 20: thick rounded cumulus belly underneath the deck.
                Vector3 bellyR = Vector3.Lerp(pL, pR, 0.72f);
                verts[rowBase + 19] = new Vector3(bellyR.x, baseY - bellyDepth * 0.90f, bellyR.z);
                billows[rowBase + 19] = 0f;

                Vector3 bellyL = Vector3.Lerp(pL, pR, 0.28f);
                verts[rowBase + 20] = new Vector3(bellyL.x, baseY - bellyDepth * 0.90f, bellyL.z);
                billows[rowBase + 20] = 0f;

                for (int p = 0; p < prof; p++)
                    uvs[rowBase + p] = new Vector2(p / (float)prof, sIdx * 0.25f);
            }

            // Build closed smooth tubular strip around the entire loop.
            var tris = new int[rows * prof * 6];
            int ti = 0;
            for (int rIdx = 0; rIdx < rows; rIdx++)
            {
                int nextRow = (rIdx + 1) % rows;
                int r0 = rIdx * prof;
                int r1 = nextRow * prof;
                for (int p = 0; p < prof; p++)
                {
                    int pNext = (p + 1) % prof;
                    int a00 = r0 + p;
                    int a01 = r0 + pNext;
                    int a10 = r1 + p;
                    int a11 = r1 + pNext;

                    // Verified outward winding: Cross(a10-a00 (+fwd), a11-a00 (+fwd+right)) = +Y on top, -Y on belly.
                    tris[ti++] = a00; tris[ti++] = a10; tris[ti++] = a11;
                    tris[ti++] = a00; tris[ti++] = a11; tris[ti++] = a01;
                }
            }

            // Accumulate smooth area-weighted shared normals across every quad.
            for (int k = 0; k < tris.Length; k += 3)
            {
                int i0 = tris[k];
                int i1 = tris[k + 1];
                int i2 = tris[k + 2];
                Vector3 faceN = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                norms[i0] += faceN;
                norms[i1] += faceN;
                norms[i2] += faceN;
            }

            // Sculpt smooth pillowy normals & hollow-to-crest cloud shading across the deck.
            const float gradEps = 0.45f;
            for (int rIdx = 0; rIdx < rows; rIdx++)
            {
                int rowBase = rIdx * prof;
                for (int p = 0; p < prof; p++)
                {
                    int vi = rowBase + p;
                    Vector3 geomN = norms[vi].sqrMagnitude > 1e-8f ? norms[vi].normalized : Vector3.up;
                    Vector3 pos = verts[vi];
                    float bVal = billows[vi];

                    if (p >= 3 && p <= 15)
                    {
                        // Perturb vertex normals smoothly using the analytical billow gradient so gentle <= 0.15 m mounds
                        // catch crisp sunlit crests and cool shadowed slopes without raising geometry into plane clearance!
                        float dBdx = (SampleLaneBillow(pos.x + gradEps, pos.z, billowSeed) - SampleLaneBillow(pos.x - gradEps, pos.z, billowSeed)) / (2f * gradEps);
                        float dBdz = (SampleLaneBillow(pos.x, pos.z + gradEps, billowSeed) - SampleLaneBillow(pos.x, pos.z - gradEps, billowSeed)) / (2f * gradEps);
                        Vector3 billowN = new Vector3(-dBdx * 2.55f, 1.0f, -dBdz * 2.55f).normalized;
                        float blend = (p >= 4 && p <= 14) ? 0.85f : 0.48f;
                        Vector3 finalN = Vector3.Lerp(geomN, billowN, blend).normalized;
                        norms[vi] = finalN;

                        float sunFace = Mathf.Clamp01(Vector3.Dot(finalN, worldSunDir));
                        float sunBoost = Mathf.Clamp01((sunFace - 0.14f) / 0.68f);
                        float shadeT = Mathf.Clamp01(bVal * 0.76f + sunBoost * 0.24f);
                        Color laneCol = shadeT < 0.48f
                            ? Color.Lerp(hollowCol, topMid, shadeT / 0.48f)
                            : Color.Lerp(topMid, topBright, (shadeT - 0.48f) / 0.52f);

                        float crestWarm = SceneryNoise.SmoothStep(0.66f, 0.96f, bVal) * SceneryNoise.SmoothStep(0.45f, 0.88f, sunFace);
                        cols[vi] = Color.Lerp(laneCol, warmCrest, crestWarm * 0.45f);
                    }
                    else if (p == 2 || p == 16)
                    {
                        norms[vi] = geomN;
                        float sunFace = Mathf.Clamp01(Vector3.Dot(geomN, worldSunDir));
                        float shadeT = Mathf.Clamp01(bVal * 0.65f + sunFace * 0.35f);
                        Color crestCol = shadeT < 0.45f
                            ? Color.Lerp(rimShade, topMid, shadeT / 0.45f)
                            : Color.Lerp(topMid, topBright, (shadeT - 0.45f) / 0.55f);
                        cols[vi] = Color.Lerp(crestCol, warmCrest, SceneryNoise.SmoothStep(0.62f, 0.95f, bVal) * sunFace * 0.42f);
                    }
                    else if (p == 1 || p == 17)
                    {
                        norms[vi] = geomN;
                        cols[vi] = Color.Lerp(underCol, rimShade, 0.55f + bVal * 0.45f);
                    }
                    else
                    {
                        norms[vi] = geomN;
                        cols[vi] = underCol;
                    }
                }
            }

            var mesh = new Mesh { name = "CloudDeckLane" };
            mesh.indexFormat = vertCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  4. SKY LEVEL RING GATES & FLOATING LANDMARKS
        // =====================================================================================

        static Mesh BuildSkyRingGate(float halfWidth, int variant, bool factoryStyle, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            // Wide sculpted aerial hoop spanning cleanly around the flight lane so planes fly right through!
            // Shapes ONLY — zero letters, zero numbers, zero flags!
            float rx = halfWidth + 1.45f;
            float ry = 6.9f;
            float centerY = 3.85f;

            Color frameDark = factoryStyle ? new Color(0.20f, 0.24f, 0.30f) : new Color(0.76f, 0.80f, 0.88f);
            Color frameMain = factoryStyle ? new Color(0.36f, 0.41f, 0.48f) : new Color(0.95f, 0.96f, 0.98f);
            Color accentCol = factoryStyle
                ? (variant == 0 ? new Color(0.92f, 0.44f, 0.14f) : new Color(0.14f, 0.68f, 0.76f))
                : (variant == 0 ? new Color(0.98f, 0.78f, 0.24f) : new Color(0.28f, 0.78f, 0.96f));

            // Build upper & full hoop arc (from -25 deg below horizon on right around top to 205 deg on left)
            // so the ring sweeps gracefully out of the cloud deck edges and arches high overhead!
            const int arcSteps = 14;
            float aStart = -22f * Mathf.Deg2Rad;
            float aEnd   = 202f * Mathf.Deg2Rad;

            for (int k = 0; k < arcSteps; k++)
            {
                float u0 = k / (float)arcSteps;
                float u1 = (k + 1) / (float)arcSteps;
                float ang0 = Mathf.Lerp(aStart, aEnd, u0);
                float ang1 = Mathf.Lerp(aStart, aEnd, u1);

                Vector3 p0 = new Vector3(Mathf.Cos(ang0) * rx, centerY + Mathf.Sin(ang0) * ry, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(ang1) * rx, centerY + Mathf.Sin(ang1) * ry, 0f);
                Vector3 in0 = new Vector3(Mathf.Cos(ang0) * (rx - 0.62f), centerY + Mathf.Sin(ang0) * (ry - 0.62f), 0f);
                Vector3 in1 = new Vector3(Mathf.Cos(ang1) * (rx - 0.62f), centerY + Mathf.Sin(ang1) * (ry - 0.62f), 0f);

                if (glowPass)
                {
                    // Luminous inner route-guide glow ring + outer wingtip chevron nodes!
                    GreenWorldMeshes.AddOrientedBeam(b, in0, in1, 0.22f, 0.26f, Color.white, Color.white, Vector3.forward);
                    if (k == 3 || k == 6 || k == 7 || k == 10)
                    {
                        Vector3 mid = (p0 + p1) * 0.5f;
                        Vector3 outDir = new Vector3(mid.x / rx, (mid.y - centerY) / ry, 0f).normalized;
                        FoliageMeshes.AddDiamondPuff(b, mid + outDir * 0.75f, new Vector3(0.42f, 0.42f, 0.52f), Color.white, Color.white, Color.white);
                    }
                }
                else
                {
                    // Outer aerodynamic sculpted ring shell + contrasting accent ribs!
                    Color segCol = (k % 3 == 1) ? accentCol : frameMain;
                    GreenWorldMeshes.AddOrientedBeam(b, p0, p1, 0.42f, 0.56f, frameDark, segCol, Vector3.forward);

                    // Sculpted outer fin tabs at 45°, 90°, 135° for crisp readable skyway silhouette.
                    if (k == 3 || k == 7 || k == 11)
                    {
                        Vector3 outDir = new Vector3(Mathf.Cos(ang0), Mathf.Sin(ang0), 0f).normalized;
                        GreenWorldMeshes.AddOrientedBeam(b, p0, p0 + outDir * 1.45f, 0.24f, 0.36f, frameDark, accentCol, Vector3.forward);
                    }
                }
            }

            return b.ToMesh((factoryStyle ? "SkyGateFact" : "SkyGateMdw") + (glowPass ? "Glow_" : "_") + variant);
        }

        static Mesh BuildFloatingIsland(int variant, bool withWaterfall, bool factoryStyle)
        {
            var b = new SceneryMeshBuilder();
            int seed = 97100 + variant * 409 + (factoryStyle ? 900 : 0);

            Color rockDeep = factoryStyle ? new Color(0.22f, 0.25f, 0.30f) : new Color(0.32f, 0.28f, 0.24f);
            Color rockMid  = factoryStyle ? new Color(0.36f, 0.40f, 0.46f) : new Color(0.52f, 0.46f, 0.38f);
            Color rockRim  = factoryStyle ? new Color(0.48f, 0.53f, 0.58f) : new Color(0.64f, 0.58f, 0.47f);
            Color topEdge  = factoryStyle ? new Color(0.34f, 0.38f, 0.44f) : new Color(0.28f, 0.56f, 0.25f);
            Color topMain  = factoryStyle ? new Color(0.44f, 0.48f, 0.54f) : new Color(0.40f, 0.68f, 0.30f);
            Color topSun   = factoryStyle ? new Color(0.56f, 0.60f, 0.66f) : new Color(0.52f, 0.76f, 0.36f);

            const int segs = 10;
            float rx = variant == 0 ? 11.5f : (variant == 1 ? 14.0f : 9.6f);
            float rz = variant == 0 ? 9.8f  : (variant == 1 ? 11.8f : 9.2f);
            float depth = variant == 0 ? 16.5f : (variant == 1 ? 20.0f : 13.5f);

            var poly = new Vector2[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + variant * 0.4f;
                float lobe = 0.86f + 0.18f * Mathf.Sin(a * 3f + variant) + 0.14f * SceneryNoise.Hash(j, seed, 5);
                poly[j] = new Vector2(Mathf.Cos(a) * rx * lobe, Mathf.Sin(a) * rz * lobe);
            }

            // Tapered jagged floating rock crag rising from bottom spire (-depth) up to broad lush deck (+1.2 m)!
            float[] yVals   = { -depth, -depth * 0.62f, -depth * 0.28f, -1.2f, 0.0f, 0.95f };
            float[] rScales = {  0.08f,  0.38f,          0.74f,          1.02f, 1.05f, 0.94f };
            Color[] sBot    = { rockDeep, rockDeep, rockMid, rockRim, topEdge };
            Color[] sTop    = { rockDeep, rockMid,  rockRim, topEdge, topMain };

            int rings = yVals.Length;
            int strips = rings - 1;
            var rVerts = new Vector3[rings * segs];
            var bCols  = new Color[strips * segs];
            var tCols  = new Color[strips * segs];

            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float jr = 0.88f + 0.24f * SceneryNoise.Hash(r * 13 + j, seed, 17);
                    rVerts[r * segs + j] = new Vector3(poly[j].x * rScales[r] * jr, yVals[r], poly[j].y * rScales[r] * jr);
                }
            }
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    bCols[s * segs + j] = sBot[s];
                    tCols[s * segs + j] = sTop[s];
                }
            }

            b.AddStratifiedLoft(rVerts, rings, segs, bCols, tCols,
                capTop: true, capCenter: new Vector3(0f, 1.85f, 0f),
                capCenterCol: topSun, capEdgeCol: topMain, creaseCos: 0.72f);

            // Companion mini floating boulder hanging beneath the island!
            FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(rx * 0.55f, -depth * 0.55f, rz * 0.35f),
                new Vector3(2.4f, 2.8f, 2.2f), 6, 2, 0.22f, seed + 221, -depth, 0f, rockDeep, rockMid, rockRim);

            // Cascading sky waterfall spilling off the +Z lip into a billowing spray mist puff!
            if (withWaterfall && !factoryStyle)
            {
                Color waterTop  = new Color(0.32f, 0.82f, 0.96f);
                Color waterMid  = new Color(0.56f, 0.90f, 0.99f);
                Color waterFoam = new Color(0.94f, 0.98f, 1.00f);

                // Small spring pond on the island crest feeding the waterfall.
                FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.85f, rz * 0.32f), new Vector3(0f, 1.32f, rz * 0.32f),
                    rx * 0.34f, rx * 0.30f, 8, waterTop, waterMid, true, false);

                // Thick plunging double-sided waterfall sheet falling -30 m down into the sky!
                float wfHalfW = 1.65f;
                float wfZ = rz * 0.92f;
                const int wfSegs = 6;
                for (int w = 0; w < wfSegs; w++)
                {
                    float u0 = w / (float)wfSegs;
                    float u1 = (w + 1) / (float)wfSegs;
                    float y0 = Mathf.Lerp(1.15f, -30.0f, u0);
                    float y1 = Mathf.Lerp(1.15f, -30.0f, u1);
                    float z0 = wfZ + Mathf.Sqrt(u0) * 3.8f;
                    float z1 = wfZ + Mathf.Sqrt(u1) * 3.8f;
                    float hw0 = wfHalfW * Mathf.Lerp(1.0f, 1.45f, u0);
                    float hw1 = wfHalfW * Mathf.Lerp(1.0f, 1.45f, u1);

                    Color c0 = Color.Lerp(waterTop, waterFoam, u0 * 0.85f);
                    Color c1 = Color.Lerp(waterTop, waterFoam, u1 * 0.85f);

                    Vector3 a0 = new Vector3(-hw0, y0, z0);
                    Vector3 b0 = new Vector3( hw0, y0, z0);
                    Vector3 a1 = new Vector3(-hw1, y1, z1);
                    Vector3 b1 = new Vector3( hw1, y1, z1);
                    b.AddFlatQuad(a1, a0, b0, b1, c1, c0, c0, c1, normalUpBias: 0.35f);
                    b.AddFlatQuad(b1, b0, a0, a1, c1, c0, c0, c1, normalUpBias: 0.35f);
                }

                // Mist cloud puff dispersing at the bottom of the waterfall!
                FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(0f, -30.5f, wfZ + 4.2f), new Vector3(4.6f, 2.2f, 3.8f),
                    segs: 7, rings: 2, noiseAmp: 0.22f, seed: seed + 441, minY: -33f, maxY: -28f,
                    new Color(0.68f, 0.82f, 0.94f), waterMid, waterFoam);
            }

            return b.ToMesh((factoryStyle ? "FloatIslFact_" : "FloatIslMdw_") + variant);
        }

        static Mesh BuildHotAirBalloon(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Vivid striped hot-air balloon — strictly pure geometric bands & diamonds, ZERO text/numbers/flags!
            Color colA, colB, colC;
            if (variant == 0)
            {
                colA = new Color(0.94f, 0.24f, 0.22f); // bright crimson
                colB = new Color(0.99f, 0.82f, 0.18f); // sunny gold
                colC = new Color(0.97f, 0.97f, 0.95f); // crisp cream
            }
            else if (variant == 1)
            {
                colA = new Color(0.14f, 0.62f, 0.92f); // sky cerulean
                colB = new Color(0.98f, 0.50f, 0.16f); // warm tangerine
                colC = new Color(0.98f, 0.96f, 0.90f);
            }
            else if (variant == 2)
            {
                colA = new Color(0.18f, 0.74f, 0.46f); // meadow emerald
                colB = new Color(0.98f, 0.84f, 0.22f); // buttercup yellow
                colC = new Color(0.96f, 0.42f, 0.58f); // coral rose
            }
            else
            {
                colA = new Color(0.56f, 0.30f, 0.86f); // royal violet
                colB = new Color(0.22f, 0.82f, 0.80f); // bright aqua
                colC = new Color(0.98f, 0.95f, 0.86f);
            }

            Color wickerDark = new Color(0.42f, 0.28f, 0.14f);
            Color wickerMid  = new Color(0.66f, 0.48f, 0.26f);
            Color ropeCol    = new Color(0.32f, 0.26f, 0.20f);

            const int segs = 10;
            // Classic teardrop balloon envelope profile (y = 0 throat up to y = 11.4 crown).
            float[] ys   = { 0.00f, 1.40f, 3.20f, 5.40f, 7.60f, 9.60f, 10.95f };
            float[] rads = { 1.10f, 2.25f, 3.65f, 4.55f, 4.45f, 3.35f,  1.55f };

            var rings = new Vector3[ys.Length][];
            for (int r = 0; r < ys.Length; r++)
            {
                rings[r] = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    rings[r][j] = new Vector3(Mathf.Cos(a) * rads[r], ys[r], Mathf.Sin(a) * rads[r]);
                }
            }

            for (int r = 0; r < ys.Length - 1; r++)
            {
                bool eqBand = (r == 2 || r == 3);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Color baseC = eqBand
                        ? (((j + r) & 1) == 0 ? colB : colC)
                        : ((j & 1) == 0 ? colA : colC);
                    Color botShade = r == 0 ? Palette.Darker(baseC, 0.28f) : Palette.Darker(baseC, 0.12f);
                    Color topShade = r >= 4 ? Palette.Lighter(baseC, 0.12f) : baseC;
                    b.AddFlatQuad(rings[r][j], rings[r + 1][j], rings[r + 1][jNext], rings[r][jNext],
                        botShade, topShade, topShade, botShade, normalUpBias: 0.15f);
                }
            }

            // Crown cap at top of envelope.
            Vector3 apex = new Vector3(0f, 11.55f, 0f);
            int topR = ys.Length - 1;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Color c = (j & 1) == 0 ? colA : colB;
                b.AddFlatTriangle(apex, rings[topR][jNext], rings[topR][j], Palette.Lighter(c, 0.14f), c, c);
            }

            // Woven wicker passenger basket suspended by 4 cables below the throat.
            GreenWorldMeshes.AddAxisBox(b, -1.05f, 1.05f, -3.55f, -1.95f, -1.05f, 1.05f, wickerDark, wickerMid, Palette.Lighter(wickerMid, 0.12f), includeBottom: true);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    GreenWorldMeshes.AddOrientedBeam(b,
                        new Vector3(sx * 0.92f, -1.95f, sz * 0.92f),
                        new Vector3(sx * 0.72f,  0.10f, sz * 0.72f),
                        0.04f, 0.04f, ropeCol, ropeCol, Vector3.right);
                }
            }

            return b.ToMesh("HotAirBalloon_" + variant);
        }

        static Mesh BuildAirship(int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            // Industrial dirigible airship for Sky Factory — strictly zero text, letters, numbers or flags!
            Color hullDark  = new Color(0.26f, 0.30f, 0.36f);
            Color hullMid   = variant == 1 ? new Color(0.62f, 0.65f, 0.68f) : new Color(0.52f, 0.56f, 0.62f);
            Color hullLight = new Color(0.76f, 0.80f, 0.84f);
            Color stripeCol = variant == 0
                ? new Color(0.92f, 0.42f, 0.14f) // safety orange
                : (variant == 1 ? new Color(0.14f, 0.64f, 0.72f) : new Color(0.90f, 0.72f, 0.16f)); // industrial teal or hazard gold
            Color stripeDk  = Palette.Darker(stripeCol, 0.30f);

            float len = variant == 1 ? 26f : 22f;
            float maxR = variant == 1 ? 5.2f : 4.4f;

            if (glowPass)
            {
                // Glowing nose beacon, tail navigation lights and illuminated gondola cabin windows!
                FoliageMeshes.AddDiamondPuff(b, new Vector3(0f, 0f, len * 0.51f), new Vector3(0.45f, 0.45f, 0.45f), Color.white, Color.white, Color.white);
                GreenWorldMeshes.AddAxisBox(b, -1.18f, 1.18f, -maxR - 1.15f, -maxR - 0.62f, -2.2f, 2.8f, Color.white, Color.white, Color.white);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(-maxR * 0.95f, -maxR * 0.35f, -2.5f), new Vector3(0.36f, 0.36f, 0.36f), Color.white, Color.white, Color.white);
                FoliageMeshes.AddDiamondPuff(b, new Vector3( maxR * 0.95f, -maxR * 0.35f, -2.5f), new Vector3(0.36f, 0.36f, 0.36f), Color.white, Color.white, Color.white);
                return b.ToMesh("AirshipGlow_" + variant);
            }

            // Streamlined cigar-shaped gasbag hull along Z (-len/2 tail .. +len/2 nose).
            const int segs = 10;
            float[] zFracs = { -0.50f, -0.38f, -0.18f, 0.06f, 0.28f, 0.42f, 0.50f };
            float[] rFracs = {  0.14f,  0.62f,  0.94f, 1.00f, 0.88f, 0.54f, 0.12f };

            var rings = new Vector3[zFracs.Length][];
            for (int r = 0; r < zFracs.Length; r++)
            {
                rings[r] = new Vector3[segs];
                float z = zFracs[r] * len;
                float rad = rFracs[r] * maxR;
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    rings[r][j] = new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad * 0.92f, z);
                }
            }

            for (int r = 0; r < zFracs.Length - 1; r++)
            {
                bool bandRing = (r == 2 || r == 4);
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float ny = (rings[r][j].y + rings[r][jNext].y) * 0.5f / Mathf.Max(0.1f, maxR);
                    Color baseC = bandRing ? stripeCol : hullMid;
                    Color c = ny > 0.25f ? Palette.Lighter(baseC, 0.16f) : (ny < -0.25f ? Palette.Darker(baseC, 0.28f) : baseC);
                    // Verified outward radial winding for ring along +Z: (r, j) -> (r, jNext) -> (r+1, jNext) -> (r+1, j)
                    // Check at j=0 (+X), jNext (+Y): (+Y - +X) x (+Z) = (+X, +Y) OUTWARD!
                    b.AddFlatQuad(rings[r][j], rings[r][jNext], rings[r + 1][jNext], rings[r + 1][j], c, c, c, c);
                }
            }

            // Nose & tail cone caps.
            Vector3 tailTip = new Vector3(0f, 0f, -len * 0.53f);
            Vector3 noseTip = new Vector3(0f, 0f,  len * 0.53f);
            int lastR = zFracs.Length - 1;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatTriangle(noseTip, rings[lastR][j], rings[lastR][jNext], stripeCol, stripeCol, stripeCol);
                b.AddFlatTriangle(tailTip, rings[0][jNext], rings[0][j], hullDark, hullDark, hullDark);
            }

            // 4 cruciform steel tail stabilizer fins!
            float finZ0 = -len * 0.44f;
            float finZ1 = -len * 0.24f;
            // Vertical top & bottom fins.
            GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f,  maxR * 0.45f,  maxR * 1.28f, finZ0, finZ1, stripeDk, stripeCol, stripeCol);
            GreenWorldMeshes.AddAxisBox(b, -0.18f, 0.18f, -maxR * 1.12f, -maxR * 0.45f, finZ0, finZ1, stripeDk, stripeCol, stripeCol);
            // Horizontal port & starboard fins.
            GreenWorldMeshes.AddAxisBox(b, -maxR * 1.32f, -maxR * 0.45f, -0.18f, 0.18f, finZ0, finZ1, hullDark, hullLight, hullLight);
            GreenWorldMeshes.AddAxisBox(b,  maxR * 0.45f,  maxR * 1.32f, -0.18f, 0.18f, finZ0, finZ1, hullDark, hullLight, hullLight);

            // Underslung riveted steel gondola + side engine nacelles.
            GreenWorldMeshes.AddAxisBox(b, -1.12f, 1.12f, -maxR - 1.85f, -maxR + 0.35f, -3.2f, 3.6f, hullDark, hullMid, hullLight, includeBottom: true);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float ex = sx * (maxR * 0.92f);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(sx * 1.0f, -maxR * 0.72f, -1.2f), new Vector3(ex, -maxR * 0.38f, -1.2f), 0.16f, 0.16f, hullDark, hullMid, Vector3.up);
                FoliageMeshes.AddCylinder(b, new Vector3(ex, -maxR * 0.38f, -2.5f), new Vector3(ex, -maxR * 0.38f, 0.6f), 0.56f, 0.44f, 8, stripeDk, stripeCol, true, true);
            }

            return b.ToMesh("AirshipBody_" + variant);
        }

        static Mesh BuildFloatingCargoPlatform(int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            Color steelDark  = new Color(0.20f, 0.23f, 0.28f);
            Color steelMid   = new Color(0.38f, 0.42f, 0.48f);
            Color steelLight = new Color(0.56f, 0.61f, 0.68f);
            Color orangeCol  = new Color(0.92f, 0.42f, 0.14f);
            Color tealCol    = new Color(0.14f, 0.64f, 0.72f);
            Color yellowCol  = new Color(0.92f, 0.74f, 0.14f);

            float hw = variant == 0 ? 7.5f : (variant == 1 ? 6.2f : 8.4f);
            float hd = variant == 0 ? 6.5f : (variant == 1 ? 5.6f : 6.2f);

            if (glowPass)
            {
                // 4 glowing underside anti-gravity hover thruster pads + corner amber beacons!
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 thr = new Vector3(sx * (hw - 1.35f), -2.45f, sz * (hd - 1.35f));
                        FoliageMeshes.AddCylinder(b, thr - Vector3.up * 0.35f, thr + Vector3.up * 0.10f, 1.05f, 0.72f, 8, Color.white, Color.white, false, true);
                        FoliageMeshes.AddDiamondPuff(b, new Vector3(sx * hw, 1.55f, sz * hd), new Vector3(0.32f, 0.36f, 0.32f), Color.white, Color.white, Color.white);
                    }
                }
                return b.ToMesh("CargoPlatGlow_" + variant);
            }

            // Heavy steel hovering cargo platform hull + chamfered underside belly.
            GreenWorldMeshes.AddAxisBox(b, -hw, hw, -1.15f, 0.25f, -hd, hd, steelDark, steelMid, steelLight, includeBottom: true);
            GreenWorldMeshes.AddAxisBox(b, -hw + 1.2f, hw - 1.2f, -2.05f, -1.10f, -hd + 1.2f, hd - 1.2f, steelDark, steelDark, steelMid, includeBottom: true);
            // Bold orange/teal hazard perimeter rim.
            Color rimCol = (variant & 1) == 0 ? orangeCol : tealCol;
            GreenWorldMeshes.AddAxisBox(b, -hw - 0.18f, hw + 0.18f, -0.45f, 0.12f, -hd - 0.18f, hd + 0.18f, Palette.Darker(rimCol, 0.28f), rimCol, rimCol);

            // 4 corner steel hover thruster pods & safety stanchion posts.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float tx = sx * (hw - 1.35f);
                    float tz = sz * (hd - 1.35f);
                    FoliageMeshes.AddCylinder(b, new Vector3(tx, -2.35f, tz), new Vector3(tx, -0.85f, tz), 1.32f, 1.05f, 8, steelDark, steelLight, false, true);
                    GreenWorldMeshes.AddAxisBox(b, sx * hw - 0.16f, sx * hw + 0.16f, 0.20f, 1.35f, sz * hd - 0.16f, sz * hd + 0.16f, steelDark, yellowCol, yellowCol);
                }
            }

            // Plain unbranded shipping containers & crates resting on the floating cargo deck (ZERO text!).
            Color cA = variant == 0 ? tealCol : orangeCol;
            Color cB = variant == 2 ? new Color(0.30f, 0.44f, 0.60f) : yellowCol;
            GreenWorldMeshes.AddAxisBox(b, -hw * 0.62f, -0.35f, 0.25f, 3.15f, -hd * 0.58f, hd * 0.42f, Palette.Darker(cA, 0.30f), cA, Palette.Lighter(cA, 0.14f));
            GreenWorldMeshes.AddAxisBox(b,  0.45f, hw * 0.64f, 0.25f, 2.75f, -hd * 0.42f, hd * 0.56f, Palette.Darker(cB, 0.30f), cB, Palette.Lighter(cB, 0.14f));
            if (variant != 1)
                GreenWorldMeshes.AddAxisBox(b, -hw * 0.42f, hw * 0.35f, 3.12f, 5.45f, -hd * 0.35f, hd * 0.25f, Palette.Darker(orangeCol, 0.30f), orangeCol, Palette.Lighter(orangeCol, 0.14f));

            return b.ToMesh("CargoPlatBody_" + variant);
        }

        static Mesh BuildFloatingGantry(float halfWidth, int variant, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            // Hovering industrial sky-gantry framing straights of Sky Factory (high clearance >= 13.5 m, NO ground legs!).
            float legX = halfWidth + 4.8f;
            float deckY = 13.6f;
            float topY  = 16.0f;
            float podY  = 2.6f;

            Color steelDark  = new Color(0.19f, 0.22f, 0.27f);
            Color steelMid   = new Color(0.38f, 0.43f, 0.50f);
            Color steelLight = new Color(0.58f, 0.64f, 0.70f);
            Color accent     = (variant & 1) == 0 ? new Color(0.92f, 0.44f, 0.14f) : new Color(0.14f, 0.66f, 0.74f);
            Color accentDk   = Palette.Darker(accent, 0.28f);

            if (glowPass)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * legX;
                    // Glowing hover thrusters beneath both suspended side pylons + rooftop warning beacons!
                    FoliageMeshes.AddCylinder(b, new Vector3(x, podY - 0.55f, 0f), new Vector3(x, podY + 0.10f, 0f), 1.05f, 0.72f, 8, Color.white, Color.white, false, true);
                    FoliageMeshes.AddDiamondPuff(b, new Vector3(x, topY + 0.75f, 0f), new Vector3(0.45f, 0.50f, 0.45f), Color.white, Color.white, Color.white);
                }
                // Underside approach guide lights along the overhead truss span!
                GreenWorldMeshes.AddAxisBox(b, -halfWidth * 0.55f, halfWidth * 0.55f, deckY - 0.42f, deckY - 0.10f, -0.35f, 0.35f, Color.white, Color.white, Color.white);
                return b.ToMesh("FloatGantryGlow_" + variant);
            }

            // Left & right hovering thruster pylons strictly outside the flight corridor walls.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * legX;
                FoliageMeshes.AddCylinder(b, new Vector3(x, podY, 0f), new Vector3(x, podY + 2.2f, 0f), 1.45f, 1.15f, 8, steelDark, accent, true, true);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, podY + 1.8f, -1.6f), new Vector3(x, topY, -0.75f), 0.34f, 0.34f, steelDark, steelMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, podY + 1.8f,  1.6f), new Vector3(x, topY,  0.75f), 0.34f, 0.34f, steelDark, steelMid, Vector3.right);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x, 8.2f, -1.2f), new Vector3(x, 8.2f, 1.2f), 0.22f, 0.22f, accentDk, accent, Vector3.up);
            }

            // Heavy overhead steel lattice cross-span well above plane flight height.
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.5f, legX + 1.5f, deckY, deckY + 0.58f, -1.25f, 1.25f, accentDk, accent, Palette.Lighter(accent, 0.14f));
            GreenWorldMeshes.AddAxisBox(b, -legX - 1.5f, legX + 1.5f, topY - 0.48f, topY + 0.14f, -1.00f, 1.00f, steelDark, steelMid, steelLight);
            int trussSteps = 8;
            for (int t = 0; t < trussSteps; t++)
            {
                float x0 = Mathf.Lerp(-legX, legX, t / (float)trussSteps);
                float x1 = Mathf.Lerp(-legX, legX, (t + 1) / (float)trussSteps);
                float yA = (t & 1) == 0 ? deckY + 0.45f : topY - 0.35f;
                float yB = (t & 1) == 0 ? topY - 0.35f : deckY + 0.45f;
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA,  0.90f), new Vector3(x1, yB,  0.90f), 0.12f, 0.12f, accentDk, accent, Vector3.forward);
                GreenWorldMeshes.AddOrientedBeam(b, new Vector3(x0, yA, -0.90f), new Vector3(x1, yB, -0.90f), 0.12f, 0.12f, accentDk, accent, Vector3.forward);
            }

            return b.ToMesh("FloatGantryBody_" + variant);
        }

        // =====================================================================================
        //  5. GROUND FAR BELOW SKY LEVELS (Patchwork Fields+River+Villages / Industrial City)
        // =====================================================================================

        public static Mesh BuildSkyMeadowGroundBelow(Vector3 mid, float halfExtent, float baseY, int seed)
        {
            var b = new SceneryMeshBuilder();
            const int segs = 48;
            int perSide = segs + 1;
            var verts = new Vector3[perSide * perSide];

            // Distinct pastoral patchwork field palette (low-contrast calm tones that sit beautifully under aerial haze!).
            Color[] fieldPalette =
            {
                new Color(0.32f, 0.56f, 0.24f), // lush meadow green
                new Color(0.42f, 0.64f, 0.28f), // sunlit pasture
                new Color(0.76f, 0.66f, 0.30f), // golden wheat field
                new Color(0.26f, 0.46f, 0.22f), // deep clover green
                new Color(0.56f, 0.48f, 0.30f), // warm tilled earth
                new Color(0.54f, 0.68f, 0.34f)  // pale sage field
            };
            Color riverCol = new Color(0.20f, 0.56f, 0.80f);
            Color bankCol  = new Color(0.72f, 0.68f, 0.48f);
            Color hedgeCol = new Color(0.16f, 0.34f, 0.15f);

            for (int iz = 0; iz < perSide; iz++)
            {
                float vz = iz / (float)segs;
                float z = Mathf.Lerp(mid.z - halfExtent, mid.z + halfExtent, vz);
                for (int ix = 0; ix < perSide; ix++)
                {
                    float ux = ix / (float)segs;
                    float x = Mathf.Lerp(mid.x - halfExtent, mid.x + halfExtent, ux);

                    float hill = (SceneryNoise.Fbm2D(x * 0.0028f + 7.1f, z * 0.0028f - 4.3f, 2, seed + 19) - 0.5f) * 14f;
                    // Carve gentle valley along the winding river path!
                    float riverCenterX = mid.x + Mathf.Sin((z - mid.z) * 0.0042f + 0.8f) * 145f + (z - mid.z) * 0.24f;
                    float riverDist = Mathf.Abs(x - riverCenterX);
                    float riverDip = (1f - SceneryNoise.SmoothStep(18f, 52f, riverDist)) * 4.5f;
                    verts[iz * perSide + ix] = new Vector3(x, baseY + hill - riverDip, z);
                }
            }

            // Build patchwork field quads + raised dark-green hedgerows on field boundaries.
            for (int iz = 0; iz < segs; iz++)
            {
                for (int ix = 0; ix < segs; ix++)
                {
                    int p00 = iz * perSide + ix;
                    int p10 = p00 + 1;
                    int p01 = p00 + perSide;
                    int p11 = p01 + 1;

                    Vector3 v00 = verts[p00];
                    Vector3 v10 = verts[p10];
                    Vector3 v01 = verts[p01];
                    Vector3 v11 = verts[p11];
                    Vector3 cen = (v00 + v10 + v01 + v11) * 0.25f;

                    float riverCenterX = mid.x + Mathf.Sin((cen.z - mid.z) * 0.0042f + 0.8f) * 145f + (cen.z - mid.z) * 0.24f;
                    float riverDist = Mathf.Abs(cen.x - riverCenterX);

                    Color fc;
                    bool isRiver = riverDist < 20f;
                    if (isRiver)
                        fc = riverCol;
                    else if (riverDist < 31f)
                        fc = bankCol;
                    else
                    {
                        // Group 2x2 or 2x3 cells into clean rectangular patchwork farm plots!
                        int fx = ix / 2;
                        int fz = iz / 2;
                        int pick = Mathf.FloorToInt(SceneryNoise.Hash(fx * 17 + 3, fz * 23 + 7, seed + 101) * fieldPalette.Length) % fieldPalette.Length;
                        fc = fieldPalette[pick];
                    }

                    b.AddFlatQuad(v00, v01, v11, v10, fc, fc, fc, fc, normalUpBias: 0.45f);

                    // Raised dark hedgerows framing the rectangular patchwork field borders!
                    if (!isRiver && riverDist > 34f)
                    {
                        if ((ix % 2) == 0 && ix > 0 && ix < segs - 1)
                        {
                            GreenWorldMeshes.AddOrientedBeam(b, v00 + Vector3.up * 0.9f, v01 + Vector3.up * 0.9f, 1.35f, 1.25f, Palette.Darker(hedgeCol, 0.25f), hedgeCol, Vector3.up);
                        }
                        if ((iz % 2) == 0 && iz > 0 && iz < segs - 1)
                        {
                            GreenWorldMeshes.AddOrientedBeam(b, v00 + Vector3.up * 0.9f, v10 + Vector3.up * 0.9f, 1.35f, 1.25f, Palette.Darker(hedgeCol, 0.25f), hedgeCol, Vector3.up);
                        }
                    }
                }
            }

            // Scatter 14 compact miniature countryside villages (tiny low-poly cottages, barns & tree tufts) far below!
            Color cottageWall = new Color(0.92f, 0.89f, 0.80f);
            Color roofRed     = new Color(0.76f, 0.28f, 0.20f);
            Color roofThatch  = new Color(0.78f, 0.64f, 0.34f);
            Color treeCol     = new Color(0.22f, 0.46f, 0.20f);

            const int villages = 14;
            for (int v = 0; v < villages; v++)
            {
                float vx = mid.x + (SceneryNoise.Hash(v, seed, 31) - 0.5f) * (halfExtent * 1.45f);
                float vz = mid.z + (SceneryNoise.Hash(v, seed, 47) - 0.5f) * (halfExtent * 1.45f);
                float riverX = mid.x + Mathf.Sin((vz - mid.z) * 0.0042f + 0.8f) * 145f + (vz - mid.z) * 0.24f;
                if (Mathf.Abs(vx - riverX) < 38f) vx += (vx >= riverX ? 46f : -46f);

                float vy = baseY + (SceneryNoise.Fbm2D(vx * 0.0028f + 7.1f, vz * 0.0028f - 4.3f, 2, seed + 19) - 0.5f) * 14f;

                int houses = 5 + (v % 3);
                for (int h = 0; h < houses; h++)
                {
                    float a = (h / (float)houses) * (Mathf.PI * 2f) + v * 0.7f;
                    float rad = h == 0 ? 0f : (7.5f + SceneryNoise.Hash(v * 13 + h, seed, 59) * 10.5f);
                    float hx = vx + Mathf.Cos(a) * rad;
                    float hz = vz + Mathf.Sin(a) * rad;
                    float hw = 2.4f + (h % 2) * 0.9f;
                    float hd = 2.0f + ((h + 1) % 2) * 0.7f;
                    float hh = 2.6f + (h == 0 ? 1.4f : 0f);
                    Color rc = (h % 2 == 0) ? roofRed : roofThatch;

                    GreenWorldMeshes.AddAxisBox(b, hx - hw, hx + hw, vy - 1.5f, vy + hh, hz - hd, hz + hd, Palette.Darker(cottageWall, 0.22f), cottageWall, rc);
                    // Simple pitched roof block.
                    GreenWorldMeshes.AddAxisBox(b, hx - hw * 0.78f, hx + hw * 0.78f, vy + hh, vy + hh + 1.35f, hz - hd * 0.78f, hz + hd * 0.78f, Palette.Darker(rc, 0.22f), rc, Palette.Lighter(rc, 0.12f));
                }

                // Miniature village tree cluster.
                for (int t = 0; t < 4; t++)
                {
                    float ta = t * 1.57f + v * 0.9f;
                    Vector3 tp = new Vector3(vx + Mathf.Cos(ta) * 18f, vy + 2.4f, vz + Mathf.Sin(ta) * 18f);
                    FoliageMeshes.AddDiamondPuff(b, tp, new Vector3(3.4f, 3.0f, 3.4f), treeCol, Palette.Darker(treeCol, 0.28f), Palette.Lighter(treeCol, 0.16f));
                }
            }

            return b.ToMesh("SkyMeadowGroundBelow");
        }

        public static Mesh BuildSkyFactoryGroundBelow(Vector3 mid, float halfExtent, float baseY, int seed, bool glowPass)
        {
            var b = new SceneryMeshBuilder();
            Color groundDark  = new Color(0.16f, 0.18f, 0.22f);
            Color roadSteel   = new Color(0.24f, 0.27f, 0.32f);
            Color blockA      = new Color(0.24f, 0.28f, 0.34f);
            Color blockB      = new Color(0.30f, 0.34f, 0.40f);
            Color roofTeal    = new Color(0.16f, 0.42f, 0.48f);
            Color roofOrange  = new Color(0.66f, 0.34f, 0.16f);
            Color stackCol    = new Color(0.34f, 0.38f, 0.44f);
            Color steamBot    = new Color(0.60f, 0.66f, 0.74f);
            Color steamTop    = new Color(0.88f, 0.92f, 0.96f);

            const int grid = 14;
            float cellSpan = (halfExtent * 2f) / grid;

            if (!glowPass)
            {
                // Vast dark industrial concrete foundation slab far below.
                const int floorSegs = 12;
                float step = (halfExtent * 2f) / floorSegs;
                for (int iz = 0; iz < floorSegs; iz++)
                {
                    float z0 = mid.z - halfExtent + iz * step;
                    float z1 = z0 + step;
                    for (int ix = 0; ix < floorSegs; ix++)
                    {
                        float x0 = mid.x - halfExtent + ix * step;
                        float x1 = x0 + step;
                        Color c = ((ix + iz) & 1) == 0 ? groundDark : roadSteel;
                        b.AddFlatQuad(new Vector3(x0, baseY, z0), new Vector3(x0, baseY, z1),
                            new Vector3(x1, baseY, z1), new Vector3(x1, baseY, z0), c, c, c, c);
                    }
                }
            }

            // Sprawling industrial city blocks: factory halls, storage silos, tall chimneys & rising steam columns!
            for (int gz = 0; gz < grid; gz++)
            {
                for (int gx = 0; gx < grid; gx++)
                {
                    float cx = mid.x - halfExtent + (gx + 0.5f) * cellSpan;
                    float cz = mid.z - halfExtent + (gz + 0.5f) * cellSpan;
                    float hRoll = SceneryNoise.Hash(gx * 19 + 5, gz * 29 + 11, seed + 211);
                    if (hRoll < 0.14f) continue; // open highway/yard avenue

                    float bw = cellSpan * (0.28f + 0.14f * SceneryNoise.Hash(gx, gz, seed + 307));
                    float bd = cellSpan * (0.28f + 0.14f * SceneryNoise.Hash(gz, gx, seed + 353));
                    float bh = 7f + SceneryNoise.Hash(gx + gz * 7, seed, 409) * 18f;

                    if (glowPass)
                    {
                        if (hRoll > 0.55f)
                        {
                            // Glowing rooftop beacons & industrial furnace/window light bands visible through cloud gaps!
                            GreenWorldMeshes.AddAxisBox(b, cx - bw * 0.72f, cx + bw * 0.72f, baseY + bh - 2.2f, baseY + bh - 0.8f,
                                cz - bd - 0.3f, cz + bd + 0.3f, Color.white, Color.white, Color.white);
                        }
                        continue;
                    }

                    Color wallC = ((gx + gz) & 1) == 0 ? blockA : blockB;
                    Color topC  = hRoll > 0.78f ? roofOrange : (hRoll > 0.54f ? roofTeal : Palette.Lighter(wallC, 0.14f));
                    GreenWorldMeshes.AddAxisBox(b, cx - bw, cx + bw, baseY - 1f, baseY + bh, cz - bd, cz + bd, groundDark, wallC, topC);

                    // Saw-tooth roof ridges on larger factory city blocks.
                    if (hRoll > 0.40f)
                    {
                        GreenWorldMeshes.AddAxisBox(b, cx - bw * 0.85f, cx - bw * 0.10f, baseY + bh, baseY + bh + 3.6f, cz - bd * 0.85f, cz + bd * 0.85f, wallC, topC, Palette.Lighter(topC, 0.12f));
                        GreenWorldMeshes.AddAxisBox(b, cx + bw * 0.15f, cx + bw * 0.85f, baseY + bh, baseY + bh + 3.6f, cz - bd * 0.85f, cz + bd * 0.85f, wallC, topC, Palette.Lighter(topC, 0.12f));
                    }

                    // Tall industrial smokestacks with billowing steam plumes rising upward toward the skyway!
                    if (((gx * 3 + gz * 5) % 5) == 0)
                    {
                        float sx = cx + bw * 0.65f;
                        float sz = cz - bd * 0.55f;
                        float stackH = 26f + SceneryNoise.Hash(gx, gz, seed + 521) * 18f;
                        FoliageMeshes.AddCylinder(b, new Vector3(sx, baseY, sz), new Vector3(sx, baseY + stackH * 0.82f, sz),
                            3.2f, 2.0f, 7, groundDark, stackCol, false, false);
                        FoliageMeshes.AddCylinder(b, new Vector3(sx, baseY + stackH * 0.82f, sz), new Vector3(sx, baseY + stackH, sz),
                            2.05f, 1.85f, 7, roofOrange, roofOrange, true, false);

                        // 4 rising steam puffs drifting downwind up through the industrial mist!
                        for (int sp = 0; sp < 4; sp++)
                        {
                            float su = sp / 3f;
                            Vector3 pPos = new Vector3(sx + su * 14f, baseY + stackH + 3.5f + su * 18f, sz + su * 6f);
                            float sr = Mathf.Lerp(3.2f, 8.2f, su);
                            FoliageMeshes.AddDiamondPuff(b, pPos, new Vector3(sr * 1.15f, sr * 0.78f, sr),
                                Color.Lerp(steamBot, steamTop, 0.5f + su * 0.35f), steamBot, steamTop);
                        }
                    }
                }
            }

            return b.ToMesh(glowPass ? "SkyFactoryGroundGlow" : "SkyFactoryGroundBelow");
        }
    }
}
