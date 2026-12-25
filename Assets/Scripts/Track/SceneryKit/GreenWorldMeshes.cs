using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Cached procedural vertex-coloured theme sets for the four green worlds:
    ///   - Farm: red barn with white-trim gable roof &amp; big door, silo, round/square hay bales,
    ///     wooden windmill, water pump, unbranded tractor cart, split-rail &amp; picket fences, scarecrow.
    ///   - Forest: fallen logs, mossy boulders, tree stumps, log cabin, wooden footbridge.
    ///   - Swamp: gnarled mangroves with exposed roots &amp; hanging moss, half-sunk logs, boardwalk,
    ///     stilt shack, dead snags, lily-pad clusters, hanging moss curtains.
    ///   - SunnyMeadow: thatched stone cottages, pasture stone wall, picnic sets, ducks, bench/well.
    /// Zero religious symbols, zero flags, zero readable text. All props share SceneryLit.
    /// </summary>
    public static class GreenWorldMeshes
    {
        public const float FenceBayLength = 4.5f;
        public const float BoardwalkBayLength = 4.5f;
        public const float FootbridgeLength = 11.6f;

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
            string cacheKey = SceneryMeshBuilder.BakeSurfaces ? (key + "|R") : key;
            Mesh mesh;
            if (Cache.TryGetValue(cacheKey, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "GreenWorld_" + cacheKey;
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
        //  PUBLIC ACCESSORS
        // =====================================================================================

        // ---- Farm ----
        public static Mesh RedBarn(int variant) => GetOrCreate("RedBarn_" + Mod(variant, 2), () => BuildRedBarn(Mod(variant, 2)));
        public static Mesh FarmSilo(int variant) => GetOrCreate("FarmSilo_" + Mod(variant, 2), () => BuildFarmSilo(Mod(variant, 2)));
        public static Mesh HayBaleRound(int variant) => GetOrCreate("HayBaleRound_" + Mod(variant, 2), () => BuildHayBaleRound(Mod(variant, 2)));
        public static Mesh HayBaleSquare(int variant) => GetOrCreate("HayBaleSquare_" + Mod(variant, 2), () => BuildHayBaleSquare(Mod(variant, 2)));
        public static Mesh FarmWindmill() => GetOrCreate("FarmWindmill", BuildFarmWindmill);
        public static Mesh WaterPump() => GetOrCreate("WaterPump", BuildWaterPump);
        public static Mesh TractorCart(int variant) => GetOrCreate("TractorCart_" + Mod(variant, 2), () => BuildTractorCart(Mod(variant, 2)));
        public static Mesh SplitRailFence(int variant) => GetOrCreate("SplitRailFence_" + Mod(variant, 3), () => BuildSplitRailFence(Mod(variant, 3)));
        public static Mesh SplitRailEndPost() => GetOrCreate("SplitRailEndPost", BuildSplitRailEndPost);
        public static Mesh PicketFence(int variant) => GetOrCreate("PicketFence_" + Mod(variant, 3), () => BuildPicketFence(Mod(variant, 3)));
        public static Mesh PicketEndPost() => GetOrCreate("PicketEndPost", BuildPicketEndPost);
        public static Mesh Scarecrow(int variant) => GetOrCreate("Scarecrow_" + Mod(variant, 2), () => BuildScarecrow(Mod(variant, 2)));

        // ---- Forest ----
        public static Mesh FallenLog(int variant) => GetOrCreate("FallenLog_" + Mod(variant, 3), () => BuildFallenLog(Mod(variant, 3)));
        public static Mesh MossyBoulder(int variant) => GetOrCreate("MossyBoulder_" + Mod(variant, 4), () => BuildMossyBoulder(Mod(variant, 4)));
        public static Mesh TreeStump(int variant) => GetOrCreate("TreeStump_" + Mod(variant, 3), () => BuildTreeStump(Mod(variant, 3)));
        public static Mesh LogCabin(int variant) => GetOrCreate("LogCabin_" + Mod(variant, 2), () => BuildLogCabin(Mod(variant, 2)));
        public static Mesh WoodenFootbridge(int variant) => GetOrCreate("WoodenFootbridge_" + Mod(variant, 2), () => BuildWoodenFootbridge(Mod(variant, 2)));

        // ---- Swamp ----
        public static Mesh MangroveTree(int variant)
        {
            if (LightWorldHelper.IsLight) return MangroveTreeFar(variant);
            if (SceneryMeshBuilder.BakeSurfaces) return RealPlants.MangroveTree(Mod(variant, 4), far: false);
            return GetOrCreate("MangroveTree_" + Mod(variant, 4), () => BuildMangroveTree(Mod(variant, 4)));
        }
        public static Mesh MangroveTreeFar(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return RealPlants.MangroveTree(Mod(variant, 3), far: true);
            return GetOrCreate("MangroveTreeFar_" + Mod(variant, 3), () => BuildMangroveTreeFar(Mod(variant, 3)));
        }
        public static Mesh HalfSunkLog(int variant) => GetOrCreate("HalfSunkLog_" + Mod(variant, 3), () => BuildHalfSunkLog(Mod(variant, 3)));
        public static Mesh SwampLogBridge(int variant) => GetOrCreate("SwampLogBridge_" + Mod(variant, 2), () => BuildSwampLogBridge(Mod(variant, 2)));
        public static Mesh SwampBoardwalkSegment(int variant) => GetOrCreate("SwampBoardwalk_" + Mod(variant, 3), () => BuildSwampBoardwalkSegment(Mod(variant, 3)));
        public static Mesh StiltShack(int variant) => GetOrCreate("StiltShack_" + Mod(variant, 2), () => BuildStiltShack(Mod(variant, 2)));
        public static Mesh DeadSnag(int variant) => GetOrCreate("DeadSnag_" + Mod(variant, 3), () => BuildDeadSnag(Mod(variant, 3)));
        public static Mesh HangingMossCurtain(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return RealPlants.HangingMoss(Mod(variant, 2));
            return GetOrCreate("HangingMoss_" + Mod(variant, 2), () => BuildHangingMossCurtain(Mod(variant, 2)));
        }
        public static Mesh LilyPadCluster(int variant) => GetOrCreate("LilyPadCluster_" + Mod(variant, 3), () => BuildLilyPadCluster(Mod(variant, 3)));

        // ---- SunnyMeadow ----
        public static Mesh StoneCottage(int variant) => GetOrCreate("StoneCottage_" + Mod(variant, 2), () => BuildStoneCottage(Mod(variant, 2)));
        public static Mesh StoneWallSegment(int variant) => GetOrCreate("StoneWallSeg_" + Mod(variant, 3), () => BuildStoneWallSegment(Mod(variant, 3)));
        public static Mesh PicnicSet(int variant) => GetOrCreate("PicnicSet_" + Mod(variant, 2), () => BuildPicnicSet(Mod(variant, 2)));
        public static Mesh MeadowDuck(int variant) => GetOrCreate("MeadowDuck_" + Mod(variant, 2), () => BuildMeadowDuck(Mod(variant, 2)));
        public static Mesh MeadowWellOrBench(int variant) => GetOrCreate("MeadowWellOrBench_" + Mod(variant, 2), () => BuildMeadowWellOrBench(Mod(variant, 2)));

        // ---- Real-look-only storytelling props (zero colliders, used only when BakeSurfaces is active) ----
        internal static Mesh MeadowPlankBarn(int variant) => GetOrCreate("MeadowPlankBarn_" + Mod(variant, 2), () => BuildMeadowPlankBarnReal(Mod(variant, 2)));
        internal static Mesh MeadowFiveBarGate(int variant) => GetOrCreate("MeadowFiveBarGate_" + Mod(variant, 2), () => BuildMeadowFiveBarGateReal(Mod(variant, 2)));
        internal static Mesh MilkChurnCluster(int variant) => GetOrCreate("MilkChurns_" + Mod(variant, 2), () => BuildMilkChurnClusterReal(Mod(variant, 2)));
        internal static Mesh WoodenFarmCart(int variant) => GetOrCreate("WoodenFarmCart_" + Mod(variant, 2), () => BuildWoodenFarmCartReal(Mod(variant, 2)));
        internal static Mesh GrainSackStack(int variant) => GetOrCreate("GrainSackStack_" + Mod(variant, 2), () => BuildGrainSackStackReal(Mod(variant, 2)));
        internal static Mesh ForestLogPile(int variant) => GetOrCreate("ForestLogPile_" + Mod(variant, 2), () => BuildForestLogPileReal(Mod(variant, 2)));
        internal static Mesh SwampWoodenBoat(int variant) => GetOrCreate("SwampWoodenBoat_" + Mod(variant, 2), () => BuildSwampWoodenBoatReal(Mod(variant, 2)));
        internal static Mesh SwampCrocSign(int variant) => GetOrCreate("SwampCrocSign_" + Mod(variant, 2), () => BuildSwampCrocSignReal(Mod(variant, 2)));
        internal static Mesh SwampCrocSculpture(int variant) => GetOrCreate("SwampCrocSculpture_" + Mod(variant, 2), () => BuildSwampCrocSculptureReal(Mod(variant, 2)));
        internal static Mesh SwampMudBank(int variant) => GetOrCreate("SwampMudBank_" + Mod(variant, 3), () => BuildSwampMudBankReal(Mod(variant, 3)));
        internal static Mesh PorchLanternBulb() => GetOrCreate("PorchLanternBulb", BuildPorchLanternBulbReal);
        internal static Mesh ForestMushroomCluster(int variant) => GetOrCreate("ForestMushroom_" + Mod(variant, 3), () => BuildForestMushroomClusterReal(Mod(variant, 3)));
        internal static Mesh ForestRootClaw(int variant) => GetOrCreate("ForestRootClaw_" + Mod(variant, 2), () => BuildForestRootClawReal(Mod(variant, 2)));
        internal static Mesh ForestFallenBranch(int variant) => GetOrCreate("ForestFallenBranch_" + Mod(variant, 3), () => BuildForestFallenBranchReal(Mod(variant, 3)));
        internal static Mesh ForestPineConeCluster(int variant) => GetOrCreate("ForestPineCones_" + Mod(variant, 2), () => BuildForestPineConeClusterReal(Mod(variant, 2)));
        internal static Mesh ForestMossyStoneCluster(int variant) => GetOrCreate("ForestMossyStones_" + Mod(variant, 3), () => BuildForestMossyStoneClusterReal(Mod(variant, 3)));
        internal static Mesh MeadowMolehillCluster(int variant) => GetOrCreate("MeadowMolehills_" + Mod(variant, 2), () => BuildMeadowMolehillClusterReal(Mod(variant, 2)));
        internal static Mesh MeadowFieldStoneCluster(int variant) => GetOrCreate("MeadowFieldStones_" + Mod(variant, 2), () => BuildMeadowFieldStoneClusterReal(Mod(variant, 2)));
        internal static Mesh SwampWaterRoots(int variant) => GetOrCreate("SwampWaterRoots_" + Mod(variant, 3), () => BuildSwampWaterRootsReal(Mod(variant, 3)));
        internal static Mesh SwampDeadBranch(int variant) => GetOrCreate("SwampDeadBranch_" + Mod(variant, 2), () => BuildSwampDeadBranchReal(Mod(variant, 2)));

        // =====================================================================================
        //  SHARED WATER SURFACE MESH BUILDERS (ponds & decorative woodland stream)
        // =====================================================================================

        public static Mesh BuildPondWaterMesh(GreenWorldLayout.PondSite pond, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildPondWaterMeshReal(pond, seed);

            const int segs = 22;
            float rx = pond.RadiusX * 1.28f;
            float rz = pond.RadiusZ * 1.28f;
            float cosY = Mathf.Cos(pond.YawRad);
            float sinY = Mathf.Sin(pond.YawRad);

            var verts = new Vector3[segs + 1];
            var norms = new Vector3[segs + 1];
            var uvs = new Vector2[segs + 1];
            var tris = new int[segs * 3];

            verts[0] = new Vector3(pond.Center.x, pond.WaterY, pond.Center.z);
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int j = 0; j < segs; j++)
            {
                float ang = (j / (float)segs) * (Mathf.PI * 2f);
                float wobble = 0.10f * Mathf.Sin(ang * 3f + seed * 0.37f)
                             + 0.06f * Mathf.Cos(ang * 5f - seed * 0.19f);
                float lx = Mathf.Cos(ang) * rx * (1f + wobble);
                float lz = Mathf.Sin(ang) * rz * (1f + wobble);

                // Inverse of SamplePondFactor rotation (lx = dx*c + dz*s, lz = -dx*s + dz*c).
                float wx = pond.Center.x + lx * cosY - lz * sinY;
                float wz = pond.Center.z + lx * sinY + lz * cosY;

                verts[j + 1] = new Vector3(wx, pond.WaterY, wz);
                norms[j + 1] = new Vector3(Mathf.Sin(ang * 2f) * 0.015f, 1f, Mathf.Cos(ang * 2f) * 0.015f).normalized;
                uvs[j + 1] = new Vector2(0.5f + Mathf.Cos(ang) * 0.5f, 0.5f + Mathf.Sin(ang) * 0.5f);
            }

            // Upward (+Y) winding: (0, jNext+1, j+1).
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[j * 3 + 0] = 0;
                tris[j * 3 + 1] = jNext + 1;
                tris[j * 3 + 2] = j + 1;
            }

            var mesh = new Mesh { name = "PondWater" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildStreamWaterMesh(GreenWorldLayout.StreamPath stream)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildStreamWaterMeshReal(stream);

            var pts = stream.Points;
            if (pts == null || pts.Length < 2) return null;

            int n = pts.Length;
            float hw = stream.HalfWidth * 1.45f;
            var verts = new Vector3[n * 2];
            var norms = new Vector3[n * 2];
            var uvs = new Vector2[n * 2];
            var tris = new int[(n - 1) * 6];

            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 fwd = i == 0 ? pts[1] - pts[0]
                    : (i == n - 1 ? pts[n - 1] - pts[n - 2] : pts[i + 1] - pts[i - 1]);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                float taper = (i == 0 || i == n - 1) ? 0.55f : 1.0f;
                Vector3 c = new Vector3(pts[i].x, pts[i].y - 0.26f, pts[i].z);
                verts[i * 2 + 0] = c - right * (hw * taper);
                verts[i * 2 + 1] = c + right * (hw * taper);
                norms[i * 2 + 0] = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;
                uvs[i * 2 + 0] = new Vector2(0f, dist * 0.1f);
                uvs[i * 2 + 1] = new Vector2(1f, dist * 0.1f);
                if (i < n - 1) dist += Vector3.Distance(pts[i], pts[i + 1]);
            }

            int t = 0;
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 2;
                int b = i * 2 + 1;
                int c = (i + 1) * 2;
                int d = (i + 1) * 2 + 1;
                // Cross(c-a, b-a) = Cross(+fwd, +right) = +Y!
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }

            var mesh = new Mesh { name = "ForestStreamWater" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds one unified static flat water-surface mesh covering all braided Swamp water
        /// channels, marsh pools and hero lily-pad ponds across the infield and outer marshland.
        /// Tucks cleanly underneath dry island shores at <c>baseY - 0.10 - SwampWaterOffsetBelowFlat</c>
        /// while staying strictly clear of the race track and shortcuts.
        /// </summary>
        public static Mesh BuildSwampWaterNetworkMesh(TrackField field, List<GreenWorldLayout.PondSite> ponds, int seed)
        {
            if (field == null) return null;

            const float pad = 165f;
            float step = LightWorldHelper.IsLight ? 14.0f : 7.5f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            int nx = Mathf.Max(4, Mathf.CeilToInt((maxX - minX) / step) + 1);
            int nz = Mathf.Max(4, Mathf.CeilToInt((maxZ - minZ) / step) + 1);
            float dxStep = (maxX - minX) / (nx - 1);
            float dzStep = (maxZ - minZ) / (nz - 1);

            int total = nx * nz;
            var wy = new float[total];
            var wetFlag = new bool[total];
            var safeFlag = new bool[total];
            var remap = new int[total];
            for (int i = 0; i < total; i++) remap[i] = -1;

            float roadSafeMin = field.HalfWidth + 4.5f;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = minZ + iz * dzStep;
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = minX + ix * dxStep;
                    int idx = row + ix;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(x, z, out dist, out baseY, out nearWp);
                    wy[idx] = (baseY - 0.10f) - GreenWorldLayout.SwampWaterOffsetBelowFlat;

                    if (dist <= roadSafeMin || dist > 205f) continue;

                    float scY;
                    if (field.QueryShortcut(x, z, out scY) < 6.5f) continue;

                    safeFlag[idx] = true;

                    float wet = GreenWorldLayout.SampleSwampWetness(x, z, seed);
                    bool inWater = wet > 0.22f;
                    if (!inWater && ponds != null)
                    {
                        for (int p = 0; p < ponds.Count; p++)
                        {
                            if (GreenWorldLayout.SamplePondFactor(ponds[p], x, z, rimFeather: 2.6f, seed: seed + p * 97) > 0.10f)
                            {
                                inWater = true;
                                break;
                            }
                        }
                    }
                    wetFlag[idx] = inWater;
                }
            }

            var verts = new List<Vector3>(total / 2);
            var norms = new List<Vector3>(total / 2);
            var uvs = new List<Vector2>(total / 2);
            bool realWater = SceneryMeshBuilder.BakeSurfaces;
            var cols = realWater ? new List<Color>(total / 2) : null;
            var tris = new List<int>(total * 3);

            for (int iz = 0; iz < nz - 1; iz++)
            {
                int r0 = iz * nx;
                int r1 = r0 + nx;
                for (int ix = 0; ix < nx - 1; ix++)
                {
                    int i00 = r0 + ix;
                    int i10 = i00 + 1;
                    int i01 = r1 + ix;
                    int i11 = i01 + 1;

                    if (!safeFlag[i00] || !safeFlag[i10] || !safeFlag[i01] || !safeFlag[i11]) continue;
                    if (!wetFlag[i00] && !wetFlag[i10] && !wetFlag[i01] && !wetFlag[i11]) continue;

                    int v00 = GetOrEmitWaterVert(i00, ix, iz, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs, cols, ponds, seed);
                    int v10 = GetOrEmitWaterVert(i10, ix + 1, iz, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs, cols, ponds, seed);
                    int v01 = GetOrEmitWaterVert(i01, ix, iz + 1, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs, cols, ponds, seed);
                    int v11 = GetOrEmitWaterVert(i11, ix + 1, iz + 1, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs, cols, ponds, seed);

                    // Verified upward (+Y) winding matching TrackTerrain.BuildChunkMesh.
                    tris.Add(v00); tris.Add(v01); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v10);
                }
            }

            if (tris.Count == 0) return null;

            var mesh = new Mesh { name = realWater ? "SwampWaterNetwork_R" : "SwampWaterNetwork" };
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            if (cols != null)
                mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static int GetOrEmitWaterVert(int gridIdx, int ix, int iz, float minX, float minZ,
                                      float dxStep, float dzStep, float[] wy, int[] remap,
                                      List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs,
                                      List<Color> cols, List<GreenWorldLayout.PondSite> ponds, int seed)
        {
            int existing = remap[gridIdx];
            if (existing >= 0) return existing;

            int vIdx = verts.Count;
            remap[gridIdx] = vIdx;
            float wx = minX + ix * dxStep;
            float wz = minZ + iz * dzStep;
            verts.Add(new Vector3(wx, wy[gridIdx], wz));
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(wx * 0.04f, wz * 0.04f));
            if (cols != null)
            {
                float wet = GreenWorldLayout.SampleSwampWetness(wx, wz, seed);
                if (ponds != null)
                {
                    for (int p = 0; p < ponds.Count; p++)
                    {
                        float pf = GreenWorldLayout.SamplePondFactor(ponds[p], wx, wz, rimFeather: 2.0f, seed: seed + p * 97);
                        if (pf > wet) wet = pf;
                    }
                }
                float depth = SceneryNoise.SmoothStep(0.18f, 0.78f, wet);
                float edgeFoam = (1f - SceneryNoise.SmoothStep(0.15f, 0.42f, wet)) * 0.22f;
                // R = depth, G = soft marsh bank scum/edge, B = 0.78 muddy brown bayou tint, A = 0 calm water.
                cols.Add(new Color(depth, edgeFoam, Mathf.Lerp(0.68f, 0.84f, depth), 0f));
            }
            return vIdx;
        }

        // =====================================================================================
        //  1. FARM SET — Barn, Silo, Hay Bales, Windmill, Water Pump, Tractor Cart, Fences, Scarecrow
        // =====================================================================================

        static Mesh BuildRedBarn(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildRedBarnReal(variant);
            var b = new SceneryMeshBuilder();

            Color barnRed    = variant == 0 ? new Color(0.68f, 0.17f, 0.14f) : new Color(0.62f, 0.16f, 0.13f);
            Color barnRedAO  = new Color(0.36f, 0.08f, 0.07f);
            Color barnRedSun = new Color(0.78f, 0.24f, 0.18f);
            Color trimWhite  = new Color(0.92f, 0.90f, 0.85f);
            Color trimShd    = new Color(0.68f, 0.66f, 0.60f);
            Color stoneBase  = new Color(0.46f, 0.44f, 0.40f);
            Color stoneDark  = new Color(0.27f, 0.25f, 0.23f);
            Color roofDark   = new Color(0.23f, 0.24f, 0.27f);
            Color roofLight  = new Color(0.35f, 0.36f, 0.40f);
            Color doorRecess = new Color(0.14f, 0.10f, 0.08f);

            float w = variant == 0 ? 11.2f : 10.6f;
            float d = variant == 0 ? 13.6f : 12.8f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = 5.1f;
            float peakH = 9.2f;

            // Stone plinth foundation sunk -0.60 m so sloped pasture never exposes underside.
            AddAxisBox(b, -hw - 0.18f, hw + 0.18f, -0.60f, 0.68f, -hd - 0.18f, hd + 0.18f, stoneDark, stoneBase, stoneBase);

            // Main red barn body (4 vertical plank sections per side for subtle board variation).
            AddAxisBox(b, -hw, hw, 0.65f, wallH, -hd, hd, barnRedAO, barnRed, barnRedSun);

            // Crisp white corner trim boards on all 4 vertical corners.
            const float cb = 0.24f;
            AddAxisBox(b, -hw - 0.07f, -hw + cb, 0.65f, wallH + 0.05f,  hd - cb,  hd + 0.07f, trimShd, trimWhite, trimWhite);
            AddAxisBox(b,  hw - cb,  hw + 0.07f, 0.65f, wallH + 0.05f,  hd - cb,  hd + 0.07f, trimShd, trimWhite, trimWhite);
            AddAxisBox(b, -hw - 0.07f, -hw + cb, 0.65f, wallH + 0.05f, -hd - 0.07f, -hd + cb, trimShd, trimWhite, trimWhite);
            AddAxisBox(b,  hw - cb,  hw + 0.07f, 0.65f, wallH + 0.05f, -hd - 0.07f, -hd + cb, trimShd, trimWhite, trimWhite);

            // Front (+Z) & back (-Z) triangular red gable ends + steep overhanging slate gable roof with white fascia trim.
            AddGableRoofWithTrim(b, hw, hd, wallH, peakH, overhangX: 0.68f, overhangZ: 0.58f,
                barnRed, barnRedAO, roofDark, roofLight, trimWhite, trimShd);

            // BIG DOUBLE BARN DOOR on front (+Z) with dark recess, white surround frame & iconic white X-braces!
            float doorHW = 2.45f;
            float doorTop = 4.15f;
            // White outer door frame
            AddAxisBox(b, -doorHW - 0.22f, doorHW + 0.22f, 0.62f, doorTop + 0.22f, hd - 0.04f, hd + 0.16f, trimShd, trimWhite, trimWhite);
            // Red recessed door panels with dark center seam
            AddAxisBox(b, -doorHW, -0.05f, 0.62f, doorTop, hd + 0.02f, hd + 0.19f, barnRedAO, barnRed, barnRedSun);
            AddAxisBox(b,  0.05f,  doorHW, 0.62f, doorTop, hd + 0.02f, hd + 0.19f, barnRedAO, barnRed, barnRedSun);
            AddFacadeQuad(b, -0.06f, 0.06f, 0.62f, doorTop, hd + 0.21f, doorRecess, doorRecess);
            // Crisp white X-bracing across both leaves of the big barn door
            for (int leaf = -1; leaf <= 1; leaf += 2)
            {
                float x0 = leaf < 0 ? -doorHW + 0.12f : 0.12f;
                float x1 = leaf < 0 ? -0.12f : doorHW - 0.12f;
                AddOrientedBeam(b, new Vector3(x0, 0.78f, hd + 0.23f), new Vector3(x1, doorTop - 0.14f, hd + 0.23f),
                    0.09f, 0.04f, trimShd, trimWhite, Vector3.forward);
                AddOrientedBeam(b, new Vector3(x1, 0.78f, hd + 0.23f), new Vector3(x0, doorTop - 0.14f, hd + 0.23f),
                    0.09f, 0.04f, trimShd, trimWhite, Vector3.forward);
            }

            // White-trimmed upper hayloft window on the front gable.
            AddAxisBox(b, -1.10f, 1.10f, 5.45f, 7.15f, hd - 0.04f, hd + 0.16f, trimShd, trimWhite, trimWhite);
            AddFacadeQuad(b, -0.88f, 0.88f, 5.65f, 6.95f, hd + 0.18f, doorRecess, new Color(0.24f, 0.17f, 0.12f));
            // Small projecting hay-hoist ridge beam above loft!
            AddAxisBox(b, -0.14f, 0.14f, peakH - 0.55f, peakH - 0.26f, hd - 0.1f, hd + 1.15f, trimShd, trimWhite, trimWhite);

            // Side white-framed windows (3 per flank).
            for (int side = -1; side <= 1; side += 2)
            {
                if (variant == 1 && side > 0) continue; // variant 1 puts lean-to shed on +X
                float sx = side * hw;
                for (int wIdx = -1; wIdx <= 1; wIdx++)
                {
                    float wz = wIdx * 3.6f;
                    float x0 = side > 0 ? sx - 0.04f : sx - 0.14f;
                    float x1 = side > 0 ? sx + 0.14f : sx + 0.04f;
                    AddAxisBox(b, x0, x1, 2.25f, 3.65f, wz - 0.72f, wz + 0.72f, trimShd, trimWhite, trimWhite);
                    float gx = side > 0 ? sx + 0.16f : sx - 0.16f;
                    if (side > 0)
                        b.AddFlatQuad(new Vector3(gx, 2.42f, wz - 0.54f), new Vector3(gx, 3.48f, wz - 0.54f),
                            new Vector3(gx, 3.48f, wz + 0.54f), new Vector3(gx, 2.42f, wz + 0.54f),
                            doorRecess, doorRecess, doorRecess, doorRecess);
                    else
                        b.AddFlatQuad(new Vector3(gx, 2.42f, wz + 0.54f), new Vector3(gx, 3.48f, wz + 0.54f),
                            new Vector3(gx, 3.48f, wz - 0.54f), new Vector3(gx, 2.42f, wz - 0.54f),
                            doorRecess, doorRecess, doorRecess, doorRecess);
                }
            }

            // Rectangular louvered roof vent cupola on variant 0; side lean-to equipment shed on variant 1.
            if (variant == 0)
            {
                AddAxisBox(b, -1.05f, 1.05f, peakH - 0.45f, peakH + 1.15f, -1.05f, 1.05f, barnRedAO, trimWhite, trimWhite);
                AddAxisBox(b, -1.30f, 1.30f, peakH + 1.10f, peakH + 1.55f, -1.30f, 1.30f, roofDark, roofLight, roofLight);
            }
            else
            {
                // Side lean-to equipment shed (+X side) with sloped roof and white fascia.
                float sMinX = hw - 0.10f;
                float sMaxX = hw + 3.4f;
                AddAxisBox(b, sMinX, sMaxX, -0.50f, 3.15f, -hd + 0.8f, hd - 0.8f, barnRedAO, barnRed, barnRedSun);
                Vector3 a0 = new Vector3(sMinX, 4.45f, -hd + 0.5f);
                Vector3 a1 = new Vector3(sMinX, 4.45f,  hd - 0.5f);
                Vector3 b0 = new Vector3(sMaxX + 0.45f, 3.00f, -hd + 0.5f);
                Vector3 b1 = new Vector3(sMaxX + 0.45f, 3.00f,  hd - 0.5f);
                // Top slope (+X, +Y): Cross(a1-a0, b1-a0) = Cross(+Z, +X-Y) = (+Y, +X) -> OUTWARD!
                b.AddFlatQuad(a0, a1, b1, b0, roofLight, roofLight, roofDark, roofDark);
                // Close front (+Z) and back (-Z) lean-to gable cheeks cleanly.
                float shedZ = hd - 0.8f;
                b.AddFlatTriangle(new Vector3(sMaxX, 3.15f,  shedZ), new Vector3(sMinX, 4.42f,  shedZ), new Vector3(sMinX, 3.15f,  shedZ), barnRedAO, barnRed, barnRedAO);
                b.AddFlatTriangle(new Vector3(sMinX, 3.15f, -shedZ), new Vector3(sMinX, 4.42f, -shedZ), new Vector3(sMaxX, 3.15f, -shedZ), barnRedAO, barnRed, barnRedAO);
            }

            return b.ToMesh("RedBarn_" + variant);
        }

        static Mesh BuildFarmSilo(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildFarmSiloReal(variant);
            var b = new SceneryMeshBuilder();
            Color wallMain = variant == 0 ? new Color(0.80f, 0.77f, 0.70f) : new Color(0.58f, 0.25f, 0.17f);
            Color wallAO   = Palette.Darker(wallMain, 0.36f);
            Color hoopCol  = new Color(0.28f, 0.30f, 0.33f);
            Color domeDark = variant == 0 ? new Color(0.46f, 0.50f, 0.54f) : new Color(0.24f, 0.25f, 0.28f);
            Color domeSun  = variant == 0 ? new Color(0.72f, 0.75f, 0.78f) : new Color(0.38f, 0.40f, 0.44f);

            float r = variant == 0 ? 2.55f : 2.35f;
            float bodyH = variant == 0 ? 11.4f : 10.2f;
            const int segs = 10;

            // Main cylindrical silo tower sunk -0.60 m.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.60f, 0f), new Vector3(0f, 2.2f, 0f), r * 1.03f, r, segs, wallAO, wallMain, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 2.2f, 0f), new Vector3(0f, bodyH, 0f), r, r * 0.98f, segs, wallMain, Palette.Lighter(wallMain, 0.08f), false, false);

            // Horizontal steel tension hoops wrapping the cylinder.
            for (int h = 0; h < 5; h++)
            {
                float hy = 1.6f + h * ((bodyH - 2.6f) / 4f);
                FoliageMeshes.AddCylinder(b, new Vector3(0f, hy, 0f), new Vector3(0f, hy + 0.16f, 0f),
                    r + 0.07f, r + 0.07f, segs, hoopCol, hoopCol, false, false);
            }

            // Rounded metal dome cap (2-tier dome + tiny vent cap).
            FoliageMeshes.AddCylinder(b, new Vector3(0f, bodyH - 0.05f, 0f), new Vector3(0f, bodyH + 1.35f, 0f),
                r + 0.12f, r * 0.66f, segs, domeDark, domeSun, false, false);
            FoliageMeshes.AddCylinder(b, new Vector3(0f, bodyH + 1.35f, 0f), new Vector3(0f, bodyH + 2.25f, 0f),
                r * 0.66f, 0.18f, segs, domeSun, Palette.Lighter(domeSun, 0.14f), true, false);

            // Exterior discharge chute column running down the +Z face.
            AddAxisBox(b, -0.52f, 0.52f, -0.45f, bodyH - 0.4f, r - 0.18f, r + 0.58f, wallAO, wallMain, domeSun);

            return b.ToMesh("FarmSilo_" + variant);
        }

        static Mesh BuildHayBaleRound(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildHayBaleRoundReal(variant);
            var b = new SceneryMeshBuilder();
            Color strawDark = new Color(0.56f, 0.43f, 0.16f);
            Color strawMid  = new Color(0.79f, 0.64f, 0.25f);
            Color strawSun  = new Color(0.90f, 0.77f, 0.36f);

            if (variant == 0)
            {
                AddSingleRoundBale(b, new Vector3(0f, 0.80f, 0f), 0.88f, 1.55f, strawDark, strawMid, strawSun);
            }
            else
            {
                // Scenic 3-bale harvest stack (2 base + 1 perched on top).
                AddSingleRoundBale(b, new Vector3(-0.92f, 0.78f, 0.04f), 0.85f, 1.50f, strawDark, strawMid, strawSun);
                AddSingleRoundBale(b, new Vector3( 0.92f, 0.78f, -0.05f), 0.85f, 1.50f, strawDark, strawMid, strawSun);
                AddSingleRoundBale(b, new Vector3( 0.02f, 2.22f, 0.02f), 0.82f, 1.46f, strawDark, strawMid, strawSun);
            }
            return b.ToMesh("HayBaleRound_" + variant);
        }

        static void AddSingleRoundBale(SceneryMeshBuilder b, Vector3 center, float radius, float length,
                                       Color dark, Color mid, Color sun)
        {
            const int segs = 8;
            float hl = length * 0.5f;
            var front = new Vector3[segs];
            var back = new Vector3[segs];
            var colRing = new Color[segs];

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                front[j] = center + new Vector3(ca * radius, sa * radius, hl);
                back[j]  = center + new Vector3(ca * radius, sa * radius, -hl);
                colRing[j] = sa > 0.25f ? sun : (sa < -0.25f ? dark : mid);
            }

            Vector3 fc = center + Vector3.forward * hl;
            Vector3 bc = center - Vector3.forward * hl;
            Color endCore = Palette.Darker(mid, 0.24f);

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                // Side quad: at a=0 (+X): back->front is +Z, j->jNext is +Y. Cross(+Y, +Z) = +X (OUTWARD!).
                b.AddFlatQuad(back[j], back[jNext], front[jNext], front[j], colRing[j], colRing[jNext], colRing[jNext], colRing[j]);
                // +Z front cap: Cross(front[j]-fc, front[jNext]-fc) = Cross(+X, +Y) = +Z (OUTWARD!).
                b.AddFlatTriangle(fc, front[j], front[jNext], endCore, colRing[j], colRing[jNext]);
                // -Z back cap: Cross(back[jNext]-bc, back[j]-bc) = Cross(+Y, +X) = -Z (OUTWARD!).
                b.AddFlatTriangle(bc, back[jNext], back[j], endCore, colRing[jNext], colRing[j]);
            }
        }

        static Mesh BuildHayBaleSquare(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildHayBaleSquareReal(variant);
            var b = new SceneryMeshBuilder();
            Color strawDark = new Color(0.55f, 0.42f, 0.16f);
            Color strawMid  = new Color(0.80f, 0.65f, 0.26f);
            Color strawSun  = new Color(0.91f, 0.78f, 0.38f);
            Color twine     = new Color(0.38f, 0.26f, 0.14f);

            if (variant == 0)
            {
                AddSingleSquareBale(b, Vector3.zero, 1.35f, 0.78f, 0.85f, strawDark, strawMid, strawSun, twine);
            }
            else
            {
                AddSingleSquareBale(b, new Vector3(-0.74f, 0.0f,  0.00f), 1.36f, 0.76f, 0.84f, strawDark, strawMid, strawSun, twine);
                AddSingleSquareBale(b, new Vector3( 0.72f, 0.0f,  0.08f), 1.36f, 0.76f, 0.84f, strawDark, strawMid, strawSun, twine);
                AddSingleSquareBale(b, new Vector3(-0.08f, 0.0f, -0.92f), 1.36f, 0.76f, 0.84f, strawDark, strawMid, strawSun, twine);
                AddSingleSquareBale(b, new Vector3(-0.04f, 0.74f, -0.14f), 1.34f, 0.74f, 0.82f, strawDark, strawMid, strawSun, twine);
            }
            return b.ToMesh("HayBaleSquare_" + variant);
        }

        static void AddSingleSquareBale(SceneryMeshBuilder b, Vector3 basePos, float w, float h, float d,
                                        Color dark, Color mid, Color sun, Color twine)
        {
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            AddAxisBox(b, basePos.x - hw, basePos.x + hw, basePos.y - 0.06f, basePos.y + h, basePos.z - hd, basePos.z + hd, dark, mid, sun);
            // Two crisp binding twine loops around the bale.
            for (int k = -1; k <= 1; k += 2)
            {
                float tx = basePos.x + k * (hw * 0.48f);
                AddAxisBox(b, tx - 0.03f, tx + 0.03f, basePos.y - 0.02f, basePos.y + h + 0.02f,
                    basePos.z - hd - 0.02f, basePos.z + hd + 0.02f, twine, twine, twine);
            }
        }

        static Mesh BuildFarmWindmill()
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildFarmWindmillReal();
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.28f, 0.21f, 0.14f);
            Color woodMid   = new Color(0.48f, 0.37f, 0.25f);
            Color woodLight = new Color(0.62f, 0.50f, 0.36f);
            Color steelDark = new Color(0.42f, 0.45f, 0.48f);
            Color steelSun  = new Color(0.76f, 0.79f, 0.81f);
            Color vaneRed   = new Color(0.72f, 0.22f, 0.16f);

            const float towerH = 10.2f;
            const float botOff = 1.65f;
            const float topOff = 0.42f;

            // 4 tapered wooden A-frame legs sunk -0.60 m.
            Vector2[] corners =
            {
                new Vector2(-1f, -1f), new Vector2( 1f, -1f),
                new Vector2( 1f,  1f), new Vector2(-1f,  1f)
            };
            for (int c = 0; c < 4; c++)
            {
                Vector3 p0 = new Vector3(corners[c].x * botOff, -0.60f, corners[c].y * botOff);
                Vector3 p1 = new Vector3(corners[c].x * topOff, towerH, corners[c].y * topOff);
                AddOrientedBeam(b, p0, p1, 0.11f, 0.11f, woodDark, woodMid, Vector3.right);
            }

            // 3 tiers of horizontal girts + X-bracing on two opposite faces.
            float[] tierYs = { 2.6f, 5.4f, 8.2f };
            for (int t = 0; t < tierYs.Length; t++)
            {
                float u = (tierYs[t] + 0.60f) / (towerH + 0.60f);
                float off = Mathf.Lerp(botOff, topOff, u);
                for (int c = 0; c < 4; c++)
                {
                    int cn = (c + 1) % 4;
                    Vector3 a = new Vector3(corners[c].x * off, tierYs[t], corners[c].y * off);
                    Vector3 e = new Vector3(corners[cn].x * off, tierYs[t], corners[cn].y * off);
                    AddOrientedBeam(b, a, e, 0.065f, 0.075f, woodDark, woodLight, Vector3.up);
                }
            }

            // Small wooden service platform & gearbox head.
            AddAxisBox(b, -0.82f, 0.82f, towerH - 0.12f, towerH + 0.14f, -0.82f, 0.82f, woodDark, woodMid, woodLight);
            AddAxisBox(b, -0.26f, 0.26f, towerH + 0.14f, towerH + 0.95f, -0.45f, 0.55f, steelDark, steelSun, steelSun);

            // Central water pump pipe descending to ground.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.50f, 0f), new Vector3(0f, towerH + 0.4f, 0f),
                0.08f, 0.08f, 5, steelDark, steelSun, false, false);

            // Rudder tail boom & red-tipped tail vane extending toward -Z (pure shape, no text).
            Vector3 hub = new Vector3(0f, towerH + 0.72f, 0.95f);
            AddOrientedBeam(b, new Vector3(0f, towerH + 0.72f, -0.25f), new Vector3(0f, towerH + 0.78f, -2.85f),
                0.06f, 0.08f, steelDark, steelSun, Vector3.up);
            AddAxisBox(b, -0.05f, 0.05f, towerH + 0.28f, towerH + 1.48f, -3.55f, -2.25f, Palette.Darker(vaneRed, 0.3f), vaneRed, vaneRed);

            // Iconic 10-blade galvanized/wooden radial windmill wheel facing +Z!
            FoliageMeshes.AddCylinder(b, hub - Vector3.forward * 0.55f, hub + Vector3.forward * 0.22f,
                0.24f, 0.20f, 6, steelDark, steelSun, true, true);
            const int blades = 10;
            const float wheelR = 2.35f;
            for (int i = 0; i < blades; i++)
            {
                float a = (i / (float)blades) * (Mathf.PI * 2f) + 0.18f;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 perp = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                Vector3 bIn = hub + dir * 0.42f;
                Vector3 bOut = hub + dir * wheelR;

                // Angled fan vane quad (double-sided so it reads cleanly from both sides!).
                Vector3 twist = Vector3.forward * 0.14f;
                Vector3 p0L = bIn - perp * 0.12f - twist * 0.5f;
                Vector3 p0R = bIn + perp * 0.12f + twist * 0.5f;
                Vector3 p1L = bOut - perp * 0.34f - twist;
                Vector3 p1R = bOut + perp * 0.34f + twist;

                Color cIn = (i % 2 == 0) ? steelDark : woodMid;
                Color cOut = (i % 2 == 0) ? steelSun : woodLight;
                b.AddFlatQuad(p0L, p1L, p1R, p0R, cIn, cOut, cOut, cIn);
                b.AddFlatQuad(p0R, p1R, p1L, p0L, cIn, cIn, cIn, cIn);
            }

            return b.ToMesh("FarmWindmill");
        }

        static Mesh BuildWaterPump()
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildWaterPumpReal();
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.28f, 0.20f, 0.13f);
            Color woodMid   = new Color(0.50f, 0.37f, 0.24f);
            Color woodSun   = new Color(0.64f, 0.50f, 0.34f);
            Color pumpGreen = new Color(0.18f, 0.40f, 0.26f);
            Color pumpDark  = new Color(0.10f, 0.23f, 0.15f);
            Color waterCol  = new Color(0.22f, 0.46f, 0.54f);

            // Weathered plank well platform sunk slightly into ground.
            AddAxisBox(b, -0.75f, 0.75f, -0.25f, 0.18f, -0.75f, 0.75f, woodDark, woodMid, woodSun);

            // Cast-iron hand water pump column, domed cap, spout & lever handle.
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.16f, 0f), new Vector3(0f, 1.38f, 0f), 0.16f, 0.12f, 6, pumpDark, pumpGreen, true, false);
            AddOrientedBeam(b, new Vector3(0f, 0.96f, 0.10f), new Vector3(0f, 0.84f, 0.62f), 0.06f, 0.06f, pumpDark, pumpGreen, Vector3.up);
            AddOrientedBeam(b, new Vector3(0f, 1.18f, -0.08f), new Vector3(0f, 1.56f, -0.82f), 0.04f, 0.04f, pumpDark, pumpGreen, Vector3.up);

            // Wooden water trough sitting in front (+Z) filled with clear cool water.
            AddAxisBox(b, -0.85f, 0.85f, -0.15f, 0.66f, 0.55f, 1.48f, woodDark, woodMid, woodSun);
            b.AddFlatQuad(
                new Vector3(-0.74f, 0.68f, 0.65f), new Vector3(-0.74f, 0.68f, 1.38f),
                new Vector3( 0.74f, 0.68f, 1.38f), new Vector3( 0.74f, 0.68f, 0.65f),
                waterCol, waterCol, Palette.Lighter(waterCol, 0.18f), Palette.Lighter(waterCol, 0.18f));

            return b.ToMesh("WaterPump");
        }

        static Mesh BuildTractorCart(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildTractorCartReal(variant);
            var b = new SceneryMeshBuilder();
            // Simple chunky unbranded retro farm tractor (variant 0: green + hay trailer; variant 1: muted denim-blue solo).
            Color bodyMain = variant == 0 ? new Color(0.22f, 0.45f, 0.22f) : new Color(0.24f, 0.40f, 0.56f);
            Color bodyDark = Palette.Darker(bodyMain, 0.36f);
            Color bodySun  = Palette.Lighter(bodyMain, 0.14f);
            Color tyreDark = new Color(0.14f, 0.14f, 0.15f);
            Color tyreMid  = new Color(0.22f, 0.22f, 0.24f);
            Color rimCol   = new Color(0.84f, 0.72f, 0.26f);
            Color ironDark = new Color(0.20f, 0.21f, 0.23f);

            // Chassis & engine hood (+Z is forward).
            AddAxisBox(b, -0.58f, 0.58f, 0.52f, 1.02f, -1.05f, 1.35f, ironDark, bodyDark, bodyMain);
            AddAxisBox(b, -0.44f, 0.44f, 1.02f, 1.62f, -0.10f, 1.32f, bodyDark, bodyMain, bodySun);
            // Grille nose + vertical exhaust stack.
            AddAxisBox(b, -0.40f, 0.40f, 0.68f, 1.56f, 1.30f, 1.42f, ironDark, ironDark, bodySun);
            FoliageMeshes.AddCylinder(b, new Vector3(0.32f, 1.55f, 0.68f), new Vector3(0.32f, 2.38f, 0.68f), 0.055f, 0.055f, 5, ironDark, tyreMid, true, false);
            // Seat, steering column & rear mudguards.
            AddAxisBox(b, -0.34f, 0.34f, 1.12f, 1.52f, -0.92f, -0.42f, ironDark, ironDark, bodyDark);
            AddOrientedBeam(b, new Vector3(0f, 1.25f, -0.05f), new Vector3(0f, 1.80f, -0.48f), 0.04f, 0.04f, ironDark, tyreMid, Vector3.up);
            AddAxisBox(b, -1.04f, -0.62f, 1.32f, 1.44f, -1.10f, -0.15f, bodyDark, bodyMain, bodySun);
            AddAxisBox(b,  0.62f,  1.04f, 1.32f, 1.44f, -1.10f, -0.15f, bodyDark, bodyMain, bodySun);

            // Big rear tractor wheels & smaller front wheels.
            AddWheelX(b, new Vector3(-0.88f, 0.72f, -0.62f), 0.74f, 0.34f, tyreDark, tyreMid, rimCol);
            AddWheelX(b, new Vector3( 0.88f, 0.72f, -0.62f), 0.74f, 0.34f, tyreDark, tyreMid, rimCol);
            AddWheelX(b, new Vector3(-0.70f, 0.44f,  1.02f), 0.45f, 0.22f, tyreDark, tyreMid, rimCol);
            AddWheelX(b, new Vector3( 0.70f, 0.44f,  1.02f), 0.45f, 0.22f, tyreDark, tyreMid, rimCol);

            // Variant 0 hitches a wooden farm hay cart behind (-Z).
            if (variant == 0)
            {
                Color woodDark = new Color(0.30f, 0.21f, 0.13f);
                Color woodMid  = new Color(0.52f, 0.38f, 0.24f);
                Color woodSun  = new Color(0.65f, 0.50f, 0.34f);
                Color hayMid   = new Color(0.80f, 0.65f, 0.26f);
                Color haySun   = new Color(0.91f, 0.78f, 0.38f);

                AddOrientedBeam(b, new Vector3(0f, 0.62f, -1.05f), new Vector3(0f, 0.68f, -1.95f), 0.06f, 0.06f, ironDark, ironDark, Vector3.up);
                AddAxisBox(b, -1.05f, 1.05f, 0.66f, 1.34f, -4.35f, -1.90f, woodDark, woodMid, woodSun);
                AddWheelX(b, new Vector3(-1.14f, 0.52f, -3.15f), 0.52f, 0.24f, tyreDark, tyreMid, rimCol);
                AddWheelX(b, new Vector3( 1.14f, 0.52f, -3.15f), 0.52f, 0.24f, tyreDark, tyreMid, rimCol);
                // Piled golden hay in the cart!
                AddAxisBox(b, -0.92f, 0.92f, 1.30f, 1.98f, -4.18f, -2.08f, new Color(0.56f, 0.43f, 0.16f), hayMid, haySun);
            }

            return b.ToMesh("TractorCart_" + variant);
        }

        static void AddWheelX(SceneryMeshBuilder b, Vector3 center, float radius, float width,
                              Color tyreDark, Color tyreMid, Color rimCol)
        {
            float hw = width * 0.5f;
            FoliageMeshes.AddCylinder(b, center - Vector3.right * hw, center + Vector3.right * hw,
                radius, radius, 8, tyreDark, tyreMid, true, true);
            FoliageMeshes.AddCylinder(b, center - Vector3.right * (hw + 0.03f), center + Vector3.right * (hw + 0.03f),
                radius * 0.46f, radius * 0.46f, 6, Palette.Darker(rimCol, 0.25f), rimCol, true, true);
        }

        static Mesh BuildSplitRailFence(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildSplitRailFenceReal(variant);
            var b = new SceneryMeshBuilder();
            int seed = 71100 + variant * 193;
            var rng = new System.Random(seed);

            Color woodSun = variant == 0 ? new Color(0.52f, 0.40f, 0.28f)
                : (variant == 1 ? new Color(0.46f, 0.36f, 0.26f) : new Color(0.56f, 0.46f, 0.34f));
            Color woodDark = Palette.Darker(woodSun, 0.45f);

            float postH = 1.28f + SceneryNoise.Range(rng, -0.05f, 0.07f);
            AddAxisBox(b, -0.09f, 0.09f, -0.35f, postH, -0.09f, 0.09f, woodDark, woodSun, Palette.Lighter(woodSun, 0.10f));

            float[] railYs = { 0.46f, 0.96f };
            for (int r = 0; r < 2; r++)
            {
                float y0 = railYs[r] + SceneryNoise.Range(rng, -0.04f, 0.04f);
                float y1 = railYs[r] + SceneryNoise.Range(rng, -0.04f, 0.04f);
                AddOrientedBeam(b,
                    new Vector3(0.08f, y0, -0.06f),
                    new Vector3(0.08f, y1, FenceBayLength + 0.08f),
                    0.045f, 0.075f, woodDark, woodSun, Vector3.up);
            }
            return b.ToMesh("SplitRailFence_" + variant);
        }

        static Mesh BuildSplitRailEndPost()
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildSplitRailEndPostReal();
            var b = new SceneryMeshBuilder();
            Color woodSun = new Color(0.52f, 0.40f, 0.28f);
            Color woodDark = Palette.Darker(woodSun, 0.45f);
            AddAxisBox(b, -0.10f, 0.10f, -0.35f, 1.34f, -0.10f, 0.10f, woodDark, woodSun, Palette.Lighter(woodSun, 0.10f));
            return b.ToMesh("SplitRailEndPost");
        }

        static Mesh BuildPicketFence(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildPicketFenceReal(variant);
            var b = new SceneryMeshBuilder();
            Color whiteSun = new Color(0.90f, 0.89f, 0.84f); // warm off-white, not neon glare
            Color whiteMid = new Color(0.80f, 0.79f, 0.73f);
            Color baseAO   = new Color(0.52f, 0.51f, 0.45f);

            // Sturdy end post at z = 0.
            AddAxisBox(b, -0.085f, 0.085f, -0.30f, 1.24f, -0.085f, 0.085f, baseAO, whiteMid, whiteSun);

            // Two horizontal rails spanning the bay.
            AddAxisBox(b, -0.03f, 0.03f, 0.34f, 0.44f, 0f, FenceBayLength, baseAO, whiteMid, whiteSun);
            AddAxisBox(b, -0.03f, 0.03f, 0.86f, 0.96f, 0f, FenceBayLength, baseAO, whiteMid, whiteSun);

            // 9 clean pointed vertical pickets along the 4.5 m bay.
            const int pickets = 9;
            float step = FenceBayLength / pickets;
            for (int i = 0; i < pickets; i++)
            {
                float pz = (i + 0.5f) * step;
                float h = 1.12f + ((i + variant) % 2 == 0 ? 0.02f : -0.01f);
                AddAxisBox(b, 0.02f, 0.07f, 0.02f, h, pz - 0.075f, pz + 0.075f, baseAO, whiteMid, whiteSun);
            }
            return b.ToMesh("PicketFence_" + variant);
        }

        static Mesh BuildPicketEndPost()
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildPicketEndPostReal();
            var b = new SceneryMeshBuilder();
            Color whiteSun = new Color(0.90f, 0.89f, 0.84f);
            Color whiteMid = new Color(0.80f, 0.79f, 0.73f);
            Color baseAO   = new Color(0.52f, 0.51f, 0.45f);
            AddAxisBox(b, -0.09f, 0.09f, -0.30f, 1.26f, -0.09f, 0.09f, baseAO, whiteMid, whiteSun);
            return b.ToMesh("PicketEndPost");
        }

        static Mesh BuildScarecrow(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildScarecrowReal(variant);
            var b = new SceneryMeshBuilder();
            Color postWood = new Color(0.42f, 0.31f, 0.20f);
            Color postDark = Palette.Darker(postWood, 0.42f);
            Color shirtCol = variant == 0 ? new Color(0.24f, 0.42f, 0.62f) : new Color(0.68f, 0.34f, 0.18f);
            Color shirtShd = Palette.Darker(shirtCol, 0.35f);
            Color strawCol = new Color(0.86f, 0.73f, 0.32f);
            Color strawShd = new Color(0.60f, 0.48f, 0.18f);
            Color burlap   = new Color(0.76f, 0.66f, 0.48f);
            Color hatCol   = new Color(0.50f, 0.36f, 0.20f);

            // Leaning wooden support stake sunk -0.35 m.
            AddOrientedBeam(b, new Vector3(0f, -0.35f, 0f), new Vector3(0.08f, 2.25f, 0.04f),
                0.055f, 0.055f, postDark, postWood, Vector3.right);

            // Puffy patched farm tunic & drooping clothed sleeves (clearly a costumed scarecrow!).
            AddAxisBox(b, -0.36f, 0.42f, 1.05f, 1.88f, -0.22f, 0.26f, shirtShd, shirtCol, Palette.Lighter(shirtCol, 0.12f));
            AddOrientedBeam(b, new Vector3(-0.34f, 1.72f, 0.02f), new Vector3(-1.05f, 1.56f, 0.08f),
                0.10f, 0.11f, shirtShd, shirtCol, Vector3.up);
            AddOrientedBeam(b, new Vector3( 0.38f, 1.72f, 0.02f), new Vector3( 1.08f, 1.62f, -0.04f),
                0.10f, 0.11f, shirtShd, shirtCol, Vector3.up);

            // Straw tufts poking out of sleeves and hem.
            FoliageMeshes.AddDiamondPuff(b, new Vector3(-1.14f, 1.54f, 0.08f), new Vector3(0.18f, 0.14f, 0.14f), strawCol, strawShd, strawCol);
            FoliageMeshes.AddDiamondPuff(b, new Vector3( 1.18f, 1.60f, -0.04f), new Vector3(0.18f, 0.14f, 0.14f), strawCol, strawShd, strawCol);
            FoliageMeshes.AddDiamondPuff(b, new Vector3( 0.04f, 0.98f, 0.02f), new Vector3(0.32f, 0.16f, 0.22f), strawCol, strawShd, strawCol);

            // Round burlap head & floppy wide-brimmed sun hat.
            FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(0.06f, 2.16f, 0.04f), new Vector3(0.24f, 0.26f, 0.24f),
                segs: 6, rings: 2, noiseAmp: 0.08f, seed: 73100 + variant, minY: 1.85f, maxY: 2.50f,
                Palette.Darker(burlap, 0.30f), burlap, Palette.Lighter(burlap, 0.10f));
            FoliageMeshes.AddCylinder(b, new Vector3(0.06f, 2.34f, 0.04f), new Vector3(0.04f, 2.42f, 0.04f),
                0.56f, 0.54f, 7, Palette.Darker(hatCol, 0.30f), hatCol, true, true);
            FoliageMeshes.AddCylinder(b, new Vector3(0.05f, 2.40f, 0.04f), new Vector3(0.02f, 2.74f, 0.06f),
                0.26f, 0.16f, 6, Palette.Darker(hatCol, 0.22f), Palette.Lighter(hatCol, 0.12f), true, false);

            return b.ToMesh("Scarecrow_" + variant);
        }

        // =====================================================================================
        //  2. FOREST SET — Fallen Logs, Mossy Boulders, Tree Stumps, Log Cabin, Wooden Footbridge
        // =====================================================================================

        static Mesh BuildFallenLog(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildFallenLogReal(variant);
            var b = new SceneryMeshBuilder();
            int seed = 74100 + variant * 269;

            Color barkDark  = new Color(0.18f, 0.12f, 0.08f);
            Color barkLight = new Color(0.36f, 0.25f, 0.16f);
            Color heartWood = new Color(0.70f, 0.54f, 0.34f);
            Color mossMid   = new Color(0.22f, 0.42f, 0.16f);
            Color mossDark  = new Color(0.11f, 0.24f, 0.09f);
            Color mossSun   = new Color(0.36f, 0.55f, 0.22f);

            float len = variant == 0 ? 4.4f : (variant == 1 ? 5.2f : 3.8f);
            float r0 = variant == 1 ? 0.52f : 0.44f;
            float r1 = r0 * 0.76f;

            // Main horizontal log resting slightly embedded in the forest floor.
            Vector3 pA = new Vector3(0f, r0 * 0.62f, -len * 0.5f);
            Vector3 pB = new Vector3(0.12f, r1 * 0.62f, len * 0.5f);
            AddMossyLogTube(b, pA, pB, r0, r1, barkDark, barkLight, heartWood, mossMid, mossSun, seed);

            // Short broken side stub branch.
            Vector3 stubStart = Vector3.Lerp(pA, pB, 0.38f);
            Vector3 stubEnd = stubStart + new Vector3(variant == 1 ? -0.85f : 0.80f, 0.42f, 0.35f);
            FoliageMeshes.AddCylinder(b, stubStart, stubEnd, r0 * 0.44f, r0 * 0.22f, 5, barkDark, barkLight, true, false);

            // Lush mossy cushions draped across the top of the fallen log.
            int mossPatches = 2 + (variant % 2);
            for (int m = 0; m < mossPatches; m++)
            {
                float t = Mathf.Lerp(0.22f, 0.78f, m / (float)Mathf.Max(1, mossPatches - 1));
                Vector3 mp = Vector3.Lerp(pA, pB, t) + Vector3.up * (Mathf.Lerp(r0, r1, t) * 0.75f);
                FoliageMeshes.AddOrganicCanopyLobe(b, mp, new Vector3(r0 * 0.78f, 0.18f, 0.62f),
                    segs: 5, rings: 1, noiseAmp: 0.20f, seed: seed + 100 + m * 31,
                    minY: mp.y - 0.2f, maxY: mp.y + 0.3f, mossDark, mossMid, mossSun);
            }

            // Variant 2 adds a second angled companion log tucked across the back end.
            if (variant == 2)
            {
                Vector3 cA = new Vector3(-1.35f, 0.26f, -0.8f);
                Vector3 cB = new Vector3(1.45f, 0.36f, 0.65f);
                AddMossyLogTube(b, cA, cB, 0.32f, 0.26f, barkDark, barkLight, heartWood, mossMid, mossSun, seed + 503);
                Vector3 cm = Vector3.Lerp(cA, cB, 0.48f) + Vector3.up * 0.22f;
                FoliageMeshes.AddOrganicCanopyLobe(b, cm, new Vector3(0.32f, 0.14f, 0.52f),
                    segs: 5, rings: 1, noiseAmp: 0.18f, seed: seed + 613,
                    minY: cm.y - 0.15f, maxY: cm.y + 0.24f, mossDark, mossMid, mossSun);
            }

            return b.ToMesh("FallenLog_" + variant);
        }

        static void AddMossyLogTube(SceneryMeshBuilder b, Vector3 a, Vector3 end, float rA, float rB,
                                    Color barkDark, Color barkLight, Color cutWood, Color mossMid, Color mossSun, int seed)
        {
            const int segs = 7;
            Vector3 axis = end - a;
            if (axis.sqrMagnitude < 1e-6f) return;
            Vector3 fwd = axis.normalized;
            Vector3 upHint = Mathf.Abs(fwd.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 right = Vector3.Cross(upHint, fwd).normalized;
            Vector3 up = Vector3.Cross(fwd, right).normalized;

            var ring0 = new Vector3[segs];
            var ring1 = new Vector3[segs];
            var col0 = new Color[segs];
            var col1 = new Color[segs];

            for (int j = 0; j < segs; j++)
            {
                float ang = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                float jr0 = 0.90f + 0.20f * SceneryNoise.Hash(j, seed, 3);
                float jr1 = 0.90f + 0.20f * SceneryNoise.Hash(j, seed, 17);
                ring0[j] = a + dir * (rA * jr0);
                ring1[j] = end + dir * (rB * jr1);

                // Keep log bark cleanly shaded (connected moss pads sit as separate geometry on top,
                // preventing green vertex smear down the side bark quads).
                float barkT = SceneryNoise.SmoothStep(-0.55f, 0.55f, dir.y);
                Color barkCol = Color.Lerp(barkDark, barkLight, barkT);
                col0[j] = barkCol;
                col1[j] = barkCol;
            }

            // Verified outward winding: at ang=0 (+right): j->jNext is +up, ring0->ring1 is +fwd.
            // Cross(+up, +fwd) = +right (OUTWARD!).
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatQuad(ring0[j], ring0[jNext], ring1[jNext], ring1[j], col0[j], col0[jNext], col1[jNext], col1[j]);
                b.AddFlatTriangle(end, ring1[j], ring1[jNext], cutWood, barkLight, barkLight);
                b.AddFlatTriangle(a, ring0[jNext], ring0[j], cutWood, barkLight, barkLight);
            }
        }

        static Mesh BuildMossyBoulder(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildMossyBoulderReal(variant);
            var b = new SceneryMeshBuilder();
            int seed = 75100 + variant * 349;
            var rng = new System.Random(seed);

            Color rockMid  = variant % 2 == 0 ? new Color(0.42f, 0.43f, 0.41f) : new Color(0.37f, 0.39f, 0.38f);
            Color rockDark = new Color(0.18f, 0.19f, 0.18f);
            Color mossMid  = new Color(0.20f, 0.39f, 0.15f);
            Color mossSun  = new Color(0.33f, 0.51f, 0.20f);

            int count = variant < 2 ? 1 : 3;
            for (int k = 0; k < count; k++)
            {
                bool hero = k == 0;
                float rScale = hero ? SceneryNoise.Range(rng, 1.05f, 1.35f) : SceneryNoise.Range(rng, 0.52f, 0.82f);
                Vector3 rad = new Vector3(
                    rScale * SceneryNoise.Range(rng, 0.95f, 1.30f),
                    rScale * SceneryNoise.Range(rng, 0.62f, 0.92f),
                    rScale * SceneryNoise.Range(rng, 0.88f, 1.22f));
                Vector3 pos = hero
                    ? new Vector3(0f, rad.y * 0.48f - 0.12f, 0f)
                    : new Vector3(Mathf.Cos(k * 2.4f + variant) * 1.15f, rad.y * 0.42f - 0.10f, Mathf.Sin(k * 2.4f + variant) * 1.05f);

                AddMossyRockChunk(b, pos, rad, segs: hero ? 8 : 6, rings: hero ? 3 : 2,
                    seed: seed + k * 79, rockDark, rockMid, mossMid, mossSun);
            }

            return b.ToMesh("MossyBoulder_" + variant);
        }

        static void AddMossyRockChunk(SceneryMeshBuilder b, Vector3 center, Vector3 radii, int segs, int rings,
                                      int seed, Color rockDark, Color rockMid, Color mossMid, Color mossSun)
        {
            // Sculpt a cohesive grey stone body up to an organic wavy mossline ring, then add ONE
            // connected moss cap with doubled vertices and a crisp bevel lip (zero camo bleed).
            int stoneRings = Mathf.Max(2, rings);
            var ringPts = new Vector3[stoneRings][];
            var ringCols = new Color[stoneRings][];
            var capBorderPts = new Vector3[segs];
            var capMidPts = new Vector3[segs];
            float wavePhase = (seed & 255) * 0.13f;

            for (int r = 0; r < stoneRings; r++)
            {
                ringPts[r] = new Vector3[segs];
                ringCols[r] = new Color[segs];
                float rFrac = r / (float)(stoneRings - 1);
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float wavyTop = 0.24f + 0.11f * Mathf.Sin(a * 3f + wavePhase) + 0.05f * Mathf.Cos(a * 2f - wavePhase);
                    float elev = Mathf.Lerp(-Mathf.PI * 0.30f, wavyTop, rFrac);
                    float ce = Mathf.Cos(elev);
                    float se = Mathf.Sin(elev);
                    Vector3 dir = new Vector3(Mathf.Cos(a) * ce, se, Mathf.Sin(a) * ce);
                    float n = SceneryNoise.Fbm3D(dir.x * 1.6f + 5.1f, dir.y * 1.6f, dir.z * 1.6f - 3.7f, 2, seed);
                    float disp = 0.80f + n * 0.36f;

                    Vector3 p = center + new Vector3(dir.x * radii.x * disp, dir.y * radii.y * disp, dir.z * radii.z * disp);
                    ringPts[r][j] = p;
                    ringCols[r][j] = Color.Lerp(rockDark, rockMid, SceneryNoise.SmoothStep(-0.45f, 0.35f, dir.y));

                    if (r == stoneRings - 1)
                    {
                        // Raised doubled-vertex moss border + mid-cap ring for rounded plush moss cushion.
                        capBorderPts[j] = p + new Vector3(dir.x * 0.025f, 0.032f, dir.z * 0.025f);
                        float midElev = Mathf.Lerp(wavyTop, Mathf.PI * 0.44f, 0.55f);
                        Vector3 mDir = new Vector3(Mathf.Cos(a) * Mathf.Cos(midElev), Mathf.Sin(midElev), Mathf.Sin(a) * Mathf.Cos(midElev));
                        float mDisp = 0.82f + n * 0.32f;
                        capMidPts[j] = center + new Vector3(mDir.x * radii.x * mDisp, mDir.y * radii.y * mDisp + 0.035f, mDir.z * radii.z * mDisp);
                    }
                }
            }

            Vector3 botPt = center + Vector3.down * (radii.y * 0.72f);
            Vector3 topPt = center + Vector3.up * (radii.y * 0.96f + 0.04f);
            Color mossLip = Palette.Darker(mossMid, 0.22f);

            // Stone underside & side strips (pure grey stone, outward winding).
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatTriangle(botPt, ringPts[0][j], ringPts[0][jNext], rockDark, ringCols[0][j], ringCols[0][jNext]);
                for (int r = 0; r < stoneRings - 1; r++)
                {
                    b.AddFlatQuad(ringPts[r][j], ringPts[r + 1][j], ringPts[r + 1][jNext], ringPts[r][jNext],
                        ringCols[r][j], ringCols[r + 1][j], ringCols[r + 1][jNext], ringCols[r][jNext]);
                }

                // Watertight bevel lip separating stone border from connected moss cap (doubled vertices).
                Vector3 s0 = ringPts[stoneRings - 1][j];
                Vector3 s1 = ringPts[stoneRings - 1][jNext];
                Vector3 m0 = capBorderPts[j];
                Vector3 m1 = capBorderPts[jNext];
                Vector3 lipOut = ((s0 + s1) * 0.5f - center);
                lipOut.y = Mathf.Max(0.15f, lipOut.y);
                if (Vector3.Dot(Vector3.Cross(m0 - s0, m1 - s0), lipOut) >= 0f)
                    b.AddFlatQuad(s0, m0, m1, s1, mossLip, mossMid, mossMid, mossLip);
                else
                    b.AddFlatQuad(s0, s1, m1, m0, mossLip, mossLip, mossMid, mossMid);

                // Connected rounded moss cap in one cohesive moss colour (zero jitter).
                b.AddFlatQuad(capBorderPts[j], capMidPts[j], capMidPts[jNext], capBorderPts[jNext],
                    mossMid, mossSun, mossSun, mossMid, normalUpBias: 0.20f);
                b.AddFlatTriangle(topPt, capMidPts[jNext], capMidPts[j],
                    mossSun, mossSun, mossSun, normalUpBias: 0.35f);
            }
        }

        static Mesh BuildTreeStump(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildTreeStumpReal(variant);
            var b = new SceneryMeshBuilder();
            Color barkDark  = new Color(0.19f, 0.13f, 0.08f);
            Color barkLight = new Color(0.39f, 0.27f, 0.17f);
            Color cutOuter  = new Color(0.76f, 0.62f, 0.40f);
            Color cutCore   = new Color(0.54f, 0.38f, 0.22f);
            Color mossCol   = new Color(0.22f, 0.42f, 0.16f);

            float h = variant == 0 ? 0.92f : (variant == 1 ? 0.68f : 1.15f);
            float rTop = variant == 1 ? 0.62f : 0.48f;
            float rBot = rTop * 1.48f;
            const int segs = 7;

            var bot = new Vector3[segs];
            var mid = new Vector3[segs];
            var top = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float rootFlare = (j % 2 == 0) ? 1.24f : 0.90f;
                float tilt = Mathf.Cos(a + variant) * 0.06f;
                bot[j] = new Vector3(Mathf.Cos(a) * rBot * rootFlare, -0.32f, Mathf.Sin(a) * rBot * rootFlare);
                mid[j] = new Vector3(Mathf.Cos(a) * (rTop * 1.06f), h * 0.48f, Mathf.Sin(a) * (rTop * 1.06f));
                top[j] = new Vector3(Mathf.Cos(a) * rTop, h + tilt, Mathf.Sin(a) * rTop);
            }

            Vector3 topCenter = new Vector3(0f, h - 0.02f, 0f);
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                Color midC = (variant == 2 && j < 3) ? Color.Lerp(barkLight, mossCol, 0.55f) : barkLight;
                b.AddFlatQuad(bot[j], mid[j], mid[jNext], bot[jNext], barkDark, midC, midC, barkDark);
                b.AddFlatQuad(mid[j], top[j], top[jNext], mid[jNext], midC, barkLight, barkLight, midC);
                // Cut wood grain top surface (verified +Y outward).
                b.AddFlatTriangle(topCenter, top[jNext], top[j], cutCore, cutOuter, cutOuter);
            }

            return b.ToMesh("TreeStump_" + variant);
        }

        static Mesh BuildLogCabin(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildLogCabinReal(variant);
            var b = new SceneryMeshBuilder();

            Color logLight  = variant == 0 ? new Color(0.50f, 0.34f, 0.20f) : new Color(0.45f, 0.30f, 0.18f);
            Color logDark   = new Color(0.24f, 0.15f, 0.09f);
            Color logEnd    = new Color(0.68f, 0.53f, 0.34f);
            Color roofDark  = new Color(0.20f, 0.24f, 0.19f); // deep mossy forest shingle roof
            Color roofLight = new Color(0.31f, 0.36f, 0.26f);
            Color stoneCol  = new Color(0.48f, 0.49f, 0.46f);
            Color stoneDark = new Color(0.26f, 0.27f, 0.25f);
            Color winGlow   = new Color(0.95f, 0.78f, 0.38f); // warm cozy cabin window light
            Color doorCol   = new Color(0.30f, 0.19f, 0.11f);

            float w = variant == 0 ? 8.4f : 9.0f;
            float d = variant == 0 ? 7.2f : 7.8f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = 3.55f;
            float peakH = 6.75f;

            // Stone foundation plinth sunk -0.60 m.
            AddAxisBox(b, -hw - 0.15f, hw + 0.15f, -0.60f, 0.55f, -hd - 0.15f, hd + 0.15f, stoneDark, stoneCol, stoneCol);

            // Stacked horizontal timber log courses (5 courses for crisp readable log-wall ribs!).
            const int courses = 5;
            float cH = (wallH - 0.50f) / courses;
            for (int c = 0; c < courses; c++)
            {
                float y0 = 0.50f + c * cH;
                float y1 = y0 + cH * 0.88f;
                float inset = (c & 1) == 0 ? 0.04f : 0.00f;
                Color botC = Color.Lerp(logDark, logLight, 0.28f);
                Color topC = Color.Lerp(logLight, logEnd, (c & 1) == 0 ? 0.10f : 0.0f);
                AddAxisBox(b, -hw - inset, hw + inset, y0, y1, -hd - inset, hd + inset, botC, topC, logLight);

                // Iconic protruding notched corner log tails!
                const float tail = 0.52f;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        float cx = sx * hw;
                        float cz = sz * hd;
                        AddAxisBox(b,
                            sx > 0 ? cx : cx - tail, sx > 0 ? cx + tail : cx,
                            y0 + 0.04f, y1 - 0.04f, cz - 0.18f, cz + 0.18f, logDark, logEnd, logLight);
                        AddAxisBox(b,
                            cx - 0.18f, cx + 0.18f,
                            y0 + 0.04f, y1 - 0.04f, sz > 0 ? cz : cz - tail, sz > 0 ? cz + tail : cz, logDark, logEnd, logLight);
                    }
                }
            }

            // Steep woodland shingle gable roof with deep eaves.
            AddGableRoofWithTrim(b, hw, hd, wallH, peakH, overhangX: 0.85f, overhangZ: 0.78f,
                logLight, logDark, roofDark, roofLight, logLight, logDark);

            // Sturdy grey fieldstone fireplace chimney rising above the +X roof slope.
            AddAxisBox(b, hw - 0.45f, hw + 0.85f, -0.50f, peakH + 0.85f, -0.95f, 0.95f, stoneDark, stoneCol, stoneCol);
            AddAxisBox(b, hw - 0.55f, hw + 0.95f, peakH + 0.80f, peakH + 1.05f, -1.05f, 1.05f, stoneDark, stoneCol, Palette.Lighter(stoneCol, 0.12f));

            // Front (+Z) plank door & warm amber-lit paned cabin windows.
            AddAxisBox(b, -0.78f, 0.78f, 0.52f, 2.85f, hd - 0.02f, hd + 0.16f, logDark, doorCol, logLight);
            AddAxisBox(b, -1.05f, 1.05f, 0.10f, 0.52f, hd + 0.05f, hd + 0.95f, stoneDark, stoneCol, stoneCol);

            // Cozy amber windows left & right of door + side window.
            AddAxisBox(b, -3.15f, -1.75f, 1.50f, 2.75f, hd - 0.02f, hd + 0.16f, logDark, logLight, logLight);
            AddFacadeQuad(b, -2.98f, -1.92f, 1.66f, 2.58f, hd + 0.18f, Palette.Darker(winGlow, 0.18f), winGlow);
            AddAxisBox(b,  1.75f,  3.15f, 1.50f, 2.75f, hd - 0.02f, hd + 0.16f, logDark, logLight, logLight);
            AddFacadeQuad(b,  1.92f,  2.98f, 1.66f, 2.58f, hd + 0.18f, Palette.Darker(winGlow, 0.18f), winGlow);

            // Variant 1 adds a cozy covered front porch with timber posts.
            if (variant == 1)
            {
                AddAxisBox(b, -hw + 0.4f, hw - 0.4f, -0.35f, 0.54f, hd, hd + 2.1f, logDark, logLight, logEnd);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float px = sx * (hw - 0.75f);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, 0.52f, hd + 1.85f), new Vector3(px, 3.10f, hd + 1.85f),
                        0.13f, 0.12f, 5, logDark, logLight, false, false);
                }
                AddAxisBox(b, -hw + 0.2f, hw - 0.2f, 2.95f, 3.28f, hd - 0.1f, hd + 2.25f, roofDark, roofLight, roofLight);
            }

            return b.ToMesh("LogCabin_" + variant);
        }

        static Mesh BuildWoodenFootbridge(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildWoodenFootbridgeReal(variant);
            var b = new SceneryMeshBuilder();
            Color beamDark  = new Color(0.24f, 0.16f, 0.10f);
            Color beamMid   = new Color(0.42f, 0.29f, 0.18f);
            Color plankA    = new Color(0.52f, 0.38f, 0.24f);
            Color plankB    = new Color(0.45f, 0.32f, 0.20f);
            Color railSun   = new Color(0.58f, 0.43f, 0.28f);

            const float halfL = FootbridgeLength * 0.5f; // 5.8 m each side -> 11.6 m total span
            const float halfW = 1.65f;
            const float archRise = 1.25f;

            // Arched twin side stringer beams spanning Z = -halfL .. +halfL.
            const int segs = 8;
            for (int i = 0; i < segs; i++)
            {
                float u0 = i / (float)segs;
                float u1 = (i + 1) / (float)segs;
                float z0 = Mathf.Lerp(-halfL, halfL, u0);
                float z1 = Mathf.Lerp(-halfL, halfL, u1);
                float y0 = Mathf.Sin(u0 * Mathf.PI) * archRise;
                float y1 = Mathf.Sin(u1 * Mathf.PI) * archRise;

                for (int side = -1; side <= 1; side += 2)
                {
                    float sx = side * (halfW - 0.18f);
                    AddOrientedBeam(b, new Vector3(sx, y0 - 0.12f, z0), new Vector3(sx, y1 - 0.12f, z1),
                        0.14f, 0.20f, beamDark, beamMid, Vector3.up);
                }
            }

            // Sturdy stone/timber abutments at both ends sunk deep into stream banks (-1.2 m).
            for (int end = -1; end <= 1; end += 2)
            {
                float ez = end * (halfL - 0.45f);
                AddAxisBox(b, -halfW - 0.15f, halfW + 0.15f, -1.20f, 0.12f, ez - 0.55f, ez + 0.55f, beamDark, beamMid, beamMid);
            }

            // 16 individual rustic wooden deck planks following the gentle bridge arch.
            const int planks = 16;
            for (int p = 0; p < planks; p++)
            {
                float u = (p + 0.5f) / planks;
                float z = Mathf.Lerp(-halfL + 0.25f, halfL - 0.25f, u);
                float y = Mathf.Sin(u * Mathf.PI) * archRise;
                Color pc = ((p + variant) & 1) == 0 ? plankA : plankB;
                AddAxisBox(b, -halfW, halfW, y + 0.04f, y + 0.17f, z - 0.28f, z + 0.28f, beamDark, pc, Palette.Lighter(pc, 0.08f));
            }

            // Rustic wooden handrail posts & double side rails along both sides.
            const int postsPerSide = 5;
            var postTopsL = new Vector3[postsPerSide];
            var postTopsR = new Vector3[postsPerSide];
            for (int k = 0; k < postsPerSide; k++)
            {
                float u = k / (float)(postsPerSide - 1);
                float z = Mathf.Lerp(-halfL + 0.35f, halfL - 0.35f, u);
                float y = Mathf.Sin(u * Mathf.PI) * archRise;
                float pTop = y + 1.28f;

                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (halfW - 0.06f);
                    FoliageMeshes.AddCylinder(b, new Vector3(px, y - 0.15f, z), new Vector3(px, pTop, z),
                        0.095f, 0.085f, 5, beamDark, beamMid, true, false);
                }
                postTopsL[k] = new Vector3(-(halfW - 0.06f), pTop - 0.10f, z);
                postTopsR[k] = new Vector3(  halfW - 0.06f,  pTop - 0.10f, z);
            }

            for (int k = 0; k < postsPerSide - 1; k++)
            {
                AddOrientedBeam(b, postTopsL[k], postTopsL[k + 1], 0.065f, 0.075f, beamDark, railSun, Vector3.up);
                AddOrientedBeam(b, postTopsR[k], postTopsR[k + 1], 0.065f, 0.075f, beamDark, railSun, Vector3.up);
                AddOrientedBeam(b, postTopsL[k] - Vector3.up * 0.50f, postTopsL[k + 1] - Vector3.up * 0.50f,
                    0.048f, 0.052f, beamDark, beamMid, Vector3.up);
                AddOrientedBeam(b, postTopsR[k] - Vector3.up * 0.50f, postTopsR[k + 1] - Vector3.up * 0.50f,
                    0.048f, 0.052f, beamDark, beamMid, Vector3.up);
            }

            return b.ToMesh("WoodenFootbridge_" + variant);
        }

        // =====================================================================================
        //  3. SWAMP SET — Gnarled Mangroves, Half-Sunk Logs, Boardwalk, Stilt Shack, Snags,
        //     Hanging Moss & Lily-Pad Clusters
        // =====================================================================================

        static Mesh BuildMangroveTree(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 78100 + variant * 383;
            var rng = new System.Random(seed);

            Color barkWet   = new Color(0.14f, 0.12f, 0.09f); // wet dark mud-stained root bases
            Color barkMid   = new Color(0.31f, 0.28f, 0.21f); // weathered grey-brown cypress bark
            Color barkSun   = new Color(0.45f, 0.41f, 0.31f);
            Color leafDark  = new Color(0.07f, 0.14f, 0.06f);
            Color leafMid   = variant % 2 == 0 ? new Color(0.16f, 0.29f, 0.12f) : new Color(0.21f, 0.33f, 0.13f);
            Color leafSun   = new Color(0.32f, 0.43f, 0.18f);
            Color mossTop   = new Color(0.51f, 0.58f, 0.41f); // pale silvery-sage Spanish moss
            Color mossBot   = new Color(0.33f, 0.40f, 0.26f);

            float trunkH = 5.4f + variant * 0.72f;
            float leanX = SceneryNoise.Range(rng, -1.25f, 1.25f);
            float leanZ = SceneryNoise.Range(rng, -1.15f, 1.15f);
            float twistAz = SceneryNoise.Range(rng, 0f, 6.28f);

            // 1. Smooth twisted gnarled S-curving trunk rising from root crown (~1.1 m) to upper fork (40 tris, alpha=1).
            var trunkPts = new Vector3[5];
            var trunkRads = new float[5];
            for (int i = 0; i < 5; i++)
            {
                float u = i / 4f;
                float y = Mathf.Lerp(1.05f, trunkH, u);
                float sCurve = Mathf.Sin(u * Mathf.PI * 1.35f) * 0.44f;
                float bend = Mathf.Sin(u * Mathf.PI * 0.78f);
                trunkPts[i] = new Vector3(
                    leanX * bend + Mathf.Cos(twistAz + u * 2.2f) * sCurve,
                    y,
                    leanZ * bend + Mathf.Sin(twistAz + u * 2.2f) * sCurve);
                float knot = i == 0 ? 1.24f : (i == 2 ? 1.08f : 1.0f);
                trunkRads[i] = Mathf.Lerp(0.56f, 0.23f, u) * knot;
            }
            FoliageMeshes.AddSmoothTaperedLimb(b, trunkPts, trunkRads, segs: 5, barkSun, barkWet, seed,
                shadeTopUnderCanopy: true, capTip: false);

            // 2. 5 STRONGLY ARCHED STILT ROOTS hooping outward then plunging deep into water/mud (-1.20 m, 144 tris)!
            const int rootCount = 5;
            float rootBaseAz = SceneryNoise.Range(rng, 0f, 6.28f);
            for (int r = 0; r < rootCount; r++)
            {
                float a = rootBaseAz + (r / (float)rootCount) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.28f, 0.28f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float attachY = SceneryNoise.Range(rng, 1.35f, 2.75f);
                float reach = SceneryNoise.Range(rng, 2.05f, 3.30f);
                float uAttach = Mathf.Clamp01((attachY - 1.05f) / Mathf.Max(1f, trunkH - 1.05f));
                Vector3 trunkOrigin = Vector3.Lerp(trunkPts[0], trunkPts[2], uAttach * 1.2f);

                Vector3 r0 = new Vector3(trunkOrigin.x, attachY, trunkOrigin.z);
                Vector3 r1 = r0 + outDir * (reach * 0.42f) + Vector3.up * SceneryNoise.Range(rng, 0.08f, 0.34f);
                Vector3 r2 = new Vector3(r0.x, 0f, r0.z) + outDir * (reach * 0.84f) + Vector3.up * (attachY * 0.42f);
                Vector3 r3 = new Vector3(r0.x, 0f, r0.z) + outDir * reach - Vector3.up * 1.20f;
                FoliageMeshes.AddSmoothTaperedLimb(b, new[] { r0, r1, r2, r3 }, new[] { 0.25f, 0.20f, 0.16f, 0.11f },
                    segs: 4, barkMid, barkWet, seed + 100 + r * 43, shadeTopUnderCanopy: false, capTip: false);

                if (r == 0 || r == 2)
                {
                    Vector3 dropBot = new Vector3(r1.x + outDir.x * 0.25f, -1.10f, r1.z + outDir.z * 0.25f);
                    FoliageMeshes.AddSmoothTaperedLimb(b, new[] { r1, Vector3.Lerp(r1, dropBot, 0.5f) + outDir * 0.18f, dropBot },
                        new[] { 0.12f, 0.09f, 0.07f }, segs: 3, barkMid, barkWet, seed + 250 + r * 17,
                        shadeTopUnderCanopy: false, capTip: false);
                }
            }

            // 3. Asymmetric crooked limbs + 6 smooth overlapping weeping UnitIco1 crown clusters (480 tris)
            //    + 9 gently swaying hanging Spanish moss curtains (54 tris) -> 766 tris total (<= 900)!
            Vector3 fork = trunkPts[4] - Vector3.up * 0.40f;
            float canopyMinY = fork.y - 1.2f;
            float canopyMaxY = fork.y + 5.9f;
            Vector3 crownCenter = fork + new Vector3(leanX * 0.18f, 1.95f, leanZ * 0.18f);
            Vector3 crownRadii = new Vector3(5.6f, 3.8f, 5.6f);

            // High off-center uneven main crown mound (UnitIco1, 80 tris).
            Vector3 crownPos = fork + new Vector3(leanX * 0.24f, 2.75f + variant * 0.20f, leanZ * 0.24f);
            FoliageMeshes.AddSmoothCrownLobe(b, crownPos,
                new Vector3(SceneryNoise.Range(rng, 2.55f, 3.05f), SceneryNoise.Range(rng, 2.00f, 2.48f), SceneryNoise.Range(rng, 2.45f, 2.95f)),
                highDetail: true, scallopAmp: 0.16f, seed: seed + 700,
                crownCenter, crownRadii, canopyMinY, canopyMaxY,
                swayMinY: fork.y - 0.8f, swayMaxY: canopyMaxY, maxSwayWeight: 0.86f,
                leafDark, leafMid, leafSun, droopAmount: 1.05f);

            // 3 bold spreading crooked boughs at staggered heights with weeping smooth UnitIco1 crowns!
            float[] limbRises = { 0.35f, 1.55f, 2.30f };
            float[] limbReaches = { 3.25f, 2.80f, 2.35f };
            const int limbCount = 3;

            for (int br = 0; br < limbCount; br++)
            {
                float a = rootBaseAz + 0.45f + (br / (float)limbCount) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.34f, 0.34f);
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 sideDir = new Vector3(-outDir.z, 0f, outDir.x);
                float reach = limbReaches[(br + variant) % limbCount] * SceneryNoise.Range(rng, 0.90f, 1.12f);
                float rise = limbRises[(br + variant) % limbCount] + SceneryNoise.Range(rng, -0.20f, 0.35f);

                Vector3 p0 = fork + Vector3.up * (br == 0 ? -0.45f : 0f);
                Vector3 p1 = p0 + outDir * (reach * 0.52f) + sideDir * SceneryNoise.Range(rng, -0.45f, 0.45f) + Vector3.up * (rise * 0.72f + 0.35f);
                Vector3 p2 = p0 + outDir * reach + Vector3.up * rise;
                FoliageMeshes.AddSmoothTaperedLimb(b, new[] { p0, p1, p2 }, new[] { 0.22f, 0.14f, 0.08f },
                    segs: 4, barkMid, barkWet, seed + 300 + br * 37, shadeTopUnderCanopy: true, capTip: false);

                float rXZ = SceneryNoise.Range(rng, 2.20f, 2.85f);
                float rY  = SceneryNoise.Range(rng, 1.50f, 2.00f);
                float droop = SceneryNoise.Range(rng, 0.95f, 1.45f);
                Color lMid = SceneryNoise.JitterColor(leafMid, 0.03f, rng);
                FoliageMeshes.AddSmoothCrownLobe(b, p2 + Vector3.up * 0.60f,
                    new Vector3(rXZ, rY, rXZ * SceneryNoise.Range(rng, 0.86f, 1.14f)),
                    highDetail: true, scallopAmp: 0.17f, seed: seed + 500 + br * 53,
                    crownCenter, crownRadii, canopyMinY, canopyMaxY,
                    swayMinY: fork.y - 0.8f, swayMaxY: canopyMaxY, maxSwayWeight: 0.88f,
                    leafDark, lMid, leafSun, droopAmount: droop);

                AddSingleMossStrip(b, p1 - Vector3.up * 0.10f, len: SceneryNoise.Range(rng, 2.3f, 3.6f), halfW: SceneryNoise.Range(rng, 0.17f, 0.25f), mossTop, mossBot, seed + br * 19);
                AddSingleMossStrip(b, p2 + outDir * (rXZ * 0.48f) - Vector3.up * (droop * 0.35f), len: SceneryNoise.Range(rng, 2.5f, 4.1f), halfW: SceneryNoise.Range(rng, 0.16f, 0.24f), mossTop, mossBot, seed + br * 29 + 7);
                AddSingleMossStrip(b, p2 + sideDir * (rXZ * 0.52f) - Vector3.up * (droop * 0.25f), len: SceneryNoise.Range(rng, 2.0f, 3.3f), halfW: SceneryNoise.Range(rng, 0.15f, 0.22f), mossTop, mossBot, seed + br * 41 + 13);
            }

            // 2 asymmetric upper/shoulder secondary leaf pillows for soft uneven mangrove silhouette (2 x 80 = 160 tris).
            for (int u = 0; u < 2; u++)
            {
                float ua = rootBaseAz + 1.3f + u * 2.9f + variant * 0.7f;
                Vector3 uPos = crownPos + new Vector3(Mathf.Cos(ua) * 1.95f, u == 0 ? 0.85f : -0.35f, Mathf.Sin(ua) * 1.95f);
                Vector3 uRad = u == 0 ? new Vector3(2.05f, 1.52f, 1.95f) : new Vector3(1.85f, 1.38f, 1.78f);
                FoliageMeshes.AddSmoothCrownLobe(b, uPos, uRad,
                    highDetail: true, scallopAmp: 0.16f, seed: seed + 880 + u * 59,
                    crownCenter, crownRadii, canopyMinY, canopyMaxY,
                    swayMinY: fork.y - 0.8f, swayMaxY: canopyMaxY, maxSwayWeight: 0.90f,
                    leafDark, SceneryNoise.JitterColor(leafMid, 0.03f, rng), leafSun, droopAmount: 0.65f);
            }

            return b.ToMesh("MangroveTree_" + variant);
        }

        static Mesh BuildMangroveTreeFar(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 78600 + variant * 401;
            var rng = new System.Random(seed);

            Color barkWet  = new Color(0.14f, 0.12f, 0.09f);
            Color barkMid  = new Color(0.32f, 0.29f, 0.22f);
            Color leafDark = new Color(0.07f, 0.14f, 0.06f);
            Color leafMid  = variant == 1 ? new Color(0.20f, 0.32f, 0.13f) : new Color(0.15f, 0.28f, 0.11f);
            Color leafSun  = new Color(0.30f, 0.41f, 0.17f);
            Color mossTop  = new Color(0.50f, 0.57f, 0.40f);
            Color mossBot  = new Color(0.32f, 0.39f, 0.25f);

            float trunkH = 5.6f + variant * 0.7f;
            float leanX = SceneryNoise.Range(rng, -0.95f, 0.95f);
            float leanZ = SceneryNoise.Range(rng, -0.95f, 0.95f);

            // Smooth trunk (8) + 3 arched stilt roots (3 x 12 = 36) = 44 wood tris (alpha = 1).
            FoliageMeshes.AddSmoothCylinder(b, new Vector3(0f, 0.6f, 0f), new Vector3(leanX, trunkH, leanZ),
                0.54f, 0.24f, segs: 4, barkWet, barkMid, capTop: false, capBot: false);

            for (int r = 0; r < 3; r++)
            {
                float a = r * (Mathf.PI * 2f / 3f) + variant * 0.7f;
                Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 r0 = new Vector3(leanX * 0.25f, 2.0f, leanZ * 0.25f);
                Vector3 r1 = r0 + outDir * 1.45f + Vector3.up * 0.15f;
                Vector3 r2 = outDir * 2.55f - Vector3.up * 1.15f;
                FoliageMeshes.AddSmoothTaperedLimb(b, new[] { r0, r1, r2 }, new[] { 0.22f, 0.16f, 0.10f },
                    segs: 3, barkMid, barkWet, seed + r * 31, shadeTopUnderCanopy: false, capTip: false);
            }

            // 3 varied-size smooth drooping UnitOct1 canopy lumps (96) + 3 swaying moss strips (12) = 152 tris (<= 160)!
            Vector3 fork = new Vector3(leanX, trunkH, leanZ);
            Vector3 crownCenter = fork + Vector3.up * 1.65f;
            Vector3 crownRadii = new Vector3(5.4f, 3.6f, 5.4f);

            FoliageMeshes.AddSmoothCrownLobe(b, fork + Vector3.up * 2.15f, new Vector3(3.35f, 2.30f, 3.15f),
                highDetail: false, scallopAmp: 0.16f, seed: seed + 101,
                crownCenter, crownRadii, fork.y - 1.2f, fork.y + 5.2f,
                swayMinY: fork.y - 0.8f, swayMaxY: fork.y + 5.2f, maxSwayWeight: 0.45f,
                leafDark, leafMid, leafSun, droopAmount: 1.05f);

            float sideA = variant * 1.6f + 0.6f;
            Vector3 sideOut = new Vector3(Mathf.Cos(sideA), 0f, Mathf.Sin(sideA));
            Vector3 lp = fork + sideOut * 2.55f + Vector3.up * 0.70f;
            FoliageMeshes.AddSmoothCrownLobe(b, lp, new Vector3(2.85f, 1.85f, 2.65f),
                highDetail: false, scallopAmp: 0.16f, seed: seed + 201,
                crownCenter, crownRadii, fork.y - 1.2f, fork.y + 5.0f,
                swayMinY: fork.y - 0.8f, swayMaxY: fork.y + 5.2f, maxSwayWeight: 0.45f,
                leafDark, leafMid, leafSun, droopAmount: 1.15f);

            float sideB = sideA + 2.55f;
            Vector3 lp2 = fork + new Vector3(Mathf.Cos(sideB) * 2.25f, 1.25f, Mathf.Sin(sideB) * 2.25f);
            FoliageMeshes.AddSmoothCrownLobe(b, lp2, new Vector3(2.45f, 1.70f, 2.35f),
                highDetail: false, scallopAmp: 0.15f, seed: seed + 307,
                crownCenter, crownRadii, fork.y - 1.2f, fork.y + 5.0f,
                swayMinY: fork.y - 0.8f, swayMaxY: fork.y + 5.2f, maxSwayWeight: 0.45f,
                leafDark, leafMid, leafSun, droopAmount: 0.90f);

            AddLeanMossStrip(b, lp + sideOut * 1.25f - Vector3.up * 0.35f, len: 3.2f, halfW: 0.24f, mossTop, mossBot, seed + 19);
            AddLeanMossStrip(b, fork - sideOut * 1.65f + Vector3.up * 0.90f, len: 3.0f, halfW: 0.23f, mossTop, mossBot, seed + 37);
            AddLeanMossStrip(b, fork + new Vector3(-sideOut.z, 0f, sideOut.x) * 1.75f + Vector3.up * 0.70f, len: 2.7f, halfW: 0.22f, mossTop, mossBot, seed + 53);

            return b.ToMesh("MangroveTreeFar_" + variant);
        }

        static void AddSingleMossStrip(SceneryMeshBuilder b, Vector3 topPos, float len, float halfW,
                                       Color topCol, Color botCol, int seed)
        {
            float a = SceneryNoise.Hash(seed, 3, 17) * Mathf.PI;
            Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * halfW;
            Vector3 sway = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (halfW * 0.45f);
            Vector3 mid = topPos - Vector3.up * (len * 0.54f) + sway;
            Vector3 tip = topPos - Vector3.up * len + side * 0.22f - sway * 0.4f;

            Vector3 tL = topPos - side;
            Vector3 tR = topPos + side;
            Vector3 mL = mid - side * 0.52f;
            Vector3 mR = mid + side * 0.52f;

            Color cTop = FoliageMeshes.WithFoliageAlpha(topCol, 0.08f);
            Color cMid = FoliageMeshes.WithFoliageAlpha(Color.Lerp(topCol, botCol, 0.55f), 0.44f);
            Color cTip = FoliageMeshes.WithFoliageAlpha(botCol, 0.78f);

            b.AddFlatTriangle(tL, mL, tR, cTop, cMid, cTop, normalUpBias: 0.22f);
            b.AddFlatTriangle(tR, mL, mR, cTop, cMid, cMid, normalUpBias: 0.22f);
            b.AddFlatTriangle(mL, tip, mR, cMid, cTip, cMid, normalUpBias: 0.22f);
            b.AddFlatTriangle(tR, mL, tL, cTop, cMid, cTop, normalUpBias: 0.22f);
            b.AddFlatTriangle(mR, mL, tR, cMid, cMid, cTop, normalUpBias: 0.22f);
            b.AddFlatTriangle(mR, tip, mL, cMid, cTip, cMid, normalUpBias: 0.22f);
        }

        static void AddLeanMossStrip(SceneryMeshBuilder b, Vector3 topPos, float len, float halfW,
                                     Color topCol, Color botCol, int seed)
        {
            float a = SceneryNoise.Hash(seed, 5, 23) * Mathf.PI;
            Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * halfW;
            Vector3 tip = topPos - Vector3.up * len + side * 0.25f;
            Vector3 tL = topPos - side;
            Vector3 tR = topPos + side;
            Vector3 bL = tip - side * 0.20f;
            Vector3 bR = tip + side * 0.20f;

            Color cTop = FoliageMeshes.WithFoliageAlpha(topCol, 0.08f);
            Color cBot = FoliageMeshes.WithFoliageAlpha(botCol, 0.54f);

            b.AddFlatTriangle(tL, bL, tR, cTop, cBot, cTop, normalUpBias: 0.22f);
            b.AddFlatTriangle(tR, bL, bR, cTop, cBot, cBot, normalUpBias: 0.22f);
            b.AddFlatTriangle(tR, bL, tL, cTop, cBot, cTop, normalUpBias: 0.22f);
            b.AddFlatTriangle(bR, bL, tR, cBot, cBot, cTop, normalUpBias: 0.22f);
        }

        static void AddMossDrape(SceneryMeshBuilder b, Vector3 topPos, float len, float halfW,
                                 Color topCol, Color botCol, int seed)
        {
            Color cTop = FoliageMeshes.WithFoliageAlpha(topCol, 0.08f);
            Color cMid = FoliageMeshes.WithFoliageAlpha(Color.Lerp(topCol, botCol, 0.55f), 0.44f);
            Color cTip = FoliageMeshes.WithFoliageAlpha(botCol, 0.78f);

            for (int k = 0; k < 2; k++)
            {
                float a = (k * 0.5f) * Mathf.PI + SceneryNoise.Hash(seed, k, 11) * 0.8f;
                Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * halfW;
                Vector3 sway = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (halfW * 0.40f);
                Vector3 mid = topPos - Vector3.up * (len * 0.52f) + sway;
                Vector3 tip = topPos - Vector3.up * len + side * 0.25f - sway * 0.35f;

                Vector3 tL = topPos - side;
                Vector3 tR = topPos + side;
                Vector3 mL = mid - side * 0.54f;
                Vector3 mR = mid + side * 0.54f;

                b.AddFlatTriangle(tL, mL, tR, cTop, cMid, cTop, normalUpBias: 0.24f);
                b.AddFlatTriangle(tR, mL, mR, cTop, cMid, cMid, normalUpBias: 0.24f);
                b.AddFlatTriangle(mL, tip, mR, cMid, cTip, cMid, normalUpBias: 0.24f);
                b.AddFlatTriangle(tR, mL, tL, cTop, cMid, cTop, normalUpBias: 0.24f);
                b.AddFlatTriangle(mR, mL, tR, cMid, cMid, cTop, normalUpBias: 0.24f);
                b.AddFlatTriangle(mR, tip, mL, cMid, cTip, cMid, normalUpBias: 0.24f);
            }
        }

        static Mesh BuildHangingMossCurtain(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color mossTop = new Color(0.51f, 0.58f, 0.41f);
            Color mossBot = new Color(0.33f, 0.40f, 0.26f);
            AddMossDrape(b, Vector3.zero, variant == 0 ? 2.15f : 2.65f, 0.22f, mossTop, mossBot, 78900 + variant * 41);
            AddMossDrape(b, new Vector3(0.28f, -0.08f, 0.14f), 1.65f, 0.18f, mossTop, mossBot, 78950 + variant * 53);
            AddSingleMossStrip(b, new Vector3(-0.24f, -0.14f, -0.12f), 1.85f, 0.16f, mossTop, mossBot, 78990 + variant * 67);
            return b.ToMesh("HangingMoss_" + variant);
        }

        static Mesh BuildSwampLogBridge(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildSwampLogBridgeReal(variant);
            var b = new SceneryMeshBuilder();
            int seed = 79400 + variant * 283;
            Color wetDark   = new Color(0.13f, 0.11f, 0.09f);
            Color barkMid   = new Color(0.32f, 0.28f, 0.21f);
            Color cutWood   = new Color(0.49f, 0.41f, 0.29f);
            Color mossMid   = new Color(0.22f, 0.37f, 0.15f);
            Color mossSun   = new Color(0.35f, 0.48f, 0.20f);
            Color mossDark  = new Color(0.10f, 0.20f, 0.08f);

            // Long mossy fallen cypress trunk bridging from bank to bank across dark swamp water!
            float halfLen = variant == 0 ? 3.8f : 4.5f;
            float r0 = variant == 0 ? 0.50f : 0.56f;
            float r1 = r0 * 0.80f;

            Vector3 pA   = new Vector3( 0.00f, -0.08f, -halfLen);
            Vector3 pMid = new Vector3( variant == 0 ? 0.16f : -0.18f, 0.42f, 0f);
            Vector3 pB   = new Vector3(-0.08f, -0.05f,  halfLen);

            AddMossyLogTube(b, pA, pMid, r0, (r0 + r1) * 0.5f, wetDark, barkMid, cutWood, mossMid, mossSun, seed);
            AddMossyLogTube(b, pMid, pB, (r0 + r1) * 0.5f, r1, wetDark, barkMid, cutWood, mossMid, mossSun, seed + 97);

            // Broken side branch snags + lush moss cushions riding across the arched trunk.
            Vector3 stub0 = Vector3.Lerp(pA, pMid, 0.55f);
            FoliageMeshes.AddCylinder(b, stub0, stub0 + new Vector3(0.85f, 0.52f, 0.25f), 0.18f, 0.07f, 4, wetDark, barkMid, true, false);
            Vector3 stub1 = Vector3.Lerp(pMid, pB, 0.50f);
            FoliageMeshes.AddCylinder(b, stub1, stub1 + new Vector3(-0.78f, 0.44f, -0.20f), 0.15f, 0.06f, 4, wetDark, barkMid, true, false);

            for (int m = 0; m < 3; m++)
            {
                float t = (m + 0.5f) / 3f;
                Vector3 mp = t < 0.5f ? Vector3.Lerp(pA, pMid, t * 2f) : Vector3.Lerp(pMid, pB, (t - 0.5f) * 2f);
                Vector3 mc = mp + Vector3.up * (r0 * 0.72f);
                FoliageMeshes.AddSmoothCrownLobe(b, mc, new Vector3(r0 * 0.72f, 0.20f, 0.78f),
                    highDetail: false, scallopAmp: 0.16f, seed: seed + 200 + m * 37,
                    mc, new Vector3(r0, 0.32f, 0.90f),
                    minY: mp.y, maxY: mp.y + 0.55f,
                    swayMinY: 0f, swayMaxY: 1f, maxSwayWeight: 0f,
                    mossDark, mossMid, mossSun);
            }

            return b.ToMesh("SwampLogBridge_" + variant);
        }

        static Mesh BuildHalfSunkLog(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildHalfSunkLogReal(variant);
            var b = new SceneryMeshBuilder();
            int seed = 79100 + variant * 211;
            Color wetDark   = new Color(0.14f, 0.12f, 0.10f);
            Color barkMid   = new Color(0.32f, 0.28f, 0.21f);
            Color cutWood   = new Color(0.46f, 0.39f, 0.28f);
            Color mossMid   = new Color(0.24f, 0.38f, 0.16f);
            Color mossSun   = new Color(0.36f, 0.48f, 0.21f);

            float len = 3.8f + variant * 0.55f;
            Vector3 pLow  = new Vector3(0f, -0.55f, -len * 0.5f);
            Vector3 pHigh = new Vector3(0.12f, 0.58f + variant * 0.12f, len * 0.5f);
            AddMossyLogTube(b, pLow, pHigh, 0.44f, 0.32f, wetDark, barkMid, cutWood, mossMid, mossSun, seed);

            // Broken snag branch poking out above the mud/water.
            Vector3 mid = Vector3.Lerp(pLow, pHigh, 0.68f);
            FoliageMeshes.AddCylinder(b, mid, mid + new Vector3(0.55f, 0.55f, 0.25f), 0.14f, 0.06f, 4, wetDark, barkMid, true, false);
            return b.ToMesh("HalfSunkLog_" + variant);
        }

        static Mesh BuildSwampBoardwalkSegment(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildSwampBoardwalkSegmentReal(variant);
            var b = new SceneryMeshBuilder();
            Color wetPost   = new Color(0.16f, 0.14f, 0.11f);
            Color woodMid   = new Color(0.37f, 0.32f, 0.24f);
            Color woodSun   = new Color(0.50f, 0.44f, 0.34f);
            Color mossTint  = new Color(0.26f, 0.36f, 0.18f);

            const float halfW = 1.25f;
            const float deckY = 0.68f;

            // 4 sturdy submerged timber pilings (2 at z = 0.15, 2 at z = bay - 0.15, sunk to y = -1.4 m).
            float[] pZs = { 0.22f, BoardwalkBayLength - 0.22f };
            for (int iz = 0; iz < 2; iz++)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float px = sx * (halfW - 0.10f);
                    float topY = (sx > 0) ? deckY + 1.05f : deckY + 0.18f; // handrail posts on +X side
                    FoliageMeshes.AddCylinder(b, new Vector3(px, -1.40f, pZs[iz]), new Vector3(px, topY, pZs[iz]),
                        0.125f, 0.105f, 5, wetPost, woodMid, true, false);
                }
            }

            // Longitudinal stringer beams under deck.
            AddAxisBox(b, -halfW + 0.05f, -halfW + 0.22f, deckY - 0.18f, deckY, 0f, BoardwalkBayLength, wetPost, woodMid, woodMid);
            AddAxisBox(b,  halfW - 0.22f,  halfW - 0.05f, deckY - 0.18f, deckY, 0f, BoardwalkBayLength, wetPost, woodMid, woodMid);

            // 9 weathered wooden deck planks with subtle hue/height variation.
            const int planks = 9;
            float step = BoardwalkBayLength / planks;
            for (int i = 0; i < planks; i++)
            {
                float pz = (i + 0.5f) * step;
                float jy = ((i + variant) % 3 - 1) * 0.015f;
                Color topC = (i + variant) % 4 == 0 ? Color.Lerp(woodSun, mossTint, 0.35f) : ((i & 1) == 0 ? woodSun : woodMid);
                AddAxisBox(b, -halfW, halfW, deckY + jy, deckY + 0.09f + jy, pz - step * 0.42f, pz + step * 0.42f,
                    wetPost, woodMid, topC);
            }

            // Rustic handrail on the +X edge.
            AddOrientedBeam(b,
                new Vector3(halfW - 0.10f, deckY + 0.96f, 0f),
                new Vector3(halfW - 0.10f, deckY + 0.94f, BoardwalkBayLength),
                0.055f, 0.065f, wetPost, woodSun, Vector3.up);

            return b.ToMesh("SwampBoardwalk_" + variant);
        }

        static Mesh BuildStiltShack(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildStiltShackReal(variant);
            var b = new SceneryMeshBuilder();
            Color pilingWet = new Color(0.15f, 0.13f, 0.10f);
            Color woodDark  = new Color(0.24f, 0.20f, 0.15f);
            Color woodMid   = variant == 0 ? new Color(0.41f, 0.36f, 0.28f) : new Color(0.36f, 0.33f, 0.25f);
            Color woodSun   = new Color(0.55f, 0.49f, 0.38f);
            Color roofRust  = variant == 0 ? new Color(0.44f, 0.26f, 0.19f) : new Color(0.29f, 0.34f, 0.28f);
            Color roofDark  = Palette.Darker(roofRust, 0.35f);
            Color winWarm   = new Color(0.98f, 0.80f, 0.36f); // warm bayou lantern glow

            const float deckY = 1.85f;
            float hw = variant == 0 ? 3.4f : 3.0f;
            float hd = variant == 0 ? 3.6f : 3.2f;

            // 6 sturdy waterlogged wooden pilings sunk deep (-1.6 m).
            float[] pxArr = { -hw + 0.35f, 0f, hw - 0.35f };
            float[] pzArr = { -hd + 0.35f, hd + 1.15f };
            for (int ix = 0; ix < pxArr.Length; ix++)
            {
                for (int iz = 0; iz < pzArr.Length; iz++)
                {
                    FoliageMeshes.AddCylinder(b, new Vector3(pxArr[ix], -1.60f, pzArr[iz]),
                        new Vector3(pxArr[ix], deckY + 0.05f, pzArr[iz]), 0.18f, 0.15f, 5, pilingWet, woodDark, false, false);
                }
            }

            // Cross-bracing timbers under the stilt deck for unmistakable stilt-shack silhouette!
            AddOrientedBeam(b, new Vector3(-hw + 0.35f, 0.15f, hd + 1.15f), new Vector3(0f, deckY - 0.15f, hd + 1.15f), 0.07f, 0.07f, pilingWet, woodDark, Vector3.forward);
            AddOrientedBeam(b, new Vector3( hw - 0.35f, 0.15f, hd + 1.15f), new Vector3(0f, deckY - 0.15f, hd + 1.15f), 0.07f, 0.07f, pilingWet, woodDark, Vector3.forward);

            // Plank deck extending forward (+Z) into a bayou porch dock.
            float frontWallZ = hd - 0.35f;
            AddAxisBox(b, -hw - 0.15f, hw + 0.15f, deckY - 0.16f, deckY + 0.08f, -hd - 0.15f, hd + 1.55f, pilingWet, woodMid, woodSun);

            // Porch posts & rustic side railings.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw - 0.15f);
                FoliageMeshes.AddCylinder(b, new Vector3(px, deckY, hd + 1.30f), new Vector3(px, deckY + 2.84f, hd + 1.30f),
                    0.10f, 0.09f, 5, woodDark, woodMid, false, false);
                AddOrientedBeam(b, new Vector3(px, deckY + 0.95f, frontWallZ), new Vector3(px, deckY + 0.95f, hd + 1.30f),
                    0.055f, 0.055f, woodDark, woodSun, Vector3.up);
            }

            // Wooden steps descending from front dock (+Z) down into the swamp water.
            for (int s = 0; s < 4; s++)
            {
                float sy = deckY - 0.25f - s * 0.44f;
                float sz = hd + 1.65f + s * 0.38f;
                AddAxisBox(b, -0.78f, 0.78f, sy - 0.06f, sy + 0.05f, sz - 0.16f, sz + 0.16f, pilingWet, woodMid, woodSun);
            }

            // Shack cabin body resting on the stilt deck (flush with gable roof at +/- frontWallZ).
            float cabTop = deckY + 2.95f;
            float peakH = cabTop + 2.15f;
            AddAxisBox(b, -hw + 0.20f, hw - 0.20f, deckY + 0.06f, cabTop, -frontWallZ, frontWallZ, woodDark, woodMid, woodSun);

            // Pitched corrugated-rust / weathered-shingle gable roof extending out over the porch!
            AddGableRoofWithTrim(b, hw - 0.20f, frontWallZ, cabTop, peakH, overhangX: 0.65f, overhangZ: 1.80f,
                woodMid, woodDark, roofDark, roofRust, woodSun, woodDark, overhangZBack: 0.65f);

            // Front plank door, warm glowing shuttered window & porch barrel.
            AddAxisBox(b, -0.62f, 0.62f, deckY + 0.08f, deckY + 2.25f, frontWallZ - 0.02f, frontWallZ + 0.12f, pilingWet, woodDark, woodMid);
            AddAxisBox(b,  1.05f, 2.35f, deckY + 1.05f, deckY + 2.05f, frontWallZ - 0.02f, frontWallZ + 0.12f, woodDark, woodMid, woodSun);
            AddFacadeQuad(b, 1.18f, 2.22f, deckY + 1.18f, deckY + 1.92f, frontWallZ + 0.14f, Palette.Darker(winWarm, 0.20f), winWarm);
            // Porch barrel
            FoliageMeshes.AddCylinder(b, new Vector3(-hw + 0.85f, deckY + 0.08f, hd + 0.55f),
                new Vector3(-hw + 0.85f, deckY + 1.02f, hd + 0.55f), 0.34f, 0.32f, 6, woodDark, woodMid, true, false);

            return b.ToMesh("StiltShack_" + variant);
        }

        static Mesh BuildDeadSnag(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildDeadSnagReal(variant);
            var b = new SceneryMeshBuilder();
            int seed = 80100 + variant * 317;
            var rng = new System.Random(seed);

            Color wetDark  = new Color(0.16f, 0.14f, 0.12f);
            Color snagPale = new Color(0.56f, 0.54f, 0.47f); // bleached silver-grey deadwood
            Color mossTop  = new Color(0.50f, 0.57f, 0.40f);
            Color mossBot  = new Color(0.32f, 0.39f, 0.25f);

            float h = SceneryNoise.Range(rng, 6.2f, 8.8f);
            var spine = new Vector3[4];
            var rads = new float[4];
            for (int i = 0; i < 4; i++)
            {
                float u = i / 3f;
                spine[i] = new Vector3(Mathf.Sin(u * 2.6f + variant) * 0.65f * u, Mathf.Lerp(-1.15f, h, u), Mathf.Cos(u * 2.2f) * 0.52f * u);
                float buttress = i == 0 ? 1.95f : (i == 1 ? 1.25f : 1.0f);
                rads[i] = Mathf.Lerp(0.38f, 0.06f, Mathf.Pow(u, 0.78f)) * buttress;
            }
            FoliageMeshes.AddTaperedLimb(b, spine, rads, segs: 4, snagPale, wetDark, seed);

            // 3 stark jagged deadwood arms + wispy thin hanging moss strip curtains (~78 tris).
            for (int k = 0; k < 3; k++)
            {
                Vector3 p0 = spine[1 + (k % 2)];
                float a = k * 2.10f + variant * 1.1f;
                Vector3 dir = new Vector3(Mathf.Cos(a), SceneryNoise.Range(rng, 0.25f, 0.80f), Mathf.Sin(a)).normalized;
                float len = SceneryNoise.Range(rng, 2.0f, 3.2f);
                Vector3 p1 = p0 + dir * (len * 0.52f);
                Vector3 p2 = p1 + (dir + new Vector3(0.25f, 0.35f, -0.2f)).normalized * (len * 0.52f);
                FoliageMeshes.AddTaperedLimb(b, new[] { p0, p1, p2 }, new[] { 0.16f, 0.09f, 0.025f }, 3, snagPale, wetDark, seed + 100 + k * 41);

                AddSingleMossStrip(b, p1 - Vector3.up * 0.08f, len: SceneryNoise.Range(rng, 1.9f, 3.0f), halfW: 0.19f, mossTop, mossBot, seed + k * 19);
            }

            return b.ToMesh("DeadSnag_" + variant);
        }

        static Mesh BuildLilyPadCluster(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildLilyPadClusterReal(variant);
            var b = new SceneryMeshBuilder();
            int seed = 81100 + variant * 179;
            var rng = new System.Random(seed);

            Color padDark = new Color(0.14f, 0.31f, 0.13f);
            Color padSun  = new Color(0.28f, 0.49f, 0.19f);
            Color bloomC  = variant == 1 ? new Color(0.95f, 0.72f, 0.80f) : new Color(0.96f, 0.94f, 0.84f);
            Color bloomDk = Palette.Darker(bloomC, 0.25f);

            int padCount = 4 + (variant % 2);
            for (int p = 0; p < padCount; p++)
            {
                float a = p * 1.95f + variant;
                float dist = p == 0 ? 0f : SceneryNoise.Range(rng, 0.75f, 1.65f);
                float r = p == 0 ? SceneryNoise.Range(rng, 0.52f, 0.68f) : SceneryNoise.Range(rng, 0.34f, 0.54f);
                Vector3 c = new Vector3(Mathf.Cos(a) * dist, 0.035f, Mathf.Sin(a) * dist);
                float notchStart = SceneryNoise.Range(rng, 0f, 6.28f);

                // Notched flat circular lily pad (6 pie wedges leaving a crisp V-notch, verified +Y upward!).
                const int wedges = 6;
                float arcSpan = Mathf.PI * 1.84f;
                for (int w = 0; w < wedges; w++)
                {
                    float a0 = notchStart + (w / (float)wedges) * arcSpan;
                    float a1 = notchStart + ((w + 1) / (float)wedges) * arcSpan;
                    Vector3 p0 = c + new Vector3(Mathf.Cos(a0) * r, 0f, Mathf.Sin(a0) * r);
                    Vector3 p1 = c + new Vector3(Mathf.Cos(a1) * r, 0f, Mathf.Sin(a1) * r);
                    b.AddFlatTriangle(c, p1, p0, padSun, padDark, padDark);
                }

                // Water-lily flower resting on pad 0 (and pad 2 on variant 2).
                if (p == 0 || (variant == 2 && p == 2))
                {
                    FoliageMeshes.AddSmoothBerryOrNut(b, c + Vector3.up * 0.12f, new Vector3(0.18f, 0.14f, 0.18f), bloomDk, bloomC, Color.white, sway01: -1f);
                }
            }

            return b.ToMesh("LilyPadCluster_" + variant);
        }

        // =====================================================================================
        //  4. SUNNYMEADOW SET — Thatched Stone Cottage, Pasture Stone Wall, Picnic Sets, Ducks, Well/Bench
        // =====================================================================================

        static Mesh BuildStoneCottage(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildStoneCottageReal(variant);
            var b = new SceneryMeshBuilder();
            Color stonePlinth = new Color(0.36f, 0.37f, 0.31f); // mossy stone foundation
            Color stoneWarm   = variant == 0 ? new Color(0.79f, 0.74f, 0.62f) : new Color(0.75f, 0.72f, 0.65f);
            Color stoneAlt    = new Color(0.67f, 0.63f, 0.54f);
            Color stoneChm    = new Color(0.56f, 0.53f, 0.47f);
            Color thatchDark  = new Color(0.46f, 0.36f, 0.19f); // deep eaves shadow thatch
            Color thatchMid   = new Color(0.70f, 0.57f, 0.31f); // warm golden-brown thatched roof
            Color thatchSun   = new Color(0.83f, 0.71f, 0.42f); // sunlit combed straw crest
            Color oakDoor     = new Color(0.38f, 0.24f, 0.14f);
            Color oakDark     = new Color(0.22f, 0.13f, 0.08f);
            Color shutterCol  = variant == 0 ? new Color(0.24f, 0.44f, 0.32f) : new Color(0.30f, 0.46f, 0.56f);
            Color glassWarm   = new Color(0.88f, 0.84f, 0.64f);
            Color flowerPink  = new Color(0.90f, 0.46f, 0.60f);

            float w = variant == 0 ? 9.0f : 9.4f;
            float d = variant == 0 ? 7.2f : 7.4f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = 3.75f;
            float peakH = 7.35f;

            // Mossy stone plinth sunk -0.60 m.
            AddAxisBox(b, -hw - 0.16f, hw + 0.16f, -0.60f, 0.65f, -hd - 0.16f, hd + 0.16f, Palette.Darker(stonePlinth, 0.35f), stonePlinth, stonePlinth);

            // Warm coursed stone walls (2 courses for rich masonry shading).
            AddAxisBox(b, -hw, hw, 0.62f, 2.25f, -hd, hd, stonePlinth, stoneAlt, stoneWarm);
            AddAxisBox(b, -hw, hw, 2.22f, wallH, -hd, hd, stoneAlt, stoneWarm, Palette.Lighter(stoneWarm, 0.08f));

            // Thick rounded overhanging GOLDEN-BROWN THATCHED ROOF (2-slope curved thatch eaves + ridge roll!).
            AddThatchedRoof(b, hw, hd, wallH, peakH, stoneWarm, stoneAlt, thatchDark, thatchMid, thatchSun);

            // Cozy stone chimney with terracotta chimney pots on the -X gable.
            AddAxisBox(b, -hw - 0.75f, -hw + 0.45f, -0.50f, peakH + 0.85f, -0.82f, 0.82f, stonePlinth, stoneChm, stoneWarm);
            FoliageMeshes.AddCylinder(b, new Vector3(-hw - 0.15f, peakH + 0.82f, -0.28f), new Vector3(-hw - 0.15f, peakH + 1.48f, -0.28f),
                0.20f, 0.16f, 5, new Color(0.55f, 0.28f, 0.18f), new Color(0.74f, 0.40f, 0.24f), true, false);
            FoliageMeshes.AddCylinder(b, new Vector3(-hw - 0.15f, peakH + 0.82f,  0.28f), new Vector3(-hw - 0.15f, peakH + 1.42f,  0.28f),
                0.19f, 0.15f, 5, new Color(0.55f, 0.28f, 0.18f), new Color(0.74f, 0.40f, 0.24f), true, false);

            // Oak cottage front door (+Z) with tiny thatched entrance hood.
            AddAxisBox(b, -0.76f, 0.76f, 0.52f, 2.78f, hd - 0.02f, hd + 0.18f, oakDark, oakDoor, oakDoor);
            AddAxisBox(b, -1.05f, 1.05f, 0.08f, 0.52f, hd + 0.05f, hd + 0.85f, stonePlinth, stoneAlt, stoneWarm);
            AddAxisBox(b, -1.25f, 1.25f, 2.80f, 3.25f, hd - 0.05f, hd + 1.15f, thatchDark, thatchMid, thatchSun);

            // Shuttered cottage windows with colourful flower window boxes!
            for (int side = -1; side <= 1; side += 2)
            {
                float cx = side * 2.55f;
                AddAxisBox(b, cx - 0.72f, cx + 0.72f, 1.55f, 2.72f, hd - 0.02f, hd + 0.16f, oakDark, stoneWarm, stoneWarm);
                AddFacadeQuad(b, cx - 0.58f, cx + 0.58f, 1.68f, 2.58f, hd + 0.18f, Palette.Darker(glassWarm, 0.18f), glassWarm);
                // Painted shutters flanking the window
                AddAxisBox(b, cx - 1.05f, cx - 0.70f, 1.55f, 2.72f, hd, hd + 0.16f, Palette.Darker(shutterCol, 0.30f), shutterCol, shutterCol);
                AddAxisBox(b, cx + 0.70f, cx + 1.05f, 1.55f, 2.72f, hd, hd + 0.16f, Palette.Darker(shutterCol, 0.30f), shutterCol, shutterCol);
                // Flower window box with tiny meadow blossoms
                AddAxisBox(b, cx - 0.76f, cx + 0.76f, 1.28f, 1.56f, hd + 0.02f, hd + 0.36f, oakDark, oakDoor, new Color(0.20f, 0.42f, 0.16f));
                FoliageMeshes.AddDiamondPuff(b, new Vector3(cx - 0.32f, 1.66f, hd + 0.22f), new Vector3(0.20f, 0.14f, 0.16f), flowerPink, oakDark, Color.white);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(cx + 0.30f, 1.66f, hd + 0.22f), new Vector3(0.20f, 0.14f, 0.16f), new Color(0.96f, 0.80f, 0.22f), oakDark, Color.white);
            }

            // Variant 1 adds a cosy side stone-and-thatch garden annex on +X.
            if (variant == 1)
            {
                AddAxisBox(b, hw - 0.10f, hw + 2.85f, -0.45f, 2.75f, -2.2f, 2.2f, stonePlinth, stoneAlt, stoneWarm);
                AddAxisBox(b, hw - 0.25f, hw + 3.25f, 2.65f, 3.65f, -2.55f, 2.55f, thatchDark, thatchMid, thatchSun);
            }

            return b.ToMesh("StoneCottage_" + variant);
        }

        static void AddThatchedRoof(SceneryMeshBuilder b, float hw, float hd, float wallH, float peakH,
                                    Color gableCol, Color gableAO, Color thatchDark, Color thatchMid, Color thatchSun)
        {
            // Front (+Z) & back (-Z) stone gable triangles.
            Vector3 fL = new Vector3(-hw, wallH, hd);
            Vector3 fR = new Vector3( hw, wallH, hd);
            Vector3 fP = new Vector3( 0f, peakH - 0.2f, hd);
            b.AddFlatTriangle(fR, fP, fL, gableAO, gableCol, gableAO); // +Z outward

            Vector3 bL = new Vector3(-hw, wallH, -hd);
            Vector3 bR = new Vector3( hw, wallH, -hd);
            Vector3 bP = new Vector3( 0f, peakH - 0.2f, -hd);
            b.AddFlatTriangle(bL, bP, bR, gableAO, gableCol, gableAO); // -Z outward

            // Thick sculpted rounded thatched roof (3 cross-section stations per side -> thick curved eaves!).
            float z0 = -(hd + 0.78f);
            float z1 =  (hd + 0.78f);
            float eaveX = hw + 0.92f;
            float eaveY = wallH - 0.42f;
            float midX  = hw * 0.56f + 0.42f;
            float midY  = Mathf.Lerp(wallH, peakH, 0.62f) + 0.22f;
            float capX  = 0.38f;
            float capY  = peakH + 0.28f;

            Vector2[] profile =
            {
                new Vector2(-eaveX, eaveY - 0.22f),
                new Vector2(-eaveX - 0.10f, eaveY + 0.30f),
                new Vector2(-midX,  midY),
                new Vector2(-capX,  capY),
                new Vector2( capX,  capY),
                new Vector2( midX,  midY),
                new Vector2( eaveX + 0.10f, eaveY + 0.30f),
                new Vector2( eaveX, eaveY - 0.22f)
            };
            Color[] pCols =
            {
                thatchDark, thatchDark, thatchMid, thatchSun, thatchSun, thatchMid, thatchDark, thatchDark
            };

            // Verified outward winding along profile left->top->right with z0 -> z1 (+Z):
            // Cross(d/dz, d/dp) = Cross(+Z, +X) = +Y on top, Cross(+Z, +Y) = -X on left eaves, Cross(+Z, -Y) = +X on right eaves!
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector3 a0 = new Vector3(profile[i].x, profile[i].y, z0);
                Vector3 a1 = new Vector3(profile[i].x, profile[i].y, z1);
                Vector3 c0 = new Vector3(profile[i + 1].x, profile[i + 1].y, z0);
                Vector3 c1 = new Vector3(profile[i + 1].x, profile[i + 1].y, z1);
                b.AddFlatQuad(a0, a1, c1, c0, pCols[i], pCols[i], pCols[i + 1], pCols[i + 1]);
            }

            // Close front (+Z) & back (-Z) thick thatch roof aprons cleanly.
            Vector3 fCenter = new Vector3(0f, wallH + 0.55f, z1);
            Vector3 bCenter = new Vector3(0f, wallH + 0.55f, z0);
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector3 fa = new Vector3(profile[i].x, profile[i].y, z1);
                Vector3 fc = new Vector3(profile[i + 1].x, profile[i + 1].y, z1);
                // Front (+Z): profile goes left(-X) -> top(+Y) -> right(+X) (clockwise from +Z!), wait:
                // Cross(fa - fCenter, fc - fCenter) for top left(-1,1) to right(+1,1): Cross((-1,1,0),(1,1,0)) = (0,0,-2) = -Z!
                // So for +Z outward: (fCenter, fc, fa)!
                b.AddFlatTriangle(fCenter, fc, fa, thatchDark, pCols[i + 1], pCols[i]);

                Vector3 ba = new Vector3(profile[i].x, profile[i].y, z0);
                Vector3 bc = new Vector3(profile[i + 1].x, profile[i + 1].y, z0);
                // Back (-Z): (bCenter, ba, bc)!
                b.AddFlatTriangle(bCenter, ba, bc, thatchDark, pCols[i], pCols[i + 1]);
            }
        }

        static Mesh BuildStoneWallSegment(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildStoneWallSegmentReal(variant);
            var b = new SceneryMeshBuilder();
            Color[] stones =
            {
                new Color(0.68f, 0.65f, 0.57f),
                new Color(0.60f, 0.58f, 0.52f),
                new Color(0.74f, 0.69f, 0.58f)
            };
            Color capSun = new Color(0.80f, 0.77f, 0.69f);
            Color baseAO = new Color(0.32f, 0.33f, 0.27f);

            const int blocks = 3;
            float segLen = FenceBayLength / blocks;
            for (int i = 0; i < blocks; i++)
            {
                float zc = (i + 0.5f) * segLen;
                Color c = stones[(i + variant) % stones.Length];
                b.AddStoneBlock(new Vector3(0f, -0.25f, zc), Vector3.forward,
                    halfWidth: 0.36f, height: 0.88f, halfLength: segLen * 0.51f, topTaper: 0.88f,
                    sideCol: c, topCol: capSun, baseAOCol: baseAO);
                b.AddStoneBlock(new Vector3(0f, 0.62f, zc), Vector3.forward,
                    halfWidth: 0.34f, height: 0.26f, halfLength: segLen * 0.49f, topTaper: 0.80f,
                    sideCol: capSun, topCol: Palette.Lighter(capSun, 0.08f), baseAOCol: c);
            }
            return b.ToMesh("StoneWallSeg_" + variant);
        }

        static Mesh BuildPicnicSet(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildPicnicSetReal(variant);
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.30f, 0.20f, 0.12f);
            Color woodMid   = new Color(0.54f, 0.38f, 0.22f);
            Color woodSun   = new Color(0.68f, 0.52f, 0.34f);
            Color wickerMid = new Color(0.74f, 0.55f, 0.28f);
            Color wickerDk  = new Color(0.48f, 0.33f, 0.15f);
            Color clothA    = variant == 0 ? new Color(0.80f, 0.24f, 0.24f) : new Color(0.28f, 0.48f, 0.74f);
            Color clothB    = new Color(0.95f, 0.93f, 0.87f);

            if (variant == 0)
            {
                // Rustic wooden picnic table with benches, red-and-white checkered cloth & wicker basket (no text!).
                AddAxisBox(b, -1.15f, 1.15f, 0.72f, 0.82f, -0.52f, 0.52f, woodDark, woodMid, woodSun);
                AddAxisBox(b, -1.15f, 1.15f, 0.42f, 0.50f, -1.04f, -0.68f, woodDark, woodMid, woodSun);
                AddAxisBox(b, -1.15f, 1.15f, 0.42f, 0.50f,  0.68f,  1.04f, woodDark, woodMid, woodSun);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float x = sx * 0.76f;
                    AddOrientedBeam(b, new Vector3(x, -0.15f, -0.82f), new Vector3(x, 0.74f,  0.34f), 0.055f, 0.055f, woodDark, woodMid, Vector3.right);
                    AddOrientedBeam(b, new Vector3(x, -0.15f,  0.82f), new Vector3(x, 0.74f, -0.34f), 0.055f, 0.055f, woodDark, woodMid, Vector3.right);
                }

                // Checkered cloth runner across the tabletop (4x2 crisp alternating vertex-coloured squares!).
                for (int ix = 0; ix < 4; ix++)
                {
                    for (int iz = 0; iz < 2; iz++)
                    {
                        float x0 = Mathf.Lerp(-0.76f, 0.76f, ix / 4f);
                        float x1 = Mathf.Lerp(-0.76f, 0.76f, (ix + 1) / 4f);
                        float z0 = iz == 0 ? -0.54f : 0f;
                        float z1 = iz == 0 ? 0f : 0.54f;
                        Color cc = ((ix + iz) & 1) == 0 ? clothA : clothB;
                        b.AddFlatQuad(new Vector3(x0, 0.835f, z0), new Vector3(x0, 0.835f, z1),
                            new Vector3(x1, 0.835f, z1), new Vector3(x1, 0.835f, z0), cc, cc, cc, cc);
                    }
                }

                // Woven wicker picnic basket + apples on tabletop!
                AddAxisBox(b, -0.34f, 0.24f, 0.83f, 1.18f, -0.22f, 0.20f, wickerDk, wickerMid, Palette.Lighter(wickerMid, 0.14f));
                AddOrientedBeam(b, new Vector3(-0.05f, 1.18f, -0.18f), new Vector3(-0.05f, 1.38f, 0f), 0.03f, 0.03f, wickerDk, wickerMid, Vector3.right);
                AddOrientedBeam(b, new Vector3(-0.05f, 1.38f, 0f), new Vector3(-0.05f, 1.18f, 0.18f), 0.03f, 0.03f, wickerDk, wickerMid, Vector3.right);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(0.55f, 0.94f, 0.08f), new Vector3(0.11f, 0.10f, 0.11f), new Color(0.84f, 0.20f, 0.18f), woodDark, Color.white);
                FoliageMeshes.AddDiamondPuff(b, new Vector3(0.72f, 0.93f, -0.08f), new Vector3(0.10f, 0.09f, 0.10f), new Color(0.42f, 0.68f, 0.22f), woodDark, Color.white);
            }
            else
            {
                // Checkered picnic blanket spread on meadow grass + wicker basket + striped sun parasol (no text!).
                const int grid = 4;
                for (int ix = 0; ix < grid; ix++)
                {
                    for (int iz = 0; iz < grid; iz++)
                    {
                        float x0 = Mathf.Lerp(-1.30f, 1.30f, ix / (float)grid);
                        float x1 = Mathf.Lerp(-1.30f, 1.30f, (ix + 1) / (float)grid);
                        float z0 = Mathf.Lerp(-1.15f, 1.15f, iz / (float)grid);
                        float z1 = Mathf.Lerp(-1.15f, 1.15f, (iz + 1) / (float)grid);
                        Color cc = ((ix + iz) & 1) == 0 ? clothA : clothB;
                        b.AddFlatQuad(new Vector3(x0, 0.06f, z0), new Vector3(x0, 0.06f, z1),
                            new Vector3(x1, 0.06f, z1), new Vector3(x1, 0.06f, z0), cc, cc, cc, cc);
                    }
                }
                AddAxisBox(b, -0.62f, -0.02f, 0.05f, 0.44f, -0.24f, 0.22f, wickerDk, wickerMid, Palette.Lighter(wickerMid, 0.14f));
                // Striped garden sun parasol angled over the blanket
                Vector3 poleBot = new Vector3(0.75f, -0.25f, -0.65f);
                Vector3 poleTop = new Vector3(0.35f, 2.35f, -0.25f);
                FoliageMeshes.AddCylinder(b, poleBot, poleTop, 0.045f, 0.04f, 5, woodDark, woodMid, false, false);
                const int segs = 8;
                Vector3 apex = poleTop + Vector3.up * 0.22f;
                var rim = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    rim[j] = poleTop + new Vector3(Mathf.Cos(a) * 1.38f, -0.36f, Mathf.Sin(a) * 1.38f);
                }
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    Color pc = (j & 1) == 0 ? new Color(0.84f, 0.34f, 0.28f) : clothB;
                    Color pcShd = Palette.Darker(pc, 0.30f);
                    b.AddFlatTriangle(apex, rim[jNext], rim[j], pc, pc, pc);
                    b.AddFlatTriangle(poleTop, rim[j], rim[jNext], pcShd, pcShd, pcShd);
                }
            }

            return b.ToMesh("PicnicSet_" + variant);
        }

        static Mesh BuildMeadowDuck(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildMeadowDuckReal(variant);
            var b = new SceneryMeshBuilder();
            bool mallard = variant == 0;
            Color bodyMid = mallard ? new Color(0.56f, 0.46f, 0.36f) : new Color(0.94f, 0.92f, 0.86f);
            Color bodyShd = Palette.Darker(bodyMid, 0.30f);
            Color headCol = mallard ? new Color(0.10f, 0.36f, 0.22f) : new Color(0.96f, 0.95f, 0.90f);
            Color billCol = new Color(0.94f, 0.62f, 0.14f);
            Color ripple  = new Color(0.76f, 0.88f, 0.92f);

            // Plump floating duck body + tilted tail + neck & head + orange bill (+Z forward).
            FoliageMeshes.AddOrganicCanopyLobe(b, new Vector3(0f, 0.20f, 0f), new Vector3(0.28f, 0.22f, 0.42f),
                segs: 6, rings: 2, noiseAmp: 0.05f, seed: 83100 + variant, minY: 0f, maxY: 0.45f,
                bodyShd, bodyMid, Palette.Lighter(bodyMid, 0.10f));
            FoliageMeshes.AddCylinder(b, new Vector3(0f, 0.32f, 0.22f), new Vector3(0f, 0.54f, 0.30f), 0.11f, 0.09f, 5, bodyShd, headCol, false, false);
            FoliageMeshes.AddDiamondPuff(b, new Vector3(0f, 0.60f, 0.33f), new Vector3(0.14f, 0.14f, 0.15f), headCol, Palette.Darker(headCol, 0.28f), Palette.Lighter(headCol, 0.10f));
            AddOrientedBeam(b, new Vector3(0f, 0.58f, 0.42f), new Vector3(0f, 0.56f, 0.62f), 0.055f, 0.032f, Palette.Darker(billCol, 0.2f), billCol, Vector3.up);

            // Subtle pale ripple ring right on the pond surface.
            const int segs = 8;
            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                Vector3 in0  = new Vector3(Mathf.Cos(a0) * 0.48f, 0.03f, Mathf.Sin(a0) * 0.60f);
                Vector3 out0 = new Vector3(Mathf.Cos(a0) * 0.62f, 0.03f, Mathf.Sin(a0) * 0.74f);
                Vector3 in1  = new Vector3(Mathf.Cos(a1) * 0.48f, 0.03f, Mathf.Sin(a1) * 0.60f);
                Vector3 out1 = new Vector3(Mathf.Cos(a1) * 0.62f, 0.03f, Mathf.Sin(a1) * 0.74f);
                // Upward +Y winding: (in0, out0, out1, in1)? Check at a0=0 (+X), a1=+Z:
                // out0-in0 = +X, in1-in0 = +Z. Cross(+Z, +X) = +Y => (in0, in1, out1, out0)!
                b.AddFlatQuad(in0, in1, out1, out0, ripple, ripple, ripple, ripple);
            }

            return b.ToMesh("MeadowDuck_" + variant);
        }

        static Mesh BuildMeadowWellOrBench(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces) return BuildMeadowWellOrBenchReal(variant);
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.28f, 0.19f, 0.12f);
            Color woodMid   = new Color(0.52f, 0.37f, 0.22f);
            Color woodSun   = new Color(0.66f, 0.50f, 0.32f);

            if (variant == 0)
            {
                // Rustic stone wishing well with twin posts and small pitched roof hood.
                Color stoneCol = new Color(0.68f, 0.65f, 0.58f);
                Color stoneAO  = new Color(0.34f, 0.34f, 0.29f);
                Color roofCol  = new Color(0.70f, 0.56f, 0.31f);
                Color roofDark = new Color(0.45f, 0.35f, 0.18f);

                FoliageMeshes.AddCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0f, 0.96f, 0f),
                    0.82f, 0.78f, 8, stoneAO, stoneCol, true, false);
                AddAxisBox(b, -0.78f, -0.64f, 0.85f, 2.35f, -0.08f, 0.08f, woodDark, woodMid, woodSun);
                AddAxisBox(b,  0.64f,  0.78f, 0.85f, 2.35f, -0.08f, 0.08f, woodDark, woodMid, woodSun);
                FoliageMeshes.AddCylinder(b, new Vector3(-0.68f, 1.55f, 0f), new Vector3(0.68f, 1.55f, 0f),
                    0.07f, 0.07f, 5, woodDark, woodMid, false, false);
                AddGableRoofWithTrim(b, 0.92f, 0.85f, 2.22f, 3.05f, 0.22f, 0.20f,
                    woodMid, woodDark, roofDark, roofCol, woodSun, woodDark);
            }
            else
            {
                // Cozy wooden meadow park bench with dark iron-style legs.
                Color iron = new Color(0.18f, 0.19f, 0.21f);
                AddAxisBox(b, -1.05f, 1.05f, 0.45f, 0.53f, -0.26f, 0.24f, woodDark, woodMid, woodSun);
                AddAxisBox(b, -1.05f, 1.05f, 0.68f, 0.98f, -0.34f, -0.24f, woodDark, woodMid, woodSun);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float x = sx * 0.82f;
                    AddAxisBox(b, x - 0.06f, x + 0.06f, -0.15f, 0.50f,  0.14f,  0.24f, iron, iron, iron);
                    AddAxisBox(b, x - 0.06f, x + 0.06f, -0.15f, 0.96f, -0.34f, -0.22f, iron, iron, iron);
                }
            }
            return b.ToMesh("MeadowWellOrBench_" + variant);
        }

        // =====================================================================================
        //  VERIFIED LOW-LEVEL ARCHITECTURAL & GEOMETRY HELPERS
        // =====================================================================================

        static void AddGableRoofWithTrim(SceneryMeshBuilder b, float hw, float hd, float wallH, float peakH,
                                         float overhangX, float overhangZ,
                                         Color gableWall, Color gableAO, Color roofDark, Color roofLight,
                                         Color trimLight, Color trimDark, float overhangZBack = -1f)
        {
            // Front (+Z) & Back (-Z) triangular gable walls.
            b.AddFlatTriangle(new Vector3( hw, wallH,  hd), new Vector3(0f, peakH,  hd), new Vector3(-hw, wallH,  hd), gableAO, gableWall, gableAO);
            b.AddFlatTriangle(new Vector3(-hw, wallH, -hd), new Vector3(0f, peakH, -hd), new Vector3( hw, wallH, -hd), gableAO, gableWall, gableAO);

            float slopeLen = Mathf.Max(0.1f, hw);
            float slopePerX = (peakH - wallH) / slopeLen;
            float eaveX = hw + overhangX;
            float eaveY = wallH - overhangX * slopePerX;
            float rPeakY = peakH + 0.16f;
            float backOver = overhangZBack >= 0f ? overhangZBack : overhangZ;
            float z0 = -(hd + backOver);
            float z1 =  (hd + overhangZ);
            float thick = 0.18f;

            // Left roof slope (-X, +Y): top & underside.
            Vector3 lEave0 = new Vector3(-eaveX, eaveY, z0);
            Vector3 lEave1 = new Vector3(-eaveX, eaveY, z1);
            Vector3 peak0  = new Vector3(0f, rPeakY, z0);
            Vector3 peak1  = new Vector3(0f, rPeakY, z1);
            // Cross(lEave1-lEave0, peak1-lEave0) = Cross(+Z, +X+Y) = (-Y?, wait: Cross((0,0,1), (1,1,0)) = (-1, +1, 0) = (-X, +Y) OUTWARD!)
            b.AddFlatQuad(lEave0, lEave1, peak1, peak0, roofDark, roofDark, roofLight, roofLight);
            b.AddFlatQuad(lEave0 - Vector3.up * thick, peak0 - Vector3.up * thick, peak1 - Vector3.up * thick, lEave1 - Vector3.up * thick,
                roofDark, roofDark, roofDark, roofDark);

            // Right roof slope (+X, +Y): top & underside.
            Vector3 rEave0 = new Vector3(eaveX, eaveY, z0);
            Vector3 rEave1 = new Vector3(eaveX, eaveY, z1);
            // Cross(peak1-peak0, rEave1-peak0) = Cross((0,0,1), (1,-1,0)) = (+1, +1, 0) = (+X, +Y) OUTWARD!
            b.AddFlatQuad(peak0, peak1, rEave1, rEave0, roofLight, roofLight, roofDark, roofDark);
            b.AddFlatQuad(peak0 - Vector3.up * thick, rEave0 - Vector3.up * thick, rEave1 - Vector3.up * thick, peak1 - Vector3.up * thick,
                roofDark, roofDark, roofDark, roofDark);

            // Crisp fascia & bargeboard trim beams along the front & back gables and eaves.
            AddOrientedBeam(b, lEave1, peak1, 0.08f, 0.14f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, rEave1, peak1, 0.08f, 0.14f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, lEave0, peak0, 0.08f, 0.14f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, rEave0, peak0, 0.08f, 0.14f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, lEave0, lEave1, 0.07f, 0.12f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, rEave0, rEave1, 0.07f, 0.12f, trimDark, trimLight, Vector3.up);
        }

        static void AddFacadeQuad(SceneryMeshBuilder b, float minX, float maxX, float minY, float maxY, float z,
                                  Color colBot, Color colTop)
        {
            b.AddFlatQuad(
                new Vector3(maxX, minY, z),
                new Vector3(maxX, maxY, z),
                new Vector3(minX, maxY, z),
                new Vector3(minX, minY, z),
                colBot, colTop, colTop, colBot);
        }

        internal static void AddAxisBox(SceneryMeshBuilder b,
                                        float minX, float maxX, float minY, float maxY, float minZ, float maxZ,
                                        Color sideBot, Color sideTop, Color topCol, bool includeBottom = false)
        {
            Vector3 p000 = new Vector3(minX, minY, minZ);
            Vector3 p100 = new Vector3(maxX, minY, minZ);
            Vector3 p101 = new Vector3(maxX, minY, maxZ);
            Vector3 p001 = new Vector3(minX, minY, maxZ);

            Vector3 p010 = new Vector3(minX, maxY, minZ);
            Vector3 p110 = new Vector3(maxX, maxY, minZ);
            Vector3 p111 = new Vector3(maxX, maxY, maxZ);
            Vector3 p011 = new Vector3(minX, maxY, maxZ);

            b.AddFlatQuad(p010, p011, p111, p110, topCol, topCol, topCol, topCol);
            if (includeBottom)
                b.AddFlatQuad(p100, p101, p001, p000, sideBot, sideBot, sideBot, sideBot);
            b.AddFlatQuad(p100, p110, p111, p101, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p001, p011, p010, p000, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p101, p111, p011, p001, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p000, p010, p110, p100, sideBot, sideTop, sideTop, sideBot);
        }

        internal static void AddOrientedBeam(SceneryMeshBuilder b, Vector3 a, Vector3 end,
                                             float halfW, float halfH, Color colDark, Color colLight, Vector3 upHint)
        {
            Vector3 fwd = end - a;
            if (fwd.sqrMagnitude < 1e-8f) return;
            fwd.Normalize();

            Vector3 uh = Mathf.Abs(Vector3.Dot(fwd, upHint)) > 0.94f
                ? (Mathf.Abs(fwd.y) < 0.9f ? Vector3.up : Vector3.right)
                : upHint;
            Vector3 r = Vector3.Cross(uh, fwd).normalized;
            Vector3 u = Vector3.Cross(fwd, r).normalized;

            Vector3 a00 = a - r * halfW - u * halfH;
            Vector3 a10 = a + r * halfW - u * halfH;
            Vector3 a11 = a + r * halfW + u * halfH;
            Vector3 a01 = a - r * halfW + u * halfH;

            Vector3 b00 = end - r * halfW - u * halfH;
            Vector3 b10 = end + r * halfW - u * halfH;
            Vector3 b11 = end + r * halfW + u * halfH;
            Vector3 b01 = end - r * halfW + u * halfH;

            b.AddFlatQuad(a01, b01, b11, a11, colLight, colLight, colLight, colLight);
            b.AddFlatQuad(a10, b10, b00, a00, colDark, colDark, colDark, colDark);
            b.AddFlatQuad(a10, a11, b11, b10, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b00, b01, a01, a00, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b10, b11, b01, b00, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(a00, a01, a11, a10, colDark, colLight, colLight, colDark);
        }

        // =====================================================================================
        //  REAL-LOOK WATER SURFACE MESH BUILDERS (depth/accent vertex colours for CR_Water)
        // =====================================================================================

        static Mesh BuildPondWaterMeshReal(GreenWorldLayout.PondSite pond, int seed)
        {
            const int segs = 28;
            float rx = pond.RadiusX * 1.28f;
            float rz = pond.RadiusZ * 1.28f;
            float cosY = Mathf.Cos(pond.YawRad);
            float sinY = Mathf.Sin(pond.YawRad);

            // Center + inner ring (0.58) + outer rim ring (1.00) so depth & shoreline shade smoothly.
            int vCount = 1 + segs * 2;
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var cols = new Color[vCount];
            var tris = new int[segs * 9];

            verts[0] = new Vector3(pond.Center.x, pond.WaterY, pond.Center.z);
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);
            cols[0] = new Color(0.92f, 0.0f, 0.42f, 0f);

            for (int j = 0; j < segs; j++)
            {
                float ang = (j / (float)segs) * (Mathf.PI * 2f);
                float wobble = 0.10f * Mathf.Sin(ang * 3f + seed * 0.37f)
                             + 0.06f * Mathf.Cos(ang * 5f - seed * 0.19f);
                float ca = Mathf.Cos(ang) * (1f + wobble);
                float sa = Mathf.Sin(ang) * (1f + wobble);

                for (int r = 0; r < 2; r++)
                {
                    float frac = r == 0 ? 0.58f : 1.00f;
                    float lx = ca * rx * frac;
                    float lz = sa * rz * frac;
                    float wx = pond.Center.x + lx * cosY - lz * sinY;
                    float wz = pond.Center.z + lx * sinY + lz * cosY;
                    int idx = 1 + r * segs + j;
                    verts[idx] = new Vector3(wx, pond.WaterY, wz);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(0.5f + Mathf.Cos(ang) * 0.5f * frac, 0.5f + Mathf.Sin(ang) * 0.5f * frac);
                    cols[idx] = r == 0
                        ? new Color(0.62f, 0.02f, 0.38f, 0f)
                        : new Color(0.08f, 0.22f, 0.28f, 0f);
                }
            }

            int t = 0;
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                int in0 = 1 + j;
                int in1 = 1 + jn;
                int out0 = 1 + segs + j;
                int out1 = 1 + segs + jn;

                // Upward (+Y) winding matching classic BuildPondWaterMesh.
                tris[t++] = 0; tris[t++] = in1; tris[t++] = in0;
                tris[t++] = in0; tris[t++] = in1; tris[t++] = out1;
                tris[t++] = in0; tris[t++] = out1; tris[t++] = out0;
            }

            var mesh = new Mesh { name = "PondWater_R" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh BuildStreamWaterMeshReal(GreenWorldLayout.StreamPath stream)
        {
            var pts = stream.Points;
            if (pts == null || pts.Length < 2) return null;

            int n = pts.Length;
            float hw = stream.HalfWidth * 1.45f;
            const int colsAcross = 4;
            float[] latFracs = { -1.0f, -0.42f, 0.42f, 1.0f };
            float[] depths   = { 0.08f,  0.84f, 0.84f, 0.08f };
            float[] foams    = { 0.30f,  0.04f, 0.04f, 0.30f };

            var verts = new Vector3[n * colsAcross];
            var norms = new Vector3[n * colsAcross];
            var uvs = new Vector2[n * colsAcross];
            var cols = new Color[n * colsAcross];
            var tris = new int[(n - 1) * (colsAcross - 1) * 6];

            float dist = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 fwd = i == 0 ? pts[1] - pts[0]
                    : (i == n - 1 ? pts[n - 1] - pts[n - 2] : pts[i + 1] - pts[i - 1]);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                float taper = (i == 0 || i == n - 1) ? 0.55f : 1.0f;
                Vector3 c = new Vector3(pts[i].x, pts[i].y - 0.26f, pts[i].z);

                for (int k = 0; k < colsAcross; k++)
                {
                    int idx = i * colsAcross + k;
                    verts[idx] = c + right * (latFracs[k] * hw * taper);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(k / (float)(colsAcross - 1), dist * 0.1f);
                    cols[idx] = new Color(depths[k], foams[k], 0.24f, 0f);
                }
                if (i < n - 1) dist += Vector3.Distance(pts[i], pts[i + 1]);
            }

            int t = 0;
            for (int i = 0; i < n - 1; i++)
            {
                for (int k = 0; k < colsAcross - 1; k++)
                {
                    int a = i * colsAcross + k;
                    int b = a + 1;
                    int c = (i + 1) * colsAcross + k;
                    int d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }

            var mesh = new Mesh { name = "ForestStreamWater_R" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // =====================================================================================
        //  REAL-LOOK LOW-LEVEL ARCHITECTURE, CARPENTRY & STONE HELPERS
        // =====================================================================================

        static void AddWrappedCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                       float rBot, float rTop, int segs,
                                       Color colBot, Color colTop, bool capTop, bool capBot,
                                       float vOffset = 0f, float wobbleAmp = 0f, int seed = 0)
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
            var nrms = new Vector3[segs];

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                float wb = wobbleAmp > 0f ? (1f + (SceneryNoise.Hash(j, seed, 11) - 0.5f) * 2f * wobbleAmp) : 1f;
                float wt = wobbleAmp > 0f ? (1f + (SceneryNoise.Hash(j, seed, 29) - 0.5f) * 2f * wobbleAmp) : 1f;
                bot[j] = botCenter + dir * (rBot * wb);
                top[j] = topCenter + dir * (rTop * wt);
                nrms[j] = dir;
            }

            float circ = Mathf.Max(0.15f, Mathf.PI * (rBot + rTop));
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                float u0 = (j / (float)segs) * circ;
                float u1 = ((j + 1) / (float)segs) * circ;
                b.AddSmoothQuadWithUV(
                    bot[j], top[j], top[jn], bot[jn],
                    nrms[j], nrms[j], nrms[jn], nrms[jn],
                    colBot, colTop, colTop, colBot,
                    new Vector2(u0, vOffset), new Vector2(u0, vOffset + len),
                    new Vector2(u1, vOffset + len), new Vector2(u1, vOffset));
                if (capTop)
                    b.AddFlatTriangle(topCenter, top[jn], top[j], colTop, colTop, colTop);
                if (capBot)
                    b.AddFlatTriangle(botCenter, bot[j], bot[jn], colBot, colBot, colBot);
            }
        }

        internal static void AddChippedStoneBlock(SceneryMeshBuilder b, Vector3 baseCenter, Vector3 fwd,
                                                  float halfWidth, float height, float halfLength, float topTaper,
                                                  Color sideCol, Color topCol, Color baseAOCol, int seed)
        {
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f).normalized;

            float tw = halfWidth * topTaper;
            float tl = halfLength * topTaper;

            float j00 = (SceneryNoise.Hash(seed, 1, 7) - 0.5f) * 0.06f;
            float j10 = (SceneryNoise.Hash(seed, 2, 13) - 0.5f) * 0.06f;
            float j11 = (SceneryNoise.Hash(seed, 3, 19) - 0.5f) * 0.06f;
            float j01 = (SceneryNoise.Hash(seed, 4, 29) - 0.5f) * 0.06f;

            Vector3 b00 = baseCenter - r * (halfWidth * (1f + j00)) - f * halfLength;
            Vector3 b10 = baseCenter + r * (halfWidth * (1f + j10)) - f * halfLength;
            Vector3 b11 = baseCenter + r * (halfWidth * (1f + j11)) + f * halfLength;
            Vector3 b01 = baseCenter - r * (halfWidth * (1f + j01)) + f * halfLength;

            Vector3 t00 = baseCenter + Vector3.up * (height * (1f + j00)) - r * (tw * (1f - j01)) - f * tl;
            Vector3 t10 = baseCenter + Vector3.up * (height * (1f + j10)) + r * (tw * (1f - j11)) - f * tl;
            Vector3 t11 = baseCenter + Vector3.up * (height * (1f + j11)) + r * (tw * (1f - j00)) + f * tl;
            Vector3 t01 = baseCenter + Vector3.up * (height * (1f + j01)) - r * (tw * (1f - j10)) + f * tl;

            b.AddFlatQuad(t00, t01, t11, t10, topCol, topCol, topCol, topCol);
            b.AddFlatQuad(b10, t10, t11, b11, baseAOCol, sideCol, sideCol, baseAOCol);
            b.AddFlatQuad(b01, t01, t00, b00, baseAOCol, sideCol, sideCol, baseAOCol);
            b.AddFlatQuad(b11, t11, t01, b01, baseAOCol, sideCol, sideCol, baseAOCol);
            b.AddFlatQuad(b00, t00, t10, b10, baseAOCol, sideCol, sideCol, baseAOCol);
        }

        /// <summary>
        /// Multi-span sagging gable roof with exposed under-eave rafter tails, overhanging eaves,
        /// ridge cap course and timber bargeboards. Ridge &amp; eaves dip gently mid-span for old-building realism.
        /// </summary>
        static void AddSaggingGableRoof(SceneryMeshBuilder b, float hw, float hd, float wallH, float peakH,
                                        float overhangX, float overhangZFront, float overhangZBack,
                                        float sagAmp, int spans,
                                        int gableSurf, float gableTint, bool gableTurn, Color gableCol, Color gableAO,
                                        int roofSurf, float roofTint, Color roofDark, Color roofMid, Color roofSun,
                                        int trimSurf, Color trimDark, Color trimLight,
                                        int ridgeSurf, Color ridgeCol, int patchSurf = 0, int seed = 0)
        {
            // Front (+Z) & back (-Z) gable walls.
            SetSurf(b, gableSurf, gableTint, turn: gableTurn, shade: 0.08f);
            b.AddFlatTriangle(new Vector3( hw, wallH,  hd), new Vector3(0f, peakH,  hd), new Vector3(-hw, wallH,  hd), gableAO, gableCol, gableAO);
            b.AddFlatTriangle(new Vector3(-hw, wallH, -hd), new Vector3(0f, peakH, -hd), new Vector3( hw, wallH, -hd), gableAO, gableCol, gableAO);

            float slopePerX = (peakH - wallH) / Mathf.Max(0.1f, hw);
            float eaveX = hw + overhangX;
            float eaveY = wallH - overhangX * slopePerX;
            float rPeakY = peakH + 0.16f;
            float zMin = -(hd + overhangZBack);
            float zMax =  (hd + overhangZFront);
            const float thick = 0.17f;

            int segCount = Mathf.Max(2, spans);
            for (int s = 0; s < segCount; s++)
            {
                float u0 = s / (float)segCount;
                float u1 = (s + 1) / (float)segCount;
                float z0 = Mathf.Lerp(zMin, zMax, u0);
                float z1 = Mathf.Lerp(zMin, zMax, u1);
                float sag0 = Mathf.Sin(u0 * Mathf.PI) * sagAmp;
                float sag1 = Mathf.Sin(u1 * Mathf.PI) * sagAmp;

                bool rustPatch = patchSurf > 0 && ((s == 1 && (seed & 1) == 0) || (s == segCount - 2 && (seed & 1) == 1));
                int surfL = rustPatch ? patchSurf : roofSurf;
                int surfR = (patchSurf > 0 && s == segCount / 2) ? patchSurf : roofSurf;

                Vector3 lE0 = new Vector3(-eaveX, eaveY - sag0 * 0.72f, z0);
                Vector3 lE1 = new Vector3(-eaveX, eaveY - sag1 * 0.72f, z1);
                Vector3 p0  = new Vector3(0f, rPeakY - sag0, z0);
                Vector3 p1  = new Vector3(0f, rPeakY - sag1, z1);
                Vector3 rE0 = new Vector3( eaveX, eaveY - sag0 * 0.72f, z0);
                Vector3 rE1 = new Vector3( eaveX, eaveY - sag1 * 0.72f, z1);

                // Top roof slopes with subtle span hue variation.
                Color cLowL = Color.Lerp(roofDark, roofMid, (s & 1) == 0 ? 0.25f : 0.45f);
                Color cTopL = Color.Lerp(roofMid, roofSun, (s & 1) == 0 ? 0.65f : 0.45f);
                SetSurf(b, surfL, roofTint, turn: false, shade: 0.04f);
                b.AddFlatQuad(lE0, lE1, p1, p0, cLowL, cLowL, cTopL, cTopL);

                Color cLowR = Color.Lerp(roofDark, roofMid, (s & 1) == 0 ? 0.40f : 0.20f);
                Color cTopR = Color.Lerp(roofMid, roofSun, (s & 1) == 0 ? 0.50f : 0.75f);
                SetSurf(b, surfR, roofTint, turn: false, shade: 0.04f);
                b.AddFlatQuad(p0, p1, rE1, rE0, cTopR, cTopR, cLowR, cLowR);

                // Dark shaded eaves underside so roof overhang reads crisp and solid from street level.
                SetSurf(b, trimSurf, 0.40f, turn: false, shade: 0.42f);
                b.AddFlatQuad(lE0 - Vector3.up * thick, p0 - Vector3.up * thick, p1 - Vector3.up * thick, lE1 - Vector3.up * thick,
                    trimDark, trimDark, trimDark, trimDark);
                b.AddFlatQuad(p0 - Vector3.up * thick, rE0 - Vector3.up * thick, rE1 - Vector3.up * thick, p1 - Vector3.up * thick,
                    trimDark, trimDark, trimDark, trimDark);

                // Exposed timber eave fascia / drip trim along outer edge.
                SetSurf(b, trimSurf, 0.35f, turn: false, shade: 0.16f);
                AddOrientedBeam(b, lE0 - Vector3.up * (thick * 0.5f), lE1 - Vector3.up * (thick * 0.5f), 0.06f, 0.10f, trimDark, trimLight, Vector3.up);
                AddOrientedBeam(b, rE0 - Vector3.up * (thick * 0.5f), rE1 - Vector3.up * (thick * 0.5f), 0.06f, 0.10f, trimDark, trimLight, Vector3.up);

                // Raised ridge cap / flashing beam along sagging crest.
                SetSurf(b, ridgeSurf, 0.48f, turn: false, shade: 0.08f);
                AddOrientedBeam(b, p0 + Vector3.up * 0.06f, p1 + Vector3.up * 0.06f, 0.14f, 0.11f, Palette.Darker(ridgeCol, 0.28f), ridgeCol, Vector3.up);
            }

            // Front & back gable bargeboards + protruding under-eave rafter tails.
            SetSurf(b, trimSurf, 0.36f, turn: false, shade: 0.14f);
            Vector3 lFront = new Vector3(-eaveX, eaveY, zMax);
            Vector3 rFront = new Vector3( eaveX, eaveY, zMax);
            Vector3 pFront = new Vector3(0f, rPeakY, zMax);
            Vector3 lBack  = new Vector3(-eaveX, eaveY, zMin);
            Vector3 rBack  = new Vector3( eaveX, eaveY, zMin);
            Vector3 pBack  = new Vector3(0f, rPeakY, zMin);

            AddOrientedBeam(b, lFront, pFront, 0.07f, 0.14f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, rFront, pFront, 0.07f, 0.14f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, lBack,  pBack,  0.07f, 0.14f, trimDark, trimLight, Vector3.up);
            AddOrientedBeam(b, rBack,  pBack,  0.07f, 0.14f, trimDark, trimLight, Vector3.up);

            // Under-eave rafter tails poking out below both side eaves.
            SetSurf(b, trimSurf, 0.42f, turn: false, shade: 0.34f);
            int rafters = Mathf.Clamp(Mathf.RoundToInt((zMax - zMin) / 2.2f), 3, 7);
            for (int r = 0; r < rafters; r++)
            {
                float u = (r + 0.5f) / rafters;
                float rz = Mathf.Lerp(zMin + 0.45f, zMax - 0.45f, u);
                float sag = Mathf.Sin(u * Mathf.PI) * sagAmp * 0.72f;
                float ry = eaveY - sag - 0.14f;
                AddAxisBox(b, -eaveX + 0.04f, -hw + 0.05f, ry - 0.08f, ry + 0.06f, rz - 0.055f, rz + 0.055f, trimDark, trimLight, trimLight, includeBottom: true);
                AddAxisBox(b,  hw - 0.05f,  eaveX - 0.04f, ry - 0.08f, ry + 0.06f, rz - 0.055f, rz + 0.055f, trimDark, trimLight, trimLight, includeBottom: true);
            }
        }

        /// <summary>
        /// Recessed paned window on a +Z or +/-X facade with sill, lintel, outer casing frame
        /// and slim cross glazing mullions.
        /// </summary>
        static void AddFramedWindowZ(SceneryMeshBuilder b, float cx, float yBot, float yTop, float wallZ,
                                     float halfW, int panesX, int panesY,
                                     int frameSurf, Color frameDark, Color frameLight,
                                     int sillSurf, Color sillCol, Color glassBot, Color glassTop)
        {
            const float fThick = 0.09f;
            float zOut = wallZ + 0.11f;

            // Dark recessed pane backing (no photo so glass reads crisp and deep).
            SetSurf(b, 0, 0f, false, 0.30f);
            AddFacadeQuad(b, cx - halfW + 0.04f, cx + halfW - 0.04f, yBot + 0.04f, yTop - 0.04f, wallZ + 0.03f, glassBot, glassTop);

            // Projecting stone/timber sill & header lintel.
            SetSurf(b, sillSurf, 0.50f, false, 0.14f);
            AddAxisBox(b, cx - halfW - 0.12f, cx + halfW + 0.12f, yBot - 0.10f, yBot + 0.05f, wallZ - 0.02f, zOut + 0.07f,
                Palette.Darker(sillCol, 0.30f), sillCol, Palette.Lighter(sillCol, 0.08f), includeBottom: true);
            AddAxisBox(b, cx - halfW - 0.10f, cx + halfW + 0.10f, yTop - 0.04f, yTop + 0.14f, wallZ - 0.02f, zOut + 0.04f,
                Palette.Darker(sillCol, 0.32f), sillCol, sillCol, includeBottom: true);

            // Outer vertical jamb frames & internal mullions.
            SetSurf(b, frameSurf, 0.38f, turn: true, shade: 0.12f);
            AddAxisBox(b, cx - halfW - fThick * 0.5f, cx - halfW + fThick * 0.5f, yBot, yTop, wallZ, zOut, frameDark, frameLight, frameLight);
            AddAxisBox(b, cx + halfW - fThick * 0.5f, cx + halfW + fThick * 0.5f, yBot, yTop, wallZ, zOut, frameDark, frameLight, frameLight);

            for (int px = 1; px < panesX; px++)
            {
                float mx = Mathf.Lerp(cx - halfW, cx + halfW, px / (float)panesX);
                AddAxisBox(b, mx - 0.028f, mx + 0.028f, yBot + 0.04f, yTop - 0.04f, wallZ + 0.02f, wallZ + 0.075f, frameDark, frameLight, frameLight);
            }
            SetSurf(b, frameSurf, 0.38f, turn: false, shade: 0.10f);
            for (int py = 1; py < panesY; py++)
            {
                float my = Mathf.Lerp(yBot, yTop, py / (float)panesY);
                AddAxisBox(b, cx - halfW + 0.04f, cx + halfW - 0.04f, my - 0.026f, my + 0.026f, wallZ + 0.02f, wallZ + 0.075f, frameDark, frameLight, frameLight);
            }
        }

        static void AddFramedWindowX(SceneryMeshBuilder b, float wallX, int sideSign, float cz, float yBot, float yTop,
                                     float halfW, int frameSurf, Color frameDark, Color frameLight, Color glassCol)
        {
            float xIn = wallX;
            float xOut = wallX + sideSign * 0.11f;
            float xMin = Mathf.Min(xIn, xOut);
            float xMax = Mathf.Max(xIn, xOut);
            float gx = wallX + sideSign * 0.035f;

            SetSurf(b, 0, 0f, false, 0.32f);
            if (sideSign > 0)
                b.AddFlatQuad(new Vector3(gx, yBot + 0.04f, cz - halfW + 0.04f), new Vector3(gx, yTop - 0.04f, cz - halfW + 0.04f),
                    new Vector3(gx, yTop - 0.04f, cz + halfW - 0.04f), new Vector3(gx, yBot + 0.04f, cz + halfW - 0.04f),
                    glassCol, glassCol, glassCol, glassCol);
            else
                b.AddFlatQuad(new Vector3(gx, yBot + 0.04f, cz + halfW - 0.04f), new Vector3(gx, yTop - 0.04f, cz + halfW - 0.04f),
                    new Vector3(gx, yTop - 0.04f, cz - halfW + 0.04f), new Vector3(gx, yBot + 0.04f, cz - halfW + 0.04f),
                    glassCol, glassCol, glassCol, glassCol);

            SetSurf(b, frameSurf, 0.40f, turn: false, shade: 0.14f);
            AddAxisBox(b, xMin, xMax + (sideSign > 0 ? 0.04f : 0f), yBot - 0.08f, yBot + 0.05f, cz - halfW - 0.08f, cz + halfW + 0.08f, frameDark, frameLight, frameLight, true);
            AddAxisBox(b, xMin - (sideSign < 0 ? 0.04f : 0f), xMax, yTop - 0.04f, yTop + 0.10f, cz - halfW - 0.08f, cz + halfW + 0.08f, frameDark, frameLight, frameLight, true);

            SetSurf(b, frameSurf, 0.40f, turn: true, shade: 0.14f);
            AddAxisBox(b, xMin, xMax, yBot, yTop, cz - halfW - 0.04f, cz - halfW + 0.04f, frameDark, frameLight, frameLight);
            AddAxisBox(b, xMin, xMax, yBot, yTop, cz + halfW - 0.04f, cz + halfW + 0.04f, frameDark, frameLight, frameLight);
            // Cross muntins
            float mxMin = Mathf.Min(wallX + sideSign * 0.02f, wallX + sideSign * 0.075f);
            float mxMax = Mathf.Max(wallX + sideSign * 0.02f, wallX + sideSign * 0.075f);
            AddAxisBox(b, mxMin, mxMax, yBot + 0.04f, yTop - 0.04f, cz - 0.025f, cz + 0.025f, frameDark, frameLight, frameLight);
            float midY = (yBot + yTop) * 0.5f;
            AddAxisBox(b, mxMin, mxMax, midY - 0.025f, midY + 0.025f, cz - halfW + 0.04f, cz + halfW - 0.04f, frameDark, frameLight, frameLight);
        }

        /// <summary>Slumped tied burlap grain sack in Linen with pinched twine neck (no cartoon sphere).</summary>
        static void AddBurlapSack(SceneryMeshBuilder b, Vector3 basePos, float radius, float height, float leanX, float leanZ, int seed)
        {
            Color linenDark = new Color(0.42f, 0.36f, 0.26f);
            Color linenMid  = new Color(0.66f, 0.58f, 0.44f);
            Color linenSun  = new Color(0.76f, 0.69f, 0.55f);
            Color twineCol  = new Color(0.32f, 0.22f, 0.12f);

            const int segs = 7;
            Vector3 c0 = basePos + new Vector3(0f, -0.02f, 0f);
            Vector3 c1 = basePos + new Vector3(leanX * 0.35f, height * 0.38f, leanZ * 0.35f);
            Vector3 c2 = basePos + new Vector3(leanX * 0.78f, height * 0.76f, leanZ * 0.78f);
            Vector3 c3 = basePos + new Vector3(leanX, height * 0.88f, leanZ);
            Vector3 c4 = basePos + new Vector3(leanX * 1.08f, height, leanZ * 1.08f);

            SetSurf(b, RealLook.Linen, 0.50f, false, 0.22f);
            AddWrappedCylinder(b, c0, c1, radius * 0.94f, radius * 1.08f, segs, linenDark, linenMid, false, false, 0f, 0.12f, seed);
            SetSurf(b, RealLook.Linen, 0.50f, false, 0.06f);
            AddWrappedCylinder(b, c1, c2, radius * 1.08f, radius * 0.72f, segs, linenMid, linenSun, false, false, height * 0.38f, 0.14f, seed + 17);
            AddWrappedCylinder(b, c2, c3, radius * 0.72f, radius * 0.34f, segs, linenMid, linenDark, false, false, height * 0.76f, 0.10f, seed + 31);
            // Flared tied top ruffle
            AddWrappedCylinder(b, c3, c4, radius * 0.34f, radius * 0.48f, segs, linenMid, linenSun, true, false, height * 0.88f, 0.18f, seed + 47);
            // Twine neck tie
            SetSurf(b, RealLook.Leather, 0.45f, false, 0.15f);
            AddWrappedCylinder(b, c3 - Vector3.up * 0.03f, c3 + Vector3.up * 0.03f, radius * 0.38f, radius * 0.38f, segs, twineCol, twineCol, false, false);
        }

        // =====================================================================================
        //  REAL-LOOK FARM SET (Harvest Fields)
        // =====================================================================================

        static Mesh BuildRedBarnReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 91100 + variant * 173;
            var rng = new System.Random(seed);

            Color barnRed    = variant == 0 ? new Color(0.56f, 0.19f, 0.14f) : new Color(0.50f, 0.21f, 0.15f);
            Color barnRedAO  = new Color(0.28f, 0.10f, 0.08f);
            Color barnRedSun = new Color(0.65f, 0.26f, 0.19f);
            Color weatheredWood = new Color(0.45f, 0.36f, 0.27f);
            Color weatheredDark = new Color(0.24f, 0.18f, 0.13f);
            Color trimOffW   = new Color(0.80f, 0.77f, 0.70f);
            Color trimShd    = new Color(0.54f, 0.51f, 0.45f);
            Color stoneBase  = new Color(0.48f, 0.45f, 0.40f);
            Color stoneDark  = new Color(0.26f, 0.24f, 0.21f);
            Color tinGalv    = new Color(0.46f, 0.49f, 0.50f);
            Color tinDark    = new Color(0.28f, 0.30f, 0.31f);
            Color rustCol    = new Color(0.54f, 0.29f, 0.16f);
            Color ironDark   = new Color(0.18f, 0.17f, 0.16f);
            Color recessDark = new Color(0.09f, 0.07f, 0.06f);

            float w = variant == 0 ? 11.2f : 10.6f;
            float d = variant == 0 ? 13.6f : 12.8f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = 5.1f;
            float peakH = 9.2f;

            // 1. Rough coursed stone plinth foundation sunk -0.60 m.
            SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.22f);
            AddAxisBox(b, -hw - 0.18f, hw + 0.18f, -0.60f, 0.68f, -hd - 0.18f, hd + 0.18f, stoneDark, stoneBase, stoneBase);
            // Projecting corner stone quoins on plinth.
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddChippedStoneBlock(b, new Vector3(sx * (hw + 0.08f), -0.45f, sz * (hd + 0.08f)), Vector3.forward,
                        0.32f, 1.18f, 0.32f, 0.94f, stoneBase, Palette.Lighter(stoneBase, 0.08f), stoneDark, seed + sx * 7 + sz * 13);

            // 2. Main weathered timber-plank barn body (vertical planks with proud vertical batten boards & gaps).
            SetSurf(b, RealLook.Planks, 0.36f, turn: true, shade: 0.06f);
            AddAxisBox(b, -hw, hw, 0.65f, wallH, -hd, hd, barnRedAO, barnRed, barnRedSun);

            // Proud weathered vertical cover-boards / battens of varying heights along front, back & flanks.
            int frontBoards = 7;
            for (int i = 0; i < frontBoards; i++)
            {
                float bx = Mathf.Lerp(-hw + 0.55f, hw - 0.55f, i / (float)(frontBoards - 1));
                if (Mathf.Abs(bx) < 2.75f) continue; // clear front double door
                float hJit = SceneryNoise.Range(rng, -0.06f, 0.06f);
                Color bc = SceneryNoise.JitterColor(barnRed, 0.04f, rng);
                SetSurf(b, RealLook.Planks, 0.38f, turn: true, shade: (i & 1) == 0 ? 0.04f : 0.12f);
                AddAxisBox(b, bx - 0.11f, bx + 0.11f, 0.66f, wallH - 0.04f + hJit, hd - 0.01f, hd + 0.055f, barnRedAO, bc, barnRedSun);
                AddAxisBox(b, bx - 0.11f, bx + 0.11f, 0.66f, wallH - 0.04f + hJit, -hd - 0.055f, -hd + 0.01f, barnRedAO, bc, barnRedSun);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (variant == 1 && side > 0) continue;
                float sx = side * hw;
                for (int i = 0; i < 8; i++)
                {
                    float bz = Mathf.Lerp(-hd + 0.75f, hd - 0.75f, i / 7f);
                    Color bc = SceneryNoise.JitterColor(barnRed, 0.04f, rng);
                    SetSurf(b, RealLook.Planks, 0.38f, turn: true, shade: 0.08f);
                    AddAxisBox(b, side > 0 ? sx - 0.01f : sx - 0.055f, side > 0 ? sx + 0.055f : sx + 0.01f,
                        0.66f, wallH - 0.04f, bz - 0.11f, bz + 0.11f, barnRedAO, bc, barnRedSun);
                }
            }

            // Corner timber posts + rusted iron corner tie-straps.
            const float cb = 0.24f;
            SetSurf(b, RealLook.Planks, 0.30f, turn: true, shade: 0.10f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float x0 = sx < 0 ? -hw - 0.08f : hw - cb;
                    float x1 = sx < 0 ? -hw + cb : hw + 0.08f;
                    float z0 = sz < 0 ? -hd - 0.08f : hd - cb;
                    float z1 = sz < 0 ? -hd + cb : hd + 0.08f;
                    AddAxisBox(b, x0, x1, 0.65f, wallH + 0.06f, z0, z1, trimShd, trimOffW, trimOffW);
                }
            }
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.18f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddAxisBox(b, sx * (hw + 0.09f) - 0.03f, sx * (hw + 0.09f) + 0.03f, 4.45f, 4.65f, hd - 0.32f, hd + 0.10f, ironDark, rustCol, rustCol);
                AddAxisBox(b, sx * (hw + 0.09f) - 0.03f, sx * (hw + 0.09f) + 0.03f, 1.05f, 1.25f, hd - 0.32f, hd + 0.10f, ironDark, rustCol, rustCol);
            }

            // 3. Sagging rusty Corrugated roof with overhanging timber rafters & rust patches!
            AddSaggingGableRoof(b, hw, hd, wallH, peakH,
                overhangX: 0.72f, overhangZFront: 0.64f, overhangZBack: 0.58f,
                sagAmp: 0.12f, spans: 5,
                RealLook.Planks, 0.36f, true, barnRed, barnRedAO,
                RealLook.Corrugated, 0.54f, tinDark, tinGalv, Color.Lerp(tinGalv, rustCol, 0.35f),
                RealLook.Planks, weatheredDark, weatheredWood,
                RealLook.RustMetal, rustCol, patchSurf: RealLook.RustMetal, seed: seed);

            // 4. Big double sliding plank barn doors on +Z with overhead iron track, rollers, gaps & white-washed X-braces!
            float doorHW = 2.45f;
            float doorTop = 4.15f;
            // Heavy outer frame
            SetSurf(b, RealLook.Planks, 0.30f, turn: true, shade: 0.12f);
            AddAxisBox(b, -doorHW - 0.24f, -doorHW, 0.62f, doorTop + 0.22f, hd - 0.03f, hd + 0.16f, trimShd, trimOffW, trimOffW);
            AddAxisBox(b,  doorHW,  doorHW + 0.24f, 0.62f, doorTop + 0.22f, hd - 0.03f, hd + 0.16f, trimShd, trimOffW, trimOffW);
            SetSurf(b, RealLook.Planks, 0.30f, turn: false, shade: 0.12f);
            AddAxisBox(b, -doorHW - 0.26f, doorHW + 0.26f, doorTop, doorTop + 0.24f, hd - 0.03f, hd + 0.18f, trimShd, trimOffW, trimOffW);

            // Overhead rusted steel sliding rail + 4 hanger straps & bolt heads.
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.20f);
            AddAxisBox(b, -doorHW * 1.45f, doorHW * 1.45f, doorTop + 0.28f, doorTop + 0.38f, hd + 0.16f, hd + 0.26f, ironDark, rustCol, rustCol);
            float[] strapXs = { -doorHW + 0.38f, -0.42f, 0.42f, doorHW - 0.38f };
            for (int k = 0; k < strapXs.Length; k++)
                AddAxisBox(b, strapXs[k] - 0.06f, strapXs[k] + 0.06f, doorTop - 0.35f, doorTop + 0.38f, hd + 0.20f, hd + 0.27f, ironDark, rustCol, rustCol);

            // Dark interior backing behind the door gaps.
            SetSurf(b, 0, 0f, false, 0.45f);
            AddFacadeQuad(b, -doorHW, doorHW, 0.62f, doorTop, hd + 0.03f, recessDark, recessDark);

            // Individual vertical planks across both door leaves (with real 3cm gaps!).
            for (int leaf = -1; leaf <= 1; leaf += 2)
            {
                float lx0 = leaf < 0 ? -doorHW + 0.03f : 0.07f;
                float lx1 = leaf < 0 ? -0.07f : doorHW - 0.03f;
                const int leafBoards = 5;
                float bw = (lx1 - lx0) / leafBoards;
                for (int j = 0; j < leafBoards; j++)
                {
                    float bx0 = lx0 + j * bw + 0.015f;
                    float bx1 = lx0 + (j + 1) * bw - 0.015f;
                    float zVar = ((j + leaf) & 1) == 0 ? 0.19f : 0.175f;
                    SetSurf(b, RealLook.Planks, 0.38f, turn: true, shade: 0.06f + (j % 2) * 0.06f);
                    AddAxisBox(b, bx0, bx1, 0.64f, doorTop - 0.02f, hd + 0.04f, hd + zVar, barnRedAO, SceneryNoise.JitterColor(barnRed, 0.03f, rng), barnRedSun);
                }

                // Weathered off-white X-bracing & border rails on each leaf.
                SetSurf(b, RealLook.Planks, 0.28f, turn: false, shade: 0.08f);
                AddAxisBox(b, lx0, lx1, 0.68f, 0.86f, hd + 0.18f, hd + 0.24f, trimShd, trimOffW, trimOffW);
                AddAxisBox(b, lx0, lx1, doorTop - 0.20f, doorTop - 0.02f, hd + 0.18f, hd + 0.24f, trimShd, trimOffW, trimOffW);
                AddOrientedBeam(b, new Vector3(lx0 + 0.08f, 0.84f, hd + 0.22f), new Vector3(lx1 - 0.08f, doorTop - 0.18f, hd + 0.22f),
                    0.08f, 0.035f, trimShd, trimOffW, Vector3.forward);
                AddOrientedBeam(b, new Vector3(lx1 - 0.08f, 0.84f, hd + 0.22f), new Vector3(lx0 + 0.08f, doorTop - 0.18f, hd + 0.22f),
                    0.08f, 0.035f, trimShd, trimOffW, Vector3.forward);
            }

            // 5. Recessed upper hayloft opening with ajar timber shutters & projecting hay-hoist ridge beam + iron pulley hook.
            SetSurf(b, 0, 0f, false, 0.45f);
            AddFacadeQuad(b, -0.92f, 0.92f, 5.55f, 7.05f, hd + 0.03f, recessDark, new Color(0.16f, 0.12f, 0.09f));
            SetSurf(b, RealLook.Planks, 0.34f, turn: false, shade: 0.12f);
            AddAxisBox(b, -1.12f, 1.12f, 5.42f, 5.58f, hd - 0.02f, hd + 0.18f, trimShd, trimOffW, trimOffW, true);
            AddAxisBox(b, -1.12f, 1.12f, 7.02f, 7.18f, hd - 0.02f, hd + 0.18f, trimShd, trimOffW, trimOffW, true);
            // Ajar shutter leaf on the left side of the loft
            SetSurf(b, RealLook.Planks, 0.42f, turn: true, shade: 0.10f);
            AddAxisBox(b, -1.68f, -0.96f, 5.56f, 7.04f, hd + 0.06f, hd + 0.16f, barnRedAO, barnRed, barnRedSun);
            AddAxisBox(b,  0.96f,  1.68f, 5.56f, 7.04f, hd + 0.06f, hd + 0.16f, barnRedAO, barnRed, barnRedSun);
            // Hay-hoist beam + rusted iron pulley hook
            SetSurf(b, RealLook.Planks, 0.45f, false, 0.16f);
            AddAxisBox(b, -0.14f, 0.14f, peakH - 0.56f, peakH - 0.26f, hd - 0.10f, hd + 1.25f, weatheredDark, weatheredWood, weatheredWood, true);
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.22f);
            AddAxisBox(b, -0.05f, 0.05f, peakH - 1.02f, peakH - 0.52f, hd + 0.98f, hd + 1.08f, ironDark, rustCol, rustCol);

            // 6. Side 4-pane framed barn windows (3 per flank).
            for (int side = -1; side <= 1; side += 2)
            {
                if (variant == 1 && side > 0) continue;
                for (int wIdx = -1; wIdx <= 1; wIdx++)
                    AddFramedWindowX(b, side * hw, side, wIdx * 3.6f, 2.25f, 3.65f, 0.72f,
                        RealLook.Planks, trimShd, trimOffW, recessDark);
            }

            // 7. Cupola (variant 0) or weathered timber-and-corrugated equipment lean-to shed (variant 1).
            if (variant == 0)
            {
                SetSurf(b, RealLook.Planks, 0.36f, turn: true, shade: 0.10f);
                AddAxisBox(b, -1.02f, 1.02f, peakH - 0.45f, peakH + 1.10f, -1.02f, 1.02f, trimShd, trimOffW, trimOffW);
                SetSurf(b, RealLook.Corrugated, 0.52f, false, 0.08f);
                AddAxisBox(b, -1.32f, 1.32f, peakH + 1.06f, peakH + 1.48f, -1.32f, 1.32f, tinDark, tinGalv, rustCol, true);
            }
            else
            {
                float sMinX = hw - 0.08f;
                float sMaxX = hw + 3.45f;
                // Open-front timber-post lean-to with plank rear wall and rusty corrugated pent roof!
                SetSurf(b, RealLook.Planks, 0.40f, turn: true, shade: 0.18f);
                AddAxisBox(b, sMinX, sMaxX, -0.45f, 3.12f, -hd + 0.8f, -hd + 1.05f, barnRedAO, barnRed, barnRedSun);
                AddAxisBox(b, sMaxX - 0.22f, sMaxX, -0.45f, 3.12f, -hd + 0.8f, hd - 0.8f, barnRedAO, barnRed, barnRedSun);
                for (int p = 0; p < 4; p++)
                {
                    float pz = Mathf.Lerp(-hd + 1.1f, hd - 1.1f, p / 3f);
                    AddAxisBox(b, sMaxX - 0.20f, sMaxX + 0.04f, -0.50f, 3.15f, pz - 0.11f, pz + 0.11f, weatheredDark, weatheredWood, weatheredWood);
                }
                // Sloped rusty corrugated shed roof
                SetSurf(b, RealLook.Corrugated, 0.54f, false, 0.06f);
                Vector3 a0 = new Vector3(sMinX, 4.45f, -hd + 0.45f);
                Vector3 a1 = new Vector3(sMinX, 4.45f,  hd - 0.45f);
                Vector3 b0 = new Vector3(sMaxX + 0.48f, 2.96f, -hd + 0.45f);
                Vector3 b1 = new Vector3(sMaxX + 0.48f, 2.96f,  hd - 0.45f);
                b.AddFlatQuad(a0, a1, b1, b0, tinGalv, rustCol, tinDark, tinDark);
                SetSurf(b, RealLook.Planks, 0.40f, false, 0.36f);
                b.AddFlatQuad(a0 - Vector3.up * 0.12f, b0 - Vector3.up * 0.12f, b1 - Vector3.up * 0.12f, a1 - Vector3.up * 0.12f,
                    weatheredDark, weatheredDark, weatheredDark, weatheredDark);
                float shedZ = hd - 0.8f;
                SetSurf(b, RealLook.Planks, 0.38f, turn: true, shade: 0.12f);
                b.AddFlatTriangle(new Vector3(sMaxX, 3.12f,  shedZ), new Vector3(sMinX, 4.42f,  shedZ), new Vector3(sMinX, 3.12f,  shedZ), barnRedAO, barnRed, barnRedAO);
                b.AddFlatTriangle(new Vector3(sMinX, 3.12f, -shedZ), new Vector3(sMinX, 4.42f, -shedZ), new Vector3(sMaxX, 3.12f, -shedZ), barnRedAO, barnRed, barnRedAO);
            }

            SetSurf(b, 0);
            return b.ToMesh("RedBarn_" + variant);
        }

        static Mesh BuildFarmSiloReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 91300 + variant * 223;

            Color stoneDark = new Color(0.27f, 0.25f, 0.22f);
            Color stoneMid  = new Color(0.50f, 0.47f, 0.42f);
            Color galvMid   = variant == 0 ? new Color(0.58f, 0.60f, 0.59f) : new Color(0.49f, 0.44f, 0.40f);
            Color galvDark  = Palette.Darker(galvMid, 0.34f);
            Color rustMain  = new Color(0.56f, 0.31f, 0.17f);
            Color rustDark  = new Color(0.32f, 0.17f, 0.10f);
            Color hoopIron  = new Color(0.24f, 0.22f, 0.20f);

            float r = variant == 0 ? 2.55f : 2.35f;
            float bodyH = variant == 0 ? 11.4f : 10.2f;
            const int segs = 12;

            // 1. Stone/concrete foundation ring sunk -0.60 m.
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.28f);
            AddWrappedCylinder(b, new Vector3(0f, -0.60f, 0f), new Vector3(0f, 0.95f, 0f),
                r + 0.16f, r + 0.10f, segs, stoneDark, stoneMid, true, false);

            // 2. 7 stacked corrugated sheet-metal rings with subtle lap steps and rust-streaked tiers!
            const int rings = 7;
            float ringH = (bodyH - 0.90f) / rings;
            for (int k = 0; k < rings; k++)
            {
                float y0 = 0.90f + k * ringH;
                float y1 = y0 + ringH;
                float rOff = (k & 1) == 0 ? 0.025f : 0.0f;
                bool rustyBand = (k == 0) || (k == rings - 1) || ((k + variant) == 3);
                SetSurf(b, rustyBand ? RealLook.RustMetal : RealLook.Corrugated, rustyBand ? 0.50f : 0.56f,
                    turn: false, shade: k == 0 ? 0.22f : 0.05f);
                Color cBot = rustyBand ? Color.Lerp(galvDark, rustDark, 0.55f) : Color.Lerp(galvDark, galvMid, 0.65f);
                Color cTop = rustyBand ? Color.Lerp(galvMid, rustMain, 0.55f) : Color.Lerp(galvMid, rustMain, 0.16f);
                AddWrappedCylinder(b, new Vector3(0f, y0, 0f), new Vector3(0f, y1, 0f),
                    r + rOff, r + rOff * 0.8f, segs, cBot, cTop, false, false, vOffset: y0);
            }

            // 3. 6 bolted external tension hoops + turnbuckle bolt lugs.
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.20f);
            for (int h = 0; h < 6; h++)
            {
                float hy = 1.55f + h * ((bodyH - 2.35f) / 5f);
                AddWrappedCylinder(b, new Vector3(0f, hy, 0f), new Vector3(0f, hy + 0.11f, 0f),
                    r + 0.085f, r + 0.085f, segs, hoopIron, rustMain, false, false);
                // Bolted turnbuckle lug on +X face
                AddAxisBox(b, r + 0.02f, r + 0.22f, hy - 0.03f, hy + 0.14f, -0.10f, 0.10f, hoopIron, rustMain, rustMain);
            }

            // 4. Segmented ribbed galvanized dome cap + overhanging eaves skirt + top ventilator cap.
            SetSurf(b, RealLook.Corrugated, 0.54f, false, 0.08f);
            AddWrappedCylinder(b, new Vector3(0f, bodyH - 0.06f, 0f), new Vector3(0f, bodyH + 1.38f, 0f),
                r + 0.18f, r * 0.62f, segs, galvDark, Color.Lerp(galvMid, rustMain, 0.25f), false, true);
            SetSurf(b, RealLook.RustMetal, 0.50f, false, 0.06f);
            AddWrappedCylinder(b, new Vector3(0f, bodyH + 1.36f, 0f), new Vector3(0f, bodyH + 2.20f, 0f),
                r * 0.62f, 0.28f, segs, rustDark, rustMain, true, false);
            AddWrappedCylinder(b, new Vector3(0f, bodyH + 2.18f, 0f), new Vector3(0f, bodyH + 2.60f, 0f),
                0.38f, 0.16f, 6, hoopIron, rustMain, true, true);

            // 5. External corrugated discharge chute + steel ladder rails & rungs on +Z + curved fill pipe on -X.
            SetSurf(b, RealLook.Corrugated, 0.52f, turn: true, shade: 0.14f);
            AddAxisBox(b, -0.52f, 0.52f, -0.45f, bodyH - 0.35f, r - 0.14f, r + 0.62f, galvDark, galvMid, rustMain);
            SetSurf(b, RealLook.RustMetal, 0.54f, false, 0.20f);
            for (int sx = -1; sx <= 1; sx += 2)
                AddAxisBox(b, sx * 0.28f - 0.03f, sx * 0.28f + 0.03f, 0.2f, bodyH + 0.1f, r + 0.64f, r + 0.72f, hoopIron, rustMain, rustMain);
            for (float ry = 0.7f; ry < bodyH; ry += 0.65f)
                AddAxisBox(b, -0.28f, 0.28f, ry - 0.022f, ry + 0.022f, r + 0.66f, r + 0.72f, hoopIron, rustMain, rustMain);
            // Vertical grain-blower fill pipe curving over dome
            AddWrappedCylinder(b, new Vector3(-(r + 0.24f), 0.1f, 0.15f), new Vector3(-(r + 0.24f), bodyH + 0.45f, 0.15f),
                0.10f, 0.10f, 6, hoopIron, rustMain, false, false);
            AddOrientedBeam(b, new Vector3(-(r + 0.24f), bodyH + 0.42f, 0.15f), new Vector3(-0.35f, bodyH + 2.35f, 0.15f),
                0.08f, 0.08f, hoopIron, rustMain, Vector3.up);

            // 6. Slumped burlap grain sacks resting at the silo foot!
            AddBurlapSack(b, new Vector3(1.55f, 0.0f, r + 0.42f), 0.36f, 0.86f, -0.08f, 0.05f, seed + 11);
            AddBurlapSack(b, new Vector3(2.15f, 0.0f, r + 0.12f), 0.34f, 0.78f,  0.07f, -0.06f, seed + 29);

            SetSurf(b, 0);
            return b.ToMesh("FarmSilo_" + variant);
        }

        static Mesh BuildHayBaleRoundReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color strawDark = new Color(0.52f, 0.41f, 0.19f);
            Color strawMid  = new Color(0.75f, 0.62f, 0.30f);
            Color strawSun  = new Color(0.86f, 0.74f, 0.40f);
            Color twineCol  = new Color(0.32f, 0.23f, 0.14f);

            if (variant == 0)
            {
                AddRealRoundBale(b, new Vector3(0f, 0.78f, 0f), 0.88f, 1.56f, strawDark, strawMid, strawSun, twineCol, 91501);
            }
            else
            {
                AddRealRoundBale(b, new Vector3(-0.92f, 0.76f,  0.05f), 0.85f, 1.52f, strawDark, strawMid, strawSun, twineCol, 91511);
                AddRealRoundBale(b, new Vector3( 0.92f, 0.76f, -0.06f), 0.85f, 1.50f, strawDark, strawMid, strawSun, twineCol, 91529);
                AddRealRoundBale(b, new Vector3( 0.02f, 2.18f,  0.02f), 0.82f, 1.46f, strawDark, strawMid, strawSun, twineCol, 91547);
            }
            SetSurf(b, 0);
            return b.ToMesh("HayBaleRound_" + variant);
        }

        static void AddRealRoundBale(SceneryMeshBuilder b, Vector3 center, float radius, float length,
                                     Color dark, Color mid, Color sun, Color twineCol, int seed)
        {
            const int segs = 10;
            float hl = length * 0.5f;
            var front = new Vector3[segs];
            var back  = new Vector3[segs];
            var midR  = new Vector3[segs];
            var fIn   = new Vector3[segs];
            var bIn   = new Vector3[segs];
            var nrms  = new Vector3[segs];
            var cols  = new Color[segs];

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                // Flatten underside slightly where bale settles under its own weight + organic straw wobble.
                float squashY = sa < -0.35f ? 0.88f : 1.0f;
                float wob = 0.95f + 0.10f * SceneryNoise.Hash(j, seed, 7);
                float rx = ca * radius * wob;
                float ry = sa * radius * squashY * wob;

                front[j] = center + new Vector3(rx * 0.97f, ry * 0.97f,  hl);
                midR[j]  = center + new Vector3(rx * 1.03f, ry * 1.03f,  0f);
                back[j]  = center + new Vector3(rx * 0.97f, ry * 0.97f, -hl);
                fIn[j]   = center + new Vector3(rx * 0.50f, ry * 0.50f,  hl + 0.03f);
                bIn[j]   = center + new Vector3(rx * 0.50f, ry * 0.50f, -hl - 0.03f);
                nrms[j]  = new Vector3(ca, sa, 0f).normalized;
                cols[j]  = sa > 0.25f ? sun : (sa < -0.25f ? dark : mid);
            }

            float circ = Mathf.PI * 2f * radius;
            SetSurf(b, RealLook.Thatch, 0.52f, false, 0.08f);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                float u0 = (j / (float)segs) * circ;
                float u1 = ((j + 1) / (float)segs) * circ;
                b.AddSmoothQuadWithUV(back[j], back[jn], midR[jn], midR[j],
                    nrms[j], nrms[jn], nrms[jn], nrms[j],
                    cols[j], cols[jn], cols[jn], cols[j],
                    new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, hl), new Vector2(u0, hl));
                b.AddSmoothQuadWithUV(midR[j], midR[jn], front[jn], front[j],
                    nrms[j], nrms[jn], nrms[jn], nrms[j],
                    cols[j], cols[jn], cols[jn], cols[j],
                    new Vector2(u0, hl), new Vector2(u1, hl), new Vector2(u1, length), new Vector2(u0, length));
            }

            // Concentric spiral-wound end caps with deeper shade in the core.
            Vector3 fc = center + Vector3.forward * (hl - 0.03f);
            Vector3 bc = center - Vector3.forward * (hl - 0.03f);
            Color coreDark = Palette.Darker(dark, 0.26f);
            SetSurf(b, RealLook.Thatch, 0.54f, false, 0.18f);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                b.AddFlatQuad(front[j], front[jn], fIn[jn], fIn[j], cols[j], cols[jn], mid, mid);
                b.AddFlatTriangle(fc, fIn[j], fIn[jn], coreDark, dark, dark);
                b.AddFlatQuad(back[jn], back[j], bIn[j], bIn[jn], cols[jn], cols[j], mid, mid);
                b.AddFlatTriangle(bc, bIn[jn], bIn[j], coreDark, dark, dark);
            }

            // 3 taut baling twine bands wrapping the circumference.
            SetSurf(b, RealLook.Leather, 0.45f, false, 0.20f);
            for (int k = -1; k <= 1; k++)
            {
                float tz = center.z + k * (hl * 0.56f);
                AddWrappedCylinder(b, new Vector3(center.x, center.y, tz - 0.018f), new Vector3(center.x, center.y, tz + 0.018f),
                    radius * 1.015f, radius * 1.015f, segs, twineCol, twineCol, false, false);
            }
        }

        static Mesh BuildHayBaleSquareReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color strawDark = new Color(0.50f, 0.40f, 0.18f);
            Color strawMid  = new Color(0.76f, 0.63f, 0.30f);
            Color strawSun  = new Color(0.87f, 0.75f, 0.41f);
            Color twine     = new Color(0.32f, 0.22f, 0.12f);

            if (variant == 0)
            {
                AddRealSquareBale(b, Vector3.zero, 1.36f, 0.78f, 0.86f, strawDark, strawMid, strawSun, twine, 91601);
            }
            else
            {
                AddRealSquareBale(b, new Vector3(-0.74f, 0.0f,  0.00f), 1.36f, 0.76f, 0.84f, strawDark, strawMid, strawSun, twine, 91613);
                AddRealSquareBale(b, new Vector3( 0.74f, 0.0f,  0.09f), 1.36f, 0.76f, 0.84f, strawDark, strawMid, strawSun, twine, 91627);
                AddRealSquareBale(b, new Vector3(-0.08f, 0.0f, -0.94f), 1.36f, 0.76f, 0.84f, strawDark, strawMid, strawSun, twine, 91641);
                AddRealSquareBale(b, new Vector3(-0.03f, 0.74f, -0.14f), 1.34f, 0.74f, 0.82f, strawDark, strawMid, strawSun, twine, 91657);
                // Two weathered burlap grain sacks tucked beside the harvest bale stack!
                AddBurlapSack(b, new Vector3(1.12f, 0.0f, -0.78f), 0.34f, 0.82f, -0.10f, 0.08f, 91673);
                AddBurlapSack(b, new Vector3(1.52f, 0.0f, -0.42f), 0.31f, 0.74f, -0.06f, -0.05f, 91691);
            }
            SetSurf(b, 0);
            return b.ToMesh("HayBaleSquare_" + variant);
        }

        static void AddRealSquareBale(SceneryMeshBuilder b, Vector3 basePos, float w, float h, float d,
                                      Color dark, Color mid, Color sun, Color twine, int seed)
        {
            // Build bale in 3 pinched straw flakes (left end, bulging middle, right end) so twine cuts in naturally.
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float[] xs = { -hw, -hw * 0.50f, hw * 0.50f, hw };
            SetSurf(b, RealLook.Thatch, 0.52f, false, 0.12f);
            for (int seg = 0; seg < 3; seg++)
            {
                float bulge = seg == 1 ? 0.035f : 0.0f;
                float jh = (SceneryNoise.Hash(seed, seg, 7) - 0.5f) * 0.04f;
                AddAxisBox(b,
                    basePos.x + xs[seg] + 0.01f, basePos.x + xs[seg + 1] - 0.01f,
                    basePos.y - 0.05f, basePos.y + h + bulge + jh,
                    basePos.z - hd - bulge, basePos.z + hd + bulge,
                    dark, mid, sun);
            }
            // Pinched binding twine grooves
            SetSurf(b, RealLook.Leather, 0.45f, false, 0.24f);
            for (int k = -1; k <= 1; k += 2)
            {
                float tx = basePos.x + k * (hw * 0.50f);
                AddAxisBox(b, tx - 0.025f, tx + 0.025f, basePos.y - 0.02f, basePos.y + h + 0.01f,
                    basePos.z - hd - 0.015f, basePos.z + hd + 0.015f, twine, twine, twine);
            }
        }

        static Mesh BuildFarmWindmillReal()
        {
            var b = new SceneryMeshBuilder();
            Color stoneDark = new Color(0.28f, 0.26f, 0.23f);
            Color stoneMid  = new Color(0.52f, 0.49f, 0.44f);
            Color steelDark = new Color(0.26f, 0.28f, 0.29f);
            Color steelMid  = new Color(0.52f, 0.55f, 0.56f);
            Color steelSun  = new Color(0.68f, 0.70f, 0.70f);
            Color rustCol   = new Color(0.56f, 0.31f, 0.17f);
            Color rustDark  = new Color(0.32f, 0.17f, 0.10f);
            Color woodDark  = new Color(0.26f, 0.20f, 0.14f);
            Color woodMid   = new Color(0.46f, 0.37f, 0.26f);
            Color vaneRed   = new Color(0.58f, 0.22f, 0.16f);

            const float towerH = 10.2f;
            const float botOff = 1.65f;
            const float topOff = 0.42f;

            Vector2[] corners =
            {
                new Vector2(-1f, -1f), new Vector2( 1f, -1f),
                new Vector2( 1f,  1f), new Vector2(-1f,  1f)
            };

            // 1. Concrete/stone anchor footings sunk -0.60 m.
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.26f);
            for (int c = 0; c < 4; c++)
            {
                float fx = corners[c].x * botOff;
                float fz = corners[c].y * botOff;
                AddAxisBox(b, fx - 0.24f, fx + 0.24f, -0.60f, 0.28f, fz - 0.24f, fz + 0.24f, stoneDark, stoneMid, stoneMid);
            }

            // 2. Galvanized steel angle-iron lattice tower: 4 tapered corner legs, 4 horizontal girts & full X-bracing!
            SetSurf(b, RealLook.RustMetal, 0.46f, false, 0.12f);
            for (int c = 0; c < 4; c++)
            {
                Vector3 p0 = new Vector3(corners[c].x * botOff, 0.22f, corners[c].y * botOff);
                Vector3 p1 = new Vector3(corners[c].x * topOff, towerH, corners[c].y * topOff);
                AddOrientedBeam(b, p0, p1, 0.065f, 0.065f, steelDark, steelMid, Vector3.right);
            }

            float[] tierYs = { 0.40f, 2.85f, 5.30f, 7.75f, towerH - 0.15f };
            for (int t = 0; t < tierYs.Length; t++)
            {
                float u = (tierYs[t] - 0.22f) / (towerH - 0.22f);
                float off = Mathf.Lerp(botOff, topOff, u);

                if (t > 0 && t < tierYs.Length - 1)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        int cn = (c + 1) % 4;
                        Vector3 a = new Vector3(corners[c].x * off, tierYs[t], corners[c].y * off);
                        Vector3 e = new Vector3(corners[cn].x * off, tierYs[t], corners[cn].y * off);
                        AddOrientedBeam(b, a, e, 0.036f, 0.042f, steelDark, steelSun, Vector3.up);
                    }
                }

                // Diagonal steel X-bracing on all 4 bays between tier t and tier t+1!
                if (t < tierYs.Length - 1)
                {
                    float uNext = (tierYs[t + 1] - 0.22f) / (towerH - 0.22f);
                    float offNext = Mathf.Lerp(botOff, topOff, uNext);
                    for (int c = 0; c < 4; c++)
                    {
                        int cn = (c + 1) % 4;
                        Vector3 b0 = new Vector3(corners[c].x * off,      tierYs[t],     corners[c].y * off);
                        Vector3 b1 = new Vector3(corners[cn].x * off,     tierYs[t],     corners[cn].y * off);
                        Vector3 t0 = new Vector3(corners[c].x * offNext,  tierYs[t + 1], corners[c].y * offNext);
                        Vector3 t1 = new Vector3(corners[cn].x * offNext, tierYs[t + 1], corners[cn].y * offNext);
                        AddOrientedBeam(b, b0, t1, 0.022f, 0.024f, steelDark, rustCol, Vector3.up);
                        AddOrientedBeam(b, b1, t0, 0.022f, 0.024f, steelDark, steelMid, Vector3.up);
                    }
                }
            }

            // Slim steel maintenance ladder up the -Z face.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 lBot = new Vector3(s * 0.22f, 0.30f, -botOff - 0.06f);
                Vector3 lTop = new Vector3(s * 0.22f, towerH - 0.05f, -topOff - 0.06f);
                AddOrientedBeam(b, lBot, lTop, 0.022f, 0.022f, steelDark, rustCol, Vector3.right);
            }
            for (int r = 1; r <= 12; r++)
            {
                float u = r / 13f;
                float ry = Mathf.Lerp(0.30f, towerH - 0.15f, u);
                float rz = Mathf.Lerp(-botOff - 0.06f, -topOff - 0.06f, u);
                AddAxisBox(b, -0.22f, 0.22f, ry - 0.015f, ry + 0.015f, rz - 0.016f, rz + 0.016f, steelDark, rustCol, rustCol);
            }

            // 3. Individual-plank wooden maintenance deck + central pump pipe & gearbox head.
            SetSurf(b, RealLook.Planks, 0.44f, false, 0.14f);
            for (int p = 0; p < 5; p++)
            {
                float pz = Mathf.Lerp(-0.74f, 0.74f, p / 4f);
                AddAxisBox(b, -0.86f, 0.86f, towerH - 0.12f, towerH + 0.04f, pz - 0.14f, pz + 0.14f, woodDark, woodMid, woodMid, true);
            }
            SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.16f);
            AddWrappedCylinder(b, new Vector3(0f, -0.50f, 0f), new Vector3(0f, towerH + 0.55f, 0f), 0.075f, 0.075f, 6, steelDark, rustCol, false, false);
            AddAxisBox(b, -0.24f, 0.24f, towerH + 0.06f, towerH + 0.96f, -0.46f, 0.62f, steelDark, rustCol, steelSun);

            // 4. Trussed steel tail boom & corrugated weathered red-tipped rudder vane (-Z, zero text).
            Vector3 hub = new Vector3(0f, towerH + 0.74f, 0.98f);
            AddOrientedBeam(b, new Vector3(0f, towerH + 0.84f, -0.22f), new Vector3(0f, towerH + 0.92f, -2.95f), 0.045f, 0.045f, steelDark, steelMid, Vector3.up);
            AddOrientedBeam(b, new Vector3(0f, towerH + 0.42f, -0.22f), new Vector3(0f, towerH + 0.74f, -2.95f), 0.032f, 0.032f, steelDark, rustCol, Vector3.up);
            SetSurf(b, RealLook.Corrugated, 0.36f, false, 0.10f);
            AddAxisBox(b, -0.04f, 0.04f, towerH + 0.32f, towerH + 1.54f, -3.65f, -2.30f, Palette.Darker(vaneRed, 0.32f), vaneRed, rustCol);

            // 5. 14-blade curved galvanized steel turbine wheel (+Z) with twin concentric rim rings & spokes!
            SetSurf(b, RealLook.RustMetal, 0.46f, false, 0.10f);
            AddWrappedCylinder(b, hub - Vector3.forward * 0.52f, hub + Vector3.forward * 0.24f, 0.24f, 0.19f, 8, steelDark, steelSun, true, true);

            const int blades = 14;
            const float wheelR = 2.40f;
            for (int i = 0; i < blades; i++)
            {
                float a0 = (i / (float)blades) * (Mathf.PI * 2f) + 0.12f;
                float a1 = ((i + 1) / (float)blades) * (Mathf.PI * 2f) + 0.12f;
                Vector3 dir = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f);
                Vector3 dirN = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                Vector3 perp = new Vector3(-Mathf.Sin(a0), Mathf.Cos(a0), 0f);

                // Inner & outer concentric steel rim rings
                AddOrientedBeam(b, hub + dir * 1.15f, hub + dirN * 1.15f, 0.025f, 0.025f, steelDark, steelMid, Vector3.forward);
                AddOrientedBeam(b, hub + dir * 2.18f, hub + dirN * 2.18f, 0.028f, 0.028f, steelDark, rustCol, Vector3.forward);
                if ((i & 1) == 0)
                    AddOrientedBeam(b, hub, hub + dir * 2.20f, 0.026f, 0.026f, steelDark, steelMid, Vector3.forward);

                // Pitched sheet-metal fan blade
                Vector3 bIn = hub + dir * 0.54f;
                Vector3 bOut = hub + dir * wheelR;
                Vector3 twist = Vector3.forward * 0.15f;
                Vector3 p0L = bIn - perp * 0.09f - twist * 0.45f;
                Vector3 p0R = bIn + perp * 0.09f + twist * 0.45f;
                Vector3 p1L = bOut - perp * 0.27f - twist;
                Vector3 p1R = bOut + perp * 0.27f + twist;

                SetSurf(b, (i % 5 == 0) ? RealLook.RustMetal : RealLook.Corrugated, 0.50f, false, 0.06f);
                Color cIn = (i % 5 == 0) ? rustDark : steelDark;
                Color cOut = (i % 5 == 0) ? rustCol : steelSun;
                b.AddFlatQuad(p0L, p1L, p1R, p0R, cIn, cOut, cOut, cIn);
                b.AddFlatQuad(p0R, p1R, p1L, p0L, cIn, cIn, cIn, cIn);
            }

            SetSurf(b, 0);
            return b.ToMesh("FarmWindmill");
        }

        static Mesh BuildWaterPumpReal()
        {
            var b = new SceneryMeshBuilder();
            Color stoneDark = new Color(0.28f, 0.27f, 0.24f);
            Color stoneMid  = new Color(0.52f, 0.50f, 0.45f);
            Color woodDark  = new Color(0.24f, 0.18f, 0.12f);
            Color woodMid   = new Color(0.46f, 0.36f, 0.24f);
            Color woodSun   = new Color(0.58f, 0.47f, 0.33f);
            Color ironGreen = new Color(0.22f, 0.36f, 0.26f);
            Color ironDark  = new Color(0.14f, 0.17f, 0.15f);
            Color rustCol   = new Color(0.52f, 0.30f, 0.18f);
            Color waterDark = new Color(0.14f, 0.22f, 0.20f);

            // Stone curbing + individual weathered planks well platform.
            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0.26f);
            AddAxisBox(b, -0.84f, 0.84f, -0.28f, 0.09f, -0.84f, 0.84f, stoneDark, stoneMid, stoneMid);
            SetSurf(b, RealLook.Planks, 0.46f, false, 0.12f);
            for (int p = 0; p < 5; p++)
            {
                float pz = Mathf.Lerp(-0.62f, 0.62f, p / 4f);
                AddAxisBox(b, -0.76f, 0.76f, 0.08f, 0.18f, pz - 0.135f, pz + 0.135f, woodDark, woodMid, woodSun);
            }

            // Cast-iron pitcher pump: bolted flange base, fluted barrel, domed cap, curved spout & lever handle.
            SetSurf(b, RealLook.RustMetal, 0.38f, false, 0.16f);
            AddWrappedCylinder(b, new Vector3(0f, 0.17f, 0f), new Vector3(0f, 0.25f, 0f), 0.24f, 0.20f, 8, ironDark, ironGreen, true, false);
            AddWrappedCylinder(b, new Vector3(0f, 0.24f, 0f), new Vector3(0f, 0.92f, 0f), 0.11f, 0.10f, 8, ironDark, ironGreen, false, false);
            AddWrappedCylinder(b, new Vector3(0f, 0.90f, 0f), new Vector3(0f, 1.32f, 0f), 0.17f, 0.15f, 8, ironDark, ironGreen, true, true);
            AddWrappedCylinder(b, new Vector3(0f, 1.30f, 0f), new Vector3(0f, 1.46f, 0f), 0.14f, 0.06f, 8, ironGreen, rustCol, true, false);
            AddOrientedBeam(b, new Vector3(0f, 0.98f, 0.12f), new Vector3(0f, 0.90f, 0.60f), 0.062f, 0.055f, ironDark, ironGreen, Vector3.up);
            AddOrientedBeam(b, new Vector3(0f, 0.90f, 0.56f), new Vector3(0f, 0.76f, 0.68f), 0.045f, 0.045f, ironDark, rustCol, Vector3.up);
            AddOrientedBeam(b, new Vector3(0f, 1.18f, -0.10f), new Vector3(0f, 1.56f, -0.84f), 0.036f, 0.040f, ironDark, rustCol, Vector3.up);
            AddAxisBox(b, -0.055f, 0.055f, 1.50f, 1.64f, -0.92f, -0.78f, ironDark, rustCol, rustCol);

            // Plank-and-iron-band water trough with open hollow interior & dark cool water!
            SetSurf(b, RealLook.Planks, 0.48f, false, 0.18f);
            AddAxisBox(b, -0.86f,  0.86f, -0.15f, 0.10f, 0.54f, 1.50f, woodDark, woodDark, woodDark); // bottom
            AddAxisBox(b, -0.86f,  0.86f,  0.08f, 0.68f, 0.54f, 0.66f, woodDark, woodMid, woodSun);   // near wall
            AddAxisBox(b, -0.86f,  0.86f,  0.08f, 0.68f, 1.38f, 1.50f, woodDark, woodMid, woodSun);   // far wall
            AddAxisBox(b, -0.86f, -0.74f,  0.08f, 0.68f, 0.66f, 1.38f, woodDark, woodMid, woodSun);   // -X end
            AddAxisBox(b,  0.74f,  0.86f,  0.08f, 0.68f, 0.66f, 1.38f, woodDark, woodMid, woodSun);   // +X end
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.22f);
            AddAxisBox(b, -0.88f,  0.88f,  0.18f, 0.26f, 0.52f, 1.52f, ironDark, rustCol, rustCol);
            AddAxisBox(b, -0.88f,  0.88f,  0.52f, 0.60f, 0.52f, 1.52f, ironDark, rustCol, rustCol);
            SetSurf(b, 0, 0f, false, 0.15f);
            b.AddFlatQuad(
                new Vector3(-0.74f, 0.58f, 0.66f), new Vector3(-0.74f, 0.58f, 1.38f),
                new Vector3( 0.74f, 0.58f, 1.38f), new Vector3( 0.74f, 0.58f, 0.66f),
                waterDark, waterDark, Palette.Lighter(waterDark, 0.14f), Palette.Lighter(waterDark, 0.14f));

            SetSurf(b, 0);
            return b.ToMesh("WaterPump");
        }

        static Mesh BuildTractorCartReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color bodyMain = variant == 0 ? new Color(0.24f, 0.42f, 0.22f) : new Color(0.25f, 0.39f, 0.50f);
            Color bodyDark = Palette.Darker(bodyMain, 0.38f);
            Color bodySun  = Palette.Lighter(bodyMain, 0.12f);
            Color rustCol  = new Color(0.50f, 0.28f, 0.16f);
            Color ironDark = new Color(0.18f, 0.18f, 0.19f);
            Color tyreDark = new Color(0.12f, 0.12f, 0.13f);
            Color tyreMid  = new Color(0.20f, 0.20f, 0.21f);
            Color rimCol   = new Color(0.76f, 0.65f, 0.28f);

            // Chassis, engine block, tapered enamel hood & radiator nose grille (+Z forward).
            SetSurf(b, RealLook.RustMetal, 0.42f, false, 0.24f);
            AddAxisBox(b, -0.52f, 0.52f, 0.54f, 0.98f, -1.04f, 1.34f, ironDark, ironDark, bodyDark, true);
            SetSurf(b, RealLook.RustMetal, 0.24f, false, 0.08f);
            AddAxisBox(b, -0.43f, 0.43f, 0.98f, 1.56f, -0.06f, 1.30f, bodyDark, bodyMain, bodySun);
            AddAxisBox(b, -0.38f, 0.38f, 1.54f, 1.66f, -0.02f, 1.26f, bodyMain, bodySun, bodySun);
            // Louvred radiator grille & twin headlamps
            SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.28f);
            AddAxisBox(b, -0.36f, 0.36f, 0.68f, 1.52f, 1.28f, 1.42f, ironDark, ironDark, rustCol);
            for (int sx = -1; sx <= 1; sx += 2)
                AddWrappedCylinder(b, new Vector3(sx * 0.48f, 1.18f, 1.06f), new Vector3(sx * 0.48f, 1.18f, 1.26f),
                    0.095f, 0.105f, 7, ironDark, rimCol, true, true);
            // Exhaust muffler stack with angled rain flap
            AddWrappedCylinder(b, new Vector3(0.32f, 1.56f, 0.72f), new Vector3(0.32f, 2.42f, 0.72f), 0.052f, 0.052f, 6, ironDark, rustCol, true, false);
            AddWrappedCylinder(b, new Vector3(0.32f, 1.76f, 0.72f), new Vector3(0.32f, 2.16f, 0.72f), 0.092f, 0.092f, 6, ironDark, rustCol, true, true);
            // Sprung bucket seat, steering shaft & rim, curved rear mudguards
            AddAxisBox(b, -0.32f, 0.32f, 1.16f, 1.30f, -0.92f, -0.46f, ironDark, rustCol, rustCol);
            AddAxisBox(b, -0.32f, 0.32f, 1.28f, 1.56f, -0.94f, -0.82f, ironDark, rustCol, rustCol);
            AddOrientedBeam(b, new Vector3(0f, 1.22f, -0.02f), new Vector3(0f, 1.82f, -0.48f), 0.036f, 0.036f, ironDark, rustCol, Vector3.up);
            AddWrappedCylinder(b, new Vector3(0f, 1.78f, -0.46f), new Vector3(0f, 1.84f, -0.52f), 0.24f, 0.24f, 8, ironDark, ironDark, false, false);
            SetSurf(b, RealLook.RustMetal, 0.24f, false, 0.12f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x0 = sx < 0 ? -1.06f : 0.62f;
                float x1 = sx < 0 ? -0.62f : 1.06f;
                AddAxisBox(b, x0, x1, 1.38f, 1.48f, -1.08f, -0.18f, bodyDark, bodyMain, bodySun, true);
                AddOrientedBeam(b, new Vector3(sx * 0.84f, 1.42f, -1.04f), new Vector3(sx * 0.84f, 1.02f, -1.28f), 0.20f, 0.04f, bodyDark, bodyMain, Vector3.right);
            }

            // Chunky treaded rubber tractor tyres + dished yellow-iron wheel rims & lug hubs!
            AddRealTractorWheel(b, new Vector3(-0.88f, 0.72f, -0.62f), 0.74f, 0.36f, tyreDark, tyreMid, rimCol, ironDark, lugged: true);
            AddRealTractorWheel(b, new Vector3( 0.88f, 0.72f, -0.62f), 0.74f, 0.36f, tyreDark, tyreMid, rimCol, ironDark, lugged: true);
            AddRealTractorWheel(b, new Vector3(-0.70f, 0.44f,  1.02f), 0.45f, 0.22f, tyreDark, tyreMid, rimCol, ironDark, lugged: false);
            AddRealTractorWheel(b, new Vector3( 0.70f, 0.44f,  1.02f), 0.45f, 0.22f, tyreDark, tyreMid, rimCol, ironDark, lugged: false);

            // Variant 0 hitches a plank-slatted wooden farm hay trailer (-Z)!
            if (variant == 0)
            {
                Color woodDark = new Color(0.28f, 0.20f, 0.13f);
                Color woodMid  = new Color(0.49f, 0.37f, 0.24f);
                Color woodSun  = new Color(0.60f, 0.47f, 0.32f);
                Color hayDark  = new Color(0.50f, 0.40f, 0.18f);
                Color hayMid   = new Color(0.76f, 0.63f, 0.30f);
                Color haySun   = new Color(0.87f, 0.75f, 0.40f);

                SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.22f);
                AddOrientedBeam(b, new Vector3(0f, 0.62f, -1.04f), new Vector3(0f, 0.66f, -1.94f), 0.055f, 0.055f, ironDark, rustCol, Vector3.up);
                AddRealTractorWheel(b, new Vector3(-1.14f, 0.52f, -3.15f), 0.52f, 0.24f, tyreDark, tyreMid, rimCol, ironDark, lugged: false);
                AddRealTractorWheel(b, new Vector3( 1.14f, 0.52f, -3.15f), 0.52f, 0.24f, tyreDark, tyreMid, rimCol, ironDark, lugged: false);

                // Trailer plank bed + 3-rail slatted wooden side walls with corner iron straps.
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.14f);
                AddAxisBox(b, -1.05f, 1.05f, 0.66f, 0.80f, -4.36f, -1.88f, woodDark, woodMid, woodSun, true);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float x0 = sx < 0 ? -1.06f : 0.98f;
                    float x1 = sx < 0 ? -0.98f : 1.06f;
                    for (int r = 0; r < 3; r++)
                    {
                        float ry = 0.84f + r * 0.19f;
                        AddAxisBox(b, x0, x1, ry, ry + 0.13f, -4.36f, -1.88f, woodDark, woodMid, woodSun);
                    }
                    for (int p = 0; p < 4; p++)
                    {
                        float pz = Mathf.Lerp(-4.30f, -1.94f, p / 3f);
                        AddAxisBox(b, x0 - 0.02f, x1 + 0.02f, 0.68f, 1.44f, pz - 0.045f, pz + 0.045f, woodDark, woodMid, woodSun);
                    }
                }
                AddAxisBox(b, -1.04f, 1.04f, 0.80f, 1.38f, -1.96f, -1.88f, woodDark, woodMid, woodSun);
                AddAxisBox(b, -1.04f, 1.04f, 0.80f, 1.38f, -4.36f, -4.28f, woodDark, woodMid, woodSun);

                // Piled golden straw bales + burlap sack in the trailer!
                AddRealSquareBale(b, new Vector3(0f, 0.80f, -2.55f), 1.72f, 0.72f, 0.96f, hayDark, hayMid, haySun, woodDark, 91701);
                AddRealSquareBale(b, new Vector3(0f, 0.80f, -3.62f), 1.70f, 0.70f, 0.96f, hayDark, hayMid, haySun, woodDark, 91723);
                AddRealSquareBale(b, new Vector3(-0.08f, 1.50f, -3.05f), 1.50f, 0.62f, 0.88f, hayDark, hayMid, haySun, woodDark, 91741);
            }

            SetSurf(b, 0);
            return b.ToMesh("TractorCart_" + variant);
        }

        static void AddRealTractorWheel(SceneryMeshBuilder b, Vector3 center, float radius, float width,
                                        Color tyreDark, Color tyreMid, Color rimCol, Color hubCol, bool lugged)
        {
            float hw = width * 0.5f;
            int segs = lugged ? 12 : 10;
            SetSurf(b, RealLook.Leather, 0.25f, false, 0.30f);
            AddWrappedCylinder(b, center - Vector3.right * hw, center + Vector3.right * hw,
                radius, radius, segs, tyreDark, tyreMid, true, true);
            if (lugged)
            {
                // Chunky tractor tyre tread lugs around the outer rim.
                for (int i = 0; i < 10; i++)
                {
                    float a = (i / 10f) * (Mathf.PI * 2f);
                    Vector3 radDir = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                    Vector3 p = center + radDir * (radius - 0.01f);
                    AddOrientedBeam(b, p - Vector3.right * (hw * 0.85f), p + Vector3.right * (hw * 0.85f),
                        0.045f, 0.055f, tyreDark, tyreMid, radDir);
                }
            }
            SetSurf(b, RealLook.RustMetal, 0.30f, false, 0.14f);
            AddWrappedCylinder(b, center - Vector3.right * (hw + 0.025f), center + Vector3.right * (hw + 0.025f),
                radius * 0.48f, radius * 0.48f, 8, Palette.Darker(rimCol, 0.26f), rimCol, true, true);
            AddWrappedCylinder(b, center - Vector3.right * (hw + 0.06f), center + Vector3.right * (hw + 0.06f),
                radius * 0.18f, radius * 0.18f, 6, hubCol, hubCol, true, true);
        }

        static Mesh BuildSplitRailFenceReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 71100 + variant * 193;
            var rng = new System.Random(seed);

            Color woodSun = variant == 0 ? new Color(0.49f, 0.39f, 0.28f)
                : (variant == 1 ? new Color(0.44f, 0.36f, 0.27f) : new Color(0.53f, 0.44f, 0.34f));
            Color woodDark = Palette.Darker(woodSun, 0.46f);
            Color barkCol = new Color(0.36f, 0.30f, 0.22f);

            // Slightly leaning rough-hewn split-oak post with chamfered top & dark soil base AO.
            float postH = 1.28f + SceneryNoise.Range(rng, -0.05f, 0.07f);
            float leanX = SceneryNoise.Range(rng, -0.04f, 0.04f);
            float leanZ = SceneryNoise.Range(rng, -0.03f, 0.03f);
            SetSurf(b, RealLook.Bark, 0.52f, false, 0.24f);
            AddOrientedBeam(b, new Vector3(0f, -0.35f, 0f), new Vector3(leanX, postH, leanZ),
                0.088f, 0.092f, woodDark, barkCol, Vector3.right);

            // 2 rough split rails slightly bowed/sagging in mid-span with varied overhang ends!
            float[] railYs = { 0.46f, 0.96f };
            SetSurf(b, RealLook.Planks, 0.52f, false, 0.10f);
            for (int r = 0; r < 2; r++)
            {
                float y0 = railYs[r] + SceneryNoise.Range(rng, -0.04f, 0.04f);
                float y1 = railYs[r] + SceneryNoise.Range(rng, -0.04f, 0.04f);
                float sag = SceneryNoise.Range(rng, 0.025f, 0.055f);
                float xOff = (r == 0 ? 0.075f : 0.085f);
                float zStart = -0.08f - SceneryNoise.Range(rng, 0f, 0.08f);
                float zEnd = FenceBayLength + 0.08f + SceneryNoise.Range(rng, 0f, 0.08f);
                float zMid = (zStart + zEnd) * 0.5f;
                Vector3 a = new Vector3(xOff, y0, zStart);
                Vector3 m = new Vector3(xOff + SceneryNoise.Range(rng, -0.02f, 0.02f), (y0 + y1) * 0.5f - sag, zMid);
                Vector3 c = new Vector3(xOff, y1, zEnd);
                AddOrientedBeam(b, a, m, 0.042f, 0.068f, woodDark, woodSun, Vector3.up);
                AddOrientedBeam(b, m, c, 0.042f, 0.068f, woodDark, woodSun, Vector3.up);
            }
            SetSurf(b, 0);
            return b.ToMesh("SplitRailFence_" + variant);
        }

        static Mesh BuildSplitRailEndPostReal()
        {
            var b = new SceneryMeshBuilder();
            Color woodDark = new Color(0.26f, 0.20f, 0.14f);
            Color barkCol  = new Color(0.42f, 0.35f, 0.25f);
            SetSurf(b, RealLook.Bark, 0.52f, false, 0.24f);
            AddOrientedBeam(b, new Vector3(0f, -0.35f, 0f), new Vector3(0.02f, 1.34f, -0.02f),
                0.098f, 0.098f, woodDark, barkCol, Vector3.right);
            SetSurf(b, 0);
            return b.ToMesh("SplitRailEndPost");
        }

        static Mesh BuildPicketFenceReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 71600 + variant * 139;
            var rng = new System.Random(seed);

            Color whiteSun = new Color(0.84f, 0.82f, 0.76f);
            Color whiteMid = new Color(0.73f, 0.71f, 0.65f);
            Color baseAO   = new Color(0.42f, 0.40f, 0.34f);

            // Chamfered wooden post at z = 0 with damp mud-splashed base.
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0.20f);
            AddAxisBox(b, -0.085f, 0.085f, -0.30f, 1.20f, -0.085f, 0.085f, baseAO, whiteMid, whiteSun);
            AddAxisBox(b, -0.105f, 0.105f, 1.19f, 1.28f, -0.105f, 0.105f, whiteMid, whiteSun, whiteSun, true);

            // Horizontal timber rails spanning the bay.
            SetSurf(b, RealLook.Planks, 0.26f, turn: false, shade: 0.14f);
            AddAxisBox(b, -0.032f, 0.032f, 0.34f, 0.44f, 0f, FenceBayLength, baseAO, whiteMid, whiteSun, true);
            AddAxisBox(b, -0.032f, 0.032f, 0.86f, 0.96f, 0f, FenceBayLength, baseAO, whiteMid, whiteSun, true);

            // 9 weathered pointed-tip vertical pickets with subtle height/gap/tint variation.
            const int pickets = 9;
            float step = FenceBayLength / pickets;
            SetSurf(b, RealLook.Planks, 0.24f, turn: true, shade: 0.10f);
            for (int i = 0; i < pickets; i++)
            {
                float pz = (i + 0.5f) * step + SceneryNoise.Range(rng, -0.012f, 0.012f);
                float h = 1.06f + SceneryNoise.Range(rng, -0.03f, 0.03f);
                float tipH = h + 0.11f;
                Color wm = SceneryNoise.JitterColor(whiteMid, 0.03f, rng);
                Color ws = SceneryNoise.JitterColor(whiteSun, 0.03f, rng);
                AddAxisBox(b, 0.022f, 0.068f, 0.03f, h, pz - 0.072f, pz + 0.072f, baseAO, wm, ws);
                // Pointed Gothic/cottage picket apex wedge
                Vector3 a0 = new Vector3(0.022f, h, pz - 0.072f);
                Vector3 a1 = new Vector3(0.068f, h, pz - 0.072f);
                Vector3 b0 = new Vector3(0.022f, h, pz + 0.072f);
                Vector3 b1 = new Vector3(0.068f, h, pz + 0.072f);
                Vector3 t0 = new Vector3(0.022f, tipH, pz);
                Vector3 t1 = new Vector3(0.068f, tipH, pz);
                b.AddFlatTriangle(a1, t1, b1, wm, ws, wm); // +X face
                b.AddFlatTriangle(b0, t0, a0, wm, ws, wm); // -X face
                b.AddFlatQuad(a0, t0, t1, a1, wm, ws, ws, wm); // -Z bevel
                b.AddFlatQuad(b1, t1, t0, b0, wm, ws, ws, wm); // +Z bevel
            }
            SetSurf(b, 0);
            return b.ToMesh("PicketFence_" + variant);
        }

        static Mesh BuildPicketEndPostReal()
        {
            var b = new SceneryMeshBuilder();
            Color whiteSun = new Color(0.84f, 0.82f, 0.76f);
            Color whiteMid = new Color(0.73f, 0.71f, 0.65f);
            Color baseAO   = new Color(0.42f, 0.40f, 0.34f);
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0.20f);
            AddAxisBox(b, -0.09f, 0.09f, -0.30f, 1.22f, -0.09f, 0.09f, baseAO, whiteMid, whiteSun);
            AddAxisBox(b, -0.11f, 0.11f, 1.21f, 1.30f, -0.11f, 0.11f, whiteMid, whiteSun, whiteSun, true);
            SetSurf(b, 0);
            return b.ToMesh("PicketEndPost");
        }

        static Mesh BuildScarecrowReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 73100 + variant * 197;

            Color barkDark  = new Color(0.24f, 0.18f, 0.12f);
            Color barkLight = new Color(0.42f, 0.33f, 0.22f);
            Color shirtCol  = variant == 0 ? new Color(0.28f, 0.38f, 0.50f) : new Color(0.56f, 0.31f, 0.20f);
            Color shirtShd  = Palette.Darker(shirtCol, 0.38f);
            Color patchCol  = variant == 0 ? new Color(0.62f, 0.54f, 0.40f) : new Color(0.32f, 0.40f, 0.34f);
            Color strawDark = new Color(0.54f, 0.44f, 0.20f);
            Color strawSun  = new Color(0.84f, 0.72f, 0.38f);
            Color burlap    = new Color(0.70f, 0.62f, 0.48f);
            Color burlapDk  = new Color(0.44f, 0.37f, 0.26f);
            Color hatDark   = new Color(0.44f, 0.35f, 0.20f);
            Color hatSun    = new Color(0.72f, 0.60f, 0.36f);
            Color ropeCol   = new Color(0.46f, 0.38f, 0.26f);

            // 1. Crooked rough bark-clad support stake & lashed wooden crossbar.
            SetSurf(b, RealLook.Bark, 0.55f, false, 0.22f);
            AddWrappedCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0.08f, 2.28f, 0.04f), 0.062f, 0.048f, 6, barkDark, barkLight, true, false);
            AddWrappedCylinder(b, new Vector3(-1.12f, 1.56f, 0.08f), new Vector3(1.16f, 1.66f, -0.04f), 0.042f, 0.038f, 5, barkDark, barkLight, true, true);

            // 2. Torn hanging Linen tunic/coat: tapered torso with jagged hanging tatters, rope belt & frayed sleeves!
            SetSurf(b, RealLook.Linen, 0.36f, false, 0.12f);
            AddWrappedCylinder(b, new Vector3(0.03f, 1.08f, 0.02f), new Vector3(0.05f, 1.90f, 0.03f), 0.34f, 0.28f, 7, shirtShd, shirtCol, true, false, 0f, 0.16f, seed);
            // Patched linen pocket on front (+Z)
            AddAxisBox(b, -0.22f, 0.02f, 1.30f, 1.54f, 0.24f, 0.33f, Palette.Darker(patchCol, 0.25f), patchCol, patchCol);
            // Jagged torn linen hem strips hanging unevenly around waist!
            for (int t = 0; t < 7; t++)
            {
                float a = (t / 7f) * (Mathf.PI * 2f) + variant * 0.4f;
                float aN = a + 0.68f;
                float drop = 0.22f + 0.24f * SceneryNoise.Hash(t, seed, 17);
                Vector3 p0 = new Vector3(0.03f + Mathf.Cos(a) * 0.33f, 1.12f, 0.02f + Mathf.Sin(a) * 0.33f);
                Vector3 p1 = new Vector3(0.03f + Mathf.Cos(aN) * 0.33f, 1.12f, 0.02f + Mathf.Sin(aN) * 0.33f);
                Vector3 tip = new Vector3(0.03f + Mathf.Cos((a + aN) * 0.5f) * 0.38f, 1.12f - drop, 0.02f + Mathf.Sin((a + aN) * 0.5f) * 0.38f);
                b.AddFlatTriangle(p0, tip, p1, shirtCol, shirtShd, shirtCol);
                b.AddFlatTriangle(p1, tip, p0, shirtShd, shirtShd, shirtShd);
            }
            // Drooping torn linen sleeves
            AddWrappedCylinder(b, new Vector3(-0.24f, 1.72f, 0.03f), new Vector3(-0.98f, 1.56f, 0.07f), 0.13f, 0.10f, 6, shirtShd, shirtCol, false, false, 0f, 0.14f, seed + 31);
            AddWrappedCylinder(b, new Vector3( 0.30f, 1.74f, 0.02f), new Vector3( 1.02f, 1.62f, -0.03f), 0.13f, 0.10f, 6, shirtShd, shirtCol, false, false, 0f, 0.14f, seed + 47);

            // Rope waist tie
            SetSurf(b, RealLook.Linen, 0.55f, false, 0.22f);
            AddWrappedCylinder(b, new Vector3(0.04f, 1.24f, 0.02f), new Vector3(0.04f, 1.31f, 0.02f), 0.34f, 0.34f, 7, barkDark, ropeCol, false, false);

            // 3. Straw tufts poking out of sleeves, collar & hem (Thatch).
            SetSurf(b, RealLook.Thatch, 0.54f, false, 0.12f);
            AddWrappedCylinder(b, new Vector3(-0.94f, 1.56f, 0.07f), new Vector3(-1.26f, 1.50f, 0.09f), 0.09f, 0.15f, 6, strawDark, strawSun, true, false, 0f, 0.22f, seed + 61);
            AddWrappedCylinder(b, new Vector3( 0.98f, 1.62f, -0.03f), new Vector3( 1.30f, 1.58f, -0.05f), 0.09f, 0.15f, 6, strawDark, strawSun, true, false, 0f, 0.22f, seed + 73);
            AddWrappedCylinder(b, new Vector3( 0.03f, 0.92f, 0.02f), new Vector3( 0.03f, 1.12f, 0.02f), 0.24f, 0.30f, 7, strawDark, strawSun, false, true, 0f, 0.18f, seed + 89);

            // 4. Tied hessian burlap sack head (Linen) & crumpled bent-brim straw sun hat (Thatch).
            SetSurf(b, RealLook.Linen, 0.48f, false, 0.14f);
            AddWrappedCylinder(b, new Vector3(0.06f, 1.92f, 0.04f), new Vector3(0.06f, 2.04f, 0.04f), 0.11f, 0.22f, 7, burlapDk, burlap, false, false, 0f, 0.12f, seed + 101);
            AddWrappedCylinder(b, new Vector3(0.06f, 2.04f, 0.04f), new Vector3(0.05f, 2.36f, 0.04f), 0.22f, 0.18f, 7, burlap, Palette.Lighter(burlap, 0.08f), true, false, 0f, 0.14f, seed + 113);

            SetSurf(b, RealLook.Thatch, 0.52f, false, 0.10f);
            // Tilted floppy straw brim (8 wavy sectors dipping slightly in front/back)
            Vector3 hatBase = new Vector3(0.05f, 2.34f, 0.04f);
            const int brimSegs = 8;
            var brimOut = new Vector3[brimSegs];
            var brimIn  = new Vector3[brimSegs];
            for (int j = 0; j < brimSegs; j++)
            {
                float a = (j / (float)brimSegs) * (Mathf.PI * 2f);
                float flop = Mathf.Sin(a * 2f + variant) * 0.09f - 0.04f;
                float rOut = 0.54f + 0.06f * Mathf.Cos(a * 3f);
                brimIn[j]  = hatBase + new Vector3(Mathf.Cos(a) * 0.22f, 0.03f, Mathf.Sin(a) * 0.22f);
                brimOut[j] = hatBase + new Vector3(Mathf.Cos(a) * rOut, flop, Mathf.Sin(a) * rOut);
            }
            for (int j = 0; j < brimSegs; j++)
            {
                int jn = (j + 1) % brimSegs;
                b.AddFlatQuad(brimIn[j], brimIn[jn], brimOut[jn], brimOut[j], hatSun, hatSun, hatDark, hatDark);
                b.AddFlatQuad(brimOut[j], brimOut[jn], brimIn[jn], brimIn[j], hatDark, hatDark, hatDark, hatDark);
            }
            AddWrappedCylinder(b, hatBase + Vector3.up * 0.02f, hatBase + new Vector3(-0.04f, 0.36f, 0.04f),
                0.23f, 0.15f, 7, hatDark, hatSun, true, false, 0f, 0.14f, seed + 131);

            SetSurf(b, 0);
            return b.ToMesh("Scarecrow_" + variant);
        }

        // =====================================================================================
        //  REAL-LOOK FOREST SET (Pine Hollow)
        // =====================================================================================

        static Mesh BuildFallenLogReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 74100 + variant * 269;

            Color barkDark  = new Color(0.18f, 0.13f, 0.09f);
            Color barkLight = new Color(0.38f, 0.29f, 0.20f);
            Color heartWood = new Color(0.66f, 0.52f, 0.34f);
            Color pithDark  = new Color(0.42f, 0.29f, 0.17f);
            Color mossMid   = new Color(0.28f, 0.40f, 0.20f);
            Color mossDark  = new Color(0.15f, 0.24f, 0.11f);
            Color fungiCol  = new Color(0.74f, 0.66f, 0.50f);

            // Variant 2 = stacked woodland timber log pile with bark sides & bright ringed cut ends!
            if (variant == 2)
            {
                AddStackedLogPileGeo(b, Vector3.zero, 3.8f, 0.26f, seed, barkDark, barkLight, heartWood, pithDark, 5);
                SetSurf(b, 0);
                return b.ToMesh("FallenLog_" + variant);
            }

            float len = variant == 0 ? 4.4f : 5.2f;
            float r0 = variant == 1 ? 0.50f : 0.44f;
            float r1 = r0 * 0.74f;

            // Gently curved gnarly trunk spine resting embedded in forest floor.
            Vector3[] spine =
            {
                new Vector3(-0.06f, r0 * 0.56f, -len * 0.50f),
                new Vector3( 0.08f, r0 * 0.62f, -len * 0.16f),
                new Vector3( 0.02f, r1 * 0.64f,  len * 0.18f),
                new Vector3( 0.14f, r1 * 0.58f,  len * 0.50f)
            };
            float[] rads = { r0 * 1.12f, r0 * 0.96f, Mathf.Lerp(r0, r1, 0.65f), r1 };
            RealPlants.AddBarkLimb(b, spine, rads, segs: 8, RealLook.PineBark, barkLight, barkDark, seed,
                rootFlareAmp: 0.16f, baseShade: 0.30f, topShade: 0.16f, tintStrength: 0.55f);

            // Ringed sawn cut wood ends at both ends (Planks).
            AddRingedLogEndCap(b, spine[0], (spine[0] - spine[1]).normalized, rads[0] * 0.94f, pithDark, heartWood, barkDark);
            AddRingedLogEndCap(b, spine[3], (spine[3] - spine[2]).normalized, rads[3] * 0.94f, pithDark, heartWood, barkDark);

            // Broken branch stubs & gnarled root spur.
            Vector3 stubStart = Vector3.Lerp(spine[1], spine[2], 0.45f);
            Vector3 stubEnd = stubStart + new Vector3(variant == 1 ? -0.92f : 0.86f, 0.48f, 0.34f);
            RealPlants.AddBarkLimb(b, new[] { stubStart, Vector3.Lerp(stubStart, stubEnd, 0.55f), stubEnd },
                new[] { r0 * 0.38f, r0 * 0.25f, r0 * 0.12f }, 5, RealLook.PineBark, barkLight, barkDark, seed + 53, 0f, 0.24f, 0.12f);

            // Clinging MossyRock moss cushions draped along upper ridge of trunk.
            SetSurf(b, RealLook.MossyRock, 0.58f, false, 0.14f);
            for (int m = 0; m < 3; m++)
            {
                float t = 0.20f + m * 0.30f;
                Vector3 mp = Vector3.Lerp(spine[0], spine[3], t) + Vector3.up * (Mathf.Lerp(r0, r1, t) * 0.72f);
                AddChippedStoneBlock(b, mp - Vector3.up * 0.08f, Vector3.forward,
                    r0 * 0.62f, 0.20f, 0.58f, 0.70f, mossMid, mossMid, mossDark, seed + 120 + m * 31);
            }

            // Natural pale shelf/bracket fungi along damp shady flank.
            SetSurf(b, RealLook.WornPlaster, 0.30f, false, 0.16f);
            for (int f = 0; f < 3; f++)
            {
                Vector3 fp = Vector3.Lerp(spine[1], spine[2], f * 0.45f) + new Vector3(-r0 * 0.85f, 0.05f * f, 0f);
                AddAxisBox(b, fp.x - 0.16f, fp.x + 0.08f, fp.y - 0.02f, fp.y + 0.035f, fp.z - 0.11f, fp.z + 0.11f, barkDark, fungiCol, fungiCol, true);
            }

            SetSurf(b, 0);
            return b.ToMesh("FallenLog_" + variant);
        }

        static void AddRingedLogEndCap(SceneryMeshBuilder b, Vector3 center, Vector3 outwardDir, float radius,
                                       Color pithCol, Color sapCol, Color barkRim)
        {
            const int segs = 8;
            Vector3 upHint = Mathf.Abs(outwardDir.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 r = Vector3.Cross(upHint, outwardDir).normalized;
            Vector3 u = Vector3.Cross(outwardDir, r).normalized;

            var inner = new Vector3[segs];
            var mid   = new Vector3[segs];
            var outer = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 d = r * Mathf.Cos(a) + u * Mathf.Sin(a);
                inner[j] = center + d * (radius * 0.38f);
                mid[j]   = center + d * (radius * 0.78f);
                outer[j] = center + d * radius;
            }

            Color heartMid = Color.Lerp(pithCol, sapCol, 0.55f);
            SetSurf(b, RealLook.Planks, 0.44f, false, 0.08f);
            // Cross(r, u) = outwardDir? Check: u = Cross(outward, r) => Cross(r, u) = Cross(r, Cross(out, r)) = out!
            // So (center, inner[j], inner[jn]) has Cross(r, u) = outwardDir!
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                b.AddFlatTriangle(center, inner[j], inner[jn], pithCol, heartMid, heartMid);
                b.AddFlatQuad(inner[j], mid[j], mid[jn], inner[jn], heartMid, sapCol, sapCol, heartMid);
                b.AddFlatQuad(mid[j], outer[j], outer[jn], mid[jn], sapCol, barkRim, barkRim, sapCol);
            }
        }

        static void AddStackedLogPileGeo(SceneryMeshBuilder b, Vector3 origin, float logLen, float logR, int seed,
                                         Color barkDark, Color barkLight, Color sapCol, Color pithCol, int logCount)
        {
            // Two low cross-skid logs underneath so stacked timber sits realistically off the mud.
            SetSurf(b, RealLook.PineBark, 0.55f, false, 0.30f);
            for (int s = -1; s <= 1; s += 2)
            {
                float sz = origin.z + s * (logLen * 0.32f);
                AddWrappedCylinder(b, new Vector3(origin.x - 1.05f, origin.y + 0.06f, sz),
                    new Vector3(origin.x + 1.05f, origin.y + 0.06f, sz), 0.11f, 0.11f, 6, barkDark, barkLight, true, true);
            }

            // Bottom row of 3 logs + upper row of 2 (or 3 + 2 + 1 for larger piles).
            Vector2[] offsets =
            {
                new Vector2(-logR * 2.05f, logR + 0.10f),
                new Vector2( 0.00f,        logR + 0.10f),
                new Vector2( logR * 2.05f, logR + 0.10f),
                new Vector2(-logR * 1.02f, logR * 2.75f + 0.10f),
                new Vector2( logR * 1.02f, logR * 2.75f + 0.10f),
                new Vector2( 0.00f,        logR * 4.45f + 0.10f),
                new Vector2(-logR * 3.10f, logR + 0.10f),
                new Vector2( logR * 3.10f, logR + 0.10f)
            };

            int n = Mathf.Min(logCount, offsets.Length);
            for (int i = 0; i < n; i++)
            {
                float lJit = (SceneryNoise.Hash(seed, i, 7) - 0.5f) * 0.42f;
                float zOff = (SceneryNoise.Hash(seed, i, 19) - 0.5f) * 0.30f;
                float hl = (logLen + lJit) * 0.5f;
                float rA = logR * (0.90f + 0.18f * SceneryNoise.Hash(seed, i, 31));
                float rB = rA * (0.92f + 0.10f * SceneryNoise.Hash(seed, i, 47));
                Vector3 p0 = origin + new Vector3(offsets[i].x, offsets[i].y, zOff - hl);
                Vector3 p1 = origin + new Vector3(offsets[i].x, offsets[i].y, zOff + hl);

                SetSurf(b, RealLook.PineBark, 0.56f, false, i < 3 ? 0.22f : 0.08f);
                AddWrappedCylinder(b, p0, p1, rA, rB, 7, barkDark, barkLight, false, false, 0f, 0.08f, seed + i * 23);
                AddRingedLogEndCap(b, p0, -Vector3.forward, rA * 0.96f, pithCol, sapCol, barkDark);
                AddRingedLogEndCap(b, p1,  Vector3.forward, rB * 0.96f, pithCol, sapCol, barkDark);
            }
        }

        static Mesh BuildMossyBoulderReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 75100 + variant * 349;
            var rng = new System.Random(seed);

            Color rockMid  = variant % 2 == 0 ? new Color(0.45f, 0.45f, 0.42f) : new Color(0.40f, 0.41f, 0.39f);
            Color rockDark = new Color(0.20f, 0.21f, 0.19f);
            Color mossMid  = new Color(0.32f, 0.42f, 0.23f);
            Color mossSun  = new Color(0.42f, 0.50f, 0.28f);

            int count = variant < 2 ? 1 : 3;
            for (int k = 0; k < count; k++)
            {
                bool hero = k == 0;
                float rScale = hero ? SceneryNoise.Range(rng, 1.05f, 1.35f) : SceneryNoise.Range(rng, 0.52f, 0.84f);
                Vector3 rad = new Vector3(
                    rScale * SceneryNoise.Range(rng, 0.95f, 1.32f),
                    rScale * SceneryNoise.Range(rng, 0.60f, 0.92f),
                    rScale * SceneryNoise.Range(rng, 0.88f, 1.24f));
                Vector3 pos = hero
                    ? new Vector3(0f, rad.y * 0.46f - 0.14f, 0f)
                    : new Vector3(Mathf.Cos(k * 2.4f + variant) * 1.15f, rad.y * 0.40f - 0.12f, Mathf.Sin(k * 2.4f + variant) * 1.05f);

                AddFracturedMossyRock(b, pos, rad, hero ? 8 : 6, seed + k * 79, rockDark, rockMid, mossMid, mossSun);
            }
            SetSurf(b, 0);
            return b.ToMesh("MossyBoulder_" + variant);
        }

        static void AddFracturedMossyRock(SceneryMeshBuilder b, Vector3 center, Vector3 radii, int segs,
                                          int seed, Color rockDark, Color rockMid, Color mossMid, Color mossSun)
        {
            // Sharp fractured geological planes (StoneBlock lower sides, MossyRock upper weather-worn crown).
            var botR = new Vector3[segs];
            var midR = new Vector3[segs];
            var topR = new Vector3[segs];
            float phase = (seed & 255) * 0.17f;

            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f) + (SceneryNoise.Hash(j, seed, 3) - 0.5f) * 0.22f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                // Planar fracture cut bias on 2 faces so rocks have flat broken granite edges!
                float cut = Mathf.Abs(Mathf.Sin(a * 2f + phase)) < 0.35f ? 0.82f : 1.05f;
                float nB = (0.82f + 0.30f * SceneryNoise.Hash(j, seed, 11)) * cut;
                float nM = (0.86f + 0.28f * SceneryNoise.Hash(j, seed, 23)) * cut;
                float nT = (0.50f + 0.24f * SceneryNoise.Hash(j, seed, 37)) * cut;
                float topY = 0.56f + 0.26f * SceneryNoise.Hash(j, seed, 53);

                botR[j] = center + new Vector3(ca * radii.x * nB, -radii.y * 0.58f, sa * radii.z * nB);
                midR[j] = center + new Vector3(ca * radii.x * nM,  radii.y * (0.10f + 0.16f * Mathf.Sin(a * 3f + phase)), sa * radii.z * nM);
                topR[j] = center + new Vector3(ca * radii.x * nT,  radii.y * topY, sa * radii.z * nT);
            }

            Vector3 apex = center + new Vector3(
                (SceneryNoise.Hash(seed, 5, 67) - 0.5f) * radii.x * 0.24f,
                radii.y * 0.96f,
                (SceneryNoise.Hash(seed, 7, 79) - 0.5f) * radii.z * 0.24f);

            // Lower broken rock facets (StoneBlock, darker base crevice shade).
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.24f);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                b.AddFlatQuad(botR[j], midR[j], midR[jn], botR[jn], rockDark, rockMid, rockMid, rockDark);
            }

            // Upper moss-draped fractured shoulders & crown (MossyRock).
            SetSurf(b, RealLook.MossyRock, 0.60f, false, 0.08f);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                bool steepSplit = (j % 3 == 0);
                if (steepSplit) SetSurf(b, RealLook.StoneBlock, 0.54f, false, 0.14f);
                else SetSurf(b, RealLook.MossyRock, 0.60f, false, 0.08f);
                Color cLow = steepSplit ? rockMid : Color.Lerp(rockMid, mossMid, 0.55f);
                Color cHi  = steepSplit ? Palette.Lighter(rockMid, 0.08f) : mossSun;
                b.AddFlatQuad(midR[j], topR[j], topR[jn], midR[jn], cLow, cHi, cHi, cLow);

                SetSurf(b, RealLook.MossyRock, 0.62f, false, 0.05f);
                b.AddFlatTriangle(apex, topR[jn], topR[j], mossSun, mossMid, mossMid);
            }
        }

        static Mesh BuildTreeStumpReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 75800 + variant * 191;

            Color barkDark  = new Color(0.18f, 0.13f, 0.09f);
            Color barkLight = new Color(0.39f, 0.29f, 0.19f);
            Color sapWood   = new Color(0.75f, 0.62f, 0.41f);
            Color heartWood = new Color(0.56f, 0.41f, 0.24f);
            Color pithDark  = new Color(0.34f, 0.22f, 0.12f);
            Color mossCol   = new Color(0.28f, 0.42f, 0.20f);

            float h = variant == 0 ? 0.92f : (variant == 1 ? 0.68f : 1.15f);
            float rTop = variant == 1 ? 0.60f : 0.48f;
            float rBot = rTop * 1.44f;

            // 1. Fluted buttressed bark trunk rising from soil (-0.30 m).
            Vector3[] spine =
            {
                new Vector3(0f, -0.30f, 0f),
                new Vector3(0.02f, h * 0.46f, -0.01f),
                new Vector3(0.01f, h, 0.02f)
            };
            RealPlants.AddBarkLimb(b, spine, new[] { rBot, rTop * 1.06f, rTop }, segs: 9,
                RealLook.Bark, barkLight, barkDark, seed, rootFlareAmp: 0.24f, baseShade: 0.34f, topShade: 0.10f);

            // 2. 5 gnarled surface roots radiating out and diving into the woodland floor!
            const int roots = 5;
            for (int r = 0; r < roots; r++)
            {
                float a = (r / (float)roots) * (Mathf.PI * 2f) + variant * 0.7f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = rBot * (1.15f + 0.45f * SceneryNoise.Hash(r, seed, 11));
                Vector3 p0 = dir * (rTop * 0.72f) + Vector3.up * (h * 0.36f);
                Vector3 p1 = dir * (reach * 0.64f) + Vector3.up * 0.14f;
                Vector3 p2 = dir * reach - Vector3.up * 0.26f;
                RealPlants.AddBarkLimb(b, new[] { p0, p1, p2 }, new[] { 0.17f, 0.12f, 0.05f }, segs: 5,
                    RealLook.Bark, barkLight, barkDark, seed + 100 + r * 37, 0f, 0.24f, 0.36f);
            }

            // 3. Detailed concentric growth-ring sawn top face (Planks)!
            const int segs = 10;
            var r1 = new Vector3[segs];
            var r2 = new Vector3[segs];
            var r3 = new Vector3[segs];
            var r4 = new Vector3[segs];
            Vector3 tc = new Vector3(0.01f, h, 0.02f);
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float wob = 0.94f + 0.12f * SceneryNoise.Hash(j, seed, 41);
                float tilt = Mathf.Cos(a + variant) * 0.04f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                r1[j] = tc + d * (rTop * 0.24f * wob) + Vector3.up * (tilt * 0.25f);
                r2[j] = tc + d * (rTop * 0.56f * wob) + Vector3.up * (tilt * 0.55f);
                r3[j] = tc + d * (rTop * 0.86f * wob) + Vector3.up * (tilt * 0.85f);
                r4[j] = tc + d * (rTop * 1.00f * wob) + Vector3.up * tilt;
            }
            SetSurf(b, RealLook.Planks, 0.42f, false, 0.06f);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                b.AddFlatTriangle(tc, r1[jn], r1[j], pithDark, heartWood, heartWood);
                b.AddFlatQuad(r1[j], r1[jn], r2[jn], r2[j], heartWood, heartWood, sapWood, sapWood);
                b.AddFlatQuad(r2[j], r2[jn], r3[jn], r3[j], sapWood, sapWood, heartWood, heartWood);
                b.AddFlatQuad(r3[j], r3[jn], r4[jn], r4[j], barkLight, barkLight, barkDark, barkDark);
            }

            // Moss tuft tucked between two roots on variant 2.
            if (variant == 2)
            {
                SetSurf(b, RealLook.MossyRock, 0.60f, false, 0.14f);
                AddChippedStoneBlock(b, new Vector3(rTop * 0.72f, 0.0f, 0.15f), Vector3.forward, 0.24f, 0.26f, 0.28f, 0.72f, mossCol, mossCol, barkDark, seed + 211);
            }

            SetSurf(b, 0);
            return b.ToMesh("TreeStump_" + variant);
        }

        static Mesh BuildLogCabinReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 76400 + variant * 239;

            Color barkLight = variant == 0 ? new Color(0.45f, 0.33f, 0.22f) : new Color(0.41f, 0.29f, 0.20f);
            Color barkDark  = new Color(0.20f, 0.14f, 0.09f);
            Color logEnd    = new Color(0.68f, 0.54f, 0.36f);
            Color pithDark  = new Color(0.42f, 0.28f, 0.16f);
            Color chinkCol  = new Color(0.68f, 0.64f, 0.56f);
            Color roofDark  = new Color(0.22f, 0.23f, 0.19f);
            Color roofMid   = new Color(0.32f, 0.32f, 0.25f);
            Color roofSun   = new Color(0.42f, 0.40f, 0.30f);
            Color stoneCol  = new Color(0.49f, 0.49f, 0.45f);
            Color stoneDark = new Color(0.25f, 0.26f, 0.24f);
            Color doorCol   = new Color(0.32f, 0.21f, 0.13f);
            Color ironDark  = new Color(0.16f, 0.15f, 0.14f);
            Color winDark   = new Color(0.26f, 0.20f, 0.12f);
            Color winWarm   = new Color(0.68f, 0.52f, 0.28f);

            float w = variant == 0 ? 8.4f : 9.0f;
            float d = variant == 0 ? 7.2f : 7.8f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = 3.55f;
            float peakH = 6.75f;

            // 1. Rough fieldstone foundation plinth sunk -0.60 m.
            SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.26f);
            AddAxisBox(b, -hw - 0.18f, hw + 0.18f, -0.60f, 0.55f, -hd - 0.18f, hd + 0.18f, stoneDark, stoneCol, stoneCol);

            // 2. Pale mortar chinking core recessed behind rounded horizontal timber log courses.
            SetSurf(b, RealLook.WornPlaster, 0.50f, false, 0.28f);
            AddAxisBox(b, -hw + 0.08f, hw - 0.08f, 0.52f, wallH, -hd + 0.08f, hd - 0.08f, barkDark, chinkCol, chinkCol);

            // 7 rounded horizontal timber logs along all 4 walls with saddle-notched corner tails & cut ends!
            const int courses = 7;
            float cH = (wallH - 0.52f) / courses;
            float logR = cH * 0.52f;
            const float tail = 0.54f;

            for (int c = 0; c < courses; c++)
            {
                float yX = 0.52f + (c + 0.45f) * cH;
                float yZ = yX + cH * 0.22f;
                SetSurf(b, RealLook.PineBark, 0.54f, false, c == 0 ? 0.22f : 0.08f);

                // Front (+Z) & Back (-Z) horizontal logs spanning X = -(hw+tail) .. +(hw+tail)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float lz = sz * hd;
                    AddWrappedCylinder(b, new Vector3(-(hw + tail), yX, lz), new Vector3(hw + tail, yX, lz),
                        logR, logR, 6, barkDark, barkLight, false, false);
                    AddRingedLogEndCap(b, new Vector3(-(hw + tail), yX, lz), -Vector3.right, logR * 0.96f, pithDark, logEnd, barkDark);
                    AddRingedLogEndCap(b, new Vector3(  hw + tail,  yX, lz),  Vector3.right, logR * 0.96f, pithDark, logEnd, barkDark);
                }

                // Left (-X) & Right (+X) horizontal logs spanning Z = -(hd+tail) .. +(hd+tail)
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float lx = sx * hw;
                    AddWrappedCylinder(b, new Vector3(lx, yZ, -(hd + tail)), new Vector3(lx, yZ, hd + tail),
                        logR, logR, 6, barkDark, barkLight, false, false);
                    AddRingedLogEndCap(b, new Vector3(lx, yZ, -(hd + tail)), -Vector3.forward, logR * 0.96f, pithDark, logEnd, barkDark);
                    AddRingedLogEndCap(b, new Vector3(lx, yZ,   hd + tail),   Vector3.forward, logR * 0.96f, pithDark, logEnd, barkDark);
                }
            }

            // 3. Steep sagging woodland timber-shake gable roof with exposed log purlins!
            AddSaggingGableRoof(b, hw, hd, wallH, peakH,
                overhangX: 0.92f, overhangZFront: 0.84f, overhangZBack: 0.80f,
                sagAmp: 0.09f, spans: 4,
                RealLook.PineBark, 0.52f, false, barkLight, barkDark,
                RealLook.Planks, 0.48f, roofDark, roofMid, roofSun,
                RealLook.Bark, barkDark, barkLight,
                RealLook.Bark, barkLight, patchSurf: 0, seed: seed);

            // Protruding horizontal roof purlin logs under front & back gables
            SetSurf(b, RealLook.PineBark, 0.54f, false, 0.24f);
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * (hw * 0.52f);
                float py = Mathf.Lerp(wallH, peakH, 0.48f) - 0.15f;
                AddWrappedCylinder(b, new Vector3(px, py, -(hd + 0.92f)), new Vector3(px, py, hd + 0.96f),
                    0.14f, 0.14f, 6, barkDark, barkLight, true, true);
            }

            // 4. Tapered rough fieldstone fireplace chimney on +X gable with corbelled stone crown.
            SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.20f);
            AddAxisBox(b, hw - 0.45f, hw + 0.96f, -0.50f, 3.30f, -1.08f, 1.08f, stoneDark, stoneCol, stoneCol);
            AddAxisBox(b, hw - 0.38f, hw + 0.78f, 3.25f, peakH + 0.82f, -0.82f, 0.82f, stoneDark, stoneCol, stoneCol);
            SetSurf(b, RealLook.MossyRock, 0.56f, false, 0.12f);
            AddAxisBox(b, hw - 0.50f, hw + 0.90f, peakH + 0.78f, peakH + 1.06f, -0.94f, 0.94f, stoneDark, stoneCol, Palette.Lighter(stoneCol, 0.10f), true);

            // 5. Recessed framed plank cabin door with iron strap hinges & fieldstone doorstep (+Z).
            SetSurf(b, RealLook.Planks, 0.44f, turn: true, shade: 0.16f);
            AddAxisBox(b, -0.90f, -0.74f, 0.52f, 2.94f, hd + 0.02f, hd + 0.24f, barkDark, barkLight, barkLight);
            AddAxisBox(b,  0.74f,  0.90f, 0.52f, 2.94f, hd + 0.02f, hd + 0.24f, barkDark, barkLight, barkLight);
            SetSurf(b, RealLook.Planks, 0.44f, turn: false, shade: 0.16f);
            AddAxisBox(b, -0.94f,  0.94f, 2.84f, 3.02f, hd + 0.02f, hd + 0.26f, barkDark, barkLight, barkLight, true);
            // Individual door boards
            for (int j = 0; j < 4; j++)
            {
                float bx0 = Mathf.Lerp(-0.74f, 0.74f, j / 4f) + 0.012f;
                float bx1 = Mathf.Lerp(-0.74f, 0.74f, (j + 1) / 4f) - 0.012f;
                SetSurf(b, RealLook.Planks, 0.46f, turn: true, shade: 0.18f + (j & 1) * 0.05f);
                AddAxisBox(b, bx0, bx1, 0.54f, 2.84f, hd + 0.06f, hd + 0.18f, barkDark, doorCol, doorCol);
            }
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.24f);
            AddAxisBox(b, -0.72f, -0.18f, 1.02f, 1.12f, hd + 0.18f, hd + 0.23f, ironDark, ironDark, ironDark);
            AddAxisBox(b, -0.72f, -0.18f, 2.28f, 2.38f, hd + 0.18f, hd + 0.23f, ironDark, ironDark, ironDark);
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.22f);
            AddAxisBox(b, -1.12f, 1.12f, 0.04f, 0.50f, hd + 0.12f, hd + 0.98f, stoneDark, stoneCol, stoneCol);

            // 6. Framed 4-pane woodland cabin windows with warm subtle interior tone!
            AddFramedWindowZ(b, -2.45f, 1.48f, 2.72f, hd + 0.12f, 0.68f, 2, 2,
                RealLook.Planks, barkDark, barkLight, RealLook.Planks, barkLight, winDark, winWarm);
            AddFramedWindowZ(b,  2.45f, 1.48f, 2.72f, hd + 0.12f, 0.68f, 2, 2,
                RealLook.Planks, barkDark, barkLight, RealLook.Planks, barkLight, winDark, winWarm);

            // 7. Stacked split firewood neatly cribbed along the -X cabin wall!
            AddStackedLogPileGeo(b, new Vector3(-hw - 0.72f, 0.0f, -0.4f), 1.65f, 0.15f, seed + 91, barkDark, barkLight, logEnd, pithDark, 5);

            // 8. Variant 1: covered plank front porch with peeled-bark posts, knee braces & timber-shake porch roof!
            if (variant == 1)
            {
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.16f);
                for (int p = 0; p < 6; p++)
                {
                    float pz = Mathf.Lerp(hd + 0.22f, hd + 2.02f, p / 5f);
                    AddAxisBox(b, -hw + 0.35f, hw - 0.35f, 0.42f, 0.54f, pz - 0.15f, pz + 0.15f, barkDark, barkLight, logEnd, true);
                }
                SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.28f);
                AddAxisBox(b, -hw + 0.42f, hw - 0.42f, -0.45f, 0.42f, hd + 0.15f, hd + 2.05f, stoneDark, stoneCol, stoneCol);

                SetSurf(b, RealLook.Bark, 0.54f, false, 0.16f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float px = sx * (hw - 0.75f);
                    AddWrappedCylinder(b, new Vector3(px, 0.52f, hd + 1.88f), new Vector3(px, 3.06f, hd + 1.88f), 0.12f, 0.11f, 6, barkDark, barkLight, false, false);
                    AddOrientedBeam(b, new Vector3(px, 2.38f, hd + 1.88f), new Vector3(px - sx * 0.55f, 2.98f, hd + 1.88f), 0.055f, 0.055f, barkDark, barkLight, Vector3.forward);
                }
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.10f);
                Vector3 pa0 = new Vector3(-hw + 0.15f, 3.45f, hd + 0.05f);
                Vector3 pa1 = new Vector3( hw - 0.15f, 3.45f, hd + 0.05f);
                Vector3 pb0 = new Vector3(-hw + 0.15f, 2.94f, hd + 2.34f);
                Vector3 pb1 = new Vector3( hw - 0.15f, 2.94f, hd + 2.34f);
                b.AddFlatQuad(pa0, pb0, pb1, pa1, roofSun, roofDark, roofDark, roofSun);
                SetSurf(b, RealLook.Planks, 0.44f, false, 0.36f);
                b.AddFlatQuad(pa1 - Vector3.up * 0.12f, pb1 - Vector3.up * 0.12f, pb0 - Vector3.up * 0.12f, pa0 - Vector3.up * 0.12f,
                    barkDark, barkDark, barkDark, barkDark);
            }

            SetSurf(b, 0);
            return b.ToMesh("LogCabin_" + variant);
        }

        static Mesh BuildWoodenFootbridgeReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 76900 + variant * 179;
            var rng = new System.Random(seed);

            Color stoneDark = new Color(0.26f, 0.27f, 0.23f);
            Color stoneMid  = new Color(0.49f, 0.49f, 0.44f);
            Color beamDark  = new Color(0.22f, 0.16f, 0.10f);
            Color beamMid   = new Color(0.40f, 0.29f, 0.19f);
            Color plankA    = new Color(0.50f, 0.38f, 0.26f);
            Color plankB    = new Color(0.43f, 0.32f, 0.21f);
            Color ironDark  = new Color(0.18f, 0.17f, 0.16f);

            const float halfL = FootbridgeLength * 0.5f;
            const float halfW = 1.65f;
            const float archRise = 1.25f;

            // 1. Stacked fieldstone bank abutments at both ends (-1.20 m into banks).
            SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.30f);
            for (int end = -1; end <= 1; end += 2)
            {
                float ez = end * (halfL - 0.45f);
                AddAxisBox(b, -halfW - 0.22f, halfW + 0.22f, -1.20f, 0.08f, ez - 0.60f, ez + 0.60f, stoneDark, stoneMid, stoneMid);
                SetSurf(b, RealLook.MossyRock, 0.58f, false, 0.20f);
                AddChippedStoneBlock(b, new Vector3(-halfW - 0.10f, -0.10f, ez), Vector3.forward, 0.32f, 0.32f, 0.56f, 0.85f, stoneMid, stoneMid, stoneDark, seed + end * 11);
                AddChippedStoneBlock(b, new Vector3( halfW + 0.10f, -0.10f, ez), Vector3.forward, 0.32f, 0.32f, 0.56f, 0.85f, stoneMid, stoneMid, stoneDark, seed + end * 23);
                SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.30f);
            }

            // 2. Twin arched rough-hewn timber stringers + bolted iron tie-plates.
            SetSurf(b, RealLook.Planks, 0.48f, false, 0.24f);
            const int segs = 8;
            for (int i = 0; i < segs; i++)
            {
                float u0 = i / (float)segs;
                float u1 = (i + 1) / (float)segs;
                float z0 = Mathf.Lerp(-halfL, halfL, u0);
                float z1 = Mathf.Lerp(-halfL, halfL, u1);
                float y0 = Mathf.Sin(u0 * Mathf.PI) * archRise;
                float y1 = Mathf.Sin(u1 * Mathf.PI) * archRise;

                for (int side = -1; side <= 1; side += 2)
                {
                    float sx = side * (halfW - 0.22f);
                    AddOrientedBeam(b, new Vector3(sx, y0 - 0.14f, z0), new Vector3(sx, y1 - 0.14f, z1),
                        0.13f, 0.19f, beamDark, beamMid, Vector3.up);
                }
            }

            // 3. 18 individual uneven-length weathered deck planks with visible gaps!
            const int planks = 18;
            for (int p = 0; p < planks; p++)
            {
                float u = (p + 0.5f) / planks;
                float z = Mathf.Lerp(-halfL + 0.22f, halfL - 0.22f, u);
                float y = Mathf.Sin(u * Mathf.PI) * archRise;
                float lenJitL = SceneryNoise.Range(rng, -0.08f, 0.09f);
                float lenJitR = SceneryNoise.Range(rng, -0.08f, 0.09f);
                float yJit = SceneryNoise.Range(rng, -0.012f, 0.012f);
                Color pc = SceneryNoise.JitterColor(((p + variant) & 1) == 0 ? plankA : plankB, 0.04f, rng);
                SetSurf(b, RealLook.Planks, 0.50f, false, 0.08f + (p % 3 == 0 ? 0.06f : 0f));
                AddAxisBox(b, -halfW + lenJitL, halfW + lenJitR, y + 0.03f + yJit, y + 0.15f + yJit, z - 0.24f, z + 0.24f,
                    beamDark, pc, Palette.Lighter(pc, 0.08f), true);
            }

            // 4. Hewn bark handrail posts, iron collar bolts, double mortised rails & knee braces!
            const int postsPerSide = 5;
            var postTopsL = new Vector3[postsPerSide];
            var postTopsR = new Vector3[postsPerSide];
            for (int k = 0; k < postsPerSide; k++)
            {
                float u = k / (float)(postsPerSide - 1);
                float z = Mathf.Lerp(-halfL + 0.35f, halfL - 0.35f, u);
                float y = Mathf.Sin(u * Mathf.PI) * archRise;
                float pTop = y + 1.28f;

                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * (halfW - 0.08f);
                    SetSurf(b, RealLook.Bark, 0.54f, false, 0.16f);
                    AddWrappedCylinder(b, new Vector3(px, y - 0.24f, z), new Vector3(px, pTop, z), 0.105f, 0.090f, 6, beamDark, beamMid, true, false);
                    SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.22f);
                    AddAxisBox(b, px - 0.11f, px + 0.11f, y - 0.06f, y + 0.04f, z - 0.11f, z + 0.11f, ironDark, ironDark, ironDark);
                }
                postTopsL[k] = new Vector3(-(halfW - 0.08f), pTop - 0.10f, z);
                postTopsR[k] = new Vector3(  halfW - 0.08f,  pTop - 0.10f, z);
            }

            SetSurf(b, RealLook.Planks, 0.48f, false, 0.10f);
            for (int k = 0; k < postsPerSide - 1; k++)
            {
                AddOrientedBeam(b, postTopsL[k], postTopsL[k + 1], 0.062f, 0.072f, beamDark, plankA, Vector3.up);
                AddOrientedBeam(b, postTopsR[k], postTopsR[k + 1], 0.062f, 0.072f, beamDark, plankA, Vector3.up);
                AddOrientedBeam(b, postTopsL[k] - Vector3.up * 0.48f, postTopsL[k + 1] - Vector3.up * 0.48f, 0.045f, 0.050f, beamDark, beamMid, Vector3.up);
                AddOrientedBeam(b, postTopsR[k] - Vector3.up * 0.48f, postTopsR[k + 1] - Vector3.up * 0.48f, 0.045f, 0.050f, beamDark, beamMid, Vector3.up);
                // Diagonal railing brace
                AddOrientedBeam(b, postTopsL[k] - Vector3.up * 0.92f, postTopsL[k + 1] - Vector3.up * 0.14f, 0.032f, 0.034f, beamDark, beamMid, Vector3.up);
                AddOrientedBeam(b, postTopsR[k] - Vector3.up * 0.92f, postTopsR[k + 1] - Vector3.up * 0.14f, 0.032f, 0.034f, beamDark, beamMid, Vector3.up);
            }

            SetSurf(b, 0);
            return b.ToMesh("WoodenFootbridge_" + variant);
        }

        // =====================================================================================
        //  REAL-LOOK SWAMP SET (Croc Creek)
        // =====================================================================================

        static Mesh BuildSwampLogBridgeReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 79400 + variant * 283;
            Color wetDark  = new Color(0.13f, 0.11f, 0.09f);
            Color barkMid  = new Color(0.33f, 0.29f, 0.22f);
            Color cutWood  = new Color(0.52f, 0.43f, 0.30f);
            Color pithDark = new Color(0.30f, 0.22f, 0.14f);
            Color mossMid  = new Color(0.26f, 0.36f, 0.18f);
            Color mossDark = new Color(0.12f, 0.18f, 0.09f);

            float halfLen = variant == 0 ? 3.8f : 4.5f;
            float r0 = variant == 0 ? 0.50f : 0.56f;
            float r1 = r0 * 0.78f;

            Vector3[] spine =
            {
                new Vector3( 0.00f, -0.10f, -halfLen),
                new Vector3( variant == 0 ? 0.12f : -0.14f, 0.28f, -halfLen * 0.42f),
                new Vector3( variant == 0 ? 0.18f : -0.18f, 0.44f,  0.00f),
                new Vector3( variant == 0 ? 0.06f : -0.08f, 0.26f,  halfLen * 0.45f),
                new Vector3(-0.08f, -0.06f,  halfLen)
            };
            float[] rads = { r0 * 1.15f, r0 * 0.96f, (r0 + r1) * 0.50f, r1 * 1.04f, r1 };
            RealPlants.AddBarkLimb(b, spine, rads, segs: 8, RealLook.Bark, barkMid, wetDark, seed,
                rootFlareAmp: 0.22f, baseShade: 0.44f, topShade: 0.36f, tintStrength: 0.56f);

            AddRingedLogEndCap(b, spine[0], (spine[0] - spine[1]).normalized, rads[0] * 0.92f, pithDark, cutWood, wetDark);
            AddRingedLogEndCap(b, spine[4], (spine[4] - spine[3]).normalized, rads[4] * 0.92f, pithDark, cutWood, wetDark);

            // Broken branch snags jutting into the humid mist.
            Vector3 s0 = spine[1];
            RealPlants.AddBarkLimb(b, new[] { s0, s0 + new Vector3(0.45f, 0.32f, 0.14f), s0 + new Vector3(0.92f, 0.54f, 0.26f) },
                new[] { 0.18f, 0.12f, 0.05f }, 5, RealLook.Bark, barkMid, wetDark, seed + 41, 0f, 0.32f, 0.16f);
            Vector3 s1 = spine[3];
            RealPlants.AddBarkLimb(b, new[] { s1, s1 + new Vector3(-0.42f, 0.28f, -0.10f), s1 + new Vector3(-0.82f, 0.46f, -0.22f) },
                new[] { 0.15f, 0.10f, 0.04f }, 5, RealLook.Bark, barkMid, wetDark, seed + 67, 0f, 0.32f, 0.16f);

            // Damp clinging moss pads along top of arched trunk.
            SetSurf(b, RealLook.MossyRock, 0.60f, false, 0.16f);
            for (int m = 0; m < 3; m++)
            {
                Vector3 mp = spine[1 + m] + Vector3.up * (rads[1 + m] * 0.72f);
                AddChippedStoneBlock(b, mp - Vector3.up * 0.08f, Vector3.forward,
                    r0 * 0.62f, 0.19f, 0.66f, 0.72f, mossMid, mossMid, mossDark, seed + 131 + m * 29);
            }

            SetSurf(b, 0);
            return b.ToMesh("SwampLogBridge_" + variant);
        }

        static Mesh BuildHalfSunkLogReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 79100 + variant * 211;
            Color wetDark  = new Color(0.12f, 0.10f, 0.08f);
            Color barkMid  = new Color(0.32f, 0.28f, 0.21f);
            Color cutWood  = new Color(0.48f, 0.40f, 0.28f);
            Color pithDark = new Color(0.26f, 0.19f, 0.12f);
            Color mossMid  = new Color(0.26f, 0.36f, 0.18f);

            float len = 3.8f + variant * 0.55f;
            Vector3[] spine =
            {
                new Vector3(0.00f, -0.58f, -len * 0.50f),
                new Vector3(0.05f,  0.02f, -len * 0.04f),
                new Vector3(0.12f,  0.58f + variant * 0.12f, len * 0.50f)
            };
            RealPlants.AddBarkLimb(b, spine, new[] { 0.46f, 0.39f, 0.31f }, segs: 7, RealLook.Bark, barkMid, wetDark, seed,
                rootFlareAmp: 0.15f, baseShade: 0.46f, topShade: 0.18f, tintStrength: 0.56f);
            AddRingedLogEndCap(b, spine[2], (spine[2] - spine[1]).normalized, 0.30f, pithDark, cutWood, wetDark);

            Vector3 mid = Vector3.Lerp(spine[1], spine[2], 0.45f);
            RealPlants.AddBarkLimb(b, new[] { mid, mid + new Vector3(0.32f, 0.34f, 0.14f), mid + new Vector3(0.62f, 0.58f, 0.28f) },
                new[] { 0.14f, 0.09f, 0.04f }, 5, RealLook.Bark, barkMid, wetDark, seed + 47, 0f, 0.28f, 0.14f);

            SetSurf(b, RealLook.MossyRock, 0.60f, false, 0.18f);
            AddChippedStoneBlock(b, spine[1] + Vector3.up * 0.26f, Vector3.forward, 0.28f, 0.16f, 0.54f, 0.72f, mossMid, mossMid, wetDark, seed + 89);

            SetSurf(b, 0);
            return b.ToMesh("HalfSunkLog_" + variant);
        }

        static Mesh BuildSwampBoardwalkSegmentReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 79700 + variant * 193;
            var rng = new System.Random(seed);

            Color wetPost   = new Color(0.13f, 0.11f, 0.08f);
            Color barkMid   = new Color(0.31f, 0.27f, 0.20f);
            Color woodMid   = new Color(0.36f, 0.31f, 0.23f);
            Color woodSun   = new Color(0.49f, 0.43f, 0.33f);
            Color mossTint  = new Color(0.28f, 0.36f, 0.19f);
            Color ironDark  = new Color(0.20f, 0.16f, 0.13f);
            Color ropeCol   = new Color(0.54f, 0.47f, 0.35f);

            const float halfW = 1.25f;
            const float deckY = 0.68f;

            // 1. 4 slightly leaning waterlogged bark pilings sunk deep (-1.40 m) with dark wet lower halves!
            float[] pZs = { 0.22f, BoardwalkBayLength - 0.22f };
            for (int iz = 0; iz < 2; iz++)
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float px = sx * (halfW - 0.10f);
                    float topY = (sx > 0) ? deckY + 1.06f + SceneryNoise.Range(rng, -0.05f, 0.06f) : deckY + 0.22f + SceneryNoise.Range(rng, -0.04f, 0.05f);
                    float leanX = SceneryNoise.Range(rng, -0.04f, 0.04f);
                    float leanZ = SceneryNoise.Range(rng, -0.03f, 0.03f);
                    SetSurf(b, RealLook.Bark, 0.54f, false, 0.42f);
                    AddWrappedCylinder(b, new Vector3(px, -1.40f, pZs[iz]), new Vector3(px + leanX * 0.4f, 0.20f, pZs[iz] + leanZ * 0.4f),
                        0.135f, 0.120f, 6, wetPost, wetPost, false, false);
                    SetSurf(b, RealLook.Bark, 0.54f, false, 0.16f);
                    AddWrappedCylinder(b, new Vector3(px + leanX * 0.4f, 0.20f, pZs[iz] + leanZ * 0.4f), new Vector3(px + leanX, topY, pZs[iz] + leanZ),
                        0.120f, 0.102f, 6, barkMid, woodSun, true, false);
                }
                // Cross-brace plank bolted between left & right pilings under deck
                SetSurf(b, RealLook.Planks, 0.50f, false, 0.34f);
                AddOrientedBeam(b, new Vector3(-(halfW - 0.10f), 0.05f, pZs[iz]), new Vector3(halfW - 0.10f, deckY - 0.16f, pZs[iz]),
                    0.042f, 0.072f, wetPost, woodMid, Vector3.forward);
            }

            // 2. Twin longitudinal stringer beams under deck.
            SetSurf(b, RealLook.Planks, 0.50f, false, 0.32f);
            AddAxisBox(b, -halfW + 0.06f, -halfW + 0.22f, deckY - 0.19f, deckY, 0f, BoardwalkBayLength, wetPost, woodMid, woodMid, true);
            AddAxisBox(b,  halfW - 0.22f,  halfW - 0.06f, deckY - 0.19f, deckY, 0f, BoardwalkBayLength, wetPost, woodMid, woodMid, true);

            // 3. 10 individual weathered planks with real gaps, varied overhanging ends & slight mid-span sag!
            const int planks = 10;
            float step = BoardwalkBayLength / planks;
            for (int i = 0; i < planks; i++)
            {
                float u = (i + 0.5f) / planks;
                float pz = u * BoardwalkBayLength;
                float sag = Mathf.Sin(u * Mathf.PI) * 0.035f;
                float jy = SceneryNoise.Range(rng, -0.016f, 0.016f) - sag;
                float endL = -halfW + SceneryNoise.Range(rng, -0.09f, 0.07f);
                float endR =  halfW + SceneryNoise.Range(rng, -0.07f, 0.09f);
                bool mossy = ((i + variant) % 4 == 0);
                Color topC = mossy ? Color.Lerp(woodSun, mossTint, 0.42f) : SceneryNoise.JitterColor((i & 1) == 0 ? woodSun : woodMid, 0.04f, rng);
                SetSurf(b, RealLook.Planks, 0.50f, false, mossy ? 0.18f : 0.10f);
                AddAxisBox(b, endL, endR, deckY + jy, deckY + 0.082f + jy, pz - step * 0.41f, pz + step * 0.41f,
                    wetPost, woodMid, topC, true);
            }

            // 4. Slightly sagging weathered handrail on +X + rusted bolt plates + sagging rope lower line!
            float rx = halfW - 0.10f;
            SetSurf(b, RealLook.Planks, 0.48f, false, 0.12f);
            Vector3 h0 = new Vector3(rx, deckY + 0.98f, -0.04f);
            Vector3 hM = new Vector3(rx, deckY + 0.92f, BoardwalkBayLength * 0.5f);
            Vector3 h1 = new Vector3(rx, deckY + 0.96f, BoardwalkBayLength + 0.04f);
            AddOrientedBeam(b, h0, hM, 0.048f, 0.062f, wetPost, woodSun, Vector3.up);
            AddOrientedBeam(b, hM, h1, 0.048f, 0.062f, wetPost, woodSun, Vector3.up);

            // Lower sagging hemp mooring rope between the +X posts
            SetSurf(b, RealLook.Linen, 0.52f, false, 0.18f);
            Vector3 r0 = new Vector3(rx + 0.02f, deckY + 0.52f, 0.22f);
            Vector3 rM = new Vector3(rx + 0.04f, deckY + 0.36f, BoardwalkBayLength * 0.5f);
            Vector3 r1 = new Vector3(rx + 0.02f, deckY + 0.52f, BoardwalkBayLength - 0.22f);
            AddOrientedBeam(b, r0, rM, 0.022f, 0.022f, wetPost, ropeCol, Vector3.up);
            AddOrientedBeam(b, rM, r1, 0.022f, 0.022f, wetPost, ropeCol, Vector3.up);

            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.24f);
            for (int iz = 0; iz < 2; iz++)
                AddAxisBox(b, rx - 0.08f, rx + 0.11f, deckY + 0.90f, deckY + 1.02f, pZs[iz] - 0.06f, pZs[iz] + 0.06f, ironDark, ironDark, ironDark);

            SetSurf(b, 0);
            return b.ToMesh("SwampBoardwalk_" + variant);
        }

        static Mesh BuildStiltShackReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 80500 + variant * 211;
            var rng = new System.Random(seed);

            Color pilingWet = new Color(0.12f, 0.10f, 0.08f);
            Color woodDark  = new Color(0.22f, 0.18f, 0.13f);
            Color woodMid   = variant == 0 ? new Color(0.39f, 0.34f, 0.26f) : new Color(0.35f, 0.31f, 0.24f);
            Color woodSun   = new Color(0.52f, 0.46f, 0.36f);
            Color tinGalv   = new Color(0.45f, 0.47f, 0.44f);
            Color tinDark   = new Color(0.26f, 0.28f, 0.25f);
            Color rustMain  = new Color(0.52f, 0.28f, 0.16f);
            Color rustDark  = new Color(0.28f, 0.15f, 0.09f);
            Color winWarm   = new Color(0.76f, 0.56f, 0.26f);
            Color winDark   = new Color(0.24f, 0.18f, 0.10f);
            Color ironDark  = new Color(0.16f, 0.15f, 0.14f);

            const float deckY = 1.85f;
            float hw = variant == 0 ? 3.4f : 3.0f;
            float hd = variant == 0 ? 3.6f : 3.2f;
            float frontWallZ = hd - 0.35f;

            // 1. 6 heavy waterlogged bark pilings sunk deep (-1.60 m) with dark wet lower section & bolted cross-braces!
            float[] pxArr = { -hw + 0.35f, 0f, hw - 0.35f };
            float[] pzArr = { -hd + 0.35f, hd + 1.15f };
            for (int ix = 0; ix < pxArr.Length; ix++)
            {
                for (int iz = 0; iz < pzArr.Length; iz++)
                {
                    SetSurf(b, RealLook.Bark, 0.54f, false, 0.46f);
                    AddWrappedCylinder(b, new Vector3(pxArr[ix], -1.60f, pzArr[iz]),
                        new Vector3(pxArr[ix], 0.35f, pzArr[iz]), 0.19f, 0.165f, 6, pilingWet, pilingWet, false, false);
                    SetSurf(b, RealLook.Bark, 0.54f, false, 0.22f);
                    AddWrappedCylinder(b, new Vector3(pxArr[ix], 0.35f, pzArr[iz]),
                        new Vector3(pxArr[ix], deckY + 0.05f, pzArr[iz]), 0.165f, 0.145f, 6, woodDark, woodMid, false, false);
                }
            }

            SetSurf(b, RealLook.Planks, 0.48f, false, 0.30f);
            AddOrientedBeam(b, new Vector3(-hw + 0.35f, 0.12f, hd + 1.15f), new Vector3(0f, deckY - 0.14f, hd + 1.15f), 0.062f, 0.072f, pilingWet, woodMid, Vector3.forward);
            AddOrientedBeam(b, new Vector3( hw - 0.35f, 0.12f, hd + 1.15f), new Vector3(0f, deckY - 0.14f, hd + 1.15f), 0.062f, 0.072f, pilingWet, woodMid, Vector3.forward);
            AddOrientedBeam(b, new Vector3(-hw + 0.35f, 0.20f, -hd + 0.35f), new Vector3(-hw + 0.35f, deckY - 0.16f, hd + 1.15f), 0.055f, 0.065f, pilingWet, woodDark, Vector3.right);
            AddOrientedBeam(b, new Vector3( hw - 0.35f, 0.20f, -hd + 0.35f), new Vector3( hw - 0.35f, deckY - 0.16f, hd + 1.15f), 0.055f, 0.065f, pilingWet, woodDark, Vector3.right);

            // 2. Individual-plank bayou deck & porch dock extending forward (+Z) + water steps & mooring cleats!
            SetSurf(b, RealLook.Planks, 0.50f, false, 0.26f);
            AddAxisBox(b, -hw, hw, deckY - 0.20f, deckY - 0.02f, -hd, hd + 1.45f, pilingWet, woodDark, woodDark, true);
            const int deckPlanks = 14;
            float dStep = (hd * 2f + 1.70f) / deckPlanks;
            for (int p = 0; p < deckPlanks; p++)
            {
                float pz = -hd - 0.12f + (p + 0.5f) * dStep;
                float xL = -hw - 0.14f + SceneryNoise.Range(rng, -0.08f, 0.06f);
                float xR =  hw + 0.14f + SceneryNoise.Range(rng, -0.06f, 0.08f);
                SetSurf(b, RealLook.Planks, 0.50f, false, 0.12f + (p % 3 == 0 ? 0.08f : 0f));
                AddAxisBox(b, xL, xR, deckY - 0.02f, deckY + 0.08f, pz - dStep * 0.42f, pz + dStep * 0.42f,
                    pilingWet, woodMid, SceneryNoise.JitterColor(woodSun, 0.04f, rng), true);
            }

            // Porch timber posts, crooked side railings & wet plank steps down into the brown swamp water!
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float px = sx * (hw - 0.15f);
                SetSurf(b, RealLook.Bark, 0.52f, false, 0.18f);
                AddWrappedCylinder(b, new Vector3(px, deckY, hd + 1.30f), new Vector3(px + sx * 0.04f, deckY + 2.86f, hd + 1.30f),
                    0.10f, 0.088f, 6, woodDark, woodMid, false, false);
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.14f);
                AddOrientedBeam(b, new Vector3(px, deckY + 0.96f, frontWallZ), new Vector3(px, deckY + 0.92f, hd + 1.30f), 0.050f, 0.055f, woodDark, woodSun, Vector3.up);
                AddOrientedBeam(b, new Vector3(px, deckY + 0.50f, frontWallZ), new Vector3(px, deckY + 0.48f, hd + 1.30f), 0.040f, 0.045f, woodDark, woodMid, Vector3.up);
            }
            // Two beams from the deck down into the water carry the steps.
            SetSurf(b, RealLook.Planks, 0.50f, false, 0.26f);
            for (int sx = -1; sx <= 1; sx += 2)
                AddOrientedBeam(b, new Vector3(sx * 0.62f, deckY - 0.25f - 0.13f + 0.55f * 0.44f, hd + 1.65f - 0.55f * 0.38f),
                    new Vector3(sx * 0.62f, deckY - 0.25f - 0.13f - 4.6f * 0.44f, hd + 1.65f + 4.6f * 0.38f), 0.045f, 0.085f, pilingWet, woodDark, Vector3.up);
            for (int s = 0; s < 4; s++)
            {
                float sy = deckY - 0.25f - s * 0.44f;
                float sz = hd + 1.65f + s * 0.38f;
                SetSurf(b, RealLook.Planks, 0.50f, false, 0.16f + s * 0.08f);
                AddAxisBox(b, -0.78f, 0.78f, sy - 0.06f, sy + 0.045f, sz - 0.15f, sz + 0.15f, pilingWet, woodMid, woodSun, true);
            }

            // 3. Patchwork Corrugated rusty tin & weathered Planks shack walls!
            float cabTop = deckY + 2.95f;
            float peakH = cabTop + 2.15f;
            SetSurf(b, RealLook.Corrugated, 0.54f, turn: true, shade: 0.12f);
            AddAxisBox(b, -hw + 0.20f, hw - 0.20f, deckY + 0.06f, cabTop, -frontWallZ, frontWallZ, tinDark, tinGalv, rustMain);

            // Overlapping bolted rusty sheet-metal patches & vertical weathered timber battens on walls!
            SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.10f);
            AddAxisBox(b, -hw + 0.14f, -0.75f, deckY + 0.12f, deckY + 2.68f, frontWallZ - 0.02f, frontWallZ + 0.06f, rustDark, rustMain, rustMain);
            AddAxisBox(b, -hw + 0.12f, -hw + 0.22f, deckY + 0.20f, cabTop - 0.25f, -frontWallZ + 0.5f, 0.35f, rustDark, rustMain, rustMain);
            SetSurf(b, RealLook.Planks, 0.48f, turn: true, shade: 0.14f);
            AddAxisBox(b, hw - 0.22f, hw - 0.12f, deckY + 0.10f, cabTop - 0.15f, -0.25f, frontWallZ - 0.35f, woodDark, woodMid, woodSun);
            // Corner timber trim posts
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddAxisBox(b, sx * (hw - 0.20f) - 0.08f, sx * (hw - 0.20f) + 0.08f, deckY + 0.06f, cabTop + 0.04f,
                        sz * frontWallZ - 0.08f, sz * frontWallZ + 0.08f, woodDark, woodMid, woodSun);

            // 4. Sagging rusty Corrugated tin gable roof extending over front porch + crooked rusted stovepipe chimney!
            AddSaggingGableRoof(b, hw - 0.20f, frontWallZ, cabTop, peakH,
                overhangX: 0.72f, overhangZFront: 1.85f, overhangZBack: 0.68f,
                sagAmp: 0.13f, spans: 4,
                RealLook.Planks, 0.48f, true, woodMid, woodDark,
                RealLook.Corrugated, 0.54f, tinDark, tinGalv, rustMain,
                RealLook.Planks, woodDark, woodMid,
                RealLook.RustMetal, rustMain, patchSurf: RealLook.RustMetal, seed: seed);

            // Rusted stovepipe chimney with rain cap poking out of +X roof slope
            SetSurf(b, RealLook.RustMetal, 0.56f, false, 0.22f);
            AddWrappedCylinder(b, new Vector3(hw * 0.46f, cabTop + 0.45f, -0.65f), new Vector3(hw * 0.50f, peakH + 1.15f, -0.60f),
                0.15f, 0.14f, 7, ironDark, rustMain, true, false);
            AddWrappedCylinder(b, new Vector3(hw * 0.50f, peakH + 1.24f, -0.60f), new Vector3(hw * 0.50f, peakH + 1.40f, -0.60f),
                0.28f, 0.05f, 7, ironDark, rustDark, true, true);

            // 5. Framed weathered plank door with iron strap hinges, framed shuttered window (shutter ajar!), barrel & rope!
            SetSurf(b, RealLook.Planks, 0.46f, turn: true, shade: 0.16f);
            AddAxisBox(b, -0.72f,  0.72f, deckY + 0.08f, deckY + 2.34f, frontWallZ - 0.01f, frontWallZ + 0.13f, pilingWet, woodDark, woodMid);
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.24f);
            AddAxisBox(b, -0.62f, -0.14f, deckY + 0.55f, deckY + 0.65f, frontWallZ + 0.12f, frontWallZ + 0.17f, ironDark, rustMain, rustMain);
            AddAxisBox(b, -0.62f, -0.14f, deckY + 1.78f, deckY + 1.88f, frontWallZ + 0.12f, frontWallZ + 0.17f, ironDark, rustMain, rustMain);

            AddFramedWindowZ(b, 1.70f, deckY + 1.05f, deckY + 2.05f, frontWallZ + 0.02f, 0.60f, 2, 2,
                RealLook.Planks, woodDark, woodSun, RealLook.Planks, woodMid, winDark, winWarm);
            // Wooden storm shutter propped ajar above window
            SetSurf(b, RealLook.Planks, 0.48f, false, 0.16f);
            AddOrientedBeam(b, new Vector3(1.70f, deckY + 2.08f, frontWallZ + 0.08f), new Vector3(1.70f, deckY + 1.78f, frontWallZ + 0.88f),
                0.62f, 0.04f, woodDark, woodMid, Vector3.up);

            // Iron-hooped wooden porch barrel + coiled hemp rope
            Vector3 barBot = new Vector3(-hw + 0.88f, deckY + 0.08f, hd + 0.52f);
            SetSurf(b, RealLook.Planks, 0.48f, turn: true, shade: 0.16f);
            AddWrappedCylinder(b, barBot, barBot + Vector3.up * 0.46f, 0.30f, 0.36f, 8, woodDark, woodMid, false, false);
            AddWrappedCylinder(b, barBot + Vector3.up * 0.46f, barBot + Vector3.up * 0.94f, 0.36f, 0.30f, 8, woodMid, woodSun, true, false);
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.22f);
            AddWrappedCylinder(b, barBot + Vector3.up * 0.18f, barBot + Vector3.up * 0.24f, 0.34f, 0.35f, 8, ironDark, rustMain, false, false);
            AddWrappedCylinder(b, barBot + Vector3.up * 0.70f, barBot + Vector3.up * 0.76f, 0.35f, 0.34f, 8, ironDark, rustMain, false, false);

            SetSurf(b, 0);
            return b.ToMesh("StiltShack_" + variant);
        }

        static Mesh BuildDeadSnagReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 80100 + variant * 317;
            var rng = new System.Random(seed);

            Color wetDark  = new Color(0.14f, 0.12f, 0.10f);
            Color snagPale = new Color(0.58f, 0.55f, 0.48f);
            Color mossTint = new Color(0.84f, 0.89f, 0.74f);
            Color twigTint = new Color(0.76f, 0.72f, 0.64f);

            float h = SceneryNoise.Range(rng, 6.2f, 8.8f);
            var spine = new Vector3[5];
            var rads  = new float[5];
            for (int i = 0; i < 5; i++)
            {
                float u = i / 4f;
                spine[i] = new Vector3(
                    Mathf.Sin(u * 2.6f + variant) * 0.68f * u,
                    Mathf.Lerp(-1.15f, h, u),
                    Mathf.Cos(u * 2.2f) * 0.54f * u);
                float buttress = i == 0 ? 1.92f : (i == 1 ? 1.28f : 1.0f);
                rads[i] = Mathf.Lerp(0.38f, 0.055f, Mathf.Pow(u, 0.78f)) * buttress;
            }
            RealPlants.AddBarkLimb(b, spine, rads, segs: 6, RealLook.Bark, snagPale, wetDark, seed,
                rootFlareAmp: 0.24f, baseShade: 0.44f, topShade: 0.12f, tintStrength: 0.45f);

            Vector3 crownCenter = new Vector3(0f, h * 0.72f, 0f);
            for (int k = 0; k < 3; k++)
            {
                Vector3 p0 = spine[2 + (k % 2)];
                float a = k * 2.10f + variant * 1.1f;
                Vector3 dir = new Vector3(Mathf.Cos(a), SceneryNoise.Range(rng, 0.22f, 0.78f), Mathf.Sin(a)).normalized;
                float len = SceneryNoise.Range(rng, 2.0f, 3.2f);
                Vector3 p1 = p0 + dir * (len * 0.52f);
                Vector3 p2 = p1 + (dir + new Vector3(0.24f, 0.34f, -0.20f)).normalized * (len * 0.52f);
                RealPlants.AddBarkLimb(b, new[] { p0, p1, p2 }, new[] { 0.16f, 0.09f, 0.025f }, 4,
                    RealLook.Bark, snagPale, wetDark, seed + 100 + k * 41, 0f, 0.20f, 0.08f, 0.45f);

                // Skeletal dead twigs & wispy hanging Spanish moss via real alpha-cut leaf cards (submesh 1)!
                Vector3 perp = Vector3.Cross(Vector3.up, dir);
                if (perp.sqrMagnitude < 1e-4f) perp = Vector3.right; else perp.Normalize();
                b.AddLeafCard(p1, (p2 - p1).normalized * 1.25f, perp * 0.95f, RealPlants.CardBareTwigs,
                    twigTint, crownCenter, 0.02f, 0.16f, shade: 0.14f, bend: 0);
                float mLen = SceneryNoise.Range(rng, 2.0f, 3.2f);
                b.AddLeafCard(p1 - Vector3.up * 0.06f, -Vector3.up * mLen, perp * 0.72f,
                    (k & 1) == 0 ? RealPlants.CardBareTwigs : RealPlants.CardFeatherLeaves,
                    mossTint, crownCenter, 0.06f, 0.72f, shade: 0.22f, bend: 1);
            }

            SetSurf(b, 0);
            return b.ToMesh("DeadSnag_" + variant);
        }

        static Mesh BuildLilyPadClusterReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 81100 + variant * 179;
            var rng = new System.Random(seed);

            Color padDark  = new Color(0.15f, 0.28f, 0.12f);
            Color padMid   = new Color(0.24f, 0.39f, 0.17f);
            Color padRim   = new Color(0.32f, 0.43f, 0.19f);
            Color petalOut = variant == 1 ? new Color(0.86f, 0.68f, 0.74f) : new Color(0.91f, 0.89f, 0.80f);
            Color petalIn  = new Color(0.95f, 0.93f, 0.86f);
            Color stamen   = new Color(0.86f, 0.68f, 0.20f);

            int padCount = 4 + (variant % 2);
            for (int p = 0; p < padCount; p++)
            {
                float a = p * 1.95f + variant;
                float dist = p == 0 ? 0f : SceneryNoise.Range(rng, 0.75f, 1.65f);
                float r = p == 0 ? SceneryNoise.Range(rng, 0.52f, 0.68f) : SceneryNoise.Range(rng, 0.34f, 0.54f);
                Vector3 c = new Vector3(Mathf.Cos(a) * dist, 0.032f + p * 0.004f, Mathf.Sin(a) * dist);
                float notchStart = SceneryNoise.Range(rng, 0f, 6.28f);

                // Slightly cupped organic floating lily pad with raised outer rim lip!
                SetSurf(b, RealLook.Grass, 0.24f, false, 0.12f);
                const int wedges = 8;
                float arcSpan = Mathf.PI * 1.85f;
                for (int w = 0; w < wedges; w++)
                {
                    float a0 = notchStart + (w / (float)wedges) * arcSpan;
                    float a1 = notchStart + ((w + 1) / (float)wedges) * arcSpan;
                    float wob0 = 0.94f + 0.12f * SceneryNoise.Hash(p * 17 + w, seed, 5);
                    float wob1 = 0.94f + 0.12f * SceneryNoise.Hash(p * 17 + w + 1, seed, 5);
                    Vector3 m0 = c + new Vector3(Mathf.Cos(a0) * r * 0.78f * wob0, 0.004f, Mathf.Sin(a0) * r * 0.78f * wob0);
                    Vector3 m1 = c + new Vector3(Mathf.Cos(a1) * r * 0.78f * wob1, 0.004f, Mathf.Sin(a1) * r * 0.78f * wob1);
                    Vector3 o0 = c + new Vector3(Mathf.Cos(a0) * r * wob0, 0.026f, Mathf.Sin(a0) * r * wob0);
                    Vector3 o1 = c + new Vector3(Mathf.Cos(a1) * r * wob1, 0.026f, Mathf.Sin(a1) * r * wob1);
                    b.AddFlatTriangle(c, m1, m0, padDark, padMid, padMid, normalUpBias: 0.75f);
                    b.AddFlatQuad(m0, m1, o1, o0, padMid, padMid, padRim, padRim, normalUpBias: 0.65f);
                }

                // Multi-petal water-lily bloom (delicate angled petals around golden stamen core).
                if (p == 0 || (variant == 2 && p == 2))
                {
                    SetSurf(b, RealLook.Linen, 0.18f, false, 0.06f);
                    Vector3 fBase = c + Vector3.up * 0.03f;
                    for (int pet = 0; pet < 6; pet++)
                    {
                        float pa = (pet / 6f) * (Mathf.PI * 2f) + p;
                        Vector3 d = new Vector3(Mathf.Cos(pa), 0f, Mathf.Sin(pa));
                        Vector3 s = new Vector3(-d.z, 0f, d.x) * 0.065f;
                        Vector3 tip = fBase + d * 0.21f + Vector3.up * 0.095f;
                        b.AddFlatTriangle(fBase - s, tip, fBase + s, petalOut, petalIn, petalOut, normalUpBias: 0.55f);
                        b.AddFlatTriangle(fBase + s, tip, fBase - s, petalOut, petalIn, petalOut, normalUpBias: 0.55f);
                    }
                    Vector3 coreTop = fBase + Vector3.up * 0.085f;
                    for (int k = 0; k < 4; k++)
                    {
                        float ka0 = (k / 4f) * (Mathf.PI * 2f);
                        float ka1 = ((k + 1) / 4f) * (Mathf.PI * 2f);
                        b.AddFlatTriangle(coreTop,
                            fBase + new Vector3(Mathf.Cos(ka1) * 0.06f, 0.02f, Mathf.Sin(ka1) * 0.06f),
                            fBase + new Vector3(Mathf.Cos(ka0) * 0.06f, 0.02f, Mathf.Sin(ka0) * 0.06f),
                            stamen, stamen, stamen, normalUpBias: 0.7f);
                    }
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("LilyPadCluster_" + variant);
        }

        // =====================================================================================
        //  REAL-LOOK SUNNYMEADOW SET (English country lane in May)
        // =====================================================================================

        static Mesh BuildStoneCottageReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 82100 + variant * 251;

            Color mossBase   = new Color(0.32f, 0.35f, 0.26f);
            Color stoneWarm  = variant == 0 ? new Color(0.70f, 0.65f, 0.55f) : new Color(0.66f, 0.63f, 0.57f);
            Color stoneAlt   = new Color(0.58f, 0.54f, 0.46f);
            Color quoinPale  = new Color(0.78f, 0.74f, 0.65f);
            Color brickStack = new Color(0.62f, 0.34f, 0.24f);
            Color brickDark  = new Color(0.38f, 0.20f, 0.14f);
            Color tileDark   = new Color(0.32f, 0.22f, 0.17f);
            Color tileMid    = variant == 0 ? new Color(0.54f, 0.33f, 0.23f) : new Color(0.42f, 0.36f, 0.33f);
            Color tileSun    = variant == 0 ? new Color(0.66f, 0.42f, 0.28f) : new Color(0.52f, 0.46f, 0.41f);
            Color oakDoor    = new Color(0.35f, 0.24f, 0.15f);
            Color oakDark    = new Color(0.20f, 0.13f, 0.08f);
            Color frameCream = new Color(0.84f, 0.81f, 0.74f);
            Color shutterCol = variant == 0 ? new Color(0.24f, 0.38f, 0.28f) : new Color(0.28f, 0.39f, 0.46f);
            Color glassBot   = new Color(0.11f, 0.13f, 0.15f);
            Color glassTop   = new Color(0.26f, 0.30f, 0.33f);
            Color ironDark   = new Color(0.16f, 0.15f, 0.14f);

            float w = variant == 0 ? 9.0f : 9.4f;
            float d = variant == 0 ? 7.2f : 7.4f;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            float wallH = 3.75f;
            float peakH = 7.35f;

            // 1. Mossy rough fieldstone foundation plinth sunk -0.60 m.
            SetSurf(b, RealLook.MossyRock, 0.58f, false, 0.30f);
            AddAxisBox(b, -hw - 0.18f, hw + 0.18f, -0.60f, 0.66f, -hd - 0.18f, hd + 0.18f,
                Palette.Darker(mossBase, 0.35f), mossBase, stoneAlt);

            // 2. Coursed Cotswold/English fieldstone farmhouse walls + dressed projecting corner quoins!
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.10f);
            AddAxisBox(b, -hw, hw, 0.62f, wallH, -hd, hd, stoneAlt, stoneWarm, Palette.Lighter(stoneWarm, 0.06f));

            SetSurf(b, RealLook.PaleBrick, 0.48f, false, 0.08f);
            const int quoinCount = 6;
            float qH = (wallH - 0.65f) / quoinCount;
            for (int q = 0; q < quoinCount; q++)
            {
                float qy0 = 0.65f + q * qH;
                float qy1 = qy0 + qH - 0.03f;
                float lenX = (q & 1) == 0 ? 0.42f : 0.24f;
                float lenZ = (q & 1) == 0 ? 0.24f : 0.42f;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        float x0 = sx < 0 ? -hw - 0.05f : hw - lenX;
                        float x1 = sx < 0 ? -hw + lenX : hw + 0.05f;
                        float z0 = sz < 0 ? -hd - 0.05f : hd - lenZ;
                        float z1 = sz < 0 ? -hd + lenZ : hd + 0.05f;
                        AddAxisBox(b, x0, x1, qy0, qy1, z0, z1, stoneAlt, quoinPale, quoinPale);
                    }
                }
            }

            // 3. Sagging RoofTile clay-tiled roof with exposed timber rafter tails, stone gables & terracotta ridge tiles!
            AddSaggingGableRoof(b, hw, hd, wallH, peakH,
                overhangX: 0.72f, overhangZFront: 0.64f, overhangZBack: 0.60f,
                sagAmp: 0.13f, spans: 5,
                RealLook.StoneBlock, 0.56f, false, stoneWarm, stoneAlt,
                RealLook.RoofTile, 0.55f, tileDark, tileMid, tileSun,
                RealLook.Planks, oakDark, oakDoor,
                RealLook.RedBrick, brickStack, patchSurf: 0, seed: seed);

            // 4. Tall stone-and-red-brick English farmhouse chimney stack on -X gable with corbelled crown & twin clay pots!
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.20f);
            AddAxisBox(b, -hw - 0.82f, -hw + 0.42f, -0.50f, wallH + 1.20f, -0.88f, 0.88f, mossBase, stoneAlt, stoneWarm);
            SetSurf(b, RealLook.RedBrick, 0.52f, false, 0.12f);
            AddAxisBox(b, -hw - 0.68f, -hw + 0.28f, wallH + 1.18f, peakH + 0.88f, -0.72f, 0.72f, brickDark, brickStack, brickStack);
            AddAxisBox(b, -hw - 0.78f, -hw + 0.38f, peakH + 0.84f, peakH + 1.08f, -0.82f, 0.82f, brickDark, brickStack, Palette.Lighter(brickStack, 0.10f), true);
            for (int p = -1; p <= 1; p += 2)
            {
                AddWrappedCylinder(b, new Vector3(-hw - 0.20f, peakH + 1.06f, p * 0.28f),
                    new Vector3(-hw - 0.20f, peakH + 1.66f, p * 0.28f), 0.18f, 0.14f, 7, brickDark, brickStack, true, false);
                AddWrappedCylinder(b, new Vector3(-hw - 0.20f, peakH + 1.56f, p * 0.28f),
                    new Vector3(-hw - 0.20f, peakH + 1.68f, p * 0.28f), 0.17f, 0.17f, 7, brickDark, brickStack, true, true);
            }

            // 5. Recessed oak plank farmhouse door (+Z) with stone lintel, iron hinges, doorstep & tiled entrance porch hood!
            SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.22f);
            AddAxisBox(b, -1.12f, 1.12f, 0.04f, 0.50f, hd + 0.04f, hd + 0.92f, mossBase, stoneAlt, stoneWarm);
            AddAxisBox(b, -0.96f, -0.76f, 0.50f, 2.86f, hd - 0.02f, hd + 0.16f, stoneAlt, quoinPale, quoinPale);
            AddAxisBox(b,  0.76f,  0.96f, 0.50f, 2.86f, hd - 0.02f, hd + 0.16f, stoneAlt, quoinPale, quoinPale);
            AddAxisBox(b, -1.04f,  1.04f, 2.80f, 3.02f, hd - 0.02f, hd + 0.19f, stoneAlt, quoinPale, quoinPale, true);
            for (int j = 0; j < 4; j++)
            {
                float bx0 = Mathf.Lerp(-0.76f, 0.76f, j / 4f) + 0.012f;
                float bx1 = Mathf.Lerp(-0.76f, 0.76f, (j + 1) / 4f) - 0.012f;
                SetSurf(b, RealLook.Planks, 0.46f, turn: true, shade: 0.16f + (j & 1) * 0.05f);
                AddAxisBox(b, bx0, bx1, 0.52f, 2.80f, hd + 0.02f, hd + 0.13f, oakDark, oakDoor, oakDoor);
            }
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.24f);
            AddAxisBox(b, -0.72f, -0.16f, 1.00f, 1.09f, hd + 0.13f, hd + 0.17f, ironDark, ironDark, ironDark);
            AddAxisBox(b, -0.72f, -0.16f, 2.26f, 2.35f, hd + 0.13f, hd + 0.17f, ironDark, ironDark, ironDark);
            // Tiled entrance hood on angled oak brackets
            SetSurf(b, RealLook.Planks, 0.45f, false, 0.28f);
            for (int sx = -1; sx <= 1; sx += 2)
                AddOrientedBeam(b, new Vector3(sx * 0.96f, 2.38f, hd + 0.04f), new Vector3(sx * 0.96f, 2.98f, hd + 0.92f), 0.06f, 0.06f, oakDark, oakDoor, Vector3.right);
            SetSurf(b, RealLook.RoofTile, 0.55f, false, 0.08f);
            Vector3 h0 = new Vector3(-1.26f, 3.44f, hd - 0.04f);
            Vector3 h1 = new Vector3( 1.26f, 3.44f, hd - 0.04f);
            Vector3 h2 = new Vector3(-1.26f, 2.92f, hd + 1.18f);
            Vector3 h3 = new Vector3( 1.26f, 2.92f, hd + 1.18f);
            b.AddFlatQuad(h0, h2, h3, h1, tileSun, tileDark, tileDark, tileSun);
            SetSurf(b, RealLook.Planks, 0.42f, false, 0.36f);
            b.AddFlatQuad(h1 - Vector3.up * 0.11f, h3 - Vector3.up * 0.11f, h2 - Vector3.up * 0.11f, h0 - Vector3.up * 0.11f, oakDark, oakDark, oakDark, oakDark);

            // 6. Small 6-pane English casement windows with stone sills, painted shutters & gable attic window!
            for (int side = -1; side <= 1; side += 2)
            {
                float cx = side * 2.55f;
                AddFramedWindowZ(b, cx, 1.54f, 2.74f, hd, 0.68f, 3, 2,
                    RealLook.Planks, oakDark, frameCream, RealLook.StoneBlock, quoinPale, glassBot, glassTop);
                SetSurf(b, RealLook.Planks, 0.34f, turn: true, shade: 0.14f);
                AddAxisBox(b, cx - 1.06f, cx - 0.74f, 1.54f, 2.74f, hd, hd + 0.14f, Palette.Darker(shutterCol, 0.32f), shutterCol, shutterCol);
                AddAxisBox(b, cx + 0.74f, cx + 1.06f, 1.54f, 2.74f, hd, hd + 0.14f, Palette.Darker(shutterCol, 0.32f), shutterCol, shutterCol);
                // Timber window box
                SetSurf(b, RealLook.Planks, 0.46f, false, 0.18f);
                AddAxisBox(b, cx - 0.74f, cx + 0.74f, 1.24f, 1.48f, hd + 0.02f, hd + 0.34f, oakDark, oakDoor, new Color(0.22f, 0.34f, 0.16f), true);
            }
            // Small 4-pane attic window in upper front gable
            AddFramedWindowZ(b, 0f, 4.35f, 5.45f, hd, 0.56f, 2, 2,
                RealLook.Planks, oakDark, frameCream, RealLook.StoneBlock, quoinPale, glassBot, glassTop);
            // Side 4-pane window on +X flank (variant 0) or stone-and-RoofTile garden annex (variant 1)
            if (variant == 0)
            {
                AddFramedWindowX(b, hw, 1, 0f, 1.58f, 2.72f, 0.64f, RealLook.Planks, oakDark, frameCream, glassBot);
            }
            else
            {
                SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.16f);
                AddAxisBox(b, hw - 0.10f, hw + 2.85f, -0.45f, 2.72f, -2.20f, 2.20f, mossBase, stoneAlt, stoneWarm);
                SetSurf(b, RealLook.RoofTile, 0.55f, false, 0.08f);
                Vector3 a0 = new Vector3(hw - 0.10f, 3.68f, -2.55f);
                Vector3 a1 = new Vector3(hw - 0.10f, 3.68f,  2.55f);
                Vector3 b0 = new Vector3(hw + 3.28f, 2.58f, -2.55f);
                Vector3 b1 = new Vector3(hw + 3.28f, 2.58f,  2.55f);
                b.AddFlatQuad(a0, a1, b1, b0, tileSun, tileSun, tileDark, tileDark);
                SetSurf(b, RealLook.Planks, 0.42f, false, 0.36f);
                b.AddFlatQuad(a0 - Vector3.up * 0.11f, b0 - Vector3.up * 0.11f, b1 - Vector3.up * 0.11f, a1 - Vector3.up * 0.11f, oakDark, oakDark, oakDark, oakDark);
                SetSurf(b, RealLook.StoneBlock, 0.56f, false, 0.14f);
                b.AddFlatTriangle(new Vector3(hw + 2.85f, 2.72f,  2.20f), new Vector3(hw - 0.10f, 3.65f,  2.20f), new Vector3(hw - 0.10f, 2.72f,  2.20f), stoneAlt, stoneWarm, stoneAlt);
                b.AddFlatTriangle(new Vector3(hw - 0.10f, 2.72f, -2.20f), new Vector3(hw - 0.10f, 3.65f, -2.20f), new Vector3(hw + 2.85f, 2.72f, -2.20f), stoneAlt, stoneWarm, stoneAlt);
            }

            SetSurf(b, 0);
            return b.ToMesh("StoneCottage_" + variant);
        }

        static Mesh BuildStoneWallSegmentReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 82400 + variant * 197;
            var rng = new System.Random(seed);

            Color[] stones =
            {
                new Color(0.64f, 0.61f, 0.53f),
                new Color(0.56f, 0.54f, 0.48f),
                new Color(0.69f, 0.64f, 0.55f),
                new Color(0.51f, 0.50f, 0.44f)
            };
            Color mossCap = new Color(0.42f, 0.48f, 0.30f);
            Color baseAO  = new Color(0.24f, 0.27f, 0.19f);

            // 3 staggered courses of single broken dry-laid fieldstones (StoneBlock & StonyDirt) + upright mossy coping stones (MossyRock)!
            float[] courseY0 = { -0.26f, 0.24f, 0.52f };
            float[] courseH  = {  0.54f, 0.31f, 0.24f };
            int[] courseN    = {  4,     5,     5 };
            float[] courseHW = {  0.39f, 0.35f, 0.32f };

            for (int c = 0; c < 3; c++)
            {
                int count = courseN[c];
                float seg = FenceBayLength / count;
                float zOff = (c == 1) ? seg * 0.32f : 0f;
                for (int i = 0; i < count; i++)
                {
                    float zc = (i + 0.5f) * seg + zOff;
                    if (zc > FenceBayLength + 0.15f) zc -= FenceBayLength;
                    float xJit = SceneryNoise.Range(rng, -0.03f, 0.03f);
                    float hJit = SceneryNoise.Range(rng, -0.025f, 0.03f);
                    int surf = ((i + c + variant) % 3 == 0) ? RealLook.StonyDirt : RealLook.StoneBlock;
                    SetSurf(b, surf, 0.58f, false, c == 0 ? 0.26f : 0.12f);
                    Color sc = stones[(i * 3 + c + variant) % stones.Length];
                    AddChippedStoneBlock(b, new Vector3(xJit, courseY0[c], zc), Vector3.forward,
                        courseHW[c], courseH[c] + hJit, seg * 0.47f, 0.88f,
                        sc, Palette.Lighter(sc, 0.08f), c == 0 ? baseAO : Palette.Darker(sc, 0.32f), seed + c * 41 + i * 13);
                }
            }

            // Upright angled mossy coping stones along the ridge (MossyRock)!
            const int copes = 7;
            float cSeg = FenceBayLength / copes;
            SetSurf(b, RealLook.MossyRock, 0.60f, false, 0.08f);
            for (int i = 0; i < copes; i++)
            {
                float zc = (i + 0.5f) * cSeg;
                float hC = 0.22f + SceneryNoise.Range(rng, -0.04f, 0.06f);
                Color cc = (i + variant) % 2 == 0 ? mossCap : Color.Lerp(stones[i % stones.Length], mossCap, 0.55f);
                AddChippedStoneBlock(b, new Vector3(SceneryNoise.Range(rng, -0.025f, 0.025f), 0.73f, zc), Vector3.forward,
                    0.30f, hC, cSeg * 0.44f, 0.72f, cc, Palette.Lighter(cc, 0.10f), Palette.Darker(cc, 0.30f), seed + 200 + i * 17);
            }

            SetSurf(b, 0);
            return b.ToMesh("StoneWallSeg_" + variant);
        }

        static Mesh BuildPicnicSetReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.26f, 0.19f, 0.12f);
            Color woodMid   = new Color(0.48f, 0.36f, 0.24f);
            Color woodSun   = new Color(0.60f, 0.48f, 0.34f);
            Color wickerMid = new Color(0.66f, 0.50f, 0.28f);
            Color wickerDk  = new Color(0.42f, 0.30f, 0.15f);
            Color clothA    = variant == 0 ? new Color(0.64f, 0.24f, 0.22f) : new Color(0.28f, 0.42f, 0.58f);
            Color clothB    = new Color(0.86f, 0.83f, 0.76f);
            Color ironDark  = new Color(0.18f, 0.18f, 0.19f);

            if (variant == 0)
            {
                // Individual separated timber boards for tabletop (4 boards) & benches (2 boards each) + bolted A-frame legs!
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.10f);
                for (int i = 0; i < 4; i++)
                {
                    float z = Mathf.Lerp(-0.42f, 0.42f, i / 3f);
                    AddAxisBox(b, -1.16f, 1.16f, 0.72f, 0.81f, z - 0.115f, z + 0.115f, woodDark, woodMid, woodSun, true);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        float bz = side * (0.76f + k * 0.18f);
                        AddAxisBox(b, -1.16f, 1.16f, 0.42f, 0.50f, bz - 0.08f, bz + 0.08f, woodDark, woodMid, woodSun, true);
                    }
                }
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float x = sx * 0.76f;
                    AddOrientedBeam(b, new Vector3(x, -0.15f, -0.82f), new Vector3(x, 0.74f,  0.34f), 0.052f, 0.052f, woodDark, woodMid, Vector3.right);
                    AddOrientedBeam(b, new Vector3(x, -0.15f,  0.82f), new Vector3(x, 0.74f, -0.34f), 0.052f, 0.052f, woodDark, woodMid, Vector3.right);
                    AddAxisBox(b, x - 0.05f, x + 0.05f, 0.34f, 0.42f, -0.96f, 0.96f, woodDark, woodMid, woodMid, true);
                }
                // Iron carriage bolts at leg joints
                SetSurf(b, RealLook.RustMetal, 0.50f, false, 0.22f);
                for (int sx = -1; sx <= 1; sx += 2)
                    AddAxisBox(b, sx * 0.76f - 0.07f, sx * 0.76f + 0.07f, 0.36f, 0.42f, -0.04f, 0.04f, ironDark, ironDark, ironDark);

                // Woven gingham Linen runner draping down over front & back table edges!
                SetSurf(b, RealLook.Linen, 0.24f, false, 0.08f);
                for (int ix = 0; ix < 4; ix++)
                {
                    float x0 = Mathf.Lerp(-0.72f, 0.72f, ix / 4f);
                    float x1 = Mathf.Lerp(-0.72f, 0.72f, (ix + 1) / 4f);
                    for (int iz = 0; iz < 2; iz++)
                    {
                        float z0 = iz == 0 ? -0.54f : 0f;
                        float z1 = iz == 0 ? 0f : 0.54f;
                        Color cc = ((ix + iz) & 1) == 0 ? clothA : clothB;
                        b.AddFlatQuad(new Vector3(x0, 0.825f, z0), new Vector3(x0, 0.825f, z1),
                            new Vector3(x1, 0.825f, z1), new Vector3(x1, 0.825f, z0), cc, cc, cc, cc);
                    }
                    // Draped cloth overhang flaps at z = +/- 0.54
                    Color cF = (ix & 1) == 0 ? clothB : clothA;
                    Color cB = (ix & 1) == 0 ? clothA : clothB;
                    AddFacadeQuad(b, x0, x1, 0.62f, 0.825f, 0.55f, Palette.Darker(cF, 0.16f), cF);
                    b.AddFlatQuad(new Vector3(x0, 0.62f, -0.55f), new Vector3(x0, 0.825f, -0.55f),
                        new Vector3(x1, 0.825f, -0.55f), new Vector3(x1, 0.62f, -0.55f), Palette.Darker(cB, 0.16f), cB, cB, Palette.Darker(cB, 0.16f));
                }

                // Woven wicker basket (Thatch) with curved handle & rim lid
                SetSurf(b, RealLook.Thatch, 0.52f, false, 0.14f);
                AddAxisBox(b, -0.34f, 0.24f, 0.82f, 1.16f, -0.22f, 0.20f, wickerDk, wickerMid, Palette.Lighter(wickerMid, 0.12f));
                AddAxisBox(b, -0.37f, 0.27f, 1.15f, 1.21f, -0.24f, 0.22f, wickerDk, wickerMid, Palette.Lighter(wickerMid, 0.14f), true);
                AddOrientedBeam(b, new Vector3(-0.05f, 1.19f, -0.18f), new Vector3(-0.05f, 1.38f, 0f), 0.028f, 0.028f, wickerDk, wickerMid, Vector3.right);
                AddOrientedBeam(b, new Vector3(-0.05f, 1.38f, 0f), new Vector3(-0.05f, 1.19f, 0.18f), 0.028f, 0.028f, wickerDk, wickerMid, Vector3.right);
            }
            else
            {
                // Slightly rumpled woven Linen picnic blanket with soft height ripples + wicker basket + ribbed canvas parasol!
                SetSurf(b, RealLook.Linen, 0.24f, false, 0.08f);
                const int grid = 4;
                for (int ix = 0; ix < grid; ix++)
                {
                    for (int iz = 0; iz < grid; iz++)
                    {
                        float x0 = Mathf.Lerp(-1.30f, 1.30f, ix / (float)grid);
                        float x1 = Mathf.Lerp(-1.30f, 1.30f, (ix + 1) / (float)grid);
                        float z0 = Mathf.Lerp(-1.15f, 1.15f, iz / (float)grid);
                        float z1 = Mathf.Lerp(-1.15f, 1.15f, (iz + 1) / (float)grid);
                        float y00 = 0.055f + 0.020f * Mathf.Sin(ix * 1.9f + iz * 1.3f);
                        float y01 = 0.055f + 0.020f * Mathf.Sin(ix * 1.9f + (iz + 1) * 1.3f);
                        float y11 = 0.055f + 0.020f * Mathf.Sin((ix + 1) * 1.9f + (iz + 1) * 1.3f);
                        float y10 = 0.055f + 0.020f * Mathf.Sin((ix + 1) * 1.9f + iz * 1.3f);
                        Color cc = ((ix + iz) & 1) == 0 ? clothA : clothB;
                        b.AddFlatQuad(new Vector3(x0, y00, z0), new Vector3(x0, y01, z1),
                            new Vector3(x1, y11, z1), new Vector3(x1, y10, z0), cc, cc, cc, cc);
                    }
                }
                SetSurf(b, RealLook.Thatch, 0.52f, false, 0.14f);
                AddAxisBox(b, -0.62f, -0.02f, 0.05f, 0.44f, -0.24f, 0.22f, wickerDk, wickerMid, Palette.Lighter(wickerMid, 0.12f));
                // Turned wooden parasol pole + brass ferrule + ribbed woven canvas canopy!
                Vector3 poleBot = new Vector3(0.75f, -0.25f, -0.65f);
                Vector3 poleTop = new Vector3(0.35f, 2.35f, -0.25f);
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.14f);
                AddWrappedCylinder(b, poleBot, poleTop, 0.044f, 0.038f, 6, woodDark, woodMid, false, false);
                SetSurf(b, RealLook.RustMetal, 0.45f, false, 0.12f);
                AddWrappedCylinder(b, poleTop + Vector3.up * 0.18f, poleTop + Vector3.up * 0.32f, 0.04f, 0.015f, 6, ironDark, wickerMid, true, false);

                SetSurf(b, RealLook.Linen, 0.22f, false, 0.06f);
                const int segs = 8;
                Vector3 apex = poleTop + Vector3.up * 0.20f;
                var midR = new Vector3[segs];
                var rim  = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    midR[j] = poleTop + new Vector3(Mathf.Cos(a) * 0.80f, -0.06f, Mathf.Sin(a) * 0.80f);
                    rim[j]  = poleTop + new Vector3(Mathf.Cos(a) * 1.38f, -0.40f, Mathf.Sin(a) * 1.38f);
                }
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    Color pc = (j & 1) == 0 ? new Color(0.68f, 0.30f, 0.24f) : clothB;
                    Color pcShd = Palette.Darker(pc, 0.32f);
                    b.AddFlatTriangle(apex, midR[jn], midR[j], pc, pc, pc);
                    b.AddFlatQuad(midR[j], midR[jn], rim[jn], rim[j], pc, pc, pcShd, pcShd);
                    // Shaded underside
                    b.AddFlatTriangle(poleTop, midR[j], midR[jn], pcShd, pcShd, pcShd);
                    b.AddFlatQuad(rim[j], rim[jn], midR[jn], midR[j], pcShd, pcShd, pcShd, pcShd);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("PicnicSet_" + variant);
        }

        static Mesh BuildMeadowDuckReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool mallard = variant == 0;
            Color bodyMid  = mallard ? new Color(0.50f, 0.43f, 0.36f) : new Color(0.88f, 0.86f, 0.80f);
            Color bodyShd  = Palette.Darker(bodyMid, 0.34f);
            Color wingDark = mallard ? new Color(0.32f, 0.26f, 0.21f) : new Color(0.76f, 0.74f, 0.68f);
            Color collar   = new Color(0.90f, 0.89f, 0.85f);
            Color headCol  = mallard ? new Color(0.11f, 0.32f, 0.20f) : new Color(0.90f, 0.88f, 0.82f);
            Color billCol  = mallard ? new Color(0.76f, 0.62f, 0.20f) : new Color(0.82f, 0.50f, 0.16f);

            // Smooth tapered anatomical duck hull from upturned tail (-Z) to rounded breast (+Z), no flat ripple ring!
            SetSurf(b, RealLook.Linen, 0.16f, false, 0.10f);
            Vector3[] bodySpine =
            {
                new Vector3(0f, 0.29f, -0.44f), // upturned tail tip
                new Vector3(0f, 0.20f, -0.22f), // rump
                new Vector3(0f, 0.19f,  0.04f), // mid-body
                new Vector3(0f, 0.24f,  0.26f), // breast
                new Vector3(0f, 0.34f,  0.32f)  // lower neck base
            };
            float[] bodyRads = { 0.04f, 0.19f, 0.25f, 0.20f, 0.11f };
            for (int i = 0; i < bodySpine.Length - 1; i++)
            {
                AddWrappedCylinder(b, bodySpine[i], bodySpine[i + 1], bodyRads[i], bodyRads[i + 1], 8,
                    i == 0 ? wingDark : bodyShd, i >= 3 ? bodyMid : wingDark, i == bodySpine.Length - 2, i == 0);
            }
            // Folded wing ridge pads flanking mid-body
            for (int sx = -1; sx <= 1; sx += 2)
                AddOrientedBeam(b, new Vector3(sx * 0.20f, 0.22f, 0.12f), new Vector3(sx * 0.12f, 0.26f, -0.32f),
                    0.065f, 0.09f, bodyShd, wingDark, Vector3.up);

            // Curved S-neck + white mallard neck ring + smooth rounded head + flat spatulate bill!
            if (mallard)
                AddWrappedCylinder(b, new Vector3(0f, 0.37f, 0.31f), new Vector3(0f, 0.42f, 0.32f), 0.095f, 0.092f, 7, collar, collar, false, false);
            AddWrappedCylinder(b, new Vector3(0f, 0.34f, 0.31f), new Vector3(0f, 0.54f, 0.33f), 0.10f, 0.085f, 7, bodyShd, headCol, false, false);
            AddWrappedCylinder(b, new Vector3(0f, 0.50f, 0.26f), new Vector3(0f, 0.59f, 0.44f), 0.105f, 0.085f, 7, Palette.Darker(headCol, 0.25f), headCol, true, true);
            SetSurf(b, 0, 0f, false, 0.08f);
            AddOrientedBeam(b, new Vector3(0f, 0.54f, 0.42f), new Vector3(0f, 0.51f, 0.60f), 0.052f, 0.024f, Palette.Darker(billCol, 0.22f), billCol, Vector3.up);

            return b.ToMesh("MeadowDuck_" + variant);
        }

        static Mesh BuildMeadowWellOrBenchReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.24f, 0.17f, 0.11f);
            Color woodMid   = new Color(0.47f, 0.35f, 0.22f);
            Color woodSun   = new Color(0.59f, 0.46f, 0.31f);
            Color ironDark  = new Color(0.18f, 0.18f, 0.19f);

            if (variant == 0)
            {
                // Dry-stone country wishing well with individual rim stones, windlass roller, crank, rope & RoofTile hood!
                Color stoneCol = new Color(0.64f, 0.61f, 0.54f);
                Color stoneAO  = new Color(0.30f, 0.31f, 0.26f);
                Color mossCap  = new Color(0.42f, 0.48f, 0.30f);
                Color tileDark = new Color(0.32f, 0.21f, 0.16f);
                Color tileMid  = new Color(0.54f, 0.34f, 0.23f);
                Color tileSun  = new Color(0.66f, 0.42f, 0.28f);
                Color ropeCol  = new Color(0.62f, 0.54f, 0.38f);
                Color waterDk  = new Color(0.08f, 0.11f, 0.10f);

                SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.24f);
                AddWrappedCylinder(b, new Vector3(0f, -0.35f, 0f), new Vector3(0f, 0.86f, 0f), 0.84f, 0.78f, 10, stoneAO, stoneCol, false, false);
                // Recessed dark water core inside well
                SetSurf(b, 0, 0f, false, 0.45f);
                AddWrappedCylinder(b, new Vector3(0f, 0.55f, 0f), new Vector3(0f, 0.62f, 0f), 0.58f, 0.58f, 8, waterDk, waterDk, true, false);
                // Ring of individual mossy coping stones around well lip
                SetSurf(b, RealLook.MossyRock, 0.58f, false, 0.10f);
                for (int s = 0; s < 8; s++)
                {
                    float a = (s / 8f) * (Mathf.PI * 2f);
                    Vector3 fwd = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Vector3 cp = new Vector3(Mathf.Cos(a) * 0.72f, 0.84f, Mathf.Sin(a) * 0.72f);
                    AddChippedStoneBlock(b, cp, fwd, 0.19f, 0.16f, 0.27f, 0.86f, stoneCol, mossCap, stoneAO, 83400 + s * 19);
                }

                // Twin oak roof posts + knee braces + windlass barrel with coiled rope & iron crank handle!
                SetSurf(b, RealLook.Planks, 0.48f, turn: true, shade: 0.14f);
                AddAxisBox(b, -0.78f, -0.64f, 0.85f, 2.34f, -0.08f, 0.08f, woodDark, woodMid, woodSun);
                AddAxisBox(b,  0.64f,  0.78f, 0.85f, 2.34f, -0.08f, 0.08f, woodDark, woodMid, woodSun);
                SetSurf(b, RealLook.Planks, 0.48f, turn: false, shade: 0.16f);
                AddOrientedBeam(b, new Vector3(-0.68f, 1.88f, 0f), new Vector3(-0.34f, 2.26f, 0f), 0.045f, 0.045f, woodDark, woodMid, Vector3.forward);
                AddOrientedBeam(b, new Vector3( 0.68f, 1.88f, 0f), new Vector3( 0.34f, 2.26f, 0f), 0.045f, 0.045f, woodDark, woodMid, Vector3.forward);
                AddWrappedCylinder(b, new Vector3(-0.68f, 1.54f, 0f), new Vector3(0.68f, 1.54f, 0f), 0.075f, 0.075f, 7, woodDark, woodMid, false, false);
                SetSurf(b, RealLook.Linen, 0.52f, false, 0.14f);
                AddWrappedCylinder(b, new Vector3(-0.22f, 1.54f, 0f), new Vector3(0.22f, 1.54f, 0f), 0.105f, 0.105f, 7, woodDark, ropeCol, true, true);
                AddWrappedCylinder(b, new Vector3(0f, 0.62f, 0.06f), new Vector3(0f, 1.50f, 0.06f), 0.022f, 0.022f, 5, woodDark, ropeCol, false, false);
                SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.20f);
                AddOrientedBeam(b, new Vector3(0.76f, 1.54f, 0f), new Vector3(0.96f, 1.54f, 0f), 0.028f, 0.028f, ironDark, ironDark, Vector3.up);
                AddOrientedBeam(b, new Vector3(0.96f, 1.54f, 0f), new Vector3(0.96f, 1.84f, 0f), 0.028f, 0.028f, ironDark, ironDark, Vector3.right);
                AddOrientedBeam(b, new Vector3(0.96f, 1.84f, 0f), new Vector3(1.18f, 1.84f, 0f), 0.028f, 0.028f, ironDark, woodMid, Vector3.up);

                AddSaggingGableRoof(b, 0.92f, 0.85f, 2.22f, 3.06f, 0.24f, 0.22f, 0.22f, 0.03f, 2,
                    RealLook.Planks, 0.45f, false, woodMid, woodDark,
                    RealLook.RoofTile, 0.55f, tileDark, tileMid, tileSun,
                    RealLook.Planks, woodDark, woodSun,
                    RealLook.RedBrick, tileSun, patchSurf: 0, seed: 83491);
            }
            else
            {
                // English lane slatted oak & wrought-iron bench (individual wooden slats with gaps + iron armrests & legs).
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.10f);
                for (int s = 0; s < 3; s++)
                {
                    float sz = Mathf.Lerp(-0.21f, 0.21f, s / 2f);
                    AddAxisBox(b, -1.06f, 1.06f, 0.45f, 0.51f, sz - 0.068f, sz + 0.068f, woodDark, woodMid, woodSun, true);
                }
                for (int s = 0; s < 3; s++)
                {
                    float sy = Mathf.Lerp(0.64f, 0.96f, s / 2f);
                    float sz = Mathf.Lerp(-0.27f, -0.35f, s / 2f);
                    AddAxisBox(b, -1.06f, 1.06f, sy - 0.048f, sy + 0.048f, sz - 0.030f, sz + 0.030f, woodDark, woodMid, woodSun, true);
                }
                SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.22f);
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    float x = sx * 0.84f;
                    AddAxisBox(b, x - 0.045f, x + 0.045f, -0.15f, 0.68f,  0.14f,  0.22f, ironDark, ironDark, ironDark);
                    AddOrientedBeam(b, new Vector3(x, -0.15f, -0.26f), new Vector3(x, 0.99f, -0.36f), 0.042f, 0.042f, ironDark, ironDark, Vector3.right);
                    // Curved iron armrest
                    AddAxisBox(b, x - 0.05f, x + 0.05f, 0.65f, 0.71f, -0.32f, 0.24f, ironDark, ironDark, ironDark, true);
                    AddAxisBox(b, x - 0.04f, x + 0.04f, 0.36f, 0.44f, -0.26f, 0.22f, ironDark, ironDark, ironDark);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("MeadowWellOrBench_" + variant);
        }

        // =====================================================================================
        //  NEW REAL-LOOK STORYTELLING PROPS (Meadow, Farm, Forest, Swamp — zero colliders)
        // =====================================================================================

        /// <summary>English timber plank barn for Sunny Meadow paddocks (weathered Planks, StoneBlock plinth, sagging RoofTile roof).</summary>
        static Mesh BuildMeadowPlankBarnReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 94100 + variant * 179;
            var rng = new System.Random(seed);

            Color stoneDark = new Color(0.28f, 0.29f, 0.24f);
            Color stoneMid  = new Color(0.56f, 0.54f, 0.47f);
            Color woodDark  = new Color(0.22f, 0.16f, 0.11f);
            Color woodMid   = variant == 0 ? new Color(0.42f, 0.33f, 0.23f) : new Color(0.36f, 0.30f, 0.22f);
            Color woodSun   = new Color(0.54f, 0.44f, 0.32f);
            Color tileDark  = new Color(0.30f, 0.21f, 0.16f);
            Color tileMid   = new Color(0.52f, 0.32f, 0.22f);
            Color tileSun   = new Color(0.64f, 0.40f, 0.26f);
            Color ironDark  = new Color(0.16f, 0.15f, 0.14f);
            Color darkCore  = new Color(0.08f, 0.06f, 0.05f);

            const float hw = 4.2f;
            const float hd = 5.6f;
            const float wallH = 3.85f;
            const float peakH = 6.95f;

            // Stone plinth
            SetSurf(b, RealLook.StoneBlock, 0.58f, false, 0.26f);
            AddAxisBox(b, -hw - 0.16f, hw + 0.16f, -0.60f, 0.58f, -hd - 0.16f, hd + 0.16f, stoneDark, stoneMid, stoneMid);

            // Weathered dark horizontal weatherboarding core + proud vertical timber frame posts & battens!
            SetSurf(b, RealLook.Planks, 0.52f, turn: false, shade: 0.12f);
            AddAxisBox(b, -hw, hw, 0.56f, wallH, -hd, hd, woodDark, woodMid, woodSun);
            for (int i = 0; i < 6; i++)
            {
                float bz = Mathf.Lerp(-hd + 0.5f, hd - 0.5f, i / 5f);
                SetSurf(b, RealLook.Planks, 0.50f, turn: true, shade: 0.14f);
                AddAxisBox(b, -hw - 0.06f, -hw + 0.04f, 0.56f, wallH, bz - 0.10f, bz + 0.10f, woodDark, SceneryNoise.JitterColor(woodMid, 0.04f, rng), woodSun);
                AddAxisBox(b,  hw - 0.04f,  hw + 0.06f, 0.56f, wallH, bz - 0.10f, bz + 0.10f, woodDark, SceneryNoise.JitterColor(woodMid, 0.04f, rng), woodSun);
            }

            // Sagging clay RoofTile roof with rafters & ridge cap!
            AddSaggingGableRoof(b, hw, hd, wallH, peakH,
                overhangX: 0.65f, overhangZFront: 0.58f, overhangZBack: 0.55f,
                sagAmp: 0.14f, spans: 4,
                RealLook.Planks, 0.50f, true, woodMid, woodDark,
                RealLook.RoofTile, 0.56f, tileDark, tileMid, tileSun,
                RealLook.Planks, woodDark, woodSun,
                RealLook.RedBrick, tileSun, patchSurf: 0, seed: seed);

            // Big double plank barn doors on +Z, one leaf hinged slightly ajar revealing dark barn interior!
            SetSurf(b, 0, 0f, false, 0.50f);
            AddFacadeQuad(b, -1.75f, 1.75f, 0.56f, 3.45f, hd + 0.03f, darkCore, darkCore);
            SetSurf(b, RealLook.Planks, 0.48f, turn: true, shade: 0.14f);
            // Closed left leaf
            AddAxisBox(b, -1.75f, -0.04f, 0.58f, 3.42f, hd + 0.04f, hd + 0.16f, woodDark, woodMid, woodSun);
            // Right leaf swung ~28 deg open!
            Vector3 hinge = new Vector3(1.75f, 0.58f, hd + 0.10f);
            Vector3 openTip = hinge + new Vector3(-1.46f, 0f, 0.84f);
            AddOrientedBeam(b, hinge + Vector3.up * 1.42f, openTip + Vector3.up * 1.42f, 0.06f, 1.40f, woodDark, woodSun, Vector3.up);
            // Iron strap hinges on closed door
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.24f);
            AddAxisBox(b, -1.72f, -0.68f, 1.08f, 1.18f, hd + 0.16f, hd + 0.20f, ironDark, ironDark, ironDark);
            AddAxisBox(b, -1.72f, -0.68f, 2.74f, 2.84f, hd + 0.16f, hd + 0.20f, ironDark, ironDark, ironDark);

            SetSurf(b, 0);
            return b.ToMesh("MeadowPlankBarn_" + variant);
        }

        /// <summary>Classic English five-bar oak farm gate (slightly ajar, with iron strap hinges &amp; heavy gateposts).</summary>
        static Mesh BuildMeadowFiveBarGateReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color barkDark = new Color(0.24f, 0.18f, 0.12f);
            Color woodMid  = new Color(0.50f, 0.40f, 0.28f);
            Color woodSun  = new Color(0.62f, 0.51f, 0.37f);
            Color ironDark = new Color(0.18f, 0.17f, 0.16f);

            const float gateW = 3.25f;
            float openAngle = variant == 0 ? 14f : -22f;
            Quaternion gateRot = Quaternion.Euler(0f, openAngle, 0f);
            Vector3 hingePos = new Vector3(-gateW * 0.5f, 0f, 0f);
            Vector3 latchPost = new Vector3(gateW * 0.5f + 0.12f, 0f, 0f);

            // Twin sturdy rough-hewn oak gateposts sunk -0.45 m.
            SetSurf(b, RealLook.Bark, 0.54f, false, 0.24f);
            AddAxisBox(b, hingePos.x - 0.12f, hingePos.x + 0.12f, -0.45f, 1.46f, -0.12f, 0.12f, barkDark, woodMid, woodSun);
            AddAxisBox(b, latchPost.x - 0.11f, latchPost.x + 0.11f, -0.45f, 1.42f, -0.11f, 0.11f, barkDark, woodMid, woodSun);

            Vector3 dir = gateRot * Vector3.right;
            Vector3 gStart = hingePos + dir * 0.16f;
            Vector3 gEnd   = gStart + dir * (gateW - 0.18f);

            // Vertical hanging stile (taller) & shutting stile + middle upright.
            SetSurf(b, RealLook.Planks, 0.50f, turn: true, shade: 0.12f);
            AddOrientedBeam(b, gStart + Vector3.up * 0.14f, gStart + Vector3.up * 1.36f, 0.055f, 0.065f, barkDark, woodSun, Vector3.forward);
            AddOrientedBeam(b, gEnd   + Vector3.up * 0.14f, gEnd   + Vector3.up * 1.18f, 0.048f, 0.055f, barkDark, woodSun, Vector3.forward);
            Vector3 gMid = Vector3.Lerp(gStart, gEnd, 0.52f);
            AddOrientedBeam(b, gMid + Vector3.up * 0.16f, gMid + Vector3.up * 1.24f, 0.036f, 0.042f, barkDark, woodMid, Vector3.forward);

            // 5 horizontal wooden bars (top bar heavier & tapered!).
            SetSurf(b, RealLook.Planks, 0.50f, turn: false, shade: 0.10f);
            float[] barYs = { 0.22f, 0.43f, 0.64f, 0.87f, 1.16f };
            for (int r = 0; r < 5; r++)
            {
                float hHalf = r == 4 ? 0.062f : 0.038f;
                float yStart = r == 4 ? 1.24f : barYs[r];
                AddOrientedBeam(b, gStart + Vector3.up * yStart, gEnd + Vector3.up * barYs[r], 0.026f, hHalf, barkDark, woodSun, Vector3.up);
            }
            // Iconic diagonal cross-brace strut from bottom hinge corner up to top-middle
            AddOrientedBeam(b, gStart + Vector3.up * 0.20f, Vector3.Lerp(gStart, gEnd, 0.72f) + Vector3.up * 1.16f, 0.030f, 0.042f, barkDark, woodMid, Vector3.up);

            // Iron strap hinges & bolt latch
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.22f);
            AddOrientedBeam(b, hingePos + Vector3.up * 0.28f, gStart + dir * 0.55f + Vector3.up * 0.28f, 0.036f, 0.030f, ironDark, ironDark, Vector3.up);
            AddOrientedBeam(b, hingePos + Vector3.up * 1.18f, gStart + dir * 0.65f + Vector3.up * 1.18f, 0.036f, 0.032f, ironDark, ironDark, Vector3.up);

            SetSurf(b, 0);
            return b.ToMesh("MeadowFiveBarGate_" + variant);
        }

        /// <summary>Traditional English galvanized tin milk churns standing on a low roadside timber stand.</summary>
        static Mesh BuildMilkChurnClusterReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark = new Color(0.24f, 0.18f, 0.12f);
            Color woodMid  = new Color(0.46f, 0.36f, 0.24f);
            Color tinDark  = new Color(0.36f, 0.38f, 0.39f);
            Color tinMid   = new Color(0.64f, 0.67f, 0.68f);
            Color tinSun   = new Color(0.78f, 0.80f, 0.81f);

            // Low weathered roadside plank churn-stand (individual planks on 4 stub posts).
            SetSurf(b, RealLook.Planks, 0.50f, false, 0.18f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AddAxisBox(b, sx * 0.64f - 0.06f, sx * 0.64f + 0.06f, -0.25f, 0.42f, sz * 0.32f - 0.06f, sz * 0.32f + 0.06f, woodDark, woodMid, woodMid);
            for (int p = 0; p < 3; p++)
            {
                float pz = Mathf.Lerp(-0.28f, 0.28f, p / 2f);
                AddAxisBox(b, -0.78f, 0.78f, 0.40f, 0.48f, pz - 0.12f, pz + 0.12f, woodDark, woodMid, Palette.Lighter(woodMid, 0.10f), true);
            }

            // 2 or 3 tapered galvanized tin milk churns with flared necks, domed lids & side loop handles!
            Vector3[] churnSpots = variant == 0
                ? new[] { new Vector3(-0.34f, 0.48f, 0.04f), new Vector3(0.26f, 0.48f, -0.05f), new Vector3(0.84f, 0.0f, 0.18f) }
                : new[] { new Vector3(-0.24f, 0.48f, 0.02f), new Vector3(0.34f, 0.48f, -0.04f) };

            for (int i = 0; i < churnSpots.Length; i++)
            {
                Vector3 c = churnSpots[i];
                SetSurf(b, RealLook.RustMetal, 0.28f, false, 0.08f);
                AddWrappedCylinder(b, c, c + Vector3.up * 0.52f, 0.20f, 0.19f, 9, tinDark, tinMid, false, true);
                AddWrappedCylinder(b, c + Vector3.up * 0.52f, c + Vector3.up * 0.72f, 0.19f, 0.115f, 9, tinMid, tinSun, false, false);
                AddWrappedCylinder(b, c + Vector3.up * 0.72f, c + Vector3.up * 0.84f, 0.115f, 0.135f, 9, tinDark, tinSun, false, false);
                AddWrappedCylinder(b, c + Vector3.up * 0.83f, c + Vector3.up * 0.90f, 0.145f, 0.11f, 9, tinMid, tinSun, true, false);
                // Side lifting handles
                for (int sx = -1; sx <= 1; sx += 2)
                    AddOrientedBeam(b, c + new Vector3(sx * 0.17f, 0.56f, 0f), c + new Vector3(sx * 0.22f, 0.70f, 0f),
                        0.018f, 0.018f, tinDark, tinSun, Vector3.forward);
            }

            SetSurf(b, 0);
            return b.ToMesh("MilkChurns_" + variant);
        }

        /// <summary>Traditional wooden two-wheeled English farm cart with spoked iron-tyred wheels &amp; twin resting shafts.</summary>
        static Mesh BuildWoodenFarmCartReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.24f, 0.17f, 0.11f);
            Color woodMid   = variant == 0 ? new Color(0.46f, 0.35f, 0.23f) : new Color(0.32f, 0.40f, 0.44f);
            Color woodSun   = Palette.Lighter(woodMid, 0.14f);
            Color ironDark  = new Color(0.18f, 0.17f, 0.16f);
            Color rustCol   = new Color(0.48f, 0.27f, 0.16f);
            Color strawDark = new Color(0.52f, 0.41f, 0.19f);
            Color strawMid  = new Color(0.75f, 0.62f, 0.30f);
            Color strawSun  = new Color(0.86f, 0.74f, 0.40f);

            // Cart bed resting tilted gently forward so twin wooden shafts touch the grass at +Z!
            SetSurf(b, RealLook.Planks, 0.48f, false, 0.14f);
            AddAxisBox(b, -0.88f, 0.88f, 0.64f, 0.76f, -1.25f, 1.05f, woodDark, woodMid, woodSun, true);
            // Individual slatted side rails & end tailboard
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x0 = sx < 0 ? -0.92f : 0.84f;
                float x1 = sx < 0 ? -0.84f : 0.92f;
                for (int r = 0; r < 3; r++)
                {
                    float ry = 0.82f + r * 0.22f;
                    AddAxisBox(b, x0, x1, ry, ry + 0.14f, -1.26f, 1.06f, woodDark, woodMid, woodSun);
                }
                for (int p = 0; p < 4; p++)
                {
                    float pz = Mathf.Lerp(-1.20f, 1.00f, p / 3f);
                    AddAxisBox(b, x0 - 0.02f, x1 + 0.02f, 0.66f, 1.44f, pz - 0.04f, pz + 0.04f, woodDark, woodMid, woodSun);
                }
                // Twin wooden shafts sloping down to rest on the ground (+Z)
                AddOrientedBeam(b, new Vector3(sx * 0.62f, 0.68f, 0.95f), new Vector3(sx * 0.56f, 0.06f, 2.88f), 0.045f, 0.052f, woodDark, woodSun, Vector3.up);
            }
            AddAxisBox(b, -0.88f, 0.88f, 0.76f, 1.34f, -1.26f, -1.18f, woodDark, woodMid, woodSun);
            AddAxisBox(b, -0.88f, 0.88f, 0.76f, 1.34f,  0.98f,  1.06f, woodDark, woodMid, woodSun);

            // Iron axle + twin 8-spoke wooden wheels with dark rusted iron rims!
            SetSurf(b, RealLook.RustMetal, 0.52f, false, 0.24f);
            AddWrappedCylinder(b, new Vector3(-1.14f, 0.62f, -0.10f), new Vector3(1.14f, 0.62f, -0.10f), 0.05f, 0.05f, 6, ironDark, rustCol, true, true);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Vector3 wc = new Vector3(sx * 1.02f, 0.62f, -0.10f);
                SetSurf(b, RealLook.Planks, 0.46f, false, 0.14f);
                AddWrappedCylinder(b, wc - Vector3.right * 0.09f, wc + Vector3.right * 0.09f, 0.14f, 0.14f, 8, woodDark, woodMid, true, true);
                const int spokes = 8;
                const float wR = 0.62f;
                for (int sp = 0; sp < spokes; sp++)
                {
                    float a0 = (sp / (float)spokes) * (Mathf.PI * 2f);
                    float a1 = ((sp + 1) / (float)spokes) * (Mathf.PI * 2f);
                    Vector3 d0 = new Vector3(0f, Mathf.Sin(a0), Mathf.Cos(a0));
                    Vector3 d1 = new Vector3(0f, Mathf.Sin(a1), Mathf.Cos(a1));
                    SetSurf(b, RealLook.Planks, 0.48f, false, 0.12f);
                    AddOrientedBeam(b, wc, wc + d0 * (wR - 0.04f), 0.025f, 0.025f, woodDark, woodSun, Vector3.right);
                    // Wooden felloe segment + rusted iron tyre rim
                    AddOrientedBeam(b, wc + d0 * (wR - 0.04f), wc + d1 * (wR - 0.04f), 0.042f, 0.045f, woodDark, woodMid, Vector3.right);
                    SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.22f);
                    AddOrientedBeam(b, wc + d0 * wR, wc + d1 * wR, 0.046f, 0.020f, ironDark, rustCol, Vector3.right);
                }
            }

            // Straw bale & burlap grain sack tucked in the cart bed!
            AddRealSquareBale(b, new Vector3(0f, 0.76f, -0.35f), 1.42f, 0.64f, 0.84f, strawDark, strawMid, strawSun, woodDark, 94311 + variant * 13);
            AddBurlapSack(b, new Vector3(-0.24f, 0.76f, 0.52f), 0.30f, 0.74f, 0.06f, -0.06f, 94337 + variant * 19);

            SetSurf(b, 0);
            return b.ToMesh("WoodenFarmCart_" + variant);
        }

        /// <summary>Cluster of tied burlap grain sacks on a low weathered wooden pallet (Harvest Fields).</summary>
        static Mesh BuildGrainSackStackReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color woodDark = new Color(0.24f, 0.18f, 0.12f);
            Color woodMid  = new Color(0.46f, 0.36f, 0.25f);

            // Low pallet planks
            SetSurf(b, RealLook.Planks, 0.50f, false, 0.22f);
            for (int i = 0; i < 4; i++)
            {
                float z = Mathf.Lerp(-0.56f, 0.56f, i / 3f);
                AddAxisBox(b, -0.78f, 0.78f, 0.04f, 0.10f, z - 0.13f, z + 0.13f, woodDark, woodMid, woodMid, true);
            }
            AddAxisBox(b, -0.68f, -0.56f, -0.06f, 0.04f, -0.66f, 0.66f, woodDark, woodDark, woodDark);
            AddAxisBox(b,  0.56f,  0.68f, -0.06f, 0.04f, -0.66f, 0.66f, woodDark, woodDark, woodDark);

            AddBurlapSack(b, new Vector3(-0.34f, 0.10f, -0.18f), 0.34f, 0.84f,  0.06f,  0.05f, 94501 + variant * 23);
            AddBurlapSack(b, new Vector3( 0.28f, 0.10f, -0.12f), 0.35f, 0.88f, -0.08f,  0.04f, 94519 + variant * 29);
            AddBurlapSack(b, new Vector3(-0.04f, 0.10f,  0.34f), 0.32f, 0.78f,  0.04f, -0.10f, 94537 + variant * 31);
            if (variant == 1)
                AddBurlapSack(b, new Vector3(0.42f, 0.10f, 0.36f), 0.29f, 0.72f, -0.07f, -0.04f, 94559);

            SetSurf(b, 0);
            return b.ToMesh("GrainSackStack_" + variant);
        }

        /// <summary>Cribbed timber log pile with rough PineBark sides &amp; pale concentric-ringed cut ends (Pine Hollow).</summary>
        static Mesh BuildForestLogPileReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color barkDark  = new Color(0.18f, 0.13f, 0.09f);
            Color barkLight = new Color(0.39f, 0.29f, 0.20f);
            Color heartWood = new Color(0.70f, 0.56f, 0.36f);
            Color pithDark  = new Color(0.42f, 0.28f, 0.16f);

            AddStackedLogPileGeo(b, Vector3.zero, variant == 0 ? 4.4f : 3.8f, 0.27f, 94700 + variant * 131,
                barkDark, barkLight, heartWood, pithDark, variant == 0 ? 8 : 6);

            SetSurf(b, 0);
            return b.ToMesh("ForestLogPile_" + variant);
        }

        /// <summary>Old weathered flat-bottomed wooden bayou boat / skiff made of single Planks with ribs, thwarts &amp; resting oar.</summary>
        static Mesh BuildSwampWoodenBoatReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color wetDark  = new Color(0.15f, 0.13f, 0.10f);
            Color plankMid = variant == 0 ? new Color(0.38f, 0.33f, 0.25f) : new Color(0.30f, 0.36f, 0.32f);
            Color plankSun = Palette.Lighter(plankMid, 0.14f);
            Color oarWood  = new Color(0.54f, 0.44f, 0.30f);
            Color ironDark = new Color(0.18f, 0.15f, 0.12f);

            // Hull stations along Z (-2.25 stern to +2.35 pointed bow), flat-bottomed skiff!
            float[] zs = { -2.20f, -1.35f, 0.00f, 1.30f, 2.30f };
            float[] botHW = { 0.48f, 0.64f, 0.68f, 0.50f, 0.06f };
            float[] topHW = { 0.64f, 0.84f, 0.90f, 0.68f, 0.08f };
            float[] topY  = { 0.54f, 0.48f, 0.46f, 0.52f, 0.68f };
            float[] botY  = { 0.04f, 0.00f, 0.00f, 0.04f, 0.26f };

            // Bottom hull planks + 2 strake side planks per side (double-sided so open hull interior reads real!).
            SetSurf(b, RealLook.Planks, 0.50f, false, 0.16f);
            for (int i = 0; i < zs.Length - 1; i++)
            {
                Vector3 bL0 = new Vector3(-botHW[i],     botY[i],     zs[i]);
                Vector3 bR0 = new Vector3( botHW[i],     botY[i],     zs[i]);
                Vector3 bL1 = new Vector3(-botHW[i + 1], botY[i + 1], zs[i + 1]);
                Vector3 bR1 = new Vector3( botHW[i + 1], botY[i + 1], zs[i + 1]);

                Vector3 tL0 = new Vector3(-topHW[i],     topY[i],     zs[i]);
                Vector3 tR0 = new Vector3( topHW[i],     topY[i],     zs[i]);
                Vector3 tL1 = new Vector3(-topHW[i + 1], topY[i + 1], zs[i + 1]);
                Vector3 tR1 = new Vector3( topHW[i + 1], topY[i + 1], zs[i + 1]);

                // Bottom floor (upward interior)
                SetSurf(b, RealLook.Planks, 0.52f, false, 0.34f);
                b.AddFlatQuad(bL0, bL1, bR1, bR0, wetDark, wetDark, plankMid, plankMid);

                // Side hull strakes (outside & inside faces)
                SetSurf(b, RealLook.Planks, 0.48f, false, 0.14f);
                b.AddFlatQuad(bR0, tR0, tR1, bR1, wetDark, plankSun, plankSun, wetDark); // +X outer
                b.AddFlatQuad(bR1, tR1, tR0, bR0, wetDark, plankMid, plankMid, wetDark); // +X inner
                b.AddFlatQuad(bL1, tL1, tL0, bL0, wetDark, plankSun, plankSun, wetDark); // -X outer
                b.AddFlatQuad(bL0, tL0, tL1, bL1, wetDark, plankMid, plankMid, wetDark); // -X inner

                // Gunwale rub-rail timber along top edges
                AddOrientedBeam(b, tL0, tL1, 0.036f, 0.036f, wetDark, plankSun, Vector3.up);
                AddOrientedBeam(b, tR0, tR1, 0.036f, 0.036f, wetDark, plankSun, Vector3.up);
            }

            // Stern transom plank wall (-Z)
            AddAxisBox(b, -0.62f, 0.62f, 0.04f, 0.54f, -2.24f, -2.14f, wetDark, plankMid, plankSun);

            // 3 wooden bench thwarts + interior hull ribs!
            float[] thwartZs = { -1.65f, -0.15f, 1.15f };
            float[] thwartHW = {  0.64f,  0.84f, 0.66f };
            for (int t = 0; t < thwartZs.Length; t++)
            {
                AddAxisBox(b, -thwartHW[t], thwartHW[t], 0.30f, 0.36f, thwartZs[t] - 0.16f, thwartZs[t] + 0.16f, wetDark, plankMid, plankSun, true);
            }

            // Wooden oar lying diagonally across the thwarts!
            SetSurf(b, RealLook.Planks, 0.46f, false, 0.08f);
            AddWrappedCylinder(b, new Vector3(-0.34f, 0.39f, -1.75f), new Vector3(0.42f, 0.40f, 0.95f), 0.026f, 0.024f, 6, wetDark, oarWood, true, true);
            AddAxisBox(b, 0.28f, 0.54f, 0.38f, 0.42f, 0.80f, 1.48f, wetDark, oarWood, oarWood, true);

            // Rusted bow mooring ring
            SetSurf(b, RealLook.RustMetal, 0.55f, false, 0.24f);
            AddAxisBox(b, -0.07f, 0.07f, 0.46f, 0.62f, 2.28f, 2.40f, ironDark, ironDark, ironDark);

            SetSurf(b, 0);
            return b.ToMesh("SwampWoodenBoat_" + variant);
        }

        /// <summary>Weathered bayou crocodile silhouette sign on a leaning timber post (strictly zero letters / zero text).</summary>
        static Mesh BuildSwampCrocSignReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color barkDark  = new Color(0.18f, 0.15f, 0.11f);
            Color barkMid   = new Color(0.36f, 0.31f, 0.24f);
            Color boardCol  = variant == 0 ? new Color(0.68f, 0.54f, 0.24f) : new Color(0.56f, 0.48f, 0.34f);
            Color boardDark = Palette.Darker(boardCol, 0.34f);
            Color crocDark  = new Color(0.12f, 0.16f, 0.10f);
            Color ironDark  = new Color(0.20f, 0.16f, 0.13f);

            // Slightly leaning bark post sunk -0.45 m.
            SetSurf(b, RealLook.Bark, 0.54f, false, 0.24f);
            AddWrappedCylinder(b, new Vector3(0f, -0.45f, 0f), new Vector3(0.06f, 2.18f, 0.03f), 0.10f, 0.082f, 6, barkDark, barkMid, true, false);

            // Weathered wooden plank sign backing (diamond-angled or rectangular rustic planks, zero text!).
            SetSurf(b, RealLook.Planks, 0.42f, false, 0.10f);
            if (variant == 0)
            {
                // Diamond warning board built from two horizontal plank halves rotated cleanly in XY
                Vector3 c = new Vector3(0.05f, 1.66f, 0.10f);
                const float r = 0.56f;
                Vector3 top = c + Vector3.up * r;
                Vector3 bot = c - Vector3.up * r;
                Vector3 lft = c - Vector3.right * r;
                Vector3 rgt = c + Vector3.right * r;
                Vector3 backOff = -Vector3.forward * 0.06f;
                b.AddFlatQuad(rgt, top, lft, bot, boardCol, boardCol, boardCol, boardCol);
                b.AddFlatQuad(lft + backOff, top + backOff, rgt + backOff, bot + backOff, boardDark, boardDark, boardDark, boardDark);
                AddOrientedBeam(b, top, rgt, 0.035f, 0.035f, barkDark, boardDark, Vector3.forward);
                AddOrientedBeam(b, rgt, bot, 0.035f, 0.035f, barkDark, boardDark, Vector3.forward);
                AddOrientedBeam(b, bot, lft, 0.035f, 0.035f, barkDark, boardDark, Vector3.forward);
                AddOrientedBeam(b, lft, top, 0.035f, 0.035f, barkDark, boardDark, Vector3.forward);
            }
            else
            {
                AddAxisBox(b, -0.56f, 0.64f, 1.32f, 1.60f, 0.06f, 0.13f, boardDark, boardCol, boardCol);
                AddAxisBox(b, -0.58f, 0.62f, 1.62f, 1.90f, 0.06f, 0.13f, boardDark, boardCol, boardCol);
            }

            // Carved low-relief CROCODILE SILHOUETTE emblem on the +Z face (pure pictorial shape, ZERO letters!).
            SetSurf(b, RealLook.RustMetal, 0.30f, false, 0.25f);
            float cy = 1.63f;
            float cz0 = 0.13f;
            float cz1 = 0.165f;
            // Snout, jaws, head, body, 4 back scutes, sweeping tail
            AddAxisBox(b,  0.14f,  0.42f, cy - 0.02f, cy + 0.06f, cz0, cz1, crocDark, crocDark, crocDark); // upper snout
            AddAxisBox(b,  0.16f,  0.38f, cy - 0.08f, cy - 0.03f, cz0, cz1, crocDark, crocDark, crocDark); // lower jaw
            AddAxisBox(b, -0.18f,  0.18f, cy - 0.09f, cy + 0.09f, cz0, cz1, crocDark, crocDark, crocDark); // body
            AddAxisBox(b, -0.38f, -0.16f, cy - 0.06f, cy + 0.04f, cz0, cz1, crocDark, crocDark, crocDark); // tail base
            AddAxisBox(b, -0.46f, -0.34f, cy - 0.02f, cy + 0.06f, cz0, cz1, crocDark, crocDark, crocDark); // upturned tail tip
            for (int sc = 0; sc < 4; sc++)
            {
                float sx = -0.22f + sc * 0.11f;
                AddAxisBox(b, sx - 0.03f, sx + 0.03f, cy + 0.08f, cy + 0.14f, cz0, cz1, crocDark, crocDark, crocDark);
            }
            // Mounting iron bolt heads
            AddAxisBox(b, 0.01f, 0.09f, 1.84f, 1.90f, 0.12f, 0.16f, ironDark, ironDark, ironDark);
            AddAxisBox(b, 0.01f, 0.09f, 1.38f, 1.44f, 0.12f, 0.16f, ironDark, ironDark, ironDark);

            SetSurf(b, 0);
            return b.ToMesh("SwampCrocSign_" + variant);
        }

        /// <summary>Carved mossy-stone / weathered-wood bayou crocodile statue resting low on a swamp bank (zero text).</summary>
        static Mesh BuildSwampCrocSculptureReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool stone = variant == 0;
            int surf = stone ? RealLook.MossyRock : RealLook.Bark;
            Color darkCol = stone ? new Color(0.20f, 0.24f, 0.17f) : new Color(0.18f, 0.16f, 0.11f);
            Color midCol  = stone ? new Color(0.36f, 0.42f, 0.28f) : new Color(0.34f, 0.30f, 0.21f);
            Color topCol  = stone ? new Color(0.46f, 0.51f, 0.34f) : new Color(0.44f, 0.40f, 0.28f);

            // Low sculpted crocodile resting along Z (-1.80 tail tip .. +1.65 snout tip).
            SetSurf(b, surf, 0.56f, false, 0.18f);
            // Torso & armored back
            AddChippedStoneBlock(b, new Vector3(0f, -0.05f, -0.10f), Vector3.forward, 0.44f, 0.46f, 0.82f, 0.78f, midCol, topCol, darkCol, 95101);
            // Tapered muscular tail curving slightly sideways
            AddChippedStoneBlock(b, new Vector3(0.08f, -0.05f, -1.12f), new Vector3(-0.18f, 0f, 0.98f), 0.28f, 0.34f, 0.54f, 0.72f, midCol, topCol, darkCol, 95119);
            AddChippedStoneBlock(b, new Vector3(0.28f, -0.04f, -1.78f), new Vector3(-0.34f, 0f, 0.94f), 0.16f, 0.22f, 0.42f, 0.65f, midCol, topCol, darkCol, 95131);
            // Skull, brow ridges & long tapering snout (+Z)
            AddChippedStoneBlock(b, new Vector3(0f, 0.02f, 0.82f), Vector3.forward, 0.32f, 0.38f, 0.32f, 0.80f, midCol, topCol, darkCol, 95147);
            AddChippedStoneBlock(b, new Vector3(0f, 0.04f, 1.38f), Vector3.forward, 0.20f, 0.22f, 0.44f, 0.70f, midCol, topCol, darkCol, 95161);
            // Twin raised brow ridges
            for (int sx = -1; sx <= 1; sx += 2)
                AddAxisBox(b, sx * 0.16f - 0.07f, sx * 0.16f + 0.07f, 0.36f, 0.47f, 0.74f, 0.96f, darkCol, topCol, topCol);
            // Armored dorsal scute ridges along spine
            for (int sc = 0; sc < 6; sc++)
            {
                float sz = -1.25f + sc * 0.38f;
                AddAxisBox(b, -0.08f, 0.08f, 0.30f, 0.46f + (sc == 3 ? 0.04f : 0f), sz - 0.10f, sz + 0.10f, darkCol, topCol, topCol);
            }
            // Four splayed sturdy legs planted in mud
            for (int sx = -1; sx <= 1; sx += 2)
            {
                AddOrientedBeam(b, new Vector3(sx * 0.36f, 0.22f,  0.42f), new Vector3(sx * 0.68f, -0.08f,  0.54f), 0.11f, 0.11f, darkCol, midCol, Vector3.up);
                AddOrientedBeam(b, new Vector3(sx * 0.38f, 0.22f, -0.58f), new Vector3(sx * 0.72f, -0.08f, -0.52f), 0.12f, 0.12f, darkCol, midCol, Vector3.up);
            }

            SetSurf(b, 0);
            return b.ToMesh("SwampCrocSculpture_" + variant);
        }

        /// <summary>Low sculpted wet Mud bank hummock with emerging cypress knee roots (Croc Creek).</summary>
        static Mesh BuildSwampMudBankReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95300 + variant * 197;
            var rng = new System.Random(seed);

            Color mudDark = new Color(0.16f, 0.14f, 0.10f);
            Color mudMid  = new Color(0.28f, 0.25f, 0.19f);
            Color mossTop = new Color(0.26f, 0.34f, 0.18f);
            Color barkWet = new Color(0.15f, 0.13f, 0.09f);
            Color barkMid = new Color(0.36f, 0.31f, 0.23f);

            // Low elongated wet mud bar emerging gently from brown water
            float rx = 1.85f + variant * 0.35f;
            float rz = 1.25f + (variant % 2) * 0.35f;
            const int segs = 10;
            var rim = new Vector3[segs];
            var top = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                float wob = 0.86f + 0.28f * SceneryNoise.Hash(j, seed, 11);
                rim[j] = new Vector3(Mathf.Cos(a) * rx * wob, -0.26f, Mathf.Sin(a) * rz * wob);
                top[j] = new Vector3(Mathf.Cos(a) * rx * 0.56f * wob, 0.16f + 0.08f * SceneryNoise.Hash(j, seed, 23), Mathf.Sin(a) * rz * 0.56f * wob);
            }
            Vector3 crown = new Vector3(0f, 0.28f, 0f);
            SetSurf(b, RealLook.Mud, 0.62f, false, 0.30f);
            for (int j = 0; j < segs; j++)
            {
                int jn = (j + 1) % segs;
                b.AddFlatQuad(rim[j], top[j], top[jn], rim[jn], mudDark, mudMid, mudMid, mudDark, normalUpBias: 0.35f);
                b.AddFlatTriangle(crown, top[jn], top[j], variant == 2 ? mossTop : mudMid, mudMid, mudMid, normalUpBias: 0.55f);
            }

            // 3-4 gnarled cypress knee roots poking straight up out of the mud bank!
            int knees = 3 + (variant & 1);
            for (int k = 0; k < knees; k++)
            {
                float a = k * 2.15f + variant;
                float d = SceneryNoise.Range(rng, 0.35f, 1.05f);
                float kh = SceneryNoise.Range(rng, 0.45f, 0.92f);
                Vector3 kb = new Vector3(Mathf.Cos(a) * d, -0.10f, Mathf.Sin(a) * d * 0.7f);
                Vector3 km = kb + new Vector3(SceneryNoise.Range(rng, -0.06f, 0.06f), kh * 0.55f, SceneryNoise.Range(rng, -0.06f, 0.06f));
                Vector3 kt = km + new Vector3(SceneryNoise.Range(rng, -0.04f, 0.04f), kh * 0.45f, SceneryNoise.Range(rng, -0.04f, 0.04f));
                RealPlants.AddBarkLimb(b, new[] { kb, km, kt }, new[] { 0.14f, 0.10f, 0.035f }, 5,
                    RealLook.Bark, barkMid, barkWet, seed + 50 + k * 29, 0.12f, 0.42f, 0.14f);
            }

            SetSurf(b, 0);
            return b.ToMesh("SwampMudBank_" + variant);
        }

        /// <summary>Small warm lantern glass core used with RealLook.Glow on misty Forest cabins &amp; Swamp stilt shacks.</summary>
        static Mesh BuildPorchLanternBulbReal()
        {
            var b = new SceneryMeshBuilder();
            Color warm = Color.white;
            SetSurf(b, 0, 0f, false, 0f);
            AddWrappedCylinder(b, new Vector3(0f, -0.14f, 0f), new Vector3(0f, 0.14f, 0f), 0.085f, 0.105f, 6, warm, warm, true, true);
            return b.ToMesh("PorchLanternBulb");
        }

        /// <summary>Small natural brown/ochre/umber woodland mushrooms (zero red toy caps) for Pine Hollow roadside.</summary>
        static Mesh BuildForestMushroomClusterReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95500 + variant * 193;
            var rng = new System.Random(seed);

            Color stemBot = new Color(0.42f, 0.37f, 0.28f);
            Color stemTop = new Color(0.70f, 0.65f, 0.54f);
            Color gillCol = new Color(0.46f, 0.39f, 0.29f);

            Color capDark, capMid, capTop;
            if (variant == 0)
            {
                // Chestnut-brown penny bun / boletus
                capDark = new Color(0.24f, 0.15f, 0.09f);
                capMid  = new Color(0.40f, 0.26f, 0.16f);
                capTop  = new Color(0.50f, 0.35f, 0.22f);
            }
            else if (variant == 1)
            {
                // Warm earthy ochre woodland mushrooms
                capDark = new Color(0.32f, 0.23f, 0.13f);
                capMid  = new Color(0.52f, 0.40f, 0.23f);
                capTop  = new Color(0.62f, 0.50f, 0.31f);
            }
            else
            {
                // Dark umber forest-floor cluster
                capDark = new Color(0.18f, 0.14f, 0.10f);
                capMid  = new Color(0.33f, 0.26f, 0.18f);
                capTop  = new Color(0.44f, 0.36f, 0.26f);
            }

            int count = 4 + (variant % 2);
            for (int m = 0; m < count; m++)
            {
                float a = m * 2.18f + variant * 0.7f + SceneryNoise.Range(rng, -0.25f, 0.25f);
                float dist = m == 0 ? 0f : SceneryNoise.Range(rng, 0.11f, 0.32f);
                float h = m == 0 ? SceneryNoise.Range(rng, 0.17f, 0.23f) : SceneryNoise.Range(rng, 0.09f, 0.16f);
                float capR = m == 0 ? SceneryNoise.Range(rng, 0.10f, 0.14f) : SceneryNoise.Range(rng, 0.055f, 0.095f);
                float stemR = capR * 0.32f;
                float leanX = SceneryNoise.Range(rng, -0.04f, 0.04f);
                float leanZ = SceneryNoise.Range(rng, -0.04f, 0.04f);

                Vector3 basePos = new Vector3(Mathf.Cos(a) * dist, -0.03f, Mathf.Sin(a) * dist);
                Vector3 capBot = basePos + new Vector3(leanX, h, leanZ);
                Vector3 capApex = capBot + new Vector3(leanX * 0.2f, capR * 0.62f, leanZ * 0.2f);

                SetSurf(b, RealLook.WornPlaster, 0.28f, false, 0.18f);
                AddWrappedCylinder(b, basePos, capBot + Vector3.up * 0.01f, stemR * 1.25f, stemR * 0.85f, 5, stemBot, stemTop, false, false);

                // Low irregular organic mushroom cap (5-sided dome + dark underside gills).
                const int segs = 5;
                var rim = new Vector3[segs];
                var shd = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float ca = (j / (float)segs) * (Mathf.PI * 2f) + m * 0.5f;
                    float wob = 0.88f + 0.24f * SceneryNoise.Hash(m * 11 + j, seed, 7);
                    Vector3 d = new Vector3(Mathf.Cos(ca), 0f, Mathf.Sin(ca));
                    rim[j] = capBot + d * (capR * wob) + Vector3.up * ((SceneryNoise.Hash(m * 13 + j, seed, 17) - 0.5f) * 0.016f);
                    shd[j] = capBot + d * (capR * 0.55f * wob) + Vector3.up * (capR * 0.44f);
                }

                SetSurf(b, RealLook.Leather, 0.34f, false, 0.14f);
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    b.AddFlatQuad(rim[j], shd[j], shd[jn], rim[jn], capDark, capMid, capMid, capDark);
                    b.AddFlatTriangle(capApex, shd[jn], shd[j], capTop, capMid, capMid);
                    // Underside gill ring facing downward (-Y)
                    b.AddFlatTriangle(capBot, rim[j], rim[jn], gillCol, gillCol, gillCol);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("ForestMushroom_" + variant);
        }

        /// <summary>Exposed gnarled PineBark surface root claw gripping the woodland soil (Pine Hollow).</summary>
        static Mesh BuildForestRootClawReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95700 + variant * 179;
            var rng = new System.Random(seed);

            Color barkDark = new Color(0.17f, 0.12f, 0.08f);
            Color barkMid  = new Color(0.36f, 0.27f, 0.18f);
            Color mossCol  = new Color(0.28f, 0.39f, 0.19f);

            int roots = variant == 0 ? 3 : 2;
            for (int r = 0; r < roots; r++)
            {
                float az = (r / (float)roots) * (Mathf.PI * 1.45f) - 0.6f + variant * 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                float len = SceneryNoise.Range(rng, 1.35f, 2.25f);
                float archH = SceneryNoise.Range(rng, 0.20f, 0.36f);
                float bend = SceneryNoise.Range(rng, -0.28f, 0.28f);

                Vector3 p0 = -dir * 0.18f + Vector3.up * 0.16f;
                Vector3 p1 = dir * (len * 0.35f) + side * (bend * 0.6f) + Vector3.up * archH;
                Vector3 p2 = dir * (len * 0.72f) + side * bend + Vector3.up * (archH * 0.45f);
                Vector3 p3 = dir * len + side * (bend * 0.7f) - Vector3.up * 0.22f;

                RealPlants.AddBarkLimb(b, new[] { p0, p1, p2, p3 }, new[] { 0.19f, 0.14f, 0.09f, 0.035f },
                    segs: 5, RealLook.PineBark, barkMid, barkDark, seed + r * 37,
                    rootFlareAmp: 0.12f, baseShade: 0.30f, topShade: 0.34f, tintStrength: 0.56f);
            }

            // Small mossy hump nestled in the root crotch
            SetSurf(b, RealLook.MossyRock, 0.60f, false, 0.16f);
            AddChippedStoneBlock(b, new Vector3(0.05f, -0.06f, 0.05f), Vector3.forward,
                0.28f, 0.22f, 0.30f, 0.72f, mossCol, mossCol, barkDark, seed + 191);

            SetSurf(b, 0);
            return b.ToMesh("ForestRootClaw_" + variant);
        }

        /// <summary>Snapped crooked dead pine branch with side twigs lying on the woodland floor (Pine Hollow).</summary>
        static Mesh BuildForestFallenBranchReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 95900 + variant * 151;
            var rng = new System.Random(seed);

            Color barkDark = new Color(0.18f, 0.13f, 0.09f);
            Color barkMid  = new Color(0.39f, 0.30f, 0.20f);

            float len = SceneryNoise.Range(rng, 1.35f, 2.25f);
            float crook = SceneryNoise.Range(rng, -0.26f, 0.26f);
            Vector3 p0 = new Vector3(-0.04f, 0.06f, -len * 0.5f);
            Vector3 p1 = new Vector3(crook,  0.10f, -len * 0.06f);
            Vector3 p2 = new Vector3(-crook * 0.5f, 0.07f, len * 0.5f);

            RealPlants.AddBarkLimb(b, new[] { p0, p1, p2 }, new[] { 0.095f, 0.068f, 0.028f },
                segs: 5, RealLook.PineBark, barkMid, barkDark, seed,
                rootFlareAmp: 0f, baseShade: 0.26f, topShade: 0.18f, tintStrength: 0.54f);

            // Forked side snag twig
            Vector3 fDir = new Vector3(variant == 1 ? -0.78f : 0.78f, 0.32f, 0.54f).normalized;
            float fLen = SceneryNoise.Range(rng, 0.55f, 0.92f);
            RealPlants.AddBarkLimb(b, new[] { p1, p1 + fDir * fLen }, new[] { 0.052f, 0.018f },
                segs: 4, RealLook.PineBark, barkMid, barkDark, seed + 43,
                rootFlareAmp: 0f, baseShade: 0.22f, topShade: 0.14f, tintStrength: 0.54f);

            if (variant == 2)
            {
                Vector3 f2 = new Vector3(-0.66f, 0.24f, -0.52f).normalized;
                RealPlants.AddBarkLimb(b, new[] { p1, p1 + f2 * 0.62f }, new[] { 0.045f, 0.016f },
                    segs: 4, RealLook.PineBark, barkMid, barkDark, seed + 89,
                    rootFlareAmp: 0f, baseShade: 0.24f, topShade: 0.14f, tintStrength: 0.54f);
            }

            SetSurf(b, 0);
            return b.ToMesh("ForestFallenBranch_" + variant);
        }

        /// <summary>Small natural cluster of fallen brown spruce/pine cones on the forest floor.</summary>
        static Mesh BuildForestPineConeClusterReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 96100 + variant * 137;
            var rng = new System.Random(seed);

            Color coneDark = new Color(0.24f, 0.15f, 0.09f);
            Color coneMid  = new Color(0.40f, 0.26f, 0.15f);
            Color coneTip  = new Color(0.50f, 0.35f, 0.21f);

            SetSurf(b, RealLook.Bark, 0.44f, false, 0.18f);
            int cones = 4 + (variant & 1);
            for (int c = 0; c < cones; c++)
            {
                float a = c * 1.85f + variant * 0.9f;
                float d = c == 0 ? 0.04f : SceneryNoise.Range(rng, 0.14f, 0.42f);
                float yaw = SceneryNoise.Range(rng, 0f, Mathf.PI * 2f);
                Vector3 axis = new Vector3(Mathf.Cos(yaw), 0.14f, Mathf.Sin(yaw)).normalized;
                Vector3 center = new Vector3(Mathf.Cos(a) * d, 0.045f, Mathf.Sin(a) * d);
                float halfL = SceneryNoise.Range(rng, 0.055f, 0.082f);
                float midR  = halfL * 0.62f;

                Vector3 pBack = center - axis * halfL;
                Vector3 pMid  = center - axis * (halfL * 0.12f);
                Vector3 pTip  = center + axis * halfL;

                AddWrappedCylinder(b, pBack, pMid, midR * 0.45f, midR, 5, coneDark, coneMid, false, true);
                AddWrappedCylinder(b, pMid,  pTip, midR, midR * 0.20f, 5, coneMid, coneTip, true, false);
            }

            SetSurf(b, 0);
            return b.ToMesh("ForestPineCones_" + variant);
        }

        /// <summary>Compact cluster of 2-4 low half-buried mossy woodland floor stones (Pine Hollow roadside).</summary>
        static Mesh BuildForestMossyStoneClusterReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 96300 + variant * 163;
            var rng = new System.Random(seed);

            Color rockDark = new Color(0.19f, 0.20f, 0.18f);
            Color rockMid  = new Color(0.41f, 0.42f, 0.39f);
            Color mossMid  = new Color(0.28f, 0.39f, 0.20f);
            Color mossTop  = new Color(0.36f, 0.46f, 0.24f);

            int stones = 2 + (variant % 3);
            for (int s = 0; s < stones; s++)
            {
                float a = s * 2.25f + variant;
                float d = s == 0 ? 0f : SceneryNoise.Range(rng, 0.32f, 0.68f);
                float hw = s == 0 ? SceneryNoise.Range(rng, 0.24f, 0.36f) : SceneryNoise.Range(rng, 0.14f, 0.24f);
                float h  = hw * SceneryNoise.Range(rng, 0.58f, 0.88f);
                float hl = hw * SceneryNoise.Range(rng, 0.85f, 1.35f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * d, -0.08f, Mathf.Sin(a) * d);
                Vector3 fwd = new Vector3(Mathf.Cos(a + 0.7f), 0f, Mathf.Sin(a + 0.7f));

                SetSurf(b, (s & 1) == 0 ? RealLook.MossyRock : RealLook.StoneBlock, 0.58f, false, 0.20f);
                AddChippedStoneBlock(b, pos, fwd, hw, h, hl, 0.74f,
                    (s & 1) == 0 ? mossMid : rockMid, (s & 1) == 0 ? mossTop : mossMid, rockDark, seed + s * 29);
            }

            SetSurf(b, 0);
            return b.ToMesh("ForestMossyStones_" + variant);
        }

        /// <summary>Tight cluster of freshly dug crumbly dark topsoil molehills for English meadow slopes.</summary>
        static Mesh BuildMeadowMolehillClusterReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 96500 + variant * 199;
            var rng = new System.Random(seed);

            Color soilDark  = new Color(0.20f, 0.15f, 0.10f);
            Color soilMid   = new Color(0.31f, 0.24f, 0.17f);
            Color soilCrown = new Color(0.38f, 0.30f, 0.21f);

            SetSurf(b, RealLook.StonyDirt, 0.46f, false, 0.28f);
            int mounds = 3 + (variant & 1);
            for (int m = 0; m < mounds; m++)
            {
                float a = m * 2.15f + variant * 1.1f;
                float d = m == 0 ? 0f : SceneryNoise.Range(rng, 0.65f, 1.65f);
                float r = SceneryNoise.Range(rng, 0.24f, 0.38f);
                float h = SceneryNoise.Range(rng, 0.14f, 0.23f);
                Vector3 c = new Vector3(Mathf.Cos(a) * d, -0.05f, Mathf.Sin(a) * d);

                const int segs = 6;
                var rim = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float ca = (j / (float)segs) * (Mathf.PI * 2f);
                    float wob = 0.85f + 0.30f * SceneryNoise.Hash(m * 13 + j, seed, 11);
                    rim[j] = c + new Vector3(Mathf.Cos(ca) * r * wob, 0f, Mathf.Sin(ca) * r * wob);
                }
                Vector3 apex = c + new Vector3(SceneryNoise.Range(rng, -0.04f, 0.04f), h, SceneryNoise.Range(rng, -0.04f, 0.04f));
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    // Outward/upward winding matching BuildSwampMudBankReal: (apex, rim[jn], rim[j])
                    b.AddFlatTriangle(apex, rim[jn], rim[j], soilCrown, soilDark, soilMid, normalUpBias: 0.30f);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("MeadowMolehills_" + variant);
        }

        /// <summary>Low weathered half-buried limestone field stones for English meadow slopes &amp; sheep paths.</summary>
        static Mesh BuildMeadowFieldStoneClusterReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 96700 + variant * 173;
            var rng = new System.Random(seed);

            Color stoneDark = new Color(0.28f, 0.29f, 0.24f);
            Color stoneMid  = new Color(0.58f, 0.56f, 0.49f);
            Color mossTop   = new Color(0.46f, 0.51f, 0.36f);

            int count = 2 + (variant & 1);
            for (int s = 0; s < count; s++)
            {
                float a = s * 2.4f + variant;
                float d = s == 0 ? 0f : SceneryNoise.Range(rng, 0.42f, 0.88f);
                float hw = s == 0 ? SceneryNoise.Range(rng, 0.28f, 0.44f) : SceneryNoise.Range(rng, 0.16f, 0.26f);
                float h  = hw * SceneryNoise.Range(rng, 0.45f, 0.72f);
                float hl = hw * SceneryNoise.Range(rng, 0.90f, 1.45f);
                Vector3 pos = new Vector3(Mathf.Cos(a) * d, -0.08f, Mathf.Sin(a) * d);
                Vector3 fwd = new Vector3(Mathf.Cos(a + 0.9f), 0f, Mathf.Sin(a + 0.9f));

                SetSurf(b, s == 0 ? RealLook.StoneBlock : RealLook.MossyRock, 0.58f, false, 0.18f);
                AddChippedStoneBlock(b, pos, fwd, hw, h, hl, 0.78f, stoneMid, s == 0 ? stoneMid : mossTop, stoneDark, seed + s * 31);
            }

            SetSurf(b, 0);
            return b.ToMesh("MeadowFieldStones_" + variant);
        }

        /// <summary>Exposed arched cypress/mangrove root tangle &amp; knees wading directly in shallow swamp water.</summary>
        static Mesh BuildSwampWaterRootsReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 96900 + variant * 211;
            var rng = new System.Random(seed);

            Color barkWet = new Color(0.12f, 0.11f, 0.08f);
            Color barkMid = new Color(0.34f, 0.30f, 0.22f);

            // 3-4 arched stilt-root loops rising out of mud/water & plunging back down
            int arches = 3 + (variant % 2);
            for (int r = 0; r < arches; r++)
            {
                float az = (r / (float)arches) * (Mathf.PI * 2f) + variant * 0.65f + SceneryNoise.Range(rng, -0.25f, 0.25f);
                Vector3 dir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                float reach = SceneryNoise.Range(rng, 0.95f, 1.65f);
                float peakH = SceneryNoise.Range(rng, 0.42f, 0.88f);

                Vector3 p0 = dir * 0.12f - Vector3.up * 0.28f;
                Vector3 p1 = dir * (reach * 0.38f) + Vector3.up * peakH;
                Vector3 p2 = dir * (reach * 0.76f) + Vector3.up * (peakH * 0.62f);
                Vector3 p3 = dir * reach - Vector3.up * 0.34f;

                RealPlants.AddBarkLimb(b, new[] { p0, p1, p2, p3 }, new[] { 0.13f, 0.105f, 0.085f, 0.06f },
                    segs: 4, RealLook.Bark, barkMid, barkWet, seed + r * 41,
                    rootFlareAmp: 0f, baseShade: 0.48f, topShade: 0.48f, tintStrength: 0.56f);
            }

            // 2-3 knobby vertical cypress knees standing nearby in the shallow water
            int knees = 2 + (variant == 2 ? 1 : 0);
            for (int k = 0; k < knees; k++)
            {
                float a = k * 2.3f + variant * 1.2f + 0.5f;
                float d = SceneryNoise.Range(rng, 0.48f, 1.15f);
                float kh = SceneryNoise.Range(rng, 0.40f, 0.82f);
                Vector3 kb = new Vector3(Mathf.Cos(a) * d, -0.24f, Mathf.Sin(a) * d);
                Vector3 km = kb + new Vector3(SceneryNoise.Range(rng, -0.05f, 0.05f), kh * 0.58f, SceneryNoise.Range(rng, -0.05f, 0.05f));
                Vector3 kt = km + new Vector3(SceneryNoise.Range(rng, -0.04f, 0.04f), kh * 0.42f, SceneryNoise.Range(rng, -0.04f, 0.04f));
                RealPlants.AddBarkLimb(b, new[] { kb, km, kt }, new[] { 0.12f, 0.085f, 0.032f },
                    segs: 4, RealLook.Bark, barkMid, barkWet, seed + 200 + k * 29,
                    rootFlareAmp: 0.10f, baseShade: 0.48f, topShade: 0.16f, tintStrength: 0.56f);
            }

            SetSurf(b, 0);
            return b.ToMesh("SwampWaterRoots_" + variant);
        }

        /// <summary>Half-submerged weathered &amp; waterlogged dead bayou branch resting in mud/water.</summary>
        static Mesh BuildSwampDeadBranchReal(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 97100 + variant * 167;
            var rng = new System.Random(seed);

            Color wetDark  = new Color(0.14f, 0.12f, 0.09f);
            Color paleTwig = new Color(0.49f, 0.46f, 0.39f);

            float len = SceneryNoise.Range(rng, 1.55f, 2.45f);
            Vector3 p0 = new Vector3(-0.08f, -0.10f, -len * 0.50f);
            Vector3 p1 = new Vector3(variant == 0 ? 0.16f : -0.16f, 0.14f, -len * 0.04f);
            Vector3 p2 = new Vector3(-0.05f, 0.28f, len * 0.50f);

            RealPlants.AddBarkLimb(b, new[] { p0, p1, p2 }, new[] { 0.10f, 0.072f, 0.025f },
                segs: 4, RealLook.Bark, paleTwig, wetDark, seed,
                rootFlareAmp: 0f, baseShade: 0.46f, topShade: 0.14f, tintStrength: 0.48f);

            Vector3 forkDir = new Vector3(variant == 0 ? -0.72f : 0.72f, 0.42f, 0.55f).normalized;
            RealPlants.AddBarkLimb(b, new[] { p1, p1 + forkDir * 0.85f }, new[] { 0.052f, 0.018f },
                segs: 4, RealLook.Bark, paleTwig, wetDark, seed + 53,
                rootFlareAmp: 0f, baseShade: 0.32f, topShade: 0.12f, tintStrength: 0.48f);

            SetSurf(b, 0);
            return b.ToMesh("SwampDeadBranch_" + variant);
        }
    }
}
