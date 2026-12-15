using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Stylized world decorators for NEONCITY (<see cref="TrackTheme.NeonCity"/>) and
    /// MINE (<see cref="TrackTheme.Mine"/>). Matches the approved quality bar: restyled visual-only
    /// walls (physics untouched), dense varied verge, clustered midground landmarks, 4x4 chunk-baked
    /// outer layer, custom 360-degree horizon, solid colliders on all PhysicsAudit names, static
    /// batching, one shared SceneryLit material + Glow accent materials (+ glossy Solid puddles/water).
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

        public static void DecorateNeonCity(Transform root, TrackDefinition def,
                                            List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = FantasyWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentNeon.Puddles != null)
                ? TrackTerrain.CurrentNeon
                : FantasyWorldLayout.ComputeNeonLayout(field, centers, rights, seed);

            Material sceneryMat  = MatFactory.Scenery(Color.white, 0f);
            Material puddleMat   = MatFactory.Solid(new Color(0.05f, 0.07f, 0.14f), smoothness: 0.95f, metallic: 0.38f);
            Material glowCyanMat = MatFactory.Glow(NeonCyanCol, NeonTubeIntensity);
            Material glowPinkMat = MatFactory.Glow(NeonPinkCol, NeonTubeIntensity);
            Material glowWarmMat = MatFactory.Glow(NeonWarmWinCol, 2.05f);
            Material glowBlueMat = MatFactory.Glow(NeonBlueWinCol, 1.90f);

            var shadowRoot   = MakeChild(root, "Neon_Shadow");
            var detailRoot   = MakeChild(root, "Neon_Detail");
            var puddleRoot   = MakeChild(root, "Neon_Puddles");
            var glowCyanRoot = MakeChild(root, "Neon_GlowCyan");
            var glowPinkRoot = MakeChild(root, "Neon_GlowPink");
            var glowWarmRoot = MakeChild(root, "Neon_GlowWarm");
            var glowBlueRoot = MakeChild(root, "Neon_GlowBlue");

            var placed = new List<BiomeFootprint>(1024);

            // 1. Concrete Jersey walls with recessed glowing pink & cyan neon tube strips!
            BuildNeonWalls(root, shadowRoot, glowCyanRoot, glowPinkRoot, def, centers, rights,
                sceneryMat, glowCyanMat, glowPinkMat);

            // 2. Urban highway overpasses spanning select straightaways (colliders ONLY on outer piers!).
            BuildNeonOverpasses(shadowRoot, glowCyanRoot, glowPinkRoot, def, field, layout, centers, rights,
                placed, sceneryMat, glowCyanMat, glowPinkMat);

            // 3. Sweeping elevated monorail guideway, grounded outer piers & 2 articulated glowing trains!
            BuildNeonMonorail(shadowRoot, glowCyanRoot, glowPinkRoot, def, field, layout, placed,
                sceneryMat, glowCyanMat, glowPinkMat);

            // 4. Reflective smooth dark night puddles with neon shimmer reflections!
            BuildNeonPuddles(puddleRoot, glowCyanRoot, glowPinkRoot, layout,
                puddleMat, glowCyanMat, glowPinkMat, seed + 89);

            // 5. Dense varied setback skyscrapers with irregular lit window grids, antennas & water tanks!
            BuildNeonSkyscrapers(shadowRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowBlueRoot,
                def, field, layout, centers, rights, placed,
                sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowBlueMat, seed + 173);

            // 6. Shape-only neon signs (arrows, circles, waves, stars, diamonds) & abstract colour billboards!
            BuildNeonSignsAndBillboards(shadowRoot, glowCyanRoot, glowPinkRoot, def, field, layout,
                centers, rights, placed, sceneryMat, glowCyanMat, glowPinkMat, seed + 293);

            // 7. Street lamps, simple crafted parked cars & dense urban verge clutter!
            BuildNeonStreetAndVerge(shadowRoot, detailRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot,
                def, field, layout, centers, rights, placed,
                sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, seed + 419);

            // 8. 4x4 chunk-baked outer glowing metropolis so aerial View 4 is an unbroken night skyline!
            BuildNeonBackground(detailRoot, glowCyanRoot, glowPinkRoot, glowWarmRoot, glowBlueRoot,
                field, half, sceneryMat, glowCyanMat, glowPinkMat, glowWarmMat, glowBlueMat, seed + 563);

            // 9. 360-degree night city horizon skyline with glowing distant windows!
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(puddleRoot.gameObject);
            StaticBatchingUtility.Combine(glowCyanRoot.gameObject);
            StaticBatchingUtility.Combine(glowPinkRoot.gameObject);
            StaticBatchingUtility.Combine(glowWarmRoot.gameObject);
            StaticBatchingUtility.Combine(glowBlueRoot.gameObject);
        }

        static void BuildNeonWalls(Transform root, Transform parent, Transform glowCyanParent, Transform glowPinkParent,
                                   TrackDefinition def, List<Vector3> centers, List<Vector3> rights,
                                   Material sceneryMat, Material glowCyanMat, Material glowPinkMat)
        {
            float half = def.Width * 0.5f;
            float wallH = Mathf.Clamp(def.WallHeight, 1.0f, 1.9f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            var wallB = new SceneryMeshBuilder();
            var cyanB = new SceneryMeshBuilder();
            var pinkB = new SceneryMeshBuilder();

            Color concDark = new Color(0.14f, 0.16f, 0.22f);
            Color concMid  = new Color(0.24f, 0.27f, 0.35f);
            Color concTop  = new Color(0.35f, 0.38f, 0.48f);
            Color postDark = new Color(0.10f, 0.12f, 0.17f);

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
                    bool isPink = (((i + side * 7) / 14) & 1) == 1;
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

            BiomePlaceUtil.PlaceSceneryMesh("NeonCityWall", parent, wallB.ToMesh("NeonCityWall"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            if (cyanB.TriangleCount > 0)
                BiomePlaceUtil.PlaceSceneryMesh("NeonWallStripCyan", glowCyanParent, cyanB.ToMesh("NeonWallStripCyan"),
                    glowCyanMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            if (pinkB.TriangleCount > 0)
                BiomePlaceUtil.PlaceSceneryMesh("NeonWallStripPink", glowPinkParent, pinkB.ToMesh("NeonWallStripPink"),
                    glowPinkMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
        }

        static void BuildNeonOverpasses(Transform shadowRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                        TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                        List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                        Material sceneryMat, Material glowCyanMat, Material glowPinkMat)
        {
            if (layout.OverpassWaypoints == null || layout.OverpassWaypoints.Length == 0) return;

            int n = centers.Count;
            float half = def.Width * 0.5f;
            float clearSpanHalf = half + 6.6f; // Grounded concrete piers sit safely OUTSIDE track walls!
            float deckClearY = 11.2f;          // Huge vertical headroom above cars & chase cameras.
            float bridgeHalfLen = half + 26.0f;
            float deckHalfDepth = 4.6f;

            Color concDark = new Color(0.14f, 0.16f, 0.22f);
            Color concMid  = new Color(0.24f, 0.27f, 0.36f);
            Color concTop  = new Color(0.34f, 0.38f, 0.47f);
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

                // Main concrete box-girder road span high above track (+X spans across track, +Z is bridge depth).
                GreenWorldMeshes.AddAxisBox(bodyB, -bridgeHalfLen, bridgeHalfLen, deckClearY, deckClearY + 1.65f,
                    -deckHalfDepth, deckHalfDepth, concDark, concMid, asphalt, includeBottom: true);
                // Upper highway parapet guardrails along both edges of the overpass deck.
                GreenWorldMeshes.AddAxisBox(bodyB, -bridgeHalfLen, bridgeHalfLen, deckClearY + 1.62f, deckClearY + 2.75f,
                    deckHalfDepth - 0.52f, deckHalfDepth + 0.08f, concDark, concMid, concTop);
                GreenWorldMeshes.AddAxisBox(bodyB, -bridgeHalfLen, bridgeHalfLen, deckClearY + 1.62f, deckClearY + 2.75f,
                    -(deckHalfDepth + 0.08f), -(deckHalfDepth - 0.52f), concDark, concMid, concTop);

                // Under-deck neon edge tubes facing approaching traffic on both sides!
                GreenWorldMeshes.AddAxisBox(cyanB, -bridgeHalfLen + 1f, bridgeHalfLen - 1f, deckClearY + 0.35f, deckClearY + 0.65f,
                    deckHalfDepth - 0.04f, deckHalfDepth + 0.18f, Color.white, Color.white, Color.white, true);
                GreenWorldMeshes.AddAxisBox(pinkB, -bridgeHalfLen + 1f, bridgeHalfLen - 1f, deckClearY + 0.35f, deckClearY + 0.65f,
                    -(deckHalfDepth + 0.18f), -(deckHalfDepth - 0.04f), Color.white, Color.white, Color.white, true);

                // Overhead lamp posts lining the overpass upper deck for unmistakable urban highway scale!
                for (float lx = -bridgeHalfLen + 5f; lx <= bridgeHalfLen - 5f; lx += 12f)
                {
                    FoliageMeshes.AddCylinder(bodyB, new Vector3(lx, deckClearY + 2.65f, deckHalfDepth - 0.25f),
                        new Vector3(lx, deckClearY + 6.45f, deckHalfDepth - 0.25f), 0.14f, 0.10f, 5, concDark, poleCol, true, false);
                    GreenWorldMeshes.AddAxisBox(cyanB, lx - 0.28f, lx + 0.28f, deckClearY + 6.25f, deckClearY + 6.52f,
                        deckHalfDepth - 0.65f, deckHalfDepth + 0.10f, Color.white, Color.white, Color.white, true);
                }

                // Four grounded concrete T-piers: twin roadside piers outside Wall_L / Wall_R + twin outer ramp abutments.
                float[] pierXs = { -clearSpanHalf, clearSpanHalf, -(bridgeHalfLen - 3.5f), bridgeHalfLen - 3.5f };
                for (int p = 0; p < pierXs.Length; p++)
                {
                    float px = pierXs[p];
                    GreenWorldMeshes.AddAxisBox(bodyB, px - 1.25f, px + 1.25f, -3.5f, deckClearY - 0.6f,
                        -1.55f, 1.55f, concDark, concMid, concTop);
                    // Flared concrete pier cap beam supporting the deck girder.
                    GreenWorldMeshes.AddAxisBox(bodyB, px - 1.55f, px + 1.55f, deckClearY - 0.75f, deckClearY + 0.08f,
                        -deckHalfDepth + 0.35f, deckHalfDepth - 0.35f, concDark, concMid, concTop, true);
                }

                var go = BiomePlaceUtil.PlaceSceneryMesh("BridgePier", shadowRoot, bodyB.ToMesh("NeonOverpass_" + k),
                    sceneryMat, c, rot, Vector3.one, castShadows: true);
                // Colliders STRICTLY on the grounded outer side piers — NEVER spanning over the track!
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(-clearSpanHalf, deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3( clearSpanHalf, deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(-(bridgeHalfLen - 3.5f), deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(  bridgeHalfLen - 3.5f,  deckClearY * 0.5f, 0f), new Vector3(2.6f, deckClearY, 3.2f));

                BiomePlaceUtil.PlaceSceneryMesh("NeonOverpassGlowC_" + k, glowCyanRoot, cyanB.ToMesh("NeonOverpassGlowC_" + k),
                    glowCyanMat, c, rot, Vector3.one, castShadows: false);
                BiomePlaceUtil.PlaceSceneryMesh("NeonOverpassGlowP_" + k, glowPinkRoot, pinkB.ToMesh("NeonOverpassGlowP_" + k),
                    glowPinkMat, c, rot, Vector3.one, castShadows: false);

                // Reserve footprints around the grounded piers so buildings don't clip into them.
                placed.Add(new BiomeFootprint(c.x - r.x * clearSpanHalf, c.z - r.z * clearSpanHalf, 7.5f));
                placed.Add(new BiomeFootprint(c.x + r.x * clearSpanHalf, c.z + r.z * clearSpanHalf, 7.5f));
                placed.Add(new BiomeFootprint(c.x - r.x * (bridgeHalfLen - 3.5f), c.z - r.z * (bridgeHalfLen - 3.5f), 8.5f));
                placed.Add(new BiomeFootprint(c.x + r.x * (bridgeHalfLen - 3.5f), c.z + r.z * (bridgeHalfLen - 3.5f), 8.5f));
            }
        }

        static void BuildNeonMonorail(Transform shadowRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                      TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                      List<BiomeFootprint> placed,
                                      Material sceneryMat, Material glowCyanMat, Material glowPinkMat)
        {
            Vector3[] pts = layout.MonorailPoints;
            if (pts == null || pts.Length < 4) return;

            float half = def.Width * 0.5f;
            var railB = new SceneryMeshBuilder();
            var glowB = new SceneryMeshBuilder();

            Color beamDark = new Color(0.15f, 0.18f, 0.25f);
            Color beamMid  = new Color(0.27f, 0.31f, 0.40f);
            Color beamTop  = new Color(0.38f, 0.42f, 0.52f);

            // Continuous concrete monorail guideway beam + continuous glowing cyan side-rail ribbon!
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                Vector3 seg = b - a;
                if (seg.sqrMagnitude < 0.1f) continue;

                GreenWorldMeshes.AddOrientedBeam(railB, a, b, 1.05f, 0.92f, beamDark, beamTop, Vector3.up);
                // Side glowing guideway power rail along both flanks of the concrete beam.
                Vector3 dir = seg.normalized;
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
                GreenWorldMeshes.AddOrientedBeam(glowB, a + side * 1.08f, b + side * 1.08f, 0.08f, 0.16f, Color.white, Color.white, Vector3.up);
                GreenWorldMeshes.AddOrientedBeam(glowB, a - side * 1.08f, b - side * 1.08f, 0.08f, 0.16f, Color.white, Color.white, Vector3.up);
            }

            BiomePlaceUtil.PlaceSceneryMesh("MonorailGuideway", shadowRoot, railB.ToMesh("MonorailGuideway"),
                sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            BiomePlaceUtil.PlaceSceneryMesh("MonorailGlowRail", glowCyanRoot, glowB.ToMesh("MonorailGlowRail"),
                glowCyanMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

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
                GreenWorldMeshes.AddAxisBox(pierB, -0.82f, 0.82f, -2.5f, pierH, -0.88f, 0.88f, beamDark, beamMid, beamTop);
                GreenWorldMeshes.AddAxisBox(pierB, -1.55f, 1.55f, pierH - 0.72f, pierH + 0.25f, -1.05f, 1.05f, beamDark, beamMid, beamTop, true);

                var pierGo = BiomePlaceUtil.PlaceSceneryMesh("BridgePier", shadowRoot, pierB.ToMesh("MonorailPier_" + i),
                    sceneryMat, new Vector3(topPt.x, groundY, topPt.z), rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(pierGo, new Vector3(0f, pierH * 0.5f, 0f), new Vector3(1.8f, pierH, 1.9f));
                placed.Add(new BiomeFootprint(topPt.x, topPt.z, 4.8f));
            }

            // Two sleek articulated futuristic monorail trains perched high on the guideway!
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
                BiomePlaceUtil.PlaceSceneryMesh("MonorailTrainGlow_" + t, t == 0 ? glowCyanRoot : glowPinkRoot, train.Glow,
                    t == 0 ? glowCyanMat : glowPinkMat, tp, trot, Vector3.one, castShadows: false);
            }
        }

        static void BuildNeonPuddles(Transform puddleRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                     FantasyWorldLayout.NeonLayoutData layout,
                                     Material puddleMat, Material glowCyanMat, Material glowPinkMat, int seed)
        {
            if (layout.Puddles == null) return;
            for (int i = 0; i < layout.Puddles.Count; i++)
            {
                var site = layout.Puddles[i];
                site.SurfaceY = TrackTerrain.SampleHeight(site.Center.x, site.Center.z) + 0.045f;
                Mesh puddleMesh = DunesBeachMeshes.BuildBasinWaterMesh(site, seed + i * 31);
                BiomePlaceUtil.PlaceSceneryMesh("NeonPuddle_" + i, puddleRoot, puddleMesh,
                    puddleMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                // Crisp neon reflection shimmer bars lying flat across the glossy puddle surface!
                var shimB = new SceneryMeshBuilder();
                float cy = site.SurfaceY + 0.025f;
                float cYaw = Mathf.Cos(site.YawRad);
                float sYaw = Mathf.Sin(site.YawRad);
                for (int r = -1; r <= 1; r++)
                {
                    float lx0 = -site.RadiusX * (0.44f - Mathf.Abs(r) * 0.10f);
                    float lx1 =  site.RadiusX * (0.44f - Mathf.Abs(r) * 0.10f);
                    float lz = r * site.RadiusZ * 0.28f;
                    Vector3 pa = new Vector3(site.Center.x + lx0 * cYaw - lz * sYaw, cy, site.Center.z + lx0 * sYaw + lz * cYaw);
                    Vector3 pb = new Vector3(site.Center.x + lx1 * cYaw - lz * sYaw, cy, site.Center.z + lx1 * sYaw + lz * cYaw);
                    GreenWorldMeshes.AddOrientedBeam(shimB, pa, pb, 0.14f, 0.018f, Color.white, Color.white, Vector3.up);
                }
                bool pinkShim = (i & 1) == 1;
                BiomePlaceUtil.PlaceSceneryMesh("NeonPuddleRefl_" + i, pinkShim ? glowPinkRoot : glowCyanRoot,
                    shimB.ToMesh("NeonPuddleRefl_" + i), pinkShim ? glowPinkMat : glowCyanMat,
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
                    var sk = NeonMineMeshes.GetSkyscraper(v);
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
                    sk.AccentNeon, pinkAccent ? glowPinkMat : glowCyanMat, pos, rot, scale, false);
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

                int v = BiomePlaceUtil.ModHash(seed + i * 19, 5);
                var sign = NeonMineMeshes.GetNeonSign(v);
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
                Vector3 scale = Vector3.one * sc;

                var go = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot, sign.Frame,
                    sceneryMat, wPos, rot, scale, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, sign.Height * 0.5f, 0f), new Vector3(1.1f, sign.Height, 1.1f));

                bool swap = (i & 1) == 1;
                BiomePlaceUtil.PlaceSceneryMesh("NeonSignGlowA", swap ? glowPinkRoot : glowCyanRoot, sign.GlowA,
                    swap ? glowPinkMat : glowCyanMat, wPos, rot, scale, false);
                BiomePlaceUtil.PlaceSceneryMesh("NeonSignGlowB", swap ? glowCyanRoot : glowPinkRoot, sign.GlowB,
                    swap ? glowCyanMat : glowPinkMat, wPos, rot, scale, false);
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
                BiomePlaceUtil.PlaceSceneryMesh("BillboardGlow", pinkFrame ? glowPinkRoot : glowCyanRoot, bb.GlowBorder,
                    pinkFrame ? glowPinkMat : glowCyanMat, wPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 5.6f));
            }
        }

        static void BuildNeonStreetAndVerge(Transform shadowRoot, Transform detailRoot,
                                            Transform glowCyanRoot, Transform glowPinkRoot, Transform glowWarmRoot,
                                            TrackDefinition def, TrackField field, FantasyWorldLayout.NeonLayoutData layout,
                                            List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                            Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                            Material glowWarmMat, int seed)
        {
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

                    bool warmLamp = ((i + (side > 0 ? 1 : 0)) % 3) == 0;
                    BiomePlaceUtil.PlaceSceneryMesh("StreetLampGlow", warmLamp ? glowWarmRoot : glowCyanRoot,
                        lamp.Glow, warmLamp ? glowWarmMat : glowCyanMat, wPos, rot, Vector3.one, false);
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
                BiomePlaceUtil.PlaceSceneryMesh("ParkedCarHead", glowCyanRoot, car.Headlights, glowCyanMat, wPos, rot, Vector3.one, false);
                BiomePlaceUtil.PlaceSceneryMesh("ParkedCarTail", glowPinkRoot, car.Taillights, glowPinkMat, wPos, rot, Vector3.one, false);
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

                    BiomePlaceUtil.PlaceSceneryMesh("UrbanVerge_" + pv, detailRoot, NeonMineMeshes.GetUrbanVergeProp(pv),
                        sceneryMat, new Vector3(pos.x, gy - 0.05f, pos.z), rot, Vector3.one, castShadows: false);
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 1.9f));
                }
            }
        }

        static void BuildNeonBackground(Transform detailRoot, Transform glowCyanRoot, Transform glowPinkRoot,
                                        Transform glowWarmRoot, Transform glowBlueRoot,
                                        TrackField field, float half,
                                        Material sceneryMat, Material glowCyanMat, Material glowPinkMat,
                                        Material glowWarmMat, Material glowBlueMat, int seed)
        {
            float minX = field.TrackMin.x - 215f;
            float maxX = field.TrackMax.x + 215f;
            float minZ = field.TrackMin.z - 215f;
            float maxZ = field.TrackMax.z + 215f;

            var bodyBaker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            var warmBaker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            var blueBaker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            var cyanBaker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            var pinkBaker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);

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
                    var sk = NeonMineMeshes.GetFarSkyscraper(v);
                    float gy = TrackTerrain.SampleHeight(px, pz);
                    float sclXZ = Mathf.Lerp(1.05f, 1.55f, SceneryNoise.Hash(cx, cz, seed + 61));
                    float sclY  = Mathf.Lerp(0.85f, 1.65f, SceneryNoise.Hash(cx, cz, seed + 73));
                    Quaternion rot = Quaternion.Euler(0f, BiomePlaceUtil.ModHash(cx * 7 + cz * 13, 4) * 90f, 0f);
                    Vector3 wPos = new Vector3(px, gy - 0.6f, pz);
                    Vector3 scale = new Vector3(sclXZ, sclY, sclXZ);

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

            bodyBaker.Emit("NeonBgCity", detailRoot, sceneryMat, castShadows: false);
            warmBaker.Emit("NeonBgWinW", glowWarmRoot, glowWarmMat, castShadows: false);
            blueBaker.Emit("NeonBgWinB", glowBlueRoot, glowBlueMat, castShadows: false);
            cyanBaker.Emit("NeonBgCyan", glowCyanRoot, glowCyanMat, castShadows: false);
            pinkBaker.Emit("NeonBgPink", glowPinkRoot, glowPinkMat, castShadows: false);
        }

        // =====================================================================================
        //  2. MINE — Rock Tunnel Arches, Stratified Cavern Walls, Crystals, Rails, Carts, Waterfall
        // =====================================================================================

        public static void DecorateMine(Transform root, TrackDefinition def,
                                        List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = FantasyWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentMine.GlowPools != null)
                ? TrackTerrain.CurrentMine
                : FantasyWorldLayout.ComputeMineLayout(field, centers, rights, seed);

            Material sceneryMat    = MatFactory.Scenery(Color.white, 0f);
            Material waterfallMat  = MatFactory.Solid(new Color(0.28f, 0.78f, 0.92f), smoothness: 0.90f, metallic: 0.08f);
            Material glowCyanMat   = MatFactory.Glow(MineCyanCol, MineCrystalIntensity);
            Material glowPurpleMat = MatFactory.Glow(MinePurpleCol, MineCrystalIntensity);
            Material glowAmberMat  = MatFactory.Glow(MineAmberCol, 2.65f);

            var shadowRoot     = MakeChild(root, "Mine_Shadow");
            var detailRoot     = MakeChild(root, "Mine_Detail");
            var waterRoot      = MakeChild(root, "Mine_Waterfall");
            var glowCyanRoot   = MakeChild(root, "Mine_GlowCyan");
            var glowPurpleRoot = MakeChild(root, "Mine_GlowPurple");
            var glowAmberRoot  = MakeChild(root, "Mine_GlowAmber");

            Transform[] crystalGlowRoots = { glowCyanRoot, glowPurpleRoot, glowAmberRoot };
            Material[]  crystalGlowMats  = { glowCyanMat,  glowPurpleMat,  glowAmberMat };

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled timber-and-rock barrier walls along Wall_L and Wall_R!
            BuildMineWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Dramatic decorative rock tunnel arches over parts of the track (colliders ONLY on solid side piers!).
            BuildMineTunnelArches(shadowRoot, crystalGlowRoots, glowAmberRoot, def, field, layout,
                centers, rights, placed, sceneryMat, crystalGlowMats, glowAmberMat, seed + 101);

            // 3. Subterranean waterfall pouring from stratified cliff into glowing cyan pool + secondary glow pools!
            BuildMineWaterfallAndPools(shadowRoot, detailRoot, waterRoot, crystalGlowRoots, glowAmberRoot,
                field, layout, placed, sceneryMat, waterfallMat, crystalGlowMats, glowAmberMat, seed + 193);

            // 4. Narrow-gauge mine-cart rails running alongside walls with ore- & crystal-loaded mine carts!
            BuildMineRailsAndCarts(shadowRoot, detailRoot, crystalGlowRoots, def, field, layout,
                centers, rights, placed, sceneryMat, crystalGlowMats, seed + 281);

            // 5. Stratified cavern walls, rock pillars, multi-tier timber scaffolding & ore piles!
            BuildMineCavernAndScaffolding(shadowRoot, crystalGlowRoots, glowAmberRoot, def, field, layout,
                centers, rights, placed, sceneryMat, crystalGlowMats, glowAmberMat, seed + 379);

            // 6. Glowing crystal clusters of many sizes (cyan, purple, amber) & timber supports + hanging lanterns!
            BuildMineCrystalsAndLanterns(shadowRoot, detailRoot, crystalGlowRoots, glowAmberRoot, def, field, layout,
                centers, rights, placed, sceneryMat, crystalGlowMats, glowAmberMat, seed + 487);

            // 7. 4x4 chunk-baked outer cavern ridges & distant glowing crystal clusters for aerial View 4!
            BuildMineBackground(detailRoot, crystalGlowRoots, field, layout, half,
                sceneryMat, crystalGlowMats, seed + 607);

            // 8. Jagged dark stratified cavern rock rim horizon with distant crystal veins!
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(waterRoot.gameObject);
            StaticBatchingUtility.Combine(glowCyanRoot.gameObject);
            StaticBatchingUtility.Combine(glowPurpleRoot.gameObject);
            StaticBatchingUtility.Combine(glowAmberRoot.gameObject);
        }

        static void BuildMineWalls(Transform root, Transform parent, TrackDefinition def,
                                   List<Vector3> centers, List<Vector3> rights, Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            float wallH = Mathf.Clamp(def.WallHeight, 1.0f, 1.85f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            var b = new SceneryMeshBuilder();
            Color rockDark  = new Color(0.14f, 0.15f, 0.21f);
            Color rockMid   = new Color(0.24f, 0.26f, 0.34f);
            Color rockTop   = new Color(0.35f, 0.37f, 0.46f);
            Color woodDark  = new Color(0.26f, 0.17f, 0.10f);
            Color woodMid   = new Color(0.42f, 0.28f, 0.16f);
            Color woodLight = new Color(0.54f, 0.38f, 0.22f);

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

                    // Chunky lower dark-rock masonry base + stout horizontal timber cribbing rail on top!
                    float jitterH = (SceneryNoise.Hash(i, side, seed + 13) - 0.5f) * 0.16f;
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

            BiomePlaceUtil.PlaceSceneryMesh("MineWall", parent, b.ToMesh("MineWall"),
                mat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        static void BuildMineTunnelArches(Transform shadowRoot, Transform[] crystalGlowRoots, Transform glowAmberRoot,
                                          TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                          List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                          Material sceneryMat, Material[] crystalGlowMats, Material glowAmberMat, int seed)
        {
            if (layout.TunnelArchWaypoints == null || layout.TunnelArchWaypoints.Length == 0) return;

            int n = centers.Count;
            float half = def.Width * 0.5f;
            float innerSpanHalf = half + 4.4f;  // Arch inside feet sit strictly OUTSIDE Wall_L/Wall_R!
            float pierCenterX   = half + 6.4f;  // Solid rock side piers grounded well clear of track!
            float crownClearY   = 12.6f;        // Huge vertical headroom so cars & camera NEVER touch!

            Color slateDark  = new Color(0.13f, 0.14f, 0.20f);
            Color slateMid   = new Color(0.22f, 0.24f, 0.32f);
            Color copperBand = new Color(0.38f, 0.26f, 0.22f);
            Color quartzTop  = new Color(0.36f, 0.39f, 0.48f);
            Color woodDark   = new Color(0.25f, 0.16f, 0.10f);
            Color woodLight  = new Color(0.46f, 0.32f, 0.19f);

            var lantern = NeonMineMeshes.GetHangingLantern();

            for (int k = 0; k < layout.TunnelArchWaypoints.Length; k++)
            {
                int baseWp = layout.TunnelArchWaypoints[k];
                int colIdx = k % 3; // Rotate cyan / purple / amber crystal accents across tunnel zones!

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
                        GreenWorldMeshes.AddAxisBox(rockB, px - 2.35f, px + 2.35f, -3.5f, 5.2f, -3.2f, 3.2f, slateDark, slateMid, copperBand);
                        GreenWorldMeshes.AddAxisBox(rockB, px - 2.05f, px + 2.05f, 4.8f, 9.0f, -2.85f, 2.85f, slateMid, copperBand, quartzTop);
                        // Timber tunnel-portal upright post tucked inside the rock face.
                        float tx = sx * (innerSpanHalf + 0.25f);
                        GreenWorldMeshes.AddAxisBox(rockB, tx - 0.34f, tx + 0.34f, -1.5f, 8.2f, -0.34f, 0.34f, woodDark, woodLight, woodLight);
                    }

                    // Sculpted 9-segment parabolic natural rock cavern arch spanning high overhead (clearance >= 12.6 m)!
                    const int archSegs = 9;
                    for (int s = 0; s < archSegs; s++)
                    {
                        float u0 = s / (float)archSegs;
                        float u1 = (s + 1) / (float)archSegs;
                        float a0 = Mathf.Lerp(Mathf.PI, 0f, u0);
                        float a1 = Mathf.Lerp(Mathf.PI, 0f, u1);

                        // Inner arch curve stays strictly >= crownClearY at center and >= innerSpanHalf at sides!
                        Vector3 p0 = new Vector3(Mathf.Cos(a0) * (innerSpanHalf + 1.8f), 7.0f + Mathf.Sin(a0) * (crownClearY - 5.2f), 0f);
                        Vector3 p1 = new Vector3(Mathf.Cos(a1) * (innerSpanHalf + 1.8f), 7.0f + Mathf.Sin(a1) * (crownClearY - 5.2f), 0f);

                        float thick = 2.65f + 0.65f * SceneryNoise.Hash(s + rib * 13, k, seed + 17);
                        Color segBot = (s % 3 == 1) ? copperBand : slateMid;
                        Color segTop = (s % 2 == 0) ? quartzTop : slateMid;
                        GreenWorldMeshes.AddOrientedBeam(rockB, p0, p1, 2.75f, thick * 0.55f, segBot, segTop, Vector3.forward);

                        // Heavy curved timber lining ribs framing the underside of the stone tunnel vault!
                        Vector3 t0 = p0 + Vector3.down * (thick * 0.50f);
                        Vector3 t1 = p1 + Vector3.down * (thick * 0.50f);
                        GreenWorldMeshes.AddOrientedBeam(rockB, t0, t1, 0.34f, 0.30f, woodDark, woodLight, Vector3.forward);

                        // Safe decorative rock stalactites & glowing crystal veins tucked high in the arch ceiling (>= 10.6 m)!
                        if (s >= 2 && s <= archSegs - 3 && (s & 1) == 0)
                        {
                            Vector3 midPt = (p0 + p1) * 0.5f + Vector3.down * (thick * 0.45f);
                            float stalLen = Mathf.Min(1.65f, Mathf.Max(0.75f, midPt.y - 10.8f));
                            FoliageMeshes.AddCylinder(rockB, midPt + Vector3.down * stalLen, midPt + Vector3.up * 0.2f,
                                0.08f, 0.56f, 5, slateDark, slateMid, false, true);

                            // Glowing crystal spikes erupting from the tunnel arch ceiling & shoulders!
                            Vector3 crysDir = new Vector3((u0 - 0.5f) * 0.5f, -0.88f, 0.18f).normalized;
                            NeonMineMeshes.AddHexCrystalSpire(crysB, midPt + Vector3.right * 0.8f, crysDir, 1.45f, 0.24f);
                        }
                    }

                    // Prominent glowing crystal accents embedded into both rock side piers facing oncoming traffic!
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        Vector3 shoulder = new Vector3(sx * (innerSpanHalf + 0.6f), 4.6f, -2.5f);
                        Vector3 cDir = new Vector3(-sx * 0.52f, 0.62f, -0.58f).normalized;
                        NeonMineMeshes.AddHexCrystalSpire(crysB, shoulder, cDir, 2.25f, 0.34f);
                        NeonMineMeshes.AddHexCrystalSpire(crysB, shoulder + Vector3.down * 0.6f,
                            new Vector3(-sx * 0.68f, 0.36f, -0.62f).normalized, 1.55f, 0.25f);
                    }

                    var archGo = BiomePlaceUtil.PlaceSceneryMesh("StoneArch", shadowRoot, rockB.ToMesh("MineTunnelArch_" + k + "_" + rib),
                        sceneryMat, c, rot, Vector3.one, castShadows: true);
                    // Colliders STRICTLY on the solid rock side piers OUTSIDE the walls — NEVER across the road!
                    BiomePlaceUtil.AddSimpleBoxCollider(archGo, new Vector3(-pierCenterX, 4.4f, 0f), new Vector3(4.5f, 9.2f, 6.2f));
                    BiomePlaceUtil.AddSimpleBoxCollider(archGo, new Vector3( pierCenterX, 4.4f, 0f), new Vector3(4.5f, 9.2f, 6.2f));

                    BiomePlaceUtil.PlaceSceneryMesh("TunnelArchCrys_" + k + "_" + rib, crystalGlowRoots[colIdx],
                        crysB.ToMesh("TunnelArchCrys_" + k + "_" + rib), crystalGlowMats[colIdx], c, rot, Vector3.one, false);

                    // Pair of warm glowing hanging amber lanterns suspended inside the first arch portal (safe at y=6.8 m)!
                    if (rib == 0)
                    {
                        for (int sx = -1; sx <= 1; sx += 2)
                        {
                            Vector3 lp = c + r * (sx * (innerSpanHalf - 0.1f)) + Vector3.up * 7.6f;
                            BiomePlaceUtil.PlaceSceneryMesh("ArchLanternBody", shadowRoot, lantern.Body, sceneryMat, lp, rot, Vector3.one * 1.15f, false);
                            BiomePlaceUtil.PlaceSceneryMesh("ArchLanternGlow", glowAmberRoot, lantern.Glow, glowAmberMat, lp, rot, Vector3.one * 1.15f, false);
                        }
                    }

                    placed.Add(new BiomeFootprint(c.x - r.x * pierCenterX, c.z - r.z * pierCenterX, 7.2f));
                    placed.Add(new BiomeFootprint(c.x + r.x * pierCenterX, c.z + r.z * pierCenterX, 7.2f));
                }
            }
        }

        static void BuildMineWaterfallAndPools(Transform shadowRoot, Transform detailRoot, Transform waterRoot,
                                               Transform[] crystalGlowRoots, Transform glowAmberRoot,
                                               TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                               List<BiomeFootprint> placed,
                                               Material sceneryMat, Material waterfallMat,
                                               Material[] crystalGlowMats, Material glowAmberMat, int seed)
        {
            // 1. Hero Subterranean Waterfall cascading down a stratified cavern cliff into a glowing cyan pool!
            if (layout.HasWaterfallPool)
            {
                var wf = layout.WaterfallPool;
                Vector3 cliffDir = layout.WaterfallCliffDir.sqrMagnitude > 0.01f
                    ? layout.WaterfallCliffDir.normalized
                    : new Vector3(-0.65f, 0f, 0.76f).normalized;
                Vector3 poolFwd = -cliffDir; // Waterfall pours FROM cliffDir INTO pool!
                Vector3 poolRight = Vector3.Cross(Vector3.up, poolFwd).normalized;
                Quaternion wfRot = Quaternion.LookRotation(poolFwd, Vector3.up);

                // Glowing cyan pool basin surface!
                Mesh poolMesh = DunesBeachMeshes.BuildBasinWaterMesh(wf, seed + 17);
                BiomePlaceUtil.PlaceSceneryMesh("MineWaterfallPoolGlow", crystalGlowRoots[0], poolMesh,
                    crystalGlowMats[0], Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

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

                // Glossy cascading waterfall ribbons + glowing foam splash rings where water strikes the glowing pool!
                Vector3 fallOrigin = cliffPos + poolFwd * 5.6f;
                var waterB = new SceneryMeshBuilder();
                var splashB = new SceneryMeshBuilder();
                float fallH = 19.5f;
                const int steps = 8;
                float[] ribbonOffs = { -2.4f, 0f, 2.3f };
                float[] ribbonWids = {  1.3f, 2.2f, 1.15f };

                for (int rb = 0; rb < ribbonOffs.Length; rb++)
                {
                    float rx = ribbonOffs[rb];
                    float rw = ribbonWids[rb];
                    for (int s = 0; s < steps; s++)
                    {
                        float u0 = s / (float)steps;
                        float u1 = (s + 1) / (float)steps;
                        // Parabolic free-fall arc pouring forward into the glowing basin!
                        Vector3 p0 = fallOrigin + poolRight * rx + poolFwd * (u0 * u0 * 5.2f) + Vector3.up * ((1f - u0 * u0) * fallH);
                        Vector3 p1 = fallOrigin + poolRight * rx + poolFwd * (u1 * u1 * 5.2f) + Vector3.up * ((1f - u1 * u1) * fallH);
                        GreenWorldMeshes.AddOrientedBeam(waterB, p0, p1, rw * 0.5f, 0.34f, Color.white, Color.white, poolFwd);
                    }
                }

                // Glowing aqua splash plume rings at the waterfall plunge point!
                Vector3 plungePt = fallOrigin + poolFwd * 5.1f + Vector3.up * 0.55f;
                for (int p = 0; p < 5; p++)
                {
                    float pa = (p / 5f) * Mathf.PI * 2f;
                    Vector3 sp = plungePt + poolRight * (Mathf.Cos(pa) * 3.2f) + poolFwd * (Mathf.Sin(pa) * 2.1f);
                    FoliageMeshes.AddDiamondPuff(splashB, sp, new Vector3(1.55f, 1.05f, 1.45f), Color.white, Color.white, Color.white);
                }

                BiomePlaceUtil.PlaceSceneryMesh("MineWaterfallSheet", waterRoot, waterB.ToMesh("MineWaterfallSheet"),
                    waterfallMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                BiomePlaceUtil.PlaceSceneryMesh("MineWaterfallSplash", crystalGlowRoots[0], splashB.ToMesh("MineWaterfallSplash"),
                    crystalGlowMats[0], Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                // Giant glowing crystal clusters ringing the waterfall pool rim (cyan, purple, amber)!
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

            // 2. Secondary glowing subterranean pools ringed by crystal spires!
            if (layout.GlowPools != null)
            {
                for (int p = 0; p < layout.GlowPools.Count; p++)
                {
                    var site = layout.GlowPools[p];
                    int gc = (p & 1) == 0 ? 0 : 1; // Alternate cyan & amethyst-purple pools!
                    Mesh pm = DunesBeachMeshes.BuildBasinWaterMesh(site, seed + 83 + p * 29);
                    BiomePlaceUtil.PlaceSceneryMesh("MineGlowPool_" + p, crystalGlowRoots[gc], pm,
                        crystalGlowMats[gc], Vector3.zero, Quaternion.identity, Vector3.one, false);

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
            int n = centers.Count;
            float half = def.Width * 0.5f;
            float railOff = half + 4.35f; // Runs neatly just outside Wall_L / Wall_R!

            var railB = new SceneryMeshBuilder();
            Color woodDark  = new Color(0.25f, 0.16f, 0.10f);
            Color woodLight = new Color(0.42f, 0.28f, 0.16f);
            Color steelDark = new Color(0.20f, 0.23f, 0.29f);
            Color steelTop  = new Color(0.48f, 0.52f, 0.60f);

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

                    // Twin narrow-gauge steel rails (0.96 m gauge).
                    GreenWorldMeshes.AddOrientedBeam(railB, p0 - rgt * 0.48f + Vector3.up * 0.11f, p1 - rgt * 0.48f + Vector3.up * 0.11f,
                        0.055f, 0.07f, steelDark, steelTop, Vector3.up);
                    GreenWorldMeshes.AddOrientedBeam(railB, p0 + rgt * 0.48f + Vector3.up * 0.11f, p1 + rgt * 0.48f + Vector3.up * 0.11f,
                        0.055f, 0.07f, steelDark, steelTop, Vector3.up);

                    // Wooden railway sleepers every ~1.25 m.
                    int ties = Mathf.Max(1, Mathf.RoundToInt(segLen / 1.25f));
                    for (int t = 0; t < ties; t++)
                    {
                        Vector3 tp = Vector3.Lerp(p0, p1, (t + 0.5f) / ties);
                        GreenWorldMeshes.AddOrientedBeam(railB, tp - rgt * 0.78f, tp + rgt * 0.78f,
                            0.11f, 0.06f, woodDark, woodLight, Vector3.up);
                    }

                    // Place loaded iron-strapped wooden mine carts squarely on the steel rails!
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
                BiomePlaceUtil.PlaceSceneryMesh("MineCartRails", detailRoot, railB.ToMesh("MineCartRails"),
                    sceneryMat, Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
        }

        static void BuildMineCavernAndScaffolding(Transform shadowRoot, Transform[] crystalGlowRoots, Transform glowAmberRoot,
                                                  TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                                  List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                                  Material sceneryMat, Material[] crystalGlowMats, Material glowAmberMat, int seed)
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

            // 2. Multi-tier timber mine scaffolding towers nestled beside cavern cliffs with hanging amber lanterns!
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

                // Suspend a glowing amber mine lantern on the front upper guardrail corner!
                Vector3 lanOff = rot * new Vector3(-2.1f, sv == 0 ? 6.9f : 10.1f, 1.55f);
                BiomePlaceUtil.PlaceSceneryMesh("ScafLanternBody", shadowRoot, lantern.Body, sceneryMat, wPos + lanOff, rot, Vector3.one, false);
                BiomePlaceUtil.PlaceSceneryMesh("ScafLanternGlow", glowAmberRoot, lantern.Glow, glowAmberMat, wPos + lanOff, rot, Vector3.one, false);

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
                                                 Transform[] crystalGlowRoots, Transform glowAmberRoot,
                                                 TrackDefinition def, TrackField field, FantasyWorldLayout.MineLayoutData layout,
                                                 List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                                 Material sceneryMat, Material[] crystalGlowMats, Material glowAmberMat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;
            var lantern = NeonMineMeshes.GetHangingLantern();

            // 1. Braced roadside timber pit-props with warm glowing hanging lanterns illuminating the track!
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

                // Hang a warm glowing amber lantern beneath the cantilevered arm or central portal lintel!
                Vector3 lanLocal = tv == 0 ? new Vector3(0f, 4.55f, 1.55f) : new Vector3(0f, 4.48f, 0f);
                Vector3 lanPos = wPos + rot * lanLocal;
                BiomePlaceUtil.PlaceSceneryMesh("PropLanternBody", shadowRoot, lantern.Body, sceneryMat, lanPos, rot, Vector3.one, false);
                BiomePlaceUtil.PlaceSceneryMesh("PropLanternGlow", glowAmberRoot, lantern.Glow, glowAmberMat, lanPos, rot, Vector3.one, false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 2.6f));
            }

            // 2. Hero & Mid-sized Glowing Crystal Clusters (cyan, purple, amber) of many sizes along road & infield!
            int crysStep = Mathf.Max(3, n / 48);
            for (int i = 1; i < n; i += crysStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int hIdx = i * 3 + (side > 0 ? 1 : 0);
                    if (SceneryNoise.Hash(hIdx, seed, 41) < 0.34f) continue;

                    int cv = BiomePlaceUtil.ModHash(seed + hIdx * 23, 4); // 0=giant, 1=med, 2=tall twin, 3=compact
                    int gc = BiomePlaceUtil.ModHash(seed + hIdx * 11, 3); // 0=cyan, 1=purple, 2=amber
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

                    var go = BiomePlaceUtil.PlaceSceneryMesh("Crystal", shadowRoot, cluster.Body,
                        sceneryMat, wPos, rot, Vector3.one * sc, castShadows: true);
                    float colH = cv == 0 ? 4.8f : (cv == 3 ? 1.7f : 3.6f);
                    BiomePlaceUtil.AddSimpleBoxCollider(go, new Vector3(0f, colH * 0.5f, 0f), new Vector3(fpR * 1.1f, colH, fpR * 1.1f));
                    BiomePlaceUtil.PlaceSceneryMesh("CrystalGlow", crystalGlowRoots[gc], cluster.Glow,
                        crystalGlowMats[gc], wPos, rot, Vector3.one * sc, false);
                    placed.Add(new BiomeFootprint(pos.x, pos.z, fpR));
                }
            }

            // 3. Dense 0-15 m cavern verge clutter: slate rocks, plain wooden crates, stacked timbers & tiny crystal accents!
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
                        // Tiny decorative glowing crystal shard accent (named CrystalAccent — NOT a MustBeSolid name!).
                        int gc = BiomePlaceUtil.ModHash(seed + i * 7 + side * 3, 3);
                        int sv = (i & 1);
                        float sc = Mathf.Lerp(0.75f, 1.25f, SceneryNoise.Hash(i, side, seed + 199));
                        BiomePlaceUtil.PlaceSceneryMesh("CrystalAccent", crystalGlowRoots[gc],
                            NeonMineMeshes.GetSmallCrystalShard(sv), crystalGlowMats[gc], wPos, rot, Vector3.one * sc, false);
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

        static void BuildMineBackground(Transform detailRoot, Transform[] crystalGlowRoots,
                                        TrackField field, FantasyWorldLayout.MineLayoutData layout, float half,
                                        Material sceneryMat, Material[] crystalGlowMats, int seed)
        {
            float minX = field.TrackMin.x - 210f;
            float maxX = field.TrackMax.x + 210f;
            float minZ = field.TrackMin.z - 210f;
            float maxZ = field.TrackMax.z + 210f;

            var rockBaker   = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            var cyanBaker   = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            var purpleBaker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            var amberBaker  = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, 4);
            BiomeSpatialChunkBaker[] cBakers = { cyanBaker, purpleBaker, amberBaker };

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

                    // Stratified cavern ridge mass + occasional huge distant glowing crystal cluster!
                    int rv = BiomePlaceUtil.ModHash(seed + cx * 17 + cz * 31, 4);
                    float sclXZ = Mathf.Lerp(1.25f, 2.25f, SceneryNoise.Hash(cx, cz, seed + 67));
                    float sclY  = Mathf.Lerp(1.10f, 2.15f, SceneryNoise.Hash(cx, cz, seed + 79));
                    rockBaker.Add(NeonMineMeshes.GetCavernWall(rv), new Vector3(px, gy - 1.2f, pz), rot,
                        new Vector3(sclXZ, sclY, sclXZ), normalUpBias: 0.14f);

                    if (SceneryNoise.Hash(cx, cz, seed + 97) > 0.42f)
                    {
                        int gc = BiomePlaceUtil.ModHash(seed + cx * 13 + cz * 29, 3);
                        var cl = NeonMineMeshes.GetCrystalCluster(gc == 0 ? 0 : 2);
                        float cSc = Mathf.Lerp(1.45f, 2.35f, SceneryNoise.Hash(cx, cz, seed + 113));
                        Vector3 cp = new Vector3(px + 6.5f, gy - 0.2f, pz - 4.5f);
                        cBakers[gc].Add(cl.Glow, cp, rot, Vector3.one * cSc, normalUpBias: 0f);
                    }
                }
            }

            rockBaker.Emit("MineBgCavern", detailRoot, sceneryMat, castShadows: false);
            cyanBaker.Emit("MineBgCyan", crystalGlowRoots[0], crystalGlowMats[0], castShadows: false);
            purpleBaker.Emit("MineBgPurple", crystalGlowRoots[1], crystalGlowMats[1], castShadows: false);
            amberBaker.Emit("MineBgAmber", crystalGlowRoots[2], crystalGlowMats[2], castShadows: false);
        }

        // =====================================================================================
        //  HELPER
        // =====================================================================================

        static Transform MakeChild(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
    }
}
