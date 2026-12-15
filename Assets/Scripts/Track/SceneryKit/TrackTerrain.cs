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

        /// <summary>Shared pond sites carved into the current terrain (SunnyMeadow / Swamp).</summary>
        public static List<GreenWorldLayout.PondSite> CurrentPonds { get; private set; }

        /// <summary>Shared decorative stream channel carved into the current terrain (Forest).</summary>
        public static GreenWorldLayout.StreamPath CurrentStream { get; private set; }

        /// <summary>Shared winding country lane painted into the current terrain (SunnyMeadow).</summary>
        public static GreenWorldLayout.MeadowLanePath CurrentMeadowLane { get; private set; }

        /// <summary>Shared Dunes oasis &amp; caravan camp layout.</summary>
        public static BiomeWorldLayout.DunesLayoutData CurrentDunes { get; private set; }

        /// <summary>Shared Beach coastline, lagoon &amp; pier layout.</summary>
        public static BiomeWorldLayout.BeachLayoutData CurrentBeach { get; private set; }

        /// <summary>Shared Glacier frozen alpine lake layout.</summary>
        public static BiomeWorldLayout.GlacierLayoutData CurrentGlacier { get; private set; }

        /// <summary>Shared Volcano lava rivers, pools &amp; tropical jungle edge layout.</summary>
        public static BiomeWorldLayout.VolcanoLayoutData CurrentVolcano { get; private set; }

        /// <summary>Samples visual terrain elevation at world (x, z) for clean prop grounding.</summary>
        public static float SampleHeight(float x, float z)
        {
            return CurrentField != null ? CurrentField.SampleVisualY(x, z) : -0.10f;
        }

        public static TrackField Build(Transform surfacesRoot, TrackDefinition def,
                                       List<Vector3> centers, List<Vector3> shortcutPoints = null,
                                       List<Vector3> rights = null)
        {
            if (centers == null || centers.Count < 4) return null;

            var field = new TrackField(def, centers, shortcutPoints, FineMargin + OuterSkirt + 20f, 6f);
            CurrentField = field;
            CurrentPonds = null;
            CurrentStream = default(GreenWorldLayout.StreamPath);
            CurrentMeadowLane = default(GreenWorldLayout.MeadowLanePath);
            CurrentDunes = default(BiomeWorldLayout.DunesLayoutData);
            CurrentBeach = default(BiomeWorldLayout.BeachLayoutData);
            CurrentGlacier = default(BiomeWorldLayout.GlacierLayoutData);
            CurrentVolcano = default(BiomeWorldLayout.VolcanoLayoutData);

            List<Vector3> trackRights = rights;
            if (trackRights == null || trackRights.Count != centers.Count)
            {
                int cn = centers.Count;
                trackRights = new List<Vector3>(cn);
                for (int i = 0; i < cn; i++)
                {
                    Vector3 fwd = centers[(i + 1) % cn] - centers[(i - 1 + cn) % cn];
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
                    fwd.Normalize();
                    trackRights.Add(Vector3.Cross(Vector3.up, fwd).normalized);
                }
            }

            int seed = GreenWorldLayout.LayoutSeed(def);
            int biomeSeed = BiomeWorldLayout.LayoutSeed(def);

            // Compute shared spatial water/lane/biome features BEFORE sampling terrain heights so basins align 1:1.
            if (def.Theme == TrackTheme.SunnyMeadow)
            {
                CurrentPonds = GreenWorldLayout.ComputeMeadowPonds(field, centers, trackRights);
                CurrentMeadowLane = GreenWorldLayout.ComputeMeadowCountryLane(field, centers, trackRights, CurrentPonds, seed);
            }
            else if (def.Theme == TrackTheme.Swamp)
            {
                CurrentPonds = GreenWorldLayout.ComputeSwampPonds(field, centers, trackRights, seed);
            }
            else if (def.Theme == TrackTheme.Forest)
            {
                CurrentStream = GreenWorldLayout.ComputeForestStream(field, centers, trackRights);
            }
            else if (def.Theme == TrackTheme.Dunes)
            {
                CurrentDunes = BiomeWorldLayout.ComputeDunesLayout(field, centers, trackRights, biomeSeed);
            }
            else if (def.Theme == TrackTheme.Beach)
            {
                CurrentBeach = BiomeWorldLayout.ComputeBeachLayout(field, centers, trackRights, biomeSeed);
            }
            else if (def.Theme == TrackTheme.Glacier)
            {
                CurrentGlacier = BiomeWorldLayout.ComputeGlacierLayout(field, centers, trackRights, biomeSeed);
            }
            else if (def.Theme == TrackTheme.Volcano)
            {
                CurrentVolcano = BiomeWorldLayout.ComputeVolcanoLayout(field, centers, trackRights, biomeSeed);
            }

            float fineStep = (def.Theme == TrackTheme.Farm || def.Theme == TrackTheme.Swamp
                || def.Theme == TrackTheme.Dunes || def.Theme == TrackTheme.Beach
                || def.Theme == TrackTheme.Glacier || def.Theme == TrackTheme.Volcano) ? 4.5f : FineStep;
            float[] xs = BuildAxisCoords(field.TrackMin.x, field.TrackMax.x, fineStep);
            float[] zs = BuildAxisCoords(field.TrackMin.z, field.TrackMax.z, fineStep);
            int nx = xs.Length;
            int nz = zs.Length;
            int total = nx * nz;

            var ys = new float[total];
            var dists = new float[total];
            var hills = new float[total];

            bool isRiverside = def.Theme == TrackTheme.Riverside;
            bool isSwamp = def.Theme == TrackTheme.Swamp;
            bool isSunnyMeadow = def.Theme == TrackTheme.SunnyMeadow;
            bool isForest = def.Theme == TrackTheme.Forest;
            bool isDunes = def.Theme == TrackTheme.Dunes;
            bool isBeach = def.Theme == TrackTheme.Beach;
            bool isGlacier = def.Theme == TrackTheme.Glacier;
            bool isVolcano = def.Theme == TrackTheme.Volcano;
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

                            // Keep some low open flats so the world breathes between hills.
                            float broadShaped = Mathf.Pow(Mathf.Clamp01(broad * 1.18f - 0.10f), 1.35f);
                            float lowSwell = (0.35f + 0.65f * dune) * (isSwamp ? 1.1f : 2.8f) * nearMask;
                            float highRelief = Mathf.Lerp(broadShaped, ridge, ridgeWeight) * hillAmp * farMask * rimBoost;

                            h = lowSwell + highRelief;
                        }

                        // Gently settle hills slightly along the SunnyMeadow winding country lane.
                        if (isSunnyMeadow && CurrentMeadowLane.Points != null && CurrentMeadowLane.Points.Length >= 2 && d > corridor)
                        {
                            float laneDist = GreenWorldLayout.QueryLaneDistance(CurrentMeadowLane, x, z);
                            if (laneDist < 8.5f)
                            {
                                float laneFlatten = SceneryNoise.SmoothStep(2.5f, 8.5f, laneDist);
                                h *= Mathf.Lerp(0.55f, 1.0f, laneFlatten);
                            }
                        }

                        // Carve Swamp winding water channels and marsh pools between raised green islands,
                        // keeping the road corridor flat and tapering off cleanly before the far horizon skirt.
                        if (isSwamp && d > corridor + 1.5f)
                        {
                            float roadSafe = SceneryNoise.SmoothStep(corridor + 1.5f, corridor + 9.0f, d);
                            float farFade = 1f - SceneryNoise.SmoothStep(145f, 205f, d);
                            float wet = GreenWorldLayout.SampleSwampWetness(x, z, seed);
                            float islandMask = 1f - SceneryNoise.SmoothStep(0.24f, 0.50f, wet);
                            float carveMask = SceneryNoise.SmoothStep(0.32f, 0.58f, wet) * roadSafe * farFade;

                            // Lift dry swamp islands cleanly above water while holding channels below water level.
                            float islandBump = (0.48f + 0.52f * SceneryNoise.Value2D(x * 0.025f, z * 0.025f, seed + 389)) * 0.72f;
                            h = h * Mathf.Lerp(0.18f, 0.85f, islandMask) + islandBump * islandMask * roadSafe;
                            if (carveMask > 0.001f)
                                h = Mathf.Lerp(h, -0.88f, carveMask);
                        }

                        // Gently carve shallow pond basins (SunnyMeadow duck ponds / Swamp bayou pools)
                        // and woodland stream channel (Forest), always strictly outside the road corridor.
                        if ((isSunnyMeadow || isSwamp) && CurrentPonds != null && d > corridor + 1.5f)
                        {
                            float roadSafe = SceneryNoise.SmoothStep(corridor + 1.5f, corridor + 8.5f, d);
                            for (int pIdx = 0; pIdx < CurrentPonds.Count; pIdx++)
                            {
                                var pond = CurrentPonds[pIdx];
                                float pf = GreenWorldLayout.SamplePondFactor(pond, x, z, rimFeather: 2.2f, seed: seed + pIdx * 97);
                                if (pf > 0.001f)
                                {
                                    float targetRelY = (pond.Center.y - pond.BedDepth) - flatY;
                                    h = Mathf.Lerp(h, targetRelY, pf * roadSafe);
                                }
                            }
                        }
                        else if (isForest && CurrentStream.Points != null && CurrentStream.Points.Length >= 2 && d > corridor + 1.5f)
                        {
                            float sY;
                            float sd = GreenWorldLayout.QueryStreamDistance(CurrentStream, x, z, out sY);
                            if (sd < CurrentStream.HalfWidth + 3.0f)
                            {
                                float roadSafe = SceneryNoise.SmoothStep(corridor + 1.5f, corridor + 8.0f, d);
                                float sf = 1f - SceneryNoise.SmoothStep(CurrentStream.HalfWidth * 0.35f, CurrentStream.HalfWidth + 1.8f, sd);
                                float targetRelY = (sY - CurrentStream.BedDepth) - flatY;
                                h = Mathf.Lerp(h, targetRelY, sf * roadSafe);
                            }
                        }
                        else if (isDunes && d > corridor)
                        {
                            // Sweeping asymmetric wind-sculpted Sahara erg dunes + carved palm oasis + flat camp hollow!
                            float nearErg = SceneryNoise.SmootherStep(corridor, corridor + 24f, d);
                            float farErg  = SceneryNoise.SmootherStep(corridor + 8f, corridor + 75f, d);
                            float ergBoost = 1f + 0.45f * SceneryNoise.SmoothStep(115f, 265f, d);
                            float sunDummy, ripDummy;
                            float ergWave = BiomeWorldLayout.SampleDuneErg(x, z, biomeSeed, out sunDummy, out ripDummy);
                            h = (ergWave * 3.4f * nearErg) + (ergWave * hillAmp * farErg * ergBoost);

                            float roadSafe = SceneryNoise.SmoothStep(corridor + 1.5f, corridor + 8.5f, d);
                            if (CurrentDunes.HasOasis)
                            {
                                float of = BiomeWorldLayout.SampleBasinFactor(CurrentDunes.Oasis, x, z, rimFeather: 4.5f, seed: biomeSeed + 311);
                                if (of > 0.001f)
                                {
                                    float targetRelY = (CurrentDunes.Oasis.Center.y - CurrentDunes.Oasis.BedDepth) - flatY;
                                    h = Mathf.Lerp(h, targetRelY, of * roadSafe);
                                }
                            }
                            if (CurrentDunes.Camp.Valid)
                            {
                                float dc = Vector2.Distance(new Vector2(x, z), new Vector2(CurrentDunes.Camp.Center.x, CurrentDunes.Camp.Center.z));
                                float campFlat = 1f - SceneryNoise.SmoothStep(CurrentDunes.Camp.Radius * 0.65f, CurrentDunes.Camp.Radius * 1.45f, dc);
                                h *= (1f - campFlat * 0.85f);
                            }
                        }
                        else if (isBeach && d > corridor)
                        {
                            // Smooth tropical coastline sloping cleanly below SeaY right at seaD = 0
                            // (so shallow turquoise bands & surf foam sit cleanly above the seabed),
                            // plus gentle sculpted inland coastal dunes for aerial island richness.
                            float seaD = BiomeWorldLayout.SampleBeachSeaDepthMeters(CurrentBeach, field, x, z, d, wp);
                            float roadSafe = SceneryNoise.SmootherStep(corridor, corridor + 6.0f, d);
                            float inlandSwell = SceneryNoise.Fbm2D(x * 0.015f, z * 0.015f, 2, biomeSeed + 71);
                            float inlandRipple = SceneryNoise.Value2D(x * 0.042f + 9f, z * 0.042f - 6f, biomeSeed + 109);
                            float inlandH = (0.35f + 3.6f * inlandSwell + 0.65f * inlandRipple) * roadSafe;

                            if (seaD > -10.0f)
                            {
                                float targetY;
                                if (seaD <= 0f)
                                {
                                    // Smooth sandy beach slope from flatY (-10 m inland) down to SeaY - 0.08 m at waterline.
                                    float beachT = SceneryNoise.SmootherStep(-10.0f, 0.0f, seaD);
                                    targetY = Mathf.Lerp(flatY + inlandH * 0.45f, CurrentBeach.SeaY - 0.08f, beachT);
                                }
                                else
                                {
                                    // Gentle shallow turquoise shelf sloping from -0.08 m down to -2.40 m offshore.
                                    float shelfT = SceneryNoise.SmoothStep(0.0f, 16.0f, seaD);
                                    targetY = Mathf.Lerp(CurrentBeach.SeaY - 0.08f, CurrentBeach.SeaY - 2.40f, shelfT);
                                }
                                float coastBlend = SceneryNoise.SmoothStep(-10.0f, -2.5f, seaD);
                                h = Mathf.Lerp(inlandH, targetY - flatY, coastBlend * roadSafe);
                            }
                            else
                            {
                                h = inlandH;
                            }
                        }
                        else if (isGlacier && d > corridor)
                        {
                            // Add subtle directional wind-sculpted snow-drift ridges across the pass,
                            // then carve smooth frozen alpine lake basins outside the road corridor.
                            float nearDrift = SceneryNoise.SmootherStep(corridor, corridor + 18f, d);
                            float driftSunDummy, driftLineDummy;
                            float driftH = BiomeWorldLayout.SampleGlacierDrift(x, z, biomeSeed, out driftSunDummy, out driftLineDummy);
                            h += (driftH - 0.35f) * 2.4f * nearDrift;

                            if (CurrentGlacier.FrozenLakes != null && d > corridor + 1.5f)
                            {
                                float roadSafe = SceneryNoise.SmoothStep(corridor + 1.5f, corridor + 8.5f, d);
                                for (int lIdx = 0; lIdx < CurrentGlacier.FrozenLakes.Count; lIdx++)
                                {
                                    var lake = CurrentGlacier.FrozenLakes[lIdx];
                                    float lf = BiomeWorldLayout.SampleBasinFactor(lake, x, z, rimFeather: 3.5f, seed: biomeSeed + 601 + lIdx * 37);
                                    if (lf > 0.001f)
                                    {
                                        float targetRelY = (lake.Center.y - lake.BedDepth) - flatY;
                                        h = Mathf.Lerp(h, targetRelY, lf * roadSafe);
                                    }
                                }
                            }
                        }
                        else if (isVolcano && d > corridor + 1.5f)
                        {
                            float roadSafe = SceneryNoise.SmoothStep(corridor + 1.5f, corridor + 8.5f, d);
                            // Carve sunken glowing lava river channels & magma pool basins!
                            if (CurrentVolcano.MainRiver.Points != null && CurrentVolcano.MainRiver.Points.Length >= 2)
                            {
                                float rY;
                                float rd = BiomeWorldLayout.QueryLavaRiverDistance(CurrentVolcano.MainRiver, x, z, out rY);
                                if (rd < CurrentVolcano.MainRiver.HalfWidth + 4.5f)
                                {
                                    float rf = 1f - SceneryNoise.SmoothStep(CurrentVolcano.MainRiver.HalfWidth * 0.45f, CurrentVolcano.MainRiver.HalfWidth + 3.2f, rd);
                                    float targetRelY = (rY - CurrentVolcano.MainRiver.BedDepth) - flatY;
                                    h = Mathf.Lerp(h, targetRelY, rf * roadSafe);
                                }
                            }
                            if (CurrentVolcano.SecondRiver.Points != null && CurrentVolcano.SecondRiver.Points.Length >= 2)
                            {
                                float rY2;
                                float rd2 = BiomeWorldLayout.QueryLavaRiverDistance(CurrentVolcano.SecondRiver, x, z, out rY2);
                                if (rd2 < CurrentVolcano.SecondRiver.HalfWidth + 4.5f)
                                {
                                    float rf2 = 1f - SceneryNoise.SmoothStep(CurrentVolcano.SecondRiver.HalfWidth * 0.45f, CurrentVolcano.SecondRiver.HalfWidth + 3.2f, rd2);
                                    float targetRelY2 = (rY2 - CurrentVolcano.SecondRiver.BedDepth) - flatY;
                                    h = Mathf.Lerp(h, targetRelY2, rf2 * roadSafe);
                                }
                            }
                            if (CurrentVolcano.LavaPools != null)
                            {
                                for (int vp = 0; vp < CurrentVolcano.LavaPools.Count; vp++)
                                {
                                    var pool = CurrentVolcano.LavaPools[vp];
                                    float pf = BiomeWorldLayout.SampleBasinFactor(pool, x, z, rimFeather: 3.0f, seed: biomeSeed + 501 + vp * 41);
                                    if (pf > 0.001f)
                                    {
                                        float targetRelY = (pool.Center.y - pool.BedDepth) - flatY;
                                        h = Mathf.Lerp(h, targetRelY, pf * roadSafe);
                                    }
                                }
                            }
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

        static float[] BuildAxisCoords(float minTrack, float maxTrack, float fineStep)
        {
            float fineMin = minTrack - FineMargin;
            float fineMax = maxTrack + FineMargin;
            int fineSegs = Mathf.Max(8, Mathf.CeilToInt((fineMax - fineMin) / fineStep));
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

            if (def.Theme == TrackTheme.SunnyMeadow)
            {
                PaintSunnyMeadowColors(xs, zs, dists, hills, normals, halfWidth, invAmp, seed, outColors);
                return;
            }
            if (def.Theme == TrackTheme.Forest)
            {
                PaintForestColors(xs, zs, dists, hills, normals, halfWidth, invAmp, seed, outColors);
                return;
            }
            if (def.Theme == TrackTheme.Farm)
            {
                PaintFarmColors(xs, zs, dists, hills, normals, halfWidth, invAmp, seed, outColors);
                return;
            }
            if (def.Theme == TrackTheme.Swamp)
            {
                PaintSwampColors(xs, zs, dists, hills, normals, halfWidth, invAmp, seed, outColors);
                return;
            }
            if (def.Theme == TrackTheme.Dunes)
            {
                PaintDunesColors(xs, zs, dists, hills, normals, halfWidth, invAmp, BiomeWorldLayout.LayoutSeed(def), outColors);
                return;
            }
            if (def.Theme == TrackTheme.Beach)
            {
                PaintBeachColors(xs, zs, dists, hills, normals, halfWidth, BiomeWorldLayout.LayoutSeed(def), outColors);
                return;
            }
            if (def.Theme == TrackTheme.Glacier)
            {
                PaintGlacierColors(xs, zs, dists, hills, normals, halfWidth, invAmp, BiomeWorldLayout.LayoutSeed(def), outColors);
                return;
            }
            if (def.Theme == TrackTheme.Volcano)
            {
                PaintVolcanoColors(xs, zs, dists, hills, normals, halfWidth, invAmp, BiomeWorldLayout.LayoutSeed(def), outColors);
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

        static void PaintSunnyMeadowColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                           Vector3[] normals, float halfWidth, float invAmp, int seed, Color32[] outColors)
        {
            // Natural rich pastoral greens (rendering around #4E8A2E to #7BAA45, never neon!) with
            // darker cool clover hollows, warm yellow-green sunlit hill crests, subtle paddock shifts,
            // hedgerow shadow strips, sweeping wildflower meadows, winding country lane and dual duck ponds.
            Color meadowBase   = new Color(0.270f, 0.425f, 0.190f);
            Color meadowWarm   = new Color(0.350f, 0.485f, 0.215f);
            Color meadowDark   = new Color(0.180f, 0.310f, 0.145f);
            Color meadowCool   = new Color(0.165f, 0.305f, 0.185f);
            Color sunlitCrest  = new Color(0.450f, 0.550f, 0.240f);
            Color hedgeShadow  = new Color(0.155f, 0.255f, 0.125f);
            Color flowerYellow = new Color(0.765f, 0.665f, 0.230f);
            Color flowerWhite  = new Color(0.805f, 0.805f, 0.680f);
            Color flowerPurple = new Color(0.615f, 0.470f, 0.635f);
            Color flowerRose   = new Color(0.755f, 0.485f, 0.555f);
            Color laneDirt     = new Color(0.625f, 0.535f, 0.380f);
            Color laneVerge    = new Color(0.465f, 0.425f, 0.280f);
            Color vergeEarth   = new Color(0.490f, 0.430f, 0.300f);
            Color wallCrease   = new Color(0.235f, 0.280f, 0.175f);
            Color pondShore    = new Color(0.370f, 0.350f, 0.240f);
            Color pondBed      = new Color(0.130f, 0.240f, 0.215f);

            int nx = xs.Length;
            int nz = zs.Length;
            bool hasLane = CurrentMeadowLane.Points != null && CurrentMeadowLane.Points.Length >= 2;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float patch = SceneryNoise.Fbm2D(x * 0.013f, z * 0.013f, 3, seed + 503);
                    float fine = SceneryNoise.Value2D(x * 0.055f + 7.3f, z * 0.055f - 11.7f, seed + 613);
                    Color col = Color.Lerp(meadowBase, meadowWarm, Mathf.Clamp01(patch * 0.72f + fine * 0.28f));

                    // Subtle per-paddock grass tone variation + darker mossy border strip under field hedgerows.
                    int paddockId;
                    float paddockEdge;
                    GreenWorldLayout.SampleMeadowPaddock(x, z, seed, out paddockId, out paddockEdge);
                    float offRoadPad = SceneryNoise.SmoothStep(halfWidth + 5.5f, halfWidth + 14.0f, d);
                    if (offRoadPad > 0.01f)
                    {
                        int toneKind = paddockId & 3;
                        if (toneKind == 0)
                            col = Color.Lerp(col, meadowCool, 0.24f * offRoadPad);
                        else if (toneKind == 1)
                            col = Color.Lerp(col, meadowWarm, 0.28f * offRoadPad);
                        else if (toneKind == 2)
                            col = Color.Lerp(col, meadowDark, 0.22f * offRoadPad);
                        else
                            col = Color.Lerp(col, sunlitCrest, 0.18f * offRoadPad);

                        // Soft dark mossy band along meadow hedgerow lines so dividing hedges feel rooted.
                        if (paddockEdge < 4.5f)
                        {
                            float hBand = (1f - SceneryNoise.SmoothStep(0.8f, 4.5f, paddockEdge)) * offRoadPad;
                            col = Color.Lerp(col, hedgeShadow, hBand * 0.36f);
                        }
                    }

                    // Darker cool clover pockets for tonal depth across rolling meadows.
                    float darkPatch = SceneryNoise.Fbm2D(x * 0.021f - 19.2f, z * 0.021f + 13.4f, 2, seed + 677);
                    float darkMask = SceneryNoise.SmoothStep(0.50f, 0.76f, darkPatch);
                    col = Color.Lerp(col, (fine > 0.45f ? meadowCool : meadowDark), darkMask * 0.62f);

                    // Warm yellow-green sunlit rolling hilltops.
                    float hNorm = Mathf.Clamp01(hills[idx] * invAmp);
                    float crestMask = SceneryNoise.SmoothStep(0.24f, 0.82f, hNorm);
                    col = Color.Lerp(col, sunlitCrest, crestMask * 0.46f);

                    // Sweeping sunlit wildflower meadows (yellow buttercups, soft daisies, lavender & rose clover).
                    float flZone = GreenWorldLayout.SampleMeadowFlowerPatch(x, z, seed);
                    if (flZone > 0.04f && d > halfWidth + 4.5f)
                    {
                        float flDot = SceneryNoise.Value2D(x * 0.135f, z * 0.135f, seed + 823);
                        float flBroad = flZone * (0.30f + 0.70f * SceneryNoise.SmoothStep(0.46f, 0.86f, flDot));
                        float huePick = SceneryNoise.Hash(ix * 13 + 7, iz * 29 + 3, seed + 881);
                        Color flCol = huePick < 0.42f ? flowerYellow
                            : (huePick < 0.66f ? flowerPurple : (huePick < 0.84f ? flowerRose : flowerWhite));
                        col = Color.Lerp(col, flCol, flBroad * 0.50f);
                    }

                    // Winding dusty-tan country lane meandering across the central meadows.
                    if (hasLane && d > halfWidth + 5.5f)
                    {
                        float laneDist = GreenWorldLayout.QueryLaneDistance(CurrentMeadowLane, x, z);
                        if (laneDist < CurrentMeadowLane.HalfWidth + 4.5f)
                        {
                            float laneRoad = 1f - SceneryNoise.SmoothStep(CurrentMeadowLane.HalfWidth * 0.55f, CurrentMeadowLane.HalfWidth + 1.1f, laneDist);
                            float laneTrim = 1f - SceneryNoise.SmoothStep(CurrentMeadowLane.HalfWidth * 0.85f, CurrentMeadowLane.HalfWidth + 4.2f, laneDist);
                            col = Color.Lerp(col, laneVerge, laneTrim * 0.52f);
                            col = Color.Lerp(col, Color.Lerp(laneVerge, laneDirt, 0.72f + 0.28f * fine), laneRoad * 0.90f);
                        }
                    }

                    // Duck-pond muddy shore rim & dark teal-green pond bed.
                    if (CurrentPonds != null)
                    {
                        for (int p = 0; p < CurrentPonds.Count; p++)
                        {
                            float pf = GreenWorldLayout.SamplePondFactor(CurrentPonds[p], x, z, rimFeather: 4.5f, seed: seed + p * 97);
                            if (pf > 0.01f)
                            {
                                col = Color.Lerp(col, pondShore, SceneryNoise.SmoothStep(0.05f, 0.45f, pf) * 0.75f);
                                col = Color.Lerp(col, pondBed, SceneryNoise.SmoothStep(0.42f, 0.85f, pf) * 0.90f);
                            }
                        }
                    }

                    // Organic warm earthy verge strip along the road + dark mossy crease at the stone wall.
                    float edgeNoise = (fine - 0.5f) * 4.2f;
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 1.8f, halfWidth + 11.5f + edgeNoise, d);
                    col = Color.Lerp(col, vergeEarth, vergeBand * 0.48f);

                    float creaseMask = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.25f)) * 0.62f, 2f));
                    col = Color.Lerp(col, wallCrease, creaseMask * 0.34f);

                    outColors[idx] = col;
                }
            }
        }

        static void PaintForestColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                      Vector3[] normals, float halfWidth, float invAmp, int seed, Color32[] outColors)
        {
            // Dark shaded woodland moss & rich brown leaf/pine-needle litter under continuous forest canopy,
            // with brighter mossy green glades ONLY in actual clearings, slate outcrops and pebbly stream banks.
            Color mossDeep   = new Color(0.105f, 0.215f, 0.095f);
            Color mossCool   = new Color(0.095f, 0.195f, 0.115f);
            Color gladeGreen = new Color(0.235f, 0.385f, 0.155f);
            Color darkHumus  = new Color(0.155f, 0.115f, 0.078f);
            Color leafLitter = new Color(0.255f, 0.180f, 0.108f);
            Color dirtPath   = new Color(0.395f, 0.295f, 0.188f);
            Color slopeSlate = new Color(0.275f, 0.295f, 0.260f);
            Color streamBank = new Color(0.285f, 0.265f, 0.195f);
            Color streamBed  = new Color(0.125f, 0.200f, 0.185f);

            int nx = xs.Length;
            int nz = zs.Length;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float patch = SceneryNoise.Fbm2D(x * 0.016f, z * 0.016f, 3, seed + 503);
                    float fine = SceneryNoise.Value2D(x * 0.068f + 9.1f, z * 0.068f - 6.4f, seed + 613);
                    float clearingMask = GreenWorldLayout.SampleForestClearing(x, z, seed);
                    float underCanopy = 1f - clearingMask;

                    // Base shaded forest moss under trees.
                    Color col = Color.Lerp(mossCool, mossDeep, Mathf.Clamp01(patch * 0.70f + fine * 0.30f));

                    // Heavy dark pine-needle & brown leaf litter floor under continuous tree cover.
                    float litterN = SceneryNoise.Fbm2D(x * 0.025f - 31.4f, z * 0.025f + 22.8f, 3, seed + 739);
                    float litterMask = SceneryNoise.SmoothStep(0.34f, 0.68f, litterN) * (0.45f + 0.55f * underCanopy);
                    col = Color.Lerp(col, Color.Lerp(darkHumus, leafLitter, fine * 0.65f + patch * 0.35f), litterMask * 0.84f);

                    // Sunlit mossy-fern glades strictly inside organic clearings.
                    if (clearingMask > 0.05f)
                        col = Color.Lerp(col, gladeGreen, clearingMask * (0.58f + 0.32f * patch));

                    // Subtle winding forest foot-trails weaving through the humus.
                    float warpX = x * 0.012f + (SceneryNoise.Fbm2D(x * 0.008f, z * 0.008f, 2, seed + 811) - 0.5f) * 2.2f;
                    float warpZ = z * 0.012f + (SceneryNoise.Fbm2D(x * 0.008f + 19.3f, z * 0.008f - 12.7f, 2, seed + 827) - 0.5f) * 2.2f;
                    float trailN = SceneryNoise.Fbm2D(warpX, warpZ, 2, seed + 863);
                    float trailStreak = Mathf.Pow(1f - Mathf.Abs(trailN * 2f - 1f), 6.0f);
                    col = Color.Lerp(col, dirtPath, trailStreak * 0.58f);

                    // Mossy slate-rock outcrops on steeper valley slopes.
                    float slope = 1f - Mathf.Clamp01(normals[idx].y);
                    col = Color.Lerp(col, slopeSlate, SceneryNoise.SmoothStep(0.09f, 0.27f, slope) * 0.56f);

                    // Decorative woodland stream pebbles & bed.
                    if (CurrentStream.Points != null && CurrentStream.Points.Length >= 2)
                    {
                        float sY;
                        float sd = GreenWorldLayout.QueryStreamDistance(CurrentStream, x, z, out sY);
                        if (sd < CurrentStream.HalfWidth + 6.5f)
                        {
                            float bankF = 1f - SceneryNoise.SmoothStep(CurrentStream.HalfWidth * 0.7f, CurrentStream.HalfWidth + 5.5f, sd);
                            float bedF = 1f - SceneryNoise.SmoothStep(CurrentStream.HalfWidth * 0.35f, CurrentStream.HalfWidth * 1.15f, sd);
                            col = Color.Lerp(col, streamBank, bankF * 0.65f);
                            col = Color.Lerp(col, streamBed, bedF * 0.88f);
                        }
                    }

                    // Warm leaf-strewn dirt verge outside the log rail + dark woodland edge crease.
                    float edgeNoise = (fine - 0.5f) * 4.5f;
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 1.8f, halfWidth + 12.0f + edgeNoise, d);
                    col = Color.Lerp(col, Color.Lerp(leafLitter, dirtPath, 0.55f), vergeBand * 0.66f);

                    float creaseMask = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.2f)) * 0.60f, 2f));
                    col = Color.Lerp(col, darkHumus, creaseMask * 0.50f);

                    outColors[idx] = col;
                }
            }
        }

        static void PaintFarmColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                    Vector3[] normals, float halfWidth, float invAmp, int seed, Color32[] outColors)
        {
            // Natural earthy pasture greens (NOT neon!) + patchwork striped crop rows
            // (golden wheat, green vegetable/corn rows, ploughed warm loam, mown hayfields).
            Color pastureBase  = new Color(0.295f, 0.465f, 0.195f);
            Color pastureDark  = new Color(0.220f, 0.380f, 0.160f);
            Color wheatSun     = new Color(0.685f, 0.560f, 0.250f);
            Color wheatFurrow  = new Color(0.505f, 0.395f, 0.175f);
            Color cropLeaf     = new Color(0.265f, 0.460f, 0.180f);
            Color cropSoil     = new Color(0.315f, 0.235f, 0.155f);
            Color loamLight    = new Color(0.405f, 0.295f, 0.190f);
            Color loamDark     = new Color(0.265f, 0.185f, 0.125f);
            Color hayField     = new Color(0.360f, 0.495f, 0.215f);
            Color hayRow       = new Color(0.475f, 0.565f, 0.260f);
            Color farmVerge    = new Color(0.515f, 0.430f, 0.295f);
            Color hedgeCrease  = new Color(0.205f, 0.265f, 0.145f);

            int nx = xs.Length;
            int nz = zs.Length;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float patch = SceneryNoise.Fbm2D(x * 0.014f, z * 0.014f, 3, seed + 503);
                    float fine = SceneryNoise.Value2D(x * 0.060f + 5.7f, z * 0.060f - 8.3f, seed + 613);
                    Color baseGrass = Color.Lerp(pastureDark, pastureBase, Mathf.Clamp01(patch * 0.72f + fine * 0.28f));

                    // Striped agricultural crop parcels outside the immediate road verge.
                    int cropKind;
                    float stripe, fieldMask;
                    GreenWorldLayout.SampleFarmField(x, z, seed, out cropKind, out stripe, out fieldMask);

                    Color cropCol;
                    if (cropKind == 0)      cropCol = Color.Lerp(wheatFurrow, wheatSun, stripe);
                    else if (cropKind == 1) cropCol = Color.Lerp(cropSoil, cropLeaf, stripe);
                    else if (cropKind == 2) cropCol = Color.Lerp(loamDark, loamLight, stripe);
                    else                    cropCol = Color.Lerp(hayField, hayRow, stripe);

                    // Subtle organic modulation so crop rows feel sun-dappled rather than synthetic stripes.
                    float microVar = 0.92f + 0.16f * fine;
                    cropCol = new Color(
                        Mathf.Clamp01(cropCol.r * microVar),
                        Mathf.Clamp01(cropCol.g * microVar),
                        Mathf.Clamp01(cropCol.b * microVar), 1f);

                    float offRoad = SceneryNoise.SmoothStep(halfWidth + 7.5f, halfWidth + 16.5f, d);
                    float gentleSlope = 1f - SceneryNoise.SmoothStep(0.14f, 0.30f, 1f - Mathf.Clamp01(normals[idx].y));
                    Color col = Color.Lerp(baseGrass, cropCol, fieldMask * offRoad * gentleSlope * 0.92f);

                    // Warm country dirt verge along the fences/hedges.
                    float edgeNoise = (fine - 0.5f) * 3.8f;
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 1.8f, halfWidth + 11.0f + edgeNoise, d);
                    col = Color.Lerp(col, farmVerge, vergeBand * 0.56f);

                    float wallCrease = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.25f)) * 0.62f, 2f));
                    col = Color.Lerp(col, hedgeCrease, wallCrease * 0.34f);

                    outColors[idx] = col;
                }
            }
        }

        static void PaintSwampColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                     Vector3[] normals, float halfWidth, float invAmp, int seed, Color32[] outColors)
        {
            // Distinct mossy-green bayou islands surrounded by dark wet peat rims and murky dark water
            // channel/pool beds so from the air the marsh reads as a labyrinth of green islands & dark water.
            Color mossOlive  = new Color(0.225f, 0.355f, 0.155f);
            Color peatMoss   = new Color(0.145f, 0.255f, 0.120f);
            Color sedgeTop   = new Color(0.305f, 0.415f, 0.180f);
            Color wetMud     = new Color(0.145f, 0.125f, 0.088f);
            Color vergeMud   = new Color(0.225f, 0.190f, 0.132f);
            Color algaeRim   = new Color(0.215f, 0.320f, 0.155f);
            Color swampWater = new Color(0.075f, 0.155f, 0.118f);
            Color deepWater  = new Color(0.052f, 0.112f, 0.092f);

            int nx = xs.Length;
            int nz = zs.Length;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float patch = SceneryNoise.Fbm2D(x * 0.017f, z * 0.017f, 3, seed + 503);
                    float fine = SceneryNoise.Value2D(x * 0.068f + 13.1f, z * 0.068f - 9.4f, seed + 613);
                    Color col = Color.Lerp(peatMoss, mossOlive, Mathf.Clamp01(patch * 0.70f + fine * 0.30f));

                    // Lush mossy-sedge crown on dry swamp islands so green islands contrast against dark water.
                    float hNorm = Mathf.Clamp01(hills[idx] * invAmp);
                    col = Color.Lerp(col, sedgeTop, SceneryNoise.SmoothStep(0.14f, 0.62f, hNorm) * 0.56f);

                    // Dark wet bayou peat pockets.
                    float mudN = SceneryNoise.Fbm2D(x * 0.025f - 17.2f, z * 0.025f + 21.8f, 2, seed + 719);
                    col = Color.Lerp(col, wetMud, SceneryNoise.SmoothStep(0.58f, 0.80f, mudN) * 0.55f);

                    // Winding water channels & marsh pool beds aligned 1:1 with the carved water network.
                    float offRoad = SceneryNoise.SmoothStep(halfWidth + 4.5f, halfWidth + 11.5f, d);
                    float wet = GreenWorldLayout.SampleSwampWetness(x, z, seed) * offRoad;
                    if (wet > 0.05f)
                    {
                        float rim = SceneryNoise.SmoothStep(0.14f, 0.38f, wet) * (1f - SceneryNoise.SmoothStep(0.46f, 0.72f, wet));
                        col = Color.Lerp(col, wetMud, rim * 0.68f);
                        col = Color.Lerp(col, algaeRim, rim * fine * 0.42f);
                        col = Color.Lerp(col, Color.Lerp(swampWater, deepWater, fine * 0.5f), SceneryNoise.SmoothStep(0.38f, 0.68f, wet) * 0.94f);
                    }

                    // Dedicated deeper lily-pad pond basins.
                    if (CurrentPonds != null)
                    {
                        for (int p = 0; p < CurrentPonds.Count; p++)
                        {
                            float pf = GreenWorldLayout.SamplePondFactor(CurrentPonds[p], x, z, rimFeather: 4.0f, seed: seed + p * 97);
                            if (pf > 0.01f)
                            {
                                col = Color.Lerp(col, wetMud, SceneryNoise.SmoothStep(0.05f, 0.42f, pf) * 0.74f);
                                col = Color.Lerp(col, deepWater, SceneryNoise.SmoothStep(0.38f, 0.80f, pf) * 0.95f);
                            }
                        }
                    }

                    // Slick muddy ditch verge along the boardwalk rail.
                    float edgeNoise = (fine - 0.5f) * 3.5f;
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 1.8f, halfWidth + 9.0f + edgeNoise, d);
                    col = Color.Lerp(col, vergeMud, vergeBand * 0.64f);

                    float creaseMask = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.2f)) * 0.62f, 2f));
                    col = Color.Lerp(col, wetMud, creaseMask * 0.50f);

                    outColors[idx] = col;
                }
            }
        }

        static void PaintDunesColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                     Vector3[] normals, float halfWidth, float invAmp, int seed, Color32[] outColors)
        {
            // Golden Sahara erg sand (pale sunlit gold + warm amber-ochre shadow slip-faces + crisp ripple bands,
            // lush oasis shore ring — completely distinct from Mesa's terracotta red!).
            Color sandCrest  = new Color(0.985f, 0.905f, 0.635f); // #FBE7A2 bright sunlit dune crest
            Color sandSun    = new Color(0.945f, 0.820f, 0.505f); // #F1D181 sunlit windward gold
            Color sandRipple = new Color(0.865f, 0.715f, 0.415f); // #DDB66A crisp wind-ripple trough
            Color sandShadow = new Color(0.705f, 0.515f, 0.265f); // #B48344 warm shadow slip-face
            Color ochreRock  = new Color(0.755f, 0.610f, 0.375f); // #C19C60 pale ochre outcrop base
            Color oasisGrass = new Color(0.285f, 0.495f, 0.215f); // lush palm oasis greenery!
            Color oasisSilt  = new Color(0.235f, 0.340f, 0.255f);
            Color campSand   = new Color(0.895f, 0.775f, 0.525f);
            Color vergeSand  = new Color(0.925f, 0.825f, 0.565f);
            Color wallCrease = new Color(0.680f, 0.525f, 0.310f);

            int nx = xs.Length;
            int nz = zs.Length;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float sunlitFace, rippleBand;
                    float ergH = BiomeWorldLayout.SampleDuneErg(x, z, seed, out sunlitFace, out rippleBand);
                    float fine = SceneryNoise.Value2D(x * 0.065f + 7.1f, z * 0.065f - 11.3f, seed + 613);

                    // Bake windward sunlit gold vs leeward amber-ochre shadow slip-face + crisp ripple bands!
                    float sunT = Mathf.Clamp01(sunlitFace * 0.5f + 0.5f);
                    Color baseSand = Color.Lerp(sandShadow, sandSun, sunT);
                    Color col = Color.Lerp(sandRipple, baseSand, 0.52f + 0.48f * rippleBand);

                    // Bright golden highlight along wind-swept knife-edge crests!
                    float crestMask = SceneryNoise.SmoothStep(0.54f, 0.94f, ergH) * SceneryNoise.SmoothStep(0.15f, 0.70f, sunT);
                    col = Color.Lerp(col, sandCrest, crestMask * 0.68f);

                    // Pale ochre exposed rock pockets on steeper slopes (never red!).
                    float slope = 1f - Mathf.Clamp01(normals[idx].y);
                    col = Color.Lerp(col, ochreRock, SceneryNoise.SmoothStep(0.14f, 0.32f, slope) * 0.35f);

                    // Lush green oasis rim & damp spring bed.
                    if (CurrentDunes.HasOasis)
                    {
                        float of = BiomeWorldLayout.SampleBasinFactor(CurrentDunes.Oasis, x, z, rimFeather: 11.0f, seed: seed + 311);
                        if (of > 0.01f)
                        {
                            float grassRing = SceneryNoise.SmoothStep(0.06f, 0.48f, of) * (1f - SceneryNoise.SmoothStep(0.62f, 0.88f, of));
                            col = Color.Lerp(col, oasisGrass, grassRing * 0.82f);
                            col = Color.Lerp(col, oasisSilt, SceneryNoise.SmoothStep(0.55f, 0.88f, of) * 0.86f);
                        }
                    }

                    // Warm trampled sand inside the caravan camp hollow.
                    if (CurrentDunes.Camp.Valid)
                    {
                        float dc = Vector2.Distance(new Vector2(x, z), new Vector2(CurrentDunes.Camp.Center.x, CurrentDunes.Camp.Center.z));
                        float campM = 1f - SceneryNoise.SmoothStep(CurrentDunes.Camp.Radius * 0.55f, CurrentDunes.Camp.Radius * 1.15f, dc);
                        col = Color.Lerp(col, campSand, campM * 0.55f);
                    }

                    // Soft wind-blown sand verge along the ochre sandstone walls.
                    float edgeNoise = (fine - 0.5f) * 4.2f;
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 1.8f, halfWidth + 13.5f + edgeNoise, d);
                    col = Color.Lerp(col, vergeSand, vergeBand * 0.58f);

                    float crease = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.3f)) * 0.62f, 2f));
                    col = Color.Lerp(col, wallCrease, crease * 0.28f);

                    outColors[idx] = col;
                }
            }
        }

        static void PaintBeachColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                     Vector3[] normals, float halfWidth, int seed, Color32[] outColors)
        {
            // Warm golden tropical sand (#E9CF98 to #D9B77A), richer wet shoreline sand (#C9A26A),
            // lush coastal dune-grass islands in the interior, and glowing shallow turquoise seabed!
            Color goldenSandLit = new Color(0.914f, 0.812f, 0.596f); // #E9CF98 sunlit warm golden sand
            Color goldenSandMid = new Color(0.851f, 0.718f, 0.478f); // #D9B77A rich warm golden sand
            Color goldenRipple  = new Color(0.792f, 0.635f, 0.396f); // #CAA265 wind-ripple sand hollow
            Color wetShoreSand  = new Color(0.745f, 0.584f, 0.365f); // #BE955D wet darker sand near water (~#C9A26A lit)
            Color shallowBed    = new Color(0.320f, 0.845f, 0.835f); // #52D7D5 bright lighter turquoise shelf bed
            Color deepSeaBed    = new Color(0.065f, 0.455f, 0.620f); // #11749E deeper sea bed
            Color duneGrassLit  = new Color(0.515f, 0.620f, 0.315f); // sunlit coastal dune-grass patch
            Color duneGrassDeep = new Color(0.345f, 0.485f, 0.245f); // rich palm-grove undergrowth green
            Color vergeSand     = new Color(0.875f, 0.753f, 0.518f); // #DFC084 warm golden verge sand
            Color fenceCrease   = new Color(0.700f, 0.560f, 0.355f);

            int nx = xs.Length;
            int nz = zs.Length;
            var field = CurrentField;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float patch = SceneryNoise.Fbm2D(x * 0.017f, z * 0.017f, 3, seed + 503);
                    float fine = SceneryNoise.Value2D(x * 0.068f + 9.2f, z * 0.068f - 6.1f, seed + 613);
                    float ripWave = 0.5f + 0.5f * Mathf.Sin((x * 0.14f + z * 0.09f) + patch * 4.5f);

                    // Base warm golden sand (#E9CF98 <-> #D9B77A) with gentle wind-ripple depth.
                    Color col = Color.Lerp(goldenSandMid, goldenSandLit, Mathf.Clamp01(patch * 0.68f + fine * 0.32f));
                    col = Color.Lerp(goldenRipple, col, 0.70f + 0.30f * ripWave);

                    float seaD = -40f;
                    if (field != null && CurrentBeach.Centers != null)
                    {
                        float td, ty;
                        int nearWp;
                        field.QueryTrack(x, z, out td, out ty, out nearWp);
                        seaD = BiomeWorldLayout.SampleBeachSeaDepthMeters(CurrentBeach, field, x, z, td, nearWp);
                    }

                    // Lush grassy coastal dune islands across the dry interior (breaks up sand from the air!).
                    if (seaD < -4.5f && d > halfWidth + 6.5f)
                    {
                        float grassNoise = SceneryNoise.Fbm2D(x * 0.019f + 17.3f, z * 0.019f - 13.7f, 3, seed + 709);
                        float grassMask = SceneryNoise.SmoothStep(0.45f, 0.72f, grassNoise)
                                        * SceneryNoise.SmoothStep(-4.5f, -12.5f, seaD)
                                        * SceneryNoise.SmoothStep(halfWidth + 6.5f, halfWidth + 16.0f, d);
                        Color gCol = Color.Lerp(duneGrassLit, duneGrassDeep, SceneryNoise.SmoothStep(0.58f, 0.84f, grassNoise));
                        col = Color.Lerp(col, gCol, grassMask * 0.72f);
                    }

                    // Distinct darker wet sand tidal band hugging both the ocean coast & infield turquoise lagoon!
                    if (seaD > -8.5f)
                    {
                        float wetBand = SceneryNoise.SmoothStep(-8.2f, -1.0f, seaD) * (1f - SceneryNoise.SmoothStep(0.6f, 4.0f, seaD));
                        col = Color.Lerp(col, wetShoreSand, wetBand * 0.84f);
                        float subT = SceneryNoise.SmoothStep(-0.3f, 3.2f, seaD);
                        float deepT = SceneryNoise.SmoothStep(8.0f, 30.0f, seaD);
                        col = Color.Lerp(col, Color.Lerp(shallowBed, deepSeaBed, deepT), subT * 0.94f);
                    }

                    // Warm golden sand verge along the beach fences + subtle contact shadow line.
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 1.5f, halfWidth + 9.5f, d);
                    col = Color.Lerp(col, vergeSand, vergeBand * 0.56f);

                    float crease = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.2f)) * 0.65f, 2f));
                    col = Color.Lerp(col, fenceCrease, crease * 0.28f);

                    outColors[idx] = col;
                }
            }
        }

        static void PaintGlacierColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                       Vector3[] normals, float halfWidth, float invAmp, int seed, Color32[] outColors)
        {
            // Shaded alpine snow: near-white on sunlit tops (#F2F6FA), soft powder-blue in shadow
            // and hollows (#BFD3E6), plus crisp directional wind ridges & sastrugi drift lines!
            Color snowSunTop   = new Color(0.949f, 0.965f, 0.980f); // #F2F6FA crisp sunlit snow top
            Color snowMidCool  = new Color(0.855f, 0.906f, 0.953f); // #DAE7F3 clean shaded mid snow
            Color snowHollowBl = new Color(0.749f, 0.827f, 0.902f); // #BFD3E6 soft blue shadow & hollow
            Color snowDeepShd  = new Color(0.635f, 0.755f, 0.880f); // #A2C1E0 deeper blue wind-drift trough
            Color iceGlint     = new Color(0.395f, 0.745f, 0.925f); // #65BEEC crisp blue glacial ice shelf
            Color alpineSlate  = new Color(0.245f, 0.315f, 0.420f); // #3F506B rocky grey-blue granite
            Color lakeIceBed   = new Color(0.340f, 0.695f, 0.895f); // #57B1E4 frozen alpine lake bed
            Color vergeSnow    = new Color(0.890f, 0.930f, 0.968f);
            Color fenceShadow  = new Color(0.660f, 0.775f, 0.895f);

            // Key sun direction matching Glacier WorldLook (SunPitch 30, SunYaw 48).
            Vector3 sunDir = new Vector3(0.64f, 0.50f, 0.58f).normalized;

            int nx = xs.Length;
            int nz = zs.Length;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float driftSun, driftLine;
                    float driftH = BiomeWorldLayout.SampleGlacierDrift(x, z, seed, out driftSun, out driftLine);
                    float broadHollow = SceneryNoise.Fbm2D(x * 0.012f, z * 0.012f, 3, seed + 503);
                    float fine = SceneryNoise.Value2D(x * 0.068f + 11f, z * 0.068f - 8f, seed + 613);

                    // Slope-based sunlit near-white (#F2F6FA) vs soft blue shadow & hollows (#BFD3E6)!
                    float sunFace = Mathf.Clamp01(Vector3.Dot(normals[idx], sunDir) * 0.95f + 0.22f);
                    float driftFace = driftSun * 0.5f + 0.5f;
                    float shadeMix = Mathf.Clamp01(sunFace * 0.58f + driftFace * 0.42f);

                    Color col = Color.Lerp(snowHollowBl, snowSunTop, SceneryNoise.SmoothStep(0.22f, 0.84f, shadeMix));

                    // Soft blue pockets in terrain hollows & wind-scoured snow troughs.
                    float hNorm = Mathf.Clamp01(hills[idx] * invAmp);
                    float hollowMask = (1f - SceneryNoise.SmoothStep(0.04f, 0.42f, hNorm)) * (1f - broadHollow * 0.45f);
                    col = Color.Lerp(col, snowHollowBl, hollowMask * 0.55f);

                    // Crisp directional wind ridges & sastrugi drift lines across both flats and slopes!
                    float offRoad = SceneryNoise.SmoothStep(halfWidth + 3.5f, halfWidth + 12.5f, d);
                    float troughMask = (1f - driftLine) * (0.45f + 0.55f * (1f - driftH));
                    col = Color.Lerp(col, snowDeepShd, troughMask * offRoad * 0.46f);
                    float ridgeCrest = SceneryNoise.SmoothStep(0.58f, 0.94f, driftH) * SceneryNoise.SmoothStep(0.42f, 0.85f, driftLine);
                    col = Color.Lerp(col, snowSunTop, ridgeCrest * offRoad * 0.65f);

                    // Sunlit hilltop crests stay bright #F2F6FA.
                    col = Color.Lerp(col, snowSunTop, SceneryNoise.SmoothStep(0.48f, 0.90f, hNorm) * 0.42f);
                    col = Color.Lerp(col, snowMidCool, (1f - fine) * 0.14f);

                    // Blue ice veins & exposed grey-blue alpine rock on steep valley slopes.
                    float slope = 1f - Mathf.Clamp01(normals[idx].y);
                    float icePatch = SceneryNoise.SmoothStep(0.48f, 0.76f, SceneryNoise.Fbm2D(x * 0.022f - 19f, z * 0.022f + 23f, 2, seed + 709));
                    col = Color.Lerp(col, iceGlint, SceneryNoise.SmoothStep(0.07f, 0.22f, slope) * icePatch * 0.68f);
                    col = Color.Lerp(col, alpineSlate, SceneryNoise.SmoothStep(0.16f, 0.34f, slope) * 0.80f);

                    // Frozen alpine lake beds.
                    if (CurrentGlacier.FrozenLakes != null)
                    {
                        for (int lIdx = 0; lIdx < CurrentGlacier.FrozenLakes.Count; lIdx++)
                        {
                            float lf = BiomeWorldLayout.SampleBasinFactor(CurrentGlacier.FrozenLakes[lIdx], x, z, rimFeather: 4.5f, seed: seed + 601 + lIdx * 37);
                            if (lf > 0.01f)
                                col = Color.Lerp(col, lakeIceBed, SceneryNoise.SmoothStep(0.25f, 0.78f, lf) * 0.92f);
                        }
                    }

                    // Shaded snow verge + soft blue shadow crease tucked beside the wooden ski fence!
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 1.5f, halfWidth + 10.5f + (fine - 0.5f) * 3f, d);
                    col = Color.Lerp(col, vergeSnow, vergeBand * 0.44f);

                    float crease = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.25f)) * 0.65f, 2f));
                    col = Color.Lerp(col, fenceShadow, crease * 0.48f);

                    outColors[idx] = col;
                }
            }
        }

        static void PaintVolcanoColors(float[] xs, float[] zs, float[] dists, float[] hills,
                                       Vector3[] normals, float halfWidth, float invAmp, int seed, Color32[] outColors)
        {
            // High-contrast volcanic basalt & ash flats, lighter volcanic ash verge so dark obsidian
            // verge rocks pop sharply, glowing-ember scorched lava banks, and vibrant outer jungle patches!
            Color basaltDark   = new Color(0.095f, 0.095f, 0.120f); // #18181F deep dark volcanic basalt
            Color basaltMid    = new Color(0.165f, 0.162f, 0.195f); // #2A2932 readable dark volcanic rock
            Color ashHighlight = new Color(0.285f, 0.270f, 0.295f); // #49454B lighter ash ridge contrast
            Color emberScorch  = new Color(0.595f, 0.225f, 0.085f); // #983916 warm ember bank glow
            Color lavaHotEdge  = new Color(0.895f, 0.335f, 0.075f); // #E45513 molten shore glow
            Color jungleLoam   = new Color(0.145f, 0.345f, 0.135f); // #255822 lush volcanic island jungle soil!
            Color jungleMoss   = new Color(0.245f, 0.475f, 0.165f); // #3F792A sunlit fern-floor green!
            Color vergeAsh     = new Color(0.255f, 0.238f, 0.258f); // lighter dusty volcanic ash verge for near-field contrast!
            Color wallCrease   = new Color(0.075f, 0.070f, 0.092f);

            int nx = xs.Length;
            int nz = zs.Length;

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zs[iz];
                int row = iz * nx;
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = xs[ix];
                    int idx = row + ix;
                    float d = dists[idx];

                    float patch = SceneryNoise.Fbm2D(x * 0.017f, z * 0.017f, 3, seed + 503);
                    float fine = SceneryNoise.Value2D(x * 0.068f + 13f, z * 0.068f - 9f, seed + 613);
                    Color col = Color.Lerp(basaltDark, basaltMid, Mathf.Clamp01(patch * 0.68f + fine * 0.32f));

                    // Cool ash sheen along ridges so volcanic relief stays super readable from the air.
                    float hNorm = Mathf.Clamp01(hills[idx] * invAmp);
                    float slope = 1f - Mathf.Clamp01(normals[idx].y);
                    col = Color.Lerp(col, ashHighlight, Mathf.Clamp01(SceneryNoise.SmoothStep(0.32f, 0.85f, hNorm) * 0.54f + SceneryNoise.SmoothStep(0.13f, 0.32f, slope) * 0.42f));

                    // Lush vibrant tropical island jungle floor patches at the outer edges!
                    float jf = BiomeWorldLayout.SampleJunglePatchFactor(CurrentVolcano.JunglePatches, x, z, seed);
                    if (jf > 0.02f)
                    {
                        Color jCol = Color.Lerp(jungleLoam, jungleMoss, Mathf.Clamp01(patch * 0.6f + fine * 0.4f));
                        col = Color.Lerp(col, jCol, jf * 0.90f);
                    }

                    // Warm glowing-ember scorched margins hugging both lava rivers & all magma pools!
                    float lavaHeat = 0f;
                    if (CurrentVolcano.MainRiver.Points != null && CurrentVolcano.MainRiver.Points.Length >= 2)
                    {
                        float rY;
                        float rd = BiomeWorldLayout.QueryLavaRiverDistance(CurrentVolcano.MainRiver, x, z, out rY);
                        if (rd < CurrentVolcano.MainRiver.HalfWidth + 8.5f)
                            lavaHeat = Mathf.Max(lavaHeat, 1f - SceneryNoise.SmoothStep(CurrentVolcano.MainRiver.HalfWidth * 0.6f, CurrentVolcano.MainRiver.HalfWidth + 7.5f, rd));
                    }
                    if (CurrentVolcano.SecondRiver.Points != null && CurrentVolcano.SecondRiver.Points.Length >= 2)
                    {
                        float rY2;
                        float rd2 = BiomeWorldLayout.QueryLavaRiverDistance(CurrentVolcano.SecondRiver, x, z, out rY2);
                        if (rd2 < CurrentVolcano.SecondRiver.HalfWidth + 8.5f)
                            lavaHeat = Mathf.Max(lavaHeat, 1f - SceneryNoise.SmoothStep(CurrentVolcano.SecondRiver.HalfWidth * 0.6f, CurrentVolcano.SecondRiver.HalfWidth + 7.5f, rd2));
                    }
                    if (CurrentVolcano.LavaPools != null)
                    {
                        for (int vp = 0; vp < CurrentVolcano.LavaPools.Count; vp++)
                        {
                            float pf = BiomeWorldLayout.SampleBasinFactor(CurrentVolcano.LavaPools[vp], x, z, rimFeather: 7.5f, seed: seed + 501 + vp * 41);
                            if (pf > lavaHeat) lavaHeat = pf;
                        }
                    }
                    if (lavaHeat > 0.02f)
                    {
                        Color heatCol = Color.Lerp(emberScorch, lavaHotEdge, SceneryNoise.SmoothStep(0.35f, 0.85f, lavaHeat));
                        col = Color.Lerp(col, heatCol, SceneryNoise.SmoothStep(0.04f, 0.72f, lavaHeat) * 0.90f);
                    }

                    // Lighter crushed volcanic ash shoulder outside the basalt walls so dark obsidian rocks pop!
                    float vergeBand = 1f - SceneryNoise.SmoothStep(halfWidth + 2.0f, halfWidth + 14.0f, d);
                    col = Color.Lerp(col, vergeAsh, vergeBand * (0.48f + 0.16f * fine));

                    float wallC = Mathf.Exp(-Mathf.Pow((d - (halfWidth + 2.25f)) * 0.62f, 2f));
                    col = Color.Lerp(col, wallCrease, wallC * 0.45f);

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
                case TrackTheme.Forest: return 17.5f;
                case TrackTheme.SunnyMeadow: return 14.5f;
                case TrackTheme.Farm: return 9.5f;
                case TrackTheme.Beach: return 8f;
                case TrackTheme.Swamp: return 5.5f;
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
                case TrackTheme.Forest: return 0.25f;
                case TrackTheme.SunnyMeadow: return 0.06f;
                case TrackTheme.Farm: return 0.08f;
                case TrackTheme.Swamp: return 0.06f;
                default: return 0.15f;
            }
        }
    }
}
