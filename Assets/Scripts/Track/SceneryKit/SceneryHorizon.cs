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
    }
}
