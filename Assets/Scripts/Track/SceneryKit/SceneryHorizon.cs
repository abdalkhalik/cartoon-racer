using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Builds a low-poly two-layer 3D ring of distant mesa and mountain silhouettes ~350-550 m out,
    /// lighter and hazier with distance so the sky never meets a flat edge and linear fog blends it
    /// seamlessly into the horizon.
    /// </summary>
    public static class SceneryHorizon
    {
        public static GameObject Build(Transform sceneryRoot, TrackDefinition def,
                                       TrackField field, Material sceneryMat)
        {
            GameObject ring = Raise(sceneryRoot, def, field, sceneryMat);
            if (ring) FitBackdrop(ring.transform,field);
            SceneryChunks.AddLong(ring); // only the mountains in front of the camera need to be drawn
            return ring;
        }

        // The old maximum skyline radii predate the long routes. On some bends the
        // camera passed through the distant tree cards. Fit to the whole driveable
        // loop, including shortcuts, before the renderer divides it into chunks.
        static void FitBackdrop(Transform ring, TrackField field)
        {
            var center = field.TrackMid;
            center.y = 0;
            float nearestSq = float.PositiveInfinity;
            var points = new List<Vector3>();
            foreach (var piece in ring.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = piece.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                var matrix = ring.worldToLocalMatrix * piece.transform.localToWorldMatrix;
                mesh.GetVertices(points);
                foreach (var point in points)
                {
                    var d = matrix.MultiplyPoint3x4(point) - center;
                    nearestSq = Mathf.Min(nearestSq, d.x*d.x + d.z*d.z);
                }
            }
            float radius = Mathf.Sqrt(nearestSq);
            if (radius < 1 || float.IsInfinity(radius)) return;
            const float buffer = 82f;
            float scale = Mathf.Max(1f,(field.RoadRadius + buffer) / radius);
            ring.localScale = new Vector3(scale,1,scale);
            ring.localPosition = center * (1-scale);
#if UNITY_STANDALONE || UNITY_EDITOR
            if (AutoShot.RaceAudit)
                Debug.Log($"BACKDROP {field.TrackName} road={field.RoadRadius:F1} near={radius:F1} scale={scale:F3} margin={radius*scale-field.RoadRadius:F1}");
#endif
        }

        static GameObject Raise(Transform sceneryRoot, TrackDefinition def,
                                TrackField field, Material sceneryMat)
        {
            if (field == null) return null;
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealHorizon(sceneryRoot, def, field, sceneryMat);
            if (def.Theme == TrackTheme.Riverside)
                return BuildRiversideSkyline(sceneryRoot, def, field, sceneryMat);
            if (def.Theme == TrackTheme.SunnyMeadow || def.Theme == TrackTheme.Forest
                || def.Theme == TrackTheme.Farm || def.Theme == TrackTheme.Swamp)
                return BuildGreenWorldHorizon(sceneryRoot, def, field, sceneryMat);
            if (def.Theme == TrackTheme.Dunes || def.Theme == TrackTheme.Beach
                || def.Theme == TrackTheme.Glacier || def.Theme == TrackTheme.Volcano)
                return BuildBiomeHorizon(sceneryRoot, def, field, sceneryMat);
            if (def.Theme == TrackTheme.CandyCanyon || def.Theme == TrackTheme.RobotFactory
                || def.Theme == TrackTheme.NeonCity || def.Theme == TrackTheme.Mine)
                return BuildFantasyHorizon(sceneryRoot, def, field, sceneryMat);

            Vector3 mid = field.TrackMid;
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            // Keep both rings comfortably around 350-550 m from the track centre (200-310 m beyond the loop).
            float innerRx = Mathf.Clamp(halfSpanX + 205f, 355f, 455f);
            float innerRz = Mathf.Clamp(halfSpanZ + 215f, 345f, 435f);
            float outerRx = Mathf.Clamp(halfSpanX + 285f, 445f, 545f);
            float outerRz = Mathf.Clamp(halfSpanZ + 295f, 435f, 535f);

            int seed = (def.Name != null ? def.Name.GetHashCode() : 31) ^ ((int)def.Theme * 3571);
            bool isMesa = def.Theme == TrackTheme.Mesa;

            Color horizonHaze = isMesa
                ? new Color(0.84f, 0.75f, 0.74f) // pale dusty violet-peach atmospheric distance haze
                : Palette.Lighter(def.Sky, 0.22f);

            Color innerLow  = isMesa ? new Color(0.55f, 0.30f, 0.25f) : Color.Lerp(def.GroundAlt, horizonHaze, 0.35f);
            Color innerMid  = isMesa ? new Color(0.71f, 0.47f, 0.36f) : Color.Lerp(def.Ground, horizonHaze, 0.42f);
            Color innerHigh = isMesa ? new Color(0.57f, 0.32f, 0.28f) : Color.Lerp(def.GroundAlt, horizonHaze, 0.48f);

            Color outerHaze = isMesa ? new Color(0.76f, 0.69f, 0.76f) : horizonHaze;
            Color outerLow  = Color.Lerp(innerLow, outerHaze, 0.55f);
            Color outerMid  = Color.Lerp(innerMid, outerHaze, 0.60f);
            Color outerHigh = Color.Lerp(innerHigh, outerHaze, 0.66f);

            var builder = new SceneryMeshBuilder();
            float baseY = field.SlabTopY - 12f;

            AddSilhouetteRing(builder, mid, baseY, innerRx, innerRz,
                segments: 68, minHeight: 26f, maxHeight: 74f, ridgeDepth: 48f,
                mesaPlateauBias: isMesa ? 0.72f : 0.25f,
                innerLow, innerMid, innerHigh, seed);

            AddSilhouetteRing(builder, mid, baseY - 6f, outerRx, outerRz,
                segments: 64, minHeight: 48f, maxHeight: 118f, ridgeDepth: 62f,
                mesaPlateauBias: isMesa ? 0.58f : 0.20f,
                outerLow, outerMid, outerHigh, seed + 409);

            Mesh mesh = builder.ToMesh("HorizonRing_" + def.Theme);
            var go = CartoonRacer.Build.MeshObject("HorizonRing", sceneryRoot, mesh, sceneryMat, false);
            go.isStatic = true;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (LightWorldHelper.IsLight) mr.receiveShadows = false;
            }
            return go;
        }

        /// <summary>
        /// Two-layer 3D atmospheric horizon ring tailored for each green world:
        ///   - SunnyMeadow: soft rolling emerald-sage pastoral hills &amp; hazy blue countryside downs.
        ///   - Forest: serrated pine-treeline silhouettes backed by misty blue-spruce mountain ridges.
        ///   - Farm: broad gentle golden-green rolling hills fading into warm late-afternoon haze.
        ///   - Swamp: low misty cypress-treeline bayou ring melting smoothly into humid swamp fog.
        /// </summary>
        static GameObject BuildGreenWorldHorizon(Transform sceneryRoot, TrackDefinition def,
                                                 TrackField field, Material sceneryMat)
        {
            Vector3 mid = field.TrackMid;
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            float innerRx = Mathf.Clamp(halfSpanX + 195f, 345f, 445f);
            float innerRz = Mathf.Clamp(halfSpanZ + 205f, 335f, 425f);
            float outerRx = innerRx + 85f;
            float outerRz = innerRz + 85f;

            int seed = (def.Name != null ? def.Name.GetHashCode() : 53) ^ ((int)def.Theme * 4219);
            var builder = new SceneryMeshBuilder();
            float baseY = field.SlabTopY - 10f;

            if (def.Theme == TrackTheme.SunnyMeadow)
            {
                Color inLow  = new Color(0.21f, 0.36f, 0.19f);
                Color inMid  = new Color(0.30f, 0.44f, 0.24f);
                Color inHigh = new Color(0.40f, 0.52f, 0.30f);
                Color outLow  = new Color(0.45f, 0.60f, 0.62f);
                Color outMid  = new Color(0.55f, 0.70f, 0.76f);
                Color outHigh = new Color(0.65f, 0.79f, 0.87f);

                AddSilhouetteRing(builder, mid, baseY, innerRx, innerRz,
                    segments: 72, minHeight: 20f, maxHeight: 56f, ridgeDepth: 52f,
                    mesaPlateauBias: 0.0f, inLow, inMid, inHigh, seed);
                AddSilhouetteRing(builder, mid, baseY - 6f, outerRx, outerRz,
                    segments: 64, minHeight: 38f, maxHeight: 88f, ridgeDepth: 68f,
                    mesaPlateauBias: 0.0f, outLow, outMid, outHigh, seed + 409);
            }
            else if (def.Theme == TrackTheme.Forest)
            {
                // Dense inner serrated conifer treeline silhouette + outer tall misty pine mountain ridges.
                Color treeLow  = new Color(0.09f, 0.21f, 0.13f);
                Color treeMid  = new Color(0.14f, 0.30f, 0.18f);
                Color treeTop  = new Color(0.21f, 0.39f, 0.25f);
                Color mtnLow   = new Color(0.24f, 0.40f, 0.40f);
                Color mtnMid   = new Color(0.37f, 0.54f, 0.55f);
                Color mtnHigh  = new Color(0.52f, 0.68f, 0.70f);

                AddTreelineRing(builder, mid, baseY + 4f, innerRx - 38f, innerRz - 38f,
                    segments: 112, baseHeight: 28f, spireAmp: 30f, ridgeDepth: 40f,
                    treeLow, treeMid, treeTop, seed);
                AddSilhouetteRing(builder, mid, baseY - 6f, outerRx, outerRz,
                    segments: 68, minHeight: 48f, maxHeight: 118f, ridgeDepth: 66f,
                    mesaPlateauBias: 0.05f, mtnLow, mtnMid, mtnHigh, seed + 521);
            }
            else if (def.Theme == TrackTheme.Farm)
            {
                Color inLow  = new Color(0.32f, 0.44f, 0.22f);
                Color inMid  = new Color(0.46f, 0.54f, 0.28f);
                Color inHigh = new Color(0.58f, 0.61f, 0.36f);
                Color outLow  = new Color(0.56f, 0.62f, 0.52f);
                Color outMid  = new Color(0.68f, 0.72f, 0.62f);
                Color outHigh = new Color(0.80f, 0.80f, 0.70f);

                AddSilhouetteRing(builder, mid, baseY, innerRx, innerRz,
                    segments: 68, minHeight: 16f, maxHeight: 46f, ridgeDepth: 54f,
                    mesaPlateauBias: 0.0f, inLow, inMid, inHigh, seed);
                AddSilhouetteRing(builder, mid, baseY - 6f, outerRx, outerRz,
                    segments: 60, minHeight: 30f, maxHeight: 72f, ridgeDepth: 68f,
                    mesaPlateauBias: 0.0f, outLow, outMid, outHigh, seed + 613);
            }
            else
            {
                // Swamp: misty low bayou cypress treeline & foggy marshland outer band.
                Color treeLow  = new Color(0.14f, 0.23f, 0.14f);
                Color treeMid  = new Color(0.22f, 0.33f, 0.21f);
                Color treeTop  = new Color(0.32f, 0.43f, 0.30f);
                Color fogLow   = new Color(0.45f, 0.53f, 0.44f);
                Color fogMid   = new Color(0.55f, 0.63f, 0.54f);
                Color fogHigh  = new Color(0.64f, 0.72f, 0.64f);

                AddTreelineRing(builder, mid, baseY + 5f, innerRx - 64f, innerRz - 64f,
                    segments: 96, baseHeight: 17f, spireAmp: 22f, ridgeDepth: 32f,
                    treeLow, treeMid, treeTop, seed);
                AddSilhouetteRing(builder, mid, baseY - 4f, innerRx + 35f, innerRz + 35f,
                    segments: 56, minHeight: 22f, maxHeight: 44f, ridgeDepth: 48f,
                    mesaPlateauBias: 0.10f, fogLow, fogMid, fogHigh, seed + 733);
            }

            Mesh mesh = builder.ToMesh("HorizonRing_" + def.Theme);
            var go = CartoonRacer.Build.MeshObject("HorizonRing", sceneryRoot, mesh, sceneryMat, false);
            go.isStatic = true;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (LightWorldHelper.IsLight) mr.receiveShadows = false;
            }
            return go;
        }

        /// <summary>
        /// Builds a jagged organic treeline silhouette ring (alternating tree crowns &amp; canopy gaps)
        /// for Forest pine horizons and Swamp bayou cypress treelines.
        /// </summary>
        static void AddTreelineRing(SceneryMeshBuilder builder, Vector3 center, float baseY,
                                    float rx, float rz, int segments,
                                    float baseHeight, float spireAmp, float ridgeDepth,
                                    Color lowCol, Color midCol, Color highCol, int seed)
        {
            if (LightWorldHelper.IsLight) segments = Mathf.Max(28, segments / 2);
            const int profileCount = 4;
            var verts = new Vector3[profileCount * segments];
            var cols = new Color[profileCount * segments];

            for (int j = 0; j < segments; j++)
            {
                float a = (j / (float)segments) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                float broad = SceneryNoise.Fbm2D(ca * 2.8f + 7.1f, sa * 2.8f - 4.3f, 3, seed);
                float crown = (j & 1) == 0 ? 1.0f : 0.64f;
                float treeVar = 0.72f + 0.56f * SceneryNoise.Hash(j, seed, 19);
                float peakH = baseHeight * (0.70f + 0.55f * broad) + spireAmp * crown * treeVar;

                float rJit = 0.96f + 0.08f * SceneryNoise.Value2D(ca * 4.5f, sa * 4.5f, seed + 83);
                float radX = rx * rJit;
                float radZ = rz * rJit;
                Vector3 dirXZ = new Vector3(ca, 0f, sa);

                float[] rOff = { -ridgeDepth * 0.35f, 0f, ridgeDepth * 0.38f, ridgeDepth * 0.80f };
                float[] hMul = { 0.00f, 1.00f, 0.88f, 0.05f };

                for (int p = 0; p < profileCount; p++)
                {
                    int idx = p * segments + j;
                    verts[idx] = new Vector3(
                        center.x + ca * radX + dirXZ.x * rOff[p],
                        baseY + peakH * hMul[p],
                        center.z + sa * radZ + dirXZ.z * rOff[p]);
                    cols[idx] = p == 0 ? lowCol : (p == 1 ? highCol : (p == 2 ? midCol : lowCol));
                }
            }

            var tris = new int[(profileCount - 1) * segments * 6];
            int t = 0;
            for (int p = 0; p < profileCount - 1; p++)
            {
                int row0 = p * segments;
                int row1 = (p + 1) * segments;
                for (int j = 0; j < segments; j++)
                {
                    int jNext = (j + 1) % segments;
                    int a00 = row0 + j;
                    int a01 = row0 + jNext;
                    int a10 = row1 + j;
                    int a11 = row1 + jNext;
                    tris[t++] = a00; tris[t++] = a01; tris[t++] = a11;
                    tris[t++] = a00; tris[t++] = a11; tris[t++] = a10;
                }
            }

            builder.AddSmoothIndexed(verts, cols, tris);
        }

        /// <summary>
        /// Generates a closed 3D stepped mountain/mesa ring with an inward cliff face, plateau top
        /// and gentle outer back slope so it looks solid from both road level and 60 m aerial shots.
        /// </summary>
        static void AddSilhouetteRing(SceneryMeshBuilder builder, Vector3 center, float baseY,
                                      float rx, float rz, int segments,
                                      float minHeight, float maxHeight, float ridgeDepth,
                                      float mesaPlateauBias,
                                      Color lowCol, Color midCol, Color highCol, int seed)
        {
            if (LightWorldHelper.IsLight) segments = Mathf.Max(20, segments / 2);
            // 5 cross-section stations from inner skirt up to plateau crest and down outer back slope.
            const int profileCount = 5;
            var verts = new Vector3[profileCount * segments];
            var cols = new Color[profileCount * segments];

            for (int j = 0; j < segments; j++)
            {
                float a = (j / (float)segments) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                // Combine broad mountain masses with distinct mesa blocks & scenic canyon gaps.
                float nBroad = SceneryNoise.Fbm2D(ca * 2.2f + 11.4f, sa * 2.2f - 7.3f, 3, seed);
                float nBlock = SceneryNoise.Value2D(ca * 5.4f - 3.1f, sa * 5.4f + 8.9f, seed + 71);
                float raw = Mathf.Clamp01(nBroad * 0.68f + nBlock * 0.32f);

                // Quantize/flatten peaks into flat-topped mesas & stepped saddles on desert themes.
                float plateau = Mathf.Clamp01((raw - 0.28f) * 2.15f);
                plateau = plateau < 0.35f
                    ? plateau * 0.65f
                    : (plateau < 0.72f ? 0.55f + (plateau - 0.35f) * 0.25f : 0.92f + (plateau - 0.72f) * 0.28f);

                float hFactor = Mathf.Lerp(raw, plateau, mesaPlateauBias);
                float peakH = Mathf.Lerp(minHeight, maxHeight, Mathf.Clamp01(hFactor));
                float rJitter = 0.94f + 0.14f * SceneryNoise.Value2D(ca * 3.8f, sa * 3.8f, seed + 151);

                float radX = rx * rJitter;
                float radZ = rz * rJitter;
                Vector3 dirXZ = new Vector3(ca, 0f, sa);

                // Profile stations (inner -> cliff -> inner top -> outer top -> outer foot).
                float[] rOff = { -ridgeDepth * 0.45f, -ridgeDepth * 0.12f, 0f, ridgeDepth * 0.48f, ridgeDepth * 0.95f };
                float[] hMul = { 0.00f, 0.48f, 1.00f, 0.96f, 0.05f };

                for (int p = 0; p < profileCount; p++)
                {
                    float wx = center.x + ca * radX + dirXZ.x * rOff[p];
                    float wz = center.z + sa * radZ + dirXZ.z * rOff[p];
                    float wy = baseY + peakH * hMul[p];

                    int idx = p * segments + j;
                    verts[idx] = new Vector3(wx, wy, wz);

                    // Horizontal hazy banding across the distant cliffs.
                    Color c;
                    if (p == 0)      c = Palette.Darker(lowCol, 0.12f);
                    else if (p == 1) c = midCol;
                    else if (p == 2) c = highCol;
                    else if (p == 3) c = Color.Lerp(highCol, midCol, 0.35f);
                    else             c = lowCol;
                    cols[idx] = c;
                }
            }

            // Connect profile strips: inner cliff faces INWARD toward track centre (-radial, +Y),
            // plateau top faces UPWARD (+Y), and outer back slope faces OUTWARD (+radial, +Y).
            // With p increasing outward (+r) and j increasing counter-clockwise (+theta),
            // Cross(d/dj, d/dp) points (-radial, +Y) on inner cliffs and (+Y) on the plateau top.
            var tris = new int[(profileCount - 1) * segments * 6];
            int t = 0;
            for (int p = 0; p < profileCount - 1; p++)
            {
                int row0 = p * segments;
                int row1 = (p + 1) * segments;
                for (int j = 0; j < segments; j++)
                {
                    int jNext = (j + 1) % segments;
                    int a00 = row0 + j;
                    int a01 = row0 + jNext;
                    int a10 = row1 + j;
                    int a11 = row1 + jNext;

                    tris[t++] = a00; tris[t++] = a01; tris[t++] = a11;
                    tris[t++] = a00; tris[t++] = a11; tris[t++] = a10;
                }
            }

            builder.AddSmoothIndexed(verts, cols, tris);
        }

        /// <summary>
        /// Builds a 360-degree hazy distant Baghdad skyline for Tigris Riverside: low flat-roofed
        /// house silhouettes and palm-crown silhouettes on the far riverbank and outer alluvial plain.
        /// Strictly flat horizontal roofs and palms only — no domes, minarets or flags.
        /// </summary>
        static GameObject BuildRiversideSkyline(Transform sceneryRoot, TrackDefinition def,
                                                TrackField field, Material sceneryMat)
        {
            Vector3 mid = field.TrackMid;
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            float innerRx = Mathf.Clamp(halfSpanX + 185f, 340f, 430f);
            float innerRz = Mathf.Clamp(halfSpanZ + 195f, 330f, 415f);
            float outerRx = innerRx + 85f;
            float outerRz = innerRz + 85f;

            int seed = (def.Name != null ? def.Name.GetHashCode() : 91) ^ 0xB46D;
            var builder = new SceneryMeshBuilder();
            float baseY = field.SlabTopY - 4f;

            // Hazy golden-blue atmospheric horizon colours so linear fog melts the far town softly into sky.
            Color hazeBase  = new Color(0.755f, 0.700f, 0.595f); // warm misty sandstone low
            Color hazeTop   = new Color(0.835f, 0.790f, 0.700f); // sunlit hazy brick parapet
            Color hazeAlt   = new Color(0.795f, 0.745f, 0.645f);
            Color hazePalm  = new Color(0.560f, 0.615f, 0.535f); // soft hazy olive-sage palm silhouettes
            Color hazePalmT = new Color(0.655f, 0.695f, 0.625f);
            Color outerLow  = new Color(0.820f, 0.795f, 0.745f);
            Color outerHigh = new Color(0.870f, 0.855f, 0.810f);

            // 1. Inner hazy skyline: flat-roofed Baghdadi town blocks & palm silhouettes (~340-430 m out).
            const int blocks = 64;
            for (int i = 0; i < blocks; i++)
            {
                float a = (i / (float)blocks) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                float rJit = 0.94f + 0.12f * SceneryNoise.Hash(i, 3, seed);
                Vector3 pos = new Vector3(mid.x + ca * innerRx * rJit, baseY, mid.z + sa * innerRz * rJit);
                Vector3 inward = new Vector3(-ca, 0f, -sa).normalized;
                Vector3 tangent = Vector3.Cross(Vector3.up, inward).normalized;

                // Keep a fuller skyline across the far south riverbank & east horizon; lighter gaps elsewhere.
                bool southRiverVista = sa < -0.10f;
                float roll = SceneryNoise.Hash(i, 11, seed);
                if (!southRiverVista && roll < 0.14f) continue;

                // Flat-roofed stepped rectangular town block (strictly flat top, zero domes/minarets).
                float bw = Mathf.Lerp(14f, 34f, SceneryNoise.Hash(i, 17, seed));
                float bd = Mathf.Lerp(10f, 18f, SceneryNoise.Hash(i, 23, seed));
                float bh = Mathf.Lerp(9f, southRiverVista ? 19f : 16f, SceneryNoise.Hash(i, 29, seed));

                Color sideCol = (i % 2 == 0) ? hazeBase : hazeAlt;
                AddFlatHorizonBlock(builder, pos, tangent, inward, bw, bh, bd, sideCol, hazeTop);

                // Occasional slightly taller flat-roofed setback wing next to the main block.
                if (SceneryNoise.Hash(i, 37, seed) > 0.45f)
                {
                    float w2 = bw * 0.48f;
                    float h2 = bh + Mathf.Lerp(2.5f, 5.5f, SceneryNoise.Hash(i, 41, seed));
                    Vector3 off = tangent * ((i % 2 == 0 ? 1f : -1f) * bw * 0.24f) - inward * 3.5f;
                    AddFlatHorizonBlock(builder, pos + off, tangent, inward, w2, h2, bd * 0.8f, hazeAlt, hazeTop);
                }

                // Distant hazy palm silhouette clusters tucked between the flat-roofed blocks.
                if (SceneryNoise.Hash(i, 53, seed) > 0.34f)
                {
                    int palms = 1 + (SceneryNoise.Hash(i, 59, seed) > 0.55f ? 1 : 0);
                    for (int p = 0; p < palms; p++)
                    {
                        float sideOff = (p == 0 ? 1f : -1f) * (bw * 0.52f + 4f + SceneryNoise.Hash(i, 61 + p, seed) * 6f);
                        Vector3 pp = pos + tangent * sideOff + inward * 6f;
                        float ph = Mathf.Lerp(16f, 25f, SceneryNoise.Hash(i, 71 + p, seed));
                        AddHorizonPalmSilhouette(builder, pp, tangent, inward, ph, hazePalm, hazePalmT);
                    }
                }
            }

            // 2. Outer misty alluvial horizon band sealing the far distance seamlessly into fog.
            AddSilhouetteRing(builder, mid, baseY - 2f, outerRx, outerRz,
                segments: 56, minHeight: 7f, maxHeight: 15f, ridgeDepth: 34f,
                mesaPlateauBias: 0.80f,
                outerLow, outerHigh, outerHigh, seed + 991);

            Mesh mesh = builder.ToMesh("HorizonRing_Riverside");
            var go = CartoonRacer.Build.MeshObject("HorizonRing", sceneryRoot, mesh, sceneryMat, false);
            go.isStatic = true;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (LightWorldHelper.IsLight) mr.receiveShadows = false;
            }
            return go;
        }

        static void AddFlatHorizonBlock(SceneryMeshBuilder b, Vector3 baseCenter, Vector3 right, Vector3 fwd,
                                        float width, float height, float depth, Color sideCol, Color topCol)
        {
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            Vector3 u = Vector3.up * height;

            Vector3 b00 = baseCenter - right * hw - fwd * hd;
            Vector3 b10 = baseCenter + right * hw - fwd * hd;
            Vector3 b11 = baseCenter + right * hw + fwd * hd;
            Vector3 b01 = baseCenter - right * hw + fwd * hd;

            Vector3 t00 = b00 + u;
            Vector3 t10 = b10 + u;
            Vector3 t11 = b11 + u;
            Vector3 t01 = b01 + u;

            Color botCol = Palette.Darker(sideCol, 0.10f);
            // Inward-facing (+fwd), sides (+right/-right) and flat roof (+Y).
            b.AddFlatQuad(b11, t11, t01, b01, botCol, sideCol, sideCol, botCol);
            b.AddFlatQuad(b10, t10, t11, b11, botCol, sideCol, sideCol, botCol);
            b.AddFlatQuad(b01, t01, t00, b00, botCol, sideCol, sideCol, botCol);
            b.AddFlatQuad(t00, t01, t11, t10, topCol, topCol, topCol, topCol);
        }

        static void AddHorizonPalmSilhouette(SceneryMeshBuilder b, Vector3 basePos, Vector3 tangent, Vector3 inward,
                                             float height, Color baseCol, Color crownCol)
        {
            // Slender hazy trunk billboard facing inward + 4 arching diamond frond fans.
            Vector3 tBotL = basePos - tangent * 0.55f;
            Vector3 tBotR = basePos + tangent * 0.55f;
            Vector3 tTopL = basePos + Vector3.up * (height * 0.84f) - tangent * 0.34f;
            Vector3 tTopR = basePos + Vector3.up * (height * 0.84f) + tangent * 0.34f;
            b.AddFlatQuad(tBotR, tTopR, tTopL, tBotL, baseCol, baseCol, baseCol, baseCol);

            Vector3 crown = basePos + Vector3.up * (height * 0.85f);
            float span = height * 0.28f;
            float rise = height * 0.16f;
            // Left, right, upper-left, upper-right feathery palm crown silhouette petals.
            Vector3[] tips =
            {
                crown - tangent * (span * 1.15f) - Vector3.up * (rise * 0.35f),
                crown + tangent * (span * 1.15f) - Vector3.up * (rise * 0.35f),
                crown - tangent * (span * 0.78f) + Vector3.up * (rise * 0.90f),
                crown + tangent * (span * 0.78f) + Vector3.up * (rise * 0.90f)
            };
            for (int k = 0; k < tips.Length; k++)
            {
                Vector3 tip = tips[k];
                Vector3 mid = Vector3.Lerp(crown, tip, 0.52f);
                Vector3 puff = Vector3.up * (span * 0.24f);
                bool isLeft = (k == 0 || k == 2);
                // Orient every frond fan toward +inward (facing the track).
                if (isLeft)
                {
                    b.AddFlatTriangle(crown, mid + puff, tip, baseCol, crownCol, crownCol, normalUpBias: 0.35f);
                    b.AddFlatTriangle(crown, tip, mid - puff * 0.65f, baseCol, crownCol, baseCol, normalUpBias: 0.35f);
                }
                else
                {
                    b.AddFlatTriangle(crown, tip, mid + puff, baseCol, crownCol, crownCol, normalUpBias: 0.35f);
                    b.AddFlatTriangle(crown, mid - puff * 0.65f, tip, baseCol, baseCol, crownCol, normalUpBias: 0.35f);
                }
            }
        }

        // =====================================================================================
        //  BIOME HORIZONS: DUNES, BEACH, GLACIER & VOLCANO (WITH HERO VOLCANO CONE)
        // =====================================================================================

        static GameObject BuildBiomeHorizon(Transform sceneryRoot, TrackDefinition def,
                                            TrackField field, Material sceneryMat)
        {
            Vector3 mid = field.TrackMid;
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            float innerRx = Mathf.Clamp(halfSpanX + 205f, 355f, 455f);
            float innerRz = Mathf.Clamp(halfSpanZ + 215f, 345f, 445f);
            float outerRx = innerRx + 88f;
            float outerRz = innerRz + 88f;

            int seed = (def.Name != null ? def.Name.GetHashCode() : 71) ^ ((int)def.Theme * 5381);
            var builder = new SceneryMeshBuilder();
            float baseY = field.SlabTopY - 12f;
            SceneryMeshBuilder volcanoGlowBuilder = null;

            if (def.Theme == TrackTheme.Dunes)
            {
                // Sweeping pale golden Sahara sand dune chains fading into warm sunlit gold haze (NO red rock!).
                Color innerLow  = new Color(0.76f, 0.59f, 0.34f);
                Color innerMid  = new Color(0.89f, 0.74f, 0.45f);
                Color innerHigh = new Color(0.97f, 0.86f, 0.58f);

                Color outerLow  = new Color(0.86f, 0.74f, 0.52f);
                Color outerMid  = new Color(0.93f, 0.84f, 0.64f);
                Color outerHigh = new Color(0.97f, 0.90f, 0.74f);

                AddSilhouetteRing(builder, mid, baseY + 2f, innerRx - 18f, innerRz - 18f,
                    segments: 72, minHeight: 20f, maxHeight: 54f, ridgeDepth: 56f,
                    mesaPlateauBias: 0.0f, innerLow, innerMid, innerHigh, seed);
                AddSilhouetteRing(builder, mid, baseY - 4f, outerRx, outerRz,
                    segments: 64, minHeight: 34f, maxHeight: 82f, ridgeDepth: 70f,
                    mesaPlateauBias: 0.0f, outerLow, outerMid, outerHigh, seed + 353);
            }
            else if (def.Theme == TrackTheme.Beach)
            {
                // Open tropical ocean horizon punctuated by 7 distant hazy volcanic/palm islands!
                Color islandSand  = new Color(0.86f, 0.84f, 0.68f);
                Color islandGreen = new Color(0.32f, 0.58f, 0.48f);
                Color islandHaze  = new Color(0.46f, 0.74f, 0.78f);
                Color palmSil     = new Color(0.26f, 0.50f, 0.44f);
                Color palmTop     = new Color(0.38f, 0.66f, 0.56f);

                float seaBase = field.SlabTopY - 2.5f;
                int islandCount = 7;
                for (int k = 0; k < islandCount; k++)
                {
                    float ang = (k / (float)islandCount) * (Mathf.PI * 2f) + 0.25f
                        + (SceneryNoise.Hash(k, seed, 5) - 0.5f) * 0.22f;
                    float distR = Mathf.Lerp(innerRx + 35f, outerRx + 15f, SceneryNoise.Hash(k, seed, 11));
                    Vector3 center = new Vector3(mid.x + Mathf.Cos(ang) * distR, seaBase, mid.z + Mathf.Sin(ang) * distR);
                    Vector3 inward = new Vector3(-Mathf.Cos(ang), 0f, -Mathf.Sin(ang)).normalized;
                    Vector3 tangent = Vector3.Cross(Vector3.up, inward).normalized;

                    float islandW = Mathf.Lerp(56f, 115f, SceneryNoise.Hash(k, seed, 17));
                    float islandH = Mathf.Lerp(16f, 44f, SceneryNoise.Hash(k, seed, 23));
                    AddDistantBeachIsland(builder, center, tangent, inward, islandW, islandH,
                        islandSand, islandGreen, islandHaze, seed + k * 41);

                    // Distant hazy palm silhouettes dotting the lower island shoulders!
                    for (int p = -1; p <= 1; p++)
                    {
                        Vector3 pp = center + tangent * (p * islandW * 0.26f) + Vector3.up * (islandH * (p == 0 ? 0.85f : 0.42f));
                        AddHorizonPalmSilhouette(builder, pp, tangent, inward, 11f + (p == 0 ? 4f : 0f), palmSil, palmTop);
                    }
                }
            }
            else if (def.Theme == TrackTheme.Glacier)
            {
                // Varied alpine mountain amphitheatre: broad massifs & ridges of different heights/widths,
                // grey-blue rocky faces with slope-following snow caps & gully snow, 3 big hero peaks,
                // hazy distant back-range peaks through passes, and blue-ice glacier tongues flowing between them!
                AddAlpineMountainRange(builder, mid, baseY - 4f, innerRx - 4f, innerRz - 4f,
                    isOuterHaze: false, seed: seed);
                AddAlpineMountainRange(builder, mid, baseY - 10f, outerRx + 32f, outerRz + 32f,
                    isOuterHaze: true, seed: seed + 509);
                AddGlacierIceTongues(builder, mid, baseY - 1f, innerRx - 4f, innerRz - 4f, seed: seed);
            }
            else if (def.Theme == TrackTheme.Volcano)
            {
                // Broad irregular dark volcanic caldera ridges (NO repeated identical spikes!) +
                // Monumental broad irregular Hero Stratovolcano with jagged crater rim, winding meandering
                // lava flow channels, dark ash slopes & soft billowing glowing ash plume!
                AddVolcanoCalderaRing(builder, mid, baseY - 2f, innerRx + 6f, innerRz + 6f, seed);

                Color outerLow  = new Color(0.18f, 0.14f, 0.18f);
                Color outerMid  = new Color(0.27f, 0.19f, 0.21f);
                Color outerHigh = new Color(0.38f, 0.23f, 0.20f);
                AddSilhouetteRing(builder, mid, baseY - 10f, outerRx + 16f, outerRz + 16f,
                    segments: 60, minHeight: 42f, maxHeight: 92f, ridgeDepth: 76f,
                    mesaPlateauBias: 0.14f, outerLow, outerMid, outerHigh, seed + 619);

                // Broad irregular stratovolcano on the NNW horizon (~118 deg) framed cleanly in SE->NW aerial & chase views!
                float heroAz = 118f * Mathf.Deg2Rad;
                Vector3 coneCenter = new Vector3(
                    mid.x + Mathf.Cos(heroAz) * (innerRx + 46f),
                    baseY - 8f,
                    mid.z + Mathf.Sin(heroAz) * (innerRz + 46f));
                volcanoGlowBuilder = new SceneryMeshBuilder();
                AddHeroVolcanoCone(builder, volcanoGlowBuilder, coneCenter, mid,
                    baseRx: 265f, baseRz: 225f, craterRadius: 48f, height: 148f, seed: seed + 911);
            }

            Mesh mesh = builder.ToMesh("HorizonRing_" + def.Theme);
            var go = CartoonRacer.Build.MeshObject("HorizonRing", sceneryRoot, mesh, sceneryMat, false);
            go.isStatic = true;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (LightWorldHelper.IsLight) mr.receiveShadows = false;
            }

            if (volcanoGlowBuilder != null && volcanoGlowBuilder.TriangleCount > 0)
            {
                Material glowMat = MatFactory.Glow(GlacierVolcanoDecorator.VolcanoLavaColor, GlacierVolcanoDecorator.VolcanoLavaIntensity);
                Mesh glowMesh = volcanoGlowBuilder.ToMesh("HeroVolcanoCraterGlow");
                var glowGo = CartoonRacer.Build.MeshObject("HeroVolcanoCraterGlow", go.transform, glowMesh, glowMat, false);
                glowGo.isStatic = true;
                var gmr = glowGo.GetComponent<MeshRenderer>();
                if (gmr != null)
                {
                    gmr.shadowCastingMode = ShadowCastingMode.Off;
                    if (LightWorldHelper.IsLight) gmr.receiveShadows = false;
                }
            }

            return go;
        }

        static void AddDistantBeachIsland(SceneryMeshBuilder b, Vector3 center, Vector3 tangent, Vector3 inward,
                                          float width, float height, Color sandCol, Color greenCol, Color hazeCol, int seed)
        {
            // Gently domed tropical horizon island silhouette facing the track.
            const int segs = 6;
            float hw = width * 0.5f;
            float hd = width * 0.28f;
            var front = new Vector3[segs + 1];
            var crest = new Vector3[segs + 1];
            var back  = new Vector3[segs + 1];
            var cCrest = new Color[segs + 1];

            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float s = u * 2f - 1f;
                float env = Mathf.Sin(u * Mathf.PI);
                float h = height * Mathf.Pow(Mathf.Max(0f, env), 0.75f)
                    * (0.82f + 0.34f * SceneryNoise.Hash(i, seed, 7));
                front[i] = center + tangent * (s * hw) + inward * (hd * env);
                crest[i] = center + tangent * (s * hw * 0.85f) + Vector3.up * h;
                back[i]  = center + tangent * (s * hw) - inward * (hd * env);
                cCrest[i] = Color.Lerp(greenCol, hazeCol, 0.38f + 0.30f * env);
            }

            for (int i = 0; i < segs; i++)
            {
                // Test facing toward +inward & +Y so winding is strictly outward!
                Vector3 nTest = Vector3.Cross(crest[i] - front[i], crest[i + 1] - front[i]);
                if (Vector3.Dot(nTest, inward + Vector3.up) >= 0f)
                {
                    b.AddFlatQuad(front[i], crest[i], crest[i + 1], front[i + 1], sandCol, cCrest[i], cCrest[i + 1], sandCol);
                    b.AddFlatQuad(crest[i], back[i], back[i + 1], crest[i + 1], cCrest[i], hazeCol, hazeCol, cCrest[i + 1]);
                }
                else
                {
                    b.AddFlatQuad(front[i], front[i + 1], crest[i + 1], crest[i], sandCol, sandCol, cCrest[i + 1], cCrest[i]);
                    b.AddFlatQuad(crest[i], crest[i + 1], back[i + 1], back[i], cCrest[i], cCrest[i + 1], hazeCol, hazeCol);
                }
            }
        }

        // =====================================================================================
        //  GLACIER HORIZON: VARIED MASSIFS, HERO PEAKS, SLOPE-FOLLOWING SNOW & BLUE GLACIER TONGUES
        // =====================================================================================

        struct AlpineMassifSpec
        {
            public float AzDeg;
            public float HalfWidthRad;
            public float Height;
            public float Broadness; // >1 = broad massif shoulder, <1 = sharper summit
            public float RadialPush;
        }

        static readonly AlpineMassifSpec[] InnerAlpineMassifs =
        {
            // 3 towering Hero Peaks (NNW hero framed in SE->NW View 4, West hero, NE hero)
            new AlpineMassifSpec { AzDeg = 114f, HalfWidthRad = 0.24f, Height = 196f, Broadness = 1.15f, RadialPush = -10f },
            new AlpineMassifSpec { AzDeg = 178f, HalfWidthRad = 0.22f, Height = 176f, Broadness = 1.10f, RadialPush =  -6f },
            new AlpineMassifSpec { AzDeg =  36f, HalfWidthRad = 0.26f, Height = 166f, Broadness = 1.30f, RadialPush =  -8f },
            // Broad varied mountain massifs & sweeping ridges of completely different widths & heights
            new AlpineMassifSpec { AzDeg =  72f, HalfWidthRad = 0.30f, Height = 118f, Broadness = 1.85f, RadialPush =  12f },
            new AlpineMassifSpec { AzDeg = 146f, HalfWidthRad = 0.26f, Height = 132f, Broadness = 1.65f, RadialPush =   8f },
            new AlpineMassifSpec { AzDeg = 218f, HalfWidthRad = 0.34f, Height = 112f, Broadness = 2.00f, RadialPush =  10f },
            new AlpineMassifSpec { AzDeg = 256f, HalfWidthRad = 0.22f, Height = 142f, Broadness = 1.25f, RadialPush =  -4f },
            new AlpineMassifSpec { AzDeg = 294f, HalfWidthRad = 0.32f, Height =  94f, Broadness = 1.95f, RadialPush =  14f },
            new AlpineMassifSpec { AzDeg = 334f, HalfWidthRad = 0.28f, Height = 124f, Broadness = 1.60f, RadialPush =   4f },
            new AlpineMassifSpec { AzDeg =   4f, HalfWidthRad = 0.20f, Height =  84f, Broadness = 1.50f, RadialPush =  16f }
        };

        // Six glacial valley cols tucked cleanly in the passes between the major massifs!
        static readonly float[] GlacierPassAzDegs = { 56f, 94f, 132f, 198f, 275f, 350f };

        static float WrapAngleDelta(float a, float b)
        {
            float d = (a - b) % (Mathf.PI * 2f);
            if (d > Mathf.PI) d -= Mathf.PI * 2f;
            if (d < -Mathf.PI) d += Mathf.PI * 2f;
            return d;
        }

        static void AddAlpineMountainRange(SceneryMeshBuilder b, Vector3 center, float baseY,
                                           float rx, float rz, bool isOuterHaze, int seed)
        {
            int azSegs = isOuterHaze ? 96 : 128;
            const int rows = 7;

            // Cross-section from inner valley apron -> lower rocky spur -> cliff flank -> headwall -> crest -> backslope -> foot
            float[] rOffs = isOuterHaze
                ? new[] { -85f, -48f, -18f,  6f, 28f, 68f, 118f }
                : new[] { -98f, -60f, -28f, -6f, 14f, 48f,  98f };
            float[] hFrac = { 0.00f, 0.24f, 0.56f, 0.84f, 1.00f, 0.66f, 0.00f };

            float azShift = isOuterHaze ? 0.34f : 0f; // Offset outer peaks so distant summits peek through inner passes!
            float hScale  = isOuterHaze ? 1.18f : 1.0f;

            var grid   = new Vector3[rows, azSegs];
            var gGully = new float[rows, azSegs];
            var gElev  = new float[rows, azSegs];

            for (int j = 0; j < azSegs; j++)
            {
                float a = (j / (float)azSegs) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                // Evaluate height & radial silhouette by combining broad varied massifs + hero peaks + organic rock ridges!
                float ridgeH = isOuterHaze ? 42f : 22f;
                float radShift = 0f;
                for (int m = 0; m < InnerAlpineMassifs.Length; m++)
                {
                    var spec = InnerAlpineMassifs[m];
                    float mAz = spec.AzDeg * Mathf.Deg2Rad + azShift;
                    float da = Mathf.Abs(WrapAngleDelta(a, mAz));
                    float u = da / spec.HalfWidthRad;
                    if (u >= 2.2f) continue;

                    // Super-Gaussian profile gives broad plateau/shoulder ridges for high Broadness and majestic peaks for Hero summits!
                    float w = Mathf.Exp(-Mathf.Pow(u, 1.65f * spec.Broadness));
                    // Secondary asymmetric shoulder crag on each massif so no two peaks share a silhouette.
                    float shoulderU = Mathf.Abs(WrapAngleDelta(a, mAz + spec.HalfWidthRad * 0.58f)) / (spec.HalfWidthRad * 0.55f);
                    float wShoulder = Mathf.Exp(-shoulderU * shoulderU) * 0.62f;

                    float contrib = spec.Height * hScale * Mathf.Max(w, wShoulder);
                    if (contrib > ridgeH) ridgeH = contrib;
                    radShift += spec.RadialPush * w;
                }

                // Carve deep U-shaped glacial valley cols where blue glacier tongues pour through!
                float passCarve = 0f;
                if (!isOuterHaze)
                {
                    for (int p = 0; p < GlacierPassAzDegs.Length; p++)
                    {
                        float pAz = GlacierPassAzDegs[p] * Mathf.Deg2Rad;
                        float dPass = Mathf.Abs(WrapAngleDelta(a, pAz)) / 0.095f;
                        if (dPass < 2.2f)
                            passCarve = Mathf.Max(passCarve, Mathf.Exp(-dPass * dPass));
                    }
                }

                // Multi-frequency rocky crag detail along crestline (irregular, never uniform teeth!).
                float crag = SceneryNoise.Fbm2D(ca * 4.2f + 13.1f, sa * 4.2f - 7.7f, 3, seed + 17);
                float fineCrag = SceneryNoise.Value2D(ca * 11.5f - 4.2f, sa * 11.5f + 9.3f, seed + 43);
                ridgeH *= (0.80f + 0.34f * crag + 0.14f * (fineCrag - 0.5f));
                ridgeH = Mathf.Lerp(ridgeH, 26f, passCarve * 0.72f);

                float radJitter = (SceneryNoise.Fbm2D(ca * 3.1f - 5.4f, sa * 3.1f + 8.6f, 2, seed + 71) - 0.5f) * 38f;
                float baseR_X = rx + radShift + radJitter;
                float baseR_Z = rz + radShift + radJitter;

                for (int r = 0; r < rows; r++)
                {
                    // Sculpt diagonal rocky buttress ribs & recessed snow-filled couloirs/gullies across the inner faces!
                    float flankEnv = (r >= 1 && r <= 4) ? Mathf.Sin(((r - 0.4f) / 4.2f) * Mathf.PI) : 0f;
                    float gNoise = SceneryNoise.Fbm2D(
                        ca * 8.6f + r * 0.26f + 4.1f,
                        sa * 8.6f - r * 0.22f - 6.3f, 2, seed + 193);
                    // Deep gullies where gNoise < 0.46 push outward into the mountainside and drop slightly.
                    float gullyRecess = Mathf.Clamp01((0.48f - gNoise) / 0.34f) * flankEnv;
                    float spurJut     = Mathf.Clamp01((gNoise - 0.54f) / 0.32f) * flankEnv;

                    float rOff = rOffs[r] + gullyRecess * 20f - spurJut * 14f;
                    float hMul = hFrac[r];
                    if (r >= 1 && r <= 3)
                    {
                        // Natural rocky bench/shoulder variation on mid slopes so snow ledges catch naturally.
                        float bench = (SceneryNoise.Value2D(ca * 6.5f + r * 1.7f, sa * 6.5f - r * 1.3f, seed + 257) - 0.5f) * 0.12f;
                        hMul = Mathf.Clamp01(hMul + bench - gullyRecess * 0.08f + spurJut * 0.05f);
                    }

                    float wx = center.x + ca * (baseR_X + rOff);
                    float wz = center.z + sa * (baseR_Z + rOff);
                    float wy = baseY + ridgeH * hMul;

                    grid[r, j] = new Vector3(wx, wy, wz);
                    gGully[r, j] = gullyRecess;
                    gElev[r, j] = hMul;
                }
            }

            // Palette: grey-blue alpine granite faces + slope-following snow caps (#F2F6FA sunlit, #BFD3E6 shadow).
            Color rockDark    = isOuterHaze ? new Color(0.42f, 0.53f, 0.66f) : new Color(0.21f, 0.28f, 0.38f);
            Color rockMid     = isOuterHaze ? new Color(0.52f, 0.63f, 0.76f) : new Color(0.32f, 0.41f, 0.52f);
            Color rockSun     = isOuterHaze ? new Color(0.64f, 0.74f, 0.85f) : new Color(0.47f, 0.56f, 0.66f);
            Color snowShadow  = isOuterHaze ? new Color(0.74f, 0.85f, 0.94f) : new Color(0.66f, 0.79f, 0.91f);
            Color snowSun     = isOuterHaze ? new Color(0.89f, 0.94f, 0.98f) : new Color(0.94f, 0.965f, 0.985f);
            Color apronSnow   = isOuterHaze ? new Color(0.76f, 0.86f, 0.94f) : new Color(0.82f, 0.89f, 0.95f);

            Vector3 sunDir = new Vector3(0.62f, 0.52f, 0.59f).normalized;

            for (int r = 0; r < rows - 1; r++)
            {
                for (int j = 0; j < azSegs; j++)
                {
                    int jNext = (j + 1) % azSegs;
                    Vector3 v00 = grid[r, j];
                    Vector3 v01 = grid[r, jNext];
                    Vector3 v10 = grid[r + 1, j];
                    Vector3 v11 = grid[r + 1, jNext];

                    // Compute geometric face normal (verify inward/upward orientation!).
                    Vector3 faceCenter = (v00 + v01 + v10 + v11) * 0.25f;
                    Vector3 toTrack = new Vector3(center.x - faceCenter.x, 0f, center.z - faceCenter.z).normalized;
                    Vector3 expectedFacing = r < 4 ? (toTrack * 0.75f + Vector3.up * 0.65f) : (-toTrack * 0.65f + Vector3.up * 0.75f);

                    Vector3 rawN = Vector3.Cross(v01 - v00, v11 - v00);
                    bool flip = Vector3.Dot(rawN, expectedFacing) < 0f;
                    Vector3 n = (flip ? -rawN : rawN).normalized;

                    float sunLit = Mathf.Clamp01(Vector3.Dot(n, sunDir) * 0.62f + 0.44f);
                    float upness = Mathf.Clamp01(n.y); // 1 = flat snowy ledge, 0 = sheer rocky granite face!

                    float avgGully = (gGully[r, j] + gGully[r, jNext] + gGully[r + 1, j] + gGully[r + 1, jNext]) * 0.25f;
                    float elevBot = (gElev[r, j] + gElev[r, jNext]) * 0.5f;
                    float elevTop = (gElev[r + 1, j] + gElev[r + 1, jNext]) * 0.5f;

                    Color rockCol = sunLit < 0.45f
                        ? Color.Lerp(rockDark, rockMid, sunLit / 0.45f)
                        : Color.Lerp(rockMid, rockSun, (sunLit - 0.45f) / 0.55f);
                    Color snowCol = Color.Lerp(snowShadow, snowSun, sunLit);

                    // Snow cap strictly follows slope: gentle upper slopes, crests, ledges & recessed gullies hold snow,
                    // while steep mountain cliffs expose rugged rocky grey-blue granite faces!
                    float slopeSnowBot = SceneryNoise.SmoothStep(0.30f, 0.58f, upness + elevBot * 0.18f + avgGully * 0.42f);
                    float slopeSnowTop = SceneryNoise.SmoothStep(0.28f, 0.55f, upness + elevTop * 0.26f + avgGully * 0.44f);
                    if (r == 0) slopeSnowBot = Mathf.Max(slopeSnowBot, 0.85f);
                    if (r >= 3) slopeSnowTop = Mathf.Max(slopeSnowTop, 0.78f);

                    Color cBot = r == 0 ? Color.Lerp(rockCol, apronSnow, slopeSnowBot) : Color.Lerp(rockCol, snowCol, slopeSnowBot);
                    Color cTop = Color.Lerp(rockCol, snowCol, slopeSnowTop);

                    if (!flip)
                        b.AddFlatQuad(v00, v01, v11, v10, cBot, cBot, cTop, cTop);
                    else
                        b.AddFlatQuad(v00, v10, v11, v01, cBot, cTop, cTop, cBot);
                }
            }
        }

        /// <summary>
        /// Sweeping sculpted blue-ice glacier tongues flowing down through the 6 mountain valley passes
        /// between the rocky alpine massifs onto the outer snow basin.
        /// </summary>
        static void AddGlacierIceTongues(SceneryMeshBuilder b, Vector3 center, float baseY,
                                         float rx, float rz, int seed)
        {
            Color iceDeep    = new Color(0.14f, 0.44f, 0.74f); // deep crevasse sapphire
            Color iceMid     = new Color(0.28f, 0.66f, 0.89f); // translucent cerulean glacial ice
            Color iceCrown   = new Color(0.56f, 0.85f, 0.97f); // sunlit pale glacier aqua
            Color iceSnowRim = new Color(0.80f, 0.88f, 0.95f); // snow-dusted lateral moraine edge

            const int lenSegs = 9;
            const int profPts = 5; // left bank, left crevasse edge, ice crown, right crevasse edge, right bank

            for (int p = 0; p < GlacierPassAzDegs.Length; p++)
            {
                float az = GlacierPassAzDegs[p] * Mathf.Deg2Rad;
                Vector3 outDir = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                Vector3 inDir = -outDir;
                Vector3 right = Vector3.Cross(Vector3.up, inDir).normalized;

                float startDist = Mathf.Lerp(rx, rz, Mathf.Abs(outDir.z)) + 26f;
                float tongueLen = 132f + 26f * SceneryNoise.Hash(p, seed, 11);
                float baseHalfW = 24f + 8f * SceneryNoise.Hash(p, seed, 19);
                float curveAmp  = (p % 2 == 0 ? 1f : -1f) * (12f + 10f * SceneryNoise.Hash(p, seed, 29));

                var verts = new Vector3[lenSegs + 1, profPts];
                var cols  = new Color[lenSegs + 1, profPts];

                for (int i = 0; i <= lenSegs; i++)
                {
                    float u = i / (float)lenSegs; // 0 = high in mountain col, 1 = snout on valley floor
                    float rCur = startDist - u * tongueLen;
                    float sBend = Mathf.Sin(u * Mathf.PI) * curveAmp;
                    Vector3 spine = new Vector3(
                        center.x + outDir.x * rCur + right.x * sBend,
                        0f,
                        center.z + outDir.z * rCur + right.z * sBend);

                    // Stepped glacial icefall profile dropping smoothly from col (+42 m) down to snowfield!
                    float stairStep = Mathf.Sin(u * Mathf.PI * 5.0f) * 1.8f * (1f - u * 0.6f);
                    float yCenter = baseY + Mathf.Pow(1f - u, 1.45f) * 44f + stairStep + (1f - u) * 2.5f;
                    float snoutFade = SceneryNoise.SmoothStep(1.0f, 0.82f, u);
                    float hw = baseHalfW * (0.72f + 0.45f * Mathf.Sin(u * Mathf.PI * 0.85f)) * (0.45f + 0.55f * snoutFade);
                    float crownH = (5.5f + 3.5f * (1f - u)) * snoutFade;

                    float[] latFrac = { -1.15f, -0.64f, 0.0f, 0.64f, 1.15f };
                    float[] hOff    = { -2.2f, crownH * 0.55f, crownH, crownH * 0.55f, -2.2f };

                    bool crevasseBand = (i % 2 == 1) && i < lenSegs - 1;
                    for (int k = 0; k < profPts; k++)
                    {
                        float jitter = (SceneryNoise.Hash(p * 37 + i * 7 + k, seed, 41) - 0.5f) * 1.4f;
                        verts[i, k] = spine + right * (latFrac[k] * hw) + Vector3.up * (yCenter + hOff[k] + jitter);

                        if (k == 0 || k == 4)      cols[i, k] = iceSnowRim;
                        else if (k == 1 || k == 3) cols[i, k] = crevasseBand ? iceDeep : iceMid;
                        else                       cols[i, k] = crevasseBand ? iceMid : iceCrown;
                    }
                }

                for (int i = 0; i < lenSegs; i++)
                {
                    for (int k = 0; k < profPts - 1; k++)
                    {
                        Vector3 v0 = verts[i, k];
                        Vector3 v1 = verts[i, k + 1];
                        Vector3 v2 = verts[i + 1, k + 1];
                        Vector3 v3 = verts[i + 1, k];
                        if (Vector3.Cross(v1 - v0, v2 - v0).y >= 0f)
                            b.AddFlatQuad(v0, v1, v2, v3, cols[i, k], cols[i, k + 1], cols[i + 1, k + 1], cols[i + 1, k]);
                        else
                            b.AddFlatQuad(v0, v3, v2, v1, cols[i, k], cols[i + 1, k], cols[i + 1, k + 1], cols[i, k + 1]);
                    }
                }
            }
        }

        // =====================================================================================
        //  VOLCANO HORIZON: IRREGULAR CALDERA RIDGES, BROAD STRATOVOLCANO, WINDING LAVA & ASH PLUME
        // =====================================================================================

        static void AddVolcanoCalderaRing(SceneryMeshBuilder b, Vector3 center, float baseY,
                                          float rx, float rz, int seed)
        {
            int azSegs = LightWorldHelper.IsLight ? 44 : 88;
            const int rows = 5;
            float[] rOffs = { -46f, -18f, 0f, 30f, 68f };
            float[] hFrac = { 0.00f, 0.52f, 1.00f, 0.74f, 0.00f };

            Color cFoot  = new Color(0.10f, 0.095f, 0.125f);
            Color cMid   = new Color(0.17f, 0.155f, 0.190f);
            Color cRidge = new Color(0.25f, 0.210f, 0.235f);
            Color cWarm  = new Color(0.36f, 0.195f, 0.165f);

            var grid = new Vector3[rows, azSegs];
            var cols = new Color[rows, azSegs];

            for (int j = 0; j < azSegs; j++)
            {
                float a = (j / (float)azSegs) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                // Irregular broad basalt caldera ridges & breached gaps (zero repeated identical teeth!).
                float broad = SceneryNoise.Fbm2D(ca * 2.4f + 7.2f, sa * 2.4f - 5.1f, 3, seed + 13);
                float crag  = SceneryNoise.Fbm2D(ca * 6.8f - 3.9f, sa * 6.8f + 8.4f, 2, seed + 47);
                float peakH = Mathf.Lerp(26f, 84f, Mathf.Clamp01(broad * 0.72f + crag * 0.34f));

                // Dip caldera slightly right in front of the Hero Stratovolcano (~118 deg) so its full flanks shine!
                float dHero = Mathf.Abs(WrapAngleDelta(a, 118f * Mathf.Deg2Rad)) / 0.36f;
                if (dHero < 2.0f)
                    peakH *= Mathf.Lerp(1.0f, 0.42f, Mathf.Exp(-dHero * dHero));

                float rJit = 0.94f + 0.14f * SceneryNoise.Value2D(ca * 3.5f, sa * 3.5f, seed + 83);
                for (int r = 0; r < rows; r++)
                {
                    float wx = center.x + ca * (rx * rJit + rOffs[r]);
                    float wz = center.z + sa * (rz * rJit + rOffs[r]);
                    float wy = baseY + peakH * hFrac[r];
                    grid[r, j] = new Vector3(wx, wy, wz);

                    if (r == 0 || r == 4) cols[r, j] = cFoot;
                    else if (r == 1)      cols[r, j] = cMid;
                    else                  cols[r, j] = crag > 0.62f ? cWarm : cRidge;
                }
            }

            for (int r = 0; r < rows - 1; r++)
            {
                for (int j = 0; j < azSegs; j++)
                {
                    int jNext = (j + 1) % azSegs;
                    Vector3 v00 = grid[r, j];
                    Vector3 v01 = grid[r, jNext];
                    Vector3 v10 = grid[r + 1, j];
                    Vector3 v11 = grid[r + 1, jNext];

                    Vector3 faceCenter = (v00 + v01 + v10 + v11) * 0.25f;
                    Vector3 toTrack = new Vector3(center.x - faceCenter.x, 0f, center.z - faceCenter.z).normalized;
                    Vector3 expected = r < 2 ? (toTrack * 0.75f + Vector3.up * 0.65f) : (-toTrack * 0.65f + Vector3.up * 0.75f);

                    Vector3 rawN = Vector3.Cross(v01 - v00, v11 - v00);
                    if (Vector3.Dot(rawN, expected) >= 0f)
                        b.AddFlatQuad(v00, v01, v11, v10, cols[r, j], cols[r, jNext], cols[r + 1, jNext], cols[r + 1, j]);
                    else
                        b.AddFlatQuad(v00, v10, v11, v01, cols[r, j], cols[r + 1, j], cols[r + 1, jNext], cols[r, jNext]);
                }
            }
        }

        static Vector3 SampleVolcanoSurface(Vector3 baseCenter, float baseRx, float baseRz, float craterRadius,
                                            float height, float ang, float elevT, float trackFacingAng, int seed)
        {
            float ca = Mathf.Cos(ang);
            float sa = Mathf.Sin(ang);

            // Concave broad stratovolcano profile (wide sweeping ash apron rising smoothly to a steep crater headwall).
            float radFrac = Mathf.Pow(1f - elevT, 1.52f);
            float rX = Mathf.Lerp(craterRadius * 1.08f, baseRx, radFrac);
            float rZ = Mathf.Lerp(craterRadius * 0.94f, baseRz, radFrac);

            // Broad asymmetric secondary shoulder ridge on the west flank & lower eastern buttress so it's NOT a symmetric pyramid!
            float dWest = WrapAngleDelta(ang, trackFacingAng - 1.38f);
            float westShoulder = Mathf.Exp(-(dWest * dWest) / 0.28f) * Mathf.Sin(Mathf.Clamp01(elevT * 1.15f) * Mathf.PI) * 0.22f;
            float dEast = WrapAngleDelta(ang, trackFacingAng + 1.55f);
            float eastButtress = Mathf.Exp(-(dEast * dEast) / 0.22f) * (1f - elevT * 0.65f) * 0.16f;

            // Organic eroded ash gullies & ridges wrapping unevenly around the flanks.
            float gully = SceneryNoise.Fbm2D(ca * 2.6f + elevT * 1.1f + 3.4f, sa * 2.6f - elevT * 0.9f - 5.2f, 3, seed);
            float asymMul = 1.0f + (gully - 0.5f) * 0.22f + westShoulder + eastButtress;

            // Dramatic jagged crater rim with rocky teeth + breached SE lava-spill notches facing the racetrack!
            float rimWeight = SceneryNoise.SmoothStep(0.68f, 1.0f, elevT);
            float rimCrag = (SceneryNoise.Fbm2D(ca * 4.8f - 2.1f, sa * 4.8f + 6.7f, 2, seed + 61) - 0.5f) * 26f
                          + Mathf.Sin(ang * 3f + 0.8f) * 7.5f + Mathf.Cos(ang * 5f - 1.2f) * 5.2f;
            float dSpillA = WrapAngleDelta(ang, trackFacingAng - 0.24f);
            float dSpillB = WrapAngleDelta(ang, trackFacingAng + 0.34f);
            float spillNotch = (Mathf.Exp(-(dSpillA * dSpillA) / 0.045f) + 0.85f * Mathf.Exp(-(dSpillB * dSpillB) / 0.055f)) * 13.5f;

            // Concave height sweep + lower secondary ridge bulge.
            float y = baseCenter.y + height * elevT + (rimCrag - spillNotch) * rimWeight + westShoulder * 34f;
            return new Vector3(baseCenter.x + ca * rX * asymMul, y, baseCenter.z + sa * rZ * asymMul);
        }

        /// <summary>
        /// Builds the broad irregular stratovolcano on the Volcano horizon: dark sculpted ash slopes,
        /// jagged asymmetric crater rim with breached lava-spill notches, winding meandering lava flow
        /// channels snaking down its flanks, and a soft glowing billowing ash plume!
        /// </summary>
        static void AddHeroVolcanoCone(SceneryMeshBuilder rockBuilder, SceneryMeshBuilder glowBuilder,
                                       Vector3 baseCenter, Vector3 trackMid,
                                       float baseRx, float baseRz, float craterRadius, float height, int seed)
        {
            int sides = LightWorldHelper.IsLight ? 24 : 44;
            float[] elevRings = { 0.00f, 0.14f, 0.30f, 0.48f, 0.67f, 0.85f, 1.00f };
            float trackFacingAng = Mathf.Atan2(trackMid.z - baseCenter.z, trackMid.x - baseCenter.x);

            // Darker volcanic ash slopes (zero synthetic vertical stripes!).
            Color ashFoot    = new Color(0.080f, 0.075f, 0.095f); // deep matte charcoal ash foot
            Color ashDark    = new Color(0.115f, 0.105f, 0.130f); // dark volcanic ash slope
            Color ashMid     = new Color(0.165f, 0.145f, 0.175f); // sunlit rocky ash ridge
            Color ashUpper   = new Color(0.205f, 0.165f, 0.180f); // rugged upper crag basalt
            Color rimGlowRim = new Color(0.420f, 0.170f, 0.105f); // subtle warm ember bounce ONLY on top rim!

            var rings = new Vector3[elevRings.Length][];
            for (int r = 0; r < elevRings.Length; r++)
            {
                rings[r] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * (Mathf.PI * 2f);
                    rings[r][s] = SampleVolcanoSurface(baseCenter, baseRx, baseRz, craterRadius, height,
                        ang, elevRings[r], trackFacingAng, seed);
                }
            }

            Vector3 volcSun = new Vector3(0.58f, 0.48f, -0.66f).normalized;

            // 1. Broad irregular dark ash flanks shaded smoothly by 3D normal & ash scree variation (NO stripes!).
            for (int r = 0; r < elevRings.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int nIdx = (s + 1) % sides;
                    Vector3 v0 = rings[r][s];
                    Vector3 v1 = rings[r + 1][s];
                    Vector3 v2 = rings[r + 1][nIdx];
                    Vector3 v3 = rings[r][nIdx];

                    Vector3 faceN = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                    float lit = Mathf.Clamp01(Vector3.Dot(faceN, volcSun) * 0.55f + 0.45f);
                    float screeVar = SceneryNoise.Hash(r * 53 + s, seed, 19) * 0.08f;

                    Color baseBot = r == 0 ? ashFoot : (r <= 2 ? ashDark : (r <= 4 ? ashMid : ashUpper));
                    Color baseTop = r == 0 ? ashDark : (r <= 2 ? ashMid : (r <= 4 ? ashUpper : rimGlowRim));
                    Color cBot = Color.Lerp(baseBot, ashMid, lit * 0.35f + screeVar);
                    Color cTop = r == elevRings.Length - 2
                        ? Color.Lerp(ashUpper, rimGlowRim, 0.45f + lit * 0.25f)
                        : Color.Lerp(baseTop, ashUpper, lit * 0.35f + screeVar);

                    rockBuilder.AddFlatQuad(v0, v1, v2, v3, cBot, cTop, cTop, cBot);
                }
            }

            // 2. Jagged rocky inner crater wall + recessed glowing magma cauldron inside the rim!
            var topRing = rings[elevRings.Length - 1];
            var innerCrater = new Vector3[sides];
            Vector3 craterCenter = new Vector3(baseCenter.x, baseCenter.y + height - 14.0f, baseCenter.z);
            for (int s = 0; s < sides; s++)
            {
                Vector3 toRim = topRing[s] - baseCenter;
                toRim.y = 0f;
                innerCrater[s] = new Vector3(
                    baseCenter.x + toRim.x * 0.68f,
                    craterCenter.y + 1.2f,
                    baseCenter.z + toRim.z * 0.68f);
            }
            for (int s = 0; s < sides; s++)
            {
                int nIdx = (s + 1) % sides;
                // Inner crater rock wall sloping down into the glowing cauldron (facing INWARD).
                rockBuilder.AddFlatQuad(topRing[s], innerCrater[s], innerCrater[nIdx], topRing[nIdx],
                    ashUpper, rimGlowRim, rimGlowRim, ashUpper);
                // Recessed glowing magma pool inside the crater floor (facing UP).
                glowBuilder.AddFlatTriangle(craterCenter, innerCrater[nIdx], innerCrater[s],
                    Color.white, Color.white, Color.white);
            }

            // 3. Four winding irregular meandering lava flow channels snaking down the track-facing flanks!
            //    NEVER straight stripes — each curves smoothly left/right across the sculpted cone with organic width & forks!
            float[] flowStarts = { -0.68f, -0.24f, 0.32f, 0.78f };
            float[] flowEndElevs = { 0.30f, 0.16f, 0.20f, 0.34f };
            float[] flowDrifts = { -0.28f, 0.22f, -0.18f, 0.26f };

            for (int f = 0; f < flowStarts.Length; f++)
            {
                float startAng = trackFacingAng + flowStarts[f];
                int flowSeed = seed + 300 + f * 79;
                float forkAng;
                float forkElev = f == 1 ? 0.64f : 0.56f;
                EmitWindingVolcanoLavaChannel(glowBuilder, baseCenter, baseRx, baseRz, craterRadius, height,
                    trackFacingAng, startAng, startElev: 1.00f, endElev: flowEndElevs[f],
                    driftRad: flowDrifts[f], meanderAmp: 0.16f + 0.06f * (f % 2),
                    baseWidth: 5.6f + (f == 1 || f == 2 ? 1.8f : 0f), steps: 18,
                    coneSeed: seed, flowSeed: flowSeed, forkElev: forkElev, out forkAng);

                // Spawn a meandering lava fork splitting seamlessly off midway down the two main hero channels!
                if (f == 1 || f == 2)
                {
                    float unusedFork;
                    EmitWindingVolcanoLavaChannel(glowBuilder, baseCenter, baseRx, baseRz, craterRadius, height,
                        trackFacingAng, forkAng, startElev: forkElev, endElev: 0.24f,
                        driftRad: f == 1 ? -0.32f : 0.30f, meanderAmp: 0.13f,
                        baseWidth: 3.6f, steps: 12,
                        coneSeed: seed, flowSeed: seed + 811 + f * 61, forkElev: -1f, out unusedFork);
                }
            }

            // 4. Soft glowing billowing volcanic ash plume rising from the crater & drifting downwind!
            //    Built from 11 rounded overlapping organic cloud lobes (NOT pointy diamonds!).
            Color emberGlowBot = new Color(0.84f, 0.30f, 0.11f); // soft glowing underbelly lit by crater magma
            Color emberAshMid  = new Color(0.46f, 0.23f, 0.18f); // warm ember-tinted lower ash cloud
            Color ashCloudDark = new Color(0.21f, 0.18f, 0.22f); // dark smoky charcoal ash underside
            Color ashCloudMid  = new Color(0.32f, 0.28f, 0.33f); // billowing ash body
            Color ashCloudTop  = new Color(0.47f, 0.42f, 0.46f); // sunlit smoky crown

            // Drift downwind laterally across the skyline so the plume reads clearly in both chase & aerial views!
            Vector3 driftDir = new Vector3(0.88f, 0f, 0.47f).normalized;
            Vector3 driftSide = Vector3.Cross(Vector3.up, driftDir).normalized;

            int plumeLobes = LightWorldHelper.IsLight ? 7 : 11;
            for (int p = 0; p < plumeLobes; p++)
            {
                float u = p / (float)(plumeLobes - 1);
                float sideSway = Mathf.Sin(u * Mathf.PI * 2.1f + 0.4f) * (10f + u * 26f);
                float riseY = 8f + Mathf.Pow(u, 0.82f) * 126f;
                float driftD = Mathf.Pow(u, 1.35f) * 165f;

                Vector3 pCenter = new Vector3(baseCenter.x, baseCenter.y + height + riseY, baseCenter.z)
                    + driftDir * driftD + driftSide * sideSway;

                float rHoriz = Mathf.Lerp(32f, 88f, Mathf.Pow(u, 0.78f)) * (0.86f + 0.26f * SceneryNoise.Hash(p, seed, 43));
                float rVert  = Mathf.Lerp(22f, 46f, u) * (0.88f + 0.22f * SceneryNoise.Hash(p, seed, 51));
                Vector3 radii = new Vector3(rHoriz, rVert, rHoriz * 0.90f);

                // Warm glowing underbelly fades organically up & downwind into dark billowing charcoal ash!
                float glowFade = Mathf.Clamp01(1f - u * 2.15f);
                Color cBot = Color.Lerp(ashCloudDark, emberGlowBot, glowFade);
                Color cMid = Color.Lerp(ashCloudMid,  emberAshMid,  glowFade * 0.85f);
                Color cTop = Color.Lerp(ashCloudTop,  ashCloudMid,  glowFade * 0.45f);

                FoliageMeshes.AddOrganicCanopyLobe(rockBuilder, pCenter, radii,
                    segs: 8, rings: 3, noiseAmp: 0.18f, seed: seed + 1200 + p * 67,
                    minY: pCenter.y - rVert, maxY: pCenter.y + rVert,
                    cBot, cMid, cTop);
            }
        }

        static void EmitWindingVolcanoLavaChannel(SceneryMeshBuilder glowBuilder, Vector3 baseCenter,
                                                  float baseRx, float baseRz, float craterRadius, float height,
                                                  float trackFacingAng, float startAng, float startElev, float endElev,
                                                  float driftRad, float meanderAmp, float baseWidth, int steps,
                                                  int coneSeed, int flowSeed, float forkElev, out float forkAngOut)
        {
            float ph1 = SceneryNoise.Hash(flowSeed, 3, 11) * 6.28f;
            float ph2 = SceneryNoise.Hash(flowSeed, 7, 19) * 6.28f;
            float freq1 = 5.4f + 2.2f * SceneryNoise.Hash(flowSeed, 13, 29);
            float freq2 = 10.5f + 3.0f * SceneryNoise.Hash(flowSeed, 17, 37);

            forkAngOut = startAng;
            float bestForkDiff = float.MaxValue;

            var leftV  = new Vector3[steps + 1];
            var rightV = new Vector3[steps + 1];

            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float elevT = Mathf.Lerp(startElev, endElev, u);
                // Smooth multi-frequency S-curve meander starting at 0 right at the crater spill notch!
                float envMeander = SceneryNoise.SmoothStep(0.0f, 0.16f, u);
                float ang = startAng + driftRad * u
                    + (Mathf.Sin(u * freq1 + ph1) * meanderAmp + Mathf.Cos(u * freq2 + ph2) * (meanderAmp * 0.42f)) * envMeander;

                if (forkElev > 0f)
                {
                    float diff = Mathf.Abs(elevT - forkElev);
                    if (diff < bestForkDiff)
                    {
                        bestForkDiff = diff;
                        forkAngOut = ang;
                    }
                }

                Vector3 surfP = SampleVolcanoSurface(baseCenter, baseRx, baseRz, craterRadius, height,
                    ang, elevT, trackFacingAng, coneSeed);

                // Push slightly outward (+3.2 m) along outward+up cone normal so zero z-fighting with dark ash flanks!
                Vector3 outXZ = new Vector3(surfP.x - baseCenter.x, 0f, surfP.z - baseCenter.z);
                if (outXZ.sqrMagnitude < 1f) outXZ = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                outXZ.Normalize();
                Vector3 proudNormal = (outXZ * 0.86f + Vector3.up * 0.51f).normalized;
                Vector3 centerP = surfP + proudNormal * 3.2f;

                Vector3 tang = Vector3.Cross(Vector3.up, outXZ).normalized;
                // Organic width swells & pinches, tapering naturally to a glowing lava toe at the bottom!
                float widthWave = 0.72f + 0.42f * Mathf.Sin(u * 11.0f + ph2);
                float toeTaper  = SceneryNoise.SmoothStep(1.0f, 0.80f, u);
                float halfW = baseWidth * 0.5f * widthWave * Mathf.Max(0.14f, toeTaper);

                leftV[i]  = centerP - tang * halfW;
                rightV[i] = centerP + tang * halfW;
            }

            for (int i = 0; i < steps; i++)
            {
                Vector3 v0 = leftV[i];
                Vector3 v1 = leftV[i + 1];
                Vector3 v2 = rightV[i + 1];
                Vector3 v3 = rightV[i];

                Vector3 midP = (v0 + v1 + v2 + v3) * 0.25f;
                Vector3 outCheck = new Vector3(midP.x - baseCenter.x, 0.5f, midP.z - baseCenter.z);
                if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), outCheck) >= 0f)
                    glowBuilder.AddFlatQuad(v0, v1, v2, v3, Color.white, Color.white, Color.white, Color.white);
                else
                    glowBuilder.AddFlatQuad(v0, v3, v2, v1, Color.white, Color.white, Color.white, Color.white);
            }
        }

        // =====================================================================================
        //  FANTASY HORIZONS: CANDYCANYON, ROBOTFACTORY, NEONCITY & MINE
        // =====================================================================================

        static GameObject BuildFantasyHorizon(Transform sceneryRoot, TrackDefinition def,
                                              TrackField field, Material sceneryMat)
        {
            Vector3 mid = field.TrackMid;
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            float innerRx = Mathf.Clamp(halfSpanX + 200f, 350f, 445f);
            float innerRz = Mathf.Clamp(halfSpanZ + 205f, 340f, 435f);
            float outerRx = innerRx + 85f;
            float outerRz = innerRz + 85f;

            int seed = (def.Name != null ? def.Name.GetHashCode() : 83) ^ ((int)def.Theme * 6133);
            var builder = new SceneryMeshBuilder();
            float baseY = field.SlabTopY - 12f;

            SceneryMeshBuilder glowABuilder = null;
            SceneryMeshBuilder glowBBuilder = null;
            SceneryMeshBuilder glowCBuilder = null;
            Color glowACol = Color.white;
            Color glowBCol = Color.white;
            Color glowCCol = Color.white;
            float glowInt = 2.5f;

            if (def.Theme == TrackTheme.CandyCanyon)
            {
                // Faceted rock-candy crystal gems ringing the skyline: hard shapes kept on purpose,
                // shaded with a pink-violet foot grading up to pale sugar-white tops and soft highlights
                // on select upper facets so the skyline reads crisp and finished.
                Color ringFoot  = new Color(0.76f, 0.48f, 0.74f);
                Color ringMid   = new Color(0.95f, 0.72f, 0.84f);
                Color ringTop   = new Color(0.99f, 0.93f, 0.95f);

                Color[] gemFeet =
                {
                    new Color(0.82f, 0.46f, 0.72f), // rose pink-violet
                    new Color(0.73f, 0.46f, 0.78f), // soft lilac-violet
                    new Color(0.80f, 0.44f, 0.68f), // berry pink-violet
                    new Color(0.76f, 0.49f, 0.76f)  // pastel orchid-violet
                };
                Color topWhite = new Color(0.99f, 0.97f, 1.00f);

                // Soft pastel meringue horizon base ring sealing the ground line cleanly.
                AddSilhouetteRing(builder, mid, baseY, innerRx + 28f, innerRz + 28f,
                    segments: 60, minHeight: 16f, maxHeight: 42f, ridgeDepth: 56f,
                    mesaPlateauBias: 0.0f, ringFoot, ringMid, ringTop, seed + 17);

                // Faceted rock-candy gem formations ringing the 360-degree skyline!
                const int cloudBanks = 38;
                for (int i = 0; i < cloudBanks; i++)
                {
                    float a = (i / (float)cloudBanks) * (Mathf.PI * 2f) + (SceneryNoise.Hash(i, seed, 5) - 0.5f) * 0.08f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    bool outerLayer = (i & 1) == 1;
                    float rx = outerLayer ? (outerRx - 10f) : (innerRx + 8f);
                    float rz = outerLayer ? (outerRz - 10f) : (innerRz + 8f);
                    float cy = baseY + (outerLayer ? 42f : 22f) + SceneryNoise.Hash(i, seed, 13) * 28f;
                    Vector3 pos = new Vector3(mid.x + ca * rx, cy, mid.z + sa * rz);

                    float rH = Mathf.Lerp(34f, 64f, SceneryNoise.Hash(i, seed, 19));
                    float rV = Mathf.Lerp(22f, 44f, SceneryNoise.Hash(i, seed, 29));
                    Color cFoot = gemFeet[i % gemFeet.Length];
                    Color cMid = Color.Lerp(cFoot, topWhite, 0.54f);
                    Color cTop = Color.Lerp(cFoot, topWhite, 0.90f);

                    AddCandyHorizonGem(builder, pos, new Vector3(rH, rV, rH * 0.88f),
                        segs: 7, rings: 3, noiseAmp: 0.16f, seed: seed + 200 + i * 31,
                        minY: pos.y - rV, maxY: pos.y + rV, cFoot, cMid, cTop);

                    // Companion shoulder gem facet cluster for layered rock-candy silhouette.
                    Vector3 tang = new Vector3(-sa, 0f, ca);
                    Vector3 p2 = pos + tang * (rH * 0.62f) + Vector3.down * (rV * 0.22f);
                    AddCandyHorizonGem(builder, p2, new Vector3(rH * 0.72f, rV * 0.76f, rH * 0.70f),
                        segs: 6, rings: 2, noiseAmp: 0.14f, seed: seed + 500 + i * 37,
                        minY: p2.y - rV * 0.76f, maxY: p2.y + rV * 0.76f, cFoot, cMid, cTop);
                }
            }
            else if (def.Theme == TrackTheme.RobotFactory)
            {
                // Hazy steel-grey industrial skyline: saw-tooth factory roof blocks, tall smokestacks
                // with pale steam plumes & distant steel cranes fading softly into industrial mist!
                Color steelLow  = new Color(0.36f, 0.41f, 0.49f);
                Color steelMid  = new Color(0.49f, 0.55f, 0.63f);
                Color steelTop  = new Color(0.62f, 0.68f, 0.76f);
                Color accentTeal = new Color(0.36f, 0.56f, 0.62f);
                Color steamBot  = new Color(0.76f, 0.81f, 0.86f);
                Color steamTop  = new Color(0.92f, 0.95f, 0.98f);

                // Outer misty industrial ridge sealing the horizon line.
                AddSilhouetteRing(builder, mid, baseY - 4f, outerRx, outerRz,
                    segments: 56, minHeight: 16f, maxHeight: 38f, ridgeDepth: 52f,
                    mesaPlateauBias: 0.75f, steelMid, steelTop, steelTop, seed + 101);

                const int blocks = 48;
                for (int i = 0; i < blocks; i++)
                {
                    float a = (i / (float)blocks) * (Mathf.PI * 2f);
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float rJit = 0.94f + 0.12f * SceneryNoise.Hash(i, 7, seed);
                    Vector3 pos = new Vector3(mid.x + ca * innerRx * rJit, baseY + 4f, mid.z + sa * innerRz * rJit);
                    Vector3 inward = new Vector3(-ca, 0f, -sa).normalized;
                    Vector3 tangent = Vector3.Cross(Vector3.up, inward).normalized;

                    float bw = Mathf.Lerp(26f, 52f, SceneryNoise.Hash(i, 13, seed));
                    float bd = Mathf.Lerp(16f, 26f, SceneryNoise.Hash(i, 19, seed));
                    float bh = Mathf.Lerp(18f, 36f, SceneryNoise.Hash(i, 23, seed));

                    Color wallC = (i % 5 == 0) ? accentTeal : ((i & 1) == 0 ? steelLow : steelMid);
                    AddFlatHorizonBlock(builder, pos, tangent, inward, bw, bh, bd, wallC, steelTop);

                    // Distant saw-tooth roof bays perched on top of select factory silhouettes!
                    if (i % 2 == 0)
                    {
                        int teeth = 3;
                        float tw = bw / teeth;
                        for (int th = 0; th < teeth; th++)
                        {
                            float tx = -bw * 0.5f + (th + 0.5f) * tw;
                            Vector3 tp = pos + tangent * tx + Vector3.up * bh;
                            AddFlatHorizonBlock(builder, tp, tangent, inward, tw * 0.52f, 9f, bd * 0.78f, steelMid, steelTop);
                        }
                    }

                    // Tall industrial smokestacks with billowing pale steam clouds!
                    if (i % 3 == 0)
                    {
                        float stackH = Mathf.Lerp(46f, 78f, SceneryNoise.Hash(i, 37, seed));
                        Vector3 sp = pos + tangent * (bw * 0.34f) + inward * 4f;
                        FoliageMeshes.AddCylinder(builder, sp, sp + Vector3.up * stackH, 3.8f, 2.2f, 6, steelLow, steelMid, true, false);
                        Vector3 puffPos = sp + Vector3.up * (stackH + 9f) + tangent * 8f;
                        FoliageMeshes.AddOrganicCanopyLobe(builder, puffPos, new Vector3(14f, 9f, 11f),
                            segs: 6, rings: 2, noiseAmp: 0.16f, seed: seed + 700 + i * 29,
                            minY: puffPos.y - 9f, maxY: puffPos.y + 9f, steamBot, steamTop, steamTop);
                    }
                }
            }
            else if (def.Theme == TrackTheme.NeonCity)
            {
                // 360-degree midnight glowing skyscraper skyline: dense varied stepped towers with
                // glowing cyan & hot-pink distant window grids and rooftop spire beacons!
                glowABuilder = new SceneryMeshBuilder();
                glowBBuilder = new SceneryMeshBuilder();
                glowACol = NeonMineDecorator.NeonCyanCol;
                glowBCol = NeonMineDecorator.NeonPinkCol;
                glowInt  = 2.35f;

                Color towerLow  = new Color(0.07f, 0.09f, 0.17f);
                Color towerMid  = new Color(0.11f, 0.13f, 0.24f);
                Color towerTop  = new Color(0.17f, 0.20f, 0.34f);

                const int towers = 76;
                for (int i = 0; i < towers; i++)
                {
                    float a = (i / (float)towers) * (Mathf.PI * 2f);
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    bool backRow = (i & 1) == 1;
                    float rBaseX = backRow ? (outerRx - 12f) : (innerRx - 14f);
                    float rBaseZ = backRow ? (outerRz - 12f) : (innerRz - 14f);
                    float rJit = 0.94f + 0.12f * SceneryNoise.Hash(i, 5, seed);

                    Vector3 pos = new Vector3(mid.x + ca * rBaseX * rJit, baseY + 2f, mid.z + sa * rBaseZ * rJit);
                    Vector3 inward = new Vector3(-ca, 0f, -sa).normalized;
                    Vector3 tangent = Vector3.Cross(Vector3.up, inward).normalized;

                    float bw = Mathf.Lerp(18f, 38f, SceneryNoise.Hash(i, 11, seed));
                    float bd = Mathf.Lerp(16f, 28f, SceneryNoise.Hash(i, 17, seed));
                    float bh = Mathf.Lerp(backRow ? 68f : 42f, backRow ? 142f : 108f, SceneryNoise.Hash(i, 23, seed));

                    AddFlatHorizonBlock(builder, pos, tangent, inward, bw, bh, bd, backRow ? towerLow : towerMid, towerTop);

                    // Upper architectural setback crown on taller horizon towers.
                    float topH = bh;
                    if (SceneryNoise.Hash(i, 31, seed) > 0.32f)
                    {
                        float h2 = Mathf.Lerp(14f, 32f, SceneryNoise.Hash(i, 37, seed));
                        AddFlatHorizonBlock(builder, pos + Vector3.up * bh, tangent, inward, bw * 0.66f, h2, bd * 0.68f, towerMid, towerTop);
                        topH += h2;
                    }

                    // Glowing horizontal rooftop trim & irregular glowing window blocks facing inward toward track!
                    SceneryMeshBuilder gb = (i % 2 == 0) ? glowABuilder : glowBBuilder;
                    Vector3 faceCenter = pos + inward * (bd * 0.5f + 0.8f);
                    // Rooftop neon bar!
                    Vector3 barA = faceCenter - tangent * (bw * 0.34f) + Vector3.up * (bh - 2.2f);
                    Vector3 barB = faceCenter + tangent * (bw * 0.34f) + Vector3.up * (bh - 2.2f);
                    GreenWorldMeshes.AddOrientedBeam(gb, barA, barB, 0.65f, 0.85f, Color.white, Color.white, Vector3.up);

                    // 2-4 irregular glowing distant window strips on the inward facade.
                    int winRows = 2 + (i % 3);
                    for (int wr = 0; wr < winRows; wr++)
                    {
                        float wy = Mathf.Lerp(bh * 0.25f, bh * 0.84f, (wr + 0.3f) / winRows);
                        float xShift = (SceneryNoise.Hash(i, wr + 51, seed) - 0.5f) * (bw * 0.36f);
                        float wSpan = bw * Mathf.Lerp(0.18f, 0.36f, SceneryNoise.Hash(i, wr + 67, seed));
                        Vector3 wa = faceCenter + tangent * (xShift - wSpan * 0.5f) + Vector3.up * wy;
                        Vector3 wb = faceCenter + tangent * (xShift + wSpan * 0.5f) + Vector3.up * wy;
                        GreenWorldMeshes.AddOrientedBeam(gb, wa, wb, 0.60f, 1.05f, Color.white, Color.white, Vector3.up);
                    }

                    // Occasional tall horizon spire beacon.
                    if (i % 5 == 0)
                    {
                        Vector3 spBase = pos + Vector3.up * topH;
                        FoliageMeshes.AddCylinder(builder, spBase, spBase + Vector3.up * 22f, 1.1f, 0.25f, 4, towerMid, towerTop, true, false);
                        FoliageMeshes.AddDiamondPuff(gb, spBase + Vector3.up * 22.5f, new Vector3(1.6f, 1.8f, 1.6f), Color.white, Color.white, Color.white);
                    }
                }
            }
            else if (def.Theme == TrackTheme.Mine)
            {
                // Towering jagged dark stratified subterranean cavern rim + glowing distant crystal veins!
                glowABuilder = new SceneryMeshBuilder();
                glowBBuilder = new SceneryMeshBuilder();
                glowCBuilder = new SceneryMeshBuilder();
                glowACol = NeonMineDecorator.MineCyanCol;
                glowBCol = NeonMineDecorator.MinePurpleCol;
                glowCCol = NeonMineDecorator.MineAmberCol;
                glowInt  = 2.60f;

                Color inLow  = new Color(0.11f, 0.12f, 0.19f);
                Color inMid  = new Color(0.21f, 0.22f, 0.31f);
                Color inHigh = new Color(0.32f, 0.27f, 0.34f);

                Color outLow  = new Color(0.08f, 0.09f, 0.16f);
                Color outMid  = new Color(0.15f, 0.16f, 0.26f);
                Color outHigh = new Color(0.22f, 0.23f, 0.34f);

                AddSilhouetteRing(builder, mid, baseY - 2f, innerRx - 22f, innerRz - 22f,
                    segments: 76, minHeight: 46f, maxHeight: 112f, ridgeDepth: 64f,
                    mesaPlateauBias: 0.12f, inLow, inMid, inHigh, seed + 17);
                AddSilhouetteRing(builder, mid, baseY - 8f, outerRx + 10f, outerRz + 10f,
                    segments: 64, minHeight: 78f, maxHeight: 158f, ridgeDepth: 84f,
                    mesaPlateauBias: 0.08f, outLow, outMid, outHigh, seed + 257);

                // Giant glowing crystal spires & crystalline veins erupting along the cavern rock horizon!
                SceneryMeshBuilder[] gBld = { glowABuilder, glowBBuilder, glowCBuilder };
                const int crystalSites = 30;
                for (int i = 0; i < crystalSites; i++)
                {
                    float a = (i / (float)crystalSites) * (Mathf.PI * 2f) + (SceneryNoise.Hash(i, seed, 11) - 0.5f) * 0.12f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float rScale = 0.88f + 0.08f * SceneryNoise.Hash(i, seed, 23);
                    Vector3 cp = new Vector3(mid.x + ca * (innerRx - 34f) * rScale,
                        baseY + 14f + SceneryNoise.Hash(i, seed, 31) * 32f,
                        mid.z + sa * (innerRz - 34f) * rScale);
                    Vector3 inward = new Vector3(-ca, 0f, -sa).normalized;
                    SceneryMeshBuilder gb = gBld[i % 3];

                    float spireH = Mathf.Lerp(18f, 38f, SceneryNoise.Hash(i, seed, 43));
                    float spireR = spireH * 0.15f;
                    Vector3 dirA = (Vector3.up * 0.88f + inward * 0.42f).normalized;
                    Vector3 dirB = (Vector3.up * 0.78f + inward * 0.55f + Vector3.Cross(Vector3.up, inward) * 0.30f).normalized;
                    NeonMineMeshes.AddHexCrystalSpire(gb, cp, dirA, spireH, spireR);
                    NeonMineMeshes.AddHexCrystalSpire(gb, cp + Vector3.Cross(Vector3.up, inward) * (spireR * 1.4f), dirB, spireH * 0.68f, spireR * 0.76f);
                }
            }

            Mesh mesh = builder.ToMesh("HorizonRing_" + def.Theme);
            var go = CartoonRacer.Build.MeshObject("HorizonRing", sceneryRoot, mesh, sceneryMat, false);
            go.isStatic = true;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (LightWorldHelper.IsLight) mr.receiveShadows = false;
            }

            EmitHorizonGlowChild(go.transform, "HorizonGlowA_" + def.Theme, glowABuilder, glowACol, glowInt);
            EmitHorizonGlowChild(go.transform, "HorizonGlowB_" + def.Theme, glowBBuilder, glowBCol, glowInt);
            EmitHorizonGlowChild(go.transform, "HorizonGlowC_" + def.Theme, glowCBuilder, glowCCol, glowInt);

            return go;
        }

        static void EmitHorizonGlowChild(Transform parent, string name, SceneryMeshBuilder builder, Color col, float intensity)
        {
            if (builder == null || builder.TriangleCount <= 0) return;
            Material mat = MatFactory.Glow(col, intensity);
            Mesh m = builder.ToMesh(name);
            var child = CartoonRacer.Build.MeshObject(name, parent, m, mat, false);
            child.isStatic = true;
            var mr = child.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (LightWorldHelper.IsLight) mr.receiveShadows = false;
            }
        }

        /// <summary>
        /// Builds a hard-faceted Candy Canyon horizon rock-candy gem with a smooth vertical gradient
        /// (pink-violet at the foot rising to pale sugar-white at the crown) and select upper facets
        /// catching a soft pearlescent highlight so the faceted skyline reads crisp and finished.
        /// </summary>
        static void AddCandyHorizonGem(SceneryMeshBuilder b, Vector3 center, Vector3 radii,
                                       int segs, int rings, float noiseAmp, int seed,
                                       float minY, float maxY,
                                       Color footCol, Color midCol, Color topCol)
        {
            int totalVerts = rings * segs + 2;
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            int botIdx = 0;
            int topIdx = totalVerts - 1;
            float ySpan = Mathf.Max(0.25f, maxY - minY);

            {
                float n = SceneryNoise.Fbm3D(0f, -1.8f, 0f, 2, seed) * 2f - 1f;
                verts[botIdx] = center + new Vector3(0f, -radii.y * (1f + n * noiseAmp * 0.6f), 0f);
                cols[botIdx] = footCol;
            }

            for (int r = 0; r < rings; r++)
            {
                float elev = Mathf.Lerp(-Mathf.PI * 0.34f, Mathf.PI * 0.34f, rings == 1 ? 0.5f : r / (float)(rings - 1));
                float ce = Mathf.Cos(elev);
                float se = Mathf.Sin(elev);

                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    Vector3 dir = new Vector3(Mathf.Cos(a) * ce, se, Mathf.Sin(a) * ce);
                    float n = SceneryNoise.Fbm3D(dir.x * 2.1f + 3.7f, dir.y * 2.1f - 1.9f, dir.z * 2.1f + 5.3f, 2, seed);
                    float disp = 1f + (n - 0.5f) * 2f * noiseAmp;

                    Vector3 p = center + new Vector3(dir.x * radii.x * disp, dir.y * radii.y * disp, dir.z * radii.z * disp);
                    int idx = 1 + r * segs + j;
                    verts[idx] = p;

                    float hNorm = Mathf.Clamp01((p.y - minY) / ySpan);
                    float localUp = Mathf.Clamp01(dir.y * 0.50f + 0.50f);
                    float gradT = Mathf.Clamp01(hNorm * 0.78f + localUp * 0.22f);

                    cols[idx] = gradT < 0.48f
                        ? Color.Lerp(footCol, midCol, gradT / 0.48f)
                        : Color.Lerp(midCol, topCol, (gradT - 0.48f) / 0.52f);
                }
            }

            {
                float n = SceneryNoise.Fbm3D(0f, 1.8f, 0f, 2, seed) * 2f - 1f;
                verts[topIdx] = center + new Vector3(0f, radii.y * (1f + n * noiseAmp * 0.7f), 0f);
                cols[topIdx] = topCol;
            }

            var tris = new int[segs * 6 + (rings - 1) * segs * 6];
            int ti = 0;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[ti++] = botIdx; tris[ti++] = 1 + j; tris[ti++] = 1 + jNext;
            }
            for (int r = 0; r < rings - 1; r++)
            {
                int row0 = 1 + r * segs;
                int row1 = 1 + (r + 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    int p00 = row0 + j;
                    int p01 = row0 + jNext;
                    int p10 = row1 + j;
                    int p11 = row1 + jNext;
                    tris[ti++] = p00; tris[ti++] = p10; tris[ti++] = p11;
                    tris[ti++] = p00; tris[ti++] = p11; tris[ti++] = p01;
                }
            }
            int lastRow = 1 + (rings - 1) * segs;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                tris[ti++] = topIdx; tris[ti++] = lastRow + jNext; tris[ti++] = lastRow + j;
            }

            Color highlightCol = new Color(1.00f, 0.99f, 1.00f);
            Color shadeFootCol = new Color(footCol.r * 0.86f, footCol.g * 0.80f, footCol.b * 0.90f);

            for (int t = 0; t < tris.Length; t += 3)
            {
                int i0 = tris[t];
                int i1 = tris[t + 1];
                int i2 = tris[t + 2];

                Vector3 va = verts[i0];
                Vector3 vb = verts[i1];
                Vector3 vc = verts[i2];

                Vector3 n = Vector3.Cross(vb - va, vc - va);
                float mag = n.magnitude;
                n = mag > 1e-7f ? n / mag : Vector3.up;

                // Subtle per-facet variation so adjacent crystal planes read distinctly.
                float facetRnd = SceneryNoise.Hash(t, i0 + i1 * 7, seed + 41);
                float facetMul = 0.96f + facetRnd * 0.08f + Mathf.Max(0f, n.y) * 0.05f;

                Color ca = ScaleGemRgb(cols[i0], facetMul);
                Color cb = ScaleGemRgb(cols[i1], facetMul);
                Color cc = ScaleGemRgb(cols[i2], facetMul);

                // Select upper/angled facets catch a soft pearlescent highlight.
                if (n.y > 0.10f && facetRnd > 0.72f)
                {
                    float sheen = Mathf.Lerp(0.40f, 0.62f, (facetRnd - 0.72f) / 0.28f);
                    ca = Color.Lerp(ca, highlightCol, sheen);
                    cb = Color.Lerp(cb, highlightCol, sheen);
                    cc = Color.Lerp(cc, highlightCol, sheen);
                }
                else if (n.y < -0.05f)
                {
                    // Gentle cool pink-violet grounding on underside crystal planes.
                    float under = Mathf.Clamp01(-n.y * 0.65f) * 0.34f;
                    ca = Color.Lerp(ca, shadeFootCol, under);
                    cb = Color.Lerp(cb, shadeFootCol, under);
                    cc = Color.Lerp(cc, shadeFootCol, under);
                }

                // Modest normalUpBias (0.14 vs 0.44) preserves crisp faceted planes under sunlight.
                b.AddFlatTriangle(va, vb, vc, ca, cb, cc, normalUpBias: 0.14f);
            }
        }

        static Color ScaleGemRgb(Color c, float mul)
        {
            return new Color(Mathf.Clamp01(c.r * mul), Mathf.Clamp01(c.g * mul), Mathf.Clamp01(c.b * mul), 1f);
        }

        // =====================================================================================
        //  REAL-LOOK ALL-WORLD HORIZONS (POLAR SMOOTH-NORMAL TERRAIN RINGS, WARPED 6-OCTAVE
        //  RIDGED MULTIFRACTAL + FALL-LINE EROSION GULLIES, ALPHA-CUT LEAF TREELINES,
        //  MULTI-DEPTH FACTORY & NIGHT CITY SKYLINES, STRICT <= 34K VERTEX BUDGET)
        // =====================================================================================

        static GameObject BuildRealHorizon(Transform sceneryRoot, TrackDefinition def,
                                           TrackField field, Material sceneryMat)
        {
            bool usePhotoSky = RealLook.Active && RealLook.Sky != null && def.Theme != TrackTheme.Mine;
            if (usePhotoSky)
                HidePhotoSkyDoubles(sceneryRoot);

            Vector3 mid = field.TrackMid;
            float halfSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float halfSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            float innerRx = Mathf.Clamp(halfSpanX + 195f, 345f, 445f);
            float innerRz = Mathf.Clamp(halfSpanZ + 205f, 335f, 435f);
            float outerRx = innerRx + 88f;
            float outerRz = innerRz + 88f;

            int seed = (def.Name != null ? def.Name.GetHashCode() : 41) ^ ((int)def.Theme * 7919);

            // Riverside has a far town instead of hills.
            if (def.Theme == TrackTheme.Riverside)
            {
                var rivBuilder = new SceneryMeshBuilder();
                BuildRealRiversideSkyline(rivBuilder, mid, field.SlabTopY - 4f, innerRx, innerRz, outerRx, outerRz, seed);
                rivBuilder.Surface = RealLook.None;
                rivBuilder.SurfaceShade = 0f;

                Mesh rivMesh = rivBuilder.ToMesh("HorizonRing_Real_" + def.Theme);
                var rivGo = CartoonRacer.Build.MeshObject("HorizonRing", sceneryRoot, rivMesh, RealLook.Surface(), false);
                rivGo.isStatic = true;
                var rivMr = rivGo.GetComponent<MeshRenderer>();
                if (rivMr != null)
                {
                    rivMr.shadowCastingMode = ShadowCastingMode.Off;
                    rivMr.receiveShadows = false;
                }
                return rivGo;
            }

            bool isBest = LookSettings.Current == LookTier.Best;
            int cols = isBest ? 320 : 200;
            float baseY = field.SlabTopY - 10f;

            Color skyHor = GetRealSkyHorizonColor(def);
            Color hazeCol = new Color(skyHor.r * 0.75f, skyHor.g * 0.75f, skyHor.b * 0.75f, 1f);

            // Near foot starts 60-90 m behind the main scenery edge (~halfSpan + 145..160 m)
            // while keeping far crests comfortably inside camera farClipPlane (600 m).
            float nearRx = Mathf.Clamp(halfSpanX + 145f, 315f, 385f);
            float nearRz = Mathf.Clamp(halfSpanZ + 150f, 305f, 375f);

            var acc = new HorizonMeshAccum(isBest ? 24000 : 16000, isBest ? 120000 : 75000);
            HorizonMeshAccum glowAcc = null;
            Color glowCol = Color.white;
            float glowStr = 1.45f;

            switch (def.Theme)
            {
                case TrackTheme.SunnyMeadow:
                    BuildRealMeadowHorizon(acc, def, mid, baseY, nearRx, nearRz, cols, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Farm:
                    BuildRealFarmHorizon(acc, mid, baseY, nearRx, nearRz, cols, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Forest:
                    BuildRealForestHorizon(acc, mid, baseY, halfSpanX, halfSpanZ, cols, isBest, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Swamp:
                    BuildRealSwampHorizon(acc, mid, baseY, halfSpanX, halfSpanZ, cols, isBest, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Dunes:
                    BuildRealDunesHorizon(acc, mid, baseY, nearRx, nearRz, cols, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Beach:
                    BuildRealBeachHorizon(acc, mid, field.SlabTopY - 0.68f, halfSpanX, halfSpanZ, cols, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Mesa:
                    BuildRealMesaHorizon(acc, mid, baseY, nearRx, nearRz, cols, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Glacier:
                    BuildRealGlacierHorizonV2(acc, mid, baseY, nearRx, nearRz, cols, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Volcano:
                    glowAcc = new HorizonMeshAccum(512, 1024);
                    glowCol = new Color(0.98f, 0.34f, 0.07f);
                    glowStr = 2.15f;
                    BuildRealVolcanoHorizonV2(acc, glowAcc, mid, baseY, halfSpanX, halfSpanZ, cols, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.RobotFactory:
                    glowAcc = new HorizonMeshAccum(2200, 3400);
                    glowCol = Color.white;
                    glowStr = def.Name == "Neon Moto GP" ? 1.50f : 1.30f;
                    BuildRealFactorySkylineV2(acc, glowAcc, def, mid, field.SlabTopY - 6f, halfSpanX, halfSpanZ, isBest, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.NeonCity:
                    glowAcc = new HorizonMeshAccum(isBest ? 15000 : 10000, isBest ? 23000 : 15000);
                    glowCol = Color.white;
                    glowStr = 1.48f;
                    BuildRealNightCitySkylineV2(acc, glowAcc, mid, field.SlabTopY - 6f, halfSpanX, halfSpanZ, isBest, skyHor, hazeCol, seed);
                    break;

                case TrackTheme.Mine:
                    BuildRealMineHorizonV2(acc, mid, baseY, halfSpanX, halfSpanZ, cols, seed);
                    break;

                case TrackTheme.CandyCanyon:
                    BuildRealCandyHorizonV2(acc, mid, baseY, nearRx, nearRz, cols, skyHor, hazeCol, seed);
                    break;

                default:
                    BuildRealDefaultHorizon(acc, mid, baseY, nearRx, nearRz, cols, skyHor, hazeCol, seed);
                    break;
            }

            Material realMat = RealLook.Surface();
            Mesh mesh = acc.ToMesh("HorizonRing_Real_" + def.Theme);
            var go = CartoonRacer.Build.MeshObject("HorizonRing", sceneryRoot, mesh, realMat, false);
            go.isStatic = true;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                RealMesh.SetMaterials(mr, mesh, realMat);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            if (glowAcc != null && glowAcc.TriangleCount > 0)
            {
                Material gMat = RealLook.Glow(glowCol, glowStr);
                Mesh gMesh = glowAcc.ToMesh("HorizonGlow_" + def.Theme);
                var gGo = CartoonRacer.Build.MeshObject("HorizonGlow_" + def.Theme, go.transform, gMesh, gMat, false);
                gGo.isStatic = true;
                var gMr = gGo.GetComponent<MeshRenderer>();
                if (gMr != null)
                {
                    gMr.shadowCastingMode = ShadowCastingMode.Off;
                    gMr.receiveShadows = false;
                }
            }

            return go;
        }

        static void HidePhotoSkyDoubles(Transform sceneryRoot)
        {
            if (sceneryRoot == null) return;
            var renderers = sceneryRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                string n = mr.gameObject.name;
                if (n == "Sun" || n == "Moon" || n == "SkySun" || n == "SkyMoon"
                    || n == "PaintedCloud" || n == "BigCloud" || n == "HorizonCloud")
                {
                    mr.enabled = false;
                }
            }
        }

        /// <summary>
        /// Eroded natural horizon ridge ring using multi-octave ridged noise, drainage couloirs and
        /// large-tile photo surfaces (via AddQuadWithUV) on inner rings to prevent repetition at distance.
        /// </summary>
        static void AddRealRidgedRing(SceneryMeshBuilder b, Vector3 center, float baseY,
                                      float rx, float rz, int segments,
                                      float minHeight, float maxHeight, float ridgeDepth,
                                      float plateauBias, float erosionStrength,
                                      int surfaceId, float largeTileScale,
                                      Color lowCol, Color midCol, Color highCol, int seed)
        {
            const int rows = 5;
            var grid = new Vector3[rows, segments];
            var cols = new Color[rows, segments];
            var arcU = new float[segments + 1];

            float[] rOff = { -ridgeDepth * 0.48f, -ridgeDepth * 0.14f, 0f, ridgeDepth * 0.45f, ridgeDepth * 0.95f };
            float[] hMul = { 0.00f, 0.46f, 1.00f, 0.88f, 0.04f };
            float circum = Mathf.PI * (rx + rz);

            for (int j = 0; j < segments; j++)
            {
                float u = j / (float)segments;
                arcU[j] = u * circum * largeTileScale;
                float a = u * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);

                float broad = SceneryNoise.Fbm2D(ca * 2.3f + 9.4f, sa * 2.3f - 6.7f, 3, seed);
                float ridgeRaw = SceneryNoise.Fbm2D(ca * 5.2f - 4.1f, sa * 5.2f + 7.8f, 3, seed + 53);
                float sharpRidge = 1.0f - Mathf.Abs(ridgeRaw * 2.0f - 1.0f);
                sharpRidge *= sharpRidge;
                float crag = SceneryNoise.Value2D(ca * 12.5f + 2.3f, sa * 12.5f - 5.1f, seed + 109);

                float combined = Mathf.Clamp01(broad * 0.56f + sharpRidge * (0.28f + erosionStrength * 0.22f) + (crag - 0.5f) * 0.18f);

                // Stepped mesa plateaus when plateauBias > 0.
                float plateau = Mathf.Clamp01((combined - 0.24f) * 2.1f);
                plateau = plateau < 0.34f ? plateau * 0.62f : (plateau < 0.72f ? 0.56f + (plateau - 0.34f) * 0.22f : 0.92f + (plateau - 0.72f) * 0.26f);
                float hFactor = Mathf.Lerp(combined, plateau, plateauBias);
                float peakH = Mathf.Lerp(minHeight, maxHeight, Mathf.Clamp01(hFactor));

                float rJitter = 0.93f + 0.15f * SceneryNoise.Value2D(ca * 4.1f, sa * 4.1f, seed + 173);
                float radX = rx * rJitter;
                float radZ = rz * rJitter;

                for (int r = 0; r < rows; r++)
                {
                    // Carve eroded drainage gullies along inner flanks.
                    float gully = (r == 1 || r == 2)
                        ? (SceneryNoise.Value2D(ca * 9.5f + r * 0.4f, sa * 9.5f - r * 0.3f, seed + 241) - 0.5f) * erosionStrength * 16f
                        : 0f;
                    float wx = center.x + ca * (radX + rOff[r] + gully);
                    float wz = center.z + sa * (radZ + rOff[r] + gully);
                    float wy = baseY + peakH * hMul[r];
                    grid[r, j] = new Vector3(wx, wy, wz);

                    Color c = r == 0 ? Palette.Darker(lowCol, 0.10f)
                            : (r == 1 ? midCol : (r == 2 ? highCol : (r == 3 ? Color.Lerp(highCol, midCol, 0.35f) : lowCol)));
                    cols[r, j] = c;
                }
            }
            arcU[segments] = circum * largeTileScale;

            b.Surface = surfaceId;
            b.SurfaceTint = surfaceId > 0 ? 0.32f : 0f;
            b.SurfaceShade = 0.08f;

            for (int r = 0; r < rows - 1; r++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int jn = (j + 1) % segments;
                    Vector3 v00 = grid[r, j], v01 = grid[r, jn], v11 = grid[r + 1, jn], v10 = grid[r + 1, j];
                    float u0 = arcU[j], u1 = arcU[j + 1];
                    Vector2 uv00 = new Vector2(u0, (v00.y - baseY) * largeTileScale);
                    Vector2 uv01 = new Vector2(u1, (v01.y - baseY) * largeTileScale);
                    Vector2 uv11 = new Vector2(u1, (v11.y - baseY) * largeTileScale);
                    Vector2 uv10 = new Vector2(u0, (v10.y - baseY) * largeTileScale);

                    Vector3 faceCenter = (v00 + v01 + v10 + v11) * 0.25f;
                    Vector3 toTrack = new Vector3(center.x - faceCenter.x, 0f, center.z - faceCenter.z).normalized;
                    Vector3 expected = r < 2 ? (toTrack * 0.72f + Vector3.up * 0.68f) : (-toTrack * 0.60f + Vector3.up * 0.80f);
                    if (Vector3.Dot(Vector3.Cross(v01 - v00, v11 - v00), expected) >= 0f)
                        b.AddQuadWithUV(v00, v01, v11, v10, cols[r, j], cols[r, jn], cols[r + 1, jn], cols[r + 1, j], uv00, uv01, uv11, uv10);
                    else
                        b.AddQuadWithUV(v00, v10, v11, v01, cols[r, j], cols[r + 1, j], cols[r + 1, jn], cols[r, jn], uv00, uv10, uv11, uv01);
                }
            }
            b.Surface = RealLook.None;
            b.SurfaceShade = 0f;
        }

        // Far town of old Baghdad: flat brick houses with rows of windows, date palms between them.
        static void BuildRealRiversideSkyline(SceneryMeshBuilder b, Vector3 mid, float baseY,
                                              float innerRx, float innerRz, float outerRx, float outerRz, int seed)
        {
            Color hazeBase  = new Color(0.755f, 0.700f, 0.595f);
            Color hazeTop   = new Color(0.835f, 0.790f, 0.700f);
            Color hazeAlt   = new Color(0.795f, 0.745f, 0.645f);
            Color outerLow  = new Color(0.820f, 0.795f, 0.745f);
            Color outerHigh = new Color(0.870f, 0.855f, 0.810f);

            const int blocks = 64;
            for (int i = 0; i < blocks; i++)
            {
                float a = (i / (float)blocks) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float rJit = 0.94f + 0.12f * SceneryNoise.Hash(i, 3, seed);
                Vector3 pos = new Vector3(mid.x + ca * innerRx * rJit, baseY, mid.z + sa * innerRz * rJit);
                Vector3 inward = new Vector3(-ca, 0f, -sa).normalized;
                Vector3 tangent = Vector3.Cross(Vector3.up, inward).normalized;
                bool southRiverVista = sa < -0.10f;
                if (!southRiverVista && SceneryNoise.Hash(i, 11, seed) < 0.14f) continue;

                float bw = Mathf.Lerp(14f, 34f, SceneryNoise.Hash(i, 17, seed));
                float bd = Mathf.Lerp(10f, 18f, SceneryNoise.Hash(i, 23, seed));
                float bh = Mathf.Lerp(9f, southRiverVista ? 19f : 16f, SceneryNoise.Hash(i, 29, seed));

                // Fine brick only: the patches of the plaster photo repeat like wallpaper on a whole house.
                float warm = SceneryNoise.Hash(i, 47, seed);
                Color wall = Color.Lerp((i % 2 == 0) ? hazeBase : hazeAlt, new Color(0.700f, 0.585f, 0.470f), warm * 0.55f);
                b.Surface = RealLook.YellowBrick;
                b.SurfaceTint = 0.10f;
                b.SurfaceShade = 0.06f;
                AddFlatHorizonBlock(b, pos, tangent, inward, bw, bh, bd, wall, hazeTop);
                AddRealHorizonWindows(b, pos, tangent, inward, bw, bh, bd, wall, seed + i * 31);
                b.Surface = RealLook.YellowBrick;
                b.SurfaceShade = 0.06f;

                if (SceneryNoise.Hash(i, 37, seed) > 0.45f)
                {
                    float w2 = bw * 0.48f;
                    float h2 = bh + Mathf.Lerp(2.5f, 5.5f, SceneryNoise.Hash(i, 41, seed));
                    Vector3 off = tangent * ((i % 2 == 0 ? 1f : -1f) * bw * 0.24f) - inward * 3.5f;
                    AddFlatHorizonBlock(b, pos + off, tangent, inward, w2, h2, bd * 0.8f, hazeAlt, hazeTop);
                }

                if (SceneryNoise.Hash(i, 53, seed) > 0.34f)
                {
                    b.Surface = RealLook.None;
                    int palms = 1 + (SceneryNoise.Hash(i, 59, seed) > 0.55f ? 1 : 0);
                    for (int p = 0; p < palms; p++)
                    {
                        float sideOff = (p == 0 ? 1f : -1f) * (bw * 0.52f + 4f + SceneryNoise.Hash(i, 61 + p, seed) * 6f);
                        Vector3 pp = pos + tangent * sideOff + inward * 6f;
                        float ph = Mathf.Lerp(16f, 25f, SceneryNoise.Hash(i, 71 + p, seed));
                        AddRealHorizonPalm(b, pp, tangent, inward, ph * 0.86f, seed + i * 17 + p * 5);
                    }
                }
            }

            b.Surface = RealLook.None;
            AddRealRidgedRing(b, mid, baseY - 2f, outerRx, outerRz, 56, 7f, 15f, 34f,
                0.78f, 0.25f, RealLook.None, 0.06f, outerLow, outerHigh, outerHigh, seed + 991);
        }

        /// <summary>Rows of small shaded windows and a parapet line on the side of a far house that faces the track.</summary>
        static void AddRealHorizonWindows(SceneryMeshBuilder b, Vector3 baseCenter, Vector3 right, Vector3 fwd,
                                          float width, float height, float depth, Color wall, int seed)
        {
            b.Surface = RealLook.None;
            b.SurfaceShade = 0f;
            Color pane = Color.Lerp(wall, new Color(0.24f, 0.19f, 0.15f), 0.72f);
            Color line = Color.Lerp(wall, new Color(0.42f, 0.34f, 0.27f), 0.45f);
            Vector3 face = baseCenter + fwd * (depth * 0.5f + 0.18f);
            // The lowest four metres stand behind the river bank.
            int floors = Mathf.Max(1, Mathf.FloorToInt((height - 5.2f) / 3.5f) + 1);
            int cols = Mathf.Max(2, Mathf.FloorToInt((width - 2.4f) / 3.1f));
            float stepX = (width - 2.4f) / cols;
            for (int f = 0; f < floors; f++)
            {
                float y = height - 2.9f - f * 3.5f;
                if (y < 1.5f) break;
                for (int c = 0; c < cols; c++)
                {
                    float pick = SceneryNoise.Hash(c + f * 41, 13, seed);
                    if (pick < 0.24f) continue;
                    float x = -width * 0.5f + 1.2f + (c + 0.5f) * stepX;
                    float hw = pick > 0.86f ? 0.92f : 0.50f;
                    Vector3 lo = face + right * x + Vector3.up * y;
                    Vector3 hi = lo + Vector3.up * 1.55f;
                    b.AddFlatQuad(lo + right * hw, hi + right * hw, hi - right * hw, lo - right * hw, pane, pane, pane, pane);
                }
            }
            Vector3 p0 = face + Vector3.up * (height - 0.75f);
            b.AddFlatQuad(p0 + right * (width * 0.5f), p0 + right * (width * 0.5f) + Vector3.up * 0.32f,
                p0 - right * (width * 0.5f) + Vector3.up * 0.32f, p0 - right * (width * 0.5f), line, line, line, line);
        }

        /// <summary>Far date palm: a thin bent trunk and fifteen drooping fronds with hanging leaflets, drawn in the plane
        /// that faces the track. The four broad leaves of the 1.3 silhouette read as a dark cross against the sky.</summary>
        static void AddRealHorizonPalm(SceneryMeshBuilder b, Vector3 basePos, Vector3 tangent, Vector3 inward,
                                       float height, int seed)
        {
            Color trunkLow = new Color(0.460f, 0.390f, 0.310f);
            Color trunkTop = new Color(0.575f, 0.500f, 0.395f);
            Color leafLow  = new Color(0.330f, 0.385f, 0.250f);
            Color leafSun  = new Color(0.560f, 0.605f, 0.365f);
            Color leafDry  = new Color(0.620f, 0.560f, 0.395f);

            Vector3 lean = tangent * ((SceneryNoise.Hash(seed, 1, 77) - 0.5f) * height * 0.16f);
            Vector3 mid = basePos + Vector3.up * (height * 0.46f) + lean * 0.30f;
            Vector3 crown = basePos + Vector3.up * (height * 0.84f) + lean;
            float r0 = height * 0.020f, r1 = height * 0.014f;
            b.AddFlatQuad(basePos + tangent * r0, mid + tangent * r1, mid - tangent * r1, basePos - tangent * r0, trunkLow, trunkTop, trunkTop, trunkLow);
            b.AddFlatQuad(mid + tangent * r1, crown + tangent * r1, crown - tangent * r1, mid - tangent * r1, trunkTop, trunkTop, trunkTop, trunkTop);

            const int fronds = 15;
            const int steps = 4;
            for (int k = 0; k < fronds; k++)
            {
                // Every second frond from the outside in, so the light upright ones lie on top of the hanging ones.
                float u = k / (float)(fronds - 1);
                float side = (k & 1) == 0 ? -1f : 1f;
                float open = Mathf.Lerp(-0.42f, 1.42f, u) + (SceneryNoise.Hash(seed, k, 5) - 0.5f) * 0.18f;
                float len = height * Mathf.Lerp(0.225f, 0.275f, SceneryNoise.Hash(seed, k, 9)) * Mathf.Lerp(0.82f, 1f, Mathf.Cos(open) * 0.5f + 0.5f);
                Vector3 dir = tangent * (side * Mathf.Cos(open)) + Vector3.up * Mathf.Sin(open);
                Vector3 root = crown + inward * (0.06f * k);
                Color sun = u < 0.16f ? leafDry : Color.Lerp(leafLow, leafSun, 0.30f + 0.70f * u);
                Color low = Color.Lerp(sun, leafLow, 0.62f);

                Vector3 lastTop = root, lastLow = root - Vector3.up * (len * 0.03f);
                for (int s = 1; s <= steps; s++)
                {
                    float q = s / (float)steps;
                    Vector3 top = root + dir * (len * q) - Vector3.up * (len * 0.52f * q * q);
                    float hang = len * 0.24f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, 0.10f + q * 0.90f));
                    Vector3 low2 = top - Vector3.up * hang + tangent * (side * hang * 0.30f);
                    AddFacingTriangle(b, lastTop, top, low2, inward, sun, sun, low);
                    AddFacingTriangle(b, lastTop, low2, lastLow, inward, sun, low, low);
                    lastTop = top;
                    lastLow = low2;
                }
            }
        }

        static void AddFacingTriangle(SceneryMeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 facing,
                                      Color c0, Color c1, Color c2)
        {
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), facing) >= 0f)
                b.AddFlatTriangle(p0, p1, p2, c0, c1, c2, normalUpBias: 0.85f);
            else
                b.AddFlatTriangle(p0, p2, p1, c0, c2, c1, normalUpBias: 0.85f);
        }

        // =====================================================================================
        //  DIRECT SHARED-VERTEX MESH ACCUMULATOR & FAST NOISE FOR REAL HORIZONS
        // =====================================================================================

        const int TerrainRows = 22;     // rows 0..19 near foot -> crest, rows 20..21 back (stop 2 rows after crest)
        const int CrestRowIndex = 19;
        const float NormalDiffStep = 4.0f;
        const float InvTwoPi = 1f / (Mathf.PI * 2f);

        sealed class HorizonMeshAccum
        {
            public readonly List<Vector3> Verts;
            public readonly List<Vector3> Norms;
            public readonly List<Color32> Colors;
            public readonly List<Vector4> Uvs;
            public readonly List<int> Tris;
            public List<int> LeafTris;

            public HorizonMeshAccum(int vertCap, int triCap)
            {
                Verts = new List<Vector3>(vertCap);
                Norms = new List<Vector3>(vertCap);
                Colors = new List<Color32>(vertCap);
                Uvs = new List<Vector4>(vertCap);
                Tris = new List<int>(triCap);
            }

            public int TriangleCount => (Tris.Count + (LeafTris != null ? LeafTris.Count : 0)) / 3;

            public int AddVertex(Vector3 p, Vector3 n, Color32 c, Vector4 uv)
            {
                int idx = Verts.Count;
                Verts.Add(p);
                Norms.Add(n);
                Colors.Add(c);
                Uvs.Add(uv);
                return idx;
            }

            public void AddTri(int a, int b, int c)
            {
                Tris.Add(a);
                Tris.Add(b);
                Tris.Add(c);
            }

            public void AddSolidQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n,
                                     Color32 ca, Color32 cb, Color32 cc, Color32 cd,
                                     Vector4 ua, Vector4 ub, Vector4 uc, Vector4 ud)
            {
                int i = Verts.Count;
                Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
                Norms.Add(n); Norms.Add(n); Norms.Add(n); Norms.Add(n);
                Colors.Add(ca); Colors.Add(cb); Colors.Add(cc); Colors.Add(cd);
                Uvs.Add(ua); Uvs.Add(ub); Uvs.Add(uc); Uvs.Add(ud);
                Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
                Tris.Add(i); Tris.Add(i + 2); Tris.Add(i + 3);
            }

            public void AddSolidTri(Vector3 a, Vector3 b, Vector3 c, Vector3 n,
                                    Color32 ca, Color32 cb, Color32 cc,
                                    Vector4 ua, Vector4 ub, Vector4 uc)
            {
                int i = Verts.Count;
                Verts.Add(a); Verts.Add(b); Verts.Add(c);
                Norms.Add(n); Norms.Add(n); Norms.Add(n);
                Colors.Add(ca); Colors.Add(cb); Colors.Add(cc);
                Uvs.Add(ua); Uvs.Add(ub); Uvs.Add(uc);
                Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
            }

            public void AddLeafCard(Vector3 foot, Vector3 up, Vector3 side, int card,
                                    Color32 colBot, Color32 colTop, Vector3 norm, float shade)
            {
                if (LeafTris == null) LeafTris = new List<int>(2048);
                float cardZ = 100f + Mathf.Clamp(card, 0, 15);
                float w = Mathf.Clamp01(shade);
                Vector3 halfSide = side * 0.5f;
                Vector3 p0 = foot - halfSide;
                Vector3 p1 = foot + halfSide;
                Vector3 p2 = foot + up + halfSide;
                Vector3 p3 = foot + up - halfSide;

                int i = Verts.Count;
                Verts.Add(p0); Verts.Add(p1); Verts.Add(p2); Verts.Add(p3);
                Norms.Add(norm); Norms.Add(norm); Norms.Add(norm); Norms.Add(norm);
                Colors.Add(colBot); Colors.Add(colBot); Colors.Add(colTop); Colors.Add(colTop);
                Uvs.Add(new Vector4(0f, 0f, cardZ, w));
                Uvs.Add(new Vector4(1f, 0f, cardZ, w));
                Uvs.Add(new Vector4(1f, 1f, cardZ, w));
                Uvs.Add(new Vector4(0f, 1f, cardZ, w));
                LeafTris.Add(i); LeafTris.Add(i + 3); LeafTris.Add(i + 2);
                LeafTris.Add(i); LeafTris.Add(i + 2); LeafTris.Add(i + 1);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.indexFormat = Verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(Verts);
                mesh.SetNormals(Norms);
                mesh.SetColors(Colors);
                mesh.SetUVs(0, Uvs);
                bool hasLeaves = LeafTris != null && LeafTris.Count >= 3;
                if (hasLeaves)
                {
                    mesh.subMeshCount = 2;
                    mesh.SetTriangles(Tris, 0);
                    mesh.SetTriangles(LeafTris, 1);
                }
                else
                {
                    mesh.SetTriangles(Tris, 0);
                }
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        enum RealTerrainStyle
        {
            Rolling = 0,
            FarmFields = 1,
            Mountain = 2,
            ForestSlope = 3,
            SwampFlat = 4,
            Dunes = 5,
            BeachIslands = 6,
            Mesa = 7,
            Glacier = 8,
            VolcanoAsh = 9,
            MineWall = 10,
            Candy = 11
        }

        struct TerrainRingSpec
        {
            public Vector3 Center;
            public float BaseY;
            public float FootRx;
            public float FootRz;
            public float FrontDepth;
            public float BackDepth;
            public float MaxHeight;
            public float MinCrestFrac;
            public int Columns;
            public int Seed;

            public RealTerrainStyle Style;
            public float RidgedWeight;
            public float FbmWeight;
            public float RidgedFreq;
            public float FbmFreq;
            public float WarpAmp;
            public float WarpFreq;
            public float GullyStrength;
            public float GullyBaseFreq;

            public float SaddleAzRad;
            public float SaddleHalfWidth;
            public float SaddleDepth;

            public int SurfaceId;
            public float TileMetres;

            public Color FlatColA;
            public Color FlatColB;
            public Color SteepCol;
            public Color ScreeCol;
            public Color AccentColA;
            public Color AccentColB;
            public Color HazeColor;
            public Color SkyHorizon;
            public float HazeMix;
            public float BaseOcclusion;
            public float ClipY;
            public bool CapToSky;
        }

        static Color GetRealSkyHorizonColor(TrackDefinition def)
        {
            if (def == null) return RenderSettings.fogColor;
            if (def.Name == "Neon Moto GP")
                return new Color(0.380f, 0.270f, 0.520f, 1f);

            switch (def.Theme)
            {
                case TrackTheme.SunnyMeadow:
                case TrackTheme.Beach:
                case TrackTheme.Mesa:
                    return new Color(0.760f, 0.824f, 0.878f, 1f);
                case TrackTheme.Farm:
                case TrackTheme.Dunes:
                case TrackTheme.CandyCanyon:
                    return new Color(0.930f, 0.885f, 0.800f, 1f);
                case TrackTheme.Forest:
                case TrackTheme.Swamp:
                    return new Color(0.774f, 0.796f, 0.778f, 1f);
                case TrackTheme.Volcano:
                    return new Color(0.760f, 0.450f, 0.240f, 1f);
                case TrackTheme.Glacier:
                    return new Color(0.789f, 0.815f, 0.833f, 1f);
                case TrackTheme.RobotFactory:
                    return new Color(0.640f, 0.680f, 0.720f, 1f);
                case TrackTheme.NeonCity:
                    return new Color(0.380f, 0.270f, 0.520f, 1f);
                case TrackTheme.Mine:
                    return new Color(0.055f, 0.062f, 0.080f, 1f);
                default:
                    return RenderSettings.fogColor;
            }
        }

        static Color32 ToOpaque32(Color c)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f),
                255);
        }

        static Color CapColorBelowSky(Color c, Color skyHor)
        {
            float capR = Mathf.Max(0.10f, skyHor.r * 0.62f);
            float capG = Mathf.Max(0.10f, skyHor.g * 0.62f);
            float capB = Mathf.Max(0.10f, skyHor.b * 0.62f);
            return new Color(
                c.r > capR ? capR : c.r,
                c.g > capG ? capG : c.g,
                c.b > capB ? capB : c.b,
                1f);
        }

        static Color ClampAlbedo(Color c, float minVal = 0.10f, float maxVal = 0.42f)
        {
            return new Color(
                Mathf.Clamp(c.r, minVal, maxVal),
                Mathf.Clamp(c.g, minVal, maxVal),
                Mathf.Clamp(c.b, minVal, maxVal),
                1f);
        }

        static float FastHash2D(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= (h >> 16);
                return (h & 0x00FFFFFFu) * (1f / 16777216f);
            }
        }

        static float FastVal2D(float x, float y, int seed)
        {
            int ix = (int)x;
            if (x < ix) ix--;
            int iy = (int)y;
            if (y < iy) iy--;
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            float a = FastHash2D(ix, iy, seed);
            float b = FastHash2D(ix + 1, iy, seed);
            float c = FastHash2D(ix, iy + 1, seed);
            float d = FastHash2D(ix + 1, iy + 1, seed);

            float ab = a + (b - a) * ux;
            float cd = c + (d - c) * ux;
            return ab + (cd - ab) * uy;
        }

        static float FastVal2DPeriodicX(float x, float y, int periodX, int seed)
        {
            int ix = (int)x;
            if (x < ix) ix--;
            int iy = (int)y;
            if (y < iy) iy--;
            float fx = x - ix;
            float fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);

            int x0 = ix % periodX;
            if (x0 < 0) x0 += periodX;
            int x1 = x0 + 1;
            if (x1 >= periodX) x1 = 0;

            float a = FastHash2D(x0, iy, seed);
            float b = FastHash2D(x1, iy, seed);
            float c = FastHash2D(x0, iy + 1, seed);
            float d = FastHash2D(x1, iy + 1, seed);

            float ab = a + (b - a) * ux;
            float cd = c + (d - c) * ux;
            return ab + (cd - ab) * uy;
        }

        static float FastFbm2(float x, float y, int seed)
        {
            float n0 = FastVal2D(x, y, seed);
            float rx = (0.80f * x - 0.60f * y) * 2.03f + 13.7f;
            float ry = (0.60f * x + 0.80f * y) * 2.03f + 29.1f;
            float n1 = FastVal2D(rx, ry, seed + 97);
            return n0 * 0.6666667f + n1 * 0.3333333f;
        }

        static float FastFbm3(float x, float y, int seed)
        {
            float n0 = FastVal2D(x, y, seed);
            float rx = (0.80f * x - 0.60f * y) * 2.03f + 13.7f;
            float ry = (0.60f * x + 0.80f * y) * 2.03f + 29.1f;
            float n1 = FastVal2D(rx, ry, seed + 97);
            float rx2 = (0.80f * rx - 0.60f * ry) * 2.03f + 13.7f;
            float ry2 = (0.60f * rx + 0.80f * ry) * 2.03f + 29.1f;
            float n2 = FastVal2D(rx2, ry2, seed + 194);
            return (n0 * 4f + n1 * 2f + n2) * (1f / 7f);
        }

        /// <summary>
        /// 6-octave ridged multifractal with per-octave gain feedback from the previous octave,
        /// sampled in world (x, z) with domain rotation between octaves.
        /// </summary>
        static float RidgedMultifractal6(float x, float z, float baseFreq, float gain, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float weight = 1.0f;
            float norm = 0f;
            float px = x * baseFreq;
            float pz = z * baseFreq;

            for (int o = 0; o < 6; o++)
            {
                float n = FastVal2D(px, pz, seed + o * 137);
                float sig = 1.0f - Mathf.Abs(n * 2.0f - 1.0f);
                sig *= sig;
                sig *= weight;
                weight = sig * gain;
                if (weight > 1f) weight = 1f;
                else if (weight < 0f) weight = 0f;

                sum += sig * amp;
                norm += amp;

                float nx = 0.80f * px - 0.60f * pz;
                float nz = 0.60f * px + 0.80f * pz;
                px = nx * 2.04f + 19.31f;
                pz = nz * 2.04f + 37.73f;
                amp *= 0.5f;
            }
            return norm > 0f ? Mathf.Clamp01(sum / norm) : 0f;
        }

        // =====================================================================================
        //  UNIFIED POLAR TERRAIN RING GENERATOR (SHARED VERTICES, 4 m CENTRAL-DIFFERENCE NORMALS)
        // =====================================================================================

        static float EvalRingEnvelope(float rOff, in TerrainRingSpec spec, out float frontT)
        {
            if (rOff <= 0f)
            {
                frontT = 0f;
                return 0f;
            }

            float u = rOff / Mathf.Max(1f, spec.FrontDepth);
            if (u <= 1f)
            {
                frontT = u;
                switch (spec.Style)
                {
                    case RealTerrainStyle.Mesa:
                        if (u < 0.40f)
                        {
                            float s = u / 0.40f;
                            return 0.32f * Mathf.Pow(s, 1.35f);
                        }
                        if (u < 0.72f)
                            return 0.32f + 0.64f * SceneryNoise.SmoothStep(0.40f, 0.72f, u);
                        return 0.96f + 0.04f * SceneryNoise.SmoothStep(0.72f, 1.00f, u);

                    case RealTerrainStyle.Mountain:
                    case RealTerrainStyle.Glacier:
                    case RealTerrainStyle.VolcanoAsh:
                    case RealTerrainStyle.MineWall:
                    {
                        float s = SceneryNoise.SmoothStep(0f, 1f, u);
                        return Mathf.Pow(s, 1.18f);
                    }

                    case RealTerrainStyle.BeachIslands:
                    case RealTerrainStyle.Dunes:
                        return SceneryNoise.SmoothStep(0f, 1f, u);

                    default:
                        return SceneryNoise.SmootherStep(0f, 1f, u);
                }
            }

            frontT = 1f;
            float b = Mathf.Clamp01((rOff - spec.FrontDepth) / Mathf.Max(1f, spec.BackDepth));
            float backDrop = spec.Style == RealTerrainStyle.BeachIslands ? 0.22f
                : (spec.Style == RealTerrainStyle.Glacier || spec.Style == RealTerrainStyle.Mountain
                   || spec.Style == RealTerrainStyle.Dunes ? 0.54f : 0.68f);
            return 1f - (1f - backDrop) * (b * b);
        }

        static float EvalRingHeight(float wx, float wz, float warpX, float warpZ,
                                    float cachedGapRaw, bool evalGapLive, int gullyPeriod,
                                    in TerrainRingSpec spec,
                                    out float ridgedOut, out float gullyOut, out float frontTOut, out float islandOut)
        {
            float dx = wx - spec.Center.x;
            float dz = wz - spec.Center.z;
            float r = Mathf.Sqrt(dx * dx + dz * dz);
            float invR = r > 1f ? (1f / r) : 1f;
            float ca = dx * invR;
            float sa = dz * invR;

            float rx = spec.FootRx;
            float rz = spec.FootRz;
            float rFoot = Mathf.Sqrt(rx * rx * ca * ca + rz * rz * sa * sa);
            float rOff = r - rFoot;

            float env = EvalRingEnvelope(rOff, in spec, out frontTOut);
            if (env <= 0.0001f)
            {
                ridgedOut = 0f;
                gullyOut = 0f;
                islandOut = 0f;
                return 0f;
            }

            float px = wx + warpX;
            float pz = wz + warpZ;

            float gain = spec.Style == RealTerrainStyle.Glacier || spec.Style == RealTerrainStyle.MineWall ? 2.15f : 1.95f;
            float ridged = RidgedMultifractal6(px, pz, spec.RidgedFreq, gain, spec.Seed + 101);
            float fbm = FastFbm3(px * spec.FbmFreq - 19.4f, pz * spec.FbmFreq + 31.7f, spec.Seed + 211);
            ridgedOut = ridged;

            float gapRaw = evalGapLive
                ? FastFbm2(wx * 0.0017f + 71.3f, wz * 0.0017f - 53.1f, spec.Seed + 401)
                : cachedGapRaw;

            float gapMask;
            float h;
            islandOut = 1f;

            switch (spec.Style)
            {
                case RealTerrainStyle.Mesa:
                {
                    // Wide desert flats between crisp stepped table mountains.
                    float stepA = SceneryNoise.SmootherStep(0.30f, 0.50f, gapRaw);
                    float stepB = SceneryNoise.SmootherStep(0.58f, 0.78f, gapRaw);
                    float mesaMass = Mathf.Lerp(spec.MinCrestFrac, 1.0f, stepA * 0.58f + stepB * 0.42f);
                    float capVar = 0.80f + 0.20f * (spec.RidgedWeight * ridged + spec.FbmWeight * fbm);
                    h = env * mesaMass * capVar * spec.MaxHeight;
                    break;
                }

                case RealTerrainStyle.Dunes:
                {
                    // Long curved Sahara sand dunes: 1-|noise| sharp crests with asymmetric windward/leeward profile.
                    const float wX = 0.78f;
                    const float wZ = 0.625f;
                    float along = px * wX + pz * wZ;
                    float across = px * -wZ + pz * wX;
                    float curve = Mathf.Sin(across * 0.0095f + spec.Seed * 0.13f) * 26f
                                + (FastVal2D(px * 0.0042f, pz * 0.0042f, spec.Seed + 313) - 0.5f) * 34f;
                    float phase = (along + curve) * 0.0095f;
                    float f = phase - Mathf.Floor(phase);
                    // Gentle sunlit windward rise (0..0.72), sharp crest, steep dark lee slipface (0.72..1.0).
                    float asymProfile = f < 0.72f
                        ? Mathf.Pow(f / 0.72f, 0.86f)
                        : Mathf.Pow((1f - f) / 0.28f, 1.18f);
                    float nCrest = FastVal2D(px * 0.0056f + 17.1f, pz * 0.0056f - 23.4f, spec.Seed + 353);
                    float crestRidge = 1f - Mathf.Abs(nCrest * 2f - 1f);
                    gapMask = Mathf.Lerp(spec.MinCrestFrac, 1.0f, SceneryNoise.SmootherStep(0.22f, 0.78f, gapRaw));
                    float duneShape = Mathf.Clamp01(asymProfile * 0.58f + crestRidge * 0.28f + ridged * 0.14f);
                    h = env * duneShape * gapMask * spec.MaxHeight;
                    break;
                }

                case RealTerrainStyle.BeachIslands:
                {
                    float islRaw = evalGapLive
                        ? FastFbm2(wx * 0.0023f + 43.1f, wz * 0.0023f - 19.7f, spec.Seed + 457)
                        : cachedGapRaw;
                    float isl = SceneryNoise.SmootherStep(0.47f, 0.73f, islRaw);
                    islandOut = isl;
                    if (isl <= 0.001f)
                    {
                        gullyOut = 0f;
                        return 0f;
                    }
                    float shape = spec.RidgedWeight * ridged + spec.FbmWeight * fbm;
                    h = env * isl * (0.45f + 0.55f * shape) * spec.MaxHeight;
                    break;
                }

                case RealTerrainStyle.Candy:
                {
                    gapMask = Mathf.Lerp(spec.MinCrestFrac, 1.0f, SceneryNoise.SmootherStep(0.22f, 0.78f, gapRaw));
                    float rawShape = Mathf.Clamp01(spec.RidgedWeight * ridged + spec.FbmWeight * fbm) * gapMask;
                    // Gentle sponge-cake tiers with rounded shoulders and crisp biscuit cliff drops.
                    float terr = rawShape * 3.0f;
                    int ti = (int)terr;
                    float tf = terr - ti;
                    float stepped = (ti + SceneryNoise.SmootherStep(0.18f, 0.82f, tf)) * (1f / 3f);
                    h = env * Mathf.Lerp(rawShape, stepped, 0.42f) * spec.MaxHeight;
                    break;
                }

                default:
                {
                    gapMask = Mathf.Lerp(spec.MinCrestFrac, 1.0f, SceneryNoise.SmootherStep(0.22f, 0.78f, gapRaw));
                    float baseShape = Mathf.Clamp01(spec.RidgedWeight * ridged + spec.FbmWeight * fbm);
                    // Stretch dynamic range slightly so crests reach full max height while valleys breathe.
                    baseShape = Mathf.Clamp01(baseShape * 1.14f - 0.04f);
                    h = env * baseShape * gapMask * spec.MaxHeight;
                    break;
                }
            }

            // Optional localized saddle dip (e.g. Volcano Ring 1 opening a clear vista to the Hero Cone).
            if (spec.SaddleDepth > 0.001f)
            {
                float ang = Mathf.Atan2(dz, dx);
                float dAz = Mathf.Abs(WrapAngleDelta(ang, spec.SaddleAzRad)) / Mathf.Max(0.05f, spec.SaddleHalfWidth);
                if (dAz < 2.4f)
                {
                    float dip = Mathf.Exp(-(dAz * dAz));
                    h *= Mathf.Lerp(1f, 1f - spec.SaddleDepth, dip);
                }
            }

            // Fall-line erosion gullies: ridged noise stretched 5x in (angle * radius) and 0.6x in r,
            // strongest in the middle of the front slope, seamless around 0..2pi.
            float gullyCut = 0f;
            if (spec.GullyStrength > 0.001f && h > 0.25f)
            {
                float ang = Mathf.Atan2(dz, dx);
                if (ang < 0f) ang += Mathf.PI * 2f;
                float uAng = ang * InvTwoPi;
                float rCoord = r * (spec.GullyBaseFreq * 0.6f);

                int pMeander = gullyPeriod / 3;
                if (pMeander < 8) pMeander = 8;
                float meander = (FastVal2DPeriodicX(uAng * pMeander, rCoord * 1.35f, pMeander, spec.Seed + 677) - 0.5f)
                              * (0.45f / gullyPeriod);
                float uM = uAng + meander;

                float g0 = FastVal2DPeriodicX(uM * gullyPeriod, rCoord, gullyPeriod, spec.Seed + 701);
                float gr0 = 1f - Mathf.Abs(g0 * 2f - 1f);
                gr0 *= gr0;

                int p2 = gullyPeriod * 2;
                float g1 = FastVal2DPeriodicX(uM * p2 + 0.37f, rCoord * 2.05f + 11.3f, p2, spec.Seed + 739);
                float gr1 = 1f - Mathf.Abs(g1 * 2f - 1f);
                gr1 *= gr1;

                float gullyRaw = gr0 * 0.70f + gr1 * 0.30f;
                float midSlope = Mathf.Sin(frontTOut * Mathf.PI);
                midSlope = midSlope * (0.70f + 0.30f * midSlope);
                gullyCut = gullyRaw * midSlope;
                h = Mathf.Max(0f, h - h * spec.GullyStrength * gullyCut);
            }

            gullyOut = gullyCut;
            return h;
        }

        static Color PickFieldColor4(int ix, int iz, int seed, Color c0, Color c1, Color c2, Color c3)
        {
            float h = FastHash2D(ix * 19 + 5, iz * 37 + 11, seed);
            if (h < 0.25f) return c0;
            if (h < 0.50f) return c1;
            if (h < 0.75f) return c2;
            return c3;
        }

        static void SampleSmoothFieldGrid(float wx, float wz, float cellW, float cellH, int seed,
                                          Color c0, Color c1, Color c2, Color c3,
                                          out Color fieldCol, out float hedgeMask)
        {
            const float cosA = 0.9135f;
            const float sinA = 0.4067f;
            float rx = wx * cosA - wz * sinA;
            float rz = wx * sinA + wz * cosA;

            float gx = rx / cellW;
            float gz = rz / cellH;
            int ix = (int)gx; if (gx < ix) ix--;
            int iz = (int)gz; if (gz < iz) iz--;
            float fx = gx - ix;
            float fz = gz - iz;

            // Smooth 10 m transition across field borders (never hard edges).
            float bx = Mathf.Clamp(10f / cellW, 0.06f, 0.32f);
            float bz = Mathf.Clamp(10f / cellH, 0.06f, 0.32f);
            float tx = SceneryNoise.SmoothStep(1f - bx, 1f, fx);
            float tz = SceneryNoise.SmoothStep(1f - bz, 1f, fz);

            Color p00 = PickFieldColor4(ix, iz, seed, c0, c1, c2, c3);
            Color p10 = PickFieldColor4(ix + 1, iz, seed, c0, c1, c2, c3);
            Color p01 = PickFieldColor4(ix, iz + 1, seed, c0, c1, c2, c3);
            Color p11 = PickFieldColor4(ix + 1, iz + 1, seed, c0, c1, c2, c3);

            Color r0 = Color.Lerp(p00, p10, tx);
            Color r1 = Color.Lerp(p01, p11, tx);
            fieldCol = Color.Lerp(r0, r1, tz);

            float edgeDist = Mathf.Min(Mathf.Min(fx, 1f - fx) * cellW, Mathf.Min(fz, 1f - fz) * cellH);
            hedgeMask = 1f - SceneryNoise.SmoothStep(1.5f, 9.5f, edgeDist);
        }

        static Color32 EvalTerrainColor(float wx, float wz, float h, Vector3 norm,
                                        float ridged, float gully, float frontT,
                                        in TerrainRingSpec spec, out float occOut)
        {
            float ny = Mathf.Clamp01(norm.y);
            float elevNorm = Mathf.Clamp01(h / Mathf.Max(1f, spec.MaxHeight));
            float patchN = FastFbm2(wx * 0.011f + 7.3f, wz * 0.011f - 13.9f, spec.Seed + 811);
            float fineN = FastVal2D(wx * 0.028f - 19.1f, wz * 0.028f + 23.7f, spec.Seed + 857);

            // Steep rock threshold around 34 degrees (cos 34 = 0.829), blended smoothly over ~10 m.
            float steepRock = SceneryNoise.SmoothStep(0.875f, 0.775f, ny + (patchN - 0.5f) * 0.05f);
            // Foot scree apron blended smoothly over the lower 15-20 m of the slope.
            float screeMask = (1f - SceneryNoise.SmoothStep(0.04f, 0.24f, frontT)) * (1f - steepRock * 0.40f);

            Color c = Color.Lerp(spec.FlatColA, spec.FlatColB, Mathf.Clamp01(patchN * 0.72f + fineN * 0.28f));
            float extraOcc = 0f;

            switch (spec.Style)
            {
                case RealTerrainStyle.Rolling:
                {
                    // Sunny Meadow / Dirt Rally: rolling downs with hedges & dark woodland patches.
                    Color fieldCol;
                    float hedgeMask;
                    SampleSmoothFieldGrid(wx, wz, 96f, 76f, spec.Seed + 907,
                        spec.FlatColA, spec.FlatColB,
                        Color.Lerp(spec.FlatColA, spec.ScreeCol, 0.35f),
                        Color.Lerp(spec.FlatColB, spec.FlatColA, 0.45f),
                        out fieldCol, out hedgeMask);
                    c = Color.Lerp(c, fieldCol, 0.68f);

                    float woodNoise = FastFbm2(wx * 0.0085f + 31.4f, wz * 0.0085f - 27.1f, spec.Seed + 941);
                    float woodPatch = SceneryNoise.SmoothStep(0.55f, 0.70f, woodNoise) * (1f - steepRock * 0.8f);
                    float hedge = hedgeMask * (1f - steepRock * 0.85f) * 0.65f;
                    float darkVeg = Mathf.Max(woodPatch * 0.88f, hedge);
                    c = Color.Lerp(c, spec.AccentColA, darkVeg);
                    extraOcc += darkVeg * 0.14f;

                    c = Color.Lerp(c, spec.SteepCol, steepRock);
                    c = Color.Lerp(c, spec.ScreeCol, screeMask * 0.55f);
                    break;
                }

                case RealTerrainStyle.FarmFields:
                {
                    // Farm: low wide hills with golden wheat, ploughed soil, pasture & hedgerow lines.
                    Color fieldCol;
                    float hedgeMask;
                    SampleSmoothFieldGrid(wx, wz, 108f, 82f, spec.Seed + 919,
                        spec.FlatColA, spec.FlatColB, spec.AccentColA, spec.AccentColB,
                        out fieldCol, out hedgeMask);
                    c = fieldCol;
                    Color hedgeCol = new Color(0.11f, 0.16f, 0.09f);
                    float hedge = hedgeMask * (1f - steepRock * 0.8f) * 0.72f;
                    c = Color.Lerp(c, hedgeCol, hedge);
                    c = Color.Lerp(c, spec.SteepCol, steepRock * 0.85f);
                    c = Color.Lerp(c, spec.ScreeCol, screeMask * 0.35f);
                    extraOcc += hedge * 0.10f;
                    break;
                }

                case RealTerrainStyle.ForestSlope:
                {
                    // Forest: wooded lower/mid slopes, mist pooling in low valleys, bare rocky mountains above.
                    float alpineRock = SceneryNoise.SmoothStep(0.48f, 0.74f, elevNorm + (patchN - 0.5f) * 0.16f);
                    float rockMask = Mathf.Max(steepRock, alpineRock * 0.85f);
                    c = Color.Lerp(c, spec.SteepCol, rockMask);
                    c = Color.Lerp(c, spec.ScreeCol, screeMask * 0.45f);

                    // Mist settling softly in low valleys and gullies.
                    float valleyMist = (1f - SceneryNoise.SmoothStep(0.08f, 0.44f, elevNorm))
                                     * (0.45f + 0.55f * Mathf.Clamp01(gully * 1.4f + (1f - elevNorm) * 0.6f));
                    c = Color.Lerp(c, spec.AccentColA, valleyMist * 0.48f);
                    break;
                }

                case RealTerrainStyle.Dunes:
                {
                    // Sharp contrast between soft sunlit windward sand and steep dark lee slipface.
                    float leeAlign = norm.x * 0.78f + norm.z * 0.625f;
                    float leeMask = SceneryNoise.SmoothStep(-0.04f, 0.24f, leeAlign);
                    c = Color.Lerp(c, spec.SteepCol, leeMask * 0.88f);
                    c = Color.Lerp(c, spec.ScreeCol, screeMask * 0.45f);
                    extraOcc += leeMask * 0.05f;
                    break;
                }

                case RealTerrainStyle.BeachIslands:
                {
                    // Sandy beach right near the water, dark wet coastal cliffs (>34 deg), lush tropical scrub inland.
                    float beachBand = 1f - SceneryNoise.SmoothStep(2.0f, 9.5f, h);
                    c = Color.Lerp(c, spec.SteepCol, steepRock);
                    c = Color.Lerp(c, spec.ScreeCol, beachBand * (1f - steepRock * 0.55f));
                    break;
                }

                case RealTerrainStyle.Mesa:
                {
                    // Horizontal geological strata bands on vertical cliffs, buff scree apron at foot, dusty caprock top.
                    float strataWarp = (patchN - 0.5f) * 7.5f;
                    float yStrata = h + strataWarp;
                    float bandWave = Mathf.Sin(yStrata * 0.34f) * 0.5f + 0.5f;
                    float thinSeam = Mathf.Pow(Mathf.Abs(Mathf.Sin(yStrata * 0.78f + 0.7f)), 7.0f);

                    Color cliffCol = Color.Lerp(spec.SteepCol, spec.AccentColA, SceneryNoise.SmoothStep(0.32f, 0.72f, bandWave));
                    cliffCol = Color.Lerp(cliffCol, spec.AccentColB, thinSeam * 0.55f);

                    float screeZone = 1f - SceneryNoise.SmoothStep(0.18f, 0.42f, frontT);
                    float capZone = SceneryNoise.SmoothStep(0.68f, 0.84f, frontT) * (1f - steepRock);

                    c = Color.Lerp(spec.ScreeCol, cliffCol, Mathf.Max(steepRock, 1f - screeZone));
                    c = Color.Lerp(c, spec.FlatColA, capZone * 0.75f);
                    c = Color.Lerp(c, spec.ScreeCol, screeZone * (1f - steepRock * 0.55f) * 0.82f);
                    break;
                }

                case RealTerrainStyle.Glacier:
                {
                    // Alpine rock faces (> 45 deg), snow on slopes < 45 deg (cos 45 = 0.707), blue shade in shadow/gullies.
                    float snowMask = SceneryNoise.SmoothStep(0.340f, 0.540f, ny + gully * 0.14f + (patchN - 0.5f) * 0.10f);
                    // Glacier sun direction (SunPitch 17.1, SunYaw 48).
                    const float sunX = -0.710f;
                    const float sunY =  0.294f;
                    const float sunZ = -0.639f;
                    float sunDot = norm.x * sunX + norm.y * sunY + norm.z * sunZ;
                    float shadeBlue = SceneryNoise.SmoothStep(0.28f, -0.22f, sunDot) * 0.55f + gully * 0.25f;

                    Color rockCol = Color.Lerp(spec.SteepCol, spec.AccentColB, Mathf.Clamp01(shadeBlue * 0.55f));
                    Color snowCol = Color.Lerp(spec.FlatColA, spec.AccentColA, Mathf.Clamp01(shadeBlue));
                    c = Color.Lerp(rockCol, snowCol, snowMask);
                    c = Color.Lerp(c, spec.ScreeCol, screeMask * 0.42f);
                    break;
                }

                case RealTerrainStyle.Candy:
                {
                    // Hills of baked sponge cake, icing on gentle upper tops (cream + a little warm pink, NO purple),
                    // baked biscuit cliffs (> 34 deg) and rich poured chocolate at foot & deep gullies.
                    float icingTop = SceneryNoise.SmoothStep(0.84f, 0.93f, ny)
                                   * SceneryNoise.SmoothStep(0.28f, 0.58f, elevNorm + (patchN - 0.5f) * 0.16f - gully * 0.12f);
                    float pinkMask = SceneryNoise.SmoothStep(0.60f, 0.76f, FastFbm2(wx * 0.007f - 17.2f, wz * 0.007f + 41.3f, spec.Seed + 971));
                    Color icingCol = Color.Lerp(spec.AccentColA, spec.AccentColB, pinkMask * 0.78f);

                    c = Color.Lerp(c, spec.SteepCol, steepRock);
                    c = Color.Lerp(c, icingCol, icingTop);
                    float chocoPool = Mathf.Clamp01(screeMask * 0.85f + gully * 0.65f);
                    c = Color.Lerp(c, spec.ScreeCol, chocoPool * (1f - icingTop * 0.6f));
                    break;
                }

                default:
                {
                    c = Color.Lerp(c, spec.SteepCol, steepRock);
                    c = Color.Lerp(c, spec.ScreeCol, screeMask * 0.65f);
                    break;
                }
            }

            // Darker gullies, lighter ridges.
            float ridgeLight = Mathf.Clamp((ridged - 0.48f) * 0.24f, -0.08f, 0.14f);
            float gullyDark = gully * 0.34f;
            float reliefMul = Mathf.Clamp(1.0f + ridgeLight - gullyDark, 0.58f, 1.18f);
            c.r *= reliefMul;
            c.g *= reliefMul;
            c.b *= reliefMul;

            // Keep base terrain albedo strictly within [0.10, 0.42] (except dark Mine walls).
            float minA = spec.Style == RealTerrainStyle.MineWall ? 0.07f : 0.10f;
            c = ClampAlbedo(c, minA, spec.Style == RealTerrainStyle.Glacier ? 0.82f : (spec.Style == RealTerrainStyle.Dunes ? 0.70f : 0.42f));

            // Mix middle (35%) and far (60%) rings toward haze color (fog * 0.75), never lighter than sky behind it.
            if (spec.HazeMix > 0.001f)
                c = Color.Lerp(c, spec.HazeColor, spec.HazeMix);
            if (spec.CapToSky)
                c = CapColorBelowSky(c, spec.SkyHorizon);

            occOut = Mathf.Clamp01(spec.BaseOcclusion + gully * 0.22f + screeMask * 0.08f + extraOcc);
            return ToOpaque32(c);
        }

        static void AddRealTerrainRing(HorizonMeshAccum acc, in TerrainRingSpec spec)
        {
            int cols = spec.Columns;
            int stride = cols + 1;
            const int rows = TerrainRows;

            // Precompute column trig, foot ellipse radius, and row radial offsets (zero per-vertex allocations).
            var cosA = new float[stride];
            var sinA = new float[stride];
            var rFoot = new float[stride];
            var rowOff = new float[rows];

            for (int j = 0; j < stride; j++)
            {
                float a = (j == cols ? 0f : (j / (float)cols) * (Mathf.PI * 2f));
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                cosA[j] = ca;
                sinA[j] = sa;
                rFoot[j] = Mathf.Sqrt(spec.FootRx * spec.FootRx * ca * ca + spec.FootRz * spec.FootRz * sa * sa);
            }

            // 20 rows from near foot (0) to crest (19), plus 2 rows behind crest (20, 21).
            for (int r = 0; r <= CrestRowIndex; r++)
            {
                float u = r / (float)CrestRowIndex;
                if (spec.Style == RealTerrainStyle.Mesa)
                {
                    // Pack rows slightly tighter around the sheer cliff band (0.38..0.72).
                    if (r <= 7) u = (r / 7f) * 0.40f;
                    else if (r <= 14) u = 0.40f + ((r - 7) / 7f) * 0.32f;
                    else u = 0.72f + ((r - 14) / 5f) * 0.28f;
                }
                rowOff[r] = u * spec.FrontDepth;
            }
            rowOff[20] = spec.FrontDepth + spec.BackDepth * 0.45f;
            rowOff[21] = spec.FrontDepth + spec.BackDepth;

            float rMean = (spec.FootRx + spec.FootRz) * 0.5f + spec.FrontDepth * 0.5f;
            float circum = Mathf.PI * 2f * rMean;
            float tile = Mathf.Clamp(spec.TileMetres, 18f, 40f);
            float invTile = 1f / tile;
            float uRings = Mathf.Max(8f, Mathf.Round(circum * invTile));
            int gullyPeriod = Mathf.Max(24, Mathf.RoundToInt(circum * spec.GullyBaseFreq * 5f));
            bool liveGap = spec.Style == RealTerrainStyle.Mesa || spec.Style == RealTerrainStyle.BeachIslands;
            bool clipSubmerged = spec.Style == RealTerrainStyle.BeachIslands;
            float surfZ = spec.SurfaceId > 0 ? (float)spec.SurfaceId : 0f;

            // Every column is worked out on its own (shared among the processor cores), then the vertices are added row by row.
            var ringPos = new Vector3[rows * stride];
            var ringNrm = new Vector3[rows * stride];
            var ringCol = new Color32[rows * stride];
            var ringUv = new Vector4[rows * stride];
            TerrainRingSpec ring = spec;

            RowWork.For(stride, j =>
            {
                float slopeLen = 0f, prevX = 0f, prevY = 0f, prevZ = 0f;
                for (int r = 0; r < rows; r++)
                {
                    float rad = rFoot[j] + rowOff[r];
                    float wx = ring.Center.x + cosA[j] * rad;
                    float wz = ring.Center.z + sinA[j] * rad;

                    // Compute 40-80 m world-space domain warp once per vertex and reuse for +-4 m normal taps.
                    float warpX = (FastFbm2(wx * ring.WarpFreq + 13.7f, wz * ring.WarpFreq - 29.3f, ring.Seed + 11) - 0.5f) * (2f * ring.WarpAmp);
                    float warpZ = (FastFbm2(wx * ring.WarpFreq - 41.2f, wz * ring.WarpFreq + 17.9f, ring.Seed + 23) - 0.5f) * (2f * ring.WarpAmp);

                    float gapRaw = ring.Style == RealTerrainStyle.BeachIslands
                        ? FastFbm3(wx * 0.0023f + 43.1f, wz * 0.0023f - 19.7f, ring.Seed + 457)
                        : FastFbm3(wx * 0.0017f + 71.3f, wz * 0.0017f - 53.1f, ring.Seed + 401);

                    float ridged, gully, frontT, islandMask;
                    float h = EvalRingHeight(wx, wz, warpX, warpZ, gapRaw, false, gullyPeriod, in ring,
                        out ridged, out gully, out frontT, out islandMask);
                    float wy = ring.BaseY + h;

                    Vector3 normal;
                    if (clipSubmerged && islandMask <= 0.001f)
                    {
                        normal = Vector3.up;
                    }
                    else
                    {
                        float dummyR, dummyG, dummyF, dummyI;
                        float hL = EvalRingHeight(wx - NormalDiffStep, wz, warpX, warpZ, gapRaw, liveGap, gullyPeriod, in ring,
                            out dummyR, out dummyG, out dummyF, out dummyI);
                        float hR = EvalRingHeight(wx + NormalDiffStep, wz, warpX, warpZ, gapRaw, liveGap, gullyPeriod, in ring,
                            out dummyR, out dummyG, out dummyF, out dummyI);
                        float hD = EvalRingHeight(wx, wz - NormalDiffStep, warpX, warpZ, gapRaw, liveGap, gullyPeriod, in ring,
                            out dummyR, out dummyG, out dummyF, out dummyI);
                        float hU = EvalRingHeight(wx, wz + NormalDiffStep, warpX, warpZ, gapRaw, liveGap, gullyPeriod, in ring,
                            out dummyR, out dummyG, out dummyF, out dummyI);

                        float dhdx = (hR - hL) * (0.5f / NormalDiffStep);
                        float dhdz = (hU - hD) * (0.5f / NormalDiffStep);
                        float invLen = 1f / Mathf.Sqrt(dhdx * dhdx + 1f + dhdz * dhdz);
                        normal = new Vector3(-dhdx * invLen, invLen, -dhdz * invLen);
                    }

                    if (r > 0)
                    {
                        float ddx = wx - prevX;
                        float ddy = wy - prevY;
                        float ddz = wz - prevZ;
                        slopeLen += Mathf.Sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
                    }
                    prevX = wx;
                    prevY = wy;
                    prevZ = wz;

                    float occ;
                    Color32 col32 = EvalTerrainColor(wx, wz, h, normal, ridged, gully, frontT, in ring, out occ);
                    float uCoord = (j / (float)cols) * uRings;
                    float vCoord = slopeLen * invTile;
                    Vector4 uv = new Vector4(uCoord, vCoord, surfZ, occ);

                    int k = r * stride + j;
                    ringPos[k] = new Vector3(wx, wy, wz);
                    ringNrm[k] = normal;
                    ringCol[k] = col32;
                    ringUv[k] = uv;
                }
            });

            // Beach islands leave out quads that lie under water, so there a vertex is added when a quad first needs it.
            int baseVertIdx = acc.Verts.Count;
            var ringIdx = clipSubmerged ? new int[rows * stride] : null;
            if (clipSubmerged)
            {
                for (int k = 0; k < ringIdx.Length; k++) ringIdx[k] = -1;
            }
            else
            {
                acc.Verts.AddRange(ringPos);
                acc.Norms.AddRange(ringNrm);
                acc.Colors.AddRange(ringCol);
                acc.Uvs.AddRange(ringUv);
            }

            for (int r = 1; r < rows; r++)
            {
                if (clipSubmerged)
                {
                    float clipY = spec.ClipY;
                    for (int j = 0; j < cols; j++)
                    {
                        int k00 = (r - 1) * stride + j;
                        int k01 = k00 + 1;
                        int k10 = k00 + stride;
                        int k11 = k10 + 1;
                        if (ringPos[k00].y <= clipY
                            && ringPos[k01].y <= clipY
                            && ringPos[k10].y <= clipY
                            && ringPos[k11].y <= clipY)
                        {
                            continue;
                        }

                        int a00 = EmitRingVert(acc, ringIdx, ringPos, ringNrm, ringCol, ringUv, k00);
                        int a01 = EmitRingVert(acc, ringIdx, ringPos, ringNrm, ringCol, ringUv, k01);
                        int a10 = EmitRingVert(acc, ringIdx, ringPos, ringNrm, ringCol, ringUv, k10);
                        int a11 = EmitRingVert(acc, ringIdx, ringPos, ringNrm, ringCol, ringUv, k11);
                        acc.AddTri(a00, a01, a11);
                        acc.AddTri(a00, a11, a10);
                    }
                }
                else
                {
                    int row0 = baseVertIdx + (r - 1) * stride;
                    int row1 = baseVertIdx + r * stride;
                    for (int j = 0; j < cols; j++)
                    {
                        int a00 = row0 + j;
                        int a01 = a00 + 1;
                        int a10 = row1 + j;
                        int a11 = a10 + 1;
                        acc.AddTri(a00, a01, a11);
                        acc.AddTri(a00, a11, a10);
                    }
                }
            }
        }

        static int EmitRingVert(HorizonMeshAccum acc, int[] ringIdx,
                                Vector3[] ringPos, Vector3[] ringNrm, Color32[] ringCol, Vector4[] ringUv, int k)
        {
            int idx = ringIdx[k];
            if (idx >= 0) return idx;
            idx = acc.AddVertex(ringPos[k], ringNrm[k], ringCol[k], ringUv[k]);
            ringIdx[k] = idx;
            return idx;
        }

        // =====================================================================================
        //  ALPHA-CUT LEAF TREELINE GENERATOR (FOREST & SWAMP — RealLook.Leaves(), NEVER TRIANGLES)
        // =====================================================================================

        static void AddRealLeafTreeline(HorizonMeshAccum acc, Vector3 center, float baseY,
                                        float rx, float rz, float bandDepth,
                                        int treeCount, float minH, float maxH, float minW, float maxW,
                                        int[] cards, Color tintBotA, Color tintBotB, Color tintTopA, Color tintTopB,
                                        Color hazeCol, float hazeMix, bool addCrossCards,
                                        bool addBaseSkirt, int skirtSurface, Color skirtCol, int seed)
        {
            // Optional low solid dark wooded foot skirt behind the leaf cards so no sky leaks below tree bases.
            if (addBaseSkirt)
            {
                const int skirtCols = 160;
                int stride = skirtCols + 1;
                float circum = Mathf.PI * (rx + rz);
                float uTiles = Mathf.Max(8f, Mathf.Round(circum / 24f));
                float surfZ = skirtSurface > 0 ? (float)skirtSurface : 0f;
                Color32 cBot = ToOpaque32(Color.Lerp(skirtCol * 0.72f, hazeCol, hazeMix));
                Color32 cTop = ToOpaque32(Color.Lerp(skirtCol, hazeCol, hazeMix));
                int startIdx = acc.Verts.Count;

                for (int j = 0; j < stride; j++)
                {
                    float a = (j == skirtCols ? 0f : (j / (float)skirtCols) * (Mathf.PI * 2f));
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float rEll = Mathf.Sqrt(rx * rx * ca * ca + rz * rz * sa * sa) + bandDepth * 0.25f;
                    float wx = center.x + ca * rEll;
                    float wz = center.z + sa * rEll;
                    float canopy = FastFbm2(wx * 0.008f, wz * 0.008f, seed + 17);
                    float h = Mathf.Lerp(minH * 0.45f, minH * 0.72f, canopy);
                    Vector3 n = new Vector3(-ca * 0.75f, 0.66f, -sa * 0.75f).normalized;
                    float u = (j / (float)skirtCols) * uTiles;
                    acc.AddVertex(new Vector3(wx, baseY - 2f, wz), n, cBot, new Vector4(u, 0f, surfZ, 0.24f));
                    acc.AddVertex(new Vector3(wx, baseY + h, wz), n, cTop, new Vector4(u, h / 24f, surfZ, 0.14f));
                }
                for (int j = 0; j < skirtCols; j++)
                {
                    int i0 = startIdx + j * 2;
                    int i1 = i0 + 2;
                    // Inward-facing quad: (bot0, bot1, top1, top0) -> Cross(+tangent, +up) = -radial (inward!).
                    acc.AddTri(i0, i1, i1 + 1);
                    acc.AddTri(i0, i1 + 1, i0 + 1);
                }
            }

            // Many small irregular alpha-cut tree-top cards at 3 scales of height noise (zero sharp triangles).
            int cardLen = cards.Length;
            for (int i = 0; i < treeCount; i++)
            {
                float h0 = FastHash2D(i, 3, seed);
                float h1 = FastHash2D(i, 11, seed);
                float h2 = FastHash2D(i, 19, seed);
                float h3 = FastHash2D(i, 29, seed);
                float h4 = FastHash2D(i, 41, seed);

                float a = ((i + (h0 - 0.5f) * 0.78f) / treeCount) * (Mathf.PI * 2f);
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                float rEll = Mathf.Sqrt(rx * rx * ca * ca + rz * rz * sa * sa);
                float rOff = (h1 - 0.5f) * bandDepth;
                float wx = center.x + ca * (rEll + rOff);
                float wz = center.z + sa * (rEll + rOff);

                // 3-scale organic canopy skyline variation (broad grove + cluster + individual tree).
                float broad = FastVal2D(wx * 0.0055f + 9.1f, wz * 0.0055f - 14.3f, seed + 71);
                float med   = FastVal2D(wx * 0.022f - 6.7f, wz * 0.022f + 19.4f, seed + 131);
                float hNorm = Mathf.Clamp01(broad * 0.42f + med * 0.34f + h2 * 0.24f);

                float treeH = Mathf.Lerp(minH, maxH, hNorm);
                float treeW = Mathf.Lerp(minW, maxW, h3);

                Vector3 inward = new Vector3(-ca, 0f, -sa);
                Vector3 tangent = new Vector3(-sa, 0f, ca);
                float yawJit = (h4 - 0.5f) * 0.90f;
                float cy = Mathf.Cos(yawJit);
                float sy = Mathf.Sin(yawJit);
                Vector3 sideDir = tangent * cy + inward * sy;

                float lean = (h0 - 0.5f) * 0.14f;
                Vector3 upVec = (Vector3.up + tangent * lean).normalized * treeH;
                Vector3 foot = new Vector3(wx, baseY - 1.5f + hNorm * 2.5f, wz);
                Vector3 norm = (inward * 0.40f + Vector3.up * 0.92f).normalized;

                Color cBot = Color.Lerp(tintBotA, tintBotB, h3);
                Color cTop = Color.Lerp(tintTopA, tintTopB, h2);
                if (hazeMix > 0.001f)
                {
                    cBot = Color.Lerp(cBot, hazeCol, hazeMix);
                    cTop = Color.Lerp(cTop, hazeCol, hazeMix);
                }

                Color32 bot32 = ToOpaque32(cBot);
                Color32 top32 = ToOpaque32(cTop);
                int card = cards[i % cardLen];
                float shade = Mathf.Lerp(0.20f, 0.08f, hNorm);

                acc.AddLeafCard(foot, upVec, sideDir * treeW, card, bot32, top32, norm, shade);

                // Crossed secondary card on every 3rd tree for rich volumetric crown depth from aerial views.
                if (addCrossCards && (i % 3 == 0))
                {
                    Vector3 crossSide = (inward * cy - tangent * sy) * (treeW * 0.88f);
                    int card2 = cards[(i + 1) % cardLen];
                    acc.AddLeafCard(foot, upVec * 0.94f, crossSide, card2, bot32, top32, Vector3.up, shade + 0.04f);
                }
            }
        }

        // =====================================================================================
        //  PER-WORLD REAL HORIZON BUILDERS
        // =====================================================================================

        static void BuildRealMeadowHorizon(HorizonMeshAccum acc, TrackDefinition def, Vector3 mid, float baseY,
                                           float nearRx, float nearRz, int cols, Color skyHor, Color hazeCol, int seed)
        {
            bool isDirt = def.Surface == SurfaceType.Dirt;

            // Ring 1: Near rolling pastoral downs with hedges & dark woodland patches.
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = nearRx, FootRz = nearRz, FrontDepth = 74f, BackDepth = 24f,
                MaxHeight = 46f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 17,
                Style = RealTerrainStyle.Rolling,
                RidgedWeight = 0.30f, FbmWeight = 0.70f, RidgedFreq = 0.0032f, FbmFreq = 0.0018f,
                WarpAmp = 52f, WarpFreq = 0.0026f, GullyStrength = 0.11f, GullyBaseFreq = 0.0080f,
                SurfaceId = isDirt ? RealLook.DryGrass : RealLook.Grass, TileMetres = 26f,
                FlatColA   = isDirt ? new Color(0.22f, 0.27f, 0.14f) : new Color(0.18f, 0.28f, 0.13f),
                FlatColB   = isDirt ? new Color(0.28f, 0.31f, 0.17f) : new Color(0.24f, 0.34f, 0.16f),
                SteepCol   = isDirt ? new Color(0.26f, 0.23f, 0.17f) : new Color(0.22f, 0.23f, 0.18f),
                ScreeCol   = isDirt ? new Color(0.23f, 0.21f, 0.14f) : new Color(0.16f, 0.22f, 0.12f),
                AccentColA = new Color(0.10f, 0.16f, 0.09f), // dark woodland patches & hedges
                AccentColB = new Color(0.13f, 0.20f, 0.11f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.0f, BaseOcclusion = 0.04f, CapToSky = true
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Ring 2: Middle wooded downs (35% atmospheric haze).
            var midSpec = nearSpec;
            midSpec.BaseY = baseY - 2f;
            midSpec.FootRx = nearRx + 48f;
            midSpec.FootRz = nearRz + 48f;
            midSpec.FrontDepth = 80f;
            midSpec.MaxHeight = 72f;
            midSpec.Seed = seed + 313;
            midSpec.RidgedWeight = 0.38f;
            midSpec.FbmWeight = 0.62f;
            midSpec.WarpAmp = 60f;
            midSpec.GullyStrength = 0.14f;
            midSpec.SurfaceId = RealLook.MossCliff;
            midSpec.TileMetres = 32f;
            midSpec.FlatColA = new Color(0.16f, 0.24f, 0.15f);
            midSpec.FlatColB = new Color(0.21f, 0.28f, 0.18f);
            midSpec.AccentColA = new Color(0.10f, 0.15f, 0.10f);
            midSpec.HazeMix = 0.35f;
            midSpec.BaseOcclusion = 0.10f;
            AddRealTerrainRing(acc, in midSpec);

            // Ring 3: Far blue-grey hills (60% atmospheric haze, never white).
            var farSpec = midSpec;
            farSpec.BaseY = baseY - 4f;
            farSpec.FootRx = nearRx + 92f;
            farSpec.FootRz = nearRz + 92f;
            farSpec.FrontDepth = 86f;
            farSpec.MaxHeight = 104f;
            farSpec.Seed = seed + 701;
            farSpec.RidgedWeight = 0.46f;
            farSpec.FbmWeight = 0.54f;
            farSpec.WarpAmp = 72f;
            farSpec.TileMetres = 38f;
            farSpec.FlatColA = new Color(0.16f, 0.21f, 0.24f);
            farSpec.FlatColB = new Color(0.20f, 0.25f, 0.29f);
            farSpec.SteepCol = new Color(0.15f, 0.19f, 0.23f);
            farSpec.ScreeCol = new Color(0.15f, 0.20f, 0.22f);
            farSpec.AccentColA = new Color(0.13f, 0.18f, 0.20f);
            farSpec.HazeMix = 0.60f;
            farSpec.BaseOcclusion = 0.15f;
            AddRealTerrainRing(acc, in farSpec);
        }

        static void BuildRealFarmHorizon(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                         float nearRx, float nearRz, int cols, Color skyHor, Color hazeCol, int seed)
        {
            // Ring 1: Low wide agricultural hills with blended harvest fields & hedgerows.
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = nearRx, FootRz = nearRz, FrontDepth = 82f, BackDepth = 26f,
                MaxHeight = 36f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 29,
                Style = RealTerrainStyle.FarmFields,
                RidgedWeight = 0.22f, FbmWeight = 0.78f, RidgedFreq = 0.0028f, FbmFreq = 0.0017f,
                WarpAmp = 54f, WarpFreq = 0.0025f, GullyStrength = 0.08f, GullyBaseFreq = 0.0075f,
                SurfaceId = RealLook.DryGrass, TileMetres = 28f,
                FlatColA   = new Color(0.35f, 0.29f, 0.15f), // ripe golden wheat field
                FlatColB   = new Color(0.21f, 0.28f, 0.13f), // green pasture field
                AccentColA = new Color(0.23f, 0.17f, 0.11f), // ploughed brown earth
                AccentColB = new Color(0.31f, 0.27f, 0.16f), // cut stubble field
                SteepCol   = new Color(0.24f, 0.20f, 0.14f),
                ScreeCol   = new Color(0.22f, 0.21f, 0.13f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.0f, BaseOcclusion = 0.04f, CapToSky = true
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Ring 2: Middle broad farmland downs (35% warm afternoon haze).
            var midSpec = nearSpec;
            midSpec.BaseY = baseY - 2f;
            midSpec.FootRx = nearRx + 52f;
            midSpec.FootRz = nearRz + 52f;
            midSpec.FrontDepth = 86f;
            midSpec.MaxHeight = 56f;
            midSpec.Seed = seed + 389;
            midSpec.SurfaceId = RealLook.Grass;
            midSpec.TileMetres = 34f;
            midSpec.HazeMix = 0.35f;
            midSpec.BaseOcclusion = 0.10f;
            AddRealTerrainRing(acc, in midSpec);

            // Ring 3: Far wide countryside hills (60% haze, capped below sky).
            var farSpec = midSpec;
            farSpec.BaseY = baseY - 4f;
            farSpec.FootRx = nearRx + 96f;
            farSpec.FootRz = nearRz + 96f;
            farSpec.FrontDepth = 90f;
            farSpec.MaxHeight = 76f;
            farSpec.Seed = seed + 757;
            farSpec.SurfaceId = RealLook.MossCliff;
            farSpec.TileMetres = 38f;
            farSpec.FlatColA = new Color(0.24f, 0.25f, 0.18f);
            farSpec.FlatColB = new Color(0.20f, 0.24f, 0.18f);
            farSpec.AccentColA = new Color(0.22f, 0.21f, 0.17f);
            farSpec.AccentColB = new Color(0.25f, 0.25f, 0.20f);
            farSpec.HazeMix = 0.60f;
            farSpec.BaseOcclusion = 0.15f;
            AddRealTerrainRing(acc, in farSpec);
        }

        static void BuildRealForestHorizon(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                           float halfSpanX, float halfSpanZ, int cols, bool isBest,
                                           Color skyHor, Color hazeCol, int seed)
        {
            // Forest has mist fog (FogEnd = 260 m), so keep treeline & slopes well within misty visibility.
            float treeRx = Mathf.Clamp(halfSpanX + 122f, 295f, 360f);
            float treeRz = Mathf.Clamp(halfSpanZ + 126f, 285f, 348f);

            int[] firCards = { RealPlants.CardFirTip, RealPlants.CardPineTuft, RealPlants.CardDenseLeaves, RealPlants.CardFirBough };
            Color leafHaze = new Color(skyHor.r * 0.86f, skyHor.g * 0.88f, skyHor.b * 0.86f, 1f);
            AddRealLeafTreeline(acc, mid, baseY + 6f, treeRx, treeRz, bandDepth: 22f,
                treeCount: isBest ? 740 : 460, minH: 18f, maxH: 40f, minW: 11f, maxW: 19f,
                firCards,
                tintBotA: new Color(0.42f, 0.52f, 0.52f), tintBotB: new Color(0.48f, 0.58f, 0.56f),
                tintTopA: new Color(0.54f, 0.64f, 0.62f), tintTopB: new Color(0.62f, 0.72f, 0.68f),
                hazeCol: leafHaze, hazeMix: 0.22f, addCrossCards: true,
                addBaseSkirt: true, skirtSurface: RealLook.ForestFloor, skirtCol: new Color(0.11f, 0.16f, 0.12f),
                seed: seed + 131);

            // Ring 1: Wooded slopes with mist pooling in the valleys.
            var slopeSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = treeRx + 14f, FootRz = treeRz + 14f, FrontDepth = 68f, BackDepth = 24f,
                MaxHeight = 72f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 307,
                Style = RealTerrainStyle.ForestSlope,
                RidgedWeight = 0.56f, FbmWeight = 0.44f, RidgedFreq = 0.0038f, FbmFreq = 0.0020f,
                WarpAmp = 54f, WarpFreq = 0.0028f, GullyStrength = 0.20f, GullyBaseFreq = 0.0090f,
                SurfaceId = RealLook.MossCliff, TileMetres = 24f,
                FlatColA   = new Color(0.11f, 0.17f, 0.12f), // dense dark fir canopy slope
                FlatColB   = new Color(0.15f, 0.22f, 0.15f),
                SteepCol   = new Color(0.20f, 0.22f, 0.21f), // exposed mossy mountain cliff
                ScreeCol   = new Color(0.13f, 0.17f, 0.13f),
                AccentColA = new Color(0.40f, 0.44f, 0.42f), // cool valley mist tint
                AccentColB = new Color(0.18f, 0.20f, 0.20f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.35f, BaseOcclusion = 0.08f, CapToSky = true
            };
            AddRealTerrainRing(acc, in slopeSpec);

            // Ring 2: Tall rocky mountains rising above the misty wooded slopes.
            var mtnSpec = slopeSpec;
            mtnSpec.BaseY = baseY - 4f;
            mtnSpec.FootRx = treeRx + 56f;
            mtnSpec.FootRz = treeRz + 56f;
            mtnSpec.FrontDepth = 82f;
            mtnSpec.MaxHeight = 132f;
            mtnSpec.MinCrestFrac = 0.30f;
            mtnSpec.Seed = seed + 677;
            mtnSpec.RidgedWeight = 0.72f;
            mtnSpec.FbmWeight = 0.28f;
            mtnSpec.WarpAmp = 66f;
            mtnSpec.GullyStrength = 0.24f;
            mtnSpec.SurfaceId = RealLook.Rock;
            mtnSpec.TileMetres = 32f;
            mtnSpec.FlatColA = new Color(0.13f, 0.18f, 0.15f);
            mtnSpec.FlatColB = new Color(0.18f, 0.21f, 0.20f);
            mtnSpec.SteepCol = new Color(0.24f, 0.26f, 0.28f);
            mtnSpec.HazeMix = 0.55f;
            mtnSpec.BaseOcclusion = 0.12f;
            AddRealTerrainRing(acc, in mtnSpec);
        }

        static void BuildRealSwampHorizon(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                          float halfSpanX, float halfSpanZ, int cols, bool isBest,
                                          Color skyHor, Color hazeCol, int seed)
        {
            // Swamp is flat: endless wall of misty cypress trees receding into humid fog (FogEnd = 260 m).
            float nearTreeRx = Mathf.Clamp(halfSpanX + 106f, 280f, 345f);
            float nearTreeRz = Mathf.Clamp(halfSpanZ + 110f, 270f, 332f);

            int[] cypressCards = { RealPlants.CardFeatherLeaves, RealPlants.CardDenseLeaves, RealPlants.CardSmallLeaves, RealPlants.CardFeatherLeaves, RealPlants.CardBareTwigs };
            Color leafHaze = new Color(skyHor.r * 0.88f, skyHor.g * 0.90f, skyHor.b * 0.86f, 1f);

            // Near cypress wall in mist.
            AddRealLeafTreeline(acc, mid, baseY + 6f, nearTreeRx, nearTreeRz, bandDepth: 24f,
                treeCount: isBest ? 660 : 420, minH: 14f, maxH: 30f, minW: 12f, maxW: 21f,
                cypressCards,
                tintBotA: new Color(0.44f, 0.50f, 0.42f), tintBotB: new Color(0.50f, 0.56f, 0.46f),
                tintTopA: new Color(0.56f, 0.62f, 0.54f), tintTopB: new Color(0.62f, 0.68f, 0.58f),
                hazeCol: leafHaze, hazeMix: 0.28f, addCrossCards: true,
                addBaseSkirt: true, skirtSurface: RealLook.MossCliff, skirtCol: new Color(0.14f, 0.18f, 0.13f),
                seed: seed + 173);

            // Far misty cypress wall behind for layered bayou depth.
            AddRealLeafTreeline(acc, mid, baseY + 5f, nearTreeRx + 42f, nearTreeRz + 42f, bandDepth: 28f,
                treeCount: isBest ? 460 : 280, minH: 20f, maxH: 36f, minW: 15f, maxW: 25f,
                cypressCards,
                tintBotA: new Color(0.50f, 0.56f, 0.48f), tintBotB: new Color(0.56f, 0.62f, 0.54f),
                tintTopA: new Color(0.62f, 0.68f, 0.60f), tintTopB: new Color(0.68f, 0.74f, 0.66f),
                hazeCol: leafHaze, hazeMix: 0.58f, addCrossCards: false,
                addBaseSkirt: false, skirtSurface: RealLook.None, skirtCol: Color.black,
                seed: seed + 419);

            // Low flat misty marshland terrain band sealing the ground line behind the cypresses.
            var flatSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY + 2f,
                FootRx = nearTreeRx + 18f, FootRz = nearTreeRz + 18f, FrontDepth = 76f, BackDepth = 24f,
                MaxHeight = 20f, MinCrestFrac = 0.45f, Columns = cols, Seed = seed + 733,
                Style = RealTerrainStyle.SwampFlat,
                RidgedWeight = 0.18f, FbmWeight = 0.82f, RidgedFreq = 0.0026f, FbmFreq = 0.0018f,
                WarpAmp = 44f, WarpFreq = 0.0025f, GullyStrength = 0.06f, GullyBaseFreq = 0.0070f,
                SurfaceId = RealLook.MossCliff, TileMetres = 28f,
                FlatColA   = new Color(0.14f, 0.18f, 0.13f),
                FlatColB   = new Color(0.18f, 0.22f, 0.16f),
                SteepCol   = new Color(0.15f, 0.18f, 0.13f),
                ScreeCol   = new Color(0.12f, 0.15f, 0.11f),
                AccentColA = new Color(0.18f, 0.22f, 0.17f),
                AccentColB = new Color(0.16f, 0.20f, 0.15f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.50f, BaseOcclusion = 0.12f, CapToSky = true
            };
            AddRealTerrainRing(acc, in flatSpec);
        }

        static void BuildRealDunesHorizon(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                          float nearRx, float nearRz, int cols, Color skyHor, Color hazeCol, int seed)
        {
            // Ring 1: Near sweeping Sahara dunes with sharp curved crestlines, soft sunlit windward & dark lee slipfaces.
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY + 2f,
                FootRx = nearRx - 8f, FootRz = nearRz - 8f, FrontDepth = 78f, BackDepth = 26f,
                MaxHeight = 48f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 37,
                Style = RealTerrainStyle.Dunes,
                RidgedWeight = 0.52f, FbmWeight = 0.48f, RidgedFreq = 0.0034f, FbmFreq = 0.0020f,
                WarpAmp = 62f, WarpFreq = 0.0026f, GullyStrength = 0.05f, GullyBaseFreq = 0.0070f,
                SurfaceId = RealLook.DuneSand, TileMetres = 24f,
                FlatColA   = new Color(0.61f, 0.48f, 0.29f), // warm golden sunlit windward sand
                FlatColB   = new Color(0.66f, 0.55f, 0.34f), // bright sand crest
                SteepCol   = new Color(0.54f, 0.42f, 0.25f), // the lee side is the same sand, only the sun leaves it
                ScreeCol   = new Color(0.55f, 0.44f, 0.27f), // sandy trough
                AccentColA = new Color(0.57f, 0.45f, 0.27f),
                AccentColB = new Color(0.50f, 0.39f, 0.24f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.0f, BaseOcclusion = 0.04f, CapToSky = true
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Ring 2: Middle erg dune chain (35% warm desert haze).
            var midSpec = nearSpec;
            midSpec.BaseY = baseY;
            midSpec.FootRx = nearRx + 44f;
            midSpec.FootRz = nearRz + 44f;
            midSpec.FrontDepth = 84f;
            midSpec.MaxHeight = 72f;
            midSpec.Seed = seed + 353;
            midSpec.WarpAmp = 70f;
            midSpec.TileMetres = 30f;
            midSpec.HazeMix = 0.35f;
            midSpec.BaseOcclusion = 0.10f;
            AddRealTerrainRing(acc, in midSpec);

            // Ring 3: Far sweeping desert erg (60% warm afternoon haze).
            var farSpec = midSpec;
            farSpec.BaseY = baseY - 2f;
            farSpec.FootRx = nearRx + 90f;
            farSpec.FootRz = nearRz + 90f;
            farSpec.FrontDepth = 88f;
            farSpec.MaxHeight = 96f;
            farSpec.Seed = seed + 719;
            farSpec.SurfaceId = RealLook.Sandstone;
            farSpec.TileMetres = 36f;
            farSpec.HazeMix = 0.60f;
            farSpec.BaseOcclusion = 0.15f;
            AddRealTerrainRing(acc, in farSpec);
        }

        static void BuildRealBeachHorizon(HorizonMeshAccum acc, Vector3 mid, float seaY,
                                          float halfSpanX, float halfSpanZ, int cols,
                                          Color skyHor, Color hazeCol, int seed)
        {
            float baseSeaY = seaY - 3.2f;
            float clipY = seaY - 1.1f;

            // Ring 1: Coastal headlands & rocky tropical promontories separated by wide open ocean vistas.
            var headlandSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseSeaY,
                FootRx = Mathf.Clamp(halfSpanX + 165f, 335f, 405f),
                FootRz = Mathf.Clamp(halfSpanZ + 170f, 325f, 395f),
                FrontDepth = 76f, BackDepth = 26f,
                MaxHeight = 56f, MinCrestFrac = 0.0f, Columns = cols, Seed = seed + 53,
                Style = RealTerrainStyle.BeachIslands,
                RidgedWeight = 0.54f, FbmWeight = 0.46f, RidgedFreq = 0.0040f, FbmFreq = 0.0022f,
                WarpAmp = 54f, WarpFreq = 0.0028f, GullyStrength = 0.18f, GullyBaseFreq = 0.0085f,
                SurfaceId = RealLook.MossCliff, TileMetres = 40f, // close to the road: a smaller photo shows its repeats
                FlatColA   = new Color(0.14f, 0.24f, 0.14f), // lush tropical headland forest
                FlatColB   = new Color(0.19f, 0.28f, 0.17f),
                SteepCol   = new Color(0.17f, 0.18f, 0.19f), // dark coastal volcanic cliffs
                ScreeCol   = new Color(0.36f, 0.32f, 0.23f), // sandy beach cove edge
                AccentColA = new Color(0.16f, 0.22f, 0.18f),
                AccentColB = new Color(0.20f, 0.24f, 0.22f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.36f, BaseOcclusion = 0.06f,
                ClipY = clipY, CapToSky = true
            };
            AddRealTerrainRing(acc, in headlandSpec);

            // Ring 2: Distant volcanic islands far out on the sea (60% sea-horizon haze).
            var farIslandSpec = headlandSpec;
            farIslandSpec.FootRx = headlandSpec.FootRx + 74f;
            farIslandSpec.FootRz = headlandSpec.FootRz + 74f;
            farIslandSpec.FrontDepth = 86f;
            farIslandSpec.MaxHeight = 86f;
            farIslandSpec.Seed = seed + 613;
            farIslandSpec.WarpAmp = 64f;
            farIslandSpec.SurfaceId = RealLook.Rock;
            farIslandSpec.TileMetres = 34f;
            farIslandSpec.FlatColA = new Color(0.16f, 0.23f, 0.22f);
            farIslandSpec.FlatColB = new Color(0.20f, 0.27f, 0.26f);
            farIslandSpec.SteepCol = new Color(0.18f, 0.21f, 0.23f);
            farIslandSpec.HazeMix = 0.60f;
            farIslandSpec.BaseOcclusion = 0.14f;
            AddRealTerrainRing(acc, in farIslandSpec);
        }

        static void BuildRealMesaHorizon(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                         float nearRx, float nearRz, int cols, Color skyHor, Color hazeCol, int seed)
        {
            // Warm slightly dusty horizon haze (still strictly capped below the clear sky so never white cardboard).
            Color mesaHaze = new Color(hazeCol.r * 1.02f, hazeCol.g * 0.94f, hazeCol.b * 0.88f, 1f);

            // Ring 1: Near table mountains with vertical cliffs, sedimentary bands, scree slopes & wide gaps.
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = nearRx, FootRz = nearRz, FrontDepth = 76f, BackDepth = 26f,
                MaxHeight = 72f, MinCrestFrac = 0.12f, Columns = cols, Seed = seed + 61,
                Style = RealTerrainStyle.Mesa,
                RidgedWeight = 0.56f, FbmWeight = 0.44f, RidgedFreq = 0.0036f, FbmFreq = 0.0020f,
                WarpAmp = 52f, WarpFreq = 0.0028f, GullyStrength = 0.16f, GullyBaseFreq = 0.0090f,
                SurfaceId = RealLook.RedRock, TileMetres = 26f,
                FlatColA   = new Color(0.36f, 0.24f, 0.16f), // flat sun-baked caprock plateau
                FlatColB   = new Color(0.32f, 0.21f, 0.14f),
                SteepCol   = new Color(0.33f, 0.16f, 0.11f), // red terracotta vertical cliff
                ScreeCol   = new Color(0.34f, 0.25f, 0.17f), // dusty buff talus scree slope
                AccentColA = new Color(0.40f, 0.29f, 0.19f), // buff ochre sandstone strata band
                AccentColB = new Color(0.18f, 0.10f, 0.08f), // dark thin bedding seam
                HazeColor = mesaHaze, SkyHorizon = skyHor, HazeMix = 0.0f, BaseOcclusion = 0.06f, CapToSky = true
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Ring 2: Middle canyon mesas seen through the wide gaps (35% haze).
            var midSpec = nearSpec;
            midSpec.BaseY = baseY - 2f;
            midSpec.FootRx = nearRx + 52f;
            midSpec.FootRz = nearRz + 52f;
            midSpec.FrontDepth = 82f;
            midSpec.MaxHeight = 102f;
            midSpec.Seed = seed + 409;
            midSpec.WarpAmp = 62f;
            midSpec.SurfaceId = RealLook.Cliff;
            midSpec.TileMetres = 32f;
            midSpec.HazeMix = 0.35f;
            midSpec.BaseOcclusion = 0.10f;
            AddRealTerrainRing(acc, in midSpec);

            // Ring 3: Far desert mesa range (60% haze, never white).
            var farSpec = midSpec;
            farSpec.BaseY = baseY - 4f;
            farSpec.FootRx = nearRx + 96f;
            farSpec.FootRz = nearRz + 96f;
            farSpec.FrontDepth = 88f;
            farSpec.MaxHeight = 132f;
            farSpec.Seed = seed + 823;
            farSpec.WarpAmp = 72f;
            farSpec.SurfaceId = RealLook.Sandstone;
            farSpec.TileMetres = 38f;
            farSpec.HazeMix = 0.60f;
            farSpec.BaseOcclusion = 0.15f;
            AddRealTerrainRing(acc, in farSpec);
        }

        static void BuildRealGlacierHorizonV2(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                              float nearRx, float nearRz, int cols, Color skyHor, Color hazeCol, int seed)
        {
            // Ring 1: Sharp alpine peaks, dark rock faces > 45 deg, snow < 45 deg with cool blue shade.
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY - 2f,
                FootRx = nearRx - 4f, FootRz = nearRz - 4f, FrontDepth = 82f, BackDepth = 26f,
                MaxHeight = 118f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 79,
                Style = RealTerrainStyle.Glacier,
                RidgedWeight = 0.78f, FbmWeight = 0.22f, RidgedFreq = 0.0042f, FbmFreq = 0.0020f,
                WarpAmp = 58f, WarpFreq = 0.0028f, GullyStrength = 0.26f, GullyBaseFreq = 0.0095f,
                SurfaceId = RealLook.Cliff, TileMetres = 24f,
                FlatColA   = new Color(0.80f, 0.82f, 0.84f), // snow in the sun (< 45 deg)
                FlatColB   = new Color(0.72f, 0.76f, 0.81f),
                SteepCol   = new Color(0.44f, 0.46f, 0.50f), // steep granite face
                ScreeCol   = new Color(0.58f, 0.64f, 0.71f), // lower snow field
                AccentColA = new Color(0.70f, 0.78f, 0.88f), // snow in the shade
                AccentColB = new Color(0.46f, 0.51f, 0.59f), // rock in the shade
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.26f, BaseOcclusion = 0.0f, CapToSky = false
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Ring 2: Middle alpine summit range (35% haze).
            var midSpec = nearSpec;
            midSpec.BaseY = baseY - 4f;
            midSpec.FootRx = nearRx + 50f;
            midSpec.FootRz = nearRz + 50f;
            midSpec.FrontDepth = 88f;
            midSpec.MaxHeight = 158f;
            midSpec.Seed = seed + 509;
            midSpec.WarpAmp = 66f;
            midSpec.SurfaceId = RealLook.Rock;
            midSpec.TileMetres = 30f;
            midSpec.HazeMix = 0.35f;
            midSpec.BaseOcclusion = 0.10f;
            AddRealTerrainRing(acc, in midSpec);

            // Ring 3: Far alpine massif skyline (60% haze, capped below sky).
            var farSpec = midSpec;
            farSpec.BaseY = baseY - 6f;
            farSpec.FootRx = nearRx + 94f;
            farSpec.FootRz = nearRz + 94f;
            farSpec.FrontDepth = 92f;
            farSpec.MaxHeight = 192f;
            farSpec.Seed = seed + 911;
            farSpec.WarpAmp = 76f;
            farSpec.SurfaceId = RealLook.PatchySnow;
            farSpec.TileMetres = 36f;
            farSpec.HazeMix = 0.60f;
            farSpec.BaseOcclusion = 0.15f;
            AddRealTerrainRing(acc, in farSpec);
        }

        static void BuildRealVolcanoHorizonV2(HorizonMeshAccum acc, HorizonMeshAccum glowAcc,
                                              Vector3 mid, float baseY, float halfSpanX, float halfSpanZ,
                                              int cols, Color skyHor, Color hazeCol, int seed)
        {
            float nearRx = Mathf.Clamp(halfSpanX + 128f, 300f, 368f);
            float nearRz = Mathf.Clamp(halfSpanZ + 132f, 290f, 356f);
            float heroAz = 118f * Mathf.Deg2Rad;

            // Ring 1: Near dark volcanic ash hills (dipped smoothly at 118 deg so the hero cone towers behind).
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = nearRx, FootRz = nearRz, FrontDepth = 72f, BackDepth = 24f,
                MaxHeight = 68f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 43,
                Style = RealTerrainStyle.VolcanoAsh,
                RidgedWeight = 0.62f, FbmWeight = 0.38f, RidgedFreq = 0.0040f, FbmFreq = 0.0020f,
                WarpAmp = 54f, WarpFreq = 0.0028f, GullyStrength = 0.24f, GullyBaseFreq = 0.0095f,
                SaddleAzRad = heroAz, SaddleHalfWidth = 0.34f, SaddleDepth = 0.62f,
                SurfaceId = RealLook.BurntGround, TileMetres = 24f,
                FlatColA   = new Color(0.11f, 0.10f, 0.11f), // dark charcoal volcanic ash
                FlatColB   = new Color(0.16f, 0.14f, 0.14f), // dusty dark ash ridge
                SteepCol   = new Color(0.13f, 0.11f, 0.12f), // dark basalt cliff
                ScreeCol   = new Color(0.10f, 0.095f, 0.10f),
                AccentColA = new Color(0.20f, 0.14f, 0.12f),
                AccentColB = new Color(0.14f, 0.12f, 0.12f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.0f, BaseOcclusion = 0.06f, CapToSky = true
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Ring 2: Outer ash caldera ridge (45% sunset haze).
            var farSpec = nearSpec;
            farSpec.BaseY = baseY - 4f;
            farSpec.FootRx = nearRx + 56f;
            farSpec.FootRz = nearRz + 56f;
            farSpec.FrontDepth = 84f;
            farSpec.MaxHeight = 96f;
            farSpec.SaddleDepth = 0.40f;
            farSpec.Seed = seed + 619;
            farSpec.WarpAmp = 68f;
            farSpec.SurfaceId = RealLook.Cliff;
            farSpec.TileMetres = 32f;
            farSpec.HazeMix = 0.45f;
            farSpec.BaseOcclusion = 0.12f;
            AddRealTerrainRing(acc, in farSpec);

            // Hero Stratovolcano Cone in ONE place (NNW 118 deg) with smooth 4 m central-difference normals,
            // eroded radial ash gullies, jagged crater rim and subtle recessed lava glow (NO painted smoke clouds).
            float coneDistX = nearRx + 88f;
            float coneDistZ = nearRz + 88f;
            Vector3 coneCenter = new Vector3(
                mid.x + Mathf.Cos(heroAz) * coneDistX,
                baseY - 6f,
                mid.z + Mathf.Sin(heroAz) * coneDistZ);
            AddRealSmoothVolcanoCone(acc, glowAcc, coneCenter, mid, 230f, 200f, 40f, 162f, skyHor, hazeCol, seed + 911);
        }

        static float EvalVolcanoConeHeight(float wx, float wz, Vector3 coneCenter, float baseRx, float baseRz,
                                           float craterR, float height, float trackFacingAng, int seed,
                                           out float gullyOut, out float elevNormOut)
        {
            float dx = wx - coneCenter.x;
            float dz = wz - coneCenter.z;
            float ang = Mathf.Atan2(dz, dx);
            float ca = Mathf.Cos(ang);
            float sa = Mathf.Sin(ang);

            // Broad asymmetric shoulder buttresses so the cone feels like a real stratovolcano.
            float dWest = WrapAngleDelta(ang, trackFacingAng - 1.35f);
            float westShoulder = Mathf.Exp(-(dWest * dWest) / 0.30f) * 0.18f;
            float dEast = WrapAngleDelta(ang, trackFacingAng + 1.50f);
            float eastButtress = Mathf.Exp(-(dEast * dEast) / 0.24f) * 0.13f;

            float baseR = Mathf.Sqrt(baseRx * baseRx * ca * ca + baseRz * baseRz * sa * sa) * (1f + westShoulder + eastButtress);
            float r = Mathf.Sqrt(dx * dx + dz * dz);

            if (r >= baseR)
            {
                gullyOut = 0f;
                elevNormOut = 0f;
                return 0f;
            }

            // Jagged crater rim height with two subtle lava-spill notches facing the track.
            float rimCrag = (FastFbm2(ca * 3.8f + 5.1f, sa * 3.8f - 8.3f, seed + 61) - 0.5f) * 22f
                          + Mathf.Sin(ang * 3f + 0.7f) * 6.5f;
            float dSpillA = WrapAngleDelta(ang, trackFacingAng - 0.22f);
            float dSpillB = WrapAngleDelta(ang, trackFacingAng + 0.30f);
            float spillNotch = (Mathf.Exp(-(dSpillA * dSpillA) / 0.045f) + 0.8f * Mathf.Exp(-(dSpillB * dSpillB) / 0.055f)) * 12f;
            float rimH = height + rimCrag - spillNotch;

            if (r <= craterR)
            {
                // Inner crater bowl sloping smoothly down from rim to recessed magma floor.
                float inT = Mathf.Clamp01(r / Mathf.Max(1f, craterR));
                gullyOut = 0f;
                elevNormOut = 0.92f;
                return Mathf.Lerp(height - 16f, rimH, inT * inT);
            }

            // Sweeping concave outer ash slope (elevT = 1 at craterR, 0 at baseR).
            float outU = (r - craterR) / Mathf.Max(1f, baseR - craterR);
            float elevT = Mathf.Pow(1f - outU, 1.55f);
            elevNormOut = elevT;

            // Warped ridged detail + radial eroded volcanic gullies running straight down the flanks.
            float warpX = (FastFbm2(wx * 0.004f + 11f, wz * 0.004f - 7f, seed + 17) - 0.5f) * 28f;
            float warpZ = (FastFbm2(wx * 0.004f - 19f, wz * 0.004f + 13f, seed + 31) - 0.5f) * 28f;
            float ridged = RidgedMultifractal6(wx + warpX, wz + warpZ, 0.0055f, 1.95f, seed + 109);

            float uAng = (ang < 0f ? ang + Mathf.PI * 2f : ang) * InvTwoPi;
            const int gPeriod = 36;
            float gRaw = 1f - Mathf.Abs(FastVal2DPeriodicX(uAng * gPeriod, r * 0.006f, gPeriod, seed + 223) * 2f - 1f);
            gRaw *= gRaw;
            float midEnv = Mathf.Sin(outU * Mathf.PI);
            gullyOut = gRaw * midEnv;

            float h = rimH * elevT + (ridged - 0.45f) * 14f * midEnv + westShoulder * 28f * midEnv;
            h = Mathf.Max(0f, h - h * 0.16f * gullyOut);
            return h;
        }

        static void AddRealSmoothVolcanoCone(HorizonMeshAccum acc, HorizonMeshAccum glowAcc,
                                             Vector3 coneCenter, Vector3 trackMid,
                                             float baseRx, float baseRz, float craterR, float height,
                                             Color skyHor, Color hazeCol, int seed)
        {
            const int cols = 72;
            const int rows = 22;
            int stride = cols + 1;
            float trackFacingAng = Mathf.Atan2(trackMid.z - coneCenter.z, trackMid.x - coneCenter.x);

            var cosA = new float[stride];
            var sinA = new float[stride];
            var baseRCol = new float[stride];
            var sAccum = new float[stride];
            var prevX = new float[stride];
            var prevY = new float[stride];
            var prevZ = new float[stride];
            var rimPts = new Vector3[cols];

            for (int j = 0; j < stride; j++)
            {
                float a = (j == cols ? 0f : (j / (float)cols) * (Mathf.PI * 2f));
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                cosA[j] = ca;
                sinA[j] = sa;
                float dWest = WrapAngleDelta(a, trackFacingAng - 1.35f);
                float dEast = WrapAngleDelta(a, trackFacingAng + 1.50f);
                float asym = 1f + Mathf.Exp(-(dWest * dWest) / 0.30f) * 0.18f + Mathf.Exp(-(dEast * dEast) / 0.24f) * 0.13f;
                baseRCol[j] = Mathf.Sqrt(baseRx * baseRx * ca * ca + baseRz * baseRz * sa * sa) * asym;
            }

            Color ashFoot = new Color(0.10f, 0.095f, 0.105f);
            Color ashMid  = new Color(0.15f, 0.135f, 0.145f);
            Color ashRim  = new Color(0.24f, 0.140f, 0.110f);
            const float tile = 26f;
            float invTile = 1f / tile;
            float uTiles = Mathf.Max(8f, Mathf.Round(Mathf.PI * (baseRx + baseRz) * 0.65f * invTile));

            int baseVertIdx = acc.Verts.Count;
            // Parameterize outward from inner crater (row 0) over crater rim (row 2) down to outer foot (row 21)
            // so (a00, a01, a11) / (a00, a11, a10) faces strictly OUTWARD & UPWARD!
            for (int r = 0; r < rows; r++)
            {
                for (int j = 0; j < stride; j++)
                {
                    float rad;
                    if (r == 0) rad = craterR * 0.58f;
                    else if (r == 1) rad = craterR * 0.84f;
                    else
                    {
                        float outU = (r - 2) / (float)(rows - 3);
                        rad = Mathf.Lerp(craterR, baseRCol[j], outU);
                    }

                    float wx = coneCenter.x + cosA[j] * rad;
                    float wz = coneCenter.z + sinA[j] * rad;

                    float gully, elevNorm;
                    float h = EvalVolcanoConeHeight(wx, wz, coneCenter, baseRx, baseRz, craterR, height, trackFacingAng, seed,
                        out gully, out elevNorm);
                    float wy = coneCenter.y + h;

                    if (r == 2 && j < cols)
                        rimPts[j] = new Vector3(wx, wy, wz);

                    float dg, de;
                    float hL = EvalVolcanoConeHeight(wx - NormalDiffStep, wz, coneCenter, baseRx, baseRz, craterR, height, trackFacingAng, seed, out dg, out de);
                    float hR = EvalVolcanoConeHeight(wx + NormalDiffStep, wz, coneCenter, baseRx, baseRz, craterR, height, trackFacingAng, seed, out dg, out de);
                    float hD = EvalVolcanoConeHeight(wx, wz - NormalDiffStep, coneCenter, baseRx, baseRz, craterR, height, trackFacingAng, seed, out dg, out de);
                    float hU = EvalVolcanoConeHeight(wx, wz + NormalDiffStep, coneCenter, baseRx, baseRz, craterR, height, trackFacingAng, seed, out dg, out de);
                    float dhdx = (hR - hL) * (0.5f / NormalDiffStep);
                    float dhdz = (hU - hD) * (0.5f / NormalDiffStep);
                    float invLen = 1f / Mathf.Sqrt(dhdx * dhdx + 1f + dhdz * dhdz);
                    Vector3 norm = new Vector3(-dhdx * invLen, invLen, -dhdz * invLen);

                    if (r == 0) sAccum[j] = 0f;
                    else
                    {
                        float ddx = wx - prevX[j], ddy = wy - prevY[j], ddz = wz - prevZ[j];
                        sAccum[j] += Mathf.Sqrt(ddx * ddx + ddy * ddy + ddz * ddz);
                    }
                    prevX[j] = wx; prevY[j] = wy; prevZ[j] = wz;

                    Color c = Color.Lerp(ashFoot, ashMid, elevNorm);
                    float rimGlow = SceneryNoise.SmoothStep(0.76f, 1.0f, elevNorm);
                    c = Color.Lerp(c, ashRim, rimGlow * (r <= 2 ? 0.85f : 0.45f));
                    float gMul = Mathf.Clamp(1f - gully * 0.32f, 0.65f, 1f);
                    c.r *= gMul; c.g *= gMul; c.b *= gMul;
                    c = Color.Lerp(c, hazeCol, 0.28f);
                    c = CapColorBelowSky(c, skyHor);

                    float occ = Mathf.Clamp01(0.08f + gully * 0.24f);
                    Vector4 uv = new Vector4((j / (float)cols) * uTiles, sAccum[j] * invTile, (float)RealLook.Rock, occ);
                    acc.AddVertex(new Vector3(wx, wy, wz), norm, ToOpaque32(c), uv);
                }

                if (r == 0) continue;
                int row0 = baseVertIdx + (r - 1) * stride;
                int row1 = baseVertIdx + r * stride;
                for (int j = 0; j < cols; j++)
                {
                    int a00 = row0 + j;
                    int a01 = a00 + 1;
                    int a10 = row1 + j;
                    int a11 = a10 + 1;
                    acc.AddTri(a00, a01, a11);
                    acc.AddTri(a00, a11, a10);
                }
            }

            // Recessed glowing magma crater floor + 3 subtle meandering glowing lava fissures on track-facing flank.
            if (glowAcc != null)
            {
                Vector3 craterFloor = new Vector3(coneCenter.x, coneCenter.y + height - 15.5f, coneCenter.z);
                Color32 white32 = new Color32(255, 255, 255, 255);
                Vector4 zUv = Vector4.zero;
                int centerIdx = glowAcc.AddVertex(craterFloor, Vector3.up, white32, zUv);
                int ringStart = glowAcc.Verts.Count;
                for (int j = 0; j < cols; j++)
                {
                    Vector3 p = new Vector3(
                        coneCenter.x + cosA[j] * (craterR * 0.62f),
                        craterFloor.y + 0.8f,
                        coneCenter.z + sinA[j] * (craterR * 0.62f));
                    glowAcc.AddVertex(p, Vector3.up, white32, zUv);
                }
                for (int j = 0; j < cols; j++)
                {
                    int jn = (j + 1) % cols;
                    glowAcc.AddTri(centerIdx, ringStart + jn, ringStart + j);
                }

                float[] flowOffsets = { -0.52f, -0.18f, 0.28f };
                float[] flowEnds    = { 0.34f, 0.20f, 0.26f };
                float[] flowDrifts  = { -0.22f, 0.18f, -0.15f };
                const int fSteps = 14;
                var leftPts = new Vector3[fSteps + 1];
                var rightPts = new Vector3[fSteps + 1];

                for (int f = 0; f < flowOffsets.Length; f++)
                {
                    float startA = trackFacingAng + flowOffsets[f];
                    float ph = FastHash2D(f, 7, seed) * 6.28f;
                    for (int s = 0; s <= fSteps; s++)
                    {
                        float u = s / (float)fSteps;
                        float outU = Mathf.Lerp(0.02f, 1f - flowEnds[f], u);
                        float ang = startA + flowDrifts[f] * u + Mathf.Sin(u * 6.4f + ph) * 0.12f * SceneryNoise.SmoothStep(0f, 0.2f, u);
                        float ca = Mathf.Cos(ang);
                        float sa = Mathf.Sin(ang);
                        float dWest = WrapAngleDelta(ang, trackFacingAng - 1.35f);
                        float dEast = WrapAngleDelta(ang, trackFacingAng + 1.50f);
                        float asym = 1f + Mathf.Exp(-(dWest * dWest) / 0.30f) * 0.18f + Mathf.Exp(-(dEast * dEast) / 0.24f) * 0.13f;
                        float bR = Mathf.Sqrt(baseRx * baseRx * ca * ca + baseRz * baseRz * sa * sa) * asym;
                        float rad = Mathf.Lerp(craterR * 1.02f, bR, outU);
                        float wx = coneCenter.x + ca * rad;
                        float wz = coneCenter.z + sa * rad;
                        float dg, de;
                        float hy = coneCenter.y + EvalVolcanoConeHeight(wx, wz, coneCenter, baseRx, baseRz, craterR, height, trackFacingAng, seed, out dg, out de);

                        Vector3 outDir = new Vector3(ca, 0f, sa);
                        Vector3 tang = new Vector3(-sa, 0f, ca);
                        Vector3 pMid = new Vector3(wx, hy, wz) + (outDir * 0.75f + Vector3.up * 0.66f) * 2.4f;
                        float halfW = (2.2f + (f == 1 ? 0.7f : 0f)) * Mathf.Max(0.18f, 1f - u * 0.75f);
                        leftPts[s] = pMid - tang * halfW;
                        rightPts[s] = pMid + tang * halfW;
                    }
                    for (int s = 0; s < fSteps; s++)
                    {
                        Vector3 a0 = leftPts[s], a1 = leftPts[s + 1], b1 = rightPts[s + 1], b0 = rightPts[s];
                        Vector3 fn = Vector3.Cross(a1 - a0, b1 - a0);
                        Vector3 outCheck = ((a0 + b1) * 0.5f) - coneCenter;
                        outCheck.y = 10f;
                        if (Vector3.Dot(fn, outCheck) >= 0f)
                            glowAcc.AddSolidQuad(a0, a1, b1, b0, fn.normalized, white32, white32, white32, white32, zUv, zUv, zUv, zUv);
                        else
                            glowAcc.AddSolidQuad(a0, b0, b1, a1, (-fn).normalized, white32, white32, white32, white32, zUv, zUv, zUv, zUv);
                    }
                }
            }
        }

        static void BuildRealMineHorizonV2(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                           float halfSpanX, float halfSpanZ, int cols, int seed)
        {
            // Subterranean cave wall using the exact same terrain generator, close enough for FogEnd = 210 m, no sky!
            float nearRx = Mathf.Clamp(halfSpanX + 95f, 265f, 325f);
            float nearRz = Mathf.Clamp(halfSpanZ + 98f, 255f, 315f);
            Color caveFog = new Color(0.055f, 0.062f, 0.080f, 1f);

            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = nearRx, FootRz = nearRz, FrontDepth = 56f, BackDepth = 20f,
                MaxHeight = 148f, MinCrestFrac = 0.68f, Columns = cols, Seed = seed + 17,
                Style = RealTerrainStyle.MineWall,
                RidgedWeight = 0.74f, FbmWeight = 0.26f, RidgedFreq = 0.0048f, FbmFreq = 0.0024f,
                WarpAmp = 44f, WarpFreq = 0.0032f, GullyStrength = 0.26f, GullyBaseFreq = 0.0105f,
                SurfaceId = RealLook.Cliff, TileMetres = 20f,
                FlatColA   = new Color(0.12f, 0.125f, 0.15f),
                FlatColB   = new Color(0.17f, 0.165f, 0.19f),
                SteepCol   = new Color(0.15f, 0.155f, 0.18f),
                ScreeCol   = new Color(0.10f, 0.105f, 0.13f),
                AccentColA = new Color(0.18f, 0.15f, 0.13f),
                AccentColB = new Color(0.14f, 0.16f, 0.20f),
                HazeColor = caveFog, SkyHorizon = caveFog, HazeMix = 0.0f, BaseOcclusion = 0.12f, CapToSky = false
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Tall enclosing outer cavern wall blocking any trace of sky.
            var outerSpec = nearSpec;
            outerSpec.BaseY = baseY - 4f;
            outerSpec.FootRx = nearRx + 36f;
            outerSpec.FootRz = nearRz + 36f;
            outerSpec.FrontDepth = 68f;
            outerSpec.MaxHeight = 215f;
            outerSpec.MinCrestFrac = 0.78f;
            outerSpec.Seed = seed + 257;
            outerSpec.SurfaceId = RealLook.Rock;
            outerSpec.TileMetres = 28f;
            outerSpec.FlatColA = new Color(0.09f, 0.095f, 0.12f);
            outerSpec.FlatColB = new Color(0.12f, 0.125f, 0.15f);
            outerSpec.SteepCol = new Color(0.11f, 0.115f, 0.14f);
            outerSpec.ScreeCol = new Color(0.08f, 0.085f, 0.11f);
            outerSpec.HazeMix = 0.45f;
            outerSpec.BaseOcclusion = 0.22f;
            AddRealTerrainRing(acc, in outerSpec);
        }

        static void BuildRealCandyHorizonV2(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                            float nearRx, float nearRz, int cols, Color skyHor, Color hazeCol, int seed)
        {
            // Hills of sponge cake with icing on top and biscuit cliffs: baked golden, cream, chocolate, a little warm pink — NO purple!
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = nearRx, FootRz = nearRz, FrontDepth = 76f, BackDepth = 24f,
                MaxHeight = 58f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 19,
                Style = RealTerrainStyle.Candy,
                RidgedWeight = 0.44f, FbmWeight = 0.56f, RidgedFreq = 0.0034f, FbmFreq = 0.0019f,
                WarpAmp = 52f, WarpFreq = 0.0026f, GullyStrength = 0.15f, GullyBaseFreq = 0.0085f,
                SurfaceId = RealLook.Sponge, TileMetres = 22f,
                FlatColA   = new Color(0.38f, 0.27f, 0.14f), // baked golden sponge cake
                FlatColB   = new Color(0.41f, 0.31f, 0.18f), // warm honey sponge
                SteepCol   = new Color(0.31f, 0.19f, 0.10f), // crisp baked biscuit cliff (> 34 deg)
                ScreeCol   = new Color(0.16f, 0.10f, 0.06f), // poured dark chocolate foot & gullies
                AccentColA = new Color(0.41f, 0.37f, 0.31f), // creamy vanilla icing on top
                AccentColB = new Color(0.40f, 0.25f, 0.24f), // warm strawberry pink icing (strictly B < G, NO purple!)
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.0f, BaseOcclusion = 0.04f, CapToSky = true
            };
            AddRealTerrainRing(acc, in nearSpec);

            // Ring 2: Middle biscuit-cliff & sponge hills (35% warm afternoon bakery haze).
            var midSpec = nearSpec;
            midSpec.BaseY = baseY - 2f;
            midSpec.FootRx = nearRx + 50f;
            midSpec.FootRz = nearRz + 50f;
            midSpec.FrontDepth = 82f;
            midSpec.MaxHeight = 84f;
            midSpec.Seed = seed + 271;
            midSpec.WarpAmp = 62f;
            midSpec.SurfaceId = RealLook.Biscuit;
            midSpec.TileMetres = 28f;
            midSpec.HazeMix = 0.35f;
            midSpec.BaseOcclusion = 0.09f;
            AddRealTerrainRing(acc, in midSpec);

            // Ring 3: Far warm cream-and-biscuit hills (60% warm afternoon haze, capped below sky).
            var farSpec = midSpec;
            farSpec.BaseY = baseY - 4f;
            farSpec.FootRx = nearRx + 96f;
            farSpec.FootRz = nearRz + 96f;
            farSpec.FrontDepth = 88f;
            farSpec.MaxHeight = 110f;
            farSpec.Seed = seed + 643;
            farSpec.WarpAmp = 72f;
            farSpec.SurfaceId = RealLook.Meringue;
            farSpec.TileMetres = 34f;
            farSpec.HazeMix = 0.60f;
            farSpec.BaseOcclusion = 0.14f;
            AddRealTerrainRing(acc, in farSpec);
        }

        static void BuildRealDefaultHorizon(HorizonMeshAccum acc, Vector3 mid, float baseY,
                                            float nearRx, float nearRz, int cols, Color skyHor, Color hazeCol, int seed)
        {
            var nearSpec = new TerrainRingSpec
            {
                Center = mid, BaseY = baseY,
                FootRx = nearRx, FootRz = nearRz, FrontDepth = 76f, BackDepth = 24f,
                MaxHeight = 56f, MinCrestFrac = 0.25f, Columns = cols, Seed = seed + 13,
                Style = RealTerrainStyle.Mountain,
                RidgedWeight = 0.50f, FbmWeight = 0.50f, RidgedFreq = 0.0034f, FbmFreq = 0.0019f,
                WarpAmp = 54f, WarpFreq = 0.0026f, GullyStrength = 0.15f, GullyBaseFreq = 0.0085f,
                SurfaceId = RealLook.StoneBlock, TileMetres = 26f,
                FlatColA = new Color(0.24f, 0.23f, 0.20f), FlatColB = new Color(0.29f, 0.27f, 0.23f),
                SteepCol = new Color(0.18f, 0.17f, 0.16f), ScreeCol = new Color(0.20f, 0.19f, 0.17f),
                AccentColA = new Color(0.22f, 0.21f, 0.19f), AccentColB = new Color(0.26f, 0.24f, 0.21f),
                HazeColor = hazeCol, SkyHorizon = skyHor, HazeMix = 0.0f, BaseOcclusion = 0.05f, CapToSky = true
            };
            AddRealTerrainRing(acc, in nearSpec);

            var farSpec = nearSpec;
            farSpec.FootRx = nearRx + 68f;
            farSpec.FootRz = nearRz + 68f;
            farSpec.MaxHeight = 88f;
            farSpec.Seed = seed + 449;
            farSpec.TileMetres = 34f;
            farSpec.HazeMix = 0.50f;
            farSpec.BaseOcclusion = 0.12f;
            AddRealTerrainRing(acc, in farSpec);
        }

        // =====================================================================================
        //  ARCHITECTURAL PRIMITIVE HELPERS FOR REAL FACTORY & NIGHT CITY SKYLINES
        // =====================================================================================

        static void AddHorizonBox(HorizonMeshAccum acc, Vector3 baseCenter, Vector3 right, Vector3 fwd,
                                  float w, float h, float d, Color32 botCol, Color32 topCol, Color32 roofCol,
                                  int surfaceId, float tileMetres, float shade, bool includeBack = false)
        {
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            Vector3 up = Vector3.up * h;
            Vector3 b00 = baseCenter - right * hw - fwd * hd;
            Vector3 b10 = baseCenter + right * hw - fwd * hd;
            Vector3 b11 = baseCenter + right * hw + fwd * hd;
            Vector3 b01 = baseCenter - right * hw + fwd * hd;
            Vector3 t00 = b00 + up;
            Vector3 t10 = b10 + up;
            Vector3 t11 = b11 + up;
            Vector3 t01 = b01 + up;

            float invT = 1f / Mathf.Max(4f, tileMetres);
            float uW = w * invT;
            float uD = d * invT;
            float vH = h * invT;
            float z = surfaceId > 0 ? (float)surfaceId : 0f;
            float sBot = Mathf.Clamp01(shade + 0.10f);
            float sTop = Mathf.Clamp01(shade);

            // Front (+fwd, facing track).
            acc.AddSolidQuad(b11, t11, t01, b01, fwd, botCol, topCol, topCol, botCol,
                new Vector4(0f, 0f, z, sBot), new Vector4(0f, vH, z, sTop),
                new Vector4(uW, vH, z, sTop), new Vector4(uW, 0f, z, sBot));
            // Right (+right).
            acc.AddSolidQuad(b10, t10, t11, b11, right, botCol, topCol, topCol, botCol,
                new Vector4(0f, 0f, z, sBot), new Vector4(0f, vH, z, sTop),
                new Vector4(uD, vH, z, sTop), new Vector4(uD, 0f, z, sBot));
            // Left (-right).
            acc.AddSolidQuad(b01, t01, t00, b00, -right, botCol, topCol, topCol, botCol,
                new Vector4(0f, 0f, z, sBot), new Vector4(0f, vH, z, sTop),
                new Vector4(uD, vH, z, sTop), new Vector4(uD, 0f, z, sBot));
            // Roof (+Y).
            acc.AddSolidQuad(t00, t01, t11, t10, Vector3.up, roofCol, roofCol, roofCol, roofCol,
                new Vector4(0f, 0f, z, sTop), new Vector4(0f, uD, z, sTop),
                new Vector4(uW, uD, z, sTop), new Vector4(uW, 0f, z, sTop));
            if (includeBack)
            {
                acc.AddSolidQuad(b00, t00, t10, b10, -fwd, botCol, topCol, topCol, botCol,
                    new Vector4(0f, 0f, z, sBot), new Vector4(0f, vH, z, sTop),
                    new Vector4(uW, vH, z, sTop), new Vector4(uW, 0f, z, sBot));
            }
        }

        static void AddHorizonBeam(HorizonMeshAccum acc, Vector3 a, Vector3 b, float halfW, float halfH,
                                   Color32 col, int surfaceId, float tileMetres, float shade)
        {
            Vector3 seg = b - a;
            float len = seg.magnitude;
            if (len < 0.05f) return;
            Vector3 fwd = seg / len;
            Vector3 refUp = Mathf.Abs(fwd.y) > 0.92f ? Vector3.right : Vector3.up;
            Vector3 side = Vector3.Cross(refUp, fwd).normalized * halfW;
            Vector3 up = Vector3.Cross(fwd, side.normalized).normalized * halfH;

            Vector3 a0 = a - side - up, a1 = a + side - up, a2 = a + side + up, a3 = a - side + up;
            Vector3 b0 = b - side - up, b1 = b + side - up, b2 = b + side + up, b3 = b - side + up;

            float invT = 1f / Mathf.Max(4f, tileMetres);
            float uL = len * invT;
            float z = surfaceId > 0 ? (float)surfaceId : 0f;
            Vector4 uv0 = new Vector4(0f, 0f, z, shade);
            Vector4 uv1 = new Vector4(uL, 0f, z, shade);
            Vector4 uv2 = new Vector4(uL, 0.25f, z, shade);
            Vector4 uv3 = new Vector4(0f, 0.25f, z, shade);

            Vector3 nUp = up.normalized;
            Vector3 nSide = side.normalized;
            acc.AddSolidQuad(a3, b3, b2, a2, nUp, col, col, col, col, uv0, uv1, uv2, uv3);
            acc.AddSolidQuad(a1, b1, b0, a0, -nUp, col, col, col, col, uv0, uv1, uv2, uv3);
            acc.AddSolidQuad(a2, b2, b1, a1, nSide, col, col, col, col, uv0, uv1, uv2, uv3);
            acc.AddSolidQuad(a0, b0, b3, a3, -nSide, col, col, col, col, uv0, uv1, uv2, uv3);
        }

        static void AddHorizonCylinder(HorizonMeshAccum acc, Vector3 baseCenter, float rBot, float rTop, float h,
                                       int segs, Color32 botCol, Color32 topCol, Color32 capCol,
                                       int surfaceId, float tileMetres, float shade, bool capTop)
        {
            float invT = 1f / Mathf.Max(4f, tileMetres);
            float circum = Mathf.PI * (rBot + rTop);
            float uTiles = Mathf.Max(1f, Mathf.Round(circum * invT));
            float vH = h * invT;
            float z = surfaceId > 0 ? (float)surfaceId : 0f;
            float sBot = Mathf.Clamp01(shade + 0.08f);
            float sTop = Mathf.Clamp01(shade);

            int stride = segs + 1;
            int start = acc.Verts.Count;
            float slopeY = (rBot - rTop) / Mathf.Max(0.1f, h);

            for (int j = 0; j < stride; j++)
            {
                float a = (j == segs ? 0f : (j / (float)segs) * (Mathf.PI * 2f));
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                Vector3 n = new Vector3(ca, slopeY, sa).normalized;
                float u = (j / (float)segs) * uTiles;
                acc.AddVertex(new Vector3(baseCenter.x + ca * rBot, baseCenter.y, baseCenter.z + sa * rBot),
                    n, botCol, new Vector4(u, 0f, z, sBot));
                acc.AddVertex(new Vector3(baseCenter.x + ca * rTop, baseCenter.y + h, baseCenter.z + sa * rTop),
                    n, topCol, new Vector4(u, vH, z, sTop));
            }
            for (int j = 0; j < segs; j++)
            {
                int i0 = start + j * 2;
                int i1 = i0 + 2;
                // Verified outward winding: (bot_j, top_j, top_jn) and (bot_j, top_jn, bot_jn).
                acc.AddTri(i0, i0 + 1, i1 + 1);
                acc.AddTri(i0, i1 + 1, i1);
            }

            if (capTop && rTop > 0.05f)
            {
                Vector3 topC = new Vector3(baseCenter.x, baseCenter.y + h, baseCenter.z);
                Vector4 uvC = new Vector4(0.5f, 0.5f, z, sTop);
                int cIdx = acc.AddVertex(topC, Vector3.up, capCol, uvC);
                int edgeStart = acc.Verts.Count;
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    acc.AddVertex(new Vector3(baseCenter.x + ca * rTop, baseCenter.y + h, baseCenter.z + sa * rTop),
                        Vector3.up, capCol, new Vector4(0.5f + ca * 0.5f, 0.5f + sa * 0.5f, z, sTop));
                }
                for (int j = 0; j < segs; j++)
                {
                    int jn = (j + 1) % segs;
                    acc.AddTri(cIdx, edgeStart + jn, edgeStart + j);
                }
            }
        }

        static Color MixArchitectureHaze(Color baseCol, Color hazeCol, Color skyHor, float hazeMix)
        {
            Color c = ClampAlbedo(baseCol, 0.07f, 0.40f);
            if (hazeMix > 0.001f)
                c = Color.Lerp(c, hazeCol, hazeMix);
            return CapColorBelowSky(c, skyHor);
        }

        // =====================================================================================
        //  FACTORY SKYLINE — HALLS, CRANES, GAS HOLDERS, COOLING TOWERS, CHIMNEYS AT 3 DEPTHS
        //  8 TO 14 FLOORS OF DETAIL IN THE OUTLINE (NOT SINGLE BOXES), NO PAINTED SKY CLOUDS
        // =====================================================================================

        static void BuildRealFactorySkylineV2(HorizonMeshAccum acc, HorizonMeshAccum glowAcc,
                                              TrackDefinition def, Vector3 mid, float baseY,
                                              float halfSpanX, float halfSpanZ, bool isBest,
                                              Color skyHor, Color hazeCol, int seed)
        {
            bool isNight = def.Name == "Neon Moto GP";

            // Low dark industrial horizon apron sealing the base behind all three skyline depths.
            float r0x = Mathf.Clamp(halfSpanX + 128f, 305f, 368f);
            float r0z = Mathf.Clamp(halfSpanZ + 132f, 295f, 356f);
            float[] depthAdd  = { 0f, 56f, 114f };
            float[] hazeMixes = { 0.06f, 0.35f, 0.60f };
            int[] slotCounts  = isBest ? new[] { 46, 44, 38 } : new[] { 34, 32, 28 };

            // Sealing dark horizon embankment behind depth 3 so zero sky gap appears under buildings.
            {
                const int bCols = 96;
                int stride = bCols + 1;
                Color32 bBot = ToOpaque32(MixArchitectureHaze(new Color(0.11f, 0.12f, 0.13f), hazeCol, skyHor, 0.55f));
                Color32 bTop = ToOpaque32(MixArchitectureHaze(new Color(0.15f, 0.16f, 0.18f), hazeCol, skyHor, 0.60f));
                int start = acc.Verts.Count;
                for (int j = 0; j < stride; j++)
                {
                    float a = (j == bCols ? 0f : (j / (float)bCols) * (Mathf.PI * 2f));
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float r = Mathf.Sqrt((r0x + 125f) * (r0x + 125f) * ca * ca + (r0z + 125f) * (r0z + 125f) * sa * sa);
                    float wx = mid.x + ca * r, wz = mid.z + sa * r;
                    Vector3 n = new Vector3(-ca * 0.85f, 0.52f, -sa * 0.85f).normalized;
                    acc.AddVertex(new Vector3(wx, baseY - 4f, wz), n, bBot, new Vector4(0f, 0f, 0f, 0.18f));
                    acc.AddVertex(new Vector3(wx, baseY + 14f, wz), n, bTop, new Vector4(0f, 0f, 0f, 0.14f));
                }
                for (int j = 0; j < bCols; j++)
                {
                    int i0 = start + j * 2, i1 = i0 + 2;
                    acc.AddTri(i0, i1, i1 + 1);
                    acc.AddTri(i0, i1 + 1, i0 + 1);
                }
            }

            Color[] wallTones =
            {
                new Color(0.18f, 0.19f, 0.21f), // weathered galvanized steel
                new Color(0.24f, 0.23f, 0.22f), // stained industrial concrete
                new Color(0.26f, 0.18f, 0.14f), // dark industrial red brick
                new Color(0.16f, 0.20f, 0.22f), // slate painted steel
                new Color(0.22f, 0.20f, 0.18f)  // soot-darkened warehouse
            };
            Color darkTrim = new Color(0.11f, 0.12f, 0.14f);
            Color warmLamp = isNight ? new Color(0.98f, 0.72f, 0.34f) : new Color(0.96f, 0.78f, 0.42f);
            Color redWarn  = new Color(0.98f, 0.16f, 0.10f);

            for (int depth = 0; depth < 3; depth++)
            {
                int count = slotCounts[depth];
                float rx = r0x + depthAdd[depth];
                float rz = r0z + depthAdd[depth];
                float hMix = hazeMixes[depth];
                float heightMul = depth == 0 ? 1.0f : (depth == 1 ? 1.24f : 1.48f);
                float shade = depth == 0 ? 0.08f : (depth == 1 ? 0.12f : 0.16f);
                float angOff = depth * 0.055f;

                Color32 steelDark32 = ToOpaque32(MixArchitectureHaze(darkTrim, hazeCol, skyHor, hMix));
                Color32 steelMid32  = ToOpaque32(MixArchitectureHaze(new Color(0.21f, 0.23f, 0.25f), hazeCol, skyHor, hMix));
                Color32 roof32      = ToOpaque32(MixArchitectureHaze(new Color(0.24f, 0.26f, 0.28f), hazeCol, skyHor, hMix));
                float lampScale = depth == 0 ? 1.0f : (depth == 1 ? 0.76f : 0.56f);
                Color32 lamp32 = ToOpaque32(warmLamp * lampScale);
                Color32 red32  = ToOpaque32(redWarn * (depth == 2 ? 0.80f : 1.0f));

                for (int i = 0; i < count; i++)
                {
                    int sKey = seed + depth * 1009 + i * 37;
                    float h0 = FastHash2D(i, 3, sKey);
                    float h1 = FastHash2D(i, 11, sKey);
                    float h2 = FastHash2D(i, 19, sKey);
                    float h3 = FastHash2D(i, 29, sKey);

                    // Leave deliberate skyline sightline gaps so rear cranes, gas holders & chimneys peek through.
                    if (depth == 0 && h0 < 0.14f) continue;
                    if (depth == 1 && h0 < 0.10f) continue;

                    float a = (i / (float)count) * (Mathf.PI * 2f) + angOff + (h1 - 0.5f) * 0.04f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float rJit = (h2 - 0.5f) * 22f;
                    float rEll = Mathf.Sqrt(rx * rx * ca * ca + rz * rz * sa * sa) + rJit;

                    Vector3 pos = new Vector3(mid.x + ca * rEll, baseY, mid.z + sa * rEll);
                    Vector3 inward = new Vector3(-ca, 0f, -sa);
                    Vector3 tangent = new Vector3(-sa, 0f, ca);

                    Color baseTint = wallTones[(i + depth * 2) % wallTones.Length];
                    Color32 wallBot = ToOpaque32(MixArchitectureHaze(baseTint * 0.78f, hazeCol, skyHor, hMix));
                    Color32 wallTop = ToOpaque32(MixArchitectureHaze(baseTint, hazeCol, skyHor, hMix));
                    int surfMain = (i + depth) % 3 == 0 ? RealLook.Corrugated
                        : ((i + depth) % 3 == 1 ? RealLook.StainedWall : RealLook.RedBrick);

                    int archetype = (i + depth * 3) % 5;

                    if (archetype == 0)
                    {
                        // Multi-bay saw-tooth assembly hall + stepped 8-10 floor control wing + rooftop monitor & vents.
                        float bw = Mathf.Lerp(32f, 48f, h1);
                        float bd = Mathf.Lerp(18f, 26f, h2);
                        float bh = Mathf.Lerp(16f, 24f, h3) * heightMul;
                        AddHorizonBox(acc, pos, tangent, inward, bw, bh, bd, wallBot, wallTop, roof32, surfMain, 18f, shade);

                        // 4 saw-tooth monitor bays along the hall roof.
                        int teeth = 4;
                        float tw = bw / teeth;
                        for (int t = 0; t < teeth; t++)
                        {
                            float tx = -bw * 0.5f + (t + 0.5f) * tw;
                            AddHorizonBox(acc, pos + tangent * tx + Vector3.up * bh, tangent, inward,
                                tw * 0.56f, 5.2f * heightMul, bd * 0.84f, steelDark32, steelMid32, roof32, RealLook.Corrugated, 18f, shade);
                        }

                        // Stepped 8-10 floor side boiler/control tower wing with horizontal floor spandrel bands!
                        float wingW = bw * 0.34f;
                        float wingH = Mathf.Lerp(28f, 38f, h2) * heightMul;
                        Vector3 wingPos = pos + tangent * (bw * 0.42f) - inward * (bd * 0.14f);
                        AddHorizonBox(acc, wingPos, tangent, inward, wingW, wingH, bd * 0.78f, wallBot, wallTop, roof32, RealLook.StainedWall, 18f, shade);
                        AddHorizonBox(acc, wingPos + Vector3.up * wingH, tangent, inward, wingW * 0.62f, 6.0f * heightMul, bd * 0.52f, steelDark32, steelMid32, roof32, RealLook.PaintedSteel, 18f, shade);

                        // Clerestory warm window strips on the wing (8-10 floor detail!).
                        if (glowAcc != null && (isNight || depth < 2))
                            AddFactoryWindowBands(glowAcc, wingPos + inward * (bd * 0.39f + 0.25f), tangent, inward, wingW * 0.78f, wingH * 0.22f, wingH * 0.90f, isBest ? 6 : 4, lamp32, sKey);

                        // Overhead steel pipe bridge spanning sideways off the hall.
                        Vector3 pipeA = pos - tangent * (bw * 0.48f) + Vector3.up * (bh * 0.72f);
                        Vector3 pipeB = pipeA - tangent * 18f;
                        AddHorizonBeam(acc, pipeA, pipeB, 1.3f, 1.5f, steelDark32, RealLook.PaintedSteel, 18f, shade);
                    }
                    else if (archetype == 1)
                    {
                        // Tall stepped Boiler / Power House (10-14 floors = 34..54 m) with horizontal ledges, hoppers & twin chimneys!
                        float bw = Mathf.Lerp(26f, 40f, h1);
                        float bd = Mathf.Lerp(20f, 28f, h2);
                        float baseH = Mathf.Lerp(15f, 22f, h3) * heightMul;
                        float midH  = Mathf.Lerp(32f, 48f, h1) * heightMul;
                        AddHorizonBox(acc, pos, tangent, inward, bw, baseH, bd, wallBot, wallTop, roof32, surfMain, 18f, shade);
                        AddHorizonBox(acc, pos - inward * 2f, tangent, inward, bw * 0.68f, midH, bd * 0.76f, wallBot, wallTop, roof32, RealLook.StainedWall, 18f, shade);

                        // Horizontal structural floor spandrel ribs creating 8-14 distinct floor divisions in the outline!
                        int floors = isBest ? 8 : 5;
                        for (int fl = 1; fl <= floors; fl++)
                        {
                            float fy = Mathf.Lerp(baseH * 0.75f, midH - 1.2f, fl / (float)(floors + 1));
                            AddHorizonBox(acc, pos - inward * 2f + Vector3.up * fy, tangent, inward,
                                bw * 0.72f, 0.85f, bd * 0.80f, steelDark32, steelMid32, steelMid32, RealLook.PaintedSteel, 18f, shade);
                        }

                        // Upper cyclone penthouse + twin tall banded industrial chimneys!
                        AddHorizonBox(acc, pos - inward * 2f + Vector3.up * midH, tangent, inward,
                            bw * 0.42f, 7.5f * heightMul, bd * 0.48f, steelDark32, steelMid32, roof32, RealLook.Corrugated, 18f, shade);
                        for (int ch = -1; ch <= 1; ch += 2)
                        {
                            float chH = Mathf.Lerp(54f, 82f, ch < 0 ? h2 : h3) * (depth == 2 ? 1.12f : 1.0f);
                            Vector3 chPos = pos + tangent * (ch * bw * 0.28f) - inward * (bd * 0.34f);
                            AddHorizonCylinder(acc, chPos, 3.2f, 1.75f, chH, 7, wallBot, steelMid32, steelDark32, RealLook.RedBrick, 18f, shade, true);
                            AddHorizonCylinder(acc, chPos + Vector3.up * (chH * 0.88f), 2.15f, 2.10f, 2.2f, 7, steelDark32, steelDark32, steelDark32, RealLook.PaintedSteel, 18f, shade, false);
                            if (glowAcc != null)
                                AddHorizonBox(glowAcc, chPos + Vector3.up * (chH + 0.5f), tangent, inward, 1.4f, 1.4f, 1.4f, red32, red32, red32, RealLook.None, 18f, 0f, true);
                        }

                        if (glowAcc != null && (isNight || depth < 2))
                            AddFactoryWindowBands(glowAcc, pos + inward * (bd * 0.38f - 1.7f), tangent, inward, bw * 0.58f, baseH * 0.6f, midH * 0.92f, isBest ? 7 : 5, lamp32, sKey + 13);
                    }
                    else if (archetype == 2)
                    {
                        // Multi-lift cylindrical Gas Holder (Gasometer) with external vertical steel guide-frame + twin silos!
                        float rGas = Mathf.Lerp(12f, 17f, h1);
                        float hGas = Mathf.Lerp(26f, 40f, h2) * heightMul;
                        // 3 telescoped cylindrical lifts.
                        AddHorizonCylinder(acc, pos, rGas, rGas, hGas * 0.40f, 10, wallBot, wallTop, roof32, RealLook.PaintedSteel, 20f, shade, true);
                        AddHorizonCylinder(acc, pos + Vector3.up * (hGas * 0.40f), rGas * 0.90f, rGas * 0.90f, hGas * 0.34f, 10, steelDark32, steelMid32, roof32, RealLook.Corrugated, 20f, shade, true);
                        AddHorizonCylinder(acc, pos + Vector3.up * (hGas * 0.74f), rGas * 0.80f, rGas * 0.80f, hGas * 0.26f, 10, wallBot, steelMid32, roof32, RealLook.PaintedSteel, 20f, shade, true);

                        // 6 exterior vertical guide-frame stanchions + upper ring girder around the gas holder!
                        float frameH = hGas * 1.06f;
                        int posts = 6;
                        for (int p = 0; p < posts; p++)
                        {
                            float pa = (p / (float)posts) * (Mathf.PI * 2f);
                            Vector3 pBase = pos + new Vector3(Mathf.Cos(pa) * (rGas + 0.8f), 0f, Mathf.Sin(pa) * (rGas + 0.8f));
                            AddHorizonBeam(acc, pBase, pBase + Vector3.up * frameH, 0.55f, 0.55f, steelDark32, RealLook.PaintedSteel, 18f, shade);
                        }
                        AddHorizonCylinder(acc, pos + Vector3.up * (frameH - 1.2f), rGas + 1.1f, rGas + 1.1f, 1.4f, 10, steelDark32, steelDark32, steelDark32, RealLook.PaintedSteel, 18f, shade, false);

                        // Companion storage silos + overhead steel conveyor bridge beside the gas holder.
                        for (int s = 0; s < 2; s++)
                        {
                            Vector3 sPos = pos + tangent * (rGas + 7.5f + s * 10.5f) - inward * 3f;
                            float sH = Mathf.Lerp(24f, 34f, s == 0 ? h3 : h1) * heightMul;
                            AddHorizonCylinder(acc, sPos, 4.6f, 4.5f, sH, 8, wallBot, wallTop, roof32, RealLook.StainedWall, 18f, shade, true);
                        }
                        AddHorizonBeam(acc, pos + Vector3.up * (hGas * 0.65f), pos + tangent * (rGas + 18f) + Vector3.up * (hGas * 0.72f),
                            1.2f, 1.4f, steelDark32, RealLook.PaintedSteel, 18f, shade);
                    }
                    else if (archetype == 3)
                    {
                        // Heavy Lattice Tower Crane / Shipyard Portal Crane towering over a corrugated warehouse!
                        float bw = Mathf.Lerp(24f, 36f, h1);
                        float bd = Mathf.Lerp(15f, 22f, h2);
                        float bh = Mathf.Lerp(13f, 19f, h3) * heightMul;
                        AddHorizonBox(acc, pos, tangent, inward, bw, bh, bd, wallBot, wallTop, roof32, RealLook.Corrugated, 18f, shade);

                        // Tall crane tower mast with horizontal truss collars, operator cab, A-frame kingpost & long jib boom!
                        float mastH = Mathf.Lerp(46f, 68f, h2) * (depth == 2 ? 1.12f : 1.0f);
                        Vector3 craneBase = pos + tangent * ((h0 > 0.5f ? 1f : -1f) * bw * 0.28f) + inward * (bd * 0.15f);
                        AddHorizonBox(acc, craneBase, tangent, inward, 3.2f, mastH, 3.2f, steelDark32, steelMid32, steelMid32, RealLook.PaintedSteel, 18f, shade);
                        for (int c = 1; c <= 5; c++)
                        {
                            float cy = (c / 6f) * mastH;
                            AddHorizonBox(acc, craneBase + Vector3.up * cy, tangent, inward, 4.2f, 0.9f, 4.2f, steelDark32, steelDark32, steelDark32, RealLook.PaintedSteel, 18f, shade);
                        }

                        // Operator cab + angled jib boom + counterweight jib + A-frame stay cables!
                        float jibSign = (i & 1) == 0 ? 1f : -1f;
                        float jibLen = Mathf.Lerp(30f, 46f, h1);
                        Vector3 jibOrigin = craneBase + Vector3.up * (mastH - 2.5f);
                        Vector3 jibTip = jibOrigin + tangent * (jibSign * jibLen) + Vector3.up * (jibLen * 0.12f);
                        Vector3 backTip = jibOrigin - tangent * (jibSign * 14f);
                        Vector3 kingPeak = craneBase + Vector3.up * (mastH + 8.5f);

                        AddHorizonBox(acc, jibOrigin - Vector3.up * 3.5f + inward * 2.2f, tangent, inward, 4.2f, 3.4f, 3.6f, steelDark32, steelMid32, roof32, RealLook.PaintedSteel, 18f, shade);
                        AddHorizonBeam(acc, backTip, jibTip, 1.15f, 1.35f, steelMid32, RealLook.PaintedSteel, 18f, shade);
                        AddHorizonBox(acc, backTip - Vector3.up * 2.5f, tangent, inward, 5.2f, 3.4f, 3.6f, wallBot, wallTop, roof32, RealLook.ConcreteFloor, 18f, shade);
                        AddHorizonBeam(acc, craneBase + Vector3.up * mastH, kingPeak, 0.7f, 0.7f, steelDark32, RealLook.PaintedSteel, 18f, shade);
                        AddHorizonBeam(acc, kingPeak, Vector3.Lerp(jibOrigin, jibTip, 0.72f), 0.35f, 0.35f, steelDark32, RealLook.PaintedSteel, 18f, shade);
                        AddHorizonBeam(acc, kingPeak, backTip, 0.35f, 0.35f, steelDark32, RealLook.PaintedSteel, 18f, shade);
                        // Hanging hoist cable down from jib.
                        Vector3 hookTop = Vector3.Lerp(jibOrigin, jibTip, 0.65f);
                        AddHorizonBeam(acc, hookTop, hookTop - Vector3.up * (mastH * 0.36f), 0.25f, 0.25f, steelDark32, RealLook.PaintedSteel, 18f, shade);

                        if (glowAcc != null)
                            AddHorizonBox(glowAcc, kingPeak + Vector3.up * 0.4f, tangent, inward, 1.3f, 1.3f, 1.3f, red32, red32, red32, RealLook.None, 18f, 0f, true);
                    }
                    else
                    {
                        // Twin hyperbolic Cooling Towers + substation hall + tall steel stack!
                        float ctH = Mathf.Lerp(38f, 58f, h1) * (depth == 2 ? 1.12f : 1.0f);
                        float ctR = Mathf.Lerp(13f, 18f, h2);
                        int ctCount = depth == 0 ? 1 : 2;
                        for (int ct = 0; ct < ctCount; ct++)
                        {
                            Vector3 ctPos = pos + tangent * ((ct == 0 ? -1f : 1f) * (ctCount == 2 ? ctR * 1.18f : 0f));
                            // 4-tier hourglass frustum profile!
                            AddHorizonCylinder(acc, ctPos, ctR, ctR * 0.76f, ctH * 0.34f, 10, wallBot, wallTop, roof32, RealLook.StainedWall, 22f, shade, false);
                            AddHorizonCylinder(acc, ctPos + Vector3.up * (ctH * 0.34f), ctR * 0.76f, ctR * 0.62f, ctH * 0.34f, 10, wallBot, wallTop, roof32, RealLook.StainedWall, 22f, shade, false);
                            AddHorizonCylinder(acc, ctPos + Vector3.up * (ctH * 0.68f), ctR * 0.62f, ctR * 0.72f, ctH * 0.32f, 10, wallTop, roof32, roof32, RealLook.StainedWall, 22f, shade, true);
                        }
                        // Substation hall + tall chimney beside cooling towers.
                        AddHorizonBox(acc, pos + tangent * (ctR * 1.35f) + inward * 6f, tangent, inward, 22f, 16f * heightMul, 16f, wallBot, wallTop, roof32, RealLook.Corrugated, 18f, shade);
                        float stH = Mathf.Lerp(56f, 84f, h3);
                        Vector3 stPos = pos - tangent * (ctR * 1.30f) - inward * 4f;
                        AddHorizonCylinder(acc, stPos, 3.0f, 1.6f, stH, 7, wallBot, steelMid32, steelDark32, RealLook.PaintedSteel, 18f, shade, true);
                        if (glowAcc != null)
                            AddHorizonBox(glowAcc, stPos + Vector3.up * (stH + 0.5f), tangent, inward, 1.4f, 1.4f, 1.4f, red32, red32, red32, RealLook.None, 18f, 0f, true);
                    }
                }
            }
        }

        static void AddFactoryWindowBands(HorizonMeshAccum glowAcc, Vector3 faceBase, Vector3 right, Vector3 normal,
                                          float spanW, float yMin, float yMax, int rows, Color32 lampCol, int seed)
        {
            Vector4 zUv = Vector4.zero;
            float rowStep = (yMax - yMin) / Mathf.Max(1, rows);
            float winH = Mathf.Clamp(rowStep * 0.36f, 0.65f, 1.35f);
            for (int r = 0; r < rows; r++)
            {
                if (FastHash2D(r, 7, seed) < 0.32f) continue;
                float y = yMin + (r + 0.35f) * rowStep;
                float xOff = (FastHash2D(r, 13, seed) - 0.5f) * (spanW * 0.25f);
                float hw = spanW * Mathf.Lerp(0.18f, 0.36f, FastHash2D(r, 23, seed));
                Vector3 c = faceBase + right * xOff + Vector3.up * y;
                Vector3 bL = c - right * hw;
                Vector3 bR = c + right * hw;
                Vector3 tR = bR + Vector3.up * winH;
                Vector3 tL = bL + Vector3.up * winH;
                glowAcc.AddSolidQuad(bR, tR, tL, bL, normal, lampCol, lampCol, lampCol, lampCol, zUv, zUv, zUv, zUv);
            }
        }

        // =====================================================================================
        //  NIGHT CITY SKYLINE — TOWERS AT THREE DEPTHS + ALL LIT WINDOW GRIDS AS ONE MESH
        // =====================================================================================

        static void BuildRealNightCitySkylineV2(HorizonMeshAccum acc, HorizonMeshAccum glowAcc,
                                                Vector3 mid, float baseY, float halfSpanX, float halfSpanZ,
                                                bool isBest, Color skyHor, Color hazeCol, int seed)
        {
            float r0x = Mathf.Clamp(halfSpanX + 118f, 295f, 355f);
            float r0z = Mathf.Clamp(halfSpanZ + 122f, 285f, 345f);
            float[] depthAdd   = { 0f, 52f, 108f };
            float[] hazeMixes  = { 0.04f, 0.35f, 0.60f };
            float[] minHeights = { 42f, 68f, 92f };
            float[] maxHeights = { 102f, 146f, 184f };
            float[] winBright  = { 1.00f, 0.78f, 0.56f };
            int[] towerCounts  = isBest ? new[] { 46, 50, 46 } : new[] { 34, 38, 34 };

            Color[] towerTones =
            {
                new Color(0.085f, 0.095f, 0.125f),
                new Color(0.105f, 0.110f, 0.145f),
                new Color(0.075f, 0.095f, 0.130f),
                new Color(0.115f, 0.110f, 0.135f)
            };

            Color warmOffice = new Color(0.98f, 0.79f, 0.46f);
            Color coolOffice = new Color(0.66f, 0.82f, 1.00f);
            Color softCream  = new Color(0.92f, 0.89f, 0.78f);
            Color redBeacon  = new Color(1.00f, 0.16f, 0.12f);

            for (int depth = 0; depth < 3; depth++)
            {
                int count = towerCounts[depth];
                float rx = r0x + depthAdd[depth];
                float rz = r0z + depthAdd[depth];
                float hMix = hazeMixes[depth];
                float shade = depth == 0 ? 0.10f : (depth == 1 ? 0.14f : 0.18f);
                float angOff = depth * 0.042f;
                float wb = winBright[depth];

                for (int i = 0; i < count; i++)
                {
                    int sKey = seed + depth * 1307 + i * 43;
                    float h0 = FastHash2D(i, 3, sKey);
                    float h1 = FastHash2D(i, 11, sKey);
                    float h2 = FastHash2D(i, 19, sKey);
                    float h3 = FastHash2D(i, 29, sKey);
                    float h4 = FastHash2D(i, 41, sKey);

                    // Leave occasional narrow street canyons on depth 0 so depth 1 & 2 towers frame through.
                    if (depth == 0 && h0 < 0.09f) continue;

                    float a = (i / (float)count) * (Mathf.PI * 2f) + angOff + (h1 - 0.5f) * 0.032f;
                    float ca = Mathf.Cos(a);
                    float sa = Mathf.Sin(a);
                    float rEll = Mathf.Sqrt(rx * rx * ca * ca + rz * rz * sa * sa) + (h2 - 0.5f) * 20f;

                    Vector3 pos = new Vector3(mid.x + ca * rEll, baseY, mid.z + sa * rEll);
                    Vector3 inward = new Vector3(-ca, 0f, -sa);
                    Vector3 tangent = new Vector3(-sa, 0f, ca);

                    float bw = Mathf.Lerp(18f, 36f, h1);
                    float bd = Mathf.Lerp(16f, 28f, h2);
                    float bh = Mathf.Lerp(minHeights[depth], maxHeights[depth], h3 * h3 * 0.35f + h3 * 0.65f);

                    Color tBase = towerTones[(i + depth) % towerTones.Length];
                    Color32 bot32  = ToOpaque32(MixArchitectureHaze(tBase * 0.78f, hazeCol, skyHor, hMix));
                    Color32 top32  = ToOpaque32(MixArchitectureHaze(tBase, hazeCol, skyHor, hMix));
                    Color32 roof32 = ToOpaque32(MixArchitectureHaze(tBase * 1.22f, hazeCol, skyHor, hMix));

                    int surfId = depth == 2 ? RealLook.None
                        : ((i + depth) % 3 == 0 ? RealLook.StainedWall
                           : ((i + depth) % 3 == 1 ? RealLook.ConcreteFloor : RealLook.PaintedSteel));

                    // Tier 1: Main skyscraper shaft.
                    AddHorizonBox(acc, pos, tangent, inward, bw, bh, bd, bot32, top32, roof32, surfId, 20f, shade);

                    // Tier 2: Upper architectural setback on ~70% of towers.
                    float topH = bh;
                    float topW = bw;
                    float topD = bd;
                    if (h4 > 0.28f)
                    {
                        float h2Tier = Mathf.Lerp(12f, 28f, FastHash2D(i, 53, sKey));
                        topW = bw * Mathf.Lerp(0.62f, 0.78f, h0);
                        topD = bd * Mathf.Lerp(0.62f, 0.78f, h2);
                        AddHorizonBox(acc, pos + Vector3.up * bh, tangent, inward, topW, h2Tier, topD, top32, roof32, roof32, surfId, 20f, shade);
                        topH += h2Tier;

                        // Tier 3: Mechanical penthouse crown on tall towers.
                        if (h4 > 0.66f)
                        {
                            float h3Tier = Mathf.Lerp(6f, 14f, h1);
                            AddHorizonBox(acc, pos + Vector3.up * topH, tangent, inward, topW * 0.56f, h3Tier, topD * 0.56f, roof32, roof32, roof32, RealLook.None, 20f, shade);
                            topH += h3Tier;
                        }
                    }

                    // Lit window grid on inward facade (and angled side on near towers) — ALL into one single glowAcc mesh!
                    int maxFloors = depth == 0 ? (isBest ? 16 : 11) : (depth == 1 ? (isBest ? 14 : 9) : (isBest ? 10 : 7));
                    int gridCols  = depth == 0 ? (isBest ? 6 : 4) : (depth == 1 ? 4 : 3);
                    Vector3 faceBase = pos + inward * (bd * 0.5f + 0.22f);
                    AddNightCityWindowGrid(glowAcc, faceBase, tangent, inward, bw * 0.84f,
                        bh * 0.14f, bh * 0.92f, maxFloors, gridCols, wb, warmOffice, coolOffice, softCream, sKey);

                    // Upper setback window grid on taller towers.
                    if (topH > bh + 10f && depth < 2)
                    {
                        Vector3 upFace = pos + Vector3.up * bh + inward * (topD * 0.5f + 0.22f);
                        AddNightCityWindowGrid(glowAcc, upFace, tangent, inward, topW * 0.80f,
                            2.5f, (topH - bh) * 0.85f, depth == 0 ? 4 : 3, 3, wb * 0.92f, warmOffice, coolOffice, softCream, sKey + 701);
                    }

                    // Rooftop spire + red aviation warning beacon on select tall towers.
                    if ((i + depth) % 4 == 0 && topH > 72f)
                    {
                        float spireH = Mathf.Lerp(14f, 26f, h0);
                        Vector3 spBase = pos + Vector3.up * topH;
                        AddHorizonCylinder(acc, spBase, 0.85f, 0.18f, spireH, 4, roof32, roof32, roof32, RealLook.None, 20f, shade, true);
                        Color32 rCol = ToOpaque32(redBeacon * (depth == 2 ? 0.82f : 1.0f));
                        AddHorizonBox(glowAcc, spBase + Vector3.up * spireH, tangent, inward, 1.3f, 1.3f, 1.3f, rCol, rCol, rCol, RealLook.None, 18f, 0f, true);
                    }
                }
            }
        }

        static void AddNightCityWindowGrid(HorizonMeshAccum glowAcc, Vector3 faceBase, Vector3 right, Vector3 normal,
                                           float spanW, float yMin, float yMax, int maxFloors, int cols,
                                           float brightMul, Color warmCol, Color coolCol, Color creamCol, int seed)
        {
            if (glowAcc == null || maxFloors <= 0 || cols <= 0 || yMax <= yMin + 2f) return;

            Vector4 zUv = Vector4.zero;
            float floorStep = (yMax - yMin) / maxFloors;
            float winH = Mathf.Clamp(floorStep * 0.38f, 0.70f, 1.65f);
            float colW = spanW / cols;
            float padX = colW * 0.12f;

            // Give each tower a coherent dominant lighting temperature (warm residential vs cool office).
            float towerWarmBias = FastHash2D(seed, 5, 911);

            for (int f = 0; f < maxFloors; f++)
            {
                // Some floors are completely dark (unoccupied at night) for a believable city pattern.
                float floorRoll = FastHash2D(f, 3, seed);
                if (floorRoll < 0.34f) continue;

                float y = yMin + (f + 0.30f) * floorStep;
                // Merge consecutive lit cells on the same floor into clean spans to save vertices while keeping true grid structure!
                int c = 0;
                while (c < cols)
                {
                    float cellRoll = FastHash2D(c, f * 17 + 7, seed);
                    bool lit = cellRoll > (floorRoll > 0.78f ? 0.25f : 0.56f);
                    if (!lit)
                    {
                        c++;
                        continue;
                    }

                    int runStart = c;
                    int runEnd = c;
                    // Allow short 2-cell office suites, occasionally broken into single windows.
                    if (runEnd + 1 < cols && FastHash2D(c + 1, f * 17 + 7, seed) > 0.62f && FastHash2D(c, f, seed + 59) > 0.45f)
                        runEnd++;

                    float x0 = -spanW * 0.5f + runStart * colW + padX;
                    float x1 = -spanW * 0.5f + (runEnd + 1) * colW - padX;
                    float toneRoll = FastHash2D(runStart * 13 + f, 29, seed);
                    Color wc = toneRoll < (0.35f + towerWarmBias * 0.40f)
                        ? warmCol
                        : (toneRoll < 0.82f ? coolCol : creamCol);
                    float dim = Mathf.Lerp(0.62f, 1.05f, FastHash2D(runStart, f + 43, seed)) * brightMul;
                    Color32 w32 = ToOpaque32(wc * dim);

                    Vector3 bL = faceBase + right * x0 + Vector3.up * y;
                    Vector3 bR = faceBase + right * x1 + Vector3.up * y;
                    Vector3 tR = bR + Vector3.up * winH;
                    Vector3 tL = bL + Vector3.up * winH;
                    glowAcc.AddSolidQuad(bR, tR, tL, bL, normal, w32, w32, w32, w32, zUv, zUv, zUv, zUv);

                    c = runEnd + 1;
                }
            }
        }
    }
}
