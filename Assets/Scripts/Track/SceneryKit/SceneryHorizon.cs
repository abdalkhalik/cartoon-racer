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
                mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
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
                mr.shadowCastingMode = ShadowCastingMode.Off;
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
    }
}
