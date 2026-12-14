using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Builds a chunked, vertex-coloured visual terrain mesh for non-Classic land tracks.
    /// Keeps the drivable corridor (distance &lt; half-width + 8 m) flat at the physical surface height,
    /// then rises smoothly into rolling hills and dunes beyond, with seamless cross-chunk normals.
    /// </summary>
    public static class TrackTerrain
    {
        const float FineMargin = 68f;
        const float OuterSkirt = 310f;
        const float FineStep = 6.0f;
        const int SkirtSteps = 13;
        const int ChunksPerAxis = 4;

        /// <summary>Most recently generated track field so EnvironmentDecorator can ground props cleanly.</summary>
        public static TrackField CurrentField { get; private set; }

        public static TrackField Build(Transform surfacesRoot, TrackDefinition def,
                                       List<Vector3> centers, List<Vector3> shortcutPoints = null)
        {
            if (centers == null || centers.Count < 4) return null;

            var field = new TrackField(def, centers, shortcutPoints, FineMargin + OuterSkirt + 20f, 6f);
            CurrentField = field;

            float[] xs = BuildAxisCoords(field.TrackMin.x, field.TrackMax.x);
            float[] zs = BuildAxisCoords(field.TrackMin.z, field.TrackMax.z);
            int nx = xs.Length;
            int nz = zs.Length;
            int total = nx * nz;

            var ys = new float[total];
            var dists = new float[total];
            var hills = new float[total];

            int seed = (def.Name != null ? def.Name.GetHashCode() : 17) ^ ((int)def.Theme * 7919);
            bool isRiverside = def.Theme == TrackTheme.Riverside;
            float hillAmp = HillAmplitudeFor(def.Theme);
            float ridgeWeight = RidgeWeightFor(def.Theme);
            float corridor = field.CorridorRadius; // halfWidth + 8 m

            // 1. Evaluate terrain height at every grid vertex.
            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    float d, baseY;
                    int wp;
                    field.QueryTrack(x, z, out d, out baseY, out wp);

                    float flatY = baseY - 0.10f;
                    float h = 0f;
                    float y;

                    if (isRiverside)
                    {
                        // Tigris Riverside: keep the entire town flat, carve a smooth riverbed
                        // south of the embankment, and keep the far riverbank flat-to-gently-rolling.
                        float nearZ = RiversideLayout.NearBankZ(x);
                        float farZ = RiversideLayout.FarBankZ(x);

                        if (z < nearZ + 0.5f && d > field.HalfWidth + 2.4f)
                        {
                            float roadProtect = SceneryNoise.SmoothStep(field.HalfWidth + 2.4f, field.HalfWidth + 4.8f, d);
                            float nearDrop = 1f - SceneryNoise.SmoothStep(nearZ - 8.5f, nearZ + 0.5f, z);
                            float farRise = 1f - SceneryNoise.SmoothStep(farZ - 10f, farZ + 11f, z);
                            float inChannel = nearDrop * (1f - farRise) * roadProtect;

                            float bedDepth = (RiversideLayout.RiverBedY - flatY) * inChannel;
                            float farPlain = 0f;
                            if (z < farZ - 4f)
                            {
                                float farOff = SceneryNoise.SmoothStep(farZ - 95f, farZ - 14f, z);
                                float swell = SceneryNoise.Fbm2D(x * 0.007f, z * 0.007f, 2, seed + 47);
                                // Keep far riverbank slightly lower near water (-0.20) and gently flat behind.
                                farPlain = -0.15f * farRise + (1f - farOff) * swell * 3.2f;
                            }
                            h = bedDepth + farPlain;
                        }
                        else if (d > 68f)
                        {
                            // Only far outside the old-town perimeter does the alluvial plain rise slightly.
                            float outerMask = SceneryNoise.SmootherStep(68f, 185f, d);
                            float broad = SceneryNoise.Fbm2D(x * 0.006f, z * 0.006f, 2, seed);
                            h = broad * hillAmp * outerMask;
                        }
                        y = flatY + h;
                    }
                    else
                    {
                        if (d > corridor)
                        {
                            float nearMask = SceneryNoise.SmootherStep(corridor, corridor + 28f, d);
                            float farMask = SceneryNoise.SmootherStep(corridor + 6f, corridor + 80f, d);
                            float rimBoost = 1f + 0.35f * SceneryNoise.SmoothStep(110f, 260f, d);

                            // Broad rolling hills + medium desert dunes + optional subtle ridged foothills.
                            float broad = SceneryNoise.Fbm2D(x * 0.0065f, z * 0.0065f, 3, seed);
                            float dune = SceneryNoise.Fbm2D(x * 0.0175f + 43.1f, z * 0.0175f - 19.7f, 2, seed + 131);
                            float ridge = SceneryNoise.Ridged2D(x * 0.0085f - 21.4f, z * 0.0085f + 37.9f, 3, seed + 277);

                            // Keep some low open sandy flats so the world breathes between hills.
                            float broadShaped = Mathf.Pow(Mathf.Clamp01(broad * 1.18f - 0.10f), 1.35f);
                            float lowSwell = (0.35f + 0.65f * dune) * 2.8f * nearMask;
                            float highRelief = Mathf.Lerp(broadShaped, ridge, ridgeWeight) * hillAmp * farMask * rimBoost;

                            h = lowSwell + highRelief;
                        }

                        y = flatY + h;
                    }

                    // Keep shortcut dirt paths uncovered if present on this track.
                    float scY;
                    float scDist = field.QueryShortcut(x, z, out scY);
                    if (scDist < 12f)
                    {
                        float scBlend = SceneryNoise.SmoothStep(5.5f, 12f, scDist);
                        float safeY = scY - 0.12f;
                        y = Mathf.Lerp(Mathf.Min(flatY, safeY), y, scBlend);
                        h *= scBlend;
                    }

                    int idx = row + ix;
                    ys[idx] = y;
                    dists[idx] = d;
                    hills[idx] = h;
                }
            }

            field.AttachTerrainGrid(xs, zs, ys);

            // 2. Compute smooth normals across the entire grid BEFORE splitting so chunks have zero seams.
            var normals = new Vector3[total];
            for (int iz = 0; iz < nz; iz++)
            {
                int izPrev = iz > 0 ? iz - 1 : 0;
                int izNext = iz < nz - 1 ? iz + 1 : nz - 1;
                float dz = Mathf.Max(0.001f, zs[izNext] - zs[izPrev]);

                for (int ix = 0; ix < nx; ix++)
                {
                    int ixPrev = ix > 0 ? ix - 1 : 0;
                    int ixNext = ix < nx - 1 ? ix + 1 : nx - 1;
                    float dx = Mathf.Max(0.001f, xs[ixNext] - xs[ixPrev]);

                    float hL = ys[iz * nx + ixPrev];
                    float hR = ys[iz * nx + ixNext];
                    float hD = ys[izPrev * nx + ix];
                    float hU = ys[izNext * nx + ix];

                    float dydx = (hR - hL) / dx;
                    float dydz = (hU - hD) / dz;
                    normals[iz * nx + ix] = new Vector3(-dydx, 1f, -dydz).normalized;
                }
            }

            // 3. Bake rich vertex colours (world ground tones, dusty shoulder band, hollows vs crests, slopes).
            var colors = new Color32[total];
            BuildVertexColors(def, xs, zs, dists, hills, normals, field.HalfWidth, hillAmp, seed, colors);

            // 4. Split into <= 65k-vert chunks sharing one SceneryLit material with subtle world-space noise.
            var terrainRoot = CartoonRacer.Build.Empty("VisualTerrain", surfacesRoot).transform;
            Material mat = MatFactory.Scenery(Color.white, 0.072f);

            int quadsX = nx - 1;
            int quadsZ = nz - 1;
            for (int cz = 0; cz < ChunksPerAxis; cz++)
            {
                int zStart = (cz * quadsZ) / ChunksPerAxis;
                int zEnd = ((cz + 1) * quadsZ) / ChunksPerAxis;
                for (int cx = 0; cx < ChunksPerAxis; cx++)
                {
                    int xStart = (cx * quadsX) / ChunksPerAxis;
                    int xEnd = ((cx + 1) * quadsX) / ChunksPerAxis;
                    if (xEnd <= xStart || zEnd <= zStart) continue;

                    Mesh chunkMesh = BuildChunkMesh(xs, zs, ys, normals, colors, nx, xStart, xEnd, zStart, zEnd);
                    chunkMesh.name = "TerrainChunk_" + cx + "_" + cz;

                    var go = CartoonRacer.Build.MeshObject(chunkMesh.name, terrainRoot, chunkMesh, mat, false);
                    go.isStatic = true;
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr != null)
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            return field;
        }

        static float[] BuildAxisCoords(float minTrack, float maxTrack)
        {
            float fineMin = minTrack - FineMargin;
            float fineMax = maxTrack + FineMargin;
            int fineSegs = Mathf.Max(8, Mathf.CeilToInt((fineMax - fineMin) / FineStep));
            float step = (fineMax - fineMin) / fineSegs;

            int count = SkirtSteps + (fineSegs + 1) + SkirtSteps;
            var coords = new float[count];
            int idx = 0;

            // Negative outer skirt (stretched smoothly from OuterSkirt back down to fineMin).
            for (int k = SkirtSteps; k >= 1; k--)
            {
                float u = k / (float)SkirtSteps;
                float off = OuterSkirt * (0.28f * u + 0.72f * u * u);
                coords[idx++] = fineMin - off;
            }

            // Fine track + midground zone.
            for (int i = 0; i <= fineSegs; i++)
                coords[idx++] = fineMin + i * step;

            // Positive outer skirt.
            for (int k = 1; k <= SkirtSteps; k++)
            {
                float u = k / (float)SkirtSteps;
                float off = OuterSkirt * (0.28f * u + 0.72f * u * u);
                coords[idx++] = fineMax + off;
            }

            return coords;
        }

        static Mesh BuildChunkMesh(float[] xs, float[] zs, float[] ys, Vector3[] normals, Color32[] colors,
                                   int gridNx, int xStart, int xEnd, int zStart, int zEnd)
        {
            int cw = xEnd - xStart + 1;
            int ch = zEnd - zStart + 1;
            int vertCount = cw * ch;
            int triCount = (cw - 1) * (ch - 1) * 6;

            var cVerts = new Vector3[vertCount];
            var cNorms = new Vector3[vertCount];
            var cCols = new Color32[vertCount];
            var cTris = new int[triCount];

            for (int lz = 0; lz < ch; lz++)
            {
                int gz = zStart + lz;
                int srcRow = gz * gridNx;
                int dstRow = lz * cw;
                for (int lx = 0; lx < cw; lx++)
                {
                    int gx = xStart + lx;
                    int s = srcRow + gx;
                    int d = dstRow + lx;
                    cVerts[d] = new Vector3(xs[gx], ys[s], zs[gz]);
                    cNorms[d] = normals[s];
                    cCols[d] = colors[s];
                }
            }

            int t = 0;
            for (int lz = 0; lz < ch - 1; lz++)
            {
                int row0 = lz * cw;
                int row1 = row0 + cw;
                for (int lx = 0; lx < cw - 1; lx++)
                {
                    int p00 = row0 + lx;
                    int p10 = p00 + 1;
                    int p01 = row1 + lx;
                    int p11 = p01 + 1;

                    // Upward (+Y) outward winding.
                    cTris[t++] = p00; cTris[t++] = p01; cTris[t++] = p11;
                    cTris[t++] = p00; cTris[t++] = p11; cTris[t++] = p10;
                }
            }

            var mesh = new Mesh();
            mesh.indexFormat = vertCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = cVerts;
            mesh.normals = cNorms;
            mesh.colors32 = cCols;
            mesh.triangles = cTris;
            mesh.RecalculateBounds();
            return mesh;
        }

        static void BuildVertexColors(TrackDefinition def, float[] xs, float[] zs, float[] dists,
                                      float[] hills, Vector3[] normals, float halfWidth, float hillAmp,
                                      int seed, Color32[] outColors)
        {
            int nx = xs.Length;
            int nz = zs.Length;
            bool isMesa = def.Theme == TrackTheme.Mesa;

            float invAmp = 1f / Mathf.Max(4f, hillAmp);

            if (isMesa)
            {
                // Pale warm cream to light tan desert floor (#E8C796 / #D9AE78), clearly separated
                // from deep red-brown rock, with ochre patches, dry-wash / cracked-earth streaks,
                // scrubby darker patches and an organic dusty verge strip along the road.
                Color paleCreamSand = new Color(0.910f, 0.780f, 0.588f); // #E8C796
                Color lightTanSand  = new Color(0.851f, 0.682f, 0.471f); // #D9AE78
                Color sunlitCrest   = new Color(0.945f, 0.855f, 0.706f); // #F1DAB4
                Color ochrePatch    = new Color(0.745f, 0.545f, 0.333f); // #BE8B55
                Color dryWashCol    = new Color(0.690f, 0.561f, 0.416f); // #B08F6A
                Color crackDarkCol  = new Color(0.565f, 0.443f, 0.314f); // #907150
                Color scrubSoil     = new Color(0.608f, 0.545f, 0.376f); // #9B8B60
                Color slopeRock     = new Color(0.635f, 0.345f, 0.220f); // #A25838
                Color dustyVerge    = new Color(0.886f, 0.800f, 0.655f); // #E2CCA7
                Color wallCreaseCol = new Color(0.655f, 0.522f, 0.369f); // #A7855E

                for (int iz = 0; iz < nz; iz++)
                {
                    float z = zs[iz];
                    int row = iz * nx;
                    for (int ix = 0; ix < nx; ix++)
                    {
                        float x = xs[ix];
                        int idx = row + ix;

                        float patch = SceneryNoise.Fbm2D(x * 0.014f, z * 0.014f, 3, seed + 503);
                        float finePatch = SceneryNoise.Value2D(x * 0.052f + 11.2f, z * 0.052f - 7.8f, seed + 613);
                        float sandT = Mathf.Clamp01(patch * 0.72f + finePatch * 0.28f);

                        // Base pale cream <-> light tan sand.
                        Color col = Color.Lerp(lightTanSand, paleCreamSand, sandT);

                        // Darker warm ochre patches in broad pockets.
                        float ochreNoise = SceneryNoise.Fbm2D(x * 0.019f - 23.4f, z * 0.019f + 14.1f, 2, seed + 659);
                        float ochreMask = SceneryNoise.SmoothStep(0.54f, 0.78f, ochreNoise);
                        col = Color.Lerp(col, ochrePatch, ochreMask * 0.52f);

                        // Sun-bleached pale cream dune crests; gently darker hollows.
                        float hNorm = Mathf.Clamp01(hills[idx] * invAmp);
                        float crestMask = SceneryNoise.SmoothStep(0.30f, 0.88f, hNorm);
                        col = Color.Lerp(col, sunlitCrest, crestMask * 0.44f);

                        // Sinuous dry-wash streaks & cracked-earth silt in low flats.
                        float lowFlat = 1f - SceneryNoise.SmoothStep(0.05f, 0.34f, hNorm);
                        float d = dists[idx];
                        float offRoad = SceneryNoise.SmoothStep(halfWidth + 7f, halfWidth + 22f, d);

                        float warpX = x * 0.011f + (SceneryNoise.Fbm2D(x * 0.008f, z * 0.008f, 2, seed + 701) - 0.5f) * 2.1f;
                        float warpZ = z * 0.011f + (SceneryNoise.Fbm2D(x * 0.008f + 31.1f, z * 0.008f - 17.3f, 2, seed + 733) - 0.5f) * 2.1f;
                        float washN = SceneryNoise.Fbm2D(warpX, warpZ, 2, seed + 769);
                        float washStreak = Mathf.Pow(1f - Mathf.Abs(washN * 2f - 1f), 4.8f);
                        float washMask = washStreak * lowFlat * offRoad;
                        col = Color.Lerp(col, dryWashCol, washMask * 0.65f);

                        // Subtle cracked-earth clay veins inside dry washes & low hollows.
                        float crackA = Mathf.Abs(SceneryNoise.Value2D(x * 0.088f, z * 0.088f, seed + 811) * 2f - 1f);
                        float crackB = Mathf.Abs(SceneryNoise.Value2D(x * 0.088f + 7.3f, z * 0.088f - 4.1f, seed + 823) * 2f - 1f);
                        float crackLine = 1f - SceneryNoise.SmoothStep(0.0f, 0.24f, Mathf.Min(crackA, crackB));
                        float crackArea = Mathf.Clamp01(washMask * 1.15f + lowFlat * (1f - sandT) * 0.45f) * offRoad;
                        col = Color.Lerp(col, crackDarkCol, crackLine * crackArea * 0.34f);

                        // Scrubby olive-tan darker soil patches where desert shrubs & grass cluster.
                        float scrubNoise = SceneryNoise.Fbm2D(x * 0.024f + 19.3f, z * 0.024f - 13.7f, 2, seed + 881);
                        float scrubMask = SceneryNoise.SmoothStep(0.56f, 0.79f, scrubNoise) * (1f - crestMask * 0.75f);
                        col = Color.Lerp(col, scrubSoil, scrubMask * 0.46f);

                        // Only genuinely steeper hill flanks reveal muted red-ochre eroded rock.
                        float slope = 1f - Mathf.Clamp01(normals[idx].y);
                        float slopeMask = SceneryNoise.SmoothStep(0.08f, 0.28f, slope);
                        col = Color.Lerp(col, slopeRock, slopeMask * 0.48f);

                        // Organically feathered pale dusty transition strip 0-15 m outside walls.
                        float edgeNoise = (finePatch - 0.5f) * 5.2f;
                        float dustyStrip = 1f - SceneryNoise.SmoothStep(halfWidth + 2.2f, halfWidth + 16.5f + edgeNoise, d);
                        float grit = 0.78f + 0.22f * finePatch;
                        col = Color.Lerp(col, dustyVerge, dustyStrip * 0.66f * grit);

                        // Soft contact crease right along the wall / rock-edging line.
                        float wallCrease = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.35f)) * 0.62f, 2f));
                        col = Color.Lerp(col, wallCreaseCol, wallCrease * 0.26f);

                        outColors[idx] = col;
                    }
                }
                return;
            }

            if (def.Theme == TrackTheme.Riverside)
            {
                // Paved warm brick/sandstone near houses & lanes, dusty earth across open flats,
                // palm-shaded olive-earth patches along banks/courtyards, and dark silt riverbed.
                Color pavedSun   = new Color(0.878f, 0.788f, 0.608f);
                Color pavedWarm  = new Color(0.808f, 0.690f, 0.490f);
                Color pavedDark  = new Color(0.710f, 0.585f, 0.405f);
                Color dustyEarth = new Color(0.792f, 0.686f, 0.498f);
                Color earthAlt   = new Color(0.725f, 0.612f, 0.435f);
                Color palmShade  = new Color(0.515f, 0.535f, 0.345f);
                Color bankSilt   = new Color(0.475f, 0.415f, 0.300f);
                Color riverBed   = new Color(0.115f, 0.225f, 0.240f);
                Color wallCrease = new Color(0.585f, 0.480f, 0.335f);

                for (int iz = 0; iz < nz; iz++)
                {
                    float z = zs[iz];
                    int row = iz * nx;
                    for (int ix = 0; ix < nx; ix++)
                    {
                        float x = xs[ix];
                        int idx = row + ix;
                        float d = dists[idx];

                        float nearZ = RiversideLayout.NearBankZ(x);
                        float farZ = RiversideLayout.FarBankZ(x);

                        float patch = SceneryNoise.Fbm2D(x * 0.016f, z * 0.016f, 3, seed + 503);
                        float fine = SceneryNoise.Value2D(x * 0.075f + 7.1f, z * 0.075f - 13.4f, seed + 613);
                        float blockGrid = SceneryNoise.Hash(Mathf.FloorToInt(x * 0.14f), Mathf.FloorToInt(z * 0.14f), seed + 709);

                        // Base dusty packed earth.
                        Color col = Color.Lerp(earthAlt, dustyEarth, Mathf.Clamp01(patch * 0.72f + fine * 0.28f));

                        // Paved warm brick/courtyard stone near houses and along both sides of lanes.
                        if (z >= nearZ - 1.5f)
                        {
                            float townBand = 1f - SceneryNoise.SmoothStep(halfWidth + 4f, halfWidth + 28f, d);
                            Color paveCol = Color.Lerp(pavedWarm, pavedSun, blockGrid * 0.65f + fine * 0.35f);
                            if (blockGrid < 0.22f)
                                paveCol = Color.Lerp(paveCol, pavedDark, 0.42f);
                            col = Color.Lerp(col, paveCol, townBand * 0.82f);

                            // Palm-shaded green-earth pockets in courtyards and along the embankment edge.
                            float shadeNoise = SceneryNoise.Fbm2D(x * 0.028f + 23.1f, z * 0.028f - 9.4f, 2, seed + 827);
                            float embEdge = 1f - SceneryNoise.SmoothStep(0f, 16f, Mathf.Abs(z - nearZ));
                            float shadeMask = Mathf.Clamp01(SceneryNoise.SmoothStep(0.57f, 0.78f, shadeNoise) * 0.65f + embEdge * 0.42f);
                            col = Color.Lerp(col, palmShade, shadeMask * 0.48f);

                            // Grounding crease under the yellow-brick walls.
                            float crease = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.25f)) * 0.58f, 2f));
                            col = Color.Lerp(col, wallCrease, crease * 0.28f);
                        }
                        else if (z < farZ + 4f)
                        {
                            // Far riverbank: palm-shaded lush bank margin transitioning to dusty warm plain.
                            float bankStrip = 1f - SceneryNoise.SmoothStep(0f, 34f, farZ - z);
                            float palmPatch = SceneryNoise.SmoothStep(0.45f, 0.75f, patch);
                            col = Color.Lerp(col, palmShade, bankStrip * (0.35f + 0.45f * palmPatch));
                            float siltEdge = 1f - SceneryNoise.SmoothStep(-3f, 8f, farZ - z);
                            col = Color.Lerp(col, bankSilt, siltEdge * 0.55f);
                        }

                        // Dark teal-brown silt inside the submerged riverbed.
                        if (hills[idx] < -1.1f)
                        {
                            float sub = 1f - SceneryNoise.SmoothStep(-2.8f, -1.1f, hills[idx]);
                            col = Color.Lerp(col, riverBed, sub * 0.92f);
                        }

                        outColors[idx] = col;
                    }
                }
                return;
            }

            Color mainCol = def.Ground;
            Color altCol = def.GroundAlt;
            Color sandCrest = Palette.Lighter(def.Ground, 0.16f);
            Color hollowCol = Palette.Darker(def.GroundAlt, 0.18f);
            Color shoulderDust = Color.Lerp(def.Road, Palette.Lighter(def.Ground, 0.15f), 0.55f);
            Color slopeRockOther = Palette.Darker(def.GroundAlt, 0.25f);

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;

                    float patch = SceneryNoise.Fbm2D(x * 0.015f, z * 0.015f, 3, seed + 503);
                    float finePatch = SceneryNoise.Value2D(x * 0.055f + 11.2f, z * 0.055f - 7.8f, seed + 613);
                    float patchT = Mathf.Clamp01(patch * 0.75f + finePatch * 0.25f);

                    Color col = Color.Lerp(altCol, mainCol, patchT);

                    float hNorm = Mathf.Clamp01(hills[idx] * invAmp);
                    float hollowMask = (1f - SceneryNoise.SmoothStep(0.05f, 0.45f, hNorm)) * (1f - patchT * 0.5f);
                    float crestMask = SceneryNoise.SmoothStep(0.35f, 0.92f, hNorm);
                    col = Color.Lerp(col, hollowCol, hollowMask * 0.34f);
                    col = Color.Lerp(col, sandCrest, crestMask * 0.48f);

                    float slope = 1f - Mathf.Clamp01(normals[idx].y);
                    float slopeMask = SceneryNoise.SmoothStep(0.05f, 0.24f, slope);
                    col = Color.Lerp(col, slopeRockOther, slopeMask * 0.62f);

                    float d = dists[idx];
                    float shoulderBand = 1f - SceneryNoise.SmoothStep(halfWidth + 2f, halfWidth + 16f, d);
                    float dirtNoise = 0.72f + 0.28f * finePatch;
                    col = Color.Lerp(col, shoulderDust, shoulderBand * 0.72f * dirtNoise);

                    float wallCrease = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.0f)) * 0.45f, 2f));
                    col = Color.Lerp(col, hollowCol, wallCrease * 0.22f);

                    outColors[idx] = col;
                }
            }
        }

        static float HillAmplitudeFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.Mesa: return 20f;
                case TrackTheme.Dunes: return 19f;
                case TrackTheme.Volcano: return 22f;
                case TrackTheme.Glacier: return 20f;
                case TrackTheme.Mine: return 20f;
                case TrackTheme.CandyCanyon: return 15f;
                case TrackTheme.Forest: return 14f;
                case TrackTheme.SunnyMeadow: return 12f;
                case TrackTheme.Farm: return 10f;
                case TrackTheme.Beach: return 8f;
                case TrackTheme.Swamp: return 7f;
                case TrackTheme.NeonCity: return 6f;
                case TrackTheme.RobotFactory: return 9f;
                case TrackTheme.Riverside: return 4.5f;
                default: return 14f;
            }
        }

        static float RidgeWeightFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.Mesa: return 0.48f;
                case TrackTheme.Volcano: return 0.65f;
                case TrackTheme.Glacier: return 0.55f;
                case TrackTheme.Mine: return 0.65f;
                case TrackTheme.Dunes: return 0.38f;
                default: return 0.15f;
            }
        }
    }
}
