using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Stylized world decorators for GLACIER (<see cref="TrackTheme.Glacier"/>) and VOLCANO
    /// (<see cref="TrackTheme.Volcano"/> — shared by Ember Ridge &amp; Ash Battalion tank level).
    /// Matches the approved quality bar: restyled visual-only walls (physics untouched), dense
    /// varied verge, clustered midground, 4x4 chunk-baked background layer, dramatic horizon ring,
    /// solid colliders on all PhysicsAudit names, static batching, one shared SceneryLit material
    /// (+ glossy Solid frozen ice for Glacier / one shared Glow material for Volcano lava).
    /// Never touches <see cref="UnityEngine.Random"/>. Classic tier is untouched.
    /// </summary>
    public static class GlacierVolcanoDecorator
    {
        // Shared single blooming lava Glow material color & HDR intensity (matched by SceneryHorizon!).
        public static readonly Color VolcanoLavaColor = new Color(1.00f, 0.34f, 0.05f);
        public const float VolcanoLavaIntensity = 2.85f;

        // =====================================================================================
        //  1. GLACIER (Frost Peak) — Snowy Conifers, Blue Ice Cliffs/Seracs, Alpine Huts, Frozen Lakes
        // =====================================================================================

        public static void DecorateGlacier(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = BiomeWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentGlacier.FrozenLakes != null && TrackTerrain.CurrentGlacier.FrozenLakes.Count > 0)
                ? TrackTerrain.CurrentGlacier
                : BiomeWorldLayout.ComputeGlacierLayout(field, centers, rights, seed);

            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            // Crisp mirror-blue frozen alpine lake ice (clean sky-cyan tint, zero grey/lavender!).
            Material iceLakeMat = MatFactory.Solid(new Color(0.54f, 0.84f, 0.97f), 0.92f, 0.08f);

            var shadowRoot = new GameObject("Glacier_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Glacier_Detail").transform;
            detailRoot.SetParent(root, false);
            var lakesRoot  = new GameObject("Glacier_Lakes").transform;
            lakesRoot.SetParent(root, false);

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled visual-only alpine wooden ski-fence walls with banked outer snow pillows!
            BuildGlacierWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Frozen alpine lake patches with frosted snow rims, surface crack glints & shoreline accents.
            BuildFrozenLakes(shadowRoot, detailRoot, lakesRoot, layout, field, placed, sceneryMat, iceLakeMat, seed + 101);

            // 5. Cozy log alpine huts with snowy roofs & curling chimney smoke along pass & frozen lake!
            BuildAlpineHuts(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 211);

            // 6. Roadside & infield blue ice cliffs, jagged seracs, alpine rock outcrops & ice crystals!
            BuildGlacierIceAndRock(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 307);

            // 7. Clustered snow-covered conifer forests across roadsides, slopes & infield!
            BuildGlacierConiferGroves(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 409);

            // 8. Dense varied snowy verge & wind-carved infield snowdrifts!
            BuildGlacierVerge(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 521);

            // 7. 4x4 chunk-baked snowy alpine slopes, far conifer forest & jagged blue ice seracs.
            BuildGlacierBackground(detailRoot, field, layout, half, sceneryMat, seed + 613);

            // 8. Distant jagged snowy alpine peak horizon ring.
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
        }

        static void BuildGlacierWalls(Transform root, Transform parent, TrackDefinition def,
                                      List<Vector3> centers, List<Vector3> rights, Material mat, int seed)
        {
            float half = def.Width * 0.5f;
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -half);
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,  half);

            int n = centers.Count;
            float bayLen = GlacierVolcanoMeshes.SkiFenceBayLength;

            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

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

                    Vector3 p0 = DunesBeachDecorator.SamplePolylineAtDist(line, cumLen, d0, segCursor);
                    Vector3 p1 = DunesBeachDecorator.SamplePolylineAtDist(line, cumLen, d1, segCursor);
                    Vector3 seg = p1 - p0;
                    float span = seg.magnitude;
                    if (span < 0.25f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z).normalized;
                    Vector3 outDir = BiomePlaceUtil.OutwardDir((p0 + p1) * 0.5f, centers[segCursor % n],
                        rights[segCursor % n], sideSign);

                    // Orient bay so local +X (banked snow pillow) ALWAYS points strictly outward away from track!
                    Vector3 rightOfFwd = Vector3.Cross(Vector3.up, fwd);
                    bool flipDir = Vector3.Dot(rightOfFwd, outDir) < 0f;
                    Vector3 anchorPt = flipDir ? p1 : p0;
                    Vector3 bayFwd = flipDir ? -fwd : fwd;
                    Vector3 basePos = anchorPt + outDir * 0.32f;

                    BiomePlaceUtil.PlaceSceneryMesh("GlacierSkiFenceWall", parent,
                        GlacierVolcanoMeshes.SkiFenceBay((bIdx + seed) % 3), mat,
                        basePos, Quaternion.LookRotation(bayFwd, Vector3.up),
                        new Vector3(1f, 1f, span / bayLen), castShadows: true);
                }
            }
        }

        static void BuildFrozenLakes(Transform shadowRoot, Transform detailRoot, Transform lakesRoot,
                                     BiomeWorldLayout.GlacierLayoutData layout, TrackField field,
                                     List<BiomeFootprint> placed, Material sceneryMat, Material iceLakeMat, int seed)
        {
            if (layout.FrozenLakes == null) return;

            for (int lIdx = 0; lIdx < layout.FrozenLakes.Count; lIdx++)
            {
                var lake = layout.FrozenLakes[lIdx];
                int lakeSeed = seed + lIdx * 53;

                // Mirror-blue glossy frozen lake ice sheet + crisp snow shoreline & surface frost cracks.
                Mesh iceSheet = DunesBeachMeshes.BuildBasinWaterMesh(lake, lakeSeed);
                BiomePlaceUtil.PlaceSceneryMesh("FrozenLakeIce", lakesRoot, iceSheet, iceLakeMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                Mesh frostDetails = GlacierVolcanoMeshes.BuildFrozenLakeDetailsMesh(lake, lakeSeed);
                BiomePlaceUtil.PlaceSceneryMesh("FrozenLakeDetails", detailRoot, frostDetails, sceneryMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                // Frame each frozen lake with snowy conifers, blue ice seracs, boulders & crystal clusters!
                int rimProps = 10;
                for (int k = 0; k < rimProps; k++)
                {
                    float ang = (k / (float)rimProps) * (Mathf.PI * 2f) + SceneryNoise.Hash(k, lakeSeed, 7) * 0.3f;
                    float rMul = 1.12f + 0.28f * SceneryNoise.Hash(k, lakeSeed, 13);
                    Vector3 pos = BiomeWorldLayout.BasinWorldPoint(lake,
                        Mathf.Cos(ang) * lake.RadiusX * rMul,
                        Mathf.Sin(ang) * lake.RadiusZ * rMul, 0f);
                    if (!field.IsClearOfRoad(pos, field.HalfWidth + 6.5f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.5f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.14f;
                    float yaw = SceneryNoise.Hash(k, lakeSeed, 19) * 360f;
                    int pick = k % 5;
                    if (pick == 0 || pick == 1)
                    {
                        float sc = 0.88f + 0.42f * SceneryNoise.Hash(k, lakeSeed, 23);
                        var tree = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                            pick == 0 ? GlacierVolcanoMeshes.SnowConiferTall(k % 3) : GlacierVolcanoMeshes.SnowConiferShort(k % 3),
                            sceneryMat, pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                        BiomePlaceUtil.AddSimpleCapsuleCollider(tree, new Vector3(0f, 3.8f, 0f), 0.55f, 7.6f);
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 2.5f));
                    }
                    else if (pick == 2)
                    {
                        float sc = 0.85f + 0.35f * SceneryNoise.Hash(k, lakeSeed, 29);
                        var serac = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                            GlacierVolcanoMeshes.IceSerac((lIdx + k) % 3), sceneryMat, pos,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(serac, new Vector3(0f, 3.0f, 0f), new Vector3(3.6f, 6.0f, 2.8f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 3.4f));
                    }
                    else if (pick == 3)
                    {
                        float sc = 0.90f + 0.40f * SceneryNoise.Hash(k, lakeSeed, 31);
                        var crys = BiomePlaceUtil.PlaceSceneryMesh("Crystal", shadowRoot,
                            GlacierVolcanoMeshes.IceCrystalCluster(k % 3), sceneryMat, pos,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(crys, new Vector3(0f, 1.4f, 0f), new Vector3(1.8f, 2.8f, 1.8f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 2.0f));
                    }
                    else
                    {
                        float sc = 0.95f + 0.45f * SceneryNoise.Hash(k, lakeSeed, 37);
                        BiomePlaceUtil.PlaceSceneryMesh("AlpineBoulder", detailRoot,
                            GlacierVolcanoMeshes.SnowyBoulder(k % 3), sceneryMat, pos,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                    }
                }
            }
        }

        static void BuildAlpineHuts(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                    TrackField field, BiomeWorldLayout.GlacierLayoutData layout,
                                    List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                    Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Five cozy timber alpine huts with snowy roofs & rising chimney smoke along scenic pass viewpoints!
            int[] hutWps = { 16 % n, 52 % n, 92 % n, (n * 66) / 100, (n * 86) / 100 };
            int[] hutSides = { -1, 1, -1, 1, -1 };

            for (int k = 0; k < hutWps.Length; k++)
            {
                int wp = hutWps[k];
                int side = hutSides[k];
                Vector3 pos = centers[wp] + rights[wp] * (side * (half + 17.5f + SceneryNoise.Hash(k, seed, 5) * 8f));
                if (!field.IsClearOfRoad(pos, half + 12.5f) || !field.IsClearOfShortcut(pos, 12.0f)
                    || BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, pos.x, pos.z, 5.5f))
                {
                    pos = centers[wp] + rights[wp] * (-side * (half + 18.5f));
                    if (!field.IsClearOfRoad(pos, half + 12.5f) || !field.IsClearOfShortcut(pos, 12.0f)
                        || BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, pos.x, pos.z, 5.5f))
                        continue;
                }
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 7.5f)) continue;

                Vector3 toRoad = centers[wp] - pos;
                toRoad.y = 0f;
                float yaw = Mathf.Atan2(toRoad.x, toRoad.z) * Mathf.Rad2Deg + (k % 2 == 0 ? -12f : 12f);
                float sc = 1.06f + 0.14f * SceneryNoise.Hash(k, seed, 11);
                PlaceAlpineHutWithSmoke(shadowRoot, detailRoot, field, layout, placed, mat, pos, yaw, sc, k % 2, half, seed + k * 53);
            }

            // 2. Hero lakeside alpine chalets with curling chimney smoke overlooking the big infield frozen lakes!
            if (layout.FrozenLakes != null && layout.FrozenLakes.Count > 0)
            {
                // Pick the largest frozen lake first (the hero infield skating lake).
                int heroIdx = 0;
                float bestArea = 0f;
                for (int li = 0; li < layout.FrozenLakes.Count; li++)
                {
                    float area = layout.FrozenLakes[li].RadiusX * layout.FrozenLakes[li].RadiusZ;
                    if (area > bestArea) { bestArea = area; heroIdx = li; }
                }

                var heroLake = layout.FrozenLakes[heroIdx];
                float[] lakeSideAngs = { 0.72f, 3.85f, 2.25f };
                int placedLakeHuts = 0;
                for (int lh = 0; lh < lakeSideAngs.Length && placedLakeHuts < 2; lh++)
                {
                    float a = lakeSideAngs[lh];
                    Vector3 hPos = BiomeWorldLayout.BasinWorldPoint(heroLake,
                        Mathf.Cos(a) * (heroLake.RadiusX + 10.5f),
                        Mathf.Sin(a) * (heroLake.RadiusZ + 10.5f), 0f);
                    if (!field.IsClearOfRoad(hPos, half + 12.0f) || !field.IsClearOfShortcut(hPos, 11.5f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, hPos.x, hPos.z, 4.5f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, hPos.x, hPos.z, 7.5f)) continue;

                    Vector3 toLake = heroLake.Center - hPos;
                    toLake.y = 0f;
                    float yaw = Mathf.Atan2(toLake.x, toLake.z) * Mathf.Rad2Deg;
                    PlaceAlpineHutWithSmoke(shadowRoot, detailRoot, field, layout, placed, mat, hPos, yaw, 1.18f, lh % 2, half, seed + 901 + lh * 47);
                    placedLakeHuts++;
                }
            }
        }

        static void PlaceAlpineHutWithSmoke(Transform shadowRoot, Transform detailRoot, TrackField field,
                                            BiomeWorldLayout.GlacierLayoutData layout, List<BiomeFootprint> placed,
                                            Material mat, Vector3 pos, float yaw, float sc, int hutVar, float half, int seed)
        {
            pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.14f;
            Quaternion hutRot = Quaternion.Euler(0f, yaw, 0f);

            var hut = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                GlacierVolcanoMeshes.AlpineLogHut(hutVar), mat, pos,
                hutRot, Vector3.one * sc, castShadows: true);
            BiomePlaceUtil.AddSimpleBoxCollider(hut, new Vector3(0f, 2.5f, 0f), new Vector3(6.6f, 5.0f, 6.2f));
            placed.Add(new BiomeFootprint(pos.x, pos.z, 6.8f));

            // Curling pale woodsmoke drifting gently skyward from the alpine hut's stone chimney!
            Vector3 chimTop = pos + hutRot * (GlacierVolcanoMeshes.AlpineHutChimneyLocalTop(hutVar) * sc);
            BiomePlaceUtil.PlaceSceneryMesh("AlpineHutSmoke", detailRoot,
                GlacierVolcanoMeshes.AlpineChimneySmoke(seed % 3), mat, chimTop,
                Quaternion.Euler(0f, 52f + (SceneryNoise.Hash(seed, 5, 11) - 0.5f) * 28f, 0f),
                Vector3.one * (sc * 1.15f), castShadows: false);

            // Tuck 3 sheltering snowy conifers & a wind-sculpted snowdrift behind each chalet!
            for (int t = 0; t < 3; t++)
            {
                float ta = (yaw + (t == 0 ? 126f : (t == 1 ? -132f : 176f))) * Mathf.Deg2Rad;
                float tr = t == 2 ? 7.6f : 6.4f;
                Vector3 tPos = pos + new Vector3(Mathf.Sin(ta), 0f, Mathf.Cos(ta)) * tr;
                if (!field.IsClearOfRoad(tPos, half + 6.5f) || BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, tPos.x, tPos.z, 2.2f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, tPos.x, tPos.z, 2.5f)) continue;
                tPos.y = TrackTerrain.SampleHeight(tPos.x, tPos.z) - 0.16f;
                var tree = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                    GlacierVolcanoMeshes.SnowConiferTall((seed + t) % 3), mat, tPos,
                    Quaternion.Euler(0f, ta * Mathf.Rad2Deg, 0f), Vector3.one * (0.96f + t * 0.14f), castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(tree, new Vector3(0f, 3.8f, 0f), 0.55f, 7.6f);
                placed.Add(new BiomeFootprint(tPos.x, tPos.z, 2.5f));
            }
        }

        static void BuildGlacierIceAndRock(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                           TrackField field, BiomeWorldLayout.GlacierLayoutData layout,
                                           List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                           Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Dedicated ROADSIDE blue ice cliffs & sharp leaning seracs close to the track (views 1, 2, 3)!
            int nearIceCount = 18;
            for (int k = 0; k < nearIceCount; k++)
            {
                int wp = ((k * n) / nearIceCount + 10) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                bool isSerac = (k % 2 == 1);
                float off = half + (isSerac ? 7.2f : 9.6f) + SceneryNoise.Hash(k, seed, 3) * 4.8f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                float roadPad = isSerac ? (half + 5.8f) : (half + 8.0f);
                if (!field.IsClearOfRoad(pos, roadPad) || !field.IsClearOfShortcut(pos, 7.5f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, pos.x, pos.z, 3.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, isSerac ? 4.4f : 6.2f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.35f;
                // Angle ice cliff broadside/diagonally toward the road for maximum dramatic blue-ice silhouette!
                Vector3 toRoad = centers[wp] - pos;
                toRoad.y = 0f;
                float yaw = Mathf.Atan2(toRoad.x, toRoad.z) * Mathf.Rad2Deg
                    + (SceneryNoise.Hash(k, seed, 9) - 0.5f) * 70f;
                float sc = (isSerac ? 0.88f : 0.82f) + 0.36f * SceneryNoise.Hash(k, seed, 13);

                Mesh nearMesh = isSerac
                    ? GlacierVolcanoMeshes.IceSerac(k % 3)
                    : GlacierVolcanoMeshes.BlueIceCliff(k % 4);
                var go = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot, nearMesh, mat,
                    pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(go,
                    new Vector3(0f, 3.2f, 0f), isSerac ? new Vector3(3.4f, 6.4f, 2.8f) : new Vector3(6.8f, 6.4f, 4.6f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, (isSerac ? 3.2f : 5.2f) * sc));
            }

            // 2. Towering midground layered translucent-looking blue ice cliffs & leaning seracs!
            int iceClusters = 24;
            for (int k = 0; k < iceClusters; k++)
            {
                int wp = ((k * n) / iceClusters + 6) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 17f + SceneryNoise.Hash(k, seed, 5) * 34f;
                Vector3 basePos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(basePos, half + 12.5f) || !field.IsClearOfShortcut(basePos, 11.5f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, basePos.x, basePos.z, 5.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, basePos.x, basePos.z, 7.5f)) continue;

                basePos.y = TrackTerrain.SampleHeight(basePos.x, basePos.z) - 0.40f;
                float yaw = SceneryNoise.Hash(k, seed, 11) * 360f;
                float sc = 1.05f + 0.65f * SceneryNoise.Hash(k, seed, 17);

                bool isCliff = (k % 3) != 2;
                Mesh iceMesh = isCliff
                    ? GlacierVolcanoMeshes.BlueIceCliff(k % 4)
                    : GlacierVolcanoMeshes.IceSerac(k % 3);

                var cliff = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot, iceMesh, mat,
                    basePos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(cliff,
                    new Vector3(0f, 3.6f, 0f), isCliff ? new Vector3(7.6f, 7.2f, 5.2f) : new Vector3(3.8f, 7.2f, 3.2f));
                placed.Add(new BiomeFootprint(basePos.x, basePos.z, (isCliff ? 5.6f : 3.4f) * sc));

                // Pair every second blue ice cliff with a sparkling glacial ice crystal cluster at its toe!
                if ((k & 1) == 0)
                {
                    float ca = (yaw + 60f) * Mathf.Deg2Rad;
                    Vector3 cPos = basePos + new Vector3(Mathf.Sin(ca), 0f, Mathf.Cos(ca)) * (4.8f * sc);
                    if (field.IsClearOfRoad(cPos, half + 7.5f) && !BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, cPos.x, cPos.z, 2f))
                    {
                        cPos.y = TrackTerrain.SampleHeight(cPos.x, cPos.z) - 0.08f;
                        var crys = BiomePlaceUtil.PlaceSceneryMesh("Crystal", shadowRoot,
                            GlacierVolcanoMeshes.IceCrystalCluster(k % 3), mat, cPos,
                            Quaternion.Euler(0f, yaw + 35f, 0f), Vector3.one * (0.95f + 0.35f * SceneryNoise.Hash(k, seed, 23)),
                            castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(crys, new Vector3(0f, 1.4f, 0f), new Vector3(1.8f, 2.8f, 1.8f));
                        placed.Add(new BiomeFootprint(cPos.x, cPos.z, 2.1f));
                    }
                }
            }

            // 3. Exposed dark blue-slate granite alpine rock outcrops along roadsides & across the infield!
            int ridgeCount = 20;
            for (int k = 0; k < ridgeCount; k++)
            {
                int wp = ((k * n) / ridgeCount + 11) % n;
                int side = (k % 3 == 0) ? -1 : 1;
                float off = half + 15f + SceneryNoise.Hash(k, seed, 37) * 36f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 11.0f) || !field.IsClearOfShortcut(pos, 11.0f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, pos.x, pos.z, 5.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 6.8f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.30f;
                float yaw = SceneryNoise.Hash(k, seed, 43) * 360f;
                float sc = 1.05f + 0.65f * SceneryNoise.Hash(k, seed, 47);

                var ridge = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    GlacierVolcanoMeshes.AlpineRockRidge(k % 3), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(ridge, new Vector3(0f, 2.2f, 0f), new Vector3(7.4f, 4.4f, 3.6f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 5.0f * sc));
            }

            // 4. Infield alpine rock outcrops & ice seracs scattered across the central snowfield for aerial depth!
            int rCols = 4;
            int rRows = 3;
            float rSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.80f;
            float rSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.80f;
            float rStartX = field.TrackMid.x - rSpanX * 0.5f;
            float rStartZ = field.TrackMid.z - rSpanZ * 0.5f;

            for (int ix = 0; ix < rCols; ix++)
            {
                for (int iz = 0; iz < rRows; iz++)
                {
                    int key = ix * rRows + iz;
                    float ux = (ix + 0.22f + 0.56f * SceneryNoise.Hash(key, seed, 61)) / rCols;
                    float uz = (iz + 0.22f + 0.56f * SceneryNoise.Hash(key, seed, 67)) / rRows;
                    Vector3 pos = new Vector3(rStartX + ux * rSpanX, 0f, rStartZ + uz * rSpanZ);

                    if (!field.IsClearOfRoad(pos, half + 11.5f) || !field.IsClearOfShortcut(pos, 10.5f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, pos.x, pos.z, 6.5f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 7.5f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.30f;
                    float yaw = SceneryNoise.Hash(key, seed, 71) * 360f;
                    float sc = 1.15f + 0.65f * SceneryNoise.Hash(key, seed, 73);
                    bool iceCluster = (key % 3 == 0);
                    if (iceCluster)
                    {
                        var ic = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                            (key & 1) == 0 ? GlacierVolcanoMeshes.BlueIceCliff(key % 4) : GlacierVolcanoMeshes.IceSerac(key % 3),
                            mat, pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(ic, new Vector3(0f, 3.6f, 0f), new Vector3(6.8f, 7.2f, 4.8f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 5.4f * sc));
                    }
                    else
                    {
                        var rock = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                            GlacierVolcanoMeshes.AlpineRockRidge(key % 3), mat, pos,
                            Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                        BiomePlaceUtil.AddSimpleBoxCollider(rock, new Vector3(0f, 2.2f, 0f), new Vector3(7.4f, 4.4f, 3.6f));
                        placed.Add(new BiomeFootprint(pos.x, pos.z, 5.2f * sc));

                        // Companion snowy boulders flanking the rock outcrop!
                        for (int bIdx = 0; bIdx < 3; bIdx++)
                        {
                            float ba = (bIdx * 2.1f) + yaw * Mathf.Deg2Rad;
                            Vector3 bPos = pos + new Vector3(Mathf.Cos(ba) * (4.6f * sc), 0f, Mathf.Sin(ba) * (4.6f * sc));
                            if (!field.IsClearOfRoad(bPos, half + 5.5f) || BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, bPos.x, bPos.z, 2.5f)) continue;
                            bPos.y = TrackTerrain.SampleHeight(bPos.x, bPos.z) - 0.12f;
                            BiomePlaceUtil.PlaceSceneryMesh("AlpineBoulder", detailRoot,
                                GlacierVolcanoMeshes.SnowyBoulder((key + bIdx) % 3), mat, bPos,
                                Quaternion.Euler(0f, bIdx * 112f, 0f), Vector3.one * (0.95f + 0.55f * SceneryNoise.Hash(key * 5 + bIdx, seed, 79)),
                                castShadows: false);
                        }
                    }
                }
            }
        }

        static void BuildGlacierConiferGroves(Transform shadowRoot, Transform detailRoot, TrackDefinition def, TrackField field,
                                              BiomeWorldLayout.GlacierLayoutData layout,
                                              List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                              Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 1. Thirty dense roadside alpine conifer forest stands (5-8 snow-covered spruce trees per stand)!
            int groveCount = 30;
            for (int g = 0; g < groveCount; g++)
            {
                int wp = ((g * n) / groveCount + 3) % n;
                int side = (g & 1) == 0 ? 1 : -1;
                float off = half + 11.5f + SceneryNoise.Hash(g, seed, 5) * 38f;
                Vector3 groveCenter = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(groveCenter, half + 7.5f) || !field.IsClearOfShortcut(groveCenter, 7.5f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, groveCenter.x, groveCenter.z, 4.5f)) continue;

                PlaceGlacierConiferStand(shadowRoot, detailRoot, field, layout, placed, mat,
                    groveCenter, treeCount: 5 + (g % 4), spreadR: 9.8f, half: half, seed: seed + g * 89);
            }

            // 2. Full infield snowy conifer forest groups (jittered 5x4 coverage across the entire alpine basin!)
            //    so aerial View 4 shows rich evergreen-and-snow woodland clusters wrapping the lakes & snowfields!
            int fCols = 5;
            int fRows = 4;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.86f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.86f;
            float startX = field.TrackMid.x - spanX * 0.5f;
            float startZ = field.TrackMid.z - spanZ * 0.5f;

            for (int ix = 0; ix < fCols; ix++)
            {
                for (int iz = 0; iz < fRows; iz++)
                {
                    int cellIdx = ix * fRows + iz;
                    float ux = (ix + 0.20f + 0.60f * SceneryNoise.Hash(cellIdx, seed, 41)) / fCols;
                    float uz = (iz + 0.20f + 0.60f * SceneryNoise.Hash(cellIdx, seed, 47)) / fRows;
                    Vector3 standCenter = new Vector3(startX + ux * spanX, 0f, startZ + uz * spanZ);

                    if (!field.IsClearOfRoad(standCenter, half + 9.0f) || !field.IsClearOfShortcut(standCenter, 8.5f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, standCenter.x, standCenter.z, 6.0f)) continue;

                    PlaceGlacierConiferStand(shadowRoot, detailRoot, field, layout, placed, mat,
                        standCenter, treeCount: 6 + (cellIdx % 5), spreadR: 12.2f, half: half, seed: seed + 2900 + cellIdx * 97);
                }
            }
        }

        static void PlaceGlacierConiferStand(Transform shadowRoot, Transform detailRoot, TrackField field,
                                             BiomeWorldLayout.GlacierLayoutData layout, List<BiomeFootprint> placed,
                                             Material mat, Vector3 standCenter, int treeCount, float spreadR, float half, int seed)
        {
            for (int t = 0; t < treeCount; t++)
            {
                float ta = (t / (float)Mathf.Max(1, treeCount)) * (Mathf.PI * 2f) + SceneryNoise.Hash(t, seed, 11) * 0.75f;
                float tr = t == 0 ? 0.6f : (2.8f + (spreadR - 2.8f) * SceneryNoise.Hash(t, seed, 17));
                Vector3 pos = standCenter + new Vector3(Mathf.Cos(ta) * tr, 0f, Mathf.Sin(ta) * tr);

                if (!field.IsClearOfRoad(pos, half + 5.8f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, pos.x, pos.z, 2.5f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.5f)) continue;
                if (!LightWorldHelper.KeepTreeOnLight()) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.18f;
                float yaw = SceneryNoise.Hash(t, seed, 23) * 360f;
                bool tall = (t % 3) != 2;
                float sc = (tall ? 0.90f : 0.88f) + 0.52f * SceneryNoise.Hash(t, seed, 29);

                var tree = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                    tall ? GlacierVolcanoMeshes.SnowConiferTall((seed + t) % 3) : GlacierVolcanoMeshes.SnowConiferShort((seed + t) % 3),
                    mat, pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleCapsuleCollider(tree, new Vector3(0f, 3.8f, 0f), 0.55f, 7.6f);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 2.4f));
            }

            // Scatter 2-3 snowy granite boulders along the forest stand floor for alpine detail.
            for (int bIdx = 0; bIdx < 3; bIdx++)
            {
                float ba = bIdx * 2.15f + SceneryNoise.Hash(bIdx, seed, 53);
                float br = 2.5f + spreadR * 0.85f * SceneryNoise.Hash(bIdx, seed, 59);
                Vector3 bPos = standCenter + new Vector3(Mathf.Cos(ba) * br, 0f, Mathf.Sin(ba) * br);
                if (!field.IsClearOfRoad(bPos, half + 4.5f) || BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, bPos.x, bPos.z, 2.0f)) continue;
                bPos.y = TrackTerrain.SampleHeight(bPos.x, bPos.z) - 0.10f;
                BiomePlaceUtil.PlaceSceneryMesh("AlpineBoulder", detailRoot,
                    GlacierVolcanoMeshes.SnowyBoulder((seed + bIdx) % 3), mat, bPos,
                    Quaternion.Euler(0f, ba * Mathf.Rad2Deg, 0f), Vector3.one * (0.80f + 0.55f * SceneryNoise.Hash(bIdx, seed, 67)),
                    castShadows: false);
            }
        }

        static void BuildGlacierVerge(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                      TrackField field, BiomeWorldLayout.GlacierLayoutData layout,
                                      List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                      Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // Dense varied snowy verge 2.5 - 15 m outside ski fences: snowdrifts, snowy boulders, ice shards, mini conifers!
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int items = 2 + BiomePlaceUtil.ModHash(i * 17 + side + seed, 2);
                    for (int m = 0; m < items; m++)
                    {
                        float off = half + 2.6f + SceneryNoise.Hash(i * 11 + m, seed + side * 31, 5) * 12.2f;
                        float along = (SceneryNoise.Hash(i * 11 + m, seed + side * 31, 11) - 0.5f) * 4.5f;
                        Vector3 fwd = centers[(i + 1) % n] - centers[i];
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

                        Vector3 pos = centers[i] + rights[i] * (side * off) + fwd * along;
                        if (!field.IsClearOfRoad(pos, half + 2.4f) || !field.IsClearOfShortcut(pos, 3.5f)) continue;
                        if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, pos.x, pos.z, 1.5f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                        float yaw = SceneryNoise.Hash(i * 11 + m, seed + side * 31, 17) * 360f;
                        int pick = BiomePlaceUtil.ModHash(i * 23 + m * 13 + side * 7 + seed, 10);

                        if (pick < 4)
                        {
                            // Wind-carved crescent snowdrift mound aligned to alpine ridge wind!
                            float sx = 3.0f + 2.6f * SceneryNoise.Hash(i * 11 + m, seed, 23);
                            float sy = 0.72f + 0.78f * SceneryNoise.Hash(i * 11 + m, seed, 29);
                            float sz = 2.0f + 1.6f * SceneryNoise.Hash(i * 11 + m, seed, 37);
                            float driftYaw = 56f + (SceneryNoise.Hash(i * 11 + m, seed, 19) - 0.5f) * 28f;
                            BiomePlaceUtil.PlaceSceneryMesh("Snowdrift", detailRoot,
                                GlacierVolcanoMeshes.SnowdriftMound(pick % 3), mat, pos,
                                Quaternion.Euler(0f, driftYaw, 0f), new Vector3(sx, sy, sz), castShadows: false);
                        }
                        else if (pick < 7)
                        {
                            // Snowy alpine slate boulder.
                            float sc = 0.62f + 0.68f * SceneryNoise.Hash(i * 11 + m, seed, 41);
                            BiomePlaceUtil.PlaceSceneryMesh("AlpineBoulder", detailRoot,
                                GlacierVolcanoMeshes.SnowyBoulder(pick % 3), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else if (pick < 9)
                        {
                            // Small decorative non-solid roadside ice shard cluster ("IceShard", NOT "Crystal").
                            float sc = 0.42f + 0.36f * SceneryNoise.Hash(i * 11 + m, seed, 47);
                            BiomePlaceUtil.PlaceSceneryMesh("IceShard", detailRoot,
                                GlacierVolcanoMeshes.IceCrystalCluster(pick % 3), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else if (off > half + 6.5f && BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.2f))
                        {
                            // Young snow-covered alpine spruce sapling with solid trunk collider!
                            float sc = 0.52f + 0.28f * SceneryNoise.Hash(i * 11 + m, seed, 53);
                            var sap = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                                GlacierVolcanoMeshes.SnowConiferShort(i % 3), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                            BiomePlaceUtil.AddSimpleCapsuleCollider(sap, new Vector3(0f, 2.6f, 0f), 0.45f, 5.2f);
                            placed.Add(new BiomeFootprint(pos.x, pos.z, 2.0f));
                        }
                    }
                }
            }

            // Sculptural wind-aligned snowdrifts sweeping across open infield snowfields for aerial texture!
            int dCols = 6;
            int dRows = 5;
            float dSpanX = (field.TrackMax.x - field.TrackMin.x) * 0.86f;
            float dSpanZ = (field.TrackMax.z - field.TrackMin.z) * 0.86f;
            float dMinX = field.TrackMid.x - dSpanX * 0.5f;
            float dMinZ = field.TrackMid.z - dSpanZ * 0.5f;
            for (int ix = 0; ix < dCols; ix++)
            {
                for (int iz = 0; iz < dRows; iz++)
                {
                    int dk = ix * dRows + iz;
                    float ux = (ix + 0.18f + 0.64f * SceneryNoise.Hash(dk, seed, 71)) / dCols;
                    float uz = (iz + 0.18f + 0.64f * SceneryNoise.Hash(dk, seed, 79)) / dRows;
                    Vector3 dPos = new Vector3(dMinX + ux * dSpanX, 0f, dMinZ + uz * dSpanZ);
                    if (!field.IsClearOfRoad(dPos, half + 6.5f) || !field.IsClearOfShortcut(dPos, 6.5f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, dPos.x, dPos.z, 4.0f)) continue;

                    dPos.y = TrackTerrain.SampleHeight(dPos.x, dPos.z) - 0.16f;
                    float sx = 6.2f + 5.8f * SceneryNoise.Hash(dk, seed, 83);
                    float sy = 1.15f + 1.25f * SceneryNoise.Hash(dk, seed, 89);
                    float sz = 4.2f + 3.6f * SceneryNoise.Hash(dk, seed, 97);
                    float driftYaw = 56f + (SceneryNoise.Hash(dk, seed, 101) - 0.5f) * 24f;
                    BiomePlaceUtil.PlaceSceneryMesh("InfieldSnowdrift", detailRoot,
                        GlacierVolcanoMeshes.SnowdriftMound(dk % 3), mat, dPos,
                        Quaternion.Euler(0f, driftYaw, 0f), new Vector3(sx, sy, sz), castShadows: false);
                }
            }
        }

        static void BuildGlacierBackground(Transform detailRoot, TrackField field,
                                           BiomeWorldLayout.GlacierLayoutData layout, float half, Material mat, int seed)
        {
            float minX = field.TrackMin.x - 280f;
            float maxX = field.TrackMax.x + 280f;
            float minZ = field.TrackMin.z - 280f;
            float maxZ = field.TrackMax.z + 280f;
            var baker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            // 4 rings of clustered snow-covered alpine conifer stands, blue ice cliffs & exposed granite ridges!
            int rings = LightWorldHelper.IsLight ? 3 : 4;
            float baseRx = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float baseRz = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            for (int ring = 0; ring < rings; ring++)
            {
                float rDist = 52f + ring * 48f;
                int count = 34 + ring * 14;
                for (int k = 0; k < count; k++)
                {
                    float ang = (k / (float)count) * (Mathf.PI * 2f) + ring * 0.29f
                        + (SceneryNoise.Hash(ring * 71 + k, seed, 5) - 0.5f) * 0.14f;
                    float px = field.TrackMid.x + Mathf.Cos(ang) * (baseRx + rDist) * (0.90f + 0.20f * SceneryNoise.Hash(ring, k, seed + 11));
                    float pz = field.TrackMid.z + Mathf.Sin(ang) * (baseRz + rDist) * (0.90f + 0.20f * SceneryNoise.Hash(ring, k, seed + 17));

                    if (!field.IsClearOfRoad(new Vector3(px, 0f, pz), half + 32f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, px, pz, 8f)) continue;

                    float py = TrackTerrain.SampleHeight(px, pz) - 0.35f;
                    float yaw = SceneryNoise.Hash(ring * 53 + k, seed, 23) * 360f;
                    int pick = BiomePlaceUtil.ModHash(ring * 97 + k * 19 + seed, 10);

                    if (pick < 6)
                    {
                        // Clumped snowy alpine conifer forest stand (3-4 trees grouped naturally)!
                        int clusterN = 3 + (k % 2);
                        for (int ct = 0; ct < clusterN; ct++)
                        {
                            float ca = (ct / (float)clusterN) * (Mathf.PI * 2f) + k * 0.9f;
                            float cr = ct == 0 ? 0f : (4.2f + 5.6f * SceneryNoise.Hash(ring * 89 + k * 7 + ct, seed, 27));
                            float tx = px + Mathf.Cos(ca) * cr;
                            float tz = pz + Mathf.Sin(ca) * cr;
                            float ty = TrackTerrain.SampleHeight(tx, tz) - 0.35f;
                            float sc = 1.05f + 0.85f * SceneryNoise.Hash(ring * 53 + k * 5 + ct, seed, 29);
                            baker.Add(GlacierVolcanoMeshes.SnowConiferFar((k + ring + ct) % 3),
                                new Vector3(tx, ty, tz), Quaternion.Euler(0f, yaw + ct * 75f, 0f),
                                Vector3.one * sc, normalUpBias: 0.25f);
                        }
                    }
                    else if (pick < 8)
                    {
                        // Distant towering blue ice cliff / serac wall!
                        float sc = 1.65f + 1.25f * SceneryNoise.Hash(ring * 53 + k, seed, 37);
                        baker.Add((k & 1) == 0 ? GlacierVolcanoMeshes.BlueIceCliff(k % 4) : GlacierVolcanoMeshes.IceSerac(k % 3),
                            new Vector3(px, py - 0.3f, pz), Quaternion.Euler(0f, yaw, 0f),
                            Vector3.one * sc, normalUpBias: 0.08f);
                    }
                    else
                    {
                        // Exposed dark granite ridge poking through snowy slopes!
                        float sc = 1.60f + 1.30f * SceneryNoise.Hash(ring * 53 + k, seed, 43);
                        baker.Add(GlacierVolcanoMeshes.AlpineRockRidge(k % 3),
                            new Vector3(px, py - 0.2f, pz), Quaternion.Euler(0f, yaw, 0f),
                            Vector3.one * sc, normalUpBias: 0.08f);
                    }
                }
            }

            baker.Emit("GlacierPassChunk", detailRoot, mat, castShadows: false);
        }

        // =====================================================================================
        //  2. VOLCANO (Ember Ridge & Ash Battalion Tank Level)
        //     Black Basalt Columns, Blooming Lava Rivers/Pools, Crust Plates, Smoking Vents,
        //     Edge Tropical Jungle Contrast, Decorative Rope Bridge, Basalt-and-Glow Walls
        // =====================================================================================

        public static void DecorateVolcano(Transform root, TrackDefinition def, List<Vector3> centers, List<Vector3> rights)
        {
            if (root == null || def == null || centers == null || centers.Count < 8) return;

            var field = BiomePlaceUtil.GetOrBuildField(def, centers);
            int seed = BiomeWorldLayout.LayoutSeed(def);
            float half = def.Width * 0.5f;

            var layout = (TrackTerrain.CurrentVolcano.MainRiver.Points != null && TrackTerrain.CurrentVolcano.MainRiver.Points.Length >= 2)
                ? TrackTerrain.CurrentVolcano
                : BiomeWorldLayout.ComputeVolcanoLayout(field, centers, rights, seed);

            // Strictly ONE shared SceneryLit material + ONE shared blooming Glow material!
            Material sceneryMat  = MatFactory.Scenery(Color.white, 0f);
            Material lavaGlowMat = MatFactory.Glow(VolcanoLavaColor, VolcanoLavaIntensity);

            var shadowRoot = new GameObject("Volcano_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Volcano_Detail").transform;
            detailRoot.SetParent(root, false);
            var glowRoot   = new GameObject("Volcano_Glow").transform;
            glowRoot.SetParent(root, false);

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled visual-only walls: chunky black basalt blocks with blooming glowing lava cracks!
            BuildVolcanoWalls(root, shadowRoot, glowRoot, def, centers, rights, sceneryMat, lavaGlowMat, seed);

            // 2. Glowing lava rivers, floating cooled basalt crust plates, glowing pools, near-field pockets & rope bridge!
            BuildVolcanoLavaAndBridge(shadowRoot, detailRoot, glowRoot, def, layout, field, centers, rights, placed, sceneryMat, lavaGlowMat, seed + 101);

            // 3. Dramatic stepped hexagonal black basalt column clusters & jagged volcanic crags.
            BuildBasaltFormations(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 211);

            // 4. Smoking fumarole vents (dark cones + glowing ember throat + cheap static smoke plumes).
            BuildSmokingVents(shadowRoot, detailRoot, glowRoot, def, field, layout, centers, rights, placed, sceneryMat, lavaGlowMat, seed + 307);

            // 5. Lush tropical jungle patches around outer island edges (giant ferns & palms for vivid green contrast!).
            BuildVolcanoJunglePatches(shadowRoot, detailRoot, field, layout, placed, sceneryMat, seed + 409);

            // 6. Dense varied volcanic verge (0-15 m outside walls): basalt rubble, obsidian rocks, edge ferns.
            BuildVolcanoVerge(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 521);

            // 7. 4x4 chunk-baked outer basalt crags & distant island jungle palms for rich aerial silhouette.
            BuildVolcanoBackground(detailRoot, field, layout, half, sceneryMat, seed + 613);

            // 8. Dramatic jagged basalt caldera horizon + Monumental Hero Volcano Cone with glowing crater rim!
            SceneryHorizon.Build(root, def, field, sceneryMat);

            StaticBatchingUtility.Combine(shadowRoot.gameObject);
            StaticBatchingUtility.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(glowRoot.gameObject);
        }

        static void BuildVolcanoWalls(Transform root, Transform shadowRoot, Transform glowRoot, TrackDefinition def,
                                      List<Vector3> centers, List<Vector3> rights,
                                      Material sceneryMat, Material lavaGlowMat, int seed)
        {
            float half = def.Width * 0.5f;
            float baseWallH = Mathf.Clamp(def.WallHeight, 1.35f, 2.55f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -half);
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,  half);

            var basaltB = new SceneryMeshBuilder();
            var cracksB = new SceneryMeshBuilder();

            Color bDeep  = new Color(0.08f, 0.08f, 0.11f);
            Color bMid   = new Color(0.15f, 0.15f, 0.19f);
            Color bLight = new Color(0.28f, 0.28f, 0.34f);

            int n = centers.Count;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

                var cumLen = new float[n + 1];
                for (int i = 0; i < n; i++)
                    cumLen[i + 1] = cumLen[i] + Vector3.Distance(line[i], line[(i + 1) % n]);
                float totalLen = cumLen[n];

                // Build chunky irregular basalt blocks directly along the wall so EVERY cracked block gets
                // its own unique jagged branching random-walk crack (zero repeating patterns, zero H/ladder glyphs!).
                float cursorDist = 0f;
                int segCursor = 0;
                int blkIdx = 0;
                bool prevHadCrack = false;

                while (cursorDist < totalLen - 0.35f)
                {
                    int blkSeed = seed + side * 7919 + blkIdx * 173;
                    float blkLen = Mathf.Lerp(1.55f, 2.45f, SceneryNoise.Hash(blkIdx, blkSeed, 3));
                    float d1 = Mathf.Min(totalLen, cursorDist + blkLen);
                    if (totalLen - d1 < 0.75f) d1 = totalLen;

                    while (segCursor < n - 1 && cumLen[segCursor + 1] < cursorDist) segCursor++;

                    Vector3 p0 = DunesBeachDecorator.SamplePolylineAtDist(line, cumLen, cursorDist, segCursor);
                    Vector3 p1 = DunesBeachDecorator.SamplePolylineAtDist(line, cumLen, d1, segCursor);
                    Vector3 seg = p1 - p0;
                    float span = seg.magnitude;
                    cursorDist = d1;
                    blkIdx++;
                    if (span < 0.30f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z);
                    if (fwd.sqrMagnitude < 1e-4f) continue;
                    float horizSpan = fwd.magnitude;
                    fwd /= horizSpan;
                    Vector3 rawOut = BiomePlaceUtil.OutwardDir((p0 + p1) * 0.5f, centers[segCursor % n],
                        rights[segCursor % n], sideSign);
                    Vector3 outDir = Vector3.Cross(Vector3.up, fwd).normalized;
                    if (Vector3.Dot(outDir, rawOut) < 0f) outDir = -outDir;
                    Vector3 inNormal = -outDir;

                    // Chunky irregular basalt block height, thickness & subtle organic face offset.
                    float hMul = 0.86f + 0.30f * SceneryNoise.Hash(blkIdx, blkSeed, 11);
                    float blockH = baseWallH * hMul;
                    float halfThick = 0.36f + 0.08f * SceneryNoise.Hash(blkIdx, blkSeed, 17);
                    float outShift = 0.44f + (SceneryNoise.Hash(blkIdx, blkSeed, 23) - 0.5f) * 0.08f;

                    Vector3 mid = (p0 + p1) * 0.5f + outDir * outShift;
                    float botY = mid.y - 0.25f;
                    float topY = mid.y + blockH;

                    Color sideTop = (blkIdx % 3 == 0) ? bLight : ((blkIdx & 1) == 0 ? bMid : Color.Lerp(bDeep, bMid, 0.65f));
                    AddBasaltWallBlock(basaltB, mid, fwd, outDir, horizSpan * 0.5f + 0.04f, halfThick, botY, topY,
                        bDeep, sideTop, bLight);

                    // Sparse unique jagged branching lava cracks (~34% of blocks, never consecutive clumps, NEVER H/ladder glyphs!).
                    bool spawnCrack = !prevHadCrack && (SceneryNoise.Hash(blkIdx, blkSeed, 31) < 0.44f);
                    prevHadCrack = spawnCrack;
                    if (spawnCrack)
                    {
                        // Inner track-facing face origin at bottom-start corner of this block.
                        Vector3 innerFaceOrigin = mid - fwd * (horizSpan * 0.5f) - outDir * halfThick;
                        innerFaceOrigin.y = mid.y + 0.04f;
                        GlacierVolcanoMeshes.AddFaceJaggedCrackWalk(cracksB,
                            faceOrigin: innerFaceOrigin,
                            uAxis: fwd,
                            vAxis: Vector3.up,
                            faceNormal: inNormal,
                            uSpan: horizSpan,
                            vSpan: blockH - 0.08f,
                            seed: blkSeed + 503);

                        // Also add an independent crack on the outer face of half the cracked blocks for aerial/off-track views.
                        if (SceneryNoise.Hash(blkIdx, blkSeed, 41) > 0.50f)
                        {
                            Vector3 outerFaceOrigin = mid - fwd * (horizSpan * 0.5f) + outDir * halfThick;
                            outerFaceOrigin.y = mid.y + 0.04f;
                            GlacierVolcanoMeshes.AddFaceJaggedCrackWalk(cracksB,
                                faceOrigin: outerFaceOrigin,
                                uAxis: fwd,
                                vAxis: Vector3.up,
                                faceNormal: outDir,
                                uSpan: horizSpan,
                                vSpan: blockH - 0.08f,
                                seed: blkSeed + 997);
                        }
                    }
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("VolcanoBasaltWall", shadowRoot,
                basaltB.ToMesh("VolcanoBasaltWall"), sceneryMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);

            if (cracksB.TriangleCount > 0)
            {
                BiomePlaceUtil.PlaceSceneryMesh("VolcanoWallCracks", glowRoot,
                    cracksB.ToMesh("VolcanoWallCracks"), lavaGlowMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }
        }

        static void AddBasaltWallBlock(SceneryMeshBuilder b, Vector3 centerXZ, Vector3 fwd, Vector3 outDir,
                                       float halfLen, float halfThick, float botY, float topY,
                                       Color botCol, Color sideCol, Color topCol)
        {
            Vector3 c = new Vector3(centerXZ.x, 0f, centerXZ.z);
            Vector3 f = fwd * halfLen;
            Vector3 o = outDir * halfThick;
            Vector3 boxCenter = new Vector3(c.x, (botY + topY) * 0.5f, c.z);

            Vector3 b00 = c - f - o + Vector3.up * botY;
            Vector3 b10 = c + f - o + Vector3.up * botY;
            Vector3 b11 = c + f + o + Vector3.up * botY;
            Vector3 b01 = c - f + o + Vector3.up * botY;

            Vector3 t00 = c - f - o + Vector3.up * topY;
            Vector3 t10 = c + f - o + Vector3.up * topY;
            Vector3 t11 = c + f + o + Vector3.up * topY;
            Vector3 t01 = c - f + o + Vector3.up * topY;

            AddOutwardBoxQuad(b, b00, t00, t10, b10, boxCenter, botCol, sideCol, sideCol, botCol);
            AddOutwardBoxQuad(b, b11, t11, t01, b01, boxCenter, botCol, sideCol, sideCol, botCol);
            AddOutwardBoxQuad(b, b10, t10, t11, b11, boxCenter, botCol, botCol, botCol, botCol);
            AddOutwardBoxQuad(b, b01, t01, t00, b00, boxCenter, botCol, botCol, botCol, botCol);
            AddOutwardBoxQuad(b, t00, t01, t11, t10, boxCenter, topCol, topCol, topCol, topCol);
        }

        static void AddOutwardBoxQuad(SceneryMeshBuilder b, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
                                      Vector3 refCenter, Color c0, Color c1, Color c2, Color c3)
        {
            Vector3 faceC = (v0 + v1 + v2 + v3) * 0.25f;
            Vector3 n = Vector3.Cross(v1 - v0, v2 - v0);
            if (Vector3.Dot(n, faceC - refCenter) >= 0f)
                b.AddFlatQuad(v0, v1, v2, v3, c0, c1, c2, c3);
            else
                b.AddFlatQuad(v0, v3, v2, v1, c0, c3, c2, c1);
        }

        static void BuildVolcanoLavaAndBridge(Transform shadowRoot, Transform detailRoot, Transform glowRoot,
                                              TrackDefinition def, BiomeWorldLayout.VolcanoLayoutData layout, TrackField field,
                                              List<Vector3> centers, List<Vector3> rights,
                                              List<BiomeFootprint> placed, Material sceneryMat, Material lavaGlowMat, int seed)
        {
            // 1. Main winding glowing lava river + floating cooled basalt crust plates!
            if (layout.MainRiver.Points != null && layout.MainRiver.Points.Length >= 2)
            {
                Mesh glowRiver = GlacierVolcanoMeshes.BuildLavaRiverMesh(layout.MainRiver);
                BiomePlaceUtil.PlaceSceneryMesh("LavaRiverMain", glowRoot, glowRiver, lavaGlowMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                Mesh crustRiver = GlacierVolcanoMeshes.BuildLavaRiverCrustMesh(layout.MainRiver, seed + 17);
                BiomePlaceUtil.PlaceSceneryMesh("LavaRiverMainCrust", detailRoot, crustRiver, sceneryMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                // Decorative catenary ROPE BRIDGE spanning the main glowing lava channel right beside the track!
                int brIdx = layout.MainRiver.BridgePointIndex;
                if (brIdx >= 1 && brIdx < layout.MainRiver.Points.Length - 1)
                {
                    Vector3 brCenter = layout.MainRiver.Points[brIdx];
                    Vector3 riverTang = layout.MainRiver.Points[brIdx + 1] - layout.MainRiver.Points[brIdx - 1];
                    riverTang.y = 0f;
                    if (riverTang.sqrMagnitude < 0.01f) riverTang = Vector3.forward;
                    riverTang.Normalize();
                    Vector3 across = Vector3.Cross(Vector3.up, riverTang).normalized;

                    Vector3 endA = brCenter - across * (GlacierVolcanoMeshes.RopeBridgeSpan * 0.5f);
                    Vector3 endB = brCenter + across * (GlacierVolcanoMeshes.RopeBridgeSpan * 0.5f);

                    if (field.IsClearOfRoad(endA, field.HalfWidth + 4.5f)
                        && field.IsClearOfRoad(endB, field.HalfWidth + 4.5f))
                    {
                        float bankY = Mathf.Max(brCenter.y - 0.15f,
                            Mathf.Min(TrackTerrain.SampleHeight(endA.x, endA.z), TrackTerrain.SampleHeight(endB.x, endB.z)));
                        Vector3 bridgePos = new Vector3(brCenter.x, bankY - 1.15f, brCenter.z);
                        Quaternion bridgeRot = Quaternion.LookRotation(across, Vector3.up);

                        var bridge = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                            GlacierVolcanoMeshes.VolcanoRopeBridge(), sceneryMat,
                            bridgePos, bridgeRot, Vector3.one, castShadows: true);
                        // Solid colliders on the two basalt end abutments (span stays cleanly off-road).
                        BiomePlaceUtil.AddSimpleBoxCollider(bridge, new Vector3(0f, 0.5f, -7.8f), new Vector3(4.2f, 4.2f, 2.8f));
                        BiomePlaceUtil.AddSimpleBoxCollider(bridge, new Vector3(0f, 0.5f,  7.8f), new Vector3(4.2f, 4.2f, 2.8f));
                        placed.Add(new BiomeFootprint(endA.x, endA.z, 5.5f));
                        placed.Add(new BiomeFootprint(endB.x, endB.z, 5.5f));
                    }
                }
            }

            // 2. Second glowing lava river along the opposite infield flank + cooled crust plates!
            if (layout.SecondRiver.Points != null && layout.SecondRiver.Points.Length >= 2)
            {
                Mesh glowRiver2 = GlacierVolcanoMeshes.BuildLavaRiverMesh(layout.SecondRiver);
                BiomePlaceUtil.PlaceSceneryMesh("LavaRiverSecond", glowRoot, glowRiver2, lavaGlowMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                Mesh crustRiver2 = GlacierVolcanoMeshes.BuildLavaRiverCrustMesh(layout.SecondRiver, seed + 53);
                BiomePlaceUtil.PlaceSceneryMesh("LavaRiverSecondCrust", detailRoot, crustRiver2, sceneryMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }

            // 3. Glowing magma pools + floating dark cooled crust plates + jagged basalt rim crags!
            if (layout.LavaPools != null)
            {
                for (int pIdx = 0; pIdx < layout.LavaPools.Count; pIdx++)
                {
                    var pool = layout.LavaPools[pIdx];
                    int pSeed = seed + 101 + pIdx * 41;

                    Mesh lavaDisc = DunesBeachMeshes.BuildBasinWaterMesh(pool, pSeed);
                    BiomePlaceUtil.PlaceSceneryMesh("LavaPoolGlow", glowRoot, lavaDisc, lavaGlowMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                    Mesh crustIslands = GlacierVolcanoMeshes.BuildLavaPoolCrustMesh(pool, pSeed);
                    BiomePlaceUtil.PlaceSceneryMesh("LavaPoolCrust", detailRoot, crustIslands, sceneryMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                    // Jagged dark basalt boulders & column rims hugging each molten lava caldera.
                    int rimRocks = 6;
                    for (int r = 0; r < rimRocks; r++)
                    {
                        float a = (r / (float)rimRocks) * (Mathf.PI * 2f) + SceneryNoise.Hash(r, pSeed, 7) * 0.4f;
                        Vector3 pos = BiomeWorldLayout.BasinWorldPoint(pool,
                            Mathf.Cos(a) * pool.RadiusX * 1.15f,
                            Mathf.Sin(a) * pool.RadiusZ * 1.15f, 0f);
                        if (!field.IsClearOfRoad(pos, field.HalfWidth + 6.5f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                        if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 2.8f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.25f;
                        float yaw = SceneryNoise.Hash(r, pSeed, 13) * 360f;
                        float sc = 0.85f + 0.55f * SceneryNoise.Hash(r, pSeed, 19);

                        if ((r & 1) == 0)
                        {
                            var col = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                                GlacierVolcanoMeshes.BasaltColumnCluster((pIdx + r) % 4), sceneryMat,
                                pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * (sc * 0.72f), castShadows: true);
                            BiomePlaceUtil.AddSimpleBoxCollider(col, new Vector3(0f, 2.4f, 0f), new Vector3(3.4f, 4.8f, 3.4f));
                            placed.Add(new BiomeFootprint(pos.x, pos.z, 3.0f));
                        }
                        else
                        {
                            BiomePlaceUtil.PlaceSceneryMesh("VolcanoRimRock", detailRoot,
                                GlacierVolcanoMeshes.BasaltSpireRock(r % 4), sceneryMat,
                                pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                    }
                }
            }

            // 4. Compact near-field glowing lava pockets cradled in dark obsidian rocks right beside the road!
            //    Gives immediate molten contrast in Views 1, 2 & 3 without touching track clearance.
            int n = centers.Count;
            float half = def.Width * 0.5f;
            int nearPoolCount = 14;
            for (int np = 0; np < nearPoolCount; np++)
            {
                int wp = ((np * n) / nearPoolCount + 8) % n;
                int side = (np & 1) == 0 ? 1 : -1;
                float off = half + 6.6f + SceneryNoise.Hash(np, seed, 61) * 7.8f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(pos, half + 5.2f) || !field.IsClearOfShortcut(pos, 6.0f)) continue;
                if (IsInsideVolcanoLava(layout, pos.x, pos.z, 3.0f)) continue;
                if (BiomeWorldLayout.SampleJunglePatchFactor(layout.JunglePatches, pos.x, pos.z, layout.Seed) > 0.35f) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 4.4f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.04f;
                float yaw = SceneryNoise.Hash(np, seed, 67) * 360f;
                float sc = 0.88f + 0.44f * SceneryNoise.Hash(np, seed, 71);
                int pVar = np % 3;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

                BiomePlaceUtil.PlaceSceneryMesh("NearLavaPoolRim", detailRoot,
                    GlacierVolcanoMeshes.NearFieldLavaPoolRim(pVar), sceneryMat,
                    pos, rot, Vector3.one * sc, castShadows: false);
                BiomePlaceUtil.PlaceSceneryMesh("NearLavaPoolGlow", glowRoot,
                    GlacierVolcanoMeshes.NearFieldLavaPoolGlow(pVar), lavaGlowMat,
                    pos, rot, Vector3.one * sc, castShadows: false);
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.2f * sc));
            }
        }

        static void BuildBasaltFormations(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                          TrackField field, BiomeWorldLayout.VolcanoLayoutData layout,
                                          List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                          Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // Iconic stepped hexagonal black basalt organ-pipe column cliffs across infield & outer flats!
            int clusterSlots = 32;
            for (int k = 0; k < clusterSlots; k++)
            {
                int wp = ((k * n) / clusterSlots + 5) % n;
                int side = (k & 1) == 0 ? 1 : -1;
                float off = half + 15.5f + SceneryNoise.Hash(k, seed, 5) * 36f;
                Vector3 basePos = centers[wp] + rights[wp] * (side * off);

                if (!field.IsClearOfRoad(basePos, half + 11.5f) || !field.IsClearOfShortcut(basePos, 11.0f)) continue;
                if (IsInsideVolcanoLava(layout, basePos.x, basePos.z, 5.5f)) continue;
                if (BiomeWorldLayout.SampleJunglePatchFactor(layout.JunglePatches, basePos.x, basePos.z, layout.Seed) > 0.55f) continue;
                if (!BiomePlaceUtil.HasSpace(placed, basePos.x, basePos.z, 6.5f)) continue;

                int count = 1 + (k % 2);
                for (int cIdx = 0; cIdx < count; cIdx++)
                {
                    float a = cIdx * 2.4f + SceneryNoise.Hash(k * 7 + cIdx, seed, 11) * 1.5f;
                    float r = cIdx == 0 ? 0f : (5.2f + 2.5f * SceneryNoise.Hash(k * 7 + cIdx, seed, 17));
                    Vector3 pos = basePos + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    if (!field.IsClearOfRoad(pos, half + 10.5f) || IsInsideVolcanoLava(layout, pos.x, pos.z, 4.0f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.35f;
                    float yaw = SceneryNoise.Hash(k * 7 + cIdx, seed, 23) * 360f;
                    float sc = (cIdx == 0 ? 1.15f : 0.78f) + 0.65f * SceneryNoise.Hash(k * 7 + cIdx, seed, 29);

                    var basalt = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                        GlacierVolcanoMeshes.BasaltColumnCluster((k + cIdx) % 4), mat,
                        pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(basalt, new Vector3(0f, 3.4f, 0f), new Vector3(4.6f, 6.8f, 4.6f));
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 3.8f * sc));
                }
            }
        }

        static void BuildSmokingVents(Transform shadowRoot, Transform detailRoot, Transform glowRoot, TrackDefinition def,
                                      TrackField field, BiomeWorldLayout.VolcanoLayoutData layout,
                                      List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                      Material sceneryMat, Material lavaGlowMat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // 28 volcanic fumarole & high-contrast steam vents (14 near-field along the road + 14 midground)
            // alternating pale geothermal steam plumes & dark ash plumes for dramatic near-field contrast!
            int ventSlots = 28;
            for (int k = 0; k < ventSlots; k++)
            {
                bool nearField = (k < 14);
                int slotIdx = nearField ? k : (k - 14);
                int wp = ((slotIdx * n) / 14 + (nearField ? 7 : 13)) % n;
                int side = nearField ? ((k & 1) == 0 ? -1 : 1) : ((k % 3 == 0) ? -1 : 1);
                float off = nearField
                    ? (half + 7.2f + SceneryNoise.Hash(k, seed, 5) * 8.5f)
                    : (half + 16.5f + SceneryNoise.Hash(k, seed, 5) * 26f);
                Vector3 pos = centers[wp] + rights[wp] * (side * off);

                float roadPad = nearField ? (half + 6.0f) : (half + 9.5f);
                if (!field.IsClearOfRoad(pos, roadPad) || !field.IsClearOfShortcut(pos, 7.5f)) continue;
                if (IsInsideVolcanoLava(layout, pos.x, pos.z, 3.0f)) continue;
                if (BiomeWorldLayout.SampleJunglePatchFactor(layout.JunglePatches, pos.x, pos.z, layout.Seed) > 0.42f) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, nearField ? 4.4f : 5.2f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.22f;
                float yaw = SceneryNoise.Hash(k, seed, 11) * 360f;
                int varIdx = k % 2;
                float sc = nearField
                    ? (0.76f + 0.34f * SceneryNoise.Hash(k, seed, 17))
                    : (0.94f + 0.46f * SceneryNoise.Hash(k, seed, 17));
                float coneTopY = (varIdx == 0 ? 2.65f : 3.20f) * sc;

                var cone = BiomePlaceUtil.PlaceSceneryMesh("ChocolateRock", shadowRoot,
                    GlacierVolcanoMeshes.SmokingVentCone(varIdx), sceneryMat,
                    pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                BiomePlaceUtil.AddSimpleBoxCollider(cone, new Vector3(0f, 1.4f, 0f), new Vector3(3.8f, 2.8f, 3.8f));
                placed.Add(new BiomeFootprint(pos.x, pos.z, 3.4f * sc));

                // Glowing ember throat recessed inside the fumarole crater!
                BiomePlaceUtil.PlaceSceneryMesh("VentEmber", glowRoot,
                    GlacierVolcanoMeshes.VentThroatGlow(), lavaGlowMat,
                    pos + Vector3.up * (coneTopY - 0.28f * sc), Quaternion.identity,
                    Vector3.one * sc, castShadows: false);

                // Near-field vents favour bright pale geothermal steam plumes that pop starkly against dark basalt!
                bool useSteam = nearField ? ((k % 3) != 2) : ((k & 1) == 0);
                Mesh plumeMesh = useSteam
                    ? GlacierVolcanoMeshes.SteamVentPlume(k % 3)
                    : GlacierVolcanoMeshes.StaticSmokePlume(k % 3);
                BiomePlaceUtil.PlaceSceneryMesh(useSteam ? "SteamPlume" : "SmokePlume", detailRoot,
                    plumeMesh, sceneryMat,
                    pos + Vector3.up * (coneTopY - 0.12f), Quaternion.Euler(0f, yaw * 0.5f, 0f),
                    Vector3.one * (sc * (useSteam ? 1.25f : 1.15f)), castShadows: false);
            }
        }

        static void BuildVolcanoJunglePatches(Transform shadowRoot, Transform detailRoot, TrackField field,
                                              BiomeWorldLayout.VolcanoLayoutData layout, List<BiomeFootprint> placed,
                                              Material mat, int seed)
        {
            if (layout.JunglePatches == null) return;
            float half = field.HalfWidth;

            // Vivid tropical jungle pockets at the island edges (leaning palms + giant emerald-lime ferns!)
            // creating dramatic vibrant green contrast against black volcanic basalt & glowing orange-red lava!
            for (int jIdx = 0; jIdx < layout.JunglePatches.Count; jIdx++)
            {
                var patch = layout.JunglePatches[jIdx];
                int pSeed = seed + jIdx * 71;

                // 7-9 outward-leaning tropical coconut palms clustering in each outer volcanic-island jungle patch!
                int palmCount = 7 + (jIdx % 3);
                for (int p = 0; p < palmCount; p++)
                {
                    float a = (p / (float)palmCount) * (Mathf.PI * 2f) + SceneryNoise.Hash(p, pSeed, 5) * 0.35f;
                    float r = Mathf.Max(3.4f, patch.Radius * (0.24f + 0.64f * SceneryNoise.Hash(p, pSeed, 11)));
                    Vector3 radialOut = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 pos = patch.Center + radialOut * r;

                    if (!field.IsClearOfRoad(pos, half + 8.5f) || !field.IsClearOfShortcut(pos, 8.0f)) continue;
                    if (IsInsideVolcanoLava(layout, pos.x, pos.z, 8.0f)) continue;
                    if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.3f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.18f;
                    float yawJit = (SceneryNoise.Hash(p, pSeed, 17) - 0.5f) * 26f;
                    Quaternion palmRot = Quaternion.LookRotation(radialOut, Vector3.up) * Quaternion.Euler(0f, yawJit, 0f);
                    float sc = 0.96f + 0.52f * SceneryNoise.Hash(p, pSeed, 23);

                    var palm = BiomePlaceUtil.PlaceSceneryMesh("Trunk", shadowRoot,
                        DunesBeachMeshes.BeachCoconutPalm((jIdx + p) % 4), mat,
                        pos, palmRot, Vector3.one * sc, castShadows: true);
                    BiomePlaceUtil.AddSimpleCapsuleCollider(palm, new Vector3(0f, 3.8f, 0f), 0.45f, 7.6f);
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 3.1f));
                }

                // 16 lush giant tropical ferns + jungle undergrowth blanketing each jungle patch floor!
                int fernCount = LightWorldHelper.IsLight ? 7 : 16;
                for (int f = 0; f < fernCount; f++)
                {
                    float a = (f / (float)fernCount) * (Mathf.PI * 2f) + SceneryNoise.Hash(f, pSeed, 31) * 0.4f;
                    float r = patch.Radius * (0.12f + 0.85f * SceneryNoise.Hash(f, pSeed, 37));
                    Vector3 pos = patch.Center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    if (!field.IsClearOfRoad(pos, half + 5.0f) || IsInsideVolcanoLava(layout, pos.x, pos.z, 5.5f)) continue;

                    pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                    float yaw = SceneryNoise.Hash(f, pSeed, 43) * 360f;
                    float sc = 0.92f + 0.72f * SceneryNoise.Hash(f, pSeed, 47);

                    Mesh foliageMesh = (f % 4) != 3
                        ? GlacierVolcanoMeshes.VolcanoGiantFern(f % 3)
                        : FoliageMeshes.Fern(f % 3);
                    BiomePlaceUtil.PlaceSceneryMesh("VolcanoJungleFern", detailRoot, foliageMesh, mat,
                        pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                }
            }
        }

        static void BuildVolcanoVerge(Transform shadowRoot, Transform detailRoot, TrackDefinition def,
                                      TrackField field, BiomeWorldLayout.VolcanoLayoutData layout,
                                      List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                      Material mat, int seed)
        {
            int n = centers.Count;
            float half = def.Width * 0.5f;

            // Dense varied volcanic verge 2.5 - 15 m outside basalt walls: obsidian rocks, crust shards, tough ferns!
            for (int i = 0; i < n; i += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int items = LightWorldHelper.IsLight ? 1 : (2 + BiomePlaceUtil.ModHash(i * 19 + side + seed, 2));
                    for (int m = 0; m < items; m++)
                    {
                        float off = half + 2.8f + SceneryNoise.Hash(i * 13 + m, seed + side * 41, 5) * 12.0f;
                        float along = (SceneryNoise.Hash(i * 13 + m, seed + side * 41, 11) - 0.5f) * 4.5f;
                        Vector3 fwd = centers[(i + 1) % n] - centers[i];
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();

                        Vector3 pos = centers[i] + rights[i] * (side * off) + fwd * along;
                        if (!field.IsClearOfRoad(pos, half + 2.4f) || !field.IsClearOfShortcut(pos, 3.8f)) continue;
                        if (IsInsideVolcanoLava(layout, pos.x, pos.z, 1.5f)) continue;

                        pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                        float yaw = SceneryNoise.Hash(i * 13 + m, seed + side * 41, 17) * 360f;
                        float jungleF = BiomeWorldLayout.SampleJunglePatchFactor(layout.JunglePatches, pos.x, pos.z, layout.Seed);

                        if (jungleF > 0.18f || (m == 0 && (i % 7 == 0)))
                        {
                            // Vivid tropical giant fern poking up from dark volcanic soil!
                            float sc = 0.65f + 0.55f * SceneryNoise.Hash(i * 13 + m, seed, 23);
                            BiomePlaceUtil.PlaceSceneryMesh("VolcanoVergeFern", detailRoot,
                                GlacierVolcanoMeshes.VolcanoGiantFern((i + m) % 3), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else if (BiomePlaceUtil.ModHash(i * 29 + m * 11 + seed, 5) < 3)
                        {
                            // High-contrast jagged dark obsidian basalt spire rock right beside the lighter ash verge!
                            float sc = 0.85f + 0.85f * SceneryNoise.Hash(i * 13 + m, seed, 29);
                            BiomePlaceUtil.PlaceSceneryMesh("BasaltVergeRock", detailRoot,
                                GlacierVolcanoMeshes.BasaltSpireRock((i + m) % 4), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else if (off > half + 6.5f && (i % 6 == 0) && m == 0 && BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.4f))
                        {
                            // Low dark hexagonal basalt stub cluster anchoring the near-field shoulder!
                            float sc = 0.44f + 0.22f * SceneryNoise.Hash(i * 13 + m, seed, 33);
                            var stub = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                                GlacierVolcanoMeshes.BasaltColumnCluster((i + m) % 4), mat, pos - Vector3.up * 0.15f,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                            BiomePlaceUtil.AddSimpleBoxCollider(stub, new Vector3(0f, 1.8f, 0f), new Vector3(3.2f, 3.6f, 3.2f));
                            placed.Add(new BiomeFootprint(pos.x, pos.z, 2.8f));
                        }
                        else
                        {
                            // Cooled scorched lava slab resting on dark volcanic ash.
                            float sc = 0.82f + 0.65f * SceneryNoise.Hash(i * 13 + m, seed, 37);
                            BiomePlaceUtil.PlaceSceneryMesh("BasaltSlab", detailRoot,
                                GlacierVolcanoMeshes.CooledLavaCrustPlate((i + m) % 3), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                    }
                }
            }
        }

        static void BuildVolcanoBackground(Transform detailRoot, TrackField field,
                                           BiomeWorldLayout.VolcanoLayoutData layout, float half, Material mat, int seed)
        {
            float minX = field.TrackMin.x - 280f;
            float maxX = field.TrackMax.x + 280f;
            float minZ = field.TrackMin.z - 280f;
            float maxZ = field.TrackMax.z + 280f;
            var baker = new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            int rings = LightWorldHelper.IsLight ? 3 : 4;
            float baseRx = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float baseRz = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            for (int ring = 0; ring < rings; ring++)
            {
                float rDist = 60f + ring * 48f;
                int count = 26 + ring * 10;
                for (int k = 0; k < count; k++)
                {
                    float ang = (k / (float)count) * (Mathf.PI * 2f) + ring * 0.33f
                        + (SceneryNoise.Hash(ring * 67 + k, seed, 5) - 0.5f) * 0.14f;
                    float px = field.TrackMid.x + Mathf.Cos(ang) * (baseRx + rDist) * (0.90f + 0.20f * SceneryNoise.Hash(ring, k, seed + 11));
                    float pz = field.TrackMid.z + Mathf.Sin(ang) * (baseRz + rDist) * (0.90f + 0.20f * SceneryNoise.Hash(ring, k, seed + 17));

                    if (!field.IsClearOfRoad(new Vector3(px, 0f, pz), half + 38f)) continue;
                    if (IsInsideVolcanoLava(layout, px, pz, 8f)) continue;

                    float py = TrackTerrain.SampleHeight(px, pz) - 0.40f;
                    float yaw = SceneryNoise.Hash(ring * 47 + k, seed, 23) * 360f;
                    float jungleF = BiomeWorldLayout.SampleJunglePatchFactor(layout.JunglePatches, px, pz, layout.Seed);

                    // Outer jungle fringe pockets get distant palms & giant ferns; volcanic flats get dramatic basalt columns!
                    if (jungleF > 0.10f || (ring >= 2 && (k % 5 == 0)))
                    {
                        float sc = 1.25f + 0.75f * SceneryNoise.Hash(ring * 47 + k, seed, 29);
                        baker.Add(DunesBeachMeshes.BeachCoconutPalm((k + ring) % 4),
                            new Vector3(px, py, pz), Quaternion.Euler(0f, yaw, 0f),
                            Vector3.one * sc, normalUpBias: 0.16f);
                        baker.Add(GlacierVolcanoMeshes.VolcanoGiantFern(k % 3),
                            new Vector3(px + 2.5f, py, pz - 2.0f), Quaternion.Euler(0f, yaw + 40f, 0f),
                            Vector3.one * (sc * 1.1f), normalUpBias: 0.25f);
                    }
                    else
                    {
                        float sc = 1.55f + 1.45f * SceneryNoise.Hash(ring * 47 + k, seed, 37);
                        baker.Add(GlacierVolcanoMeshes.BasaltColumnFar((k + ring) % 3),
                            new Vector3(px, py - 0.3f, pz), Quaternion.Euler(0f, yaw, 0f),
                            Vector3.one * sc, normalUpBias: 0.08f);
                    }
                }
            }

            baker.Emit("VolcanoIslandChunk", detailRoot, mat, castShadows: false);
        }

        static bool IsInsideVolcanoLava(BiomeWorldLayout.VolcanoLayoutData layout, float x, float z, float pad)
        {
            if (BiomeWorldLayout.IsNearLavaRiver(layout.MainRiver, x, z, pad)) return true;
            if (BiomeWorldLayout.IsNearLavaRiver(layout.SecondRiver, x, z, pad)) return true;
            if (BiomePlaceUtil.IsInsideAnyBasin(layout.LavaPools, x, z, pad)) return true;
            return false;
        }
    }
}
