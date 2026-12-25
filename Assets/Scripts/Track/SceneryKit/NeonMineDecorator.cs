using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Stylized world decorators for NEONCITY (<see cref="TrackTheme.NeonCity"/>) and
    /// MINE (<see cref="TrackTheme.Mine"/>). Matches the approved quality bar: restyled visual-only
    /// walls (physics untouched), dense varied verge, clustered midground landmarks, 4x4 chunk-baked
    /// outer layer, custom 360-degree horizon, solid colliders on all PhysicsAudit names, static
    /// batching, one shared SceneryLit material + Glow accent materials (+ glossy Solid puddles/water).
    /// When <see cref="SceneryMeshBuilder.BakeSurfaces"/> is active, upgrades both worlds to the
    /// photographic real look while preserving layout, colliders and random sequences.
    /// Never touches <see cref="UnityEngine.Random"/>. Classic tier is untouched.
    /// </summary>
    public static class NeonMineDecorator
    {
        // Shared emissive palette constants reused by SceneryHorizon so foreground & horizon match seamlessly.
        public static readonly Color NeonCyanCol    = new Color(0.10f, 0.92f, 1.00f);
        public static readonly Color NeonPinkCol    = new Color(1.00f, 0.16f, 0.66f);
        public static readonly Color NeonWarmWinCol = new Color(1.00f, 0.80f, 0.38f);
        public static readonly Color NeonBlueWinCol = new Color(0.42f, 0.78f, 1.00f);
        public const float NeonTubeIntensity = 2.80f;

        public static readonly Color MineCyanCol   = new Color(0.18f, 0.90f, 1.00f);
        public static readonly Color MinePurpleCol = new Color(0.76f, 0.28f, 1.00f);
        public static readonly Color MineAmberCol  = new Color(1.00f, 0.64f, 0.16f);
        public const float MineCrystalIntensity = 2.72f;

        // =====================================================================================
        //  1. NEONCITY — Setback Skyscrapers, Shape-Only Neon Signs, Overpasses, Monorail, Puddles
        // =====================================================================================

        // Real look: still light of the level that is being built (lamp pools, neon shine), null otherwise.
        static LightPools _pools;

        /// <summary>White glow: the glass tubes carry their own colour in the mesh (pink, cyan, violet, amber).</summary>
        static Material RealTubes() => RealLook.Glow(Color.white, 2.6f);

        /// <summary>Height of what lies on top at a point: the road inside the walls, the ground outside.</summary>
        static Func<float, float, float> TopHeight(TrackField field, float half)
        {
            return (x, z) =>
            {
                float d, roadY;
                int wp;
                field.QueryTrack(x, z, out d, out roadY, out wp);
                float g = field.SampleVisualY(x, z);
                return d < half + 2.2f ? Mathf.Max(roadY, g) : g;
            };
        }

        public static void DecorateNeonCity(Transform root, TrackDefinition def,
                                            List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = FantasyWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentNeon.Puddles != null)
                ? TrackTerrain.CurrentNeon
                : FantasyWorldLayout.ComputeNeonLayout(field, centers, rights, seed);

            Material sceneryMat   = MatFactory.Scenery(Color.white, 0f);
            Material puddleMat    = real ? sceneryMat : MatFactory.Solid(new Color(0.05f, 0.07f, 0.14f), smoothness: 0.95f, metallic: 0.38f);
            Material glowCyanMat  = real ? RealLook.Glow(new Color(0.14f, 0.90f, 1.00f), 2.25f) : MatFactory.Glow(NeonCyanCol, NeonTubeIntensity);
            Material glowPinkMat  = real ? RealLook.Glow(new Color(1.00f, 0.18f, 0.62f), 2.25f) : MatFactory.Glow(NeonPinkCol, NeonTubeIntensity);
            Material glowWarmMat  = real ? RealLook.Glow(new Color(1.00f, 0.82f, 0.52f), 1.30f) : MatFactory.Glow(NeonWarmWinCol, 2.05f);
            Material glowBlueMat  = real ? RealLook.Glow(new Color(0.56f, 0.80f, 1.00f), 1.04f) : MatFactory.Glow(NeonBlueWinCol, 1.90f);
            Material glowRedMat   = real ? RealLook.Glow(new Color(1.00f, 0.16f, 0.12f), 2.05f) : glowPinkMat;
            Material glowGreenMat = real ? RealLook.Glow(new Color(0.16f, 0.94f, 0.46f), 1.85f) : glowCyanMat;
            Material reflCyanMat  = real ? RealLook.Glow(new Color(0.14f, 0.84f, 0.96f), 0.62f) : glowCyanMat;
            Material reflPinkMat  = real ? RealLook.Glow(new Color(0.96f, 0.22f, 0.58f), 0.62f) : glowPinkMat;

            var shadowRoot    = MakeChild(root, "Neon_Shadow");
            var detailRoot    = MakeChild(root, "Neon_Detail");
            var puddleRoot    = MakeChild(root, "Neon_Puddles");
            var glowCyanRoot  = MakeChild(root, "Neon_GlowCyan");
            var glowPinkRoot  = MakeChild(root, "Neon_GlowPink");
            var glowWarmRoot  = MakeChild(root, "Neon_GlowWarm");
            var glowBlueRoot  = MakeChild(root, "Neon_GlowBlue");
            Transform glowRedRoot   = real ? MakeChild(root, "Neon_GlowRed") : glowPinkRoot;
            Transform glowGreenRoot = real ? MakeChild(root, "Neon_GlowGreen") : glowCyanRoot;
            Transform reflCyanRoot  = real ? MakeChild(root, "Neon_ReflCyan") : glowCyanRoot;
            Transform reflPinkRoot  = real ? MakeChild(root, "Neon_ReflPink") : glowPinkRoot;

            var placed = new List<BiomeFootprint>(1024);
            _pools = real ? new LightPools() : null;

            // 1. Concrete Jersey walls (recessed neon strips in stylized; wet concrete + spaced marker lamps in real).
            BuildNeonWalls(root, shadowRoot, glowCyanRoot, glowPinkRoot, def, centers, rights,
                sceneryMat, glowCyanMat, glowPinkMat);

            // 2. Urban highway overpasses spanning select straightaways (colliders ONLY on outer piers!).
            BuildNeonOverpasses(shadowRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, def, field, layout, centers, rights,
                placed, sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat);

            // 3. Sweeping elevated monorail guideway, grounded outer piers & 2 articulated glowing trains!
            BuildNeonMonorail(shadowRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowBlueRoot,
                def, field, layout, placed, sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowBlueMat);

            // 4. Reflective smooth dark night puddles with soft neon shimmer reflections!
            BuildNeonPuddles(puddleRoot, reflCyanRoot, reflPinkRoot, glowWarmRoot, layout,
                puddleMat, reflCyanMat, reflPinkMat, glowWarmMat, seed + 89);

            // 5. Dense varied setback skyscrapers with irregular lit window grids, antennas & water tanks!
            BuildNeonSkyscrapers(shadowRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowBlueRoot,
                def, field, layout, centers, rights, placed,
                sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowBlueMat, seed + 173);

            // 6. Shape-only neon signs (arrows, fish/circles, waves, stars, cup/diamonds) & abstract colour billboards!
            BuildNeonSignsAndBillboards(shadowRoot, glowCyanRoot, glowPinkRoot, def, field, layout,
                centers, rights, placed, sceneryMat, glowCyanMat, glowPinkMat, seed + 293);

            // 7. Street lamps, simple crafted parked cars & dense urban verge clutter!
            BuildNeonStreetAndVerge(shadowRoot, detailRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowRedRoot,
                def, field, layout, centers, rights, placed,
                sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowRedMat, seed + 419);

            // 7B. Real-only night city street life: bus shelters, traffic lights, overhead cable bundles & bins (no colliders).
            if (real)
            {
                BuildNeonRealStreetDetails(detailRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowRedRoot, glowGreenRoot,
                    def, field, layout, centers, rights, placed,
                    sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowRedMat, glowGreenMat, seed + 509);
            }

            // 8. 4x4 chunk-baked outer glowing metropolis so aerial View 4 is an unbroken night skyline!
            BuildNeonBackground(detailRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowBlueRoot,
                field, centers, half, sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowBlueMat, seed + 563);

            // 9. 360-degree night city horizon skyline with glowing distant windows!
            SceneryHorizon.Build(root, def, field, sceneryMat);

            if (_pools != null)
            {
                _pools.Emit("NeonLight", root);
                _pools = null;
            }

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(puddleRoot.gameObject);
            StaticBatchingUtility.Combine(glowCyanRoot.gameObject);
            StaticBatchingUtility.Combine(glowPinkRoot.gameObject);
            StaticBatchingUtility.Combine(glowWarmRoot.gameObject);
            StaticBatchingUtility.Combine(glowBlueRoot.gameObject);
            if (real)
            {
                StaticBatchingUtility.Combine(glowRedRoot.gameObject);
                StaticBatchingUtility.Combine(glowGreenRoot.gameObject);
                StaticBatchingUtility.Combine(reflCyanRoot.gameObject);
                StaticBatchingUtility.Combine(reflPinkRoot.gameObject);
            }
        }

        static void BuildNeonWalls(Transform root, Transform parent, Transform glowCyanParent, Transform glowPinkParent,
                                   TrackDefinition def, List<Vector3> centers, List<Vector3> rights,
                                   Material sceneryMat, Material glowCyanMat, Material glowPinkMat)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            float half = def.Width * 0.5f;
            float wallH = Mathf.Clamp(def.WallHeight, 1.0f, 1.9f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            var wallB = new SceneryMeshBuilder();
            var cyanB = new SceneryMeshBuilder();
            var pinkB = new SceneryMeshBuilder();

            Color concDark = real ? new Color(0.27f, 0.27f, 0.34f) : new Color(0.14f, 0.16f, 0.22f);
            Color concMid  = real ? new Color(0.43f, 0.44f, 0.52f) : new Color(0.24f, 0.27f, 0.35f);
            Color concTop  = real ? new Color(0.55f, 0.56f, 0.64f) : new Color(0.35f, 0.38f, 0.48f);
            Color postDark = real ? new Color(0.12f, 0.13f, 0.16f) : new Color(0.10f, 0.12f, 0.17f);

            int n = centers.Count;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.30f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(mid, centers[i], rights[i], sideSign);
                    Vector3 basePos = mid + outDir * 0.42f;

                    bool isPink = (((i + side * 7) / 14) & 1) == 1;

                    if (real)
                    {
                        // Weathered rain-darkened precast concrete Jersey barrier with subtle wet lamp bounce.
                        bool nearLamp = (i % 6 == 0);
                        Color bounceTint = nearLamp
                            ? Color.Lerp(concMid, isPink ? new Color(0.56f, 0.22f, 0.42f) : new Color(0.18f, 0.48f, 0.56f), 0.32f)
                            : concMid;

                        SetSurf(wallB, RealLook.ConcreteFloor, 0.52f, false, 0.36f);
                        wallB.AddStoneBlock(new Vector3(basePos.x, basePos.y - 0.20f, basePos.z), fwd,
                            0.46f, wallH * 0.42f + 0.20f, segLen * 0.51f, 0.85f, concDark, concMid, concDark, uprightEnds: true);
                        SetSurf(wallB, RealLook.StainedWall, 0.50f, false, 0.14f);
                        wallB.AddStoneBlock(new Vector3(basePos.x, basePos.y + wallH * 0.40f, basePos.z), fwd,
                            0.32f, wallH * 0.62f, segLen * 0.51f, 0.90f, bounceTint, concTop, concDark, uprightEnds: true);

                        // Rusted steel expansion joint plate every 3 segments.
                        if (i % 3 == 0)
                        {
                            SetSurf(wallB, RealLook.RustMetal, 0.45f, false, 0.22f);
                            wallB.AddStoneBlock(new Vector3(p0.x + outDir.x * 0.42f, p0.y - 0.12f, p0.z + outDir.z * 0.42f),
                                fwd, 0.37f, wallH + 0.14f, 0.18f, 0.96f, postDark, concMid, postDark);
                        }

                        // Glass neon tube along the road side of the wall, pink and cyan runs, held by clips,
                        // with its shine on the concrete, on the kerb and on the wet road edge.
                        Color tubeCol = NeonMineMeshes.NeonPaletteColor(isPink ? 0 : 1);
                        Vector3 t0 = p0 + outDir * 0.05f + Vector3.up * (wallH * 0.80f);
                        Vector3 t1 = p1 + outDir * 0.05f + Vector3.up * (wallH * 0.80f);
                        NeonMineMeshes.AddRealNeonTubeChain(cyanB, (i & 1) == 0 ? wallB : null, t0, t1, -outDir, tubeCol,
                            3.4f, 0.16f, 0.028f, 0.090f, (i & 1) == 0);

                        Vector3 up = Vector3.up;
                        Vector3 f0 = p0 + outDir * 0.07f, f1 = p1 + outDir * 0.07f;
                        _pools.Band(f0 + up * (wallH * 0.80f), f1 + up * (wallH * 0.80f), f0 + up * (wallH * 0.36f), f1 + up * (wallH * 0.36f), tubeCol, 9f, 9f);
                        _pools.Band(f0 + up * (wallH * 0.80f), f1 + up * (wallH * 0.80f), f0 + up * (wallH * 1.08f), f1 + up * (wallH * 1.08f), tubeCol, 9f, 9f);
                        Vector3 g0 = p0 - outDir * 0.06f, g1 = p1 - outDir * 0.06f;
                        _pools.Band(g0 + up * (wallH * 0.42f), g1 + up * (wallH * 0.42f), g0 - up * 0.45f, g1 - up * 0.45f, tubeCol, 5f, 5f);
                        const float reach = 4.2f;
                        float w = Mathf.Clamp01(reach / (half + 2f));
                        Vector3 r0 = p0 - outDir * reach, r1 = p1 - outDir * reach;
                        r0.y = Mathf.Lerp(p0.y, centers[i].y, w);
                        r1.y = Mathf.Lerp(p1.y, centers[iNext].y, w);
                        _pools.Band(p0 + up * 0.06f, p1 + up * 0.06f, r0 + up * 0.06f, r1 + up * 0.06f, tubeCol, 4.5f, 4.5f);
                    }
                    else
                    {
                        // Stepped concrete Jersey barrier: wide sloped lower apron + crisp upper wall block!
                        wallB.AddStoneBlock(new Vector3(basePos.x, basePos.y - 0.20f, basePos.z), fwd,
                            0.46f, wallH * 0.42f + 0.20f, segLen * 0.51f, 0.86f, concMid, concTop, concDark);
                        wallB.AddStoneBlock(new Vector3(basePos.x, basePos.y + wallH * 0.40f, basePos.z), fwd,
                            0.32f, wallH * 0.62f, segLen * 0.51f, 0.92f, concMid, concTop, concDark);

                        // Dark steel expansion joint bracket every 3 segments.
                        if (i % 3 == 0)
                        {
                            wallB.AddStoneBlock(new Vector3(p0.x + outDir.x * 0.42f, p0.y - 0.12f, p0.z + outDir.z * 0.42f),
                                fwd, 0.39f, wallH + 0.18f, 0.22f, 0.96f, postDark, concMid, postDark);
                        }

                        // Recessed continuous glowing neon tube strips along road-facing & top-outer edges,
                        // alternating sleek cyan and hot-pink blocks every 14 waypoints!
                        SceneryMeshBuilder stripB = isPink ? pinkB : cyanB;
                        float stripY = mid.y + wallH * 0.72f;
                        Vector3 in0 = p0 + outDir * 0.08f + Vector3.up * (stripY - p0.y);
                        Vector3 in1 = p1 + outDir * 0.08f + Vector3.up * (stripY - p1.y);
                        GreenWorldMeshes.AddOrientedBeam(stripB, in0, in1, 0.06f, 0.08f, Color.white, Color.white, Vector3.up);

                        Vector3 out0 = p0 + outDir * 0.74f + Vector3.up * (stripY - p0.y);
                        Vector3 out1 = p1 + outDir * 0.74f + Vector3.up * (stripY - p1.y);
                        GreenWorldMeshes.AddOrientedBeam(stripB, out0, out1, 0.06f, 0.07f, Color.white, Color.white, Vector3.up);
                    }
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("NeonCityWall", parent, wallB.ToMesh(real ? "NeonCityWall|R" : "NeonCityWall"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            if (cyanB.TriangleCount > 0)
                BiomePlaceUtil.PlaceSceneryMesh("NeonWallStripCyan", glowCyanParent, cyanB.ToMesh(real ? "NeonWallStripCyan|R" : "NeonWallStripCyan"),
                    real ? RealTubes() : glowCyanMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            if (pinkB.TriangleCount > 0)
                BiomePlaceUtil.PlaceSceneryMesh("NeonWallStripPink", glowPinkParent, pinkB.ToMesh(real ? "NeonWallStripPink|R" : "NeonWallStripPink"),
                    glowPinkMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
        }

        static void BuildNeonOverpasses(Transform shadowRoot, Transform glowCyanRoot, Transform glowPinkRoot, Transform glowWarmRoot,
                                        TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                        List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                        Material sceneryMat, Material glowCyanMat, Material glowPinkMat, Material glowWarmMat)
        {
            if (layout.OverpassWaypoints == null || layout.OverpassWaypoints.Length == 0) return;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            int n = centers.Count;
            float half = def.Width * 0.5f;
            float clearSpanHalf = half + 6.6f; // Grounded concrete piers sit safely OUTSIDE track walls!
            float deckClearY = 11.2f;          // Huge vertical headroom above cars & chase cameras.
            float bridgeHalfLen = half + 26.0f;
            float deckHalfDepth = 4.6f;

            Color concDark = real ? new Color(0.24f, 0.25f, 0.32f) : new Color(0.14f, 0.16f, 0.22f);
            Color concMid  = real ? new Color(0.42f, 0.43f, 0.51f) : new Color(0.24f, 0.27f, 0.36f);
            Color concTop  = real ? new Color(0.52f, 0.53f, 0.61f) : new Color(0.34f, 0.38f, 0.47f);
            Color asphalt  = new Color(0.11f, 0.12f, 0.17f);
            Color poleCol  = new Color(0.17f, 0.20f, 0.27f);

            for (int k = 0; k < layout.OverpassWaypoints.Length; k++)
            {
                int wp = layout.OverpassWaypoints[k];
                Vector3 c = centers[wp];
                Vector3 r = rights[wp];
                Vector3 f = (centers[(wp + 1) % n] - centers[(wp - 1 + n) % n]);
                f.y = 0f;
                if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                f.Normalize();

                Quaternion rot = Quaternion.LookRotation(f, Vector3.up);
                var bodyB = new SceneryMeshBuilder();
                var cyanB = new SceneryMeshBuilder();
                var pinkB = new SceneryMeshBuilder();
                var warmB = new SceneryMeshBuilder();

                // Main concrete box-girder road span high above track (+X spans across track, +Z is bridge depth).
                if (real) SetSurf(bodyB, RealLook.StainedWall, 0.52f, false, 0.32f);
                GreenWorldMeshes.AddAxisBox(bodyB, -bridgeHalfLen, bridgeHalfLen, deckClearY, deckClearY + 1.65f,
                    -deckHalfDepth, deckHalfDepth, concDark, concMid, asphalt, includeBottom: true);
                // Upper highway parapet guardrails along both edges of the overpass deck.
                if (real) SetSurf(bodyB, RealLook.ConcreteFloor, 0.50f, false, 0.16f);
                GreenWorldMeshes.AddAxisBox(bodyB, -bridgeHalfLen, bridgeHalfLen, deckClearY + 1.62f, deckClearY + 2.75f,
                    deckHalfDepth - 0.52f, deckHalfDepth + 0.08f, concDark, concMid, concTop);
                GreenWorldMeshes.AddAxisBox(bodyB, -bridgeHalfLen, bridgeHalfLen, deckClearY + 1.62f, deckClearY + 2.75f,
                    -(deckHalfDepth + 0.08f), -(deckHalfDepth - 0.52f), concDark, concMid, concTop);

                if (real)
                {
                    // Exposed steel girder edge stiffeners + spaced overhead clearance lamps (NOT continuous glowing strips!).
                    SetSurf(bodyB, RealLook.RustMetal, 0.42f, false, 0.28f);
                    for (float gx = -bridgeHalfLen + 4f; gx <= bridgeHalfLen - 4f; gx += 6f)
                    {
                        GreenWorldMeshes.AddAxisBox(bodyB, gx - 0.16f, gx + 0.16f, deckClearY - 0.12f, deckClearY + 1.58f,
                            deckHalfDepth - 0.04f, deckHalfDepth + 0.14f, concDark, poleCol, poleCol, true);
                        GreenWorldMeshes.AddAxisBox(bodyB, gx - 0.16f, gx + 0.16f, deckClearY - 0.12f, deckClearY + 1.58f,
                            -(deckHalfDepth + 0.14f), -(deckHalfDepth - 0.04f), concDark, poleCol, poleCol, true);
                    }
                    // Neon tubes along both edges of the deck, cyan on one side and pink on the other,
                    // with their shine on the girder and on the road below.
                    Color cy = NeonMineMeshes.NeonPaletteColor(1), pk = NeonMineMeshes.NeonPaletteColor(0);
                    float tx = bridgeHalfLen - 1f, ty = deckClearY + 0.50f, tz = deckHalfDepth + 0.20f;
                    NeonMineMeshes.AddRealNeonTubeChain(cyanB, bodyB, new Vector3(-tx, ty, tz), new Vector3(tx, ty, tz), Vector3.forward, cy, 3.6f, 0.18f, 0.045f, 0.150f);
                    NeonMineMeshes.AddRealNeonTubeChain(cyanB, bodyB, new Vector3(tx, ty, -tz), new Vector3(-tx, ty, -tz), Vector3.back, pk, 3.6f, 0.18f, 0.045f, 0.150f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float wz = s * (deckHalfDepth + 0.05f);
                        Color wc = s > 0 ? cy : pk;
                        Vector3 m0 = c + rot * new Vector3(-tx, ty, wz), m1 = c + rot * new Vector3(tx, ty, wz);
                        _pools.Band(m0, m1, m0 + Vector3.up * 1.25f, m1 + Vector3.up * 1.25f, wc, 9f, 9f);
                        _pools.Band(m0, m1, m0 - Vector3.up * 0.75f, m1 - Vector3.up * 0.75f, wc, 9f, 9f);
                        _pools.Ground(c + f * (s * (deckHalfDepth + 1.5f)), 8.5f, wc, 2.6f, TopHeight(field, half), 0.06f, 8);
                        HeadLights.AddLamp(c + f * (s * (deckHalfDepth + 1.2f)) + Vector3.up * (deckClearY - 2.5f), wc, 15f);
                    }
                }
                else
                {
                    // Under-deck neon edge tubes facing approaching traffic on both sides!
                    GreenWorldMeshes.AddAxisBox(cyanB, -bridgeHalfLen + 1f, bridgeHalfLen - 1f, deckClearY + 0.35f, deckClearY + 0.65f,
                        deckHalfDepth - 0.04f, deckHalfDepth + 0.18f, Color.white, Color.white, Color.white, true);
                    GreenWorldMeshes.AddAxisBox(pinkB, -bridgeHalfLen + 1f, bridgeHalfLen - 1f, deckClearY + 0.35f, deckClearY + 0.65f,
                        -(deckHalfDepth + 0.18f), -(deckHalfDepth - 0.04f), Color.white, Color.white, Color.white, true);
                }

                // Overhead lamp posts lining the overpass upper deck for unmistakable urban highway scale!
                if (real) SetSurf(bodyB, RealLook.PaintedSteel, 0.38f, false, 0.16f);
                for (float lx = -bridgeHalfLen + 5f; lx <= bridgeHalfLen - 5f; lx += 12f)
                {
                    FoliageMeshes.AddCylinder(bodyB, new Vector3(lx, deckClearY + 2.65f, deckHalfDepth - 0.25f),
                        new Vector3(lx, deckClearY + 6.45f, deckHalfDepth - 0.25f), 0.14f, 0.10f, 6, concDark, poleCol, true, false);
                    if (real)
                    {
                        GreenWorldMeshes.AddAxisBox(bodyB, lx - 0.24f, lx + 0.24f, deckClearY + 6.38f, deckClearY + 6.56f,
                            deckHalfDepth - 0.72f, deckHalfDepth + 0.12f, concDark, poleCol, poleCol, true);
                        GreenWorldMeshes.AddAxisBox(warmB, lx - 0.20f, lx + 0.20f, deckClearY + 6.26f, deckClearY + 6.39f,
                            deckHalfDepth - 0.66f, deckHalfDepth + 0.06f, Color.white, Color.white, Color.white, true);
                    }
                    else
                    {
                        GreenWorldMeshes.AddAxisBox(cyanB, lx - 0.28f, lx + 0.28f, deckClearY + 6.25f, deckClearY + 6.52f,
                            deckHalfDepth - 0.65f, deckHalfDepth + 0.10f, Color.white, Color.white, Color.white, true);
                    }
                }

                // Four grounded concrete T-piers: twin roadside piers outside Wall_L / Wall_R + twin outer ramp abutments.
                float[] pierXs = { -clearSpanHalf, clearSpanHalf, -(bridgeHalfLen - 3.5f), bridgeHalfLen - 3.5f };
                for (int p = 0; p < pierXs.Length; p++)
                {
                    float px = pierXs[p];
                    if (real) SetSurf(bodyB, RealLook.StainedWall, 0.52f, false, 0.26f);
                    GreenWorldMeshes.AddAxisBox(bodyB, px - 1.25f, px + 1.25f, -3.5f, deckClearY - 0.6f,
                        -1.55f, 1.55f, concDark, concMid, concTop);
                    if (real)
                    {
                        SetSurf(bodyB, RealLook.StoneBlock, 0.50f, false, 0.34f);
                        GreenWorldMeshes.AddAxisBox(bodyB, px - 1.48f, px + 1.48f, -1.0f, 0.95f, -1.78f, 1.78f, concDark, concMid, concMid);
                        SetSurf(bodyB, RealLook.ConcreteFloor, 0.50f, false, 0.22f);
                    }
                    // Flared concrete pier cap beam supporting the deck girder.
                    GreenWorldMeshes.AddAxisBox(bodyB, px - 1.55f, px + 1.55f, deckClearY - 0.75f, deckClearY + 0.08f,
                        -deckHalfDepth + 0.35f, deckHalfDepth - 0.35f, concDark, concMid, concTop, true);
                }

                var go = BiomePlaceUtil.PlaceSceneryMesh("BridgePier", shadowRoot, bodyB.ToMesh("NeonOverpass_" + k + (real ? "|R" : "")),
                    sceneryMat, c, rot, Vector3.one, castShadows: true);
                // Colliders STRICTLY on the grounded outer side piers — NEVER spanning over the track!
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(-clearSpanHalf, deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3( clearSpanHalf, deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(-(bridgeHalfLen - 3.5f), deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(  bridgeHalfLen - 3.5f,  deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));

                if (cyanB.TriangleCount > 0)
                    BiomePlaceUtil.PlaceSceneryMesh("NeonOverpassGlowC_" + k, glowCyanRoot, cyanB.ToMesh("NeonOverpassGlowC_" + k),
                        real ? RealTubes() : glowCyanMat, c, rot, Vector3.one, castShadows: false);
                if (pinkB.TriangleCount > 0)
                    BiomePlaceUtil.PlaceSceneryMesh("NeonOverpassGlowP_" + k, glowPinkRoot, pinkB.ToMesh("NeonOverpassGlowP_" + k),
                        glowPinkMat, c, rot, Vector3.one, castShadows: false);
                if (warmB.TriangleCount > 0)
                    BiomePlaceUtil.PlaceSceneryMesh("NeonOverpassGlowW_" + k, glowWarmRoot, warmB.ToMesh("NeonOverpassGlowW_" + k),
                        glowWarmMat, c, rot, Vector3.one, castShadows: false);

                // Reserve footprints around the grounded piers so buildings don't clip into them.
                placed.Add(new BiomeFootprint(c.x - r.x * clearSpanHalf, c.z - r.z * clearSpanHalf, 7.5f));
                placed.Add(new BiomeFootprint(c.x + r.x * clearSpanHalf, c.z + r.z * clearSpanHalf, 7.5f));
                placed.Add(new BiomeFootprint(c.x - r.x * (bridgeHalfLen - 3.5f), c.z - r.z * (bridgeHalfLen - 3.5f), 8.5f));
                placed.Add(new BiomeFootprint(c.x + r.x * (bridgeHalfLen - 3.5f), c.z + r.z * (bridgeHalfLen - 3.5f), 8.5f));
            }
        }

        static void BuildNeonMonorail(Transform shadowRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                      Transform glowWarmRoot, Transform glowBlueRoot,
                                      TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                      List<BiomeFootprint> placed,
                                      Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                      Material glowWarmMat, Material glowBlueMat)
        {
            Vector3[] pts = layout.MonorailPoints;
            if (pts == null || pts.Length < 4) return;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            float half = def.Width * 0.5f;
            var railB = new SceneryMeshBuilder();
            var glowB = new SceneryMeshBuilder();

            Color beamDark = real ? new Color(0.24f, 0.25f, 0.33f) : new Color(0.15f, 0.18f, 0.24f);
            Color beamMid  = real ? new Color(0.42f, 0.43f, 0.52f) : new Color(0.27f, 0.31f, 0.40f);
            Color beamTop  = real ? new Color(0.52f, 0.54f, 0.62f) : new Color(0.38f, 0.42f, 0.52f);
            Color rustCol  = new Color(0.28f, 0.22f, 0.18f);

            // Continuous concrete monorail guideway beam + power rails / neon tubes.
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                Vector3 seg = b - a;
                if (seg.sqrMagnitude < 0.1f) continue;

                if (real) SetSurf(railB, RealLook.StainedWall, 0.52f, false, 0.24f);
                GreenWorldMeshes.AddOrientedBeam(railB, a, b, 1.05f, 0.92f, beamDark, beamTop, Vector3.up);

                Vector3 dir = seg.normalized;
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
                if (real)
                {
                    // Bolted steel conductor rails along flanks + spaced guideway beacon lamps every 2 spans!
                    SetSurf(railB, RealLook.RustMetal, 0.45f, false, 0.20f);
                    GreenWorldMeshes.AddOrientedBeam(railB, a + side * 1.08f, b + side * 1.08f, 0.06f, 0.12f, beamDark, rustCol, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(railB, a - side * 1.08f, b - side * 1.08f, 0.06f, 0.12f, beamDark, rustCol, Vector3.up);
                    // Violet neon tube under each conductor rail with its shine on the concrete beam.
                    Color vi = NeonMineMeshes.NeonPaletteColor(2);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 o = side * (s * 1.14f) - Vector3.up * 0.42f;
                        NeonMineMeshes.AddRealNeonTubeChain(glowB, null, a + o, b + o, side * s, vi, 4.0f, 0.2f, 0.040f, 0.130f, false);
                        Vector3 wo = side * (s * 1.07f) - Vector3.up * 0.42f;
                        _pools.Band(a + wo, b + wo, a + wo + Vector3.up * 0.95f, b + wo + Vector3.up * 0.95f, vi, 8f, 8f);
                    }
                }
                else
                {
                    // Side glowing guideway power rail along both flanks of the concrete beam.
                    GreenWorldMeshes.AddOrientedBeam(glowB, a + side * 1.08f, b + side * 1.08f, 0.08f, 0.16f, Color.white, Color.white, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(glowB, a - side * 1.08f, b - side * 1.08f, 0.08f, 0.16f, Color.white, Color.white, Vector3.up);
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("MonorailGuideway", shadowRoot, railB.ToMesh(real ? "MonorailGuideway|R" : "MonorailGuideway"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            if (glowB.TriangleCount > 0)
                BiomePlaceUtil.PlaceSceneryMesh("MonorailGlowRail", glowCyanRoot, glowB.ToMesh(real ? "MonorailGlowRail|R" : "MonorailGlowRail"),
                    real ? RealTubes() : glowCyanMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

            // Grounded concrete T-piers placed strictly ONLY where clear of the road & shortcuts!
            for (int i = 1; i < pts.Length - 1; i += 2)
            {
                Vector3 topPt = pts[i];
                if (!field.IsClearOfRoad(topPt, half + 6.4f) || !field.IsClearOfShortcut(topPt, 7.5f))
                    continue;
                if (!BiomePlaceUtil.HasSpace(placed, topPt.x, topPt.z, 5.2f))
                    continue;

                float groundY = TrackTerrain.SampleHeight(topPt.x, topPt.z);
                float pierH = Mathf.Max(4f, topPt.y - 0.85f - groundY);
                Vector3 fwd = (pts[i + 1] - pts[i - 1]);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up);

                var pierB = new SceneryMeshBuilder();
                if (real) SetSurf(pierB, RealLook.StainedWall, 0.52f, false, 0.24f);
                GreenWorldMeshes.AddAxisBox(pierB, -0.82f, 0.82f, -2.5f, pierH, -0.88f, 0.88f, beamDark, beamMid, beamTop);
                if (real) SetSurf(pierB, RealLook.ConcreteFloor, 0.50f, false, 0.20f);
                GreenWorldMeshes.AddAxisBox(pierB, -1.55f, 1.55f, pierH - 0.72f, pierH + 0.25f, -1.05f, 1.05f, beamDark, beamMid, beamTop, true);

                var pierGo = BiomePlaceUtil.PlaceSceneryMesh("BridgePier", shadowRoot, pierB.ToMesh("MonorailPier_" + i + (real ? "|R" : "")),
                    sceneryMat, new Vector3(topPt.x, groundY, topPt.z), rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(pierGo, new Vector3(0f, pierH * 0.5f, 0f), new Vector3(1.8f, pierH, 1.9f));
                placed.Add(new BiomeFootprint(topPt.x, topPt.z, 4.8f));
            }

            // Two sleek articulated commuter monorail trains perched high on the guideway!
            NeonMineMeshes.PairedMesh train = NeonMineMeshes.GetMonorailTrain();
            int[] trainIdxs = { Mathf.Clamp(pts.Length / 3, 2, pts.Length - 3), Mathf.Clamp((pts.Length * 2) / 3, 3, pts.Length - 3) };
            for (int t = 0; t < trainIdxs.Length; t++)
            {
                int idx = trainIdxs[t];
                Vector3 tp = pts[idx] + Vector3.up * 0.90f;
                Vector3 tf = (pts[idx + 1] - pts[idx - 1]);
                tf.y = 0f;
                if (tf.sqrMagnitude < 0.01f) tf = Vector3.forward;
                Quaternion trot = Quaternion.LookRotation(tf.normalized, Vector3.up);

                BiomePlaceUtil.PlaceSceneryMesh("MonorailTrain_" + t, shadowRoot, train.Body,
                    sceneryMat, tp, trot, Vector3.one, castShadows: false);
                Transform tGlowRoot = real ? (t == 0 ? glowWarmRoot : glowBlueRoot) : (t == 0 ? glowCyanRoot : glowPinkRoot);
                Material  tGlowMat  = real ? (t == 0 ? glowWarmMat  : glowBlueMat)  : (t == 0 ? glowCyanMat  : glowPinkMat);
                BiomePlaceUtil.PlaceSceneryMesh("MonorailTrainGlow_" + t, tGlowRoot, train.Glow,
                    tGlowMat, tp, trot, Vector3.one, castShadows: false);
            }
        }

        static void BuildNeonPuddles(Transform puddleRoot, Transform glowCyanRoot, Transform glowPinkRoot, Transform glowWarmRoot,
                                     FantasyWorldLayout.NeonLayoutData layout,
                                     Material puddleMat, Material glowCyanMat, Material glowPinkMat, Material glowWarmMat, int seed)
        {
            if (layout.Puddles == null) return;
            bool real = SceneryMeshBuilder.BakeSurfaces;
            for (int i = 0; i < layout.Puddles.Count; i++)
            {
                var site = layout.Puddles[i];
                site.SurfaceY = TrackTerrain.SampleHeight(site.Center.x, site.Center.z) + 0.045f;
                Mesh puddleMesh = real
                    ? NeonMineMeshes.BuildRealPuddleMesh(site, seed + i * 31, isMine: false)
                    : DunesBeachMeshes.BuildBasinWaterMesh(site, seed + i * 31);
                BiomePlaceUtil.PlaceSceneryMesh("NeonPuddle_" + i, puddleRoot, puddleMesh,
                    puddleMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                // Reflection shimmer bars lying flat across the wet dark puddle surface!
                var shimB = new SceneryMeshBuilder();
                float cy = site.SurfaceY + 0.022f;
                float cYaw = Mathf.Cos(site.YawRad);
                float sYaw = Mathf.Sin(site.YawRad);
                Color reflCol = real ? new Color(0.54f, 0.56f, 0.62f) : Color.white;
                float barHalfW = real ? 0.075f : 0.14f;
                for (int r = -1; r <= 1; r++)
                {
                    float lx0 = -site.RadiusX * (0.44f - Mathf.Abs(r) * 0.10f);
                    float lx1 =  site.RadiusX * (0.44f - Mathf.Abs(r) * 0.10f);
                    float lz = r * site.RadiusZ * 0.28f;
                    Vector3 pa = new Vector3(site.Center.x + lx0 * cYaw - lz * sYaw, cy, site.Center.z + lx0 * sYaw + lz * cYaw);
                    Vector3 pb = new Vector3(site.Center.x + lx1 * cYaw - lz * sYaw, cy, site.Center.z + lx1 * sYaw + lz * cYaw);
                    GreenWorldMeshes.AddOrientedBeam(shimB, pa, pb, barHalfW, 0.014f, reflCol, reflCol, Vector3.up);
                }
                int mode = real ? (i % 3) : (i & 1);
                Transform rRoot = mode == 1 ? glowPinkRoot : (mode == 2 ? glowWarmRoot : glowCyanRoot);
                Material  rMat  = mode == 1 ? glowPinkMat  : (mode == 2 ? glowWarmMat  : glowCyanMat);
                BiomePlaceUtil.PlaceSceneryMesh("NeonPuddleRefl_" + i, rRoot,
                    shimB.ToMesh("NeonPuddleRefl_" + i), rMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
        }

        static void BuildNeonSkyscrapers(Transform shadowRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                         Transform glowWarmRoot, Transform glowBlueRoot,
                                         TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                         List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                         Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                         Material glowWarmMat, Material glowBlueMat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Primary city blocks flanking both sides of the circuit (dense downtown canyon feel!).
            int step = Mathf.Max(4, n / 38);
            for (int i = 0; i < n; i += step)
            {
                int iNext = (i + 1) % n;
                Vector3 tang = centers[iNext] - centers[i];
                tang.y = 0f;
                if (tang.sqrMagnitude < 0.01f) tang = Vector3.forward;
                tang.Normalize();

                for (int side = -1; side <= 1; side += 2)
                {
                    int hIdx = i * 3 + (side > 0 ? 1 : 0);
                    if (SceneryNoise.Hash(hIdx, seed, 5) < 0.14f) continue;

                    int v = BiomePlaceUtil.ModHash(seed + hIdx * 17, 6);
                    bool real = SceneryMeshBuilder.BakeSurfaces;
                    // Real towers have one street side with shops; it must look at the road (local +Z or +X).
                    bool streetOnZ = (hIdx & 1) != 0;
                    var sk = real
                        ? NeonMineMeshes.GetRealRow1Skyscraper(v, streetOnZ, BiomePlaceUtil.ModHash(seed + hIdx * 7, 4))
                        : NeonMineMeshes.GetSkyscraper(v);
                    float sclXZ = Mathf.Lerp(0.88f, 1.20f, SceneryNoise.Hash(hIdx, seed, 13));
                    float sclY  = Mathf.Lerp(0.82f, 1.28f, SceneryNoise.Hash(hIdx, seed, 19));
                    float fpR   = Mathf.Max(sk.HalfW, sk.HalfD) * sclXZ + 2.6f;

                    float off = half + fpR + 5.0f + SceneryNoise.Hash(hIdx, seed, 29) * 20.0f;
                    Vector3 pos = centers[i] + rights[i] * (side * off);

                    if (!field.IsClearOfRoad(pos, half + fpR + 3.5f)) continue;
                    if (!field.IsClearOfShortcut(pos, fpR + 4.5f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.Puddles, pos.x, pos.z, fpR * 0.65f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, fpR)) continue;

                    float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                    // Snap skyscraper facade cleanly parallel to the adjacent city avenue!
                    float snapYaw = Mathf.Atan2(tang.x, tang.z) * Mathf.Rad2Deg + ((hIdx & 1) == 0 ? 0f : 90f);
                    Quaternion rot = Quaternion.Euler(0f, snapYaw, 0f);
                    if (real)
                    {
                        // Half a turn keeps the footprint and the collider exactly where they are.
                        Vector3 street = rot * (streetOnZ ? Vector3.forward : Vector3.right);
                        if (Vector3.Dot(street, centers[i] - pos) < 0f) rot = Quaternion.Euler(0f, snapYaw + 180f, 0f);
                        street = rot * (streetOnZ ? Vector3.forward : Vector3.right);
                        // Light of the shop windows on the pavement.
                        float face = (streetOnZ ? sk.HalfD : sk.HalfW) * sclXZ;
                        _pools.Ground(pos + street * (face + 0.8f), 5.2f, new Color(1.00f, 0.74f, 0.42f), 2.2f, TopHeight(field, half), 0.05f, 5);
                    }
                    Vector3 scale = new Vector3(sclXZ, sclY, sclXZ);
                    Vector3 wPos = new Vector3(pos.x, gy - 0.35f, pos.z);

                    PlaceSkyscraperInstance(sk, shadowRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowBlueRoot,
                        sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowBlueMat,
                        wPos, rot, scale, pinkAccent: (hIdx & 1) == 1, addCollider: true);
                    placed.Add(new BiomeFootprint(pos.x, pos.z, fpR));
                }
            }

            // 2. Second downtown infield & mid-ring grid so aerial View 4 has rich skyscraper density everywhere!
            float minX = field.TrackMin.x - 52f;
            float maxX = field.TrackMax.x + 52f;
            float minZ = field.TrackMin.z - 52f;
            float maxZ = field.TrackMax.z + 52f;
            const float blockStep = 24.5f;

            for (float gx = minX; gx <= maxX; gx += blockStep)
            {
                for (float gz = minZ; gz <= maxZ; gz += blockStep)
                {
                    int cx = Mathf.RoundToInt(gx);
                    int cz = Mathf.RoundToInt(gz);
                    if (SceneryNoise.Hash(cx, cz, seed + 401) < 0.34f) continue;

                    float px = gx + (SceneryNoise.Hash(cx, cz, seed + 409) - 0.5f) * 7.0f;
                    float pz = gz + (SceneryNoise.Hash(cx, cz, seed + 419) - 0.5f) * 7.0f;
                    Vector3 pos = new Vector3(px, 0f, pz);

                    int v = BiomePlaceUtil.ModHash(seed + cx * 31 + cz * 17, 6);
                    var sk = NeonMineMeshes.GetSkyscraper(v);
                    if (SceneryMeshBuilder.BakeSurfaces)
                    {
                        float dRoad, yRoad;
                        int wpRoad;
                        field.QueryTrack(px, pz, out dRoad, out yRoad, out wpRoad);
                        Vector3 away = pos - centers[wpRoad];
                        away.y = 0f;
                        away = Quaternion.Euler(0f, -90f * BiomePlaceUtil.ModHash(seed + cx * 13 + cz * 29, 4), 0f) * away;
                        int awayFace = Mathf.Abs(away.z) > Mathf.Abs(away.x) ? (away.z > 0f ? 0 : 1) : (away.x > 0f ? 2 : 3);
                        sk = NeonMineMeshes.GetRealMidSkyscraper(v, awayFace, BiomePlaceUtil.ModHash(seed + cx * 5 + cz * 11, 4));
                    }
                    float sclXZ = Mathf.Lerp(0.90f, 1.24f, SceneryNoise.Hash(cx, cz, seed + 431));
                    float sclY  = Mathf.Lerp(0.85f, 1.38f, SceneryNoise.Hash(cx, cz, seed + 439));
                    float fpR   = Mathf.Max(sk.HalfW, sk.HalfD) * sclXZ + 2.5f;

                    if (!field.IsClearOfRoad(pos, half + fpR + 6.5f)) continue;
                    if (!field.IsClearOfShortcut(pos, fpR + 6.0f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.Puddles, px, pz, fpR * 0.65f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, px, pz, fpR)) continue;

                    float gy = TrackTerrain.SampleHeight(px, pz);
                    float yaw = BiomePlaceUtil.ModHash(seed + cx * 13 + cz * 29, 4) * 90f;
                    PlaceSkyscraperInstance(sk, shadowRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowBlueRoot,
                        sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowBlueMat,
                        new Vector3(px, gy - 0.35f, pz), Quaternion.Euler(0f, yaw, 0f),
                        new Vector3(sclXZ, sclY, sclXZ), pinkAccent: ((cx + cz) & 1) == 0, addCollider: true);
                    placed.Add(new BiomeFootprint(px, pz, fpR));
                }
            }
        }

        static void PlaceSkyscraperInstance(NeonMineMeshes.SkyscraperSet sk,
                                            Transform shadowRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                            Transform glowWarmRoot, Transform glowBlueRoot,
                                            Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                            Material glowWarmMat, Material glowBlueMat,
                                            Vector3 pos, Quaternion rot, Vector3 scale, bool pinkAccent, bool addCollider)
        {
            var go = BiomePlaceUtil.PlaceSceneryMesh(addCollider ? "MesaButte" : "FarSkyBody", shadowRoot, sk.Body,
                sceneryMat, pos, rot, scale, castShadows: addCollider);
            if (addCollider)
            {
                BiomePlaceUtil.AddSimpleBoxCollider(go,
                    new Vector3(0f, sk.TotalH * 0.45f, 0f),
                    new Vector3(sk.HalfW * 1.92f, sk.TotalH * 0.90f, sk.HalfD * 1.92f));
            }
            if (sk.WinWarm != null)
                BiomePlaceUtil.PlaceSceneryMesh("SkyWinW", glowWarmRoot, sk.WinWarm, glowWarmMat, pos, rot, scale, false);
            if (sk.WinCool != null)
                BiomePlaceUtil.PlaceSceneryMesh("SkyWinC", glowBlueRoot, sk.WinCool, glowBlueMat, pos, rot, scale, false);
            if (sk.AccentNeon != null)
                BiomePlaceUtil.PlaceSceneryMesh("SkyNeon", pinkAccent ? glowPinkRoot : glowCyanRoot,
                    sk.AccentNeon, SceneryMeshBuilder.BakeSurfaces ? RealTubes() : (pinkAccent ? glowPinkMat : glowCyanMat), pos, rot, scale, false);
        }

        static void BuildNeonSignsAndBillboards(Transform shadowRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                                TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                                List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                                Material sceneryMat, Material glowCyanMat, Material glowPinkMat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Shape-Only Neon Tube Signs lining both sides of the circuit (arrows, circles, waves, stars, diamonds!).
            int signStep = Mathf.Max(5, n / 24);
            for (int i = 4; i < n; i += signStep)
            {
                int side = ((i / signStep) & 1) == 0 ? 1 : -1;
                float off = half + 5.6f + SceneryNoise.Hash(i, seed, 7) * 3.8f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 4.8f) || !field.IsClearOfShortcut(pos, 5.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.6f)) continue;

                bool real = SceneryMeshBuilder.BakeSurfaces;
                int v = BiomePlaceUtil.ModHash(seed + i * 19, 5);
                int pair = BiomePlaceUtil.ModHash(seed + i * 7, 4);
                var sign = real ? NeonMineMeshes.GetRealNeonSign((i / signStep) % 6, pair) : NeonMineMeshes.GetNeonSign(v);
                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 toRoad = (centers[i] - pos);
                toRoad.y = 0f;
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                // Angle sign nicely ~35 degrees toward oncoming traffic so chase cameras see the glowing shape!
                Vector3 faceDir = (toRoad.normalized * 0.72f - fwd.normalized * 0.68f).normalized;
                Quaternion rot = Quaternion.LookRotation(faceDir, Vector3.up);
                Vector3 wPos = new Vector3(pos.x, gy - 0.10f, pos.z);
                float sc = Mathf.Lerp(0.95f, 1.25f, SceneryNoise.Hash(i, seed, 23));
                // Real signs are drawn a third larger; the collider stays the slim post it always was.
                float grow = real ? 1.34f : 1f;
                Vector3 scale = Vector3.one * (sc * grow);

                var go = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot, sign.Frame,
                    sceneryMat, wPos, rot, scale, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, sign.Height * 0.5f / grow, 0f), new Vector3(1.1f, sign.Height, 1.1f) / grow);

                if (real)
                {
                    Color sc0 = NeonMineMeshes.NeonPaletteColor(pair);
                    Vector3 mid = wPos + Vector3.up * (sign.Height * 0.74f * sc * grow);
                    HeadLights.AddLamp(mid + faceDir * 2.6f, sc0, 15f);
                    _pools.Ground(wPos + faceDir * 2.4f, 6.4f, sc0, 4.0f, TopHeight(field, half), 0.05f, 7);
                }

                bool swap = (i & 1) == 1;
                BiomePlaceUtil.PlaceSceneryMesh("NeonSignGlowA", swap ? glowPinkRoot : glowCyanRoot, sign.GlowA,
                    real ? RealTubes() : swap ? glowPinkMat : glowCyanMat, wPos, rot, scale, false);
                BiomePlaceUtil.PlaceSceneryMesh("NeonSignGlowB", swap ? glowCyanRoot : glowPinkRoot, sign.GlowB,
                    real ? RealTubes() : swap ? glowCyanMat : glowPinkMat, wPos, rot, scale, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.5f));
            }

            // 2. Abstract Colour-Block Billboards (ZERO text/letters/numbers!) set slightly further back along turns!
            int bbStep = Mathf.Max(8, n / 14);
            for (int i = 10; i < n; i += bbStep)
            {
                int side = ((i / bbStep) & 1) == 0 ? -1 : 1;
                float off = half + 11.2f + SceneryNoise.Hash(i, seed, 53) * 6.5f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 9.2f) || !field.IsClearOfShortcut(pos, 8.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 5.8f)) continue;

                int v = BiomePlaceUtil.ModHash(seed + i * 29, 4);
                var bb = NeonMineMeshes.GetBillboard(v);
                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 toRoad = (centers[i] - pos);
                toRoad.y = 0f;
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                Vector3 faceDir = (toRoad.normalized * 0.80f - fwd.normalized * 0.60f).normalized;
                Quaternion rot = Quaternion.LookRotation(faceDir, Vector3.up);
                Vector3 wPos = new Vector3(pos.x, gy - 0.15f, pos.z);

                var go = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot, bb.Body,
                    sceneryMat, wPos, rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, bb.Height * 0.45f, 0f), new Vector3(bb.HalfW * 1.6f, bb.Height * 0.9f, 1.4f));

                bool pinkFrame = (v & 1) == 1;
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    // Three flood lamps shine down on the picture.
                    for (int fl = -1; fl <= 1; fl++)
                        _pools.Face(wPos + rot * new Vector3(fl * 2.85f, 8.1f, 0.36f), rot * Vector3.right, Vector3.up, 2.9f, 3.3f, new Color(1.00f, 0.93f, 0.82f), 7.5f);
                    _pools.Ground(wPos + rot * new Vector3(0f, 0f, 3.2f), 5.5f, pinkFrame ? NeonPinkCol : NeonCyanCol, 2.0f, TopHeight(field, half), 0.05f, 5);
                }
                BiomePlaceUtil.PlaceSceneryMesh("BillboardGlow", pinkFrame ? glowPinkRoot : glowCyanRoot, bb.GlowBorder,
                    pinkFrame ? glowPinkMat : glowCyanMat, wPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 5.6f));
            }
        }

        static void BuildNeonStreetAndVerge(Transform shadowRoot, Transform detailRoot,
                                            Transform glowCyanRoot, Transform glowPinkRoot, Transform glowWarmRoot, Transform glowRedRoot,
                                            TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                            List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                            Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                            Material glowWarmMat, Material glowRedMat, int seed)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            int n = centers.Count;
            float half = def.Width * 0.5f;
            var lamp = NeonMineMeshes.GetStreetLamp();

            // 1. Arched urban street lamps lining both sides of the circuit.
            int lampStep = Mathf.Max(4, n / 34);
            for (int i = 2; i < n; i += lampStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (((i / lampStep) + (side > 0 ? 1 : 0)) % 2 != 0 && (i % (lampStep * 3) != 2)) continue;
                    Vector3 pos = centers[i] + rights[i] * (side * (half + 3.55f));
                    if (!field.IsClearOfRoad(pos, half + 3.1f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.8f)) continue;

                    float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                    Vector3 inward = (centers[i] - pos);
                    inward.y = 0f;
                    Quaternion rot = Quaternion.LookRotation(inward.normalized, Vector3.up);
                    Vector3 wPos = new Vector3(pos.x, gy - 0.08f, pos.z);

                    var go = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot, lamp.Body,
                        sceneryMat, wPos, rot, Vector3.one, castShadows: true);
                    BiomePlaceUtil.AddSimpleCapsuleCollider(go, new Vector3(0f, 2.8f, 0f), 0.34f, 5.6f);

                    bool warmLamp = real
                        ? (((i + (side > 0 ? 1 : 0)) % 3) != 0) // realistic mix: mostly warm sodium + cool cyan LED lamps
                        : (((i + (side > 0 ? 1 : 0)) % 3) == 0);
                    BiomePlaceUtil.PlaceSceneryMesh("StreetLampGlow", warmLamp ? glowWarmRoot : glowCyanRoot,
                        lamp.Glow, real ? RealLook.Glow(warmLamp ? new Color(1.00f, 0.80f, 0.52f) : new Color(0.80f, 0.92f, 1.00f), 4.2f) : warmLamp ? glowWarmMat : glowCyanMat, wPos, rot, Vector3.one, false);
                    if (real)
                    {
                        Color lc = warmLamp ? new Color(1.00f, 0.68f, 0.36f) : new Color(0.62f, 0.84f, 1.00f);
                        Vector3 head = wPos + rot * new Vector3(0f, 5.9f, 1.95f);
                        HeadLights.AddLamp(head - Vector3.up * 0.4f, lc, 13f);
                        _pools.Ground(new Vector3(head.x, 0f, head.z) + rot * Vector3.forward * 1.2f, 8.2f, lc, 5.2f, TopHeight(field, half), 0.06f, 9);
                    }
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 1.8f));
                }
            }

            // 2. Simple crafted parked cars neatly aligned along roadside bays & urban plazas!
            int carStep = Mathf.Max(5, n / 28);
            for (int i = 5; i < n; i += carStep)
            {
                int side = ((i / carStep) & 1) == 0 ? 1 : -1;
                float off = half + 6.8f + SceneryNoise.Hash(i, seed, 71) * 4.5f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 5.6f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.Puddles, pos.x, pos.z, 2.2f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.4f)) continue;

                int cv = BiomePlaceUtil.ModHash(seed + i * 23, 3);
                var car = NeonMineMeshes.GetParkedCar(cv);
                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                if ((i & 1) == 1) fwd = -fwd;
                Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                Vector3 wPos = new Vector3(pos.x, gy, pos.z);

                var go = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot, car.Body,
                    sceneryMat, wPos, rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, 0.85f, 0f), new Vector3(2.0f, 1.6f, 4.4f));
                BiomePlaceUtil.PlaceSceneryMesh("ParkedCarHead", real ? glowWarmRoot : glowCyanRoot, car.Headlights,
                    real ? glowWarmMat : glowCyanMat, wPos, rot, Vector3.one, false);
                BiomePlaceUtil.PlaceSceneryMesh("ParkedCarTail", real ? glowRedRoot : glowPinkRoot, car.Taillights,
                    real ? glowRedMat : glowPinkMat, wPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.3f));
            }

            // 3. Dense 0-15 m urban sidewalk verge clutter (planters, transformer boxes, traffic bollards).
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (SceneryNoise.Hash(i, side + 9, seed + 191) < 0.42f) continue;
                    float off = half + 3.8f + SceneryNoise.Hash(i, side + 17, seed + 199) * 8.5f;
                    Vector3 pos = centers[i] + rights[i] * (side * off);
                    if (!field.IsClearOfRoad(pos, half + 3.3f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.Puddles, pos.x, pos.z, 1.6f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.2f)) continue;

                    float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                    int pv = BiomePlaceUtil.ModHash(seed + i * 11 + side * 7, 3);
                    Vector3 fwd = centers[(i + 1) % n] - centers[i];
                    fwd.y = 0f;
                    Quaternion rot = fwd.sqrMagnitude > 0.01f ? Quaternion.LookRotation(fwd.normalized, Vector3.up) : Quaternion.identity;

                    // PlaceMesh applies RealMesh.SetMaterials so planter shrubs (submesh 1 leaves) get RealLook.Leaves()!
                    PlaceMesh("UrbanVerge_" + pv, detailRoot, NeonMineMeshes.GetUrbanVergeProp(pv),
                        sceneryMat, new Vector3(pos.x, gy - 0.05f, pos.z), rot, Vector3.one, castShadows: false);
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 1.9f));
                }
            }
        }

        static void BuildNeonRealStreetDetails(Transform detailRoot,
                                               Transform glowCyanRoot, Transform glowPinkRoot, Transform glowWarmRoot,
                                               Transform glowRedRoot, Transform glowGreenRoot,
                                               TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                               List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                               Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                               Material glowWarmMat, Material glowRedMat, Material glowGreenMat, int seed)
        {
            var rng = new System.Random(seed ^ 0x57EE7);
            bool isBest = LookSettings.Current == LookTier.Best;
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Illuminated urban bus shelters along wide sidewalks (no colliders, strictly off-road).
            int targetShelters = isBest ? 9 : 5;
            int shelterStep = Mathf.Max(6, n / (targetShelters + 2));
            int sheltersPlaced = 0;
            for (int i = 14; i < n - 8 && sheltersPlaced < targetShelters; i += shelterStep)
            {
                int side = (sheltersPlaced & 1) == 0 ? 1 : -1;
                Vector3 pos = centers[i] + rights[i] * (side * (half + 5.6f));
                if (!field.IsClearOfRoad(pos, half + 4.8f) || !field.IsClearOfShortcut(pos, 5.5f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.Puddles, pos.x, pos.z, 2.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.0f)) continue;

                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 inward = centers[i] - pos;
                inward.y = 0f;
                Quaternion rot = Quaternion.LookRotation(inward.normalized, Vector3.up);
                Vector3 wPos = new Vector3(pos.x, gy - 0.04f, pos.z);

                var sh = NeonMineMeshes.GetRealBusShelter(sheltersPlaced & 1);
                PlaceMesh("NeonBusShelter_" + sheltersPlaced, detailRoot, sh.Body, sceneryMat, wPos, rot, Vector3.one, false);
                bool coolLight = (sheltersPlaced & 1) == 0;
                BiomePlaceUtil.PlaceSceneryMesh("NeonBusShelterGlow_" + sheltersPlaced,
                    coolLight ? glowCyanRoot : glowWarmRoot, sh.Glow,
                    coolLight ? glowCyanMat : glowWarmMat, wPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 2.8f));
                sheltersPlaced++;
            }

            // 2. Cantilever urban traffic lights beside road verges (pole outside wall, arm at y=6.6 m!).
            int targetLights = isBest ? 10 : 6;
            int tlStep = Mathf.Max(6, n / (targetLights + 2));
            int tlPlaced = 0;
            for (int i = 10; i < n - 6 && tlPlaced < targetLights; i += tlStep)
            {
                int side = (tlPlaced & 1) == 0 ? -1 : 1;
                Vector3 pos = centers[i] + rights[i] * (side * (half + 3.55f));
                if (!field.IsClearOfRoad(pos, half + 3.15f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.8f)) continue;

                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 inward = centers[i] - pos;
                inward.y = 0f;
                Quaternion rot = Quaternion.LookRotation(inward.normalized, Vector3.up);
                Vector3 wPos = new Vector3(pos.x, gy - 0.06f, pos.z);

                int tlVar = rng.Next(3);
                var tl = NeonMineMeshes.GetRealTrafficLight(tlVar);
                PlaceMesh("NeonTrafficLight_" + tlPlaced, detailRoot, tl.Body, sceneryMat, wPos, rot, Vector3.one, false);
                if (tl.GlowRed != null)
                    BiomePlaceUtil.PlaceSceneryMesh("NeonTrafficRed_" + tlPlaced, glowRedRoot, tl.GlowRed, glowRedMat, wPos, rot, Vector3.one, false);
                if (tl.GlowAmber != null)
                    BiomePlaceUtil.PlaceSceneryMesh("NeonTrafficAmb_" + tlPlaced, glowWarmRoot, tl.GlowAmber, glowWarmMat, wPos, rot, Vector3.one, false);
                if (tl.GlowGreen != null)
                    BiomePlaceUtil.PlaceSceneryMesh("NeonTrafficGrn_" + tlPlaced, glowGreenRoot, tl.GlowGreen, glowGreenMat, wPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 1.6f));
                tlPlaced++;
            }

            // 3. Overhead sagging utility cable bundles spanning high across the night street (y = 8.4..9.8 m!).
            var cableB = new SceneryMeshBuilder();
            SetSurf(cableB, RealLook.RustMetal, 0.25f, false, 0.22f);
            Color cableCol = new Color(0.11f, 0.12f, 0.15f);
            int targetBundles = isBest ? 14 : 8;
            int cbStep = Mathf.Max(8, n / (targetBundles + 1));
            float spanHalf = half + 9.2f;
            int bundlesBuilt = 0;

            for (int i = 16; i < n - 14 && bundlesBuilt < targetBundles; i += cbStep)
            {
                // Skip right next to overpasses so cables never intersect bridge decks.
                bool nearBridge = false;
                if (layout.OverpassWaypoints != null)
                {
                    for (int op = 0; op < layout.OverpassWaypoints.Length; op++)
                    {
                        int gap = Mathf.Abs(i - layout.OverpassWaypoints[op]);
                        if (gap < 8 || gap > n - 8) { nearBridge = true; break; }
                    }
                }
                if (nearBridge) continue;

                Vector3 c = centers[i];
                Vector3 r = rights[i];
                Vector3 fwd = centers[(i + 1) % n] - c;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();

                float hBase = 8.6f + (float)rng.NextDouble() * 1.1f;
                int wires = isBest ? 4 : 3;
                for (int w = 0; w < wires; w++)
                {
                    float yOff = w * 0.24f + ((float)rng.NextDouble() - 0.5f) * 0.12f;
                    float fOffA = ((float)rng.NextDouble() - 0.5f) * 1.1f;
                    float fOffB = ((float)rng.NextDouble() - 0.5f) * 1.5f;
                    float sag = 0.65f + (float)rng.NextDouble() * 0.42f;
                    Vector3 pA = c - r * spanHalf + fwd * fOffA + Vector3.up * (hBase + yOff);
                    Vector3 pB = c + r * spanHalf + fwd * fOffB + Vector3.up * (hBase + yOff + ((float)rng.NextDouble() - 0.5f) * 0.4f);
                    NeonMineMeshes.AddSaggingCable(cableB, pA, pB, sag, 0.024f, cableCol, segs: 5);
                }
                bundlesBuilt++;
            }
            if (cableB.TriangleCount > 0)
            {
                BiomePlaceUtil.PlaceSceneryMesh("NeonOverheadCables", detailRoot, cableB.ToMesh("NeonOverheadCables|R"),
                    sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }

            // 4. Street wheelie-bin & metal trash-can clusters tucked beside sidewalks & shopfronts (no colliders!).
            int targetBins = isBest ? 24 : 14;
            int binStep = Mathf.Max(3, n / (targetBins + 4));
            int binsPlaced = 0;
            for (int i = 3; i < n - 3 && binsPlaced < targetBins; i += binStep)
            {
                int side = (binsPlaced & 1) == 0 ? 1 : -1;
                float off = half + 3.9f + (float)rng.NextDouble() * 3.8f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 3.4f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.Puddles, pos.x, pos.z, 1.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.4f)) continue;

                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 fwd = centers[(i + 1) % n] - centers[i];
                fwd.y = 0f;
                Quaternion rot = fwd.sqrMagnitude > 0.01f
                    ? Quaternion.LookRotation(fwd.normalized, Vector3.up) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 24.0 - 12.0), 0f)
                    : Quaternion.identity;

                PlaceMesh("NeonStreetBins_" + binsPlaced, detailRoot, NeonMineMeshes.GetRealStreetBinCluster(rng.Next(3)),
                    sceneryMat, new Vector3(pos.x, gy - 0.03f, pos.z), rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 1.2f));
                binsPlaced++;
            }
        }

        static void BuildNeonBackground(Transform detailRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                        Transform glowWarmRoot, Transform glowBlueRoot,
                                        TrackField field, List<Vector3> centers, float half,
                                        Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                        Material glowWarmMat, Material glowBlueMat, int seed)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            float minX = field.TrackMin.x - 215f;
            float maxX = field.TrackMax.x + 215f;
            float minZ = field.TrackMin.z - 215f;
            float maxZ = field.TrackMax.z + 215f;

            BiomeSpatialChunkBaker bodyBaker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker warmBaker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker blueBaker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker cyanBaker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker pinkBaker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);

            RealChunkBaker rBodyBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker rWarmBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker rBlueBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker rCyanBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker rPinkBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;

            const float step = 30.0f;
            for (float gx = minX; gx <= maxX; gx += step)
            {
                for (float gz = minZ; gz <= maxZ; gz += step)
                {
                    int cx = Mathf.RoundToInt(gx);
                    int cz = Mathf.RoundToInt(gz);
                    if (SceneryNoise.Hash(cx, cz, seed + 13) < 0.36f) continue;

                    float px = gx + (SceneryNoise.Hash(cx, cz, seed + 29) - 0.5f) * 11f;
                    float pz = gz + (SceneryNoise.Hash(cx, cz, seed + 41) - 0.5f) * 11f;
                    float d, baseY;
                    int nearWp;
                    field.QueryTrack(px, pz, out d, out baseY, out nearWp);
                    if (d < half + 54f || d > 235f) continue;

                    int v = BiomePlaceUtil.ModHash(seed + cx * 19 + cz * 37, 4);
                    int turn = BiomePlaceUtil.ModHash(cx * 7 + cz * 13, 4);
                    var sk = NeonMineMeshes.GetFarSkyscraper(v);
                    if (real)
                    {
                        Vector3 away = new Vector3(px, 0f, pz) - centers[nearWp];
                        away = Quaternion.Euler(0f, -90f * turn, 0f) * new Vector3(away.x, 0f, away.z);
                        int awayFace = Mathf.Abs(away.z) > Mathf.Abs(away.x) ? (away.z > 0f ? 0 : 1) : (away.x > 0f ? 2 : 3);
                        sk = NeonMineMeshes.GetRealFarSkyscraper(BiomePlaceUtil.ModHash(seed + cx * 23 + cz * 41, 6), awayFace);
                    }
                    float gy = TrackTerrain.SampleHeight(px, pz);
                    float sclXZ = Mathf.Lerp(1.05f, 1.55f, SceneryNoise.Hash(cx, cz, seed + 61));
                    float sclY  = Mathf.Lerp(0.85f, 1.65f, SceneryNoise.Hash(cx, cz, seed + 73));
                    Quaternion rot = Quaternion.Euler(0f, turn * 90f, 0f);
                    Vector3 wPos = new Vector3(px, gy - 0.6f, pz);
                    Vector3 scale = new Vector3(sclXZ, sclY, sclXZ);

                    if (real)
                    {
                        rBodyBaker.Add(sk.Body, wPos, rot, scale, normalUpBias: 0.10f);
                        if (sk.WinWarm != null) rWarmBaker.Add(sk.WinWarm, wPos, rot, scale, normalUpBias: 0f);
                        if (sk.WinCool != null) rBlueBaker.Add(sk.WinCool, wPos, rot, scale, normalUpBias: 0f);
                        if (sk.AccentNeon != null)
                        {
                            if (((cx + cz) & 1) == 0) rCyanBaker.Add(sk.AccentNeon, wPos, rot, scale, normalUpBias: 0f);
                            else rPinkBaker.Add(sk.AccentNeon, wPos, rot, scale, normalUpBias: 0f);
                        }
                    }
                    else
                    {
                        bodyBaker.Add(sk.Body, wPos, rot, scale, normalUpBias: 0.10f);
                        if (sk.WinWarm != null) warmBaker.Add(sk.WinWarm, wPos, rot, scale, normalUpBias: 0f);
                        if (sk.WinCool != null) blueBaker.Add(sk.WinCool, wPos, rot, scale, normalUpBias: 0f);
                        if (sk.AccentNeon != null)
                        {
                            if (((cx + cz) & 1) == 0) cyanBaker.Add(sk.AccentNeon, wPos, rot, scale, normalUpBias: 0f);
                            else pinkBaker.Add(sk.AccentNeon, wPos, rot, scale, normalUpBias: 0f);
                        }
                    }
                }
            }

            if (real)
            {
                rBodyBaker.Emit("NeonBgCity", detailRoot, sceneryMat, castShadows: false);
                rWarmBaker.Emit("NeonBgWinW", glowWarmRoot, glowWarmMat, castShadows: false);
                rBlueBaker.Emit("NeonBgWinB", glowBlueRoot, glowBlueMat, castShadows: false);
                rCyanBaker.Emit("NeonBgCyan", glowCyanRoot, RealTubes(), castShadows: false);
                rPinkBaker.Emit("NeonBgPink", glowPinkRoot, RealTubes(), castShadows: false);
            }
            else
            {
                bodyBaker.Emit("NeonBgCity", detailRoot, sceneryMat, castShadows: false);
                warmBaker.Emit("NeonBgWinW", glowWarmRoot, glowWarmMat, castShadows: false);
                blueBaker.Emit("NeonBgWinB", glowBlueRoot, glowBlueMat, castShadows: false);
                cyanBaker.Emit("NeonBgCyan", glowCyanRoot, glowCyanMat, castShadows: false);
                pinkBaker.Emit("NeonBgPink", glowPinkRoot, glowPinkMat, castShadows: false);
            }
        }

        // =====================================================================================
        //  2. MINE — Rock Tunnel Arches, Stratified Cavern Walls, Crystals, Rails, Carts, Waterfall
        // =====================================================================================

        public static void DecorateMine(Transform root, TrackDefinition def,
                                        List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = FantasyWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentMine.GlowPools != null)
                ? TrackTerrain.CurrentMine
                : FantasyWorldLayout.ComputeMineLayout(field, centers, rights, seed);

            Material sceneryMat    = MatFactory.Scenery(Color.white, 0f);
            Material waterfallMat  = real ? sceneryMat : MatFactory.Solid(new Color(0.28f, 0.78f, 0.92f), smoothness: 0.90f, metallic: 0.08f);
            Material glowCyanMat   = real ? RealLook.Glow(new Color(0.10f, 0.74f, 1.00f), 3.0f) : MatFactory.Glow(MineCyanCol, MineCrystalIntensity);
            Material glowPurpleMat = real ? RealLook.Glow(new Color(0.58f, 0.18f, 1.00f), 3.2f) : MatFactory.Glow(MinePurpleCol, MineCrystalIntensity);
            Material glowAmberMat  = real ? RealLook.Glow(new Color(1.00f, 0.50f, 0.10f), 2.6f) : MatFactory.Glow(MineAmberCol, 2.65f);
            Material workLampMat   = real ? RealLook.Glow(new Color(1.00f, 0.80f, 0.44f), 2.30f) : glowAmberMat;

            var shadowRoot     = MakeChild(root, "Mine_Shadow");
            var detailRoot     = MakeChild(root, "Mine_Detail");
            var waterRoot      = MakeChild(root, "Mine_Waterfall");
            var glowCyanRoot   = MakeChild(root, "Mine_GlowCyan");
            var glowPurpleRoot = MakeChild(root, "Mine_GlowPurple");
            var glowAmberRoot  = MakeChild(root, "Mine_GlowAmber");
            Transform workLampRoot = real ? MakeChild(root, "Mine_WorkLampGlow") : glowAmberRoot;

            Transform[] crystalGlowRoots = { glowCyanRoot, glowPurpleRoot, glowAmberRoot };
            Material[]  crystalGlowMats  = { glowCyanMat,  glowPurpleMat,  glowAmberMat };

            var placed = new List<BiomeFootprint>(1024);
            var lampAnchors = real ? new List<Vector3>(48) : null;
            _pools = real ? new LightPools() : null;

            // 1. Restyled timber-and-rock barrier walls along Wall_L and Wall_R!
            BuildMineWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Dramatic decorative rock tunnel arches over parts of the track (colliders ONLY on solid side piers!).
            BuildMineTunnelArches(shadowRoot, crystalGlowRoots, workLampRoot, def, field, layout,
                centers, rights, placed, sceneryMat, crystalGlowMats, workLampMat, seed + 101);

            // 3. Subterranean waterfall pouring from stratified cliff into glowing cyan pool + secondary glow pools!
            BuildMineWaterfallAndPools(shadowRoot, detailRoot, waterRoot, crystalGlowRoots, workLampRoot,
                field, layout, placed, sceneryMat, waterfallMat, crystalGlowMats, workLampMat, seed + 193);

            // 4. Narrow-gauge mine-cart rails running alongside walls with ore- & crystal-loaded mine carts!
            BuildMineRailsAndCarts(shadowRoot, detailRoot, crystalGlowRoots, def, field, layout,
                centers, rights, placed, sceneryMat, crystalGlowMats, seed + 281);

            // 5. Stratified cavern walls, rock pillars, multi-tier timber scaffolding & ore piles!
            BuildMineCavernAndScaffolding(shadowRoot, crystalGlowRoots, workLampRoot, def, field, layout,
                centers, rights, placed, sceneryMat, crystalGlowMats, workLampMat, seed + 379);

            // 6. Glowing crystal clusters of many sizes (cyan, purple, amber) & timber supports + hanging lanterns!
            BuildMineCrystalsAndLanterns(shadowRoot, detailRoot, crystalGlowRoots, workLampRoot, def, field, layout,
                centers, rights, placed, lampAnchors, sceneryMat, crystalGlowMats, workLampMat, seed + 487);

            // 6B. Real-only Deep Delve details: sagging work-lamp cables, warm rock light pools, puddles & dripstones!
            if (real)
            {
                BuildMineRealDetails(detailRoot, crystalGlowRoots, workLampRoot, def, field, layout,
                    centers, rights, placed, lampAnchors, sceneryMat, crystalGlowMats, workLampMat, seed + 541);
            }

            // 7. 4x4 chunk-baked outer cavern ridges & distant glowing crystal clusters for aerial View 4!
            BuildMineBackground(detailRoot, crystalGlowRoots, field, layout, half,
                sceneryMat, crystalGlowMats, seed + 607);

            // 8. Jagged dark stratified cavern rock rim horizon with distant crystal veins!
            SceneryHorizon.Build(root, def, field, sceneryMat);

            if (_pools != null)
            {
                _pools.Emit("MineLight", root);
                _pools = null;
            }

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(waterRoot.gameObject);
            StaticBatchingUtility.Combine(glowCyanRoot.gameObject);
            StaticBatchingUtility.Combine(glowPurpleRoot.gameObject);
            StaticBatchingUtility.Combine(glowAmberRoot.gameObject);
            if (real)
                StaticBatchingUtility.Combine(workLampRoot.gameObject);
        }

        static void BuildMineWalls(Transform root, Transform parent, TrackDefinition def,
                                   List<Vector3> centers, List<Vector3> rights, Material mat, int seed)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            float half = def.Width * 0.5f;
            float wallH = Mathf.Clamp(def.WallHeight, 1.0f, 1.85f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            var b = new SceneryMeshBuilder();
            Color rockDark  = real ? new Color(0.12f, 0.13f, 0.16f) : new Color(0.14f, 0.15f, 0.21f);
            Color rockMid   = real ? new Color(0.21f, 0.22f, 0.26f) : new Color(0.24f, 0.26f, 0.34f);
            Color rockTop   = real ? new Color(0.29f, 0.30f, 0.35f) : new Color(0.35f, 0.37f, 0.46f);
            Color warmRock  = new Color(0.56f, 0.41f, 0.24f); // warm work-lamp light painted onto wet rock!
            Color woodDark  = real ? new Color(0.21f, 0.14f, 0.09f) : new Color(0.26f, 0.17f, 0.10f);
            Color woodMid   = real ? new Color(0.35f, 0.24f, 0.14f) : new Color(0.42f, 0.28f, 0.16f);
            Color woodLight = real ? new Color(0.46f, 0.32f, 0.19f) : new Color(0.54f, 0.38f, 0.22f);
            Color ironDark  = new Color(0.13f, 0.14f, 0.17f);
            Color rustMid   = new Color(0.34f, 0.22f, 0.15f);

            int n = centers.Count;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.30f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir(mid, centers[i], rights[i], sideSign);
                    Vector3 basePos = mid + outDir * 0.45f;

                    float jitterH = (SceneryNoise.Hash(i, side, seed + 13) - 0.5f) * 0.16f;
                    if (real)
                    {
                        // Subtle warm work-lamp bounce painted onto wet rock stretches near pit-prop lamps!
                        int lampPhase = (i + side * 7) % 14;
                        float warmGlow = lampPhase == 0 ? 0.55f : ((lampPhase == 1 || lampPhase == 13) ? 0.28f : 0f);
                        Color rMid = warmGlow > 0f ? Color.Lerp(rockMid, warmRock, warmGlow) : rockMid;
                        Color rTop = warmGlow > 0f ? Color.Lerp(rockTop, warmRock, warmGlow * 0.85f) : rockTop;

                        // Rough fractured wet rock wall base (broken angular rock segments, NOT uniform smooth blocks!).
                        SetSurf(b, (i & 1) == 0 ? RealLook.Rock : RealLook.Cliff, warmGlow > 0f ? 0.36f : 0.54f, false, 0.28f);
                        NeonMineMeshes.AddBrokenRockBlock(b, new Vector3(basePos.x, basePos.y - 0.24f, basePos.z), fwd,
                            0.52f, wallH * 0.66f + 0.24f + jitterH, segLen * 0.56f, rockDark, rMid, rTop, seed + i * 31 + side * 7, sides: 4);

                        // Heavy rough-hewn horizontal timber cribbing rail pinned across the rock wall!
                        SetSurf(b, RealLook.Planks, 0.52f, false, 0.18f);
                        Vector3 railA = p0 + outDir * 0.34f + Vector3.up * (wallH * 0.84f);
                        Vector3 railB = p1 + outDir * 0.34f + Vector3.up * (wallH * 0.84f);
                        GreenWorldMeshes.AddOrientedBeam(b, railA, railB, 0.14f, 0.16f, woodDark, woodLight, Vector3.up);

                        // Square vertical timber pit-prop posts bound with rusted iron straps every 2 segments!
                        if (i % 2 == 0)
                        {
                            Vector3 postP = p0 + outDir * 0.36f;
                            SetSurf(b, RealLook.Planks, 0.52f, turn: true, shade: 0.22f);
                            b.AddStoneBlock(new Vector3(postP.x, postP.y - 0.20f, postP.z), fwd,
                                0.22f, wallH + 0.44f, 0.22f, 0.96f, woodMid, woodLight, woodDark);
                            // Rusted iron strap clamping rail to post!
                            SetSurf(b, RealLook.RustMetal, 0.48f, false, 0.20f);
                            b.AddStoneBlock(new Vector3(postP.x, postP.y + wallH * 0.72f, postP.z), fwd,
                                0.26f, 0.26f, 0.26f, 1.00f, rustMid, ironDark, ironDark);
                        }
                    }
                    else
                    {
                        // Chunky lower dark-rock masonry base + stout horizontal timber cribbing rail on top!
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y - 0.22f, basePos.z), fwd,
                            0.46f, wallH * 0.62f + 0.22f + jitterH, segLen * 0.52f, 0.88f, rockMid, rockTop, rockDark);

                        // Heavy horizontal timber guard-rail beam pinned across the rock wall!
                        Vector3 railA = p0 + outDir * 0.34f + Vector3.up * (wallH * 0.84f);
                        Vector3 railB = p1 + outDir * 0.34f + Vector3.up * (wallH * 0.84f);
                        GreenWorldMeshes.AddOrientedBeam(b, railA, railB, 0.15f, 0.17f, woodDark, woodLight, Vector3.up);

                        // Sturdy vertical square timber pit-prop posts anchoring the barrier every 2 segments!
                        if (i % 2 == 0)
                        {
                            Vector3 postP = p0 + outDir * 0.36f;
                            b.AddStoneBlock(new Vector3(postP.x, postP.y - 0.20f, postP.z), fwd,
                                0.24f, wallH + 0.44f, 0.24f, 0.96f, woodMid, woodLight, woodDark);
                        }
                    }
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("MineWall", parent, b.ToMesh(real ? "MineWall|R" : "MineWall"),
                mat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        static void BuildMineTunnelArches(Transform shadowRoot, Transform[] crystalGlowRoots, Transform workLampRoot,
                                          TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                          List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                          Material sceneryMat, Material[] crystalGlowMats, Material workLampMat, int seed)
        {
            if (layout.TunnelArchWaypoints == null || layout.TunnelArchWaypoints.Length == 0) return;

            bool real = SceneryMeshBuilder.BakeSurfaces;
            int n = centers.Count;
            float half = def.Width * 0.5f;
            float innerSpanHalf = half + 4.4f;  // Arch inside feet sit strictly OUTSIDE Wall_L/Wall_R!
            float pierCenterX   = half + 6.4f;  // Solid rock side piers grounded well clear of track!
            float crownClearY   = 12.6f;        // Huge vertical headroom so cars & camera NEVER touch!

            Color slateDark  = real ? new Color(0.11f, 0.12f, 0.15f) : new Color(0.13f, 0.14f, 0.20f);
            Color slateMid   = real ? new Color(0.19f, 0.20f, 0.24f) : new Color(0.22f, 0.24f, 0.32f);
            Color copperBand = real ? new Color(0.29f, 0.22f, 0.19f) : new Color(0.38f, 0.26f, 0.22f);
            Color quartzTop  = real ? new Color(0.28f, 0.29f, 0.33f) : new Color(0.36f, 0.39f, 0.48f);
            Color warmLit    = new Color(0.62f, 0.44f, 0.24f); // warm lamplight painted onto inner portal rock!
            Color woodDark   = real ? new Color(0.21f, 0.14f, 0.09f) : new Color(0.25f, 0.16f, 0.10f);
            Color woodLight  = real ? new Color(0.42f, 0.29f, 0.17f) : new Color(0.46f, 0.32f, 0.19f);
            Color ironDark   = new Color(0.13f, 0.14f, 0.17f);
            Color rustMid    = new Color(0.34f, 0.22f, 0.15f);

            var lantern = NeonMineMeshes.GetHangingLantern();

            for (int k = 0; k < layout.TunnelArchWaypoints.Length; k++)
            {
                int baseWp = layout.TunnelArchWaypoints[k];
                int colIdx = k % 3; // Rotate cyan / violet / amber quartz accents across tunnel zones!

                // Build a dramatic 2-rib rock tunnel gallery per zone (spaced 3 waypoints apart along the straight!).
                for (int rib = 0; rib < 2; rib++)
                {
                    int wp = (baseWp + rib * 3) % n;
                    Vector3 c = centers[wp];
                    Vector3 r = rights[wp];
                    Vector3 f = centers[(wp + 1) % n] - centers[(wp - 1 + n) % n];
                    f.y = 0f;
                    if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                    f.Normalize();
                    Quaternion rot = Quaternion.LookRotation(f, Vector3.up);

                    var rockB = new SceneryMeshBuilder();
                    var crysB = new SceneryMeshBuilder();

                    // Massive stratified rock side piers anchored deep into the terrain on left & right!
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        float px = sx * pierCenterX;
                        if (real)
                        {
                            // Fractured craggy wet rock piers (broken rock masses instead of plain boxes!).
                            SetSurf(rockB, RealLook.Cliff, 0.56f, false, 0.24f);
                            NeonMineMeshes.AddBrokenRockBlock(rockB, new Vector3(px, -3.5f, 0f), Vector3.forward,
                                2.85f, 8.9f, 3.65f, slateDark, slateMid, copperBand, seed + k * 53 + rib * 17 + sx, sides: 7);
                            // Upper shoulder rock mass with warm lamplight painted near the hanging work lamp!
                            Color shoulderCol = (rib == 0) ? Color.Lerp(copperBand, warmLit, 0.55f) : copperBand;
                            SetSurf(rockB, RealLook.Rock, rib == 0 ? 0.36f : 0.54f, false, 0.18f);
                            NeonMineMeshes.AddBrokenRockBlock(rockB, new Vector3(px - sx * 0.25f, 4.4f, 0f), Vector3.right * sx,
                                2.45f, 4.9f, 3.15f, slateMid, shoulderCol, quartzTop, seed + k * 71 + rib * 23 + sx, sides: 6);

                            // Heavy rough-hewn timber tunnel-portal upright + bolted rusted iron joint straps!
                            float tx = sx * (innerSpanHalf + 0.25f);
                            SetSurf(rockB, RealLook.Planks, 0.50f, turn: true, shade: 0.20f);
                            GreenWorldMeshes.AddAxisBox(rockB, tx - 0.32f, tx + 0.32f, -1.5f, 8.2f, -0.32f, 0.32f, woodDark, woodLight, woodLight);
                            SetSurf(rockB, RealLook.RustMetal, 0.48f, false, 0.22f);
                            GreenWorldMeshes.AddAxisBox(rockB, tx - 0.37f, tx + 0.37f, 6.9f, 7.25f, -0.37f, 0.37f, ironDark, rustMid, rustMid, true);
                            GreenWorldMeshes.AddAxisBox(rockB, tx - 0.37f, tx + 0.37f, 2.8f, 3.10f, -0.37f, 0.37f, ironDark, rustMid, rustMid, true);

                            // Wet bumpy calcite stalagmite growing beside the rock pier foot!
                            SetSurf(rockB, RealLook.WornPlaster, 0.34f, false, 0.22f);
                            NeonMineMeshes.AddRealDripstone(rockB, new Vector3(sx * (innerSpanHalf + 0.7f), -0.2f, 2.3f),
                                Vector3.up, 1.55f, 0.32f, seed + k * 29 + rib * 7 + sx);
                        }
                        else
                        {
                            GreenWorldMeshes.AddAxisBox(rockB, px - 2.35f, px + 2.35f, -3.5f, 5.2f, -3.2f, 3.2f, slateDark, slateMid, copperBand);
                            GreenWorldMeshes.AddAxisBox(rockB, px - 2.05f, px + 2.05f, 4.8f, 9.0f, -2.85f, 2.85f, slateMid, copperBand, quartzTop);
                            float tx = sx * (innerSpanHalf + 0.25f);
                            GreenWorldMeshes.AddAxisBox(rockB, tx - 0.34f, tx + 0.34f, -1.5f, 8.2f, -0.34f, 0.34f, woodDark, woodLight, woodLight);
                        }
                    }

                    // Sculpted 9-segment parabolic natural rock cavern arch spanning high overhead (clearance >= 12.6 m)!
                    const int archSegs = 9;
                    for (int s = 0; s < archSegs; s++)
                    {
                        float u0 = s / (float)archSegs;
                        float u1 = (s + 1) / (float)archSegs;
                        float a0 = Mathf.Lerp(Mathf.PI, 0f, u0);
                        float a1 = Mathf.Lerp(Mathf.PI, 0f, u1);

                        Vector3 p0 = new Vector3(Mathf.Cos(a0) * (innerSpanHalf + 1.8f), 7.0f + Mathf.Sin(a0) * (crownClearY - 5.2f), 0f);
                        Vector3 p1 = new Vector3(Mathf.Cos(a1) * (innerSpanHalf + 1.8f), 7.0f + Mathf.Sin(a1) * (crownClearY - 5.2f), 0f);

                        float thick = 2.65f + 0.65f * SceneryNoise.Hash(s + rib * 13, k, seed + 17);
                        Color segBot = (s % 3 == 1) ? copperBand : slateMid;
                        Color segTop = (s % 2 == 0) ? quartzTop : slateMid;
                        if (real) SetSurf(rockB, (s & 1) == 0 ? RealLook.Cliff : RealLook.Rock, 0.56f, false, 0.38f);
                        GreenWorldMeshes.AddOrientedBeam(rockB, p0, p1, 2.75f, thick * 0.55f, segBot, segTop, Vector3.forward);

                        // Heavy curved timber lining ribs framing the underside of the stone tunnel vault!
                        Vector3 t0 = p0 + Vector3.down * (thick * 0.50f);
                        Vector3 t1 = p1 + Vector3.down * (thick * 0.50f);
                        if (real) SetSurf(rockB, RealLook.Planks, 0.52f, false, 0.26f);
                        GreenWorldMeshes.AddOrientedBeam(rockB, t0, t1, 0.34f, 0.30f, woodDark, woodLight, Vector3.forward);

                        // Safe decorative rock dripstones & quartz crystal veins tucked high in the arch ceiling (>= 10.6 m)!
                        if (s >= 2 && s <= archSegs - 3 && (s & 1) == 0)
                        {
                            Vector3 midPt = (p0 + p1) * 0.5f + Vector3.down * (thick * 0.45f);
                            float stalLen = Mathf.Min(1.65f, Mathf.Max(0.75f, midPt.y - 10.8f));
                            if (real)
                            {
                                SetSurf(rockB, RealLook.WornPlaster, 0.34f, false, 0.24f);
                                NeonMineMeshes.AddRealDripstone(rockB, midPt + Vector3.up * 0.22f, Vector3.down, stalLen + 0.15f, 0.42f, seed + k * 37 + s * 11);
                                NeonMineMeshes.AddRealDripstone(rockB, midPt + new Vector3(-0.75f, 0.20f, 0.45f), Vector3.down, stalLen * 0.65f, 0.24f, seed + k * 41 + s * 13);
                                Vector3 crysDir = new Vector3((u0 - 0.5f) * 0.5f, -0.88f, 0.18f).normalized;
                                NeonMineMeshes.AddHexQuartzSpire(crysB, midPt + Vector3.right * 0.8f, crysDir, 1.45f, 0.22f, seed + k * 59 + s);
                            }
                            else
                            {
                                FoliageMeshes.AddCylinder(rockB, midPt + Vector3.down * stalLen, midPt + Vector3.up * 0.2f,
                                    0.08f, 0.56f, 5, slateDark, slateMid, false, true);
                                Vector3 crysDir = new Vector3((u0 - 0.5f) * 0.5f, -0.88f, 0.18f).normalized;
                                NeonMineMeshes.AddHexCrystalSpire(crysB, midPt + Vector3.right * 0.8f, crysDir, 1.45f, 0.24f);
                            }
                        }
                    }

                    // Prominent quartz crystal accents embedded into both rock side piers facing oncoming traffic!
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        Vector3 shoulder = new Vector3(sx * (innerSpanHalf + 0.6f), 4.6f, -2.5f);
                        Vector3 cDir = new Vector3(-sx * 0.52f, 0.62f, -0.58f).normalized;
                        if (real)
                        {
                            NeonMineMeshes.AddHexQuartzSpire(crysB, shoulder, cDir, 2.20f, 0.30f, seed + k * 67 + sx);
                            NeonMineMeshes.AddHexQuartzSpire(crysB, shoulder + Vector3.down * 0.6f,
                                new Vector3(-sx * 0.68f, 0.36f, -0.62f).normalized, 1.45f, 0.22f, seed + k * 79 + sx);
                            NeonMineMeshes.AddHexQuartzSpire(crysB, shoulder + Vector3.down * 0.2f + Vector3.forward * 0.4f,
                                new Vector3(-sx * 0.44f, 0.78f, -0.42f).normalized, 0.95f, 0.16f, seed + k * 89 + sx);
                        }
                        else
                        {
                            NeonMineMeshes.AddHexCrystalSpire(crysB, shoulder, cDir, 2.25f, 0.34f);
                            NeonMineMeshes.AddHexCrystalSpire(crysB, shoulder + Vector3.down * 0.6f,
                                new Vector3(-sx * 0.68f, 0.36f, -0.62f).normalized, 1.55f, 0.25f);
                        }
                    }

                    var archGo = BiomePlaceUtil.PlaceSceneryMesh("StoneArch", shadowRoot, rockB.ToMesh("MineTunnelArch_" + k + "_" + rib + (real ? "|R" : "")),
                        sceneryMat, c, rot, Vector3.one, castShadows: true);
                    // Colliders STRICTLY on the solid rock side piers OUTSIDE the walls — NEVER across the road!
                    BiomePlaceUtil.AddSimpleBoxCollider(archGo, new Vector3(-pierCenterX, 4.4f, 0f), new Vector3(4.5f, 9.2f, 6.2f));
                    BiomePlaceUtil.AddSimpleBoxCollider(archGo, new Vector3( pierCenterX, 4.4f, 0f), new Vector3(4.5f, 9.2f, 6.2f));

                    BiomePlaceUtil.PlaceSceneryMesh("TunnelArchCrys_" + k + "_" + rib, crystalGlowRoots[colIdx],
                        crysB.ToMesh("TunnelArchCrys_" + k + "_" + rib), crystalGlowMats[colIdx], c, rot, Vector3.one, false);

                    // Pair of warm glowing hanging work lamps suspended inside the first arch portal (safe at y=7.6 m)!
                    if (rib == 0)
                    {
                        for (int sx = -1; sx <= 1; sx += 2)
                        {
                            Vector3 lp = c + r * (sx * (innerSpanHalf - 0.1f)) + Vector3.up * 7.6f;
                            BiomePlaceUtil.PlaceSceneryMesh("ArchLanternBody", shadowRoot, lantern.Body, sceneryMat, lp, rot, Vector3.one * 1.15f, false);
                            BiomePlaceUtil.PlaceSceneryMesh("ArchLanternGlow", workLampRoot, lantern.Glow, workLampMat, lp, rot, Vector3.one * 1.15f, false);
                        }
                    }

                    placed.Add(new BiomeFootprint(c.x - r.x * pierCenterX, c.z - r.z * pierCenterX, 7.2f));
                    placed.Add(new BiomeFootprint(c.x + r.x * pierCenterX, c.z + r.z * pierCenterX, 7.2f));
                }
            }
        }

        static void BuildMineWaterfallAndPools(Transform shadowRoot, Transform detailRoot, Transform waterRoot,
                                               Transform[] crystalGlowRoots, Transform workLampRoot,
                                               TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                               List<BiomeFootprint> placed,
                                               Material sceneryMat, Material waterfallMat,
                                               Material[] crystalGlowMats, Material workLampMat, int seed)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;

            // 1. Hero Subterranean Waterfall cascading down a stratified cavern cliff into a dark reflective pool!
            if (layout.HasWaterfallPool)
            {
                var wf = layout.WaterfallPool;
                Vector3 cliffDir = layout.WaterfallCliffDir.sqrMagnitude > 0.01f
                    ? layout.WaterfallCliffDir.normalized
                    : new Vector3(-0.65f, 0f, 0.76f).normalized;
                Vector3 poolFwd = -cliffDir; // Waterfall pours FROM cliffDir INTO pool!
                Vector3 poolRight = Vector3.Cross(Vector3.up, poolFwd).normalized;
                Quaternion wfRot = Quaternion.LookRotation(poolFwd, Vector3.up);

                // In real mode: wet dark reflective subterranean pool (sceneryMat) + soft reflected crystal shimmers;
                // in stylized mode: original glowing cyan basin.
                if (real)
                {
                    Mesh poolMesh = NeonMineMeshes.BuildRealPuddleMesh(wf, seed + 17, isMine: true);
                    BiomePlaceUtil.PlaceSceneryMesh("MineWaterfallPool", waterRoot, poolMesh,
                        sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                }
                else
                {
                    Mesh poolMesh = DunesBeachMeshes.BuildBasinWaterMesh(wf, seed + 17);
                    BiomePlaceUtil.PlaceSceneryMesh("MineWaterfallPoolGlow", crystalGlowRoots[0], poolMesh,
                        crystalGlowMats[0], Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                }

                // Towering stratified cavern headwall cliff right behind the pool rim!
                float cliffDist = Mathf.Max(wf.RadiusX, wf.RadiusZ) * 0.92f + 2.5f;
                Vector3 cliffPos = new Vector3(wf.Center.x + cliffDir.x * cliffDist, wf.SurfaceY - 0.6f, wf.Center.z + cliffDir.z * cliffDist);
                var cliffGo = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot, NeonMineMeshes.GetCavernWall(0),
                    sceneryMat, cliffPos, wfRot, new Vector3(1.65f, 1.55f, 1.35f), castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(cliffGo, new Vector3(0f, 10f, 0f), new Vector3(13f, 20f, 10f));
                placed.Add(new BiomeFootprint(cliffPos.x, cliffPos.z, 13.0f));

                // Flanking cavern rock shoulders hugging the waterfall chute.
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    Vector3 shPos = cliffPos + poolRight * (sx * 10.2f) + poolFwd * 2.2f;
                    var shGo = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot, NeonMineMeshes.GetCavernWall(1),
                        sceneryMat, shPos, wfRot * Quaternion.Euler(0f, sx * 22f, 0f), new Vector3(1.15f, 1.35f, 1.15f), true);
                    BiomePlaceUtil.AddSimpleBoxCollider(shGo, new Vector3(0f, 7f, 0f), new Vector3(9f, 14f, 8f));
                    placed.Add(new BiomeFootprint(shPos.x, shPos.z, 8.8f));
                }

                // Cascading waterfall ribbons + aerated foam mist at plunge point!
                Vector3 fallOrigin = cliffPos + poolFwd * 5.6f;
                var waterB = new SceneryMeshBuilder();
                var splashB = new SceneryMeshBuilder();
                float fallH = 19.5f;
                const int steps = 8;
                float[] ribbonOffs = { -2.4f, 0f, 2.3f };
                float[] ribbonWids = {  1.3f, 2.2f, 1.15f };

                if (real) SetSurf(waterB, 0, 0f, false, 0.12f);
                Color waterDark = real ? new Color(0.14f, 0.26f, 0.32f) : Color.white;
                Color waterFoam = real ? new Color(0.54f, 0.68f, 0.74f) : Color.white;

                for (int rb = 0; rb < ribbonOffs.Length; rb++)
                {
                    float rx = ribbonOffs[rb];
                    float rw = ribbonWids[rb];
                    for (int s = 0; s < steps; s++)
                    {
                        float u0 = s / (float)steps;
                        float u1 = (s + 1) / (float)steps;
                        Vector3 p0 = fallOrigin + poolRight * rx + poolFwd * (u0 * u0 * 5.2f) + Vector3.up * ((1f - u0 * u0) * fallH);
                        Vector3 p1 = fallOrigin + poolRight * rx + poolFwd * (u1 * u1 * 5.2f) + Vector3.up * ((1f - u1 * u1) * fallH);
                        Color cLow = real ? Color.Lerp(waterDark, waterFoam, u1 * 0.75f) : Color.white;
                        Color cHi  = real ? Color.Lerp(waterDark, waterFoam, u0 * 0.55f + 0.2f) : Color.white;
                        GreenWorldMeshes.AddOrientedBeam(waterB, p0, p1, rw * 0.5f, real ? 0.24f : 0.34f, cLow, cHi, poolFwd);
                    }
                }

                // Splash foam & soft reflected ripple streaks on the plunge pool!
                Vector3 plungePt = fallOrigin + poolFwd * 5.1f + Vector3.up * 0.45f;
                if (real)
                {
                    Color foamRefl = new Color(0.52f, 0.66f, 0.72f);
                    for (int p = 0; p < 6; p++)
                    {
                        float pa = (p / 6f) * Mathf.PI * 2f;
                        Vector3 sp = plungePt + poolRight * (Mathf.Cos(pa) * 3.4f) + poolFwd * (Mathf.Sin(pa) * 2.2f);
                        sp.y = wf.SurfaceY + 0.04f;
                        GreenWorldMeshes.AddOrientedBeam(splashB, sp - poolRight * 1.1f, sp + poolRight * 1.1f, 0.16f, 0.02f, foamRefl, foamRefl, Vector3.up);
                    }
                }
                else
                {
                    for (int p = 0; p < 5; p++)
                    {
                        float pa = (p / 5f) * Mathf.PI * 2f;
                        Vector3 sp = plungePt + poolRight * (Mathf.Cos(pa) * 3.2f) + poolFwd * (Mathf.Sin(pa) * 2.1f);
                        FoliageMeshes.AddDiamondPuff(splashB, sp, new Vector3(1.55f, 1.05f, 1.45f), Color.white, Color.white, Color.white);
                    }
                }

                BiomePlaceUtil.PlaceSceneryMesh("MineWaterfallSheet", waterRoot, waterB.ToMesh(real ? "MineWaterfallSheet|R" : "MineWaterfallSheet"),
                    waterfallMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                BiomePlaceUtil.PlaceSceneryMesh("MineWaterfallSplash", crystalGlowRoots[0], splashB.ToMesh(real ? "MineWaterfallSplash|R" : "MineWaterfallSplash"),
                    crystalGlowMats[0], Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                // Giant glowing crystal clusters ringing the waterfall pool rim (cyan, violet, amber)!
                for (int c = 0; c < 9; c++)
                {
                    float a = (c / 9f) * Mathf.PI * 2f + 0.35f;
                    float crx = wf.RadiusX + 1.8f;
                    float crz = wf.RadiusZ + 1.8f;
                    Vector3 rp = BiomeWorldLayout.BasinWorldPoint(wf, Mathf.Cos(a) * crx, Mathf.Sin(a) * crz, wf.SurfaceY + 0.15f);
                    if (Vector3.Dot((rp - wf.Center).normalized, cliffDir) > 0.65f) continue; // Keep behind-waterfall cliff clean
                    if (!field.IsClearOfRoad(rp, field.HalfWidth + 5.5f)) continue;

                    int cv = (c % 2 == 0) ? 0 : 1;
                    int gc = c % 3;
                    var cluster = NeonMineMeshes.GetCrystalCluster(cv);
                    Quaternion crot = Quaternion.Euler(0f, c * 47f, 0f);
                    float sc = (cv == 0) ? 1.15f : 1.05f;
                    var go = BiomePlaceUtil.PlaceSceneryMesh("Crystal", shadowRoot, cluster.Body,
                        sceneryMat, rp, crot, Vector3.one * sc, true);
                    BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, 1.8f, 0f), new Vector3(3.0f, 3.6f, 3.0f));
                    BiomePlaceUtil.PlaceSceneryMesh("CrystalGlowRim", crystalGlowRoots[gc], cluster.Glow,
                        crystalGlowMats[gc], rp, crot, Vector3.one * sc, false);
                    placed.Add(new BiomeFootprint(rp.x, rp.z, 3.2f));
                }
            }

            // 2. Secondary subterranean pools ringed by quartz crystal spires!
            if (layout.GlowPools != null)
            {
                for (int p = 0; p < layout.GlowPools.Count; p++)
                {
                    var site = layout.GlowPools[p];
                    int gc = (p & 1) == 0 ? 0 : 1; // Alternate cyan & violet!
                    if (real)
                    {
                        Mesh pm = NeonMineMeshes.BuildRealPuddleMesh(site, seed + 83 + p * 29, isMine: true);
                        BiomePlaceUtil.PlaceSceneryMesh("MinePool_" + p, waterRoot, pm,
                            sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, false);
                        // Soft subtle crystal reflection ripples on the dark cave pool surface.
                        var rB = new SceneryMeshBuilder();
                        Color rc = new Color(0.50f, 0.54f, 0.60f);
                        float cy = site.SurfaceY + 0.028f;
                        for (int r = -1; r <= 1; r++)
                        {
                            Vector3 pa = BiomeWorldLayout.BasinWorldPoint(site, -site.RadiusX * 0.36f, r * site.RadiusZ * 0.28f, cy);
                            Vector3 pb = BiomeWorldLayout.BasinWorldPoint(site,  site.RadiusX * 0.36f, r * site.RadiusZ * 0.28f, cy);
                            GreenWorldMeshes.AddOrientedBeam(rB, pa, pb, 0.09f, 0.012f, rc, rc, Vector3.up);
                        }
                        BiomePlaceUtil.PlaceSceneryMesh("MinePoolRefl_" + p, crystalGlowRoots[gc], rB.ToMesh("MinePoolRefl_" + p),
                            crystalGlowMats[gc], Vector3.zero, Quaternion.identity, Vector3.one, false);
                    }
                    else
                    {
                        Mesh pm = DunesBeachMeshes.BuildBasinWaterMesh(site, seed + 83 + p * 29);
                        BiomePlaceUtil.PlaceSceneryMesh("MineGlowPool_" + p, crystalGlowRoots[gc], pm,
                            crystalGlowMats[gc], Vector3.zero, Quaternion.identity, Vector3.one, false);
                    }

                    for (int k = 0; k < 5; k++)
                    {
                        float a = (k / 5f) * Mathf.PI * 2f + p * 0.7f;
                        Vector3 rp = BiomeWorldLayout.BasinWorldPoint(site,
                            Mathf.Cos(a) * (site.RadiusX + 1.4f), Mathf.Sin(a) * (site.RadiusZ + 1.4f), site.SurfaceY + 0.15f);
                        if (!field.IsClearOfRoad(rp, field.HalfWidth + 5.0f)) continue;
                        var cl = NeonMineMeshes.GetCrystalCluster(k % 2 == 0 ? 1 : 2);
                        int cg = (gc + k) % 3;
                        Quaternion crot = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                        var go = BiomePlaceUtil.PlaceSceneryMesh("Crystal", shadowRoot, cl.Body, sceneryMat, rp, crot, Vector3.one, true);
                        BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, 1.5f, 0f), new Vector3(2.4f, 3.0f, 2.4f));
                        BiomePlaceUtil.PlaceSceneryMesh("PoolCrysGlow", crystalGlowRoots[cg], cl.Glow, crystalGlowMats[cg], rp, crot, Vector3.one, false);
                        placed.Add(new BiomeFootprint(rp.x, rp.z, 2.8f));
                    }
                }
            }
        }

        static void BuildMineRailsAndCarts(Transform shadowRoot, Transform detailRoot, Transform[] crystalGlowRoots,
                                           TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                           List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                           Material sceneryMat, Material[] crystalGlowMats, int seed)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            int n = centers.Count;
            float half = def.Width * 0.5f;
            float railOff = half + 4.35f; // Runs neatly just outside Wall_L / Wall_R!

            var railB = new SceneryMeshBuilder();
            Color woodDark   = real ? new Color(0.20f, 0.14f, 0.09f) : new Color(0.25f, 0.16f, 0.10f);
            Color woodLight  = real ? new Color(0.36f, 0.25f, 0.15f) : new Color(0.42f, 0.28f, 0.16f);
            Color steelDark  = real ? new Color(0.24f, 0.18f, 0.14f) : new Color(0.20f, 0.23f, 0.29f);
            Color steelTop   = real ? new Color(0.52f, 0.55f, 0.60f) : new Color(0.48f, 0.52f, 0.60f);
            Color gravelDark = new Color(0.15f, 0.15f, 0.17f);
            Color gravelTop  = new Color(0.25f, 0.24f, 0.26f);

            int cartsPlaced = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < n; i++)
                {
                    // Place continuous rail runs in 20-waypoint stretches alternating sides so it feels authentic.
                    int zone = ((i + (side > 0 ? 12 : 0)) / 24);
                    if ((zone & 1) == 1) continue;

                    int iNext = (i + 1) % n;
                    Vector3 p0 = centers[i] + rights[i] * (side * railOff);
                    Vector3 p1 = centers[iNext] + rights[iNext] * (side * railOff);
                    if (!field.IsClearOfRoad(p0, half + 3.6f) || !field.IsClearOfRoad(p1, half + 3.6f)) continue;
                    if (FantasyWorldLayout.IsInsideMinePool(layout, p0.x, p0.z, 2.5f)) continue;

                    p0.y = TrackTerrain.SampleHeight(p0.x, p0.z) + 0.08f;
                    p1.y = TrackTerrain.SampleHeight(p1.x, p1.z) + 0.08f;
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.3f || segLen > 12f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 rgt = Vector3.Cross(Vector3.up, fwd).normalized;

                    // Raised crushed-stone gravel ballast bed underneath sleepers in real mode!
                    if (real)
                    {
                        SetSurf(railB, RealLook.Rubble, 0.56f, false, 0.24f);
                        Vector3 b0L = p0 - rgt * 1.10f - Vector3.up * 0.09f;
                        Vector3 b0R = p0 + rgt * 1.10f - Vector3.up * 0.09f;
                        Vector3 b1L = p1 - rgt * 1.10f - Vector3.up * 0.09f;
                        Vector3 b1R = p1 + rgt * 1.10f - Vector3.up * 0.09f;
                        Vector3 t0L = p0 - rgt * 0.84f - Vector3.up * 0.01f;
                        Vector3 t0R = p0 + rgt * 0.84f - Vector3.up * 0.01f;
                        Vector3 t1L = p1 - rgt * 0.84f - Vector3.up * 0.01f;
                        Vector3 t1R = p1 + rgt * 0.84f - Vector3.up * 0.01f;
                        NeonMineMeshes.AddOutwardFaceQuad(railB, t0L, t1L, t1R, t0R, Vector3.up, gravelTop);
                        NeonMineMeshes.AddOutwardFaceQuad(railB, b0L, b1L, t1L, t0L, -rgt + Vector3.up * 0.5f, gravelDark, gravelDark, gravelTop);
                        NeonMineMeshes.AddOutwardFaceQuad(railB, t0R, t1R, b1R, b0R,  rgt + Vector3.up * 0.5f, gravelDark, gravelTop, gravelDark);
                    }

                    // Twin narrow-gauge steel rails (0.96 m gauge).
                    if (real) SetSurf(railB, RealLook.RustMetal, 0.45f, false, 0.14f);
                    GreenWorldMeshes.AddOrientedBeam(railB, p0 - rgt * 0.48f + Vector3.up * 0.11f, p1 - rgt * 0.48f + Vector3.up * 0.11f,
                        0.052f, 0.068f, steelDark, steelTop, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(railB, p0 + rgt * 0.48f + Vector3.up * 0.11f, p1 + rgt * 0.48f + Vector3.up * 0.11f,
                        0.052f, 0.068f, steelDark, steelTop, Vector3.up);

                    // Rough wooden railway sleepers embedded in the gravel ballast!
                    int ties = Mathf.Max(1, Mathf.RoundToInt(segLen / (real ? 1.38f : 1.25f)));
                    for (int t = 0; t < ties; t++)
                    {
                        Vector3 tp = Vector3.Lerp(p0, p1, (t + 0.5f) / ties);
                        float tieHalf = real ? (0.76f + 0.08f * SceneryNoise.Hash(i * 11 + t, side + 5, seed + 19)) : 0.78f;
                        if (real) SetSurf(railB, RealLook.Planks, 0.54f, false, 0.22f);
                        GreenWorldMeshes.AddOrientedBeam(railB, tp - rgt * tieHalf, tp + rgt * tieHalf,
                            0.105f, 0.058f, woodDark, woodLight, Vector3.up);
                    }

                    // Place loaded riveted steel mine carts squarely on the steel rails!
                    if (i % 11 == 3 && cartsPlaced < 26 && BiomePlaceUtil.HasSpace(placed, p0.x, p0.z, 3.0f))
                    {
                        int cv = (cartsPlaced & 1);
                        int cg = cartsPlaced % 3;
                        var cart = NeonMineMeshes.GetMineCart(cv);
                        Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                        Vector3 cPos = (p0 + p1) * 0.5f + Vector3.up * 0.10f;

                        var go = BiomePlaceUtil.PlaceSceneryMesh("Cart", shadowRoot, cart.Body,
                            sceneryMat, cPos, rot, Vector3.one, castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, 0.85f, 0f), new Vector3(1.65f, 1.55f, 2.50f));
                        BiomePlaceUtil.PlaceSceneryMesh("MineCartGlow", crystalGlowRoots[cg], cart.Glow,
                            crystalGlowMats[cg], cPos, rot, Vector3.one, false);
                        placed.Add(new BiomeFootprint(cPos.x, cPos.z, 2.8f));
                        cartsPlaced++;
                    }
                }
            }

            if (railB.TriangleCount > 0)
            {
                BiomePlaceUtil.PlaceSceneryMesh("MineCartRails", detailRoot, railB.ToMesh(real ? "MineCartRails|R" : "MineCartRails"),
                    sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
        }

        static void BuildMineCavernAndScaffolding(Transform shadowRoot, Transform[] crystalGlowRoots, Transform workLampRoot,
                                                  TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                                  List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                                  Material sceneryMat, Material[] crystalGlowMats, Material workLampMat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;
            var lantern = NeonMineMeshes.GetHangingLantern();

            // 1. Stratified cavern rock walls & rock pillars lining roadsides & infield ridges!
            int wallStep = Mathf.Max(5, n / 30);
            for (int i = 0; i < n; i += wallStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int hIdx = i * 3 + (side > 0 ? 1 : 0);
                    if (SceneryNoise.Hash(hIdx, seed, 5) < 0.22f) continue;

                    int v = BiomePlaceUtil.ModHash(seed + hIdx * 17, 4);
                    float sclXZ = Mathf.Lerp(0.85f, 1.48f, SceneryNoise.Hash(hIdx, seed, 13));
                    float sclY  = Mathf.Lerp(0.80f, 1.50f, SceneryNoise.Hash(hIdx, seed, 19));
                    float fpR   = 7.2f * sclXZ;

                    float off = half + fpR + 6.5f + SceneryNoise.Hash(hIdx, seed, 29) * 24.0f;
                    Vector3 pos = centers[i] + rights[i] * (side * off);

                    if (!field.IsClearOfRoad(pos, half + fpR + 4.0f)) continue;
                    if (!field.IsClearOfShortcut(pos, fpR + 5.0f)) continue;
                    if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, fpR * 0.72f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, fpR)) continue;

                    float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                    Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Hash(hIdx, seed, 37) * 360f, 0f);
                    Vector3 wPos = new Vector3(pos.x, gy - 0.6f, pos.z);

                    var go = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot, NeonMineMeshes.GetCavernWall(v),
                        sceneryMat, wPos, rot, new Vector3(sclXZ, sclY, sclXZ), castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, 7.0f, 0f), new Vector3(11.0f, 14.0f, 9.0f));
                    placed.Add(new BiomeFootprint(pos.x, pos.z, fpR));
                }
            }

            // 2. Multi-tier timber mine scaffolding towers nestled beside cavern cliffs with hanging work lamps!
            int scafStep = Mathf.Max(8, n / 15);
            for (int i = 6; i < n; i += scafStep)
            {
                int side = ((i / scafStep) & 1) == 0 ? 1 : -1;
                float off = half + 10.5f + SceneryNoise.Hash(i, seed, 61) * 9.5f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 8.5f) || !field.IsClearOfShortcut(pos, 7.5f)) continue;
                if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, 5.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 4.8f)) continue;

                int sv = (i & 1);
                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 toRoad = (centers[i] - pos);
                toRoad.y = 0f;
                Quaternion rot = Quaternion.LookRotation(toRoad.normalized, Vector3.up);
                Vector3 wPos = new Vector3(pos.x, gy - 0.20f, pos.z);

                var go = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot, NeonMineMeshes.GetScaffoldingTower(sv),
                    sceneryMat, wPos, rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, sv == 0 ? 3.5f : 5.0f, 0f), new Vector3(5.2f, sv == 0 ? 7.0f : 10.0f, 3.0f));

                // Suspend a glowing amber mine work lamp on the front upper guardrail corner!
                Vector3 lanOff = rot * new Vector3(-2.1f, sv == 0 ? 6.9f : 10.1f, 1.55f);
                BiomePlaceUtil.PlaceSceneryMesh("ScafLanternBody", shadowRoot, lantern.Body, sceneryMat, wPos + lanOff, rot, Vector3.one, false);
                BiomePlaceUtil.PlaceSceneryMesh("ScafLanternGlow", workLampRoot, lantern.Glow, workLampMat, wPos + lanOff, rot, Vector3.one, false);
                AddWorkLight(wPos + lanOff, field, half, 13f, 7f);

                placed.Add(new BiomeFootprint(pos.x, pos.z, 4.6f));
            }

            // 3. Mounded ore piles gleaming with raw crystal nuggets beside rails, scaffolding & cliff alcoves!
            int oreStep = Mathf.Max(4, n / 32);
            for (int i = 3; i < n; i += oreStep)
            {
                int side = ((i / oreStep) & 1) == 0 ? -1 : 1;
                float off = half + 6.8f + SceneryNoise.Hash(i, seed, 89) * 12.0f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 5.6f) || !field.IsClearOfShortcut(pos, 5.5f)) continue;
                if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, 3.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.0f)) continue;

                int ov = BiomePlaceUtil.ModHash(seed + i * 29, 3);
                int gc = BiomePlaceUtil.ModHash(seed + i * 13, 3);
                var ore = NeonMineMeshes.GetOrePile(ov);
                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Hash(i, seed, 97) * 360f, 0f);
                Vector3 wPos = new Vector3(pos.x, gy - 0.08f, pos.z);

                var go = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot, ore.Body,
                    sceneryMat, wPos, rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, 0.85f, 0f), new Vector3(3.6f, 1.7f, 3.6f));
                BiomePlaceUtil.PlaceSceneryMesh("OreGlintGlow", crystalGlowRoots[gc], ore.Glow,
                    crystalGlowMats[gc], wPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.0f));
            }
        }

        static void BuildMineCrystalsAndLanterns(Transform shadowRoot, Transform detailRoot,
                                                 Transform[] crystalGlowRoots, Transform workLampRoot,
                                                 TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                                 List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                                 List<Vector3> lampAnchors,
                                                 Material sceneryMat, Material[] crystalGlowMats, Material workLampMat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;
            var lantern = NeonMineMeshes.GetHangingLantern();

            // 1. Braced roadside timber pit-props with warm glowing hanging work lamps illuminating the track!
            int propStep = Mathf.Max(5, n / 28);
            for (int i = 2; i < n; i += propStep)
            {
                int side = ((i / propStep) & 1) == 0 ? 1 : -1;
                float off = half + 6.0f + SceneryNoise.Hash(i, seed, 11) * 2.2f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 5.2f)) continue;
                if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, 3.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.5f)) continue;

                int tv = (i % 3 == 0) ? 1 : 0;
                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Vector3 toRoad = (centers[i] - pos);
                toRoad.y = 0f;
                Quaternion rot = Quaternion.LookRotation(toRoad.normalized, Vector3.up);
                Vector3 wPos = new Vector3(pos.x, gy - 0.12f, pos.z);

                var go = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot, NeonMineMeshes.GetTimberSupport(tv),
                    sceneryMat, wPos, rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, 2.4f, 0f), tv == 0 ? new Vector3(0.8f, 4.8f, 0.8f) : new Vector3(3.2f, 4.8f, 0.9f));

                // Hang a warm glowing work lamp beneath the cantilevered arm or central portal lintel!
                Vector3 lanLocal = tv == 0 ? new Vector3(0f, 4.55f, 1.55f) : new Vector3(0f, 4.48f, 0f);
                Vector3 lanPos = wPos + rot * lanLocal;
                BiomePlaceUtil.PlaceSceneryMesh("PropLanternBody", shadowRoot, lantern.Body, sceneryMat, lanPos, rot, Vector3.one, false);
                BiomePlaceUtil.PlaceSceneryMesh("PropLanternGlow", workLampRoot, lantern.Glow, workLampMat, lanPos, rot, Vector3.one, false);
                if (lampAnchors != null) lampAnchors.Add(lanPos);
                AddWorkLight(lanPos, field, half, 12.5f, 7.5f);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 2.6f));
            }

            // 2. Hero & Mid-sized Real Quartz Crystal Clusters (cyan, violet, amber) of many sizes along road & infield!
            int crysStep = Mathf.Max(3, n / 48);
            for (int i = 1; i < n; i += crysStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int hIdx = i * 3 + (side > 0 ? 1 : 0);
                    if (SceneryNoise.Hash(hIdx, seed, 41) < 0.34f) continue;

                    int cv = BiomePlaceUtil.ModHash(seed + hIdx * 23, 4); // 0=giant, 1=med, 2=tall twin, 3=compact
                    int gc = BiomePlaceUtil.ModHash(seed + hIdx * 11, 3); // 0=cyan, 1=violet, 2=amber
                    float sc = Mathf.Lerp(0.85f, cv == 0 ? 1.42f : 1.28f, SceneryNoise.Hash(hIdx, seed, 53));
                    float fpR = (cv == 0 ? 3.6f : (cv == 3 ? 1.8f : 2.6f)) * sc;

                    float off = half + (cv == 3 ? 4.8f : 7.2f) + SceneryNoise.Hash(hIdx, seed, 67) * (cv == 0 ? 28.0f : 16.0f);
                    Vector3 pos = centers[i] + rights[i] * (side * off);
                    if (!field.IsClearOfRoad(pos, half + fpR + 2.4f) || !field.IsClearOfShortcut(pos, fpR + 3.0f)) continue;
                    if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, fpR * 0.7f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, fpR)) continue;

                    var cluster = NeonMineMeshes.GetCrystalCluster(cv);
                    float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                    Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Hash(hIdx, seed, 79) * 360f, 0f);
                    Vector3 wPos = new Vector3(pos.x, gy - 0.10f, pos.z);

                    // Real clusters are drawn a third larger; the collider keeps its size.
                    float grow = _pools != null ? 1.34f : 1f;
                    var go = BiomePlaceUtil.PlaceSceneryMesh("Crystal", shadowRoot, cluster.Body,
                        sceneryMat, wPos, rot, Vector3.one * sc * grow, castShadows: true);
                    float colH = cv == 0 ? 4.8f : (cv == 3 ? 1.7f : 3.6f);
                    BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, colH * 0.5f, 0f) / grow, new Vector3(fpR * 1.1f, colH, fpR * 1.1f) / grow);
                    BiomePlaceUtil.PlaceSceneryMesh("CrystalGlow", crystalGlowRoots[gc], cluster.Glow,
                        crystalGlowMats[gc], wPos, rot, Vector3.one * sc * grow, false);
                    if (_pools != null)
                    {
                        // The crystals light the rock floor and everything that drives past.
                        Color cc = CrystalLight(gc);
                        float reach = (cv == 0 ? 9.5f : (cv == 3 ? 4.6f : 7.2f)) * sc;
                        _pools.Ground(pos, reach, cc, 7.0f, TopHeight(field, half), 0.07f, 9);
                        HeadLights.AddLamp(wPos + Vector3.up * (colH * 0.55f * grow), cc, reach * 1.9f);
                    }
                    placed.Add(new BiomeFootprint(pos.x, pos.z, fpR));
                }
            }

            // 3. Dense 0-15 m cavern verge clutter: fractured slate rocks, slatted crates, stacked pit-props & quartz shards!
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (SceneryNoise.Hash(i, side + 11, seed + 163) < 0.38f) continue;
                    float off = half + 3.6f + SceneryNoise.Hash(i, side + 19, seed + 173) * 9.5f;
                    Vector3 pos = centers[i] + rights[i] * (side * off);
                    if (!field.IsClearOfRoad(pos, half + 3.2f)) continue;
                    if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, 2.0f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.8f)) continue;

                    float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                    Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Hash(i, side, seed + 181) * 360f, 0f);
                    Vector3 wPos = new Vector3(pos.x, gy - 0.06f, pos.z);

                    if (SceneryNoise.Hash(i, side, seed + 191) > 0.62f)
                    {
                        int gc = BiomePlaceUtil.ModHash(seed + i * 7 + side * 3, 3);
                        int sv = (i & 1);
                        float sc = Mathf.Lerp(0.75f, 1.25f, SceneryNoise.Hash(i, side, seed + 199));
                        BiomePlaceUtil.PlaceSceneryMesh("CrystalAccent", crystalGlowRoots[gc],
                            NeonMineMeshes.GetSmallCrystalShard(sv), crystalGlowMats[gc], wPos, rot, Vector3.one * sc, false);
                        if (_pools != null) _pools.Ground(pos, 2.8f * sc, CrystalLight(gc), 5.0f, TopHeight(field, half), 0.06f, 4);
                    }
                    else
                    {
                        int pv = BiomePlaceUtil.ModHash(seed + i * 13 + side * 5, 3);
                        BiomePlaceUtil.PlaceSceneryMesh("MineVerge_" + pv, detailRoot,
                            NeonMineMeshes.GetMineVergeProp(pv), sceneryMat, wPos, rot, Vector3.one, false);
                    }
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 1.6f));
                }
            }
        }

        static void BuildMineRealDetails(Transform detailRoot, Transform[] crystalGlowRoots, Transform workLampRoot,
                                         TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                         List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                         List<Vector3> lampAnchors,
                                         Material sceneryMat, Material[] crystalGlowMats, Material workLampMat, int seed)
        {
            var rng = new System.Random(seed ^ 0xDEE91);
            bool isBest = LookSettings.Current == LookTier.Best;
            int n = centers.Count;
            float half = def.Width * 0.5f;
            var lantern = NeonMineMeshes.GetHangingLantern();

            var cableB = new SceneryMeshBuilder();
            Color cableCol = new Color(0.09f, 0.10f, 0.12f);

            // 1. Sagging power cables connecting roadside pit-prop work lamps + warm light painted onto rock/verge underneath!
            if (lampAnchors != null && lampAnchors.Count > 0)
            {
                SetSurf(cableB, RealLook.RustMetal, 0.25f, false, 0.24f);
                for (int a = 0; a < lampAnchors.Count; a++)
                {
                    Vector3 pa = lampAnchors[a];
                    // Link nearby pit-prop lamps on the same flank if clear of road (<= 34 m span).
                    for (int bIdx = a + 1; bIdx < lampAnchors.Count; bIdx++)
                    {
                        Vector3 pb = lampAnchors[bIdx];
                        float dist = Vector3.Distance(pa, pb);
                        if (dist < 6f || dist > 34f) continue;
                        Vector3 midP = (pa + pb) * 0.5f;
                        if (!field.IsClearOfRoad(midP, half + 2.6f)) continue;
                        NeonMineMeshes.AddSaggingCable(cableB, pa, pb, Mathf.Clamp(dist * 0.045f, 0.35f, 1.05f), 0.022f, cableCol, segs: 5);
                        break;
                    }

                }
            }

            // 2. High overhead festoon work-lamp cables spanning the cavern gallery (y = 8.4..9.5 m, strictly clear of vehicles!).
            int targetCables = isBest ? 10 : 6;
            int cbStep = Mathf.Max(8, n / (targetCables + 1));
            float spanHalf = half + 8.6f;
            int cablesBuilt = 0;
            SetSurf(cableB, RealLook.RustMetal, 0.25f, false, 0.24f);

            for (int i = 14; i < n - 14 && cablesBuilt < targetCables; i += cbStep)
            {
                bool nearArch = false;
                if (layout.TunnelArchWaypoints != null)
                {
                    for (int ta = 0; ta < layout.TunnelArchWaypoints.Length; ta++)
                    {
                        int gap = Mathf.Abs(i - layout.TunnelArchWaypoints[ta]);
                        if (gap < 8 || gap > n - 8) { nearArch = true; break; }
                    }
                }
                if (nearArch) continue;

                Vector3 c = centers[i];
                Vector3 r = rights[i];
                float hL = 8.6f + (float)rng.NextDouble() * 0.9f;
                float hR = 8.6f + (float)rng.NextDouble() * 0.9f;
                float sag = 0.72f + (float)rng.NextDouble() * 0.35f;
                Vector3 pA = c - r * spanHalf + Vector3.up * hL;
                Vector3 pB = c + r * spanHalf + Vector3.up * hR;
                NeonMineMeshes.AddSaggingCable(cableB, pA, pB, sag, 0.026f, cableCol, segs: 5);

                // Suspend 2 caged work lamps safely high on the sagging festoon cable (>= 6.4 m bottom clearance)!
                int lampsOnWire = isBest ? 3 : 2;
                for (int l = 0; l < lampsOnWire; l++)
                {
                    float u = Mathf.Lerp(0.24f, 0.76f, lampsOnWire > 1 ? l / (float)(lampsOnWire - 1) : 0.5f);
                    Vector3 lp = Vector3.Lerp(pA, pB, u) - Vector3.up * (Mathf.Sin(u * Mathf.PI) * sag);
                    BiomePlaceUtil.PlaceSceneryMesh("CableWorkLampBody", detailRoot, lantern.Body, sceneryMat, lp, Quaternion.identity, Vector3.one * 0.92f, false);
                    BiomePlaceUtil.PlaceSceneryMesh("CableWorkLampGlow", workLampRoot, lantern.Glow, workLampMat, lp, Quaternion.identity, Vector3.one * 0.92f, false);
                    AddWorkLight(lp, field, half, 13f, 7f);
                }
                cablesBuilt++;
            }

            if (cableB.TriangleCount > 0)
            {
                BiomePlaceUtil.PlaceSceneryMesh("MineWorkLampCables", detailRoot, cableB.ToMesh("MineWorkLampCables|R"),
                    sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
            // 3. Damp cave floor puddles tucked off-road beside rock walls & rail verges (no colliders!).
            int targetPuddles = isBest ? 22 : 14;
            int pudStep = Mathf.Max(3, n / (targetPuddles + 4));
            int puddlesPlaced = 0;
            for (int i = 4; i < n - 4 && puddlesPlaced < targetPuddles; i += pudStep)
            {
                int side = (puddlesPlaced & 1) == 0 ? 1 : -1;
                float off = half + 3.8f + (float)rng.NextDouble() * 7.5f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 3.4f)) continue;
                if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, 2.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.6f)) continue;

                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Quaternion rot = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                var pud = NeonMineMeshes.GetRealCaveFloorPuddle(rng.Next(3));
                Vector3 wPos = new Vector3(pos.x, gy, pos.z);
                BiomePlaceUtil.PlaceSceneryMesh("MineFloorPuddle_" + puddlesPlaced, detailRoot, pud.Body, sceneryMat, wPos, rot, Vector3.one, false);
                int gc = rng.Next(3);
                BiomePlaceUtil.PlaceSceneryMesh("MineFloorPuddleRefl_" + puddlesPlaced, crystalGlowRoots[gc], pud.Glow, crystalGlowMats[gc], wPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 1.4f));
                puddlesPlaced++;
            }

            // 4. Sculpted wet calcite dripstone (stalagmite) clusters beside rock walls & pools (no colliders!).
            int targetDrips = isBest ? 28 : 16;
            int drStep = Mathf.Max(3, n / (targetDrips + 4));
            int dripsPlaced = 0;
            for (int i = 2; i < n - 2 && dripsPlaced < targetDrips; i += drStep)
            {
                int side = (dripsPlaced & 1) == 0 ? -1 : 1;
                float off = half + 4.4f + (float)rng.NextDouble() * 11.0f;
                Vector3 pos = centers[i] + rights[i] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 3.8f)) continue;
                if (FantasyWorldLayout.IsInsideMinePool(layout, pos.x, pos.z, 1.8f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.5f)) continue;

                float gy = TrackTerrain.SampleHeight(pos.x, pos.z);
                Quaternion rot = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float sc = 0.78f + (float)rng.NextDouble() * 0.52f;
                BiomePlaceUtil.PlaceSceneryMesh("MineDripstone_" + dripsPlaced, detailRoot,
                    NeonMineMeshes.GetRealDripstoneCluster(rng.Next(3)), sceneryMat,
                    new Vector3(pos.x, gy - 0.05f, pos.z), rot, Vector3.one * sc, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 1.3f));
                dripsPlaced++;
            }
        }

        /// <summary>Colour of the light a crystal throws: 0 = cyan, 1 = violet, 2 = amber.</summary>
        static Color CrystalLight(int kind)
        {
            return kind == 0 ? new Color(0.28f, 0.80f, 1.00f)
                 : kind == 1 ? new Color(0.66f, 0.34f, 1.00f)
                             : new Color(1.00f, 0.60f, 0.22f);
        }

        /// <summary>Warm light of a hanging work lamp on the floor below and on what passes.</summary>
        static void AddWorkLight(Vector3 lamp, TrackField field, float half, float radius, float pool)
        {
            if (_pools == null) return;
            Color warm = new Color(1.00f, 0.66f, 0.32f);
            HeadLights.AddLamp(lamp - Vector3.up * 0.3f, warm, radius);
            _pools.Ground(lamp, pool, warm, 5.5f, TopHeight(field, half), 0.07f, 8);
        }

        static void BuildMineBackground(Transform detailRoot, Transform[] crystalGlowRoots,
                                        TrackField field, FantasyWorldLayout.MineLayoutData layout, float half,
                                        Material sceneryMat, Material[] crystalGlowMats, int seed)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            float minX = field.TrackMin.x - 210f;
            float maxX = field.TrackMax.x + 210f;
            float minZ = field.TrackMin.z - 210f;
            float maxZ = field.TrackMax.z + 210f;

            BiomeSpatialChunkBaker rockBaker   = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker cyanBaker   = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker purpleBaker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker amberBaker  = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker[] cBakers   = real ? null : new[] { cyanBaker, purpleBaker, amberBaker };

            RealChunkBaker rRockBaker   = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker rCyanBaker   = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker rPurpleBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker rAmberBaker  = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, 4) : null;
            RealChunkBaker[] rCBakers   = real ? new[] { rCyanBaker, rPurpleBaker, rAmberBaker } : null;

            const float step = 29.0f;
            for (float gx = minX; gx <= maxX; gx += step)
            {
                for (float gz = minZ; gz <= maxZ; gz += step)
                {
                    int cx = Mathf.RoundToInt(gx);
                    int cz = Mathf.RoundToInt(gz);
                    if (SceneryNoise.Hash(cx, cz, seed + 11) < 0.32f) continue;

                    float px = gx + (SceneryNoise.Hash(cx, cz, seed + 23) - 0.5f) * 12f;
                    float pz = gz + (SceneryNoise.Hash(cx, cz, seed + 37) - 0.5f) * 12f;
                    float d, baseY;
                    int nearWp;
                    field.QueryTrack(px, pz, out d, out baseY, out nearWp);
                    if (d < half + 52f || d > 235f) continue;
                    if (FantasyWorldLayout.IsInsideMinePool(layout, px, pz, 8f)) continue;

                    float gy = TrackTerrain.SampleHeight(px, pz);
                    Quaternion rot = Quaternion.Euler(0f, SceneryNoise.Hash(cx, cz, seed + 53) * 360f, 0f);

                    // Stratified cavern ridge mass + occasional huge distant glowing quartz cluster!
                    int rv = BiomePlaceUtil.ModHash(seed + cx * 17 + cz * 31, 4);
                    float sclXZ = Mathf.Lerp(1.25f, 2.25f, SceneryNoise.Hash(cx, cz, seed + 67));
                    float sclY  = Mathf.Lerp(1.10f, 2.15f, SceneryNoise.Hash(cx, cz, seed + 79));
                    Vector3 rPos = new Vector3(px, gy - 1.2f, pz);
                    Vector3 rScl = new Vector3(sclXZ, sclY, sclXZ);
                    if (real) rRockBaker.Add(NeonMineMeshes.GetCavernWall(rv), rPos, rot, rScl, normalUpBias: 0.14f);
                    else      rockBaker.Add(NeonMineMeshes.GetCavernWall(rv), rPos, rot, rScl, normalUpBias: 0.14f);

                    if (SceneryNoise.Hash(cx, cz, seed + 97) > 0.42f)
                    {
                        int gc = BiomePlaceUtil.ModHash(seed + cx * 13 + cz * 29, 3);
                        var cl = NeonMineMeshes.GetCrystalCluster(gc == 0 ? 0 : 2);
                        float cSc = Mathf.Lerp(1.45f, 2.35f, SceneryNoise.Hash(cx, cz, seed + 113));
                        Vector3 cp = new Vector3(px + 6.5f, gy - (real ? cSc * 0.85f : 0.2f), pz - 4.5f);
                        if (real) rCBakers[gc].Add(cl.Glow, cp, rot, Vector3.one * cSc, normalUpBias: 0f);
                        else      cBakers[gc].Add(cl.Glow, cp, rot, Vector3.one * cSc, normalUpBias: 0f);
                    }
                }
            }

            if (real)
            {
                rRockBaker.Emit("MineBgCavern", detailRoot, sceneryMat, castShadows: false);
                rCyanBaker.Emit("MineBgCyan", crystalGlowRoots[0], crystalGlowMats[0], castShadows: false);
                rPurpleBaker.Emit("MineBgPurple", crystalGlowRoots[1], crystalGlowMats[1], castShadows: false);
                rAmberBaker.Emit("MineBgAmber", crystalGlowRoots[2], crystalGlowMats[2], castShadows: false);
            }
            else
            {
                rockBaker.Emit("MineBgCavern", detailRoot, sceneryMat, castShadows: false);
                cyanBaker.Emit("MineBgCyan", crystalGlowRoots[0], crystalGlowMats[0], castShadows: false);
                purpleBaker.Emit("MineBgPurple", crystalGlowRoots[1], crystalGlowMats[1], castShadows: false);
                amberBaker.Emit("MineBgAmber", crystalGlowRoots[2], crystalGlowMats[2], castShadows: false);
            }
        }

        // =====================================================================================
        //  HELPERS & UV0 + SUBMESH-1 CHUNK BAKER FOR REAL LOOK
        // =====================================================================================

        static Transform MakeChild(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void SetSurf(SceneryMeshBuilder b, int surface, float tint = 0.55f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        static GameObject PlaceMesh(string name, Transform parent, Mesh mesh, Material mat,
                                    Vector3 pos, Quaternion rot, Vector3 scale, bool castShadows)
        {
            var go = BiomePlaceUtil.PlaceSceneryMesh(name, parent, mesh, mat, pos, rot, scale, castShadows);
            if (SceneryMeshBuilder.BakeSurfaces && mesh != null)
            {
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null)
                    RealMesh.SetMaterials(mr, mesh, mat);
            }
            return go;
        }

        /// <summary>
        /// Spatial 4x4 chunk baker used when <see cref="SceneryMeshBuilder.BakeSurfaces"/> is on:
        /// carries Vector4 UV0 photo coordinates verbatim into solid chunk meshes AND splits any
        /// submesh-1 leaf cards into their own dedicated <see cref="RealLook.Leaves"/> chunk meshes.
        /// </summary>
        sealed class RealChunkBaker
        {
            sealed class UnpackedMesh
            {
                public Vector3[] Verts;
                public Vector3[] Norms;
                public Color32[] Colors;
                public Vector4[] Uvs;
                public int[] Tris0;
                public int[] Tris1;
            }

            sealed class LeafChunkBuffer
            {
                public readonly List<Vector3> Verts = new List<Vector3>(256);
                public readonly List<Vector3> Norms = new List<Vector3>(256);
                public readonly List<Color32> Colors = new List<Color32>(256);
                public readonly List<Vector4> Uvs = new List<Vector4>(256);
                public readonly List<int> Tris = new List<int>(384);

                public void Add(UnpackedMesh src, Vector3 pos, Quaternion rot, Vector3 scale)
                {
                    if (src.Tris1 == null || src.Tris1.Length == 0) return;
                    int vCount = src.Verts.Length;
                    bool hasCols = src.Colors != null && src.Colors.Length == vCount;
                    bool hasNorms = src.Norms != null && src.Norms.Length == vCount;
                    bool hasUvs = src.Uvs != null && src.Uvs.Length == vCount;
                    Vector3 invScale = new Vector3(
                        Mathf.Abs(scale.x) > 1e-5f ? 1f / scale.x : 1f,
                        Mathf.Abs(scale.y) > 1e-5f ? 1f / scale.y : 1f,
                        Mathf.Abs(scale.z) > 1e-5f ? 1f / scale.z : 1f);
                    bool flip = (scale.x * scale.y * scale.z) < 0f;
                    Color32 white32 = new Color32(255, 255, 255, 255);

                    // Remap only vertices referenced by submesh 1 so solid vertices aren't duplicated into leaf chunks.
                    var remap = new Dictionary<int, int>(src.Tris1.Length);
                    for (int t = 0; t < src.Tris1.Length; t += 3)
                    {
                        int i0 = src.Tris1[t];
                        int i1 = flip ? src.Tris1[t + 2] : src.Tris1[t + 1];
                        int i2 = flip ? src.Tris1[t + 1] : src.Tris1[t + 2];
                        int[] tri = { i0, i1, i2 };
                        for (int k = 0; k < 3; k++)
                        {
                            int srcIdx = tri[k];
                            int dstIdx;
                            if (!remap.TryGetValue(srcIdx, out dstIdx))
                            {
                                dstIdx = Verts.Count;
                                remap[srcIdx] = dstIdx;
                                Verts.Add(pos + rot * Vector3.Scale(src.Verts[srcIdx], scale));
                                Vector3 n = hasNorms ? (rot * Vector3.Scale(src.Norms[srcIdx], invScale)) : Vector3.up;
                                Norms.Add(n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up);
                                Colors.Add(hasCols ? src.Colors[srcIdx] : white32);
                                Uvs.Add(hasUvs ? src.Uvs[srcIdx] : Vector4.zero);
                            }
                            Tris.Add(dstIdx);
                        }
                    }
                }

                public Mesh ToLeafMesh(string name)
                {
                    var mesh = new Mesh { name = name };
                    mesh.indexFormat = Verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.SetVertices(Verts);
                    mesh.SetNormals(Norms);
                    mesh.SetColors(Colors);
                    mesh.SetUVs(0, Uvs);
                    mesh.SetTriangles(Tris, 0);
                    mesh.RecalculateBounds();
                    return mesh;
                }
            }

            readonly float _minX;
            readonly float _minZ;
            readonly float _invSpanX;
            readonly float _invSpanZ;
            readonly int _grid;
            readonly SceneryMeshBuilder[] _solidCells;
            readonly LeafChunkBuffer[] _leafCells;
            readonly Dictionary<Mesh, UnpackedMesh> _cache = new Dictionary<Mesh, UnpackedMesh>();
            readonly List<Vector4> _uvScratch = new List<Vector4>(512);

            public RealChunkBaker(float minX, float maxX, float minZ, float maxZ, int grid = 4)
            {
                _minX = minX;
                _minZ = minZ;
                _invSpanX = 1f / Mathf.Max(1f, maxX - minX);
                _invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);
                _grid = Mathf.Max(1, grid);
                _solidCells = new SceneryMeshBuilder[_grid * _grid];
                _leafCells = new LeafChunkBuffer[_grid * _grid];
            }

            public void Add(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, float normalUpBias = 0.20f)
            {
                if (mesh == null) return;
                UnpackedMesh data;
                if (!_cache.TryGetValue(mesh, out data))
                {
                    _uvScratch.Clear();
                    mesh.GetUVs(0, _uvScratch);
                    data = new UnpackedMesh
                    {
                        Verts = mesh.vertices,
                        Norms = mesh.normals,
                        Colors = mesh.colors32,
                        Uvs = _uvScratch.Count == mesh.vertexCount ? _uvScratch.ToArray() : null,
                        Tris0 = mesh.subMeshCount > 0 ? mesh.GetTriangles(0) : null,
                        Tris1 = (mesh.subMeshCount > 1 && RealMesh.HasLeaves(mesh)) ? mesh.GetTriangles(1) : null
                    };
                    _cache[mesh] = data;
                }
                if (data.Verts == null) return;

                int cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - _minX) * _invSpanX * _grid), 0, _grid - 1);
                int cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - _minZ) * _invSpanZ * _grid), 0, _grid - 1);
                int cellIdx = cz * _grid + cx;

                if (data.Tris0 != null && data.Tris0.Length > 0)
                {
                    SceneryMeshBuilder b = _solidCells[cellIdx];
                    if (b == null)
                    {
                        b = new SceneryMeshBuilder();
                        _solidCells[cellIdx] = b;
                    }
                    b.AddTransformedMesh(data.Verts, data.Norms, data.Colors, data.Tris0, pos, rot, scale, normalUpBias, data.Uvs);
                }

                if (data.Tris1 != null && data.Tris1.Length > 0)
                {
                    LeafChunkBuffer lb = _leafCells[cellIdx];
                    if (lb == null)
                    {
                        lb = new LeafChunkBuffer();
                        _leafCells[cellIdx] = lb;
                    }
                    lb.Add(data, pos, rot, scale);
                }
            }

            public void Emit(string prefix, Transform parent, Material mat, bool castShadows)
            {
                Material leafMat = null;
                for (int cz = 0; cz < _grid; cz++)
                {
                    for (int cx = 0; cx < _grid; cx++)
                    {
                        int idx = cz * _grid + cx;
                        SceneryMeshBuilder b = _solidCells[idx];
                        if (b != null && b.TriangleCount > 0)
                        {
                            string chunkName = prefix + "_" + cx + "_" + cz;
                            BiomePlaceUtil.PlaceSceneryMesh(chunkName, parent, b.ToMesh(chunkName + "|R"), mat,
                                Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                        }
                        LeafChunkBuffer lb = _leafCells[idx];
                        if (lb != null && lb.Tris.Count > 0)
                        {
                            if (leafMat == null) leafMat = RealLook.Leaves();
                            string leafName = prefix + "_Leaves_" + cx + "_" + cz;
                            BiomePlaceUtil.PlaceSceneryMesh(leafName, parent, lb.ToLeafMesh(leafName + "|R"), leafMat,
                                Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                        }
                    }
                }
            }
        }
    }
}
