using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Stylized world decorators for DUNES (<see cref="TrackTheme.Dunes"/>) and BEACH
    /// (<see cref="TrackTheme.Beach"/>). Built to match the approved quality bar:
    /// restyled visual-only walls (physics untouched), dense varied verge, clustered midground
    /// landmarks, 4x4 spatial-chunk background layer, horizon ring, solid colliders on all
    /// PhysicsAudit names, one shared SceneryLit material (+ glossy Solid water), static batching.
    /// Never touches <see cref="UnityEngine.Random"/>. Classic tier is untouched.
    /// </summary>
    public static class DunesBeachDecorator
    {
        static Material _realOasisWaterMat;
        static Material _realBeachSeaMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _realOasisWaterMat = null;
            _realBeachSeaMat = null;
        }

        static Material CreateWaterFromTemplate(string name, Color fallbackColor)
        {
            Material template = Resources.Load<Material>("CRMats/CR_Water");
            if (template != null)
                return new Material(template) { name = name, enableInstancing = true };

            Shader sh = Shader.Find("CartoonRacer/Water");
            if (sh != null)
                return new Material(sh) { name = name, enableInstancing = true };

            return MatFactory.Solid(fallbackColor, 0.88f, 0.06f);
        }

        static Material GetRealOasisWaterMaterial()
        {
            if (_realOasisWaterMat != null) return _realOasisWaterMat;
            Material m = CreateWaterFromTemplate("CR_Water_DunesOasis", new Color(0.10f, 0.56f, 0.58f));
            if (m.HasProperty("_ShallowColor")) m.SetColor("_ShallowColor", new Color(0.20f, 0.54f, 0.46f));
            if (m.HasProperty("_DeepColor")) m.SetColor("_DeepColor", new Color(0.06f, 0.27f, 0.29f));
            if (m.HasProperty("_SkyTintColor")) m.SetColor("_SkyTintColor", new Color(0.82f, 0.85f, 0.86f));
            if (m.HasProperty("_FoamColor")) m.SetColor("_FoamColor", new Color(0.86f, 0.83f, 0.74f));
            if (m.HasProperty("_SunGlintColor")) m.SetColor("_SunGlintColor", new Color(1.00f, 0.91f, 0.68f));
            if (m.HasProperty("_WaveAmp")) m.SetFloat("_WaveAmp", 0f);
            if (m.HasProperty("_RealWater")) m.SetFloat("_RealWater", WaterSkyDecorator.RealRipples);
            if (m.HasProperty("_RippleScale")) m.SetFloat("_RippleScale", 0.068f);
            if (m.HasProperty("_RippleStrength")) m.SetFloat("_RippleStrength", 0.22f);
            if (m.HasProperty("_BankMirror")) m.SetColor("_BankMirror", new Color(0.64f, 0.52f, 0.34f, 0.15f));
            if (m.HasProperty("_RippleSpeedA")) m.SetVector("_RippleSpeedA", new Vector4(0.018f, 0.010f, 0f, 0f));
            if (m.HasProperty("_RippleSpeedB")) m.SetVector("_RippleSpeedB", new Vector4(-0.014f, 0.016f, 0f, 0f));
            if (m.HasProperty("_FresnelPower")) m.SetFloat("_FresnelPower", 3.8f);
            if (m.HasProperty("_FresnelStrength")) m.SetFloat("_FresnelStrength", 0.80f);
            if (m.HasProperty("_GlintPower")) m.SetFloat("_GlintPower", 68f);
            if (m.HasProperty("_GlintIntensity")) m.SetFloat("_GlintIntensity", 0.92f);
            if (m.HasProperty("_FoamScale")) m.SetFloat("_FoamScale", 0.18f);
            if (m.HasProperty("_FoamSpeed")) m.SetFloat("_FoamSpeed", 0.18f);
            if (m.HasProperty("_FoamStrength")) m.SetFloat("_FoamStrength", 0.24f);
            _realOasisWaterMat = m;
            return _realOasisWaterMat;
        }

        static Material GetRealBeachSeaMaterial()
        {
            if (_realBeachSeaMat != null) return _realBeachSeaMat;
            Material m = CreateWaterFromTemplate("CR_Water_PalmCoveSea", new Color(0.06f, 0.54f, 0.72f));
            if (m.HasProperty("_ShallowColor")) m.SetColor("_ShallowColor", new Color(0.14f, 0.66f, 0.64f));
            if (m.HasProperty("_DeepColor")) m.SetColor("_DeepColor", new Color(0.04f, 0.22f, 0.42f));
            if (m.HasProperty("_SkyTintColor")) m.SetColor("_SkyTintColor", new Color(0.72f, 0.82f, 0.90f));
            if (m.HasProperty("_FoamColor")) m.SetColor("_FoamColor", new Color(0.93f, 0.95f, 0.96f));
            if (m.HasProperty("_SunGlintColor")) m.SetColor("_SunGlintColor", new Color(1.00f, 0.96f, 0.82f));
            if (m.HasProperty("_WaveAmp")) m.SetFloat("_WaveAmp", 0f);
            if (m.HasProperty("_RealWater")) m.SetFloat("_RealWater", WaterSkyDecorator.RealRipples);
            if (m.HasProperty("_RippleScale")) m.SetFloat("_RippleScale", 0.072f);
            if (m.HasProperty("_RippleStrength")) m.SetFloat("_RippleStrength", 0.42f);
            if (m.HasProperty("_RippleSpeedA")) m.SetVector("_RippleSpeedA", new Vector4(0.036f, 0.022f, 0f, 0f));
            if (m.HasProperty("_RippleSpeedB")) m.SetVector("_RippleSpeedB", new Vector4(-0.028f, 0.032f, 0f, 0f));
            if (m.HasProperty("_FresnelPower")) m.SetFloat("_FresnelPower", 3.6f);
            if (m.HasProperty("_FresnelStrength")) m.SetFloat("_FresnelStrength", 0.58f);
            if (m.HasProperty("_GlintPower")) m.SetFloat("_GlintPower", 92f);
            if (m.HasProperty("_GlintIntensity")) m.SetFloat("_GlintIntensity", 1.15f);
            if (m.HasProperty("_FoamScale")) m.SetFloat("_FoamScale", 0.20f);
            if (m.HasProperty("_FoamSpeed")) m.SetFloat("_FoamSpeed", 0.34f);
            if (m.HasProperty("_FoamStrength")) m.SetFloat("_FoamStrength", 1.05f);
            _realBeachSeaMat = m;
            return _realBeachSeaMat;
        }
        // =====================================================================================
        //  1. DUNES (Sun Dunes) — Golden Sculpted Erg, Palm Oasis, Caravan Camp, Ancient Ruins
        // =====================================================================================

        public static void DecorateDunes(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = BiomeWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentDunes.HasOasis || TrackTerrain.CurrentDunes.Camp.Valid)
                ? TrackTerrain.CurrentDunes
                : BiomeWorldLayout.ComputeDunesLayout(field, centers, rights, seed);

            bool real = SceneryMeshBuilder.BakeSurfaces;
            if (real)
                Shader.SetGlobalVector("_CRWave0", Vector4.zero);

            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            Material waterMat   = real ? GetRealOasisWaterMaterial() : MatFactory.Solid(new Color(0.10f, 0.56f, 0.58f), 0.88f, 0.06f);

            var shadowRoot = new GameObject("Dunes_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Dunes_Detail").transform;
            detailRoot.SetParent(root, false);
            var waterRoot  = new GameObject("Dunes_Water").transform;
            waterRoot.SetParent(root, false);

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled visual-only low ochre stone-and-sand walls with golden sand drifts spilling over!
            BuildDunesWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Palm Oasis with spring water pool, lush leaning palms, reeds & wet ochre boulders.
            if (layout.HasOasis)
                BuildDunesOasis(shadowRoot, detailRoot, waterRoot, layout.Oasis, field, placed, sceneryMat, waterMat, seed + 101);

            // 3. Camel-Free Caravan Camp (striped tents, woven rugs, clay pots, cold campfire ring; no figures/flags).
            if (layout.Camp.Valid)
                BuildCaravanCamp(shadowRoot, detailRoot, layout.Camp, field, placed, sceneryMat, seed + 211);

            // 4. Half-buried ancient fluted columns & ruined mud-brick walls (strictly secular).
            BuildAncientRuins(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 307);

            // 5. Sculpted golden sand dunes & pale ochre desert outcrops across infield & midground.
            BuildDunesMidground(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 409);

            // 6. Dense varied desert verge (0-15 m outside track walls): ochre rocks, dry shrubs, grass, tumbleweeds.
            BuildDunesVerge(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 521);

            // 6B. Real-look mud-brick desert village, extra ruin arches & sparse upright dry grey-green grass (no orange rugs).
            if (real)
            {
                BuildDunesRealDetails(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 9013);
                RealPlants.Scatter(root, def, centers, rights, 2.8f, 11.5f,
                    new[] { RealPlants.CardLongGrass }, 0.11f, new Color(0.62f, 0.70f, 0.56f),
                    pos => IsInsideDunesExclusion(layout, pos.x, pos.z, 1.0f) ? float.NaN : (TrackTerrain.SampleHeight(pos.x, pos.z) - 0.04f));
            }

            // 7. Background 4x4 chunk-baked sea of golden wind-swept dunes & distant ochre crags for aerial richness.
            BuildDunesBackground(shadowRoot, detailRoot, field, layout, half, sceneryMat, seed + 613);

            // 8. Distant sweeping desert dune horizon ring.
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
        }

        static void BuildDunesWalls(Transform root, Transform parent, TrackDefinition def,
                                    List<Vector3> centers, List<Vector3> rights, Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            float wallH = Mathf.Max(1.05f, Mathf.Min(1.55f, def.WallHeight));

            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -half);
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,  half);

            var b = new SceneryMeshBuilder();
            bool real = SceneryMeshBuilder.BakeSurfaces;

            // Pale golden ochre sandstone masonry (distinct from Mesa's terracotta red!).
            Color stoneLight  = real ? new Color(0.80f, 0.69f, 0.49f) : new Color(0.85f, 0.73f, 0.50f);
            Color stoneMid    = real ? new Color(0.71f, 0.58f, 0.39f) : new Color(0.75f, 0.61f, 0.39f);
            Color stoneDark   = real ? new Color(0.49f, 0.38f, 0.24f) : new Color(0.56f, 0.43f, 0.26f);
            Color stoneCap    = real ? new Color(0.86f, 0.76f, 0.56f) : new Color(0.90f, 0.79f, 0.56f);

            Color driftCrest  = real ? new Color(0.90f, 0.80f, 0.56f) : new Color(0.98f, 0.88f, 0.58f);
            Color driftSun    = real ? new Color(0.84f, 0.72f, 0.48f) : new Color(0.93f, 0.79f, 0.48f);
            Color driftShadow = real ? new Color(0.68f, 0.54f, 0.34f) : new Color(0.74f, 0.56f, 0.30f);

            int n = centers.Count;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

                if (real)
                {
                    // Seamless mitered overlapping sandstone wall (ends turned to neighbour bisectors,
                    // outer bend corners extended by halfW * tan(halfBend) + 3 cm, zero top notches;
                    // only deliberate worn sand-breached low dips where sand spills across).
                    Vector3[] miterOuts;
                    BiomePlaceUtil.ComputeWallMiters(line, centers, rights, sideSign, out miterOuts);

                    var wallPts = new Vector3[n];
                    var topH    = new float[n];
                    var driftW  = new float[n];
                    for (int k = 0; k < n; k++)
                    {
                        wallPts[k] = line[k] + miterOuts[k] * 0.44f;
                        float dw = Mathf.Sin(k * 0.31f + side * 2.4f) + 0.45f * Mathf.Cos(k * 0.17f - side * 1.1f);
                        driftW[k] = dw;
                        // Smoothly undulating coping height + occasional deliberate sand-buried low breach dip.
                        float baseWave = 0.94f + 0.07f * Mathf.Sin(k * 0.19f + side * 1.7f) + 0.04f * Mathf.Cos(k * 0.41f - side);
                        float breachDip = SceneryNoise.SmoothStep(0.95f, 1.38f, dw) * 0.34f;
                        topH[k] = wallH * Mathf.Max(0.58f, baseWave - breachDip);
                    }

                    for (int i = 0; i < n; i++)
                    {
                        int iNext = (i + 1) % n;
                        Vector3 p0 = line[i];
                        Vector3 p1 = line[iNext];
                        if ((p1 - p0).sqrMagnitude < 0.06f) continue;

                        Color faceCol = (i % 3 == 0) ? stoneLight : stoneMid;
                        b.Surface = (i % 4 == 0) ? RealLook.StoneBlock : RealLook.Sandstone;
                        b.SurfaceTint = 0.52f;
                        b.SurfaceTurn = false;
                        b.SurfaceShade = 0.12f;

                        // Subtle alternating 4 mm thickness & 2 mm top offset avoid z-fighting on the 3 cm overlap.
                        float altW = ((i & 1) == 0) ? 0.004f : -0.004f;
                        float altY = ((i & 1) == 0) ? 0.002f : -0.002f;
                        float hwBot = 0.42f + altW;
                        float hwTop = hwBot * 0.91f;

                        BiomePlaceUtil.AddMiteredWallBlock(b,
                            wallPts[i], wallPts[iNext],
                            p0.y - 0.24f, p0.y + topH[i] + altY,
                            p1.y - 0.24f, p1.y + topH[iNext] + altY,
                            miterOuts[i], miterOuts[iNext],
                            hwBot, hwTop, extraOverlap: 0.03f,
                            extendStart: true, extendEnd: true,
                            faceCol, stoneCap, stoneDark,
                            capStart: false, capEnd: false);

                        // Sculpted golden sand drifts banking smoothly against mitered wall bends!
                        float dwMid = 0.5f * (driftW[i] + driftW[iNext]);
                        if (dwMid > 0.22f)
                        {
                            float s0 = Mathf.Clamp01((driftW[i] - 0.16f) / 1.15f);
                            float s1 = Mathf.Clamp01((driftW[iNext] - 0.16f) / 1.15f);
                            float spill0 = topH[i] + 0.08f + s0 * 0.22f;
                            float spill1 = topH[iNext] + 0.08f + s1 * 0.22f;
                            float out0 = 1.55f + s0 * 2.65f;
                            float out1 = 1.55f + s1 * 2.65f;

                            Vector3 in0  = p0 + miterOuts[i]     * 0.08f + Vector3.up * (topH[i]     * (0.74f - s0 * 0.28f));
                            Vector3 in1  = p1 + miterOuts[iNext] * 0.08f + Vector3.up * (topH[iNext] * (0.74f - s1 * 0.28f));
                            Vector3 top0 = p0 + miterOuts[i]     * 0.48f + Vector3.up * spill0;
                            Vector3 top1 = p1 + miterOuts[iNext] * 0.48f + Vector3.up * spill1;
                            Vector3 toe0 = p0 + miterOuts[i]     * out0  - Vector3.up * 0.32f;
                            Vector3 toe1 = p1 + miterOuts[iNext] * out1  - Vector3.up * 0.32f;

                            b.Surface = RealLook.DuneSand;
                            b.SurfaceTint = 0.64f;
                            b.SurfaceShade = 0.06f;
                            AddUpwardWallQuad(b, in0, in1, top1, top0, driftShadow, driftShadow, driftCrest, driftCrest);
                            AddUpwardWallQuad(b, top0, top1, toe1, toe0, driftCrest, driftCrest, driftSun, driftSun);
                        }
                    }
                    continue;
                }

                // Measure total perimeter & step in ~3.0 m low ochre stone block courses (1.3 / Light look).
                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = seg.magnitude;
                    if (segLen < 0.25f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z).normalized;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir((p0 + p1) * 0.5f, (centers[i] + centers[iNext]) * 0.5f,
                        (rights[i] + rights[iNext]) * 0.5f, sideSign);

                    // Place wall slightly outside track edge (+0.42 m outward) so inner wall face aligns cleanly with collider.
                    Vector3 a = p0 + outDir * 0.44f;
                    Vector3 e = p1 + outDir * 0.44f;
                    Vector3 mid = (a + e) * 0.5f;

                    // Slight rhythmic block height variation so it feels like ancient desert sandstone masonry.
                    float hVar = 0.88f + 0.22f * SceneryNoise.Hash(i, seed + side * 97, 5);
                    float blockH = wallH * hVar;
                    Color faceCol = (i % 3 == 0) ? stoneLight : stoneMid;

                    // Main lower ochre stone wall block.
                    b.AddStoneBlock(
                        new Vector3(mid.x, mid.y - 0.18f, mid.z),
                        fwd, 0.42f, blockH + 0.18f, segLen * 0.5f + 0.08f, 0.88f,
                        faceCol, stoneCap, stoneDark);

                    // Sculpted golden sand drifts banking against the outer wall & spilling smoothly over the top coping!
                    float driftWave = Mathf.Sin(i * 0.31f + side * 2.4f) + 0.45f * Mathf.Cos(i * 0.17f - side * 1.1f);
                    if (driftWave > 0.22f)
                    {
                        float strength = Mathf.Clamp01((driftWave - 0.22f) / 1.15f);
                        float spillY = blockH + 0.10f + strength * 0.22f;
                        float outReach = 1.65f + strength * 2.65f;

                        // Keep inner lip safely behind the track asphalt (+0.08 m outward from collider edge).
                        Vector3 in0  = p0 + outDir * 0.08f + Vector3.up * (blockH * (0.72f - strength * 0.28f));
                        Vector3 in1  = p1 + outDir * 0.08f + Vector3.up * (blockH * (0.72f - strength * 0.28f));
                        Vector3 top0 = p0 + outDir * 0.48f + Vector3.up * spillY;
                        Vector3 top1 = p1 + outDir * 0.48f + Vector3.up * spillY;
                        Vector3 toe0 = p0 + outDir * outReach - Vector3.up * 0.32f;
                        Vector3 toe1 = p1 + outDir * outReach - Vector3.up * 0.32f;

                        AddUpwardWallQuad(b, in0, in1, top1, top0, driftShadow, driftShadow, driftCrest, driftCrest);
                        AddUpwardWallQuad(b, top0, top1, toe1, toe0, driftCrest, driftCrest, driftSun, driftSun);
                    }
                }
            }

            // Visual-only wall name ("DunesWall" is NOT in PhysicsAudit.MustBeSolid; Wall_L/Wall_R keep colliders).
            BiomePlaceUtil.PlaceSceneryMesh("DunesWall", parent, b.ToMesh("DunesWall"), mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        static void BuildDunesOasis(Transform shadowRoot, Transform detailRoot, Transform waterRoot,
                                    BiomeWorldLayout.BasinSite oasis, TrackField field, List<BiomeFootprint> placed,
                                    Material sceneryMat, Material waterMat, int seed)
        {
            // Glossy turquoise desert spring water plane + shallow aqua shore edge.
            Mesh waterMesh = DunesBeachMeshes.BuildBasinWaterMesh(oasis, seed + 210);
            var waterGo = BiomePlaceUtil.PlaceSceneryMesh("OasisWater", waterRoot, waterMesh, waterMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                var wmr = waterGo.GetComponent<MeshRenderer>();
                if (wmr != null) wmr.receiveShadows = true;
            }

            Mesh shoreMesh = DunesBeachMeshes.BuildOasisShoreDetailsMesh(oasis, seed + 210);
            BiomePlaceUtil.PlaceSceneryMesh("OasisShore", detailRoot, shoreMesh, sceneryMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

            // Ring of 15 lush leaning oasis date palms framing the shimmering spring pool!
            int palmCount = 15;
            for (int k = 0; k < palmCount; k++)
            {
                float ang = (k / (float)palmCount) * (Mathf.PI * 2f) + (SceneryNoise.Hash(k, seed, 5) - 0.5f) * 0.24f;
                float rMul = 1.06f + 0.34f * SceneryNoise.Hash(k, seed, 11);
                Vector3 pos = BiomeWorldLayout.BasinWorldPoint(oasis,
                    Mathf.Cos(ang) * oasis.RadiusX * rMul,
                    Mathf.Sin(ang) * oasis.RadiusZ * rMul, 0f);
                if (!field.IsClearOfRoad(pos, field.HalfWidth + 6.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.2f)) continue;
                if (!LightWorldHelper.KeepTreeOnLight()) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.18f;
                float sc = 0.92f + 0.48f * SceneryNoise.Hash(k, seed, 17);
                // Lean palms gracefully inward/sideways over the oasis water!
                Vector3 toPool = oasis.Center - pos;
                toPool.y = 0f;
                float yaw = Mathf.Atan2(toPool.x, toPool.z) * Mathf.Rad2Deg + (SceneryNoise.Hash(k, seed, 23) - 0.5f) * 55f;

                var palm = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                    DunesBeachMeshes.OasisPalm(k % 3), sceneryMat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(palm, new Vector3(0f, 3.6f, 0f), 0.45f, 7.2f);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 2.0f));
            }

            // Reeds, shore grasses, desert shrubs & wet ochre boulders hugging the water margin.
            int detailCount = 26;
            for (int k = 0; k < detailCount; k++)
            {
                float ang = (k / (float)detailCount) * (Mathf.PI * 2f) + SceneryNoise.Hash(k, seed, 31) * 0.2f;
                float rMul = 0.96f + 0.28f * SceneryNoise.Hash(k, seed, 37);
                Vector3 pos = BiomeWorldLayout.BasinWorldPoint(oasis,
                    Mathf.Cos(ang) * oasis.RadiusX * rMul,
                    Mathf.Sin(ang) * oasis.RadiusZ * rMul, 0f);
                if (!field.IsClearOfRoad(pos, field.HalfWidth + 4.5f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                float yaw = SceneryNoise.Hash(k, seed, 43) * 360f;
                int pick = k % 4;
                if (pick == 0 || pick == 1)
                {
                    float sc = 0.95f + 0.45f * SceneryNoise.Hash(k, seed, 47);
                    BiomePlaceUtil.PlaceSceneryMesh("OasisReeds", detailRoot,
                        FoliageMeshes.ReedsAndCattails(k % 2), sceneryMat, pos,
                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                }
                else if (pick == 2)
                {
                    float sc = 0.80f + 0.55f * SceneryNoise.Hash(k, seed, 53);
                    BiomePlaceUtil.PlaceSceneryMesh("OasisRock", detailRoot,
                        DunesBeachMeshes.DunesOchreRock(k % 4), sceneryMat, pos,
                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                }
                else
                {
                    float sc = 0.95f + 0.50f * SceneryNoise.Hash(k, seed, 59);
                    BiomePlaceUtil.PlaceSceneryMesh("OasisShrub", detailRoot,
                        SceneryMeshes.Shrub(k % 4), sceneryMat, pos,
                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                }
            }
        }

        static void BuildCaravanCamp(Transform shadowRoot, Transform detailRoot,
                                     BiomeWorldLayout.CampSite camp, TrackField field, List<BiomeFootprint> placed,
                                     Material mat, int seed)
        {
            Vector3 center = camp.Center;
            center.y = TrackTerrain.SampleHeight(center.x, center.z);
            Vector3 fwd = camp.Forward.sqrMagnitude > 0.01f ? camp.Forward.normalized : Vector3.forward;
            float baseYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;

            // 1. Central cold stone campfire ring (no live flame, no figures!).
            BiomePlaceUtil.PlaceSceneryMesh("ColdCampfire", detailRoot,
                DunesBeachMeshes.ColdCampfireRing(), mat,
                new Vector3(center.x, center.y - 0.04f, center.z),
                Quaternion.Euler(0f, baseYaw, 0f), Vector3.one * 1.25f, castShadows: false);
            placed.Add(new BiomeFootprint(center.x, center.z, 2.5f));

            // 2. Five richly striped nomad caravan tents arranged in a welcoming semicircle facing the fire ring!
            float[] arcDegs = { -115f, -62f, 0f, 58f, 112f };
            float[] arcDists = { 10.2f, 11.4f, 12.2f, 11.0f, 9.8f };
            for (int t = 0; t < arcDegs.Length; t++)
            {
                float aRad = (baseYaw + 180f + arcDegs[t]) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(aRad), 0f, Mathf.Cos(aRad));
                Vector3 pos = center + dir * arcDists[t];
                if (!field.IsClearOfRoad(pos, field.HalfWidth + 8.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.8f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.06f;
                // Face tent opening (+Z) back toward the central cold campfire!
                Vector3 toFire = center - pos;
                toFire.y = 0f;
                float tentYaw = Mathf.Atan2(toFire.x, toFire.z) * Mathf.Rad2Deg;
                float sc = t == 2 ? 1.22f : (0.96f + 0.18f * SceneryNoise.Hash(t, seed, 7));

                var tent = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    DunesBeachMeshes.CaravanTent(t % 3), mat, pos,
                    Quaternion.Euler(0f, tentYaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(tent, new Vector3(0f, 1.45f, 0f), new Vector3(4.6f, 2.9f, 4.0f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 4.2f));

                // Woven colorful caravan rug laid flat right in front of the tent opening!
                Vector3 rugPos = pos + toFire.normalized * (3.2f * sc);
                rugPos.y = TrackTerrain.SampleHeight(rugPos.x, rugPos.z) + 0.02f;
                BiomePlaceUtil.PlaceSceneryMesh("CaravanRug", detailRoot,
                    DunesBeachMeshes.CaravanRug(t % 2), mat, rugPos,
                    Quaternion.Euler(0f, tentYaw + (t % 2 == 0 ? 6f : -8f), 0f), Vector3.one * 1.15f, castShadows: false);

                // Painted terracotta clay amphora pot cluster beside each tent flank!
                Vector3 sideVec = Vector3.Cross(Vector3.up, toFire.normalized);
                Vector3 potPos = pos + sideVec * ((t % 2 == 0 ? 1f : -1f) * 3.1f * sc) + toFire.normalized * 1.2f;
                if (field.IsClearOfRoad(potPos, field.HalfWidth + 5.0f))
                {
                    potPos.y = TrackTerrain.SampleHeight(potPos.x, potPos.z) - 0.03f;
                    var pots = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot,
                        DunesBeachMeshes.ClayPotCluster(t % 3), mat, potPos,
                        Quaternion.Euler(0f, tentYaw + 35f * t, 0f), Vector3.one * 1.25f, castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(pots, new Vector3(0f, 0.65f, 0f), new Vector3(1.5f, 1.3f, 1.5f));
                }
            }

            // 3. Two extra woven lounging rugs flanking the cold campfire ring.
            for (int r = 0; r < 2; r++)
            {
                float rAng = (baseYaw + (r == 0 ? -75f : 75f)) * Mathf.Deg2Rad;
                Vector3 rPos = center + new Vector3(Mathf.Sin(rAng), 0f, Mathf.Cos(rAng)) * 4.2f;
                rPos.y = TrackTerrain.SampleHeight(rPos.x, rPos.z) + 0.02f;
                BiomePlaceUtil.PlaceSceneryMesh("CaravanRug", detailRoot,
                    DunesBeachMeshes.CaravanRug(r), mat, rPos,
                    Quaternion.Euler(0f, baseYaw + (r == 0 ? 15f : -15f), 0f), Vector3.one * 1.05f, castShadows: false);
            }

            // 4. Three sheltering date palms & ochre rocks behind the caravan camp (leaning outward).
            for (int p = 0; p < 3; p++)
            {
                float pAng = (baseYaw + 150f + p * 32f) * Mathf.Deg2Rad;
                Vector3 pPos = center + new Vector3(Mathf.Sin(pAng), 0f, Mathf.Cos(pAng)) * (16.2f + p * 1.2f);
                if (!field.IsClearOfRoad(pPos, field.HalfWidth + 7.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pPos.x, pPos.z, 3.0f)) continue;
                pPos.y = TrackTerrain.SampleHeight(pPos.x, pPos.z) - 0.16f;
                Vector3 outCamp = pPos - center;
                outCamp.y = 0f;
                Quaternion pRot = outCamp.sqrMagnitude > 0.01f
                    ? Quaternion.LookRotation(outCamp.normalized, Vector3.up)
                    : Quaternion.Euler(0f, p * 110f, 0f);
                var palm = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                    DunesBeachMeshes.OasisPalm(p % 3), mat, pPos,
                    pRot, Vector3.one * (1.05f + p * 0.12f), castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(palm, new Vector3(0f, 3.6f, 0f), 0.45f, 7.2f);
                placed.Add(new BiomeFootprint(pPos.x, pPos.z, 2.2f));
            }
        }

        static void BuildAncientRuins(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                      TrackField field, BiomeWorldLayout.DunesLayoutData layout,
                                      List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                      Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 6 scenic secular ruin clusters (half-buried fluted columns + weathered mud-brick walls)
            // staggered around both sides of the loop so every chase shot & aerial view sees history in the dunes!
            int ruinCount = 6;
            for (int k = 0; k < ruinCount; k++)
            {
                int wp = ((k * n) / ruinCount + 14) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 16.5f + SceneryNoise.Hash(k, seed, 5) * 14f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 11.5f) || !field.IsClearOfShortcut(pos, 11.5f))
                {
                    pos = centers[wp] + rights[wp] * (-side * (half + 18f));
                    if (!field.IsClearOfRoad(pos, half + 11.5f) || !field.IsClearOfShortcut(pos, 11.5f))
                        continue;
                }
                if (IsInsideDunesExclusion(layout, pos.x, pos.z, 8f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 7.0f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.18f;
                float yaw = SceneryNoise.Hash(k, seed, 13) * 360f;
                float sc = 1.20f + 0.34f * SceneryNoise.Hash(k, seed, 19);

                // Half-buried ancient warm ochre sandstone colonnade (fluted pillars, large sculpted capitals & podium).
                var cols = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    DunesBeachMeshes.AncientRuinedColumns(k % 3), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(cols, new Vector3(0f, 2.6f, 0f), new Vector3(7.6f, 5.2f, 4.2f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 6.8f));

                // Companion broken warm sandstone wall stubs half-buried in golden sand beside the colonnade!
                float wallAng = (yaw + 68f) * Mathf.Deg2Rad;
                Vector3 wallPos = pos + new Vector3(Mathf.Sin(wallAng), 0f, Mathf.Cos(wallAng)) * (8.2f * sc);
                if (field.IsClearOfRoad(wallPos, half + 9.5f) && !IsInsideDunesExclusion(layout, wallPos.x, wallPos.z, 4f))
                {
                    wallPos.y = TrackTerrain.SampleHeight(wallPos.x, wallPos.z) - 0.16f;
                    var wall = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                        DunesBeachMeshes.RuinedMudBrickWall(k % 3), mat, wallPos,
                        Quaternion.Euler(0f, yaw + 82f, 0f), Vector3.one * (sc * 0.96f), castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(wall, new Vector3(0f, 1.5f, 0f), new Vector3(7.6f, 3.0f, 2.2f));
                    placed.Add(new BiomeFootprint(wallPos.x, wallPos.z, 5.0f));
                }

                // A few clay pot fragments & desert shrubs tucked into the wind shadow of the ruin!
                Vector3 potPos = pos + new Vector3(Mathf.Cos(wallAng), 0f, -Mathf.Sin(wallAng)) * 3.8f;
                if (field.IsClearOfRoad(potPos, half + 6.5f))
                {
                    potPos.y = TrackTerrain.SampleHeight(potPos.x, potPos.z) - 0.04f;
                    BiomePlaceUtil.PlaceSceneryMesh("RuinPots", detailRoot,
                        DunesBeachMeshes.ClayPotCluster((k + 1) % 3), mat, potPos,
                        Quaternion.Euler(0f, yaw + 22f, 0f), Vector3.one * 1.1f, castShadows: false);
                }
            }
        }

        static void BuildDunesMidground(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                        TrackField field, BiomeWorldLayout.DunesLayoutData layout,
                                        List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                        Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            int n = centers.Count;

            // Wind-aligned yaw for sculpted sharp-crested golden sand dunes (WSW -> ENE wind).
            const float duneBaseYaw = 51f;

            // 1. Sculpted golden sand dune ridges in midground & infield pockets (non-solid sand forms).
            int duneSlots = 46;
            for (int k = 0; k < duneSlots; k++)
            {
                int wp = (k * n) / duneSlots;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 20f + SceneryNoise.Hash(k, seed, 5) * 42f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 16.5f) || !field.IsClearOfShortcut(pos, 15.5f)) continue;
                if (IsInsideDunesExclusion(layout, pos.x, pos.z, 10f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 9.5f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.25f;
                float sx = 11.5f + SceneryNoise.Hash(k, seed, 11) * 11.5f;
                float sy = 2.0f  + SceneryNoise.Hash(k, seed, 17) * 3.0f;
                float sz = 8.5f  + SceneryNoise.Hash(k, seed, 23) * 8.0f;
                float yaw = duneBaseYaw + (SceneryNoise.Hash(k, seed, 29) - 0.5f) * 26f;

                BiomePlaceUtil.PlaceSceneryMesh("DuneRidge", detailRoot,
                    DunesBeachMeshes.SculptedDuneRidge(k % 3), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), new Vector3(sx, sy, sz), castShadows: false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, sx * 0.55f));
            }

            // 2. Clustered pale ochre desert rock outcrops (distinct ochre/tan, NOT Mesa red!).
            int outcropClusters = 22;
            for (int k = 0; k < outcropClusters; k++)
            {
                int wp = ((k * n) / outcropClusters + 7) % n;
                int side = (k % 3 == 0) ? -1 : 1;
                float off = half + 15f + SceneryNoise.Hash(k, seed, 41) * 38f;
                Vector3 basePos = centers[wp] + rights[wp] * (side * off);
                if (!field.IsClearOfRoad(basePos, half + 11.5f) || !field.IsClearOfShortcut(basePos, 11f)) continue;
                if (IsInsideDunesExclusion(layout, basePos.x, basePos.z, 8f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, basePos.x, basePos.z, 6.0f)) continue;

                int count = 2 + (k % 2);
                for (int cIdx = 0; cIdx < count; cIdx++)
                {
                    float a = cIdx * 2.1f + SceneryNoise.Hash(k * 7 + cIdx, seed, 47) * 1.4f;
                    float r = cIdx == 0 ? 0f : (4.2f + 2.8f * SceneryNoise.Hash(k * 7 + cIdx, seed, 53));
                    Vector3 pos = basePos + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    if (!field.IsClearOfRoad(pos, half + 9.5f)) continue;
                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.30f;

                    float sc = (cIdx == 0 ? 1.22f : 0.82f) + 0.50f * SceneryNoise.Hash(k * 7 + cIdx, seed, 59);
                    float yaw = SceneryNoise.Hash(k * 7 + cIdx, seed, 61) * 360f;
                    var rock = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                        DunesBeachMeshes.DunesOchreOutcrop((k + cIdx) % 4), mat, pos,
                        Quaternion.Euler(0f, yaw, 0f), new Vector3(sc * 1.12f, sc * 0.80f, sc * 1.06f), castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(rock, new Vector3(0f, 1.5f, 0f), new Vector3(3.6f, 3.0f, 3.0f));
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 3.4f * sc));
                }
            }
        }

        static void BuildDunesVerge(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                    TrackField field, BiomeWorldLayout.DunesLayoutData layout,
                                    List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                    Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            int n = centers.Count;

            // Dense varied desert verge 2.5 - 15 m outside both track walls: ochre rocks, shrubs, dry grass, tumbleweeds!
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int items = 2 + BiomePlaceUtil.ModHash(i * 17 + side + seed, 2);
                    for (int m = 0; m < items; m++)
                    {
                        float off = half + 2.8f + SceneryNoise.Hash(i * 11 + m, seed + side * 41, 5) * 12.5f;
                        float along = (SceneryNoise.Hash(i * 11 + m, seed + side * 41, 11) - 0.5f) * 4.5f;
                        Vector3 fwd = (centers[(i + 1) % n] - centers[i]);
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

                        Vector3 pos = centers[i] + rights[i] * (side * off) + fwd * along;
                        if (!field.IsClearOfRoad(pos, half + 2.4f) || !field.IsClearOfShortcut(pos, 3.5f)) continue;
                        if (IsInsideDunesExclusion(layout, pos.x, pos.z, 1.5f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.06f;
                        float yaw = SceneryNoise.Hash(i * 11 + m, seed + side * 41, 17) * 360f;
                        int pick = BiomePlaceUtil.ModHash(i * 31 + m * 13 + side * 7 + seed, 10);

                        if (pick < 4)
                        {
                            if (SceneryMeshBuilder.BakeSurfaces)
                            {
                                // Real sand verge: replace low orange-brown rug tufts with sparse upright dry grey-green
                                // tufts, half-buried desert stones, and sculpted wind-blown sand ripples!
                                if (pick == 0)
                                {
                                    float sc = 0.85f + 0.55f * SceneryNoise.Hash(i * 11 + m, seed, 23);
                                    BiomePlaceUtil.PlaceSceneryMesh("DunesGrass", detailRoot,
                                        DunesBeachMeshes.DryUprightGrassTuft((i + m) % 3), mat, pos,
                                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                                }
                                else if (pick == 1 || pick == 2)
                                {
                                    float sc = 0.80f + 0.65f * SceneryNoise.Hash(i * 11 + m, seed, 23);
                                    BiomePlaceUtil.PlaceSceneryMesh("DunesHalfStone", detailRoot,
                                        DunesBeachMeshes.HalfBuriedStone((i + m) % 3, isBeach: false), mat, pos,
                                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                                }
                                else
                                {
                                    float sc = 0.90f + 0.55f * SceneryNoise.Hash(i * 11 + m, seed, 23);
                                    float ripYaw = 51f + (SceneryNoise.Hash(i, m, seed + 61) - 0.5f) * 20f;
                                    BiomePlaceUtil.PlaceSceneryMesh("DunesWindRipple", detailRoot,
                                        DunesBeachMeshes.SandWindRipples((i + m) % 3, isBeach: false), mat, pos + Vector3.up * 0.04f,
                                        Quaternion.Euler(0f, ripYaw, 0f), Vector3.one * sc, castShadows: false);
                                }
                            }
                            else
                            {
                                // Dry desert grass tuft (1.3 / Light look).
                                float sc = 0.85f + 0.60f * SceneryNoise.Hash(i * 11 + m, seed, 23);
                                BiomePlaceUtil.PlaceSceneryMesh("DunesGrass", detailRoot,
                                    SceneryMeshes.GrassTuft(pick % 3), mat, pos,
                                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                            }
                        }
                        else if (pick < 7)
                        {
                            // Desert scrub bush.
                            float sc = 0.78f + 0.58f * SceneryNoise.Hash(i * 11 + m, seed, 29);
                            BiomePlaceUtil.PlaceSceneryMesh("DunesShrub", detailRoot,
                                SceneryMeshes.Shrub(pick % 4), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else if (pick < 9)
                        {
                            // Pale ochre desert rock.
                            float sc = 0.65f + 0.65f * SceneryNoise.Hash(i * 11 + m, seed, 37);
                            BiomePlaceUtil.PlaceSceneryMesh("DunesRock", detailRoot,
                                DunesBeachMeshes.DunesOchreRock(pick % 4), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else
                        {
                            // Wind-blown dry tumbleweed tucked near the sand wall!
                            float sc = 0.85f + 0.40f * SceneryNoise.Hash(i * 11 + m, seed, 43);
                            BiomePlaceUtil.PlaceSceneryMesh("DunesTumbleweed", detailRoot,
                                SceneryMeshes.Tumbleweed(i % 2), mat, pos + Vector3.up * 0.25f,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                    }
                }
            }
        }

        static void BuildDunesBackground(Transform shadowRoot, Transform detailRoot, TrackField field,
                                         BiomeWorldLayout.DunesLayoutData layout, float half, Material mat, int seed)
        {
            float minX = field.TrackMin.x - 280f;
            float maxX = field.TrackMax.x + 280f;
            float minZ = field.TrackMin.z - 280f;
            float maxZ = field.TrackMax.z + 280f;
            var baker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            const float duneBaseYaw = 51f;

            // Sea of sweeping golden sculpted sand dunes & occasional ochre outcrops out to 255 m!
            const int rings = 5;
            for (int ring = 0; ring < rings; ring++)
            {
                float rDist = 78f + ring * 42f;
                int count = 18 + ring * 6;
                for (int k = 0; k < count; k++)
                {
                    float ang = (k / (float)count) * (Mathf.PI * 2f) + ring * 0.37f
                        + (SceneryNoise.Hash(ring * 61 + k, seed, 5) - 0.5f) * 0.16f;
                    float radX = (field.TrackMax.x - field.TrackMin.x) * 0.5f + rDist;
                    float radZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f + rDist;
                    float px = field.TrackMid.x + Mathf.Cos(ang) * radX * (0.90f + 0.20f * SceneryNoise.Hash(ring, k, seed + 11));
                    float pz = field.TrackMid.z + Mathf.Sin(ang) * radZ * (0.90f + 0.20f * SceneryNoise.Hash(ring, k, seed + 17));

                    if (!field.IsClearOfRoad(new Vector3(px, 0f, pz), half + 40f)) continue;
                    if (IsInsideDunesExclusion(layout, px, pz, 14f)) continue;

                    float py = TrackTerrain.SampleHeight(px, pz) - 0.45f;
                    if ((k % 5) == 0 && ring < 4)
                    {
                        float sc = 1.65f + SceneryNoise.Hash(ring * 37 + k, seed, 29) * 1.45f;
                        baker.Add(DunesBeachMeshes.DunesOchreOutcrop((k + ring) % 4),
                            new Vector3(px, py, pz),
                            Quaternion.Euler(0f, SceneryNoise.Hash(k, seed, 31) * 360f, 0f),
                            new Vector3(sc * 1.24f, sc * 0.55f, sc * 1.18f), normalUpBias: 0.28f);
                    }
                    else
                    {
                        float sx = 20f + SceneryNoise.Hash(ring * 53 + k, seed, 41) * 20f;
                        float sy = 3.4f + SceneryNoise.Hash(ring * 53 + k, seed, 47) * 4.2f;
                        float sz = 14f + SceneryNoise.Hash(ring * 53 + k, seed, 53) * 14f;
                        float yaw = duneBaseYaw + (SceneryNoise.Hash(ring * 53 + k, seed, 59) - 0.5f) * 22f;
                        baker.Add(DunesBeachMeshes.SculptedDuneRidge((k + ring) % 3),
                            new Vector3(px, py, pz),
                            Quaternion.Euler(0f, yaw, 0f),
                            new Vector3(sx, sy, sz), normalUpBias: 0.26f);
                    }
                }
            }

            baker.Emit("DunesErgChunk", detailRoot, mat, castShadows: false);
        }

        static bool IsInsideDunesExclusion(BiomeWorldLayout.DunesLayoutData layout, float x, float z, float pad)
        {
            if (layout.HasOasis)
            {
                float r = Mathf.Max(layout.Oasis.RadiusX, layout.Oasis.RadiusZ) + pad + 4f;
                float dx = x - layout.Oasis.Center.x;
                float dz = z - layout.Oasis.Center.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            if (layout.Camp.Valid)
            {
                float r = layout.Camp.Radius + pad;
                float dx = x - layout.Camp.Center.x;
                float dz = z - layout.Camp.Center.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        static void BuildDunesRealDetails(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                          TrackField field, BiomeWorldLayout.DunesLayoutData layout,
                                          List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                          Material mat, int seed)
        {
            var rng = new System.Random(seed);
            bool isBest = LookSettings.Current == LookTier.Best;
            float half = def.Width * 0.5f;
            int n = centers.Count;

            // 1. Sun-baked mud-brick desert village (WornPlaster/Plaster, PaleBrick base, Planks doors,
            //    palm-trunk roof beams sticking out, sagging Linen awnings) tucked near the oasis/camp!
            int targetHouses = isBest ? 5 : 3;
            int placedHouses = 0;

            Vector3 villageAnchor = layout.HasOasis
                ? layout.Oasis.Center
                : (layout.Camp.Valid ? layout.Camp.Center : field.TrackMid);
            float anchorClearR = layout.HasOasis
                ? (Mathf.Max(layout.Oasis.RadiusX, layout.Oasis.RadiusZ) + 10.5f)
                : (layout.Camp.Valid ? (layout.Camp.Radius + 9.0f) : 16.0f);

            // Try cozy village semicircle flanking the oasis or caravan camp first.
            for (int attempt = 0; attempt < 24 && placedHouses < targetHouses; attempt++)
            {
                float ang = (attempt / 24f) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.18f, 0.18f);
                float dist = anchorClearR + SceneryNoise.Range(rng, 2.0f, 16.0f);
                Vector3 pos = villageAnchor + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                if (!field.IsClearOfRoad(pos, half + 15.5f) || !field.IsClearOfShortcut(pos, 14.0f)) continue;
                if (IsInsideDunesExclusion(layout, pos.x, pos.z, 3.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.2f)) continue;

                PlaceRealMudBrickDwelling(shadowRoot, detailRoot, field, placed, mat, pos, villageAnchor, placedHouses, half, rng);
                placedHouses++;
            }

            // Fallback scenic roadside pocket along outer dunes if oasis/camp ring was tight.
            for (int k = 0; k < 10 && placedHouses < targetHouses; k++)
            {
                int wp = ((k * n) / 10 + 29) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                Vector3 pos = centers[wp] + rights[wp] * (side * (half + 20.5f + SceneryNoise.Range(rng, 0f, 10f)));
                if (!field.IsClearOfRoad(pos, half + 15.5f) || !field.IsClearOfShortcut(pos, 14.0f)) continue;
                if (IsInsideDunesExclusion(layout, pos.x, pos.z, 3.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.2f)) continue;

                PlaceRealMudBrickDwelling(shadowRoot, detailRoot, field, placed, mat, pos, centers[wp], placedHouses, half, rng);
                placedHouses++;
            }

            // 2. Standalone weathered sandstone ruin arches half-buried in open scenic dunes (no colliders).
            int archCount = isBest ? 2 : 1;
            int placedArches = 0;
            for (int k = 0; k < 8 && placedArches < archCount; k++)
            {
                int wp = ((k * n) / 8 + 19) % n;
                int side = (k % 2 == 0) ? -1 : 1;
                Vector3 pos = centers[wp] + rights[wp] * (side * (half + 22f + SceneryNoise.Range(rng, 0f, 12f)));
                if (!field.IsClearOfRoad(pos, half + 16.5f) || !field.IsClearOfShortcut(pos, 15.0f)) continue;
                if (IsInsideDunesExclusion(layout, pos.x, pos.z, 6.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.5f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.14f;
                float yaw = SceneryNoise.Range(rng, 0f, 360f);
                float sc = SceneryNoise.Range(rng, 1.05f, 1.32f);
                BiomePlaceUtil.PlaceSceneryMesh("DunesRuinArch", shadowRoot,
                    DunesBeachMeshes.DunesRuinArch(placedArches % 2), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 5.5f));
                placedArches++;
            }
        }

        static void PlaceRealMudBrickDwelling(Transform shadowRoot, Transform detailRoot, TrackField field,
                                              List<BiomeFootprint> placed, Material mat,
                                              Vector3 pos, Vector3 faceTarget, int idx, float half, System.Random rng)
        {
            pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.10f;
            Vector3 toTarget = faceTarget - pos;
            toTarget.y = 0f;
            float yaw = (toTarget.sqrMagnitude > 0.01f
                ? Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg
                : SceneryNoise.Range(rng, 0f, 360f)) + SceneryNoise.Range(rng, -24f, 24f);
            float sc = SceneryNoise.Range(rng, 0.94f, 1.14f);
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

            // Collider-free scenic adobe dwelling placed strictly far outside track walls.
            BiomePlaceUtil.PlaceSceneryMesh("MudBrickHouse", shadowRoot,
                DunesBeachMeshes.MudBrickHouse(idx % 3), mat, pos, rot, Vector3.one * sc, castShadows: true);
            placed.Add(new BiomeFootprint(pos.x, pos.z, 5.8f * sc));

            // Companion clay amphora cluster tucked beneath the linen awning + woven mat.
            Vector3 fwd = rot * Vector3.forward;
            Vector3 sideVec = rot * Vector3.right;
            Vector3 potPos = pos + fwd * (3.2f * sc) + sideVec * (1.8f * sc);
            if (field.IsClearOfRoad(potPos, half + 8.5f))
            {
                potPos.y = TrackTerrain.SampleHeight(potPos.x, potPos.z) - 0.04f;
                BiomePlaceUtil.PlaceSceneryMesh("VillagePots", detailRoot,
                    DunesBeachMeshes.ClayPotCluster(idx % 3), mat, potPos,
                    Quaternion.Euler(0f, yaw + 35f, 0f), Vector3.one * 1.12f, castShadows: false);
            }

            // Sheltering date palm rising behind every other mud-brick village dwelling.
            if ((idx & 1) == 0)
            {
                Vector3 palmPos = pos - fwd * (4.1f * sc) + sideVec * ((idx == 0 ? 2.4f : -2.4f) * sc);
                if (field.IsClearOfRoad(palmPos, half + 9.0f) && BiomePlaceUtil.HasSpace(placed, palmPos.x, palmPos.z, 2.8f))
                {
                    palmPos.y = TrackTerrain.SampleHeight(palmPos.x, palmPos.z) - 0.16f;
                    bool useFar = LookSettings.Current == LookTier.Balanced;
                    Mesh palmMesh = useFar ? DunesBeachMeshes.OasisPalmFar(idx % 3) : DunesBeachMeshes.OasisPalm(idx % 3);
                    BiomePlaceUtil.PlaceSceneryMesh("VillagePalm", shadowRoot, palmMesh, mat, palmPos,
                        Quaternion.Euler(0f, yaw + 180f + SceneryNoise.Range(rng, -30f, 30f), 0f),
                        Vector3.one * SceneryNoise.Range(rng, 0.92f, 1.18f), castShadows: true);
                    placed.Add(new BiomeFootprint(palmPos.x, palmPos.z, 2.2f));
                }
            }
        }

        // =====================================================================================
        //  2. BEACH (Palm Cove) — Turquoise Sea, Foam Lines, Pier+Lighthouse, Stilt Huts, Palms
        // =====================================================================================

        public static void DecorateBeach(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = BiomeWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = TrackTerrain.CurrentBeach.Centers != null
                ? TrackTerrain.CurrentBeach
                : BiomeWorldLayout.ComputeBeachLayout(field, centers, rights, seed);

            bool real = SceneryMeshBuilder.BakeSurfaces;
            if (real)
                Shader.SetGlobalVector("_CRWave0", Vector4.zero);

            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            Material seaMat     = real ? GetRealBeachSeaMaterial() : MatFactory.Solid(new Color(0.06f, 0.54f, 0.72f), 0.88f, 0.06f);
            Material lampGlowMat = real ? RealLook.Glow(new Color(1.00f, 0.90f, 0.56f), 2.8f) : null;

            var shadowRoot = new GameObject("Beach_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Beach_Detail").transform;
            detailRoot.SetParent(root, false);
            var seaRoot    = new GameObject("Beach_Sea").transform;
            seaRoot.SetParent(root, false);
            Transform glowRoot = null;
            if (real)
            {
                glowRoot = new GameObject("Beach_Glow").transform;
                glowRoot.SetParent(root, false);
            }

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled visual-only walls: crisp white picket beach fence & weathered rope-and-post rail!
            BuildBeachWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Turquoise sea plane + decorative shallow lighter aqua shelf & white foam surf lines!
            BuildBeachSea(seaRoot, detailRoot, field, layout, centers, rights, seaMat, sceneryMat);

            // 3. Wooden pier with red-and-white striped lighthouse + secondary NW fishing jetty.
            BuildBeachPiersAndLighthouse(shadowRoot, detailRoot, glowRoot, layout, placed, sceneryMat, lampGlowMat);

            // 4. Beach huts on stilts (coastal coves + sheltered lagoon) & lifeguard towers.
            BuildBeachStructures(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 107);

            // 5. Rock groynes & sculpted rocky headland points jutting into the turquoise surf!
            BuildBeachGroynes(shadowRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 211);
            BuildBeachRockyPoints(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 257);

            // 6. Clustered outward-leaning coconut palm groves & lush coastal shrubbery across coves & infield!
            BuildBeachPalmGroves(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 307);

            // 7. Clustered striped beach umbrellas & loungers, sandcastles, infield bushes & dune-grass verge!
            BuildBeachPropsAndVerge(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 409);

            // 7B. Real-look coastal details: beached boats, net racks, surfboards, seaweed lines, footprints,
            //     tyre tracks, dune grass crest groups, driftwood & sparse dry grey-green crest grass!
            if (real)
            {
                BuildBeachRealDetails(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 8821);
                RealPlants.Scatter(root, def, centers, rights, 2.4f, 10.5f,
                    new[] { RealPlants.CardLongGrass },
                    0.16f, new Color(0.62f, 0.72f, 0.58f),
                    pos =>
                    {
                        if (!IsDryBeachLand(layout, field, pos.x, pos.z, -3.5f)) return float.NaN;
                        float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                        return gy > layout.SeaY + 0.55f ? (gy - 0.04f) : float.NaN;
                    });
            }

            // 8. Offshore tropical rock stacks & palm islets baked into 4x4 chunks for rich aerial coastline.
            BuildBeachOffshoreIslets(detailRoot, field, layout, half, sceneryMat, seed + 521);

            // 9. Open turquoise ocean horizon with hazy distant tropical palm islets.
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
        }

        static void BuildBeachWalls(Transform root, Transform parent, TrackDefinition def,
                                    List<Vector3> centers, List<Vector3> rights, Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -half);
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,  half);

            int n = centers.Count;
            float bayLen = DunesBeachMeshes.BeachFenceBayLength;

            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

                // Measure total loop length & step cleanly at exact 4.5 m bay intervals.
                var cumLen = new float[n + 1];
                for (int i = 0; i < n; i++)
                    cumLen[i + 1] = cumLen[i] + Vector3.Distance(line[i], line[(i + 1) % n]);
                float totalLen = cumLen[n];
                int bayCount = Mathf.Max(8, Mathf.RoundToInt(totalLen / bayLen));
                float step = totalLen / bayCount;

                int segCursor = 0;
                for (int bIdx = 0; bIdx < bayCount; bIdx++)
                {
                    float d0 = bIdx * step;
                    float d1 = (bIdx + 1) * step;
                    while (segCursor < n - 1 && cumLen[segCursor + 1] < d0) segCursor++;

                    Vector3 p0 = SamplePolylineAtDist(line, cumLen, d0, segCursor);
                    Vector3 p1 = SamplePolylineAtDist(line, cumLen, d1, segCursor);
                    Vector3 seg = p1 - p0;
                    float span = seg.magnitude;
                    if (span < 0.25f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z).normalized;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir((p0 + p1) * 0.5f, centers[segCursor % n],
                        rights[segCursor % n], sideSign);

                    // Orient bay (+Z along seg, +X pointing strictly outward away from track!).
                    Vector3 rightOfFwd = Vector3.Cross(Vector3.up, fwd);
                    bool flipDir = Vector3.Dot(rightOfFwd, outDir) < 0f;
                    Vector3 anchorPt = flipDir ? p1 : p0;
                    Vector3 bayFwd = flipDir ? -fwd : fwd;
                    Vector3 basePos = anchorPt + outDir * 0.30f;
                    Quaternion rot = Quaternion.LookRotation(bayFwd, Vector3.up);
                    bool usePicket = ((bIdx / 14) + side) % 2 == 0;
                    Mesh bayMesh = usePicket
                        ? DunesBeachMeshes.BeachPicketBay((bIdx + seed) % 3)
                        : DunesBeachMeshes.BeachRopeFenceBay((bIdx + seed) % 3);

                    BiomePlaceUtil.PlaceSceneryMesh("BeachFenceWall", parent, bayMesh, mat,
                        basePos, rot, new Vector3(1f, 1f, span / bayLen), castShadows: true);
                }
            }
        }

        static void BuildBeachSea(Transform seaRoot, Transform detailRoot, TrackField field,
                                  BiomeWorldLayout.BeachLayoutData layout, List<Vector3> centers, List<Vector3> rights,
                                  Material seaMat, Material sceneryMat)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            Mesh seaPlane = real
                ? DunesBeachMeshes.BuildRealBeachSeaMesh(field, layout)
                : DunesBeachMeshes.BuildBeachSeaPlaneMesh(field, layout.SeaY);
            var seaGo = BiomePlaceUtil.PlaceSceneryMesh("BeachSeaSurface", seaRoot, seaPlane, seaMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            if (real)
            {
                var smr = seaGo.GetComponent<MeshRenderer>();
                if (smr != null) smr.receiveShadows = true;
                return;
            }

            Mesh surfMesh = DunesBeachMeshes.BuildBeachSurfAndShallowsMesh(field, layout, centers, rights);
            BiomePlaceUtil.PlaceSceneryMesh("BeachShallowsAndFoam", detailRoot, surfMesh, sceneryMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
        }

        static void BuildBeachPiersAndLighthouse(Transform shadowRoot, Transform detailRoot, Transform glowRoot,
                                                 BiomeWorldLayout.BeachLayoutData layout, List<BiomeFootprint> placed,
                                                 Material mat, Material lampGlowMat)
        {
            if (layout.HeroPier.Valid)
            {
                var p = layout.HeroPier;
                Quaternion pierRot = Quaternion.LookRotation(p.OutDir, Vector3.up);
                Mesh pierMesh = DunesBeachMeshes.BuildWoodenPierMesh(p.Length);
                var pierGo = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot, pierMesh, mat,
                    p.ShorePos, pierRot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(pierGo,
                    new Vector3(0f, -0.4f, p.Length * 0.5f), new Vector3(5.6f, 2.2f, p.Length));
                placed.Add(new BiomeFootprint(p.ShorePos.x, p.ShorePos.z, 7.5f));

                // Red-and-white striped lighthouse standing proudly on the seaward end of the pier!
                Vector3 lhPos = p.ShorePos + p.OutDir * (p.Length - 2.4f);
                lhPos.y = p.DeckY - 0.15f;
                var lhGo = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                    DunesBeachMeshes.StripedLighthouse(), mat, lhPos, pierRot, Vector3.one * 1.28f, castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(lhGo, new Vector3(0f, 9.2f, 0f), 3.0f, 18.8f);

                if (SceneryMeshBuilder.BakeSurfaces && glowRoot != null && lampGlowMat != null)
                {
                    BiomePlaceUtil.PlaceSceneryMesh("LighthouseLamp", glowRoot,
                        DunesBeachMeshes.StripedLighthouseLamp(), lampGlowMat, lhPos, pierRot, Vector3.one * 1.28f, castShadows: false);
                }
            }

            if (layout.SecondJetty.Valid)
            {
                var j = layout.SecondJetty;
                Quaternion jRot = Quaternion.LookRotation(j.OutDir, Vector3.up);
                Mesh jMesh = DunesBeachMeshes.BuildWoodenPierMesh(j.Length);
                var jGo = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot, jMesh, mat,
                    j.ShorePos, jRot, new Vector3(0.82f, 1.0f, 1.0f), castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(jGo,
                    new Vector3(0f, -0.4f, j.Length * 0.5f), new Vector3(4.8f, 2.2f, j.Length));
                placed.Add(new BiomeFootprint(j.ShorePos.x, j.ShorePos.z, 6.5f));
            }
        }

        static void BuildBeachStructures(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                         TrackField field, BiomeWorldLayout.BeachLayoutData layout,
                                         List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                         Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Beach huts on stilts grouped in cozy clusters of 2-3 along sheltered outer sandy coves!
            int coveClusters = 7;
            for (int k = 0; k < coveClusters; k++)
            {
                int wp = ((k * n) / coveClusters + 9) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                Vector3 tang = Vector3.Cross(Vector3.up, od).normalized;
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);

                // Skip steep rocky headland tips so huts nestle naturally in sandy coves.
                if (BiomeWorldLayout.BeachHeadlandStrength(ang, layout.Seed) > 0.65f)
                {
                    wp = (wp + 7) % n;
                    c = centers[wp];
                    od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                    tang = Vector3.Cross(Vector3.up, od).normalized;
                    ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                    margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                }

                int hutsInCluster = (k % 2 == 0) ? 3 : 2;
                for (int hIdx = 0; hIdx < hutsInCluster; hIdx++)
                {
                    float sideStep = (hIdx - (hutsInCluster - 1) * 0.5f) * 8.4f;
                    float depthOff = margin - 3.0f + (hIdx == 1 ? 3.2f : -1.2f);
                    Vector3 pos = c + od * depthOff + tang * sideStep;
                    if (!field.IsClearOfRoad(pos, half + 11.0f)) continue;
                    if (IsNearPier(layout, pos, 16f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.0f)) continue;

                    float groundY = TrackTerrain.SampleHeight(pos.x, pos.z);
                    pos.y = Mathf.Max(groundY, layout.SeaY - 0.14f);
                    float yawOff = (hIdx - (hutsInCluster - 1) * 0.5f) * -10f + (k % 2 == 0 ? -6f : 6f);
                    Quaternion rot = Quaternion.LookRotation(od, Vector3.up) * Quaternion.Euler(0f, yawOff, 0f);
                    float sc = 1.00f + 0.16f * SceneryNoise.Hash(k * 7 + hIdx, seed, 7);

                    var hut = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                        DunesBeachMeshes.BeachStiltHut((k + hIdx) % 2), mat, pos, rot, Vector3.one * sc, castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(hut, new Vector3(0f, 2.8f, 0f), new Vector3(4.8f, 5.6f, 4.8f));
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 5.4f));
                }
            }

            // 2. Two cozy pairs of stilt huts overlooking the sheltered turquoise infield lagoon!
            if (layout.HasLagoon)
            {
                var lag = layout.Lagoon;
                float[] lagAngles = { 0.42f, 0.78f, 3.45f, 3.82f };
                for (int h = 0; h < lagAngles.Length; h++)
                {
                    float a = lagAngles[h];
                    Vector3 pos = BiomeWorldLayout.BasinWorldPoint(lag,
                        Mathf.Cos(a) * lag.RadiusX * 0.98f,
                        Mathf.Sin(a) * lag.RadiusZ * 0.98f, 0f);
                    if (!field.IsClearOfRoad(pos, half + 10.5f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 5.8f)) continue;

                    pos.y = Mathf.Max(TrackTerrain.SampleHeight(pos.x, pos.z), lag.SurfaceY - 0.10f);
                    Vector3 faceIn = lag.Center - pos;
                    faceIn.y = 0f;
                    var hut = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                        DunesBeachMeshes.BeachStiltHut(h % 2), mat, pos,
                        Quaternion.LookRotation(faceIn.normalized, Vector3.up), Vector3.one * (1.02f + (h % 2) * 0.08f), castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(hut, new Vector3(0f, 2.8f, 0f), new Vector3(4.8f, 5.6f, 4.8f));
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 5.4f));
                }
            }

            // 3. Four classic coastal Lifeguard Towers overlooking the beach straights & lagoon!
            int[] towerWps = { 18 % n, 62 % n, 110 % n, (n * 78) / 100 };
            for (int k = 0; k < towerWps.Length; k++)
            {
                int wp = towerWps[k];
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);

                Vector3 pos = c + od * Mathf.Max(half + 12.5f, margin - 8.5f);
                if (!field.IsClearOfRoad(pos, half + 10.0f)) continue;
                if (IsNearPier(layout, pos, 12f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 5.0f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.12f;
                var tower = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    DunesBeachMeshes.LifeguardTower(k % 2), mat, pos,
                    Quaternion.LookRotation(od, Vector3.up), Vector3.one * 1.12f, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(tower, new Vector3(0f, 2.8f, 0f), new Vector3(3.2f, 5.6f, 3.2f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 4.5f));
            }
        }

        static void BuildBeachGroynes(Transform shadowRoot, TrackDefinition def, TrackField field,
                                      BiomeWorldLayout.BeachLayoutData layout, List<Vector3> centers, List<Vector3> rights,
                                      List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            int groyneCount = 7;
            for (int k = 0; k < groyneCount; k++)
            {
                int wp = ((k * n) / groyneCount + 22) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);

                // Root rock groyne right on the beach shoreline so it stretches out into the surf!
                Vector3 pos = c + od * (margin - 2.0f);
                if (!field.IsClearOfRoad(pos, half + 11.5f)) continue;
                if (IsNearPier(layout, pos, 16f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.5f)) continue;

                pos.y = layout.SeaY + 0.20f;
                float sc = 1.15f + 0.35f * SceneryNoise.Hash(k, seed, 9);
                var groyne = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    DunesBeachMeshes.RockGroyne(k % 2), mat, pos,
                    Quaternion.LookRotation(od, Vector3.up), new Vector3(sc, sc * 0.92f, sc * 1.15f), castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(groyne, new Vector3(0f, 0.8f, 6.5f), new Vector3(3.4f, 1.8f, 13.5f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 6.0f));
            }
        }

        static void BuildBeachRockyPoints(Transform shadowRoot, Transform detailRoot, TrackDefinition def, TrackField field,
                                          BiomeWorldLayout.BeachLayoutData layout, List<Vector3> centers, List<Vector3> rights,
                                          List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // Place sculpted granite coastal headlands wherever the shoreline juts out into a rocky point!
            int probeCount = 24;
            for (int k = 0; k < probeCount; k++)
            {
                int wp = ((k * n) / probeCount + 5) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float headland = BiomeWorldLayout.BeachHeadlandStrength(ang, layout.Seed);
                if (headland < 0.35f) continue;

                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 ptPos = c + od * (margin - 1.5f);
                if (!field.IsClearOfRoad(ptPos, half + 12.5f)) continue;
                if (IsNearPier(layout, ptPos, 18f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, ptPos.x, ptPos.z, 9.0f)) continue;

                ptPos.y = layout.SeaY + 0.10f;
                float sc = 1.05f + 0.45f * headland;
                Quaternion rot = Quaternion.LookRotation(od, Vector3.up)
                    * Quaternion.Euler(0f, (SceneryNoise.Hash(k, seed, 7) - 0.5f) * 32f, 0f);

                var point = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    DunesBeachMeshes.BeachRockyPoint(k % 3), mat, ptPos, rot, Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(point, new Vector3(0f, 1.8f, 0f), new Vector3(9.0f, 3.8f, 8.2f));
                placed.Add(new BiomeFootprint(ptPos.x, ptPos.z, 7.6f * sc));

                // Crown the dry inland shoulder of the rocky headland with a single palm leaning seaward!
                Vector3 palmPos = ptPos - od * (4.8f * sc);
                if (field.IsClearOfRoad(palmPos, half + 6.5f) && IsDryBeachLand(layout, field, palmPos.x, palmPos.z, -1.5f)
                    && BiomePlaceUtil.HasSpace(placed, palmPos.x, palmPos.z, 3.4f))
                {
                    palmPos.y = TrackTerrain.SampleHeight(palmPos.x, palmPos.z) - 0.16f;
                    var palm = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                        DunesBeachMeshes.BeachCoconutPalm(k % 4), mat, palmPos,
                        Quaternion.LookRotation(od, Vector3.up), Vector3.one * 1.14f, castShadows: true);
                    BiomePlaceUtil.AddSimpleCapsuleCollider(palm, new Vector3(0f, 3.8f, 0f), 0.45f, 7.6f);
                    placed.Add(new BiomeFootprint(palmPos.x, palmPos.z, 3.2f));
                }

                // Tucked coastal bushes & dune grass behind the granite headland rocks.
                Vector3 tang = Vector3.Cross(Vector3.up, od).normalized;
                for (int bIdx = 0; bIdx < 3; bIdx++)
                {
                    Vector3 bPos = ptPos - od * (5.2f + bIdx * 1.3f) + tang * ((bIdx - 1) * 3.2f);
                    if (!field.IsClearOfRoad(bPos, half + 4.0f) || !IsDryBeachLand(layout, field, bPos.x, bPos.z, -1.0f)) continue;
                    bPos.y = TrackTerrain.SampleHeight(bPos.x, bPos.z) - 0.06f;
                    BiomePlaceUtil.PlaceSceneryMesh("HeadlandBush", detailRoot,
                        bIdx == 1 ? FoliageMeshes.FloweringBush(k % 3) : FoliageMeshes.GreenBush((k + bIdx) % 4),
                        mat, bPos, Quaternion.Euler(0f, bIdx * 115f, 0f), Vector3.one * 1.15f, castShadows: false);
                }
            }
        }

        static void BuildBeachPalmGroves(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                         TrackField field, BiomeWorldLayout.BeachLayoutData layout,
                                         List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                         Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // Every palm mesh leans strictly along local +Z, so orienting every palm radially OUTWARD
            // from its grove center with >= 3.2 m trunk separation guarantees zero teepee intersections!

            // 1. Outer coastal palm groves along coves & headlands (22 clusters of 3-5 outward-leaning palms + undergrowth).
            int outerGroves = 22;
            for (int g = 0; g < outerGroves; g++)
            {
                int wp = ((g * n) / outerGroves + 3) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);

                float centerOff = Mathf.Lerp(half + 7.5f, margin - 6.5f, 0.30f + 0.50f * SceneryNoise.Hash(g, seed, 5));
                Vector3 groveCenter = c + od * centerOff;
                if (!field.IsClearOfRoad(groveCenter, half + 6.5f)) continue;
                if (IsNearPier(layout, groveCenter, 14f)) continue;

                PlaceOutwardPalmGrove(shadowRoot, detailRoot, field, layout, placed, mat,
                    groveCenter, palmCount: 3 + (g % 3), minRingR: 2.7f, maxRingR: 6.0f,
                    bushCount: 4, grassCount: 5, half: half, seed: seed + g * 83);
            }

            // 2. Full island interior palm groves covering the entire infield across a jittered 5x4 grid!
            int gxCount = 5;
            int gzCount = 4;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.84f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.84f;
            float startX = field.TrackMid.x - spanX * 0.5f;
            float startZ = field.TrackMid.z - spanZ * 0.5f;

            for (int ix = 0; ix < gxCount; ix++)
            {
                for (int iz = 0; iz < gzCount; iz++)
                {
                    int cellId = ix * gzCount + iz;
                    float ux = (ix + 0.25f + 0.50f * SceneryNoise.Hash(cellId, seed, 41)) / gxCount;
                    float uz = (iz + 0.25f + 0.50f * SceneryNoise.Hash(cellId, seed, 47)) / gzCount;
                    Vector3 groveCenter = new Vector3(startX + ux * spanX, 0f, startZ + uz * spanZ);

                    if (!field.IsClearOfRoad(groveCenter, half + 9.0f) || !field.IsClearOfShortcut(groveCenter, 8.5f)) continue;
                    if (!IsDryBeachLand(layout, field, groveCenter.x, groveCenter.z, -4.5f)) continue;

                    PlaceOutwardPalmGrove(shadowRoot, detailRoot, field, layout, placed, mat,
                        groveCenter, palmCount: 4 + (cellId % 3), minRingR: 2.9f, maxRingR: 7.4f,
                        bushCount: 6, grassCount: 7, half: half, seed: seed + 1900 + cellId * 97);
                }
            }

            // 3. Dedicated lush palm & hibiscus clusters framing the turquoise infield lagoon!
            if (layout.HasLagoon)
            {
                var lag = layout.Lagoon;
                int lagGroves = 6;
                for (int lg = 0; lg < lagGroves; lg++)
                {
                    float la = (lg / (float)lagGroves) * (Mathf.PI * 2f) + 0.22f;
                    Vector3 groveCenter = BiomeWorldLayout.BasinWorldPoint(lag,
                        Mathf.Cos(la) * (lag.RadiusX + 10.5f),
                        Mathf.Sin(la) * (lag.RadiusZ + 10.5f), 0f);
                    if (!field.IsClearOfRoad(groveCenter, half + 8.0f) || !field.IsClearOfShortcut(groveCenter, 7.5f)) continue;
                    if (!IsDryBeachLand(layout, field, groveCenter.x, groveCenter.z, -3.5f)) continue;

                    PlaceOutwardPalmGrove(shadowRoot, detailRoot, field, layout, placed, mat,
                        groveCenter, palmCount: 3 + (lg % 2), minRingR: 2.7f, maxRingR: 5.8f,
                        bushCount: 5, grassCount: 6, half: half, seed: seed + 4100 + lg * 67);
                }
            }
        }

        static void PlaceOutwardPalmGrove(Transform shadowRoot, Transform detailRoot, TrackField field,
                                          BiomeWorldLayout.BeachLayoutData layout, List<BiomeFootprint> placed,
                                          Material mat, Vector3 groveCenter, int palmCount,
                                          float minRingR, float maxRingR, int bushCount, int grassCount,
                                          float half, int seed)
        {
            float baseAng = SceneryNoise.Hash(seed, 3, 17) * (Mathf.PI * 2f);
            float sector = (Mathf.PI * 2f) / Mathf.Max(1, palmCount);

            for (int pIdx = 0; pIdx < palmCount; pIdx++)
            {
                // Even angular sectors with gentle jitter + non-zero ring radius so no two trunks sit together.
                float pa = baseAng + pIdx * sector + (SceneryNoise.Hash(pIdx, seed, 11) - 0.5f) * (sector * 0.34f);
                float pr = Mathf.Lerp(minRingR, maxRingR, SceneryNoise.Hash(pIdx, seed, 17));
                Vector3 radialDir = new Vector3(Mathf.Cos(pa), 0f, Mathf.Sin(pa));
                Vector3 pos = groveCenter + radialDir * pr;

                if (!field.IsClearOfRoad(pos, half + 5.5f) || !field.IsClearOfShortcut(pos, 5.5f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -2.5f)) continue;
                if (IsNearPier(layout, pos, 13f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.3f)) continue;
                if (!LightWorldHelper.KeepTreeOnLight()) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.18f;
                // Strictly orient local +Z (the palm lean vector) radially OUTWARD from groveCenter (+/- 12 deg max)!
                float yawJit = (SceneryNoise.Hash(pIdx, seed, 23) - 0.5f) * 24f;
                Quaternion palmRot = Quaternion.LookRotation(radialDir, Vector3.up) * Quaternion.Euler(0f, yawJit, 0f);
                float sc = 0.90f + 0.48f * SceneryNoise.Hash(pIdx, seed, 29);

                var palm = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                    DunesBeachMeshes.BeachCoconutPalm((seed + pIdx) % 4), mat, pos,
                    palmRot, Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(palm, new Vector3(0f, 3.8f, 0f), 0.45f, 7.6f);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.1f));
            }

            // Lush coastal green & flowering hibiscus bushes carpeting the palm grove floor!
            for (int bIdx = 0; bIdx < bushCount; bIdx++)
            {
                if (!LightWorldHelper.KeepClutterOnLight()) continue;
                float ba = (bIdx / (float)Mathf.Max(1, bushCount)) * (Mathf.PI * 2f) + SceneryNoise.Hash(bIdx, seed, 53);
                float br = 0.8f + (maxRingR + 1.8f) * SceneryNoise.Hash(bIdx, seed, 59);
                Vector3 bPos = groveCenter + new Vector3(Mathf.Cos(ba) * br, 0f, Mathf.Sin(ba) * br);
                if (!field.IsClearOfRoad(bPos, half + 3.8f) || !field.IsClearOfShortcut(bPos, 4.0f)) continue;
                if (!IsDryBeachLand(layout, field, bPos.x, bPos.z, -1.8f)) continue;

                bPos.y = TrackTerrain.SampleHeight(bPos.x, bPos.z) - 0.08f;
                float bYaw = SceneryNoise.Hash(bIdx, seed, 61) * 360f;
                float bSc = 0.85f + 0.65f * SceneryNoise.Hash(bIdx, seed, 67);
                Mesh bushMesh = (bIdx % 3 == 0)
                    ? FoliageMeshes.FloweringBush((seed + bIdx) % 3)
                    : FoliageMeshes.GreenBush((seed + bIdx) % 4);
                BiomePlaceUtil.PlaceSceneryMesh("CoastalBush", detailRoot, bushMesh, mat,
                    bPos, Quaternion.Euler(0f, bYaw, 0f), Vector3.one * bSc, castShadows: false);
            }

            // Golden-green dune grass tufts feathering out around the palms and bushes!
            for (int gIdx = 0; gIdx < grassCount; gIdx++)
            {
                float ga = (gIdx / (float)Mathf.Max(1, grassCount)) * (Mathf.PI * 2f) + SceneryNoise.Hash(gIdx, seed, 71);
                float gr = 1.6f + (maxRingR + 4.2f) * SceneryNoise.Hash(gIdx, seed, 73);
                Vector3 gPos = groveCenter + new Vector3(Mathf.Cos(ga) * gr, 0f, Mathf.Sin(ga) * gr);
                if (!field.IsClearOfRoad(gPos, half + 2.8f) || !field.IsClearOfShortcut(gPos, 3.5f)) continue;
                if (!IsDryBeachLand(layout, field, gPos.x, gPos.z, -1.2f)) continue;

                gPos.y = TrackTerrain.SampleHeight(gPos.x, gPos.z) - 0.05f;
                float gYaw = SceneryNoise.Hash(gIdx, seed, 79) * 360f;
                float gSc = 1.05f + 0.70f * SceneryNoise.Hash(gIdx, seed, 83);
                BiomePlaceUtil.PlaceSceneryMesh("DuneGrass", detailRoot,
                    DunesBeachMeshes.DuneGrassTuft((seed + gIdx) % 3), mat,
                    gPos, Quaternion.Euler(0f, gYaw, 0f), Vector3.one * gSc, castShadows: false);
            }
        }

        static void BuildBeachPropsAndVerge(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                            TrackField field, BiomeWorldLayout.BeachLayoutData layout,
                                            List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                            Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Striped beach umbrellas & sun loungers grouped in colorful clusters of 2-3 along outer coves!
            int umbClusters = 14;
            for (int k = 0; k < umbClusters; k++)
            {
                int wp = ((k * n) / umbClusters + 5) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                Vector3 tang = Vector3.Cross(Vector3.up, od).normalized;
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);

                float off = Mathf.Lerp(half + 7.0f, margin - 5.5f, 0.35f + 0.48f * SceneryNoise.Hash(k, seed, 5));
                Vector3 clusterCenter = c + od * off;
                if (IsNearPier(layout, clusterCenter, 12f)) continue;

                int countInCluster = 2 + (k % 2);
                for (int uIdx = 0; uIdx < countInCluster; uIdx++)
                {
                    float lateral = (uIdx - (countInCluster - 1) * 0.5f) * 3.85f;
                    float depthJit = (uIdx == 1 ? 1.25f : -0.45f);
                    Vector3 pos = clusterCenter + tang * lateral + od * depthJit;
                    if (!field.IsClearOfRoad(pos, half + 5.5f) || !field.IsClearOfShortcut(pos, 5.5f)) continue;
                    if (!IsDryBeachLand(layout, field, pos.x, pos.z, -2.5f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.0f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.05f;
                    float yaw = Mathf.Atan2(od.x, od.z) * Mathf.Rad2Deg
                        + (SceneryNoise.Hash(k * 7 + uIdx, seed, 11) - 0.5f) * 28f;
                    var umb = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot,
                        DunesBeachMeshes.BeachUmbrellaSet((k + uIdx) % 3), mat, pos,
                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * 1.12f, castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(umb, new Vector3(0f, 1.25f, 0f), new Vector3(2.8f, 2.5f, 2.6f));
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 2.8f));
                }

                // Tuck a charming detailed sandcastle right in front of each beach umbrella cluster!
                Vector3 scPos = clusterCenter + od * 3.2f + tang * 1.6f;
                if (field.IsClearOfRoad(scPos, half + 4.5f) && IsDryBeachLand(layout, field, scPos.x, scPos.z, -1.8f))
                {
                    scPos.y = TrackTerrain.SampleHeight(scPos.x, scPos.z) - 0.04f;
                    BiomePlaceUtil.PlaceSceneryMesh("Sandcastle", detailRoot,
                        DunesBeachMeshes.Sandcastle(k % 2), mat, scPos,
                        Quaternion.Euler(0f, k * 47f, 0f), Vector3.one * 1.18f, castShadows: false);
                }
            }

            // 2. Lagoon-shore umbrella clusters (5 clusters of 2-3 umbrellas + sandcastles around the turquoise lagoon!).
            if (layout.HasLagoon)
            {
                var lag = layout.Lagoon;
                int lagClusters = 5;
                for (int lc = 0; lc < lagClusters; lc++)
                {
                    float baseA = 1.05f + lc * 1.18f;
                    for (int u = 0; u < 2 + (lc % 2); u++)
                    {
                        float a = baseA + (u - 0.5f) * 0.14f;
                        float rMul = 1.14f + (u == 1 ? 0.08f : 0f);
                        Vector3 pos = BiomeWorldLayout.BasinWorldPoint(lag,
                            Mathf.Cos(a) * lag.RadiusX * rMul,
                            Mathf.Sin(a) * lag.RadiusZ * rMul, 0f);
                        if (!field.IsClearOfRoad(pos, half + 6.0f)) continue;
                        if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.0f)) continue;
                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.05f;
                        Vector3 toLag = lag.Center - pos;
                        toLag.y = 0f;
                        var umb = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot,
                            DunesBeachMeshes.BeachUmbrellaSet((lc + u) % 3), mat, pos,
                            Quaternion.LookRotation(toLag.normalized, Vector3.up), Vector3.one * 1.14f, castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(umb, new Vector3(0f, 1.25f, 0f), new Vector3(2.8f, 2.5f, 2.6f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 2.8f));
                    }
                }
            }

            // 3. Infield dune-grass & coastal shrub scatter across open sandy pockets so aerial views look rich & natural!
            int fCols = 8;
            int fRows = 6;
            float fSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.88f;
            float fSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.88f;
            float fMinX = field.TrackMid.x - fSpanX * 0.5f;
            float fMinZ = field.TrackMid.z - fSpanZ * 0.5f;

            for (int ix = 0; ix < fCols; ix++)
            {
                for (int iz = 0; iz < fRows; iz++)
                {
                    int cKey = ix * fRows + iz;
                    float ux = (ix + 0.15f + 0.70f * SceneryNoise.Hash(cKey, seed, 91)) / fCols;
                    float uz = (iz + 0.15f + 0.70f * SceneryNoise.Hash(cKey, seed, 97)) / fRows;
                    Vector3 patchCenter = new Vector3(fMinX + ux * fSpanX, 0f, fMinZ + uz * fSpanZ);
                    if (!field.IsClearOfRoad(patchCenter, half + 5.5f) || !field.IsClearOfShortcut(patchCenter, 5.5f)) continue;
                    if (!IsDryBeachLand(layout, field, patchCenter.x, patchCenter.z, -2.2f)) continue;

                    int tuftCount = 3 + (cKey % 3);
                    for (int tIdx = 0; tIdx < tuftCount; tIdx++)
                    {
                        float ta = (tIdx / (float)tuftCount) * (Mathf.PI * 2f) + SceneryNoise.Hash(cKey * 7 + tIdx, seed, 103);
                        float tr = 0.8f + 4.8f * SceneryNoise.Hash(cKey * 7 + tIdx, seed, 107);
                        Vector3 pos = patchCenter + new Vector3(Mathf.Cos(ta) * tr, 0f, Mathf.Sin(ta) * tr);
                        if (!field.IsClearOfRoad(pos, half + 3.2f) || !IsDryBeachLand(layout, field, pos.x, pos.z, -1.5f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.06f;
                        float yaw = SceneryNoise.Hash(cKey * 7 + tIdx, seed, 109) * 360f;
                        if (tIdx == 0)
                        {
                            float bSc = 0.90f + 0.65f * SceneryNoise.Hash(cKey, seed, 113);
                            Mesh bMesh = (cKey % 3 == 0)
                                ? FoliageMeshes.FloweringBush(cKey % 3)
                                : FoliageMeshes.GreenBush(cKey % 4);
                            BiomePlaceUtil.PlaceSceneryMesh("InfieldCoastalBush", detailRoot, bMesh, mat,
                                pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * bSc, castShadows: false);
                        }
                        else
                        {
                            float gSc = 1.05f + 0.75f * SceneryNoise.Hash(cKey * 7 + tIdx, seed, 127);
                            BiomePlaceUtil.PlaceSceneryMesh("InfieldDuneGrass", detailRoot,
                                DunesBeachMeshes.DuneGrassTuft((cKey + tIdx) % 3), mat,
                                pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * gSc, castShadows: false);
                        }
                    }
                }
            }

            // 4. Dense varied coastal verge (0-15 m outside walls): dune grass tufts, lush coastal bushes, rocks & sandcastles!
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int items = 2 + BiomePlaceUtil.ModHash(i * 19 + side + seed, 2);
                    for (int m = 0; m < items; m++)
                    {
                        float off = half + 2.4f + SceneryNoise.Hash(i * 13 + m, seed + side * 37, 5) * 11.5f;
                        float along = (SceneryNoise.Hash(i * 13 + m, seed + side * 37, 11) - 0.5f) * 4.5f;
                        Vector3 fwd = centers[(i + 1) % n] - centers[i];
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

                        Vector3 pos = centers[i] + rights[i] * (side * off) + fwd * along;
                        if (!field.IsClearOfRoad(pos, half + 2.1f) || !field.IsClearOfShortcut(pos, 3.5f)) continue;
                        if (!IsDryBeachLand(layout, field, pos.x, pos.z, -1.2f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.05f;
                        float yaw = SceneryNoise.Hash(i * 13 + m, seed + side * 37, 17) * 360f;
                        int pick = BiomePlaceUtil.ModHash(i * 29 + m * 11 + side * 5 + seed, 10);

                        if (pick < 6)
                        {
                            if (SceneryMeshBuilder.BakeSurfaces)
                            {
                                // Keep open lower sand clean of dropped tufts: upright dry grey-green grass on upper crests,
                                // half-buried stones, wind ripples & shells on open sandy verge!
                                if (pick < 2 && pos.y > layout.SeaY + 0.50f)
                                {
                                    float sc = 0.88f + 0.62f * SceneryNoise.Hash(i * 13 + m, seed, 23);
                                    BiomePlaceUtil.PlaceSceneryMesh("DuneGrass", detailRoot,
                                        DunesBeachMeshes.DuneGrassTuft(pick % 3), mat, pos,
                                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                                }
                                else if (pick == 2 || pick == 3)
                                {
                                    float sc = 0.78f + 0.55f * SceneryNoise.Hash(i * 13 + m, seed, 23);
                                    BiomePlaceUtil.PlaceSceneryMesh("BeachHalfStone", detailRoot,
                                        DunesBeachMeshes.HalfBuriedStone((i + m) % 3, isBeach: true), mat, pos,
                                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                                }
                                else if (pick == 4)
                                {
                                    float sc = 0.90f + 0.50f * SceneryNoise.Hash(i * 13 + m, seed, 23);
                                    BiomePlaceUtil.PlaceSceneryMesh("BeachWindRipple", detailRoot,
                                        DunesBeachMeshes.SandWindRipples((i + m) % 3, isBeach: true), mat, pos + Vector3.up * 0.03f,
                                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                                }
                                else
                                {
                                    float sc = 0.85f + 0.45f * SceneryNoise.Hash(i * 13 + m, seed, 23);
                                    BiomePlaceUtil.PlaceSceneryMesh("BeachShells", detailRoot,
                                        DunesBeachMeshes.BeachShellCluster((i + m) % 3), mat, pos + Vector3.up * 0.03f,
                                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                                }
                            }
                            else
                            {
                                float sc = 0.92f + 0.68f * SceneryNoise.Hash(i * 13 + m, seed, 23);
                                BiomePlaceUtil.PlaceSceneryMesh("DuneGrass", detailRoot,
                                    DunesBeachMeshes.DuneGrassTuft(pick % 3), mat, pos,
                                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                            }
                        }
                        else if (pick < 8)
                        {
                            float sc = 0.78f + 0.55f * SceneryNoise.Hash(i * 13 + m, seed, 29);
                            Mesh coastalBush = (i % 3 == 0)
                                ? FoliageMeshes.FloweringBush(pick % 3)
                                : FoliageMeshes.GreenBush(pick % 4);
                            BiomePlaceUtil.PlaceSceneryMesh("CoastalShrub", detailRoot,
                                coastalBush, mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else if (pick == 8)
                        {
                            float sc = 0.62f + 0.50f * SceneryNoise.Hash(i * 13 + m, seed, 37);
                            Mesh beachRockMesh = SceneryMeshBuilder.BakeSurfaces
                                ? DunesBeachMeshes.BeachBlackRock(i % 4)
                                : DunesBeachMeshes.DunesOchreRock(i % 4);
                            BiomePlaceUtil.PlaceSceneryMesh("BeachRock", detailRoot,
                                beachRockMesh, mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else
                        {
                            BiomePlaceUtil.PlaceSceneryMesh("Sandcastle", detailRoot,
                                DunesBeachMeshes.Sandcastle(i % 2), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * 0.95f, castShadows: false);
                        }
                    }
                }
            }
        }

        static void BuildBeachOffshoreIslets(Transform detailRoot, TrackField field,
                                             BiomeWorldLayout.BeachLayoutData layout, float half, Material mat, int seed)
        {
            // Scatter a few picturesque offshore rocky tropical islets & palm-topped sandbars out in the turquoise sea
            // (110..215 m offshore) so the aerial overview frames scenic island coves and open sea together!
            float minX = field.TrackMin.x - 260f;
            float maxX = field.TrackMax.x + 260f;
            float minZ = field.TrackMin.z - 260f;
            float maxZ = field.TrackMax.z + 260f;
            var baker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            int isletCount = 9;
            float baseRx = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float baseRz = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            for (int k = 0; k < isletCount; k++)
            {
                float ang = (k / (float)isletCount) * (Mathf.PI * 2f) + 0.42f;
                float off = 108f + SceneryNoise.Hash(k, seed, 7) * 95f;
                float px = field.TrackMid.x + Mathf.Cos(ang) * (baseRx + off);
                float pz = field.TrackMid.z + Mathf.Sin(ang) * (baseRz + off);

                // Keep hero pier & lighthouse vista clean!
                if (IsNearPier(layout, new Vector3(px, 0f, pz), 55f)) continue;
                if (!field.IsClearOfRoad(new Vector3(px, 0f, pz), half + 75f)) continue;

                // Sandy/rocky offshore islet hump rising cleanly from the turquoise sea.
                float sc = 2.4f + SceneryNoise.Hash(k, seed, 13) * 2.2f;
                Vector3 basePos = new Vector3(px, layout.SeaY - 0.35f, pz);
                bool realIslet = SceneryMeshBuilder.BakeSurfaces;
                baker.Add(realIslet ? DunesBeachMeshes.BeachBlackOutcrop(k % 4) : DunesBeachMeshes.DunesOchreOutcrop(k % 4), basePos,
                    Quaternion.Euler(0f, SceneryNoise.Hash(k, seed, 19) * 360f, 0f),
                    new Vector3(sc * 1.45f, sc * 0.65f, sc * 1.35f), normalUpBias: 0.15f);

                // Crown every second islet with 3 outward-leaning tropical coconut palms (never crossing!).
                if ((k & 1) == 0)
                {
                    for (int p = 0; p < 3; p++)
                    {
                        float pa = p * 2.094f + k;
                        Vector3 radialOut = new Vector3(Mathf.Cos(pa), 0f, Mathf.Sin(pa));
                        Vector3 pp = new Vector3(px + radialOut.x * (sc * 1.1f), layout.SeaY + sc * 1.15f, pz + radialOut.z * (sc * 1.1f));
                        baker.Add(realIslet ? DunesBeachMeshes.BeachCoconutPalmFar((k + p) % 4) : DunesBeachMeshes.BeachCoconutPalm((k + p) % 4), pp,
                            Quaternion.LookRotation(radialOut, Vector3.up),
                            Vector3.one * (1.15f + p * 0.14f), normalUpBias: 0.12f);
                    }
                }
            }

            baker.Emit("BeachIsletChunk", detailRoot, mat, castShadows: false);
        }

        static void BuildBeachRealDetails(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                          TrackField field, BiomeWorldLayout.BeachLayoutData layout,
                                          List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                          Material mat, int seed)
        {
            var rng = new System.Random(seed);
            bool isBest = LookSettings.Current == LookTier.Best;
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Old rowing boats with peeling paint & fishing nets pulled up on sandy coves (no colliders).
            int boatTarget = isBest ? 4 : 2;
            int boatsPlaced = 0;
            for (int k = 0; k < 10 && boatsPlaced < boatTarget; k++)
            {
                int wp = ((k * n) / 10 + 13) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                if (BiomeWorldLayout.BeachHeadlandStrength(ang, layout.Seed) > 0.55f) continue;

                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 pos = c + od * Mathf.Max(half + 9.0f, margin - 4.8f);
                if (!field.IsClearOfRoad(pos, half + 8.0f) || !field.IsClearOfShortcut(pos, 8.0f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -1.6f)) continue;
                if (IsNearPier(layout, pos, 14f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.8f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.06f;
                Quaternion rot = Quaternion.LookRotation(od, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -35f, 35f), 0f);
                BiomePlaceUtil.PlaceSceneryMesh("BeachedRowboat", shadowRoot,
                    DunesBeachMeshes.BeachedRowboat(boatsPlaced % 2), mat, pos, rot,
                    Vector3.one * SceneryNoise.Range(rng, 0.96f, 1.12f), castShadows: true);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.2f));
                boatsPlaced++;
            }

            // 2. Fishing net drying racks tucked near coastal coves & jetty approaches (no colliders).
            int rackTarget = isBest ? 3 : 2;
            int racksPlaced = 0;
            for (int k = 0; k < 9 && racksPlaced < rackTarget; k++)
            {
                int wp = ((k * n) / 9 + 6) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 pos = c + od * Mathf.Lerp(half + 8.5f, margin - 6.0f, 0.55f);
                if (!field.IsClearOfRoad(pos, half + 7.0f) || !field.IsClearOfShortcut(pos, 7.0f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -2.0f)) continue;
                if (IsNearPier(layout, pos, 10f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.0f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.05f;
                Quaternion rot = Quaternion.LookRotation(od, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -50f, 50f), 0f);
                BiomePlaceUtil.PlaceSceneryMesh("FishingNetRack", shadowRoot,
                    DunesBeachMeshes.FishingNetRack(racksPlaced % 2), mat, pos, rot,
                    Vector3.one * SceneryNoise.Range(rng, 0.96f, 1.10f), castShadows: true);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 2.4f));
                racksPlaced++;
            }

            // 3. Vintage surfboards stuck upright in the sand near coves & beach hangouts (no colliders).
            int surfTarget = isBest ? 7 : 4;
            int surfPlaced = 0;
            for (int k = 0; k < 16 && surfPlaced < surfTarget; k++)
            {
                int wp = ((k * n) / 16 + 4) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 pos = c + od * Mathf.Lerp(half + 6.5f, margin - 5.5f, SceneryNoise.Range(rng, 0.25f, 0.78f));
                if (!field.IsClearOfRoad(pos, half + 5.5f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -2.2f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.8f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.04f;
                BiomePlaceUtil.PlaceSceneryMesh("BeachSurfboards", detailRoot,
                    DunesBeachMeshes.BeachSurfboards(surfPlaced % 2), mat, pos,
                    Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                    Vector3.one * SceneryNoise.Range(rng, 0.94f, 1.08f), castShadows: false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 1.4f));
                surfPlaced++;
            }

            // 4. Sun-bleached coastal driftwood logs scattered along coves & upper sand verges (no colliders).
            int driftTarget = isBest ? 18 : 10;
            int driftPlaced = 0;
            for (int k = 0; k < 34 && driftPlaced < driftTarget; k++)
            {
                int wp = ((k * n) / 34 + 2) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 pos = c + od * Mathf.Lerp(half + 4.5f, margin - 2.8f, SceneryNoise.Range(rng, 0.22f, 0.94f));
                if (!field.IsClearOfRoad(pos, half + 4.0f) || !field.IsClearOfShortcut(pos, 5.0f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -1.0f)) continue;
                if (IsNearPier(layout, pos, 9f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.9f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.06f;
                BiomePlaceUtil.PlaceSceneryMesh("BeachDriftwood", detailRoot,
                    DunesBeachMeshes.BeachDriftwood(driftPlaced % 3), mat, pos,
                    Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                    Vector3.one * SceneryNoise.Range(rng, 0.85f, 1.28f), castShadows: false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 1.5f));
                driftPlaced++;
            }

            // 5. High-tide seaweed wrack lines & scattered shells following curved sandy cove shorelines!
            int wrackTarget = isBest ? 14 : 8;
            int wrackPlaced = 0;
            for (int k = 0; k < 24 && wrackPlaced < wrackTarget; k++)
            {
                int wp = ((k * n) / 24 + 5) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                Vector3 shoreTan = Vector3.Cross(Vector3.up, od).normalized;
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                if (BiomeWorldLayout.BeachHeadlandStrength(ang, layout.Seed) > 0.50f) continue;

                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 pos = c + od * (margin - SceneryNoise.Range(rng, 1.8f, 3.6f));
                if (!field.IsClearOfRoad(pos, half + 6.5f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -0.5f)) continue;
                if (IsNearPier(layout, pos, 10f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) + 0.01f;
                Quaternion rot = Quaternion.LookRotation(shoreTan, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -14f, 14f), 0f);
                BiomePlaceUtil.PlaceSceneryMesh("BeachSeaweedLine", detailRoot,
                    DunesBeachMeshes.BeachSeaweedLine(wrackPlaced % 3), mat, pos, rot,
                    Vector3.one * SceneryNoise.Range(rng, 0.90f, 1.25f), castShadows: false);
                wrackPlaced++;
            }

            // 6. Walking footprint trails across sandy coves & pier/hut approaches (no colliders).
            int footTarget = isBest ? 12 : 6;
            int footPlaced = 0;
            for (int k = 0; k < 22 && footPlaced < footTarget; k++)
            {
                int wp = ((k * n) / 22 + 3) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                if (BiomeWorldLayout.BeachHeadlandStrength(ang, layout.Seed) > 0.55f) continue;

                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 pos = c + od * Mathf.Lerp(half + 6.5f, margin - 4.5f, SceneryNoise.Range(rng, 0.25f, 0.78f));
                if (!field.IsClearOfRoad(pos, half + 5.5f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -2.0f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) + 0.01f;
                Quaternion rot = Quaternion.LookRotation(od, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -55f, 55f), 0f);
                BiomePlaceUtil.PlaceSceneryMesh("BeachFootprints", detailRoot,
                    DunesBeachMeshes.BeachFootprintTrail(footPlaced % 3), mat, pos, rot, Vector3.one, castShadows: false);
                footPlaced++;
            }

            // 7. Curving buggy/jeep tyre track strips along open sandy cove aprons (strictly off-road).
            int trackTarget = isBest ? 8 : 4;
            int trackPlaced = 0;
            for (int k = 0; k < 16 && trackPlaced < trackTarget; k++)
            {
                int wp = ((k * n) / 16 + 7) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                Vector3 along = Vector3.Cross(Vector3.up, od).normalized;
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                if (BiomeWorldLayout.BeachHeadlandStrength(ang, layout.Seed) > 0.45f) continue;

                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 pos = c + od * Mathf.Lerp(half + 5.8f, margin - 6.5f, SceneryNoise.Range(rng, 0.18f, 0.62f));
                if (!field.IsClearOfRoad(pos, half + 5.2f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (!IsDryBeachLand(layout, field, pos.x, pos.z, -3.5f)) continue;
                if (IsNearPier(layout, pos, 11f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) + 0.01f;
                Quaternion rot = Quaternion.LookRotation(along, Vector3.up) * Quaternion.Euler(0f, SceneryNoise.Range(rng, -18f, 18f), 0f);
                BiomePlaceUtil.PlaceSceneryMesh("BeachTyreTracks", detailRoot,
                    DunesBeachMeshes.BeachTyreTrackStrip(trackPlaced % 2), mat, pos, rot, Vector3.one, castShadows: false);
                trackPlaced++;
            }

            // 8. Clustered upright grey-green dune grass groups crowning dry sandy crests/berms!
            int crestGroups = isBest ? 12 : 7;
            int groupsPlaced = 0;
            for (int k = 0; k < 24 && groupsPlaced < crestGroups; k++)
            {
                int wp = ((k * n) / 24 + 9) % n;
                Vector3 c = centers[wp];
                Vector3 od = layout.OutwardDirs != null ? layout.OutwardDirs[wp] : rights[wp];
                float ang = Mathf.Atan2(c.z - field.TrackMid.z, c.x - field.TrackMid.x);
                float margin = BiomeWorldLayout.BeachMarginMeters(half, ang, layout.Seed);
                Vector3 crestC = c + od * Mathf.Lerp(half + 5.2f, margin - 8.5f, SceneryNoise.Range(rng, 0.15f, 0.55f));
                if (!field.IsClearOfRoad(crestC, half + 4.2f) || !field.IsClearOfShortcut(crestC, 5.5f)) continue;
                if (!IsDryBeachLand(layout, field, crestC.x, crestC.z, -4.5f)) continue;
                float cy = TrackTerrain.SampleHeight(crestC.x, crestC.z);
                if (cy < layout.SeaY + 0.58f) continue;

                int tufts = isBest ? 5 : 4;
                for (int t = 0; t < tufts; t++)
                {
                    float ta = (t / (float)tufts) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.35f, 0.35f);
                    float tr = t == 0 ? 0.15f : SceneryNoise.Range(rng, 0.65f, 2.25f);
                    Vector3 tp = crestC + new Vector3(Mathf.Cos(ta) * tr, 0f, Mathf.Sin(ta) * tr);
                    if (!field.IsClearOfRoad(tp, half + 3.0f) || !IsDryBeachLand(layout, field, tp.x, tp.z, -3.0f)) continue;
                    tp.y = TrackTerrain.SampleHeight(tp.x, tp.z) - 0.05f;
                    BiomePlaceUtil.PlaceSceneryMesh("DuneCrestGrass", detailRoot,
                        DunesBeachMeshes.DuneGrassTuft((groupsPlaced + t) % 3), mat, tp,
                        Quaternion.Euler(0f, SceneryNoise.Range(rng, 0f, 360f), 0f),
                        Vector3.one * SceneryNoise.Range(rng, 0.95f, 1.48f), castShadows: false);
                }
                groupsPlaced++;
            }
        }

        static bool IsDryBeachLand(BiomeWorldLayout.BeachLayoutData layout, TrackField field, float x, float z, float maxSeaDepth)
        {
            float dist, baseY;
            int nearWp;
            field.QueryTrack(x, z, out dist, out baseY, out nearWp);
            float seaD = BiomeWorldLayout.SampleBeachSeaDepthMeters(layout, field, x, z, dist, nearWp);
            return seaD < maxSeaDepth;
        }

        static bool IsNearPier(BiomeWorldLayout.BeachLayoutData layout, Vector3 pos, float pad)
        {
            if (layout.HeroPier.Valid && DistToPierSegment(layout.HeroPier, pos) < pad) return true;
            if (layout.SecondJetty.Valid && DistToPierSegment(layout.SecondJetty, pos) < pad) return true;
            return false;
        }

        static float DistToPierSegment(BiomeWorldLayout.PierSite pier, Vector3 pos)
        {
            Vector3 a = pier.ShorePos;
            Vector3 b = pier.ShorePos + pier.OutDir * pier.Length;
            float abx = b.x - a.x;
            float abz = b.z - a.z;
            float len2 = abx * abx + abz * abz;
            float t = len2 > 1e-4f ? Mathf.Clamp01(((pos.x - a.x) * abx + (pos.z - a.z) * abz) / len2) : 0f;
            float dx = pos.x - (a.x + abx * t);
            float dz = pos.z - (a.z + abz * t);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // =====================================================================================
        //  SHARED POLYLINE & WALL HELPERS
        // =====================================================================================

        internal static Vector3 SamplePolylineAtDist(Vector3[] line, float[] cumLen, float dist, int hintIdx)
        {
            int n = line.Length;
            float total = cumLen[n];
            if (total <= 1e-4f) return line[0];
            dist = ((dist % total) + total) % total;

            int idx = Mathf.Clamp(hintIdx, 0, n - 1);
            while (idx > 0 && cumLen[idx] > dist) idx--;
            while (idx < n - 1 && cumLen[idx + 1] < dist) idx++;

            float segLen = Mathf.Max(1e-4f, cumLen[idx + 1] - cumLen[idx]);
            float t = Mathf.Clamp01((dist - cumLen[idx]) / segLen);
            return Vector3.Lerp(line[idx], line[(idx + 1) % n], t);
        }

        static void AddUpwardWallQuad(SceneryMeshBuilder b, Vector3 a0, Vector3 a1, Vector3 b1, Vector3 b0,
                                      Color ca0, Color ca1, Color cb1, Color cb0)
        {
            if (Vector3.Cross(a1 - a0, b1 - a0).y >= 0f)
                b.AddFlatQuad(a0, a1, b1, b0, ca0, ca1, cb1, cb0);
            else
                b.AddFlatQuad(a0, b0, b1, a1, ca0, cb0, cb1, ca1);
        }
    }
}
