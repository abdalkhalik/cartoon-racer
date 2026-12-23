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
            if (field == null) return null;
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
    }
}
