using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Stylized world decorators for CANDYCANYON (<see cref="TrackTheme.CandyCanyon"/>) and
    /// ROBOTFACTORY (<see cref="TrackTheme.RobotFactory"/> — shared across Car, Bike Neon Moto GP,
    /// and Tank Steel Yard!). Matches the approved quality bar: restyled visual-only walls (physics
    /// untouched), dense varied verge, clustered midground landmarks, 4x4 chunk-baked background
    /// layer, dramatic horizon ring, solid colliders on all PhysicsAudit names, static batching,
    /// one shared SceneryLit material (+ glossy Solid chocolate / oil puddles + Glow beacons).
    /// Never touches <see cref="UnityEngine.Random"/>. Classic tier is untouched.
    /// </summary>
    public static class CandyFactoryDecorator
    {
        // =====================================================================================
        //  1. CANDYCANYON — Cake Cliffs, Candy-Cane Posts/Arches, Lollipops, Gumdrops, Chocolate
        // =====================================================================================

        public static void DecorateCandyCanyon(Transform root, TrackDefinition def,
                                               List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = FantasyWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentCandy.ChocoPools != null)
                ? TrackTerrain.CurrentCandy
                : FantasyWorldLayout.ComputeCandyLayout(field, centers, rights, seed);

            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            // Glossy rich milk-chocolate rivers & pools (high smoothness!).
            Material chocoMat   = MatFactory.Solid(new Color(0.27f, 0.12f, 0.055f), smoothness: 0.92f, metallic: 0.06f);

            var shadowRoot = new GameObject("Candy_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Candy_Detail").transform;
            detailRoot.SetParent(root, false);
            var chocoRoot  = new GameObject("Candy_Chocolate").transform;
            chocoRoot.SetParent(root, false);

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled visual-only walls: alternating crispy wafer biscuit blocks & candy-stripe rails!
            BuildCandyWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Glossy chocolate rivers with arched crispy wafer bridges & glossy chocolate pools!
            BuildCandyChocolateAndBridges(shadowRoot, detailRoot, chocoRoot, field, layout, placed, sceneryMat, chocoMat, seed + 101);

            // 3. Overhead striped candy-cane arches spanning select straights (colliders ONLY on grounded stems!).
            BuildCandyCaneArches(shadowRoot, def, field, centers, rights, placed, sceneryMat, seed + 157);

            // 4. Layered cake cliffs (sponge, cream, jam, ganache + frosting drips) across canyon rim & infield!
            BuildCakeCliffs(shadowRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 211);

            // 5. Giant swirl-disc lollipop tree groves, clustered gumdrop hills & chocolate-chip cookie rocks!
            BuildCandyMidground(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 307);

            // 6. Dense 0-15 m confectionery verge: candy-cane posts, bonbons, frosting dollops, cookie pebbles!
            BuildCandyVerge(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 409);

            // 6b. Real-mesh colourful candy sprinkle capsule clusters in patches near the road & on frosting hills!
            BuildCandySprinklePatches(detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 463);

            // 7. 4x4 chunk-baked outer confectionery layer (canyon wall ranges, gumdrop hills, lollipop groves).
            BuildCandyBackground(detailRoot, field, layout, half, sceneryMat, seed + 521);

            // 8. Cotton-candy cloud horizon ring.
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(chocoRoot.gameObject);
        }

        static void BuildCandyWalls(Transform root, Transform parent, TrackDefinition def,
                                    List<Vector3> centers, List<Vector3> rights, Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            float wallH = Mathf.Clamp(def.WallHeight, 1.0f, 1.85f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            var b = new SceneryMeshBuilder();
            Color waferDark  = new Color(0.70f, 0.46f, 0.22f);
            Color waferMid   = new Color(0.90f, 0.69f, 0.36f);
            Color waferTop   = new Color(0.97f, 0.82f, 0.52f);
            Color chocStripe = new Color(0.30f, 0.14f, 0.07f);
            Color icingWhite = new Color(0.98f, 0.96f, 0.92f);
            Color candyRed   = new Color(0.95f, 0.20f, 0.36f);
            Color candyMint  = new Color(0.18f, 0.80f, 0.64f);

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

                    // Alternate smoothly every ~24 waypoints between crisp wafer biscuit blocks & candy-stripe rails!
                    bool waferZone = (((i + side * 12) / 24) & 1) == 0;
                    Vector3 basePos = mid + outDir * 0.40f;

                    if (waferZone)
                    {
                        // Layered crispy wafer biscuit block: lower wafer + chocolate cream stripe + upper wafer + white frosting cap!
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y - 0.22f, basePos.z), fwd,
                            0.36f, wallH * 0.55f + 0.22f, segLen * 0.51f, 0.96f, waferMid, waferTop, waferDark);
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y + wallH * 0.53f, basePos.z), fwd,
                            0.35f, wallH * 0.18f, segLen * 0.51f, 1.00f, chocStripe, chocStripe, chocStripe);
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y + wallH * 0.70f, basePos.z), fwd,
                            0.37f, wallH * 0.34f, segLen * 0.51f, 0.92f, waferTop, icingWhite, waferMid);
                    }
                    else
                    {
                        // Low biscuit curb + twin diagonal-striped peppermint/mint candy rails on striped posts!
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y - 0.20f, basePos.z), fwd,
                            0.28f, 0.36f, segLen * 0.51f, 0.90f, waferMid, icingWhite, waferDark);

                        Color stripeCol = (((i / 24) + side) & 1) == 0 ? candyRed : candyMint;
                        Color railCol = (i & 1) == 0 ? stripeCol : icingWhite;
                        Vector3 railA0 = p0 + outDir * 0.40f + Vector3.up * (wallH * 0.52f);
                        Vector3 railA1 = p1 + outDir * 0.40f + Vector3.up * (wallH * 0.52f);
                        Vector3 railB0 = p0 + outDir * 0.40f + Vector3.up * (wallH * 0.92f);
                        Vector3 railB1 = p1 + outDir * 0.40f + Vector3.up * (wallH * 0.92f);
                        GreenWorldMeshes.AddOrientedBeam(b, railA0, railA1, 0.11f, 0.11f, Palette.Darker(railCol, 0.18f), railCol, Vector3.up);
                        GreenWorldMeshes.AddOrientedBeam(b, railB0, railB1, 0.12f, 0.12f, Palette.Darker(railCol, 0.18f), railCol, Vector3.up);

                        if ((i & 1) == 0)
                        {
                            Vector3 postBase = p0 + outDir * 0.40f;
                            FoliageMeshes.AddCylinder(b, postBase - Vector3.up * 0.20f, postBase + Vector3.up * (wallH + 0.18f),
                                0.14f, 0.13f, 6, stripeCol, icingWhite, true, false);
                            FoliageMeshes.AddDiamondPuff(b, postBase + Vector3.up * (wallH + 0.28f),
                                new Vector3(0.20f, 0.20f, 0.20f), stripeCol, Palette.Darker(stripeCol, 0.25f), icingWhite);
                        }
                    }
                }
            }

            // Visual-only wall name ("CandyCanyonWall" is NOT in PhysicsAudit.MustBeSolid; Wall_L/Wall_R keep colliders).
            BiomePlaceUtil.PlaceSceneryMesh("CandyCanyonWall", parent, b.ToMesh("CandyCanyonWall"), mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        static void BuildCandyChocolateAndBridges(Transform shadowRoot, Transform detailRoot, Transform chocoRoot,
                                                  TrackField field, FantasyWorldLayout.CandyLayoutData layout,
                                                  List<BiomeFootprint> placed, Material sceneryMat, Material chocoMat, int seed)
        {
            // 1. Both winding glossy milk-chocolate rivers + arched crispy wafer bridges!
            BiomeWorldLayout.LavaRiverPath[] rivers = { layout.MainChocoRiver, layout.SecondChocoRiver };
            for (int rIdx = 0; rIdx < rivers.Length; rIdx++)
            {
                var river = rivers[rIdx];
                if (river.Points == null || river.Points.Length < 2) continue;

                Mesh riverMesh = GlacierVolcanoMeshes.BuildLavaRiverMesh(river);
                BiomePlaceUtil.PlaceSceneryMesh("ChocoRiver_" + rIdx, chocoRoot, riverMesh, chocoMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                // Wafer bridge spanning cleanly across the chocolate river!
                int brIdx = river.BridgePointIndex;
                if (brIdx >= 1 && brIdx < river.Points.Length - 1)
                {
                    Vector3 brCenter = river.Points[brIdx];
                    Vector3 tang = river.Points[brIdx + 1] - river.Points[brIdx - 1];
                    tang.y = 0f;
                    if (tang.sqrMagnitude < 0.01f) tang = Vector3.forward;
                    tang.Normalize();
                    Vector3 across = Vector3.Cross(Vector3.up, tang).normalized;

                    Vector3 endA = brCenter - across * (CandyFactoryMeshes.WaferBridgeSpan * 0.5f);
                    Vector3 endB = brCenter + across * (CandyFactoryMeshes.WaferBridgeSpan * 0.5f);
                    if (field.IsClearOfRoad(endA, field.HalfWidth + 5.0f) && field.IsClearOfRoad(endB, field.HalfWidth + 5.0f))
                    {
                        float bankY = Mathf.Max(brCenter.y - 0.15f,
                            Mathf.Min(TrackTerrain.SampleHeight(endA.x, endA.z), TrackTerrain.SampleHeight(endB.x, endB.z)));
                        Vector3 brPos = new Vector3(brCenter.x, bankY - 1.10f, brCenter.z);
                        Quaternion brRot = Quaternion.LookRotation(across, Vector3.up);

                        var bridge = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                            CandyFactoryMeshes.WaferBridge(), sceneryMat, brPos, brRot, Vector3.one, castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(bridge, new Vector3(0f, 0.5f, -7.8f), new Vector3(4.6f, 3.8f, 2.6f));
                        BiomePlaceUtil.AddSimpleBoxCollider(bridge, new Vector3(0f, 0.5f,  7.8f), new Vector3(4.6f, 3.8f, 2.6f));
                        placed.Add(new BiomeFootprint(endA.x, endA.z, 5.5f));
                        placed.Add(new BiomeFootprint(endB.x, endB.z, 5.5f));
                    }
                }
            }

            // 2. Glossy chocolate pools with caramel/cream swirl rims & framing lollipop/cookie accents!
            if (layout.ChocoPools != null)
            {
                for (int pIdx = 0; pIdx < layout.ChocoPools.Count; pIdx++)
                {
                    var pool = layout.ChocoPools[pIdx];
                    int pSeed = seed + 503 + pIdx * 43;

                    Mesh poolDisc = DunesBeachMeshes.BuildBasinWaterMesh(pool, pSeed);
                    BiomePlaceUtil.PlaceSceneryMesh("ChocoPool_" + pIdx, chocoRoot, poolDisc, chocoMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                    Mesh swirlRim = CandyFactoryMeshes.BuildChocoPoolSwirlRim(pool, pSeed);
                    BiomePlaceUtil.PlaceSceneryMesh("ChocoPoolRim_" + pIdx, detailRoot, swirlRim, sceneryMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                    // Cluster cookie rocks & candy canes along the caramel shore of each chocolate pool.
                    const int rimProps = 6;
                    for (int r = 0; r < rimProps; r++)
                    {
                        float a = (r / (float)rimProps) * (Mathf.PI * 2f) + SceneryNoise.Hash(r, pSeed, 7) * 0.4f;
                        Vector3 pos = BiomeWorldLayout.BasinWorldPoint(pool,
                            Mathf.Cos(a) * pool.RadiusX * 1.18f, Mathf.Sin(a) * pool.RadiusZ * 1.18f, 0f);
                        if (!field.IsClearOfRoad(pos, field.HalfWidth + 6.5f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                        if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.8f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.10f;
                        float yaw = SceneryNoise.Hash(r, pSeed, 13) * 360f;
                        if ((r & 1) == 0)
                        {
                            var ck = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                                CandyFactoryMeshes.CookieRock((pIdx + r) % 3), sceneryMat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * (0.85f + 0.45f * SceneryNoise.Hash(r, pSeed, 19)), true);
                            BiomePlaceUtil.AddSimpleBoxCollider(ck, new Vector3(0f, 0.8f, 0f), new Vector3(3.2f, 1.6f, 3.0f));
                            placed.Add(new BiomeFootprint(pos.x, pos.z, 2.8f));
                        }
                        else
                        {
                            var lol = BiomePlaceUtil.PlaceSceneryMesh("Stick", shadowRoot,
                                CandyFactoryMeshes.LollipopTree((pIdx + r) % 4), sceneryMat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * (0.88f + 0.35f * SceneryNoise.Hash(r, pSeed, 23)), true);
                            BiomePlaceUtil.AddSimpleCapsuleCollider(lol, new Vector3(0f, 3.0f, 0f), 0.38f, 6.0f);
                            placed.Add(new BiomeFootprint(pos.x, pos.z, 2.2f));
                        }
                    }
                }
            }
        }

        static void BuildCandyCaneArches(Transform shadowRoot, TrackDefinition def, TrackField field,
                                         List<Vector3> centers, List<Vector3> rights,
                                         List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;
            // Place 4 festive candy-cane arches ahead of chase views (never start zone or camera waypoints 12/60/110!).
            int[] archWps = { 26 % n, 76 % n, 128 % n, (n * 72) / 100 };

            for (int k = 0; k < archWps.Length; k++)
            {
                int wp = archWps[k];
                if (wp < 18 || wp > n - 24) continue;
                Vector3 c = centers[wp];
                Vector3 r = rights[wp];
                Vector3 fwd = Vector3.Cross(r, Vector3.up).normalized;

                float footOff = half + 3.85f;
                Vector3 leftFoot = c - r * footOff;
                Vector3 rightFoot = c + r * footOff;
                if (!field.IsClearOfRoad(leftFoot, half + 2.4f) || !field.IsClearOfRoad(rightFoot, half + 2.4f))
                    continue;

                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                Mesh archMesh = CandyFactoryMeshes.BuildCandyCaneArchMesh(half, k);
                var archGo = BiomePlaceUtil.PlaceSceneryMesh("CandyCane", shadowRoot, archMesh, mat,
                    c, rot, Vector3.one, castShadows: true);

                // Solid colliders ONLY on the two grounded side stems strictly outside Wall_L & Wall_R!
                BiomePlaceUtil.AddSimpleBoxCollider(archGo, new Vector3(-footOff, 3.2f, 0f), new Vector3(1.8f, 6.4f, 1.8f));
                BiomePlaceUtil.AddSimpleBoxCollider(archGo, new Vector3( footOff, 3.2f, 0f), new Vector3(1.8f, 6.4f, 1.8f));
                placed.Add(new BiomeFootprint(leftFoot.x, leftFoot.z, 2.8f));
                placed.Add(new BiomeFootprint(rightFoot.x, rightFoot.z, 2.8f));
            }
        }

        static void BuildCakeCliffs(Transform shadowRoot, TrackDefinition def, TrackField field,
                                    FantasyWorldLayout.CandyLayoutData layout,
                                    List<Vector3> centers, List<Vector3> rights,
                                    List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // Group layered cake cliffs into 8 sweeping canyon wall formations (3-4 joined bluffs each)
            // rising naturally out of the frosting ground along outer curves and dramatic stretches!
            int wallGroups = 8;
            for (int g = 0; g < wallGroups; g++)
            {
                int centerWp = ((g * n) / wallGroups + 7) % n;
                int side = (g & 1) == 0 ? 1 : -1;
                float baseOff = half + 25.5f + SceneryNoise.Hash(g, seed, 5) * 18.0f;
                int segCount = 3 + (g & 1);

                var segWps = new int[segCount];
                int midSlot = segCount / 2;
                segWps[midSlot] = centerWp;

                // Walk forward along the track by ~14.5 m per bluff so adjacent cliff bases join cleanly.
                int curWp = centerWp;
                for (int s = midSlot + 1; s < segCount; s++)
                {
                    Vector3 prevPt = centers[curWp];
                    for (int step = 0; step < 18; step++)
                    {
                        curWp = (curWp + 1) % n;
                        Vector3 dStep = centers[curWp] - prevPt;
                        dStep.y = 0f;
                        if (dStep.magnitude >= 14.5f) break;
                    }
                    segWps[s] = curWp;
                }

                // Walk backward along the track for the leading bluffs of this canyon wall.
                curWp = centerWp;
                for (int s = midSlot - 1; s >= 0; s--)
                {
                    Vector3 prevPt = centers[curWp];
                    for (int step = 0; step < 18; step++)
                    {
                        curWp = (curWp - 1 + n) % n;
                        Vector3 dStep = centers[curWp] - prevPt;
                        dStep.y = 0f;
                        if (dStep.magnitude >= 14.5f) break;
                    }
                    segWps[s] = curWp;
                }

                var wallBluffs = new List<Vector3>(segCount);
                var wallFootprints = new List<BiomeFootprint>(segCount);

                for (int s = 0; s < segCount; s++)
                {
                    int segWp = segWps[s];
                    float segOff = baseOff + (SceneryNoise.Hash(g * 19 + s, seed, 11) - 0.5f) * 3.8f;
                    Vector3 pos = centers[segWp] + rights[segWp] * (side * segOff);

                    if (!field.IsClearOfRoad(pos, half + 17.5f) || !field.IsClearOfShortcut(pos, 15.5f)) continue;
                    if (FantasyWorldLayout.IsInsideCandyChocolate(layout, pos.x, pos.z, 9.0f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 10.5f)) continue;

                    bool tooCloseToSibling = false;
                    for (int wb = 0; wb < wallBluffs.Count; wb++)
                    {
                        Vector3 diff = pos - wallBluffs[wb];
                        diff.y = 0f;
                        if (diff.magnitude < 10.5f) { tooCloseToSibling = true; break; }
                    }
                    if (tooCloseToSibling) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.25f;
                    Vector3 faceDir = -rights[segWp] * side;
                    faceDir.y = 0f;
                    if (faceDir.sqrMagnitude < 0.001f) faceDir = Vector3.forward;
                    faceDir.Normalize();
                    float jitterYaw = (SceneryNoise.Hash(g * 19 + s, seed, 13) - 0.5f) * 18f;
                    Quaternion rot = Quaternion.LookRotation(faceDir, Vector3.up) * Quaternion.Euler(0f, jitterYaw, 0f);

                    float edgeNorm = Mathf.Abs(s - (segCount - 1) * 0.5f) / Mathf.Max(1f, segCount * 0.5f);
                    float sc = Mathf.Lerp(1.24f, 0.90f, edgeNorm) * (0.94f + 0.16f * SceneryNoise.Hash(g * 19 + s, seed, 19));
                    int flavorVar = (g + (s / 2)) % 4;

                    var cliff = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                        CandyFactoryMeshes.LayeredCakeCliff(flavorVar), mat, pos, rot, Vector3.one * sc, castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(cliff, new Vector3(0f, 5.4f, 0f), new Vector3(16.5f, 10.8f, 9.6f));

                    wallBluffs.Add(pos);
                    wallFootprints.Add(new BiomeFootprint(pos.x, pos.z, 9.2f * sc));
                }

                for (int wf = 0; wf < wallFootprints.Count; wf++)
                    placed.Add(wallFootprints[wf]);
            }
        }

        static void BuildCandyMidground(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                        TrackField field, FantasyWorldLayout.CandyLayoutData layout,
                                        List<Vector3> centers, List<Vector3> rights,
                                        List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Clustered Giant Lollipop Groves (4-6 varied-color swirl lollipops per grove) along roadside & infield!
            int groveSlots = 22;
            for (int g = 0; g < groveSlots; g++)
            {
                int wp = ((g * n) / groveSlots + 4) % n;
                int side = (g & 1) == 0 ? 1 : -1;
                float off = half + 12.5f + SceneryNoise.Hash(g, seed, 5) * 34f;
                Vector3 anchor = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(anchor, half + 8.5f) || !field.IsClearOfShortcut(anchor, 8.5f)) continue;
                if (FantasyWorldLayout.IsInsideCandyChocolate(layout, anchor.x, anchor.z, 5.5f)) continue;

                PlaceLollipopGrove(shadowRoot, field, layout, placed, mat, anchor, count: 4 + (g % 3), spread: 8.5f, half, seed + g * 83);
            }

            // 2. Colorful Gumdrop Hill Clusters (22 clusters across roadsides & infield!)
            int gumSlots = 24;
            for (int k = 0; k < gumSlots; k++)
            {
                int wp = ((k * n) / gumSlots + 10) % n;
                int side = (k % 3 == 0) ? -1 : 1;
                float off = half + 13.5f + SceneryNoise.Hash(k, seed, 29) * 34f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 9.5f) || !field.IsClearOfShortcut(pos, 9.5f)) continue;
                if (FantasyWorldLayout.IsInsideCandyChocolate(layout, pos.x, pos.z, 5.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 5.6f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.18f;
                float yaw = SceneryNoise.Hash(k, seed, 37) * 360f;
                float sc = 0.88f + 0.62f * SceneryNoise.Hash(k, seed, 43);

                var gum = BiomePlaceUtil.PlaceSceneryMesh("GumDrop", shadowRoot,
                    CandyFactoryMeshes.GumdropHill(k % 4), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(gum, new Vector3(0f, 1.8f, 0f), new Vector3(5.8f, 3.6f, 5.2f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 4.4f * sc));
            }

            // 3. Chocolate-Chip & Sandwich Cookie Rock Outcrops (20 clusters!)
            int cookieSlots = 20;
            for (int k = 0; k < cookieSlots; k++)
            {
                int wp = ((k * n) / cookieSlots + 13) % n;
                int side = (k & 1) == 0 ? -1 : 1;
                float off = half + 9.5f + SceneryNoise.Hash(k, seed, 53) * 26f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 7.0f) || !field.IsClearOfShortcut(pos, 7.5f)) continue;
                if (FantasyWorldLayout.IsInsideCandyChocolate(layout, pos.x, pos.z, 4.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 4.0f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.12f;
                float yaw = SceneryNoise.Hash(k, seed, 59) * 360f;
                float sc = 0.85f + 0.58f * SceneryNoise.Hash(k, seed, 67);

                var cookie = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    CandyFactoryMeshes.CookieRock(k % 3), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(cookie, new Vector3(0f, 0.9f, 0f), new Vector3(3.4f, 1.8f, 3.2f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.2f * sc));
            }

            // 4. Infield Confectionery Park Grid (cake cliffs, gumdrop hills & lollipop groves) so aerial View 4 is vibrant!
            const int fCols = 5;
            const int fRows = 4;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.84f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.84f;
            float startX = field.TrackMid.x - spanX * 0.5f;
            float startZ = field.TrackMid.z - spanZ * 0.5f;

            for (int ix = 0; ix < fCols; ix++)
            {
                for (int iz = 0; iz < fRows; iz++)
                {
                    int cell = ix * fRows + iz;
                    float ux = (ix + 0.22f + 0.56f * SceneryNoise.Hash(cell, seed, 79)) / fCols;
                    float uz = (iz + 0.22f + 0.56f * SceneryNoise.Hash(cell, seed, 83)) / fRows;
                    Vector3 pos = new Vector3(startX + ux * spanX, 0f, startZ + uz * spanZ);

                    if (!field.IsClearOfRoad(pos, half + 12.5f) || !field.IsClearOfShortcut(pos, 11.5f)) continue;
                    if (FantasyWorldLayout.IsInsideCandyChocolate(layout, pos.x, pos.z, 7.5f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.8f)) continue;

                    int kind = cell % 3;
                    if (kind == 0)
                    {
                        // Group infield cake cliffs into a joined 2-bluff mini canyon ridge (never a lone isolated box!).
                        float ridgeYaw = SceneryNoise.Hash(cell, seed, 97) * 180f;
                        Quaternion ridgeRot = Quaternion.Euler(0f, ridgeYaw, 0f);
                        Vector3 ridgeAxis = ridgeRot * Vector3.right;
                        Vector3 pA = pos - ridgeAxis * 6.8f;
                        Vector3 pB = pos + ridgeAxis * 6.8f;

                        bool pairClear = field.IsClearOfRoad(pA, half + 16.5f) && field.IsClearOfShortcut(pA, 15.0f)
                            && field.IsClearOfRoad(pB, half + 16.5f) && field.IsClearOfShortcut(pB, 15.0f)
                            && !FantasyWorldLayout.IsInsideCandyChocolate(layout, pA.x, pA.z, 8.5f)
                            && !FantasyWorldLayout.IsInsideCandyChocolate(layout, pB.x, pB.z, 8.5f)
                            && BiomePlaceUtil.HasSpace(placed, pA.x, pA.z, 9.5f)
                            && BiomePlaceUtil.HasSpace(placed, pB.x, pB.z, 9.5f);

                        if (pairClear)
                        {
                            pA.y = TrackTerrain.SampleHeight(pA.x, pA.z) - 0.25f;
                            pB.y = TrackTerrain.SampleHeight(pB.x, pB.z) - 0.25f;
                            float scA = 0.92f + 0.30f * SceneryNoise.Hash(cell, seed, 89);
                            float scB = 0.78f + 0.28f * SceneryNoise.Hash(cell, seed, 93);

                            var cliffA = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                                CandyFactoryMeshes.LayeredCakeCliff(cell % 4), mat, pA, ridgeRot, Vector3.one * scA, true);
                            BiomePlaceUtil.AddSimpleBoxCollider(cliffA, new Vector3(0f, 5.4f, 0f), new Vector3(16.5f, 10.8f, 9.6f));

                            var cliffB = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                                CandyFactoryMeshes.LayeredCakeCliff((cell + 1) % 4), mat, pB,
                                ridgeRot * Quaternion.Euler(0f, 12f, 0f), Vector3.one * scB, true);
                            BiomePlaceUtil.AddSimpleBoxCollider(cliffB, new Vector3(0f, 5.4f, 0f), new Vector3(16.5f, 10.8f, 9.6f));

                            placed.Add(new BiomeFootprint(pA.x, pA.z, 8.8f * scA));
                            placed.Add(new BiomeFootprint(pB.x, pB.z, 8.4f * scB));
                        }
                        else
                        {
                            pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.16f;
                            float scFallback = 1.15f + 0.45f * SceneryNoise.Hash(cell, seed, 101);
                            var gumFb = BiomePlaceUtil.PlaceSceneryMesh("GumDrop", shadowRoot,
                                CandyFactoryMeshes.GumdropHill(cell % 4), mat, pos,
                                Quaternion.Euler(0f, SceneryNoise.Hash(cell, seed, 107) * 360f, 0f), Vector3.one * scFallback, true);
                            BiomePlaceUtil.AddSimpleBoxCollider(gumFb, new Vector3(0f, 1.8f, 0f), new Vector3(5.8f, 3.6f, 5.2f));
                            placed.Add(new BiomeFootprint(pos.x, pos.z, 4.8f * scFallback));
                        }
                    }
                    else if (kind == 1)
                    {
                        PlaceLollipopGrove(shadowRoot, field, layout, placed, mat, pos, count: 5, spread: 9.5f, half, seed + 1700 + cell * 53);
                    }
                    else
                    {
                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.16f;
                        float sc = 1.15f + 0.55f * SceneryNoise.Hash(cell, seed, 101);
                        var gum = BiomePlaceUtil.PlaceSceneryMesh("GumDrop", shadowRoot,
                            CandyFactoryMeshes.GumdropHill(cell % 4), mat, pos,
                            Quaternion.Euler(0f, SceneryNoise.Hash(cell, seed, 107) * 360f, 0f), Vector3.one * sc, true);
                        BiomePlaceUtil.AddSimpleBoxCollider(gum, new Vector3(0f, 1.8f, 0f), new Vector3(5.8f, 3.6f, 5.2f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 4.8f * sc));
                    }
                }
            }
        }

        static void PlaceLollipopGrove(Transform shadowRoot, TrackField field, FantasyWorldLayout.CandyLayoutData layout,
                                       List<BiomeFootprint> placed, Material mat, Vector3 center,
                                       int count, float spread, float half, int seed)
        {
            for (int t = 0; t < count; t++)
            {
                float a = (t / (float)Mathf.Max(1, count)) * (Mathf.PI * 2f) + SceneryNoise.Hash(t, seed, 11) * 0.7f;
                float r = t == 0 ? 0.5f : (2.6f + (spread - 2.6f) * SceneryNoise.Hash(t, seed, 17));
                Vector3 pos = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);

                if (!field.IsClearOfRoad(pos, half + 6.0f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (FantasyWorldLayout.IsInsideCandyChocolate(layout, pos.x, pos.z, 3.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.4f)) continue;
                if (!LightWorldHelper.KeepTreeOnLight()) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.14f;
                float yaw = SceneryNoise.Hash(t, seed, 23) * 360f;
                float sc = 0.82f + 0.54f * SceneryNoise.Hash(t, seed, 29);

                var tree = BiomePlaceUtil.PlaceSceneryMesh("Stick", shadowRoot,
                    CandyFactoryMeshes.LollipopTree((seed + t) % 4), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(tree, new Vector3(0f, 3.2f, 0f), 0.36f, 6.4f);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 2.2f));
            }
        }

        static void BuildCandyVerge(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                    TrackField field, FantasyWorldLayout.CandyLayoutData layout,
                                    List<Vector3> centers, List<Vector3> rights,
                                    List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Rhythmic striped candy-cane posts lining corners & scenic stretches right outside the walls!
            for (int i = 0; i < n; i += 6)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (SceneryNoise.Hash(i, seed + side * 37, 5) < 0.35f) continue;
                    Vector3 pos = centers[i] + rights[i] * (side * (half + 3.85f));
                    if (!field.IsClearOfRoad(pos, half + 2.8f) || !field.IsClearOfShortcut(pos, 4.5f)) continue;
                    if (FantasyWorldLayout.IsInsideCandyChocolate(layout, pos.x, pos.z, 2.0f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.0f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                    // Curve candy-cane hook playfully inward toward the road!
                    Vector3 toRoad = centers[i] - pos;
                    toRoad.y = 0f;
                    float yaw = Mathf.Atan2(toRoad.z, toRoad.x) * -Mathf.Rad2Deg;
                    float sc = 0.88f + 0.32f * SceneryNoise.Hash(i, seed + side * 19, 13);

                    var cane = BiomePlaceUtil.PlaceSceneryMesh("CandyCane", shadowRoot,
                        CandyFactoryMeshes.CandyCanePost((i + (side > 0 ? 1 : 0)) % 3), mat, pos,
                        Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                    BiomePlaceUtil.AddSimpleCapsuleCollider(cane, new Vector3(0f, 1.8f, 0f), 0.32f, 3.6f);
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 1.6f));
                }
            }

            // 2. Dense 0-15 m decorative verge: wrapped bonbons, whipped-cream dollops, mini gumdrops, peppermint tufts!
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int items = 2 + BiomePlaceUtil.ModHash(i * 19 + side + seed, 2);
                    for (int m = 0; m < items; m++)
                    {
                        float off = half + 3.0f + SceneryNoise.Hash(i * 11 + m, seed + side * 43, 5) * 11.8f;
                        float along = (SceneryNoise.Hash(i * 11 + m, seed + side * 43, 11) - 0.5f) * 4.2f;
                        Vector3 fwd = centers[(i + 1) % n] - centers[i];
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

                        Vector3 pos = centers[i] + rights[i] * (side * off) + fwd * along;
                        if (!field.IsClearOfRoad(pos, half + 2.5f) || !field.IsClearOfShortcut(pos, 3.8f)) continue;
                        if (FantasyWorldLayout.IsInsideCandyChocolate(layout, pos.x, pos.z, 1.5f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.06f;
                        float yaw = SceneryNoise.Hash(i * 11 + m, seed + side * 43, 17) * 360f;
                        int pick = BiomePlaceUtil.ModHash(i * 29 + m * 13 + side * 7 + seed, 4);
                        float sc = 0.85f + 0.58f * SceneryNoise.Hash(i * 11 + m, seed, 23);

                        BiomePlaceUtil.PlaceSceneryMesh("CandyVergeDetail", detailRoot,
                            CandyFactoryMeshes.CandyVergeProp(pick), mat, pos,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                    }
                }
            }
        }

        static void BuildCandySprinklePatches(Transform detailRoot, TrackDefinition def, TrackField field,
                                              FantasyWorldLayout.CandyLayoutData layout,
                                              List<Vector3> centers, List<Vector3> rights,
                                              List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            Color[] sprinkleCols =
            {
                new Color(0.94f, 0.22f, 0.37f), // cherry red
                new Color(0.15f, 0.75f, 0.91f), // sky cyan
                new Color(0.98f, 0.83f, 0.16f), // lemon yellow
                new Color(0.22f, 0.81f, 0.42f), // lime green
                new Color(0.98f, 0.51f, 0.14f), // tangerine orange
                new Color(0.64f, 0.36f, 0.88f)  // berry violet
            };

            // 2x2 spatial chunks inside detailRoot so capsules stay batched and well within 16-bit mesh limits.
            var chunks = new SceneryMeshBuilder[4];
            var chunkCounts = new int[4];
            for (int cIdx = 0; cIdx < 4; cIdx++)
                chunks[cIdx] = new SceneryMeshBuilder();

            // 1. Selective clusters near the road (distinct sprinkle spills along verges, NOT everywhere!).
            int roadSlots = 24;
            for (int p = 0; p < roadSlots; p++)
            {
                if (SceneryNoise.Hash(p, seed, 3) < 0.22f) continue;
                int wp = ((p * n) / roadSlots + 5) % n;
                int side = (p & 1) == 0 ? 1 : -1;
                float off = half + 4.8f + SceneryNoise.Hash(p, seed, 7) * 7.2f;
                Vector3 anchor = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(anchor, half + 3.6f) || !field.IsClearOfShortcut(anchor, 4.5f)) continue;
                if (FantasyWorldLayout.IsInsideCandyChocolate(layout, anchor.x, anchor.z, 3.2f)) continue;

                float pRadius = 2.8f + 1.1f * SceneryNoise.Hash(p, seed, 11);
                int capCount = 10 + (p % 4);
                AddSprinkleCluster(chunks, chunkCounts, field.TrackMid, field, layout, placed, half,
                    anchor, pRadius, capCount, sprinkleCols, seed + 101 + p * 53);
            }

            // 2. Selective clusters perched on raised frosting hills (off-road slopes & hilltops!).
            var hillCenters = new List<Vector3>(20);
            int hillCandidates = 44;
            for (int hIdx = 0; hIdx < hillCandidates && hillCenters.Count < 18; hIdx++)
            {
                int wp = ((hIdx * n) / hillCandidates + 3) % n;
                int side = (hIdx % 3 == 0) ? -1 : 1;
                float off = half + 20.0f + SceneryNoise.Hash(hIdx, seed, 19) * 48.0f;
                Vector3 cand = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(cand, half + 15.0f) || !field.IsClearOfShortcut(cand, 12.0f)) continue;
                if (FantasyWorldLayout.IsInsideCandyChocolate(layout, cand.x, cand.z, 5.0f)) continue;

                float qDist, qBaseY;
                int qWp;
                field.QueryTrack(cand.x, cand.z, out qDist, out qBaseY, out qWp);
                float hillRise = TrackTerrain.SampleHeight(cand.x, cand.z) - (qBaseY - 0.10f);
                if (hillRise < 1.5f) continue;

                bool tooCloseHill = false;
                for (int hc = 0; hc < hillCenters.Count; hc++)
                {
                    Vector3 dh = cand - hillCenters[hc];
                    dh.y = 0f;
                    if (dh.magnitude < 22f) { tooCloseHill = true; break; }
                }
                if (tooCloseHill) continue;

                hillCenters.Add(cand);
                float hRadius = 3.5f + 1.4f * SceneryNoise.Hash(hIdx, seed, 29);
                int hCount = 11 + (hIdx % 5);
                AddSprinkleCluster(chunks, chunkCounts, field.TrackMid, field, layout, placed, half,
                    cand, hRadius, hCount, sprinkleCols, seed + 907 + hIdx * 67);
            }

            for (int cIdx = 0; cIdx < 4; cIdx++)
            {
                if (chunkCounts[cIdx] == 0) continue;
                BiomePlaceUtil.PlaceSceneryMesh("CandySprinkles_" + cIdx, detailRoot,
                    chunks[cIdx].ToMesh("CandySprinkles_" + cIdx), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
        }

        static void AddSprinkleCluster(SceneryMeshBuilder[] chunks, int[] chunkCounts, Vector3 trackMid,
                                       TrackField field, FantasyWorldLayout.CandyLayoutData layout,
                                       List<BiomeFootprint> placed, float half, Vector3 center,
                                       float patchRadius, int count, Color[] palette, int pSeed)
        {
            for (int k = 0; k < count; k++)
            {
                float ang = SceneryNoise.Hash(k, pSeed, 5) * (Mathf.PI * 2f);
                float rad = Mathf.Sqrt(SceneryNoise.Hash(k, pSeed, 11)) * patchRadius;
                Vector3 sp = new Vector3(center.x + Mathf.Cos(ang) * rad, 0f, center.z + Mathf.Sin(ang) * rad);

                if (!field.IsClearOfRoad(sp, half + 2.8f) || !field.IsClearOfShortcut(sp, 3.8f)) continue;
                if (FantasyWorldLayout.IsInsideCandyChocolate(layout, sp.x, sp.z, 2.2f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, sp.x, sp.z, 0.9f)) continue;

                float hC = TrackTerrain.SampleHeight(sp.x, sp.z);
                float hR = TrackTerrain.SampleHeight(sp.x + 0.65f, sp.z);
                float hL = TrackTerrain.SampleHeight(sp.x - 0.65f, sp.z);
                float hU = TrackTerrain.SampleHeight(sp.x, sp.z + 0.65f);
                float hD = TrackTerrain.SampleHeight(sp.x, sp.z - 0.65f);
                Vector3 nrm = new Vector3(-(hR - hL) / 1.30f, 1f, -(hU - hD) / 1.30f).normalized;

                float capRad = 0.11f + 0.05f * SceneryNoise.Hash(k, pSeed, 23);
                float capHalfLen = 0.24f + 0.16f * SceneryNoise.Hash(k, pSeed, 29);

                float yawRad = SceneryNoise.Hash(k, pSeed, 31) * (Mathf.PI * 2f);
                Vector3 flatDir = new Vector3(Mathf.Cos(yawRad), 0f, Mathf.Sin(yawRad));
                Vector3 axis = flatDir - nrm * Vector3.Dot(flatDir, nrm);
                if (axis.sqrMagnitude < 1e-4f) axis = Vector3.forward;
                else axis.Normalize();

                sp.y = hC + capRad * 0.72f;
                Color spCol = palette[BiomePlaceUtil.ModHash(k * 17 + pSeed, palette.Length)];

                int cIdx = (sp.x >= trackMid.x ? 1 : 0) + (sp.z >= trackMid.z ? 2 : 0);
                CandyFactoryMeshes.AddSprinkleCapsule(chunks[cIdx], sp, axis, nrm, capHalfLen, capRad, spCol);
                chunkCounts[cIdx]++;
            }
        }

        static void BuildCandyBackground(Transform detailRoot, TrackField field,
                                         FantasyWorldLayout.CandyLayoutData layout, float half, Material mat, int seed)
        {
            float minX = field.TrackMin.x - 275f;
            float maxX = field.TrackMax.x + 275f;
            float minZ = field.TrackMin.z - 275f;
            float maxZ = field.TrackMax.z + 275f;
            var baker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            const int rings = 4;
            float baseRx = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float baseRz = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            for (int ring = 0; ring < rings; ring++)
            {
                float rDist = 58f + ring * 48f;
                int slots = 18 + ring * 6;
                for (int k = 0; k < slots; k++)
                {
                    float ang = (k / (float)slots) * (Mathf.PI * 2f) + ring * 0.34f
                        + (SceneryNoise.Hash(ring * 59 + k, seed, 5) - 0.5f) * 0.12f;
                    float radJitterX = 0.92f + 0.16f * SceneryNoise.Hash(ring, k, seed + 11);
                    float radJitterZ = 0.92f + 0.16f * SceneryNoise.Hash(ring, k, seed + 17);
                    float px = field.TrackMid.x + Mathf.Cos(ang) * (baseRx + rDist) * radJitterX;
                    float pz = field.TrackMid.z + Mathf.Sin(ang) * (baseRz + rDist) * radJitterZ;

                    if (!field.IsClearOfRoad(new Vector3(px, 0f, pz), half + 38f)) continue;
                    if (FantasyWorldLayout.IsInsideCandyChocolate(layout, px, pz, 10f)) continue;

                    int pick = (k + ring) % 3;
                    if (pick == 0)
                    {
                        // Group outer cake cliffs into continuous 3-bluff canyon wall ranges along the rim tangent!
                        Vector3 inward = new Vector3(field.TrackMid.x - px, 0f, field.TrackMid.z - pz);
                        inward.y = 0f;
                        if (inward.sqrMagnitude < 0.01f) inward = Vector3.forward;
                        inward.Normalize();
                        Quaternion wallRot = Quaternion.LookRotation(inward, Vector3.up);
                        Vector3 wallTang = wallRot * Vector3.right;
                        float baseSc = 1.20f + 0.85f * SceneryNoise.Hash(ring * 43 + k, seed, 29);

                        for (int bSeg = -1; bSeg <= 1; bSeg++)
                        {
                            float stepDist = bSeg * (15.5f * baseSc * 0.72f);
                            Vector3 bp = new Vector3(px, 0f, pz) + wallTang * stepDist
                                + inward * ((bSeg == 0 ? 0f : -2.4f) + (SceneryNoise.Hash(k * 7 + bSeg, seed, 21) - 0.5f) * 3.0f);
                            if (!field.IsClearOfRoad(bp, half + 36f)) continue;
                            if (FantasyWorldLayout.IsInsideCandyChocolate(layout, bp.x, bp.z, 9f)) continue;

                            bp.y = TrackTerrain.SampleHeight(bp.x, bp.z) - 0.35f;
                            float segSc = baseSc * (bSeg == 0 ? 1.12f : 0.88f);
                            baker.Add(CandyFactoryMeshes.LayeredCakeCliffFar((k + ring + (bSeg == 0 ? 0 : 1)) % 3),
                                bp, wallRot * Quaternion.Euler(0f, bSeg * 9f, 0f), Vector3.one * segSc, normalUpBias: 0.12f);
                        }
                    }
                    else if (pick == 1)
                    {
                        float py = TrackTerrain.SampleHeight(px, pz) - 0.45f;
                        float yaw = SceneryNoise.Hash(ring * 43 + k, seed, 23) * 360f;
                        float sc = 1.65f + 1.20f * SceneryNoise.Hash(ring * 43 + k, seed, 31);
                        baker.Add(CandyFactoryMeshes.GumdropHill((k + ring) % 4),
                            new Vector3(px, py, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.16f);
                    }
                    else
                    {
                        float py = TrackTerrain.SampleHeight(px, pz) - 0.45f;
                        float yaw = SceneryNoise.Hash(ring * 43 + k, seed, 23) * 360f;
                        float sc = 1.35f + 0.85f * SceneryNoise.Hash(ring * 43 + k, seed, 37);
                        baker.Add(CandyFactoryMeshes.LollipopTreeFar((k + ring) % 3),
                            new Vector3(px, py, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.12f);
                    }
                }
            }

            baker.Emit("CandyOuterChunk", detailRoot, mat, castShadows: false);
        }

        // =====================================================================================
        //  2. ROBOTFACTORY — Saw-Tooth Halls, Chimneys+Steam, Pipes+Catwalks, Gantries,
        //     Conveyors, Stacked Containers, Robot Arms, Buried Gears, Oil Puddles & Glow Lights
        // =====================================================================================

        struct FactoryHallSite
        {
            public Vector3 Pos;
            public Quaternion Rot;
            public int Variant;
        }

        struct FactoryPropSite
        {
            public Vector3 Pos;
            public Quaternion Rot;
            public float Scale;
            public int Variant;
        }

        struct FactoryYardSite
        {
            public Vector3 Center;
            public Quaternion Rot;
            public float HalfW;
            public float HalfL;
        }

        public static void DecorateRobotFactory(Transform root, TrackDefinition def,
                                                List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = FantasyWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentFactory.OilPuddles != null)
                ? TrackTerrain.CurrentFactory
                : FantasyWorldLayout.ComputeFactoryLayout(field, centers, rights, seed);

            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            Material oilMat     = MatFactory.Solid(new Color(0.05f, 0.06f, 0.08f), smoothness: 0.94f, metallic: 0.45f);
            Material glowAmber  = MatFactory.Glow(new Color(1.00f, 0.54f, 0.10f), 2.75f);
            Material glowCyan   = MatFactory.Glow(new Color(0.16f, 0.90f, 1.00f), 2.45f);

            var shadowRoot = new GameObject("Factory_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Factory_Detail").transform;
            detailRoot.SetParent(root, false);
            var oilRoot    = new GameObject("Factory_Oil").transform;
            oilRoot.SetParent(root, false);
            var amberRoot  = new GameObject("Factory_GlowAmber").transform;
            amberRoot.SetParent(root, false);
            var cyanRoot   = new GameObject("Factory_GlowCyan").transform;
            cyanRoot.SetParent(root, false);

            var placed     = new List<BiomeFootprint>(1024);
            var halls      = new List<FactoryHallSite>(32);
            var yards      = new List<FactoryYardSite>(16);
            var arms       = new List<FactoryPropSite>(24);
            var conveyors  = new List<FactoryPropSite>(20);
            var containers = new List<FactoryPropSite>(32);

            // 1. Restyled visual-only walls: yellow-black hazard barriers & steel safety railings (adapts to WallHeight!).
            BuildFactoryWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Overhead width-adaptive lattice gantry cranes (works on Car 15 m, Bike 11.5 m & Tank 24 m!).
            BuildFactoryGantries(shadowRoot, amberRoot, def, field, layout, centers, rights, placed, sceneryMat, glowAmber);

            // 3. Elevated pipes & catwalks running along select roadside wall stretches!
            BuildFactoryCatwalksAndPipes(shadowRoot, def, field, centers, rights, placed, sceneryMat, seed + 101);

            // 4. Saw-tooth roof factory halls clustered into industrial blocks with open yards between them!
            BuildFactoryHallsAndChimneys(shadowRoot, amberRoot, def, field, centers, rights, placed, halls, yards, sceneryMat, glowAmber, seed + 211);

            // 5. Industrial yard props: conveyors with crates, stacked container depots, robot arms & half-buried gears!
            BuildFactoryYardMachinery(shadowRoot, detailRoot, cyanRoot, def, field, centers, rights, placed, arms, conveyors, containers, sceneryMat, glowCyan, seed + 307);

            // 6. Glossy dark oil puddles & dense 0-15 m industrial verge with glowing amber warning bollards!
            BuildFactoryPuddlesAndVerge(shadowRoot, detailRoot, oilRoot, amberRoot, def, field, layout, centers, rights, placed, sceneryMat, oilMat, glowAmber, seed + 409);

            // 6b. Crisp lifted real-mesh floor markings: yellow-black hazard bands & painted bay lines (zero colliders)!
            BuildFactoryFloorMarkings(detailRoot, def, field, halls, yards, arms, conveyors, containers, sceneryMat);

            // 7. 4x4 chunk-baked outer industrial blocks with yards between them.
            BuildFactoryBackground(detailRoot, field, half, sceneryMat, seed + 521);

            // 8. Distant hazy industrial skyline horizon.
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(oilRoot.gameObject);
            StaticBatchingUtility.Combine(amberRoot.gameObject);
            StaticBatchingUtility.Combine(cyanRoot.gameObject);
        }

        static void BuildFactoryWalls(Transform root, Transform parent, TrackDefinition def,
                                      List<Vector3> centers, List<Vector3> rights, Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            float wallH = Mathf.Clamp(def.WallHeight, 1.05f, 2.75f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,   half + 2.0f);

            var b = new SceneryMeshBuilder();
            Color steelDark  = new Color(0.18f, 0.21f, 0.26f);
            Color steelMid   = new Color(0.40f, 0.45f, 0.52f);
            Color steelLight = new Color(0.60f, 0.66f, 0.72f);
            Color hazYel     = new Color(0.95f, 0.76f, 0.14f);
            Color hazBlk     = new Color(0.12f, 0.13f, 0.16f);
            Color pipeTeal   = new Color(0.16f, 0.58f, 0.64f);
            Color pipeOrange = new Color(0.90f, 0.42f, 0.12f);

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

                    bool hazardZone = (((i + side * 14) / 22) & 1) == 0;
                    Vector3 basePos = mid + outDir * 0.42f;

                    if (hazardZone)
                    {
                        // Chunky yellow-black alternating hazard Jersey barrier with steel foot & top coping!
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y - 0.22f, basePos.z), fwd,
                            0.42f, wallH * 0.40f + 0.22f, segLen * 0.51f, 0.86f, steelMid, steelLight, steelDark);
                        Color stripeCol = (i & 1) == 0 ? hazYel : hazBlk;
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y + wallH * 0.38f, basePos.z), fwd,
                            0.35f, wallH * 0.46f, segLen * 0.51f, 0.94f, stripeCol, Palette.Lighter(stripeCol, 0.10f), Palette.Darker(stripeCol, 0.22f));
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y + wallH * 0.83f, basePos.z), fwd,
                            0.34f, wallH * 0.20f, segLen * 0.51f, 0.90f, steelMid, steelLight, steelDark);
                    }
                    else
                    {
                        // Low concrete-steel curb + twin galvanized steel safety railings + teal/orange pipe along outer flank!
                        b.AddStoneBlock(new Vector3(basePos.x, basePos.y - 0.20f, basePos.z), fwd,
                            0.32f, Mathf.Max(0.42f, wallH * 0.32f), segLen * 0.51f, 0.90f, steelMid, steelLight, steelDark);

                        float rail1Y = wallH * 0.58f;
                        float rail2Y = wallH * 0.96f;
                        Vector3 rA0 = p0 + outDir * 0.42f + Vector3.up * rail1Y;
                        Vector3 rA1 = p1 + outDir * 0.42f + Vector3.up * rail1Y;
                        Vector3 rB0 = p0 + outDir * 0.42f + Vector3.up * rail2Y;
                        Vector3 rB1 = p1 + outDir * 0.42f + Vector3.up * rail2Y;
                        GreenWorldMeshes.AddOrientedBeam(b, rA0, rA1, 0.08f, 0.09f, steelDark, steelLight, Vector3.up);
                        GreenWorldMeshes.AddOrientedBeam(b, rB0, rB1, 0.09f, 0.10f, steelDark, steelLight, Vector3.up);

                        // Colourful industrial pipeline bolted outside the steel railing!
                        Color pCol = (((i / 22) + side) & 1) == 0 ? pipeTeal : pipeOrange;
                        Vector3 pp0 = p0 + outDir * 0.88f + Vector3.up * (wallH * 0.48f);
                        Vector3 pp1 = p1 + outDir * 0.88f + Vector3.up * (wallH * 0.48f);
                        GreenWorldMeshes.AddOrientedBeam(b, pp0, pp1, 0.16f, 0.16f, Palette.Darker(pCol, 0.30f), pCol, Vector3.up);

                        if ((i & 1) == 0)
                        {
                            Vector3 postBase = p0 + outDir * 0.42f;
                            b.AddStoneBlock(new Vector3(postBase.x, postBase.y - 0.18f, postBase.z), fwd,
                                0.10f, wallH + 0.24f, 0.10f, 0.96f, steelMid, hazYel, steelDark);
                        }
                    }
                }
            }

            // Visual-only wall name ("RobotFactoryWall" is NOT in PhysicsAudit.MustBeSolid; Wall_L/Wall_R keep colliders).
            BiomePlaceUtil.PlaceSceneryMesh("RobotFactoryWall", parent, b.ToMesh("RobotFactoryWall"), mat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
        }

        static void BuildFactoryGantries(Transform shadowRoot, Transform amberRoot, TrackDefinition def,
                                         TrackField field, FantasyWorldLayout.FactoryLayoutData layout,
                                         List<Vector3> centers, List<Vector3> rights,
                                         List<BiomeFootprint> placed, Material sceneryMat, Material glowAmber)
        {
            if (layout.GantryWaypoints == null) return;
            float half = def.Width * 0.5f;
            float legOff = half + 4.45f;

            for (int k = 0; k < layout.GantryWaypoints.Length; k++)
            {
                int wp = layout.GantryWaypoints[k];
                Vector3 c = centers[wp];
                Vector3 r = rights[wp];
                Vector3 fwd = Vector3.Cross(r, Vector3.up).normalized;

                Vector3 leftLeg = c - r * legOff;
                Vector3 rightLeg = c + r * legOff;
                if (!field.IsClearOfRoad(leftLeg, half + 2.8f) || !field.IsClearOfRoad(rightLeg, half + 2.8f))
                    continue;

                Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
                Mesh bodyMesh = CandyFactoryMeshes.BuildGantryCraneMesh(half, k, glowPass: false);
                Mesh glowMesh = CandyFactoryMeshes.BuildGantryCraneMesh(half, k, glowPass: true);

                var crane = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot, bodyMesh, sceneryMat,
                    c, rot, Vector3.one, castShadows: true);
                // Solid BoxColliders ONLY on the two outer A-frame steel legs strictly outside the walls!
                BiomePlaceUtil.AddSimpleBoxCollider(crane, new Vector3(-legOff, 4.5f, 0f), new Vector3(2.4f, 9.0f, 4.4f));
                BiomePlaceUtil.AddSimpleBoxCollider(crane, new Vector3( legOff, 4.5f, 0f), new Vector3(2.4f, 9.0f, 4.4f));

                BiomePlaceUtil.PlaceSceneryMesh("GantryBeacons", amberRoot, glowMesh, glowAmber,
                    c, rot, Vector3.one, castShadows: false);

                placed.Add(new BiomeFootprint(leftLeg.x, leftLeg.z, 4.5f));
                placed.Add(new BiomeFootprint(rightLeg.x, rightLeg.z, 4.5f));
            }
        }

        static void BuildFactoryCatwalksAndPipes(Transform shadowRoot, TrackDefinition def, TrackField field,
                                                 List<Vector3> centers, List<Vector3> rights,
                                                 List<BiomeFootprint> placed, Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // Place 10 scenic roadside elevated catwalk-and-pipe runs (2-3 bays each) hugging outside the walls!
            int runs = 10;
            for (int rIdx = 0; rIdx < runs; rIdx++)
            {
                int startWp = ((rIdx * n) / runs + 10) % n;
                int side = (rIdx & 1) == 0 ? 1 : -1;
                int bays = 2 + (rIdx % 2);
                int bayVar = rIdx & 1;

                for (int bIdx = 0; bIdx < bays; bIdx++)
                {
                    int wp0 = (startWp + bIdx * 3) % n;
                    int wp1 = (wp0 + 3) % n;
                    Vector3 p0 = centers[wp0] + rights[wp0] * (side * (half + 4.85f));
                    Vector3 p1 = centers[wp1] + rights[wp1] * (side * (half + 4.85f));
                    Vector3 mid = (p0 + p1) * 0.5f;

                    if (!field.IsClearOfRoad(p0, half + 3.4f) || !field.IsClearOfRoad(p1, half + 3.4f)
                        || !field.IsClearOfShortcut(mid, 5.5f))
                        continue;
                    if (!BiomePlaceUtil.HasSpace(placed, mid.x, mid.z, 3.2f)) continue;

                    Vector3 seg = p1 - p0;
                    seg.y = 0f;
                    float span = seg.magnitude;
                    if (span < 2.5f) continue;

                    p0.y = TrackTerrain.SampleHeight(p0.x, p0.z);
                    Quaternion rot = Quaternion.LookRotation(seg / span, Vector3.up);
                    var bay = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot,
                        CandyFactoryMeshes.CatwalkPipeBay(bayVar), mat, p0, rot,
                        new Vector3(1f, 1f, span / CandyFactoryMeshes.CatwalkBayLength), castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(bay, new Vector3(0f, 2.2f, CandyFactoryMeshes.CatwalkBayLength * 0.5f),
                        new Vector3(1.8f, 4.4f, CandyFactoryMeshes.CatwalkBayLength * 0.92f));
                    placed.Add(new BiomeFootprint(mid.x, mid.z, 3.2f));
                }
            }
        }

        static bool TryPlaceFactoryHall(Transform shadowRoot, Transform amberRoot, TrackField field,
                                        List<BiomeFootprint> placed, List<FactoryHallSite> halls,
                                        Material sceneryMat, Material glowAmber,
                                        Vector3 pos, Quaternion rot, int hVar, float half)
        {
            if (!field.IsClearOfRoad(pos, half + 15.5f) || !field.IsClearOfShortcut(pos, 15.0f)) return false;
            if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 10.8f)) return false;

            pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.15f;
            var hall = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                CandyFactoryMeshes.FactoryHall(hVar), sceneryMat, pos, rot, Vector3.one, castShadows: true);
            BiomePlaceUtil.AddSimpleBoxCollider(hall, new Vector3(0f, 4.2f, 0f), new Vector3(17.5f, 8.4f, 13.5f));
            placed.Add(new BiomeFootprint(pos.x, pos.z, 10.2f));

            BiomePlaceUtil.PlaceSceneryMesh("HallLights", amberRoot,
                CandyFactoryMeshes.FactoryHallLights(hVar), glowAmber, pos, rot, Vector3.one, castShadows: false);

            halls.Add(new FactoryHallSite { Pos = pos, Rot = rot, Variant = hVar });
            return true;
        }

        static void TryPlaceFactoryChimney(Transform shadowRoot, TrackField field, List<BiomeFootprint> placed,
                                           Material sceneryMat, Vector3 chimPos, int variant, float yaw, float half)
        {
            if (!field.IsClearOfRoad(chimPos, half + 11.5f) || !field.IsClearOfShortcut(chimPos, 11.0f)) return;
            if (!BiomePlaceUtil.HasSpace(placed, chimPos.x, chimPos.z, 3.2f)) return;

            chimPos.y = TrackTerrain.SampleHeight(chimPos.x, chimPos.z) - 0.15f;
            var chim = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                CandyFactoryMeshes.FactoryChimney(variant & 1), sceneryMat, chimPos,
                Quaternion.Euler(0f, yaw, 0f), Vector3.one, castShadows: true);
            BiomePlaceUtil.AddSimpleCapsuleCollider(chim, new Vector3(0f, 8.0f, 0f), 1.85f, 16.0f);
            placed.Add(new BiomeFootprint(chimPos.x, chimPos.z, 3.2f));
        }

        static void BuildFactoryHallsAndChimneys(Transform shadowRoot, Transform amberRoot, TrackDefinition def,
                                                 TrackField field, List<Vector3> centers, List<Vector3> rights,
                                                 List<BiomeFootprint> placed, List<FactoryHallSite> halls,
                                                 List<FactoryYardSite> yards, Material sceneryMat,
                                                 Material glowAmber, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. 7 Clustered Perimeter Factory Blocks (2-3 aligned halls per block + rear chimneys),
            //    deliberately separated so open concrete/asphalt working yards lie between blocks!
            int blockSlots = 7;
            for (int blk = 0; blk < blockSlots; blk++)
            {
                int wp = ((blk * n) / blockSlots + 5) % n;
                int side = (blk & 1) == 0 ? 1 : -1;
                float off = half + 25.0f + SceneryNoise.Hash(blk, seed, 5) * 14.0f;
                Vector3 anchor = centers[wp] + rights[wp] * (side * off);

                Vector3 toRoad = centers[wp] - anchor;
                toRoad.y = 0f;
                float yaw = toRoad.sqrMagnitude > 0.01f ? Mathf.Atan2(toRoad.x, toRoad.z) * Mathf.Rad2Deg : 14f;
                Quaternion blockRot = Quaternion.Euler(0f, yaw, 0f);
                int hVar0 = blk % 3;

                bool mainPlaced = TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls,
                    sceneryMat, glowAmber, anchor, blockRot, hVar0, half);

                float wingSign = (blk % 2 == 0) ? 1f : -1f;
                Vector3 wingPos = anchor + blockRot * new Vector3(wingSign * 22.0f, 0f, -0.8f);
                bool wingPlaced = TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls,
                    sceneryMat, glowAmber, wingPos, blockRot, (blk + 1) % 3, half);
                if (!wingPlaced)
                {
                    wingSign = -wingSign;
                    wingPos = anchor + blockRot * new Vector3(wingSign * 22.0f, 0f, -0.8f);
                    wingPlaced = TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls,
                        sceneryMat, glowAmber, wingPos, blockRot, (blk + 1) % 3, half);
                }

                // Third rear wing hall forming a dense multi-building industrial block with a service alley between rows!
                Vector3 rearPos = anchor + blockRot * new Vector3(wingPlaced ? wingSign * 11.0f : 0f, 0f, -21.5f);
                TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls,
                    sceneryMat, glowAmber, rearPos, blockRot, (blk + 2) % 3, half);

                // Pair smoking industrial chimneys cleanly along the rear flank of the block!
                if (mainPlaced)
                {
                    Vector3 chimA = anchor + blockRot * new Vector3(-wingSign * 10.6f, 0f, -6.4f);
                    TryPlaceFactoryChimney(shadowRoot, field, placed, sceneryMat, chimA, blk, 32f + (blk % 3) * 14f, half);
                }
                if (wingPlaced)
                {
                    Vector3 chimB = wingPos + blockRot * new Vector3(wingSign * 10.2f, 0f, -6.2f);
                    TryPlaceFactoryChimney(shadowRoot, field, placed, sceneryMat, chimB, blk + 1, 46f + (blk % 2) * 18f, half);
                }

                // Register shared loading courtyard strictly in front of the hall loading bays (zero marking overlap!).
                if (mainPlaced || wingPlaced)
                {
                    Vector3 yCenter = anchor + blockRot * new Vector3(wingPlaced ? wingSign * 11.0f : 0f, 0f, 16.4f);
                    yards.Add(new FactoryYardSite
                    {
                        Center = yCenter,
                        Rot = blockRot,
                        HalfW = wingPlaced ? 15.0f : 8.5f,
                        HalfL = 3.2f
                    });
                }
            }

            // 2. Two Clustered Infield Factory Blocks aligned on the 14-degree complex grid,
            //    facing inward across a broad central working yard for a cohesive aerial View 4!
            Quaternion gridRot = Quaternion.Euler(0f, 14f, 0f);
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;
            float inStepZ = Mathf.Clamp(spanZ * 0.34f, 22f, 44f);
            bool anyInfieldPlaced = false;

            for (int inIdx = 0; inIdx < 2; inIdx++)
            {
                float inSign = inIdx == 0 ? 1f : -1f;
                Vector3 blockBase = field.TrackMid + gridRot * new Vector3(0f, 0f, inSign * inStepZ);
                Quaternion faceYardRot = gridRot * Quaternion.Euler(0f, inIdx == 0 ? 180f : 0f, 0f);

                Vector3 leftPos = blockBase + faceYardRot * new Vector3(-11.2f, 0f, 0f);
                Vector3 rightPos = blockBase + faceYardRot * new Vector3(11.2f, 0f, 0f);
                bool placedL = TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls,
                    sceneryMat, glowAmber, leftPos, faceYardRot, inIdx % 3, half);
                bool placedR = TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls,
                    sceneryMat, glowAmber, rightPos, faceYardRot, (inIdx + 1) % 3, half);

                if (placedL || placedR)
                {
                    anyInfieldPlaced = true;
                    Vector3 inChim = (placedL ? leftPos : rightPos) + faceYardRot * new Vector3(placedL ? -10.4f : 10.4f, 0f, -5.8f);
                    TryPlaceFactoryChimney(shadowRoot, field, placed, sceneryMat, inChim, inIdx, 36f, half);
                }
            }

            // Fallback single aligned infield block if the track loop is too narrow for split north/south wings.
            if (!anyInfieldPlaced)
            {
                Vector3 midLeft = field.TrackMid + gridRot * new Vector3(-11.2f, 0f, 0f);
                Vector3 midRight = field.TrackMid + gridRot * new Vector3(11.2f, 0f, 0f);
                bool fbL = TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls, sceneryMat, glowAmber, midLeft, gridRot, 0, half);
                bool fbR = TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls, sceneryMat, glowAmber, midRight, gridRot, 2, half);
                if (!fbL && !fbR)
                    TryPlaceFactoryHall(shadowRoot, amberRoot, field, placed, halls, sceneryMat, glowAmber, field.TrackMid, gridRot, 1, half);
            }

            // Central open infield concrete yard strictly between the opposing infield hall loading bays!
            if (anyInfieldPlaced && spanX > 32f && spanZ > 28f && inStepZ >= 18.5f)
            {
                yards.Add(new FactoryYardSite
                {
                    Center = field.TrackMid,
                    Rot = gridRot,
                    HalfW = Mathf.Clamp(spanX * 0.28f, 10f, 18f),
                    HalfL = Mathf.Clamp(inStepZ - 13.8f, 4.5f, 13.0f)
                });
            }
        }

        static void BuildFactoryYardMachinery(Transform shadowRoot, Transform detailRoot, Transform cyanRoot,
                                              TrackDefinition def, TrackField field,
                                              List<Vector3> centers, List<Vector3> rights,
                                              List<BiomeFootprint> placed,
                                              List<FactoryPropSite> arms, List<FactoryPropSite> conveyors,
                                              List<FactoryPropSite> containers,
                                              Material sceneryMat, Material glowCyan, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. 12 Giant Articulated Robot-Arm Sculptures along the yard perimeter & open yards!
            int armSlots = 12;
            for (int k = 0; k < armSlots; k++)
            {
                int wp = ((k * n) / armSlots + 9) % n;
                int side = (k & 1) == 0 ? -1 : 1;
                float off = half + 12.5f + SceneryNoise.Hash(k, seed, 5) * 20f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 9.0f) || !field.IsClearOfShortcut(pos, 9.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 5.2f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.10f;
                Vector3 toRoad = centers[wp] - pos;
                toRoad.y = 0f;
                float yaw = Mathf.Atan2(toRoad.x, toRoad.z) * Mathf.Rad2Deg + (k % 2 == 0 ? -22f : 22f);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                float sc = 0.92f + 0.34f * SceneryNoise.Hash(k, seed, 13);

                var arm = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                    CandyFactoryMeshes.RobotArmSculpture(k & 1), sceneryMat, pos, rot, Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(arm, new Vector3(0f, 3.2f, 0f), new Vector3(4.0f, 6.4f, 4.4f));
                BiomePlaceUtil.PlaceSceneryMesh("RobotArmGlow", cyanRoot,
                    CandyFactoryMeshes.RobotArmGlow(k & 1), glowCyan, pos, rot, Vector3.one * sc, castShadows: false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 4.4f * sc));
                arms.Add(new FactoryPropSite { Pos = pos, Rot = rot, Scale = sc, Variant = k & 1 });
            }

            // 2. 14 Conveyor Belts Carrying Crates!
            int convSlots = 14;
            for (int k = 0; k < convSlots; k++)
            {
                int wp = ((k * n) / convSlots + 14) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 11.0f + SceneryNoise.Hash(k, seed, 23) * 24f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 8.5f) || !field.IsClearOfShortcut(pos, 8.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.2f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                Vector3 fwd = centers[(wp + 1) % n] - centers[wp];
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up);

                var conv = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                    CandyFactoryMeshes.ConveyorWithCrates(k & 1), sceneryMat, pos, rot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(conv, new Vector3(0f, 1.5f, 0f), new Vector3(2.8f, 3.0f, 10.6f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 5.8f));
                conveyors.Add(new FactoryPropSite { Pos = pos, Rot = rot, Scale = 1f, Variant = k & 1 });
            }

            // 3. Clustered Stacked Shipping Container Depots in the open yards between factory blocks (ZERO text)!
            int contSlots = 12;
            for (int k = 0; k < contSlots; k++)
            {
                int wp = ((k * n) / contSlots + 11) % n;
                int side = (k % 3 == 0) ? -1 : 1;
                float off = half + 15.0f + SceneryNoise.Hash(k, seed, 37) * 28f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 10.5f) || !field.IsClearOfShortcut(pos, 10.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.4f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                float yaw = 14f + (k % 4) * 90f;
                Quaternion cRot = Quaternion.Euler(0f, yaw, 0f);
                var stack = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                    CandyFactoryMeshes.StackedContainers(k % 3), sceneryMat, pos, cRot, Vector3.one, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(stack, new Vector3(0f, 2.7f, 0f), new Vector3(6.2f, 5.4f, 7.4f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 5.6f));
                containers.Add(new FactoryPropSite { Pos = pos, Rot = cRot, Scale = 1f, Variant = k % 3 });

                // Pair a second aligned container stack right alongside in the same yard when space allows!
                Vector3 pairPos = pos + cRot * new Vector3(8.4f, 0f, 0f);
                if (field.IsClearOfRoad(pairPos, half + 10.5f) && field.IsClearOfShortcut(pairPos, 10.5f)
                    && BiomePlaceUtil.HasSpace(placed, pairPos.x, pairPos.z, 5.4f))
                {
                    pairPos.y = TrackTerrain.SampleHeight(pairPos.x, pairPos.z) - 0.08f;
                    var stack2 = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                        CandyFactoryMeshes.StackedContainers((k + 1) % 3), sceneryMat, pairPos, cRot, Vector3.one, castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(stack2, new Vector3(0f, 2.7f, 0f), new Vector3(6.2f, 5.4f, 7.4f));
                    placed.Add(new BiomeFootprint(pairPos.x, pairPos.z, 5.4f));
                    containers.Add(new FactoryPropSite { Pos = pairPos, Rot = cRot, Scale = 1f, Variant = (k + 1) % 3 });
                }
            }

            // 4. 16 Giant Half-Buried Gears poking dramatically out of the industrial yards & infield!
            int gearSlots = 16;
            for (int k = 0; k < gearSlots; k++)
            {
                int wp = ((k * n) / gearSlots + 18) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 10.5f + SceneryNoise.Hash(k, seed, 53) * 30f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 7.5f) || !field.IsClearOfShortcut(pos, 7.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 4.4f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.20f;
                float yaw = SceneryNoise.Hash(k, seed, 61) * 360f;
                float sc = 0.90f + 0.55f * SceneryNoise.Hash(k, seed, 67);

                var gear = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot,
                    CandyFactoryMeshes.HalfBuriedGear(k % 3), sceneryMat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(gear, new Vector3(0f, 1.5f, 0f), new Vector3(4.2f, 3.0f, 2.2f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.8f * sc));
            }

            // 5. Infield industrial yard clusters (containers, robot arms & buried gears) aligned with the yards!
            const int gCols = 5;
            const int gRows = 4;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.82f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.82f;
            float startX = field.TrackMid.x - spanX * 0.5f;
            float startZ = field.TrackMid.z - spanZ * 0.5f;

            for (int ix = 0; ix < gCols; ix++)
            {
                for (int iz = 0; iz < gRows; iz++)
                {
                    int cell = ix * gRows + iz;
                    float ux = (ix + 0.22f + 0.56f * SceneryNoise.Hash(cell, seed, 79)) / gCols;
                    float uz = (iz + 0.22f + 0.56f * SceneryNoise.Hash(cell, seed, 83)) / gRows;
                    Vector3 pos = new Vector3(startX + ux * spanX, 0f, startZ + uz * spanZ);

                    if (!field.IsClearOfRoad(pos, half + 11.5f) || !field.IsClearOfShortcut(pos, 10.5f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.2f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.10f;
                    int kind = cell % 3;
                    if (kind == 0)
                    {
                        Quaternion stRot = Quaternion.Euler(0f, 14f + (cell % 2) * 90f, 0f);
                        var st = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                            CandyFactoryMeshes.StackedContainers(cell % 3), sceneryMat, pos, stRot, Vector3.one, true);
                        BiomePlaceUtil.AddSimpleBoxCollider(st, new Vector3(0f, 2.7f, 0f), new Vector3(6.2f, 5.4f, 7.4f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 5.8f));
                        containers.Add(new FactoryPropSite { Pos = pos, Rot = stRot, Scale = 1f, Variant = cell % 3 });
                    }
                    else if (kind == 1)
                    {
                        Quaternion armRot = Quaternion.Euler(0f, 14f + (cell % 4) * 90f, 0f);
                        var arm = BiomePlaceUtil.PlaceSceneryMesh("Machine", shadowRoot,
                            CandyFactoryMeshes.RobotArmSculpture(cell & 1), sceneryMat, pos, armRot, Vector3.one * 1.1f, true);
                        BiomePlaceUtil.AddSimpleBoxCollider(arm, new Vector3(0f, 3.2f, 0f), new Vector3(4.0f, 6.4f, 4.4f));
                        BiomePlaceUtil.PlaceSceneryMesh("RobotArmGlow", cyanRoot,
                            CandyFactoryMeshes.RobotArmGlow(cell & 1), glowCyan, pos, armRot, Vector3.one * 1.1f, false);
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 4.8f));
                        arms.Add(new FactoryPropSite { Pos = pos, Rot = armRot, Scale = 1.1f, Variant = cell & 1 });
                    }
                    else
                    {
                        var g = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot,
                            CandyFactoryMeshes.HalfBuriedGear(cell % 3), sceneryMat, pos,
                            Quaternion.Euler(0f, SceneryNoise.Hash(cell, seed, 101) * 360f, 0f), Vector3.one * 1.25f, true);
                        BiomePlaceUtil.AddSimpleBoxCollider(g, new Vector3(0f, 1.6f, 0f), new Vector3(4.5f, 3.2f, 2.4f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 4.4f));
                    }
                }
            }
        }

        static void BuildFactoryPuddlesAndVerge(Transform shadowRoot, Transform detailRoot, Transform oilRoot,
                                                Transform amberRoot, TrackDefinition def, TrackField field,
                                                FantasyWorldLayout.FactoryLayoutData layout,
                                                List<Vector3> centers, List<Vector3> rights,
                                                List<BiomeFootprint> placed, Material sceneryMat,
                                                Material oilMat, Material glowAmber, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Glossy dark iridescent oil puddles!
            if (layout.OilPuddles != null)
            {
                for (int pIdx = 0; pIdx < layout.OilPuddles.Count; pIdx++)
                {
                    var puddle = layout.OilPuddles[pIdx];
                    puddle.SurfaceY = TrackTerrain.SampleHeight(puddle.Center.x, puddle.Center.z) + 0.045f;
                    Mesh disc = DunesBeachMeshes.BuildBasinWaterMesh(puddle, seed + 131 + pIdx * 31);
                    BiomePlaceUtil.PlaceSceneryMesh("OilPuddle_" + pIdx, oilRoot, disc, oilMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                }
            }

            // 2. Glowing amber warning bollards lining the roadside walls!
            for (int i = 0; i < n; i += 7)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pos = centers[i] + rights[i] * (side * (half + 3.45f));
                    if (!field.IsClearOfRoad(pos, half + 2.6f) || !field.IsClearOfShortcut(pos, 4.2f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.8f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z);
                    var bol = BiomePlaceUtil.PlaceSceneryMesh("Bollard", shadowRoot,
                        CandyFactoryMeshes.WarningBollardBody(), sceneryMat, pos, Quaternion.identity, Vector3.one, castShadows: true);
                    BiomePlaceUtil.AddSimpleCapsuleCollider(bol, new Vector3(0f, 0.9f, 0f), 0.34f, 1.8f);
                    BiomePlaceUtil.PlaceSceneryMesh("WarnLamp", amberRoot,
                        CandyFactoryMeshes.WarningBollardLamp(), glowAmber, pos, Quaternion.identity, Vector3.one, castShadows: false);
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 1.4f));
                }
            }

            // 3. Dense 0-15 m industrial verge: cable drums, plain steel barrels, pipe valves, crates!
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int items = 1 + BiomePlaceUtil.ModHash(i * 17 + side + seed, 2);
                    for (int m = 0; m < items; m++)
                    {
                        float off = half + 3.8f + SceneryNoise.Hash(i * 13 + m, seed + side * 41, 5) * 11.2f;
                        float along = (SceneryNoise.Hash(i * 13 + m, seed + side * 41, 11) - 0.5f) * 4.0f;
                        Vector3 fwd = centers[(i + 1) % n] - centers[i];
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

                        Vector3 pos = centers[i] + rights[i] * (side * off) + fwd * along;
                        if (!field.IsClearOfRoad(pos, half + 3.0f) || !field.IsClearOfShortcut(pos, 4.2f)) continue;
                        if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 1.8f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.04f;
                        float yaw = SceneryNoise.Hash(i * 13 + m, seed + side * 41, 17) * 360f;
                        int pick = BiomePlaceUtil.ModHash(i * 23 + m * 11 + side * 7 + seed, 4);
                        float sc = 0.85f + 0.45f * SceneryNoise.Hash(i * 13 + m, seed, 23);

                        BiomePlaceUtil.PlaceSceneryMesh("FactoryVergeDetail", detailRoot,
                            CandyFactoryMeshes.FactoryVergeProp(pick), sceneryMat, pos,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                    }
                }
            }
        }

        static void BuildFactoryFloorMarkings(Transform detailRoot, TrackDefinition def, TrackField field,
                                              List<FactoryHallSite> halls, List<FactoryYardSite> yards,
                                              List<FactoryPropSite> arms, List<FactoryPropSite> conveyors,
                                              List<FactoryPropSite> containers, Material sceneryMat)
        {
            if (halls.Count + yards.Count + arms.Count + conveyors.Count + containers.Count == 0) return;

            float half = def.Width * 0.5f;
            float roadPad = half + 2.4f;
            const float liftY = 0.028f;
            var b = new SceneryMeshBuilder();

            // 1. Crisp yellow-black hazard bands & painted truck-bay lines in front of every factory hall loading bay!
            for (int i = 0; i < halls.Count; i++)
            {
                var h = halls[i];
                float hd = h.Variant == 0 ? 7.0f : (h.Variant == 1 ? 6.0f : 7.5f);
                float zNear = hd + 0.70f;
                float zFar = hd + 4.80f;

                CandyFactoryMeshes.AddFloorHazardBand(b, field, roadPad,
                    h.Pos + h.Rot * new Vector3(-4.6f, 0f, zNear),
                    h.Pos + h.Rot * new Vector3( 4.6f, 0f, zNear), width: 0.76f, stripePitch: 0.88f, liftY: liftY);
                CandyFactoryMeshes.AddFloorHazardBand(b, field, roadPad,
                    h.Pos + h.Rot * new Vector3(-4.6f, 0f, zFar),
                    h.Pos + h.Rot * new Vector3( 4.6f, 0f, zFar), width: 0.60f, stripePitch: 0.88f, liftY: liftY);

                // Painted side lines and dashed bay centerline between the two hazard bands.
                CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                    h.Pos + h.Rot * new Vector3(-4.35f, 0f, zNear + 0.42f),
                    h.Pos + h.Rot * new Vector3(-4.35f, 0f, zFar  - 0.34f), 0.26f, CandyFactoryMeshes.FloorLineYellow, dashed: false, liftY: liftY);
                CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                    h.Pos + h.Rot * new Vector3( 4.35f, 0f, zNear + 0.42f),
                    h.Pos + h.Rot * new Vector3( 4.35f, 0f, zFar  - 0.34f), 0.26f, CandyFactoryMeshes.FloorLineYellow, dashed: false, liftY: liftY);
                CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                    h.Pos + h.Rot * new Vector3(0f, 0f, zNear + 0.60f),
                    h.Pos + h.Rot * new Vector3(0f, 0f, zFar  - 0.50f), 0.22f, CandyFactoryMeshes.FloorLineWhite, dashed: true, dashLen: 1.0f, gapLen: 0.75f, liftY: liftY);
            }

            // 2. Yellow-black hazard perimeter frames ringing every articulated robot arm work cell!
            for (int i = 0; i < arms.Count; i++)
            {
                var a = arms[i];
                CandyFactoryMeshes.AddFloorHazardFrame(b, field, roadPad, a.Pos, a.Rot,
                    halfW: 2.55f * a.Scale, halfL: 2.65f * a.Scale, bandWidth: 0.50f, liftY: liftY);
            }

            // 3. Parallel yellow-black hazard bands along both sides of every conveyor belt!
            for (int i = 0; i < conveyors.Count; i++)
            {
                var c = conveyors[i];
                float hl = c.Variant == 0 ? 6.05f : 4.80f;
                CandyFactoryMeshes.AddFloorHazardBand(b, field, roadPad,
                    c.Pos + c.Rot * new Vector3(-1.92f, 0f, -hl),
                    c.Pos + c.Rot * new Vector3(-1.92f, 0f,  hl), width: 0.48f, stripePitch: 0.86f, liftY: liftY);
                CandyFactoryMeshes.AddFloorHazardBand(b, field, roadPad,
                    c.Pos + c.Rot * new Vector3( 1.92f, 0f, -hl),
                    c.Pos + c.Rot * new Vector3( 1.92f, 0f,  hl), width: 0.48f, stripePitch: 0.86f, liftY: liftY);
                CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                    c.Pos + c.Rot * new Vector3(-1.66f, 0f,  hl + 0.28f),
                    c.Pos + c.Rot * new Vector3( 1.66f, 0f,  hl + 0.28f), 0.24f, CandyFactoryMeshes.FloorLineYellow, dashed: false, liftY: liftY);
                CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                    c.Pos + c.Rot * new Vector3(-1.66f, 0f, -hl - 0.28f),
                    c.Pos + c.Rot * new Vector3( 1.66f, 0f, -hl - 0.28f), 0.24f, CandyFactoryMeshes.FloorLineYellow, dashed: false, liftY: liftY);
            }

            // 4. Painted rectangular staging bay outlines + front hazard bar around every container stack!
            for (int i = 0; i < containers.Count; i++)
            {
                var ct = containers[i];
                CandyFactoryMeshes.AddFloorBoxOutline(b, field, roadPad, ct.Pos, ct.Rot,
                    halfW: 3.55f, halfL: 4.15f, lineWidth: 0.26f, col: CandyFactoryMeshes.FloorLineWhite, liftY: liftY);
                CandyFactoryMeshes.AddFloorHazardBand(b, field, roadPad,
                    ct.Pos + ct.Rot * new Vector3(-3.55f, 0f, 4.72f),
                    ct.Pos + ct.Rot * new Vector3( 3.55f, 0f, 4.72f), width: 0.50f, stripePitch: 0.88f, liftY: liftY);
            }

            // 5. Crisp painted yard bay lines & dashed service lanes across shared courtyards between factory blocks!
            for (int i = 0; i < yards.Count; i++)
            {
                var yd = yards[i];
                CandyFactoryMeshes.AddFloorBoxOutline(b, field, roadPad, yd.Center, yd.Rot,
                    yd.HalfW, yd.HalfL, lineWidth: 0.26f, col: CandyFactoryMeshes.FloorLineWhite, liftY: liftY);
                CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                    yd.Center + yd.Rot * new Vector3(-yd.HalfW + 0.8f, 0f, 0f),
                    yd.Center + yd.Rot * new Vector3( yd.HalfW - 0.8f, 0f, 0f),
                    0.24f, CandyFactoryMeshes.FloorLineYellow, dashed: true, dashLen: 2.4f, gapLen: 1.6f, liftY: liftY);

                int bays = Mathf.Clamp(Mathf.RoundToInt((yd.HalfW * 2f) / 7.5f), 2, 4);
                for (int bIdx = 1; bIdx < bays; bIdx++)
                {
                    float bx = Mathf.Lerp(-yd.HalfW, yd.HalfW, bIdx / (float)bays);
                    CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                        yd.Center + yd.Rot * new Vector3(bx, 0f, -yd.HalfL + 0.35f),
                        yd.Center + yd.Rot * new Vector3(bx, 0f, -0.65f),
                        0.22f, CandyFactoryMeshes.FloorLineWhite, dashed: false, liftY: liftY);
                    CandyFactoryMeshes.AddFloorPaintedLine(b, field, roadPad,
                        yd.Center + yd.Rot * new Vector3(bx, 0f,  0.65f),
                        yd.Center + yd.Rot * new Vector3(bx, 0f,  yd.HalfL - 0.35f),
                        0.22f, CandyFactoryMeshes.FloorLineWhite, dashed: false, liftY: liftY);
                }
            }

            Mesh markMesh = b.ToMesh("FactoryFloorMarkings");
            if (markMesh != null && markMesh.vertexCount > 0)
            {
                // Visual-only floor decals in detailRoot: NO colliders, statically batched with detailRoot!
                BiomePlaceUtil.PlaceSceneryMesh("FactoryFloorMarkings", detailRoot, markMesh, sceneryMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
        }

        static void BuildFactoryBackground(Transform detailRoot, TrackField field, float half, Material mat, int seed)
        {
            float minX = field.TrackMin.x - 275f;
            float maxX = field.TrackMax.x + 275f;
            float minZ = field.TrackMin.z - 275f;
            float maxZ = field.TrackMax.z + 275f;
            var baker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            const int rings = 4;
            float baseRx = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float baseRz = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            // Cluster outer factory buildings into aligned multi-hall industrial blocks with open yards between them!
            for (int ring = 0; ring < rings; ring++)
            {
                float rDist = 62f + ring * 52f;
                int blocks = 10 + ring * 3;
                for (int k = 0; k < blocks; k++)
                {
                    float ang = (k / (float)blocks) * (Mathf.PI * 2f) + ring * 0.34f
                        + (SceneryNoise.Hash(ring * 53 + k, seed, 5) - 0.5f) * 0.10f;
                    float cx = field.TrackMid.x + Mathf.Cos(ang) * (baseRx + rDist) * (0.92f + 0.16f * SceneryNoise.Hash(ring, k, seed + 11));
                    float cz = field.TrackMid.z + Mathf.Sin(ang) * (baseRz + rDist) * (0.92f + 0.16f * SceneryNoise.Hash(ring, k, seed + 17));
                    Vector3 center = new Vector3(cx, 0f, cz);

                    if (!field.IsClearOfRoad(center, half + 44f)) continue;

                    float blockYaw = 14f + ((k + ring) % 2) * 90f;
                    Quaternion blockRot = Quaternion.Euler(0f, blockYaw, 0f);
                    float bSc = 1.10f + 0.45f * SceneryNoise.Hash(ring * 41 + k, seed, 23);

                    // 2 tightly grouped aligned factory halls forming an outer industrial block.
                    int hallCount = ((k + ring) % 3 == 0) ? 3 : 2;
                    for (int hIdx = 0; hIdx < hallCount; hIdx++)
                    {
                        Vector3 localOff = hIdx == 0
                            ? new Vector3(-11.5f * bSc, 0f, 0f)
                            : (hIdx == 1 ? new Vector3(11.5f * bSc, 0f, -1.0f * bSc) : new Vector3(0f, 0f, -17.5f * bSc));
                        Vector3 hp = center + blockRot * localOff;
                        if (!field.IsClearOfRoad(hp, half + 38f)) continue;
                        hp.y = TrackTerrain.SampleHeight(hp.x, hp.z) - 0.25f;
                        baker.Add(CandyFactoryMeshes.FactoryHallFar((k + hIdx) & 1),
                            hp, blockRot, Vector3.one * bSc, normalUpBias: 0.06f);
                    }

                    // Paired rear smokestack beside the block.
                    Vector3 chimP = center + blockRot * new Vector3(-16.5f * bSc, 0f, -11.0f * bSc);
                    if (field.IsClearOfRoad(chimP, half + 38f))
                    {
                        chimP.y = TrackTerrain.SampleHeight(chimP.x, chimP.z) - 0.25f;
                        baker.Add(CandyFactoryMeshes.FactoryChimney((k + ring) & 1),
                            chimP, Quaternion.Euler(0f, 36f, 0f), Vector3.one * (1.10f + 0.35f * SceneryNoise.Hash(ring * 41 + k, seed, 29)), normalUpBias: 0.08f);
                    }

                    // Container depot tucked at the edge of the open yard beside every other block.
                    if ((k & 1) == 0)
                    {
                        Vector3 contP = center + blockRot * new Vector3(24.0f * bSc, 0f, 10.5f * bSc);
                        if (field.IsClearOfRoad(contP, half + 38f))
                        {
                            contP.y = TrackTerrain.SampleHeight(contP.x, contP.z) - 0.20f;
                            baker.Add(CandyFactoryMeshes.StackedContainers((k + ring) % 3),
                                contP, blockRot, Vector3.one * (1.15f + 0.35f * SceneryNoise.Hash(ring * 41 + k, seed, 37)), normalUpBias: 0.06f);
                        }
                    }
                }
            }

            baker.Emit("FactoryOuterChunk", detailRoot, mat, castShadows: false);
        }
    }
}
