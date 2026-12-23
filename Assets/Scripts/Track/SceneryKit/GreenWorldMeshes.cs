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
                mesh.name = "GreenWorld_" + key;
                Cache[key] = mesh;
            }
            return mesh;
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
        public static Mesh MangroveTree(int variant) => LightWorldHelper.IsLight ? MangroveTreeFar(variant) : GetOrCreate("MangroveTree_" + Mod(variant, 4), () => BuildMangroveTree(Mod(variant, 4)));
        public static Mesh MangroveTreeFar(int variant) => GetOrCreate("MangroveTreeFar_" + Mod(variant, 3), () => BuildMangroveTreeFar(Mod(variant, 3)));
        public static Mesh HalfSunkLog(int variant) => GetOrCreate("HalfSunkLog_" + Mod(variant, 3), () => BuildHalfSunkLog(Mod(variant, 3)));
        public static Mesh SwampLogBridge(int variant) => GetOrCreate("SwampLogBridge_" + Mod(variant, 2), () => BuildSwampLogBridge(Mod(variant, 2)));
        public static Mesh SwampBoardwalkSegment(int variant) => GetOrCreate("SwampBoardwalk_" + Mod(variant, 3), () => BuildSwampBoardwalkSegment(Mod(variant, 3)));
        public static Mesh StiltShack(int variant) => GetOrCreate("StiltShack_" + Mod(variant, 2), () => BuildStiltShack(Mod(variant, 2)));
        public static Mesh DeadSnag(int variant) => GetOrCreate("DeadSnag_" + Mod(variant, 3), () => BuildDeadSnag(Mod(variant, 3)));
        public static Mesh HangingMossCurtain(int variant) => GetOrCreate("HangingMoss_" + Mod(variant, 2), () => BuildHangingMossCurtain(Mod(variant, 2)));
        public static Mesh LilyPadCluster(int variant) => GetOrCreate("LilyPadCluster_" + Mod(variant, 3), () => BuildLilyPadCluster(Mod(variant, 3)));

        // ---- SunnyMeadow ----
        public static Mesh StoneCottage(int variant) => GetOrCreate("StoneCottage_" + Mod(variant, 2), () => BuildStoneCottage(Mod(variant, 2)));
        public static Mesh StoneWallSegment(int variant) => GetOrCreate("StoneWallSeg_" + Mod(variant, 3), () => BuildStoneWallSegment(Mod(variant, 3)));
        public static Mesh PicnicSet(int variant) => GetOrCreate("PicnicSet_" + Mod(variant, 2), () => BuildPicnicSet(Mod(variant, 2)));
        public static Mesh MeadowDuck(int variant) => GetOrCreate("MeadowDuck_" + Mod(variant, 2), () => BuildMeadowDuck(Mod(variant, 2)));
        public static Mesh MeadowWellOrBench(int variant) => GetOrCreate("MeadowWellOrBench_" + Mod(variant, 2), () => BuildMeadowWellOrBench(Mod(variant, 2)));

        // =====================================================================================
        //  SHARED WATER SURFACE MESH BUILDERS (ponds & decorative woodland stream)
        // =====================================================================================

        public static Mesh BuildPondWaterMesh(GreenWorldLayout.PondSite pond, int seed)
        {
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

                    int v00 = GetOrEmitWaterVert(i00, ix, iz, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs);
                    int v10 = GetOrEmitWaterVert(i10, ix + 1, iz, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs);
                    int v01 = GetOrEmitWaterVert(i01, ix, iz + 1, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs);
                    int v11 = GetOrEmitWaterVert(i11, ix + 1, iz + 1, minX, minZ, dxStep, dzStep, wy, remap, verts, norms, uvs);

                    // Verified upward (+Y) winding matching TrackTerrain.BuildChunkMesh.
                    tris.Add(v00); tris.Add(v01); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v10);
                }
            }

            if (tris.Count == 0) return null;

            var mesh = new Mesh { name = "SwampWaterNetwork" };
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static int GetOrEmitWaterVert(int gridIdx, int ix, int iz, float minX, float minZ,
                                      float dxStep, float dzStep, float[] wy, int[] remap,
                                      List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs)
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
            return vIdx;
        }

        // =====================================================================================
        //  1. FARM SET — Barn, Silo, Hay Bales, Windmill, Water Pump, Tractor Cart, Fences, Scarecrow
        // =====================================================================================

        static Mesh BuildRedBarn(int variant)
        {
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
            var b = new SceneryMeshBuilder();
            Color woodSun = new Color(0.52f, 0.40f, 0.28f);
            Color woodDark = Palette.Darker(woodSun, 0.45f);
            AddAxisBox(b, -0.10f, 0.10f, -0.35f, 1.34f, -0.10f, 0.10f, woodDark, woodSun, Palette.Lighter(woodSun, 0.10f));
            return b.ToMesh("SplitRailEndPost");
        }

        static Mesh BuildPicketFence(int variant)
        {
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
            var b = new SceneryMeshBuilder();
            Color whiteSun = new Color(0.90f, 0.89f, 0.84f);
            Color whiteMid = new Color(0.80f, 0.79f, 0.73f);
            Color baseAO   = new Color(0.52f, 0.51f, 0.45f);
            AddAxisBox(b, -0.09f, 0.09f, -0.30f, 1.26f, -0.09f, 0.09f, baseAO, whiteMid, whiteSun);
            return b.ToMesh("PicketEndPost");
        }

        static Mesh BuildScarecrow(int variant)
        {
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
    }
}
