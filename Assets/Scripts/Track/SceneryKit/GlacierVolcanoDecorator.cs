using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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

        struct SmokeCandidate
        {
            public Vector3 Pos;
            public float Height;
            public float Width;
            public Color Colour;
            public float Speed;
            public int Seed;
            public float DistToTrack;
        }

        struct LampCandidate
        {
            public Vector3 Pos;
            public Color Colour;
            public float Radius;
            public int Priority;
            public float RoadDist;
        }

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

            bool real = SceneryMeshBuilder.BakeSurfaces;
            Material sceneryMat = MatFactory.Scenery(Color.white, 0f);
            // Crisp mirror-blue frozen alpine lake ice in 1.3; real mode uses photo Ice surface on sceneryMat.
            Material iceLakeMat = real ? sceneryMat : MatFactory.Solid(new Color(0.54f, 0.84f, 0.97f), 0.92f, 0.08f);
            Material hutGlowMat = real ? RealLook.Glow(new Color(1.00f, 0.76f, 0.36f), 1.95f) : null;

            var shadowRoot = new GameObject("Glacier_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Glacier_Detail").transform;
            detailRoot.SetParent(root, false);
            var lakesRoot  = new GameObject("Glacier_Lakes").transform;
            lakesRoot.SetParent(root, false);
            Transform glowRoot = null;
            Transform smokeRoot = null;
            List<SmokeCandidate> smokeCandidates = null;
            if (real)
            {
                glowRoot = new GameObject("Glacier_Glow").transform;
                glowRoot.SetParent(root, false);
                smokeRoot = new GameObject("Glacier_Smoke").transform;
                smokeRoot.SetParent(root, false);
                smokeCandidates = new List<SmokeCandidate>(12);
            }

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled visual-only alpine wooden ski-fence walls with banked outer snow pillows!
            BuildGlacierWalls(root, shadowRoot, def, centers, rights, sceneryMat, seed);

            // 2. Frozen alpine lake patches with frosted snow rims, surface crack glints & shoreline accents.
            BuildFrozenLakes(shadowRoot, detailRoot, lakesRoot, layout, field, placed, sceneryMat, iceLakeMat, seed + 101);

            // 5. Cozy log alpine huts with snowy roofs & chimney smoke (RealSmoke.Plume + HeadLights.AddLamp in real mode)!
            BuildAlpineHuts(shadowRoot, detailRoot, glowRoot, smokeCandidates, def, field, layout, centers, rights, placed, sceneryMat, hutGlowMat, seed + 211);

            // 6. Roadside & infield blue ice cliffs, jagged seracs, alpine rock outcrops & ice crystals!
            BuildGlacierIceAndRock(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 307);

            // 7. Clustered snow-covered conifer forests across roadsides, slopes & infield!
            BuildGlacierConiferGroves(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 409);

            // 8. Dense varied snowy verge & wind-carved infield snowdrifts!
            BuildGlacierVerge(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 521);

            // Real-only collider-free micro details: banked snowdrifts, ski tracks, footprints & warm trail lanterns.
            if (real)
            {
                BuildGlacierRealDetails(detailRoot, glowRoot, def, field, layout, centers, rights, placed, sceneryMat, hutGlowMat, seed + 919);
                EmitNearestSmokePlumes(smokeRoot, smokeCandidates, maxCount: 10);
            }

            // 7. 4x4 chunk-baked snowy alpine slopes, far conifer forest & jagged blue ice seracs.
            BuildGlacierBackground(detailRoot, field, layout, half, sceneryMat, seed + 613);

            // 8. Distant jagged snowy alpine peak horizon ring.
            SceneryHorizon.Build(root, def, field, sceneryMat);

            RealGround.Combine(shadowRoot.gameObject);
            RealGround.Combine(detailRoot.gameObject);
            if (glowRoot != null)
                StaticBatchingUtility.Combine(glowRoot.gameObject);
        }

        static GameObject PlaceMesh(string name, Transform parent, Mesh mesh, Material mat,
                                    Vector3 pos, Quaternion rot, Vector3 scale, bool castShadows)
        {
            var go = BiomePlaceUtil.PlaceSceneryMesh(name, parent, mesh, mat, pos, rot, scale, castShadows);
            if (SceneryMeshBuilder.BakeSurfaces && mesh != null)
            {
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) RealMesh.SetMaterials(mr, mesh, mat);
            }
            return go;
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

                // Mirror-blue glossy frozen lake ice sheet in 1.3; photo Ice surface sheet in real mode.
                Mesh iceSheet = SceneryMeshBuilder.BakeSurfaces
                    ? GlacierVolcanoMeshes.BuildFrozenLakeIceReal(lake, lakeSeed)
                    : DunesBeachMeshes.BuildBasinWaterMesh(lake, lakeSeed);
                PlaceMesh("FrozenLakeIce", lakesRoot, iceSheet, iceLakeMat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                Mesh frostDetails = GlacierVolcanoMeshes.BuildFrozenLakeDetailsMesh(lake, lakeSeed);
                PlaceMesh("FrozenLakeDetails", detailRoot, frostDetails, sceneryMat,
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
                        var tree = PlaceMesh("Trunk", shadowRoot,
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

        static void BuildAlpineHuts(Transform shadowRoot, Transform detailRoot, Transform glowRoot,
                                    List<SmokeCandidate> smokeCandidates, TrackDefinition def,
                                    TrackField field, BiomeWorldLayout.GlacierLayoutData layout,
                                    List<Vector3> centers, List<Vector3> rights, List<BiomeFootprint> placed,
                                    Material mat, Material hutGlowMat, int seed)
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
                PlaceAlpineHutWithSmoke(shadowRoot, detailRoot, glowRoot, smokeCandidates, centers, field, layout, placed, mat, hutGlowMat, pos, yaw, sc, k % 2, half, seed + k * 53);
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
                    PlaceAlpineHutWithSmoke(shadowRoot, detailRoot, glowRoot, smokeCandidates, centers, field, layout, placed, mat, hutGlowMat, hPos, yaw, 1.18f, lh % 2, half, seed + 901 + lh * 47);
                    placedLakeHuts++;
                }
            }
        }

        static void PlaceAlpineHutWithSmoke(Transform shadowRoot, Transform detailRoot, Transform glowRoot,
                                            List<SmokeCandidate> smokeCandidates, List<Vector3> centers, TrackField field,
                                            BiomeWorldLayout.GlacierLayoutData layout, List<BiomeFootprint> placed,
                                            Material mat, Material hutGlowMat, Vector3 pos, float yaw, float sc, int hutVar, float half, int seed)
        {
            pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.14f;
            Quaternion hutRot = Quaternion.Euler(0f, yaw, 0f);

            var hut = PlaceMesh("ChocolateRock", shadowRoot,
                GlacierVolcanoMeshes.AlpineLogHut(hutVar), mat, pos,
                hutRot, Vector3.one * sc, castShadows: true);
            BiomePlaceUtil.AddSimpleBoxCollider(hut, new Vector3(0f, 2.5f, 0f), new Vector3(6.6f, 5.0f, 6.2f));
            placed.Add(new BiomeFootprint(pos.x, pos.z, 6.8f));

            Vector3 chimTop = pos + hutRot * (GlacierVolcanoMeshes.AlpineHutChimneyLocalTop(hutVar) * sc);
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                if (glowRoot != null && hutGlowMat != null)
                {
                    BiomePlaceUtil.PlaceSceneryMesh("AlpineHutWindowGlow", glowRoot,
                        GlacierVolcanoMeshes.AlpineHutWindowGlow(hutVar), hutGlowMat, pos,
                        hutRot, Vector3.one * sc, castShadows: false);
                }

                // Warm lamp lighting spilling from the cabin front windows & porch lantern!
                float hd = (hutVar == 0 ? 4.8f : 5.2f) * 0.5f;
                Vector3 porchLampPos = pos + hutRot * (new Vector3(0f, 2.35f, hd + 1.05f) * sc);
                HeadLights.AddLamp(porchLampPos, new Color(1.00f, 0.72f, 0.34f, 1f), 10.5f * sc);

                // Replace static smoke cube mesh with RealSmoke.Plume candidate (emitted <= 10 nearest to track).
                if (smokeCandidates != null)
                {
                    smokeCandidates.Add(new SmokeCandidate
                    {
                        Pos = chimTop + Vector3.up * (0.20f * sc),
                        Height = 9.0f * sc,
                        Width = 1.45f * sc,
                        Colour = new Color(0.84f, 0.87f, 0.90f, 1f),
                        Speed = 1.05f,
                        Seed = seed,
                        DistToTrack = MinDistToCenters(chimTop, centers)
                    });
                }
            }
            else
            {
                // 1.3 Light/Classic path: unchanged static woodsmoke mesh!
                BiomePlaceUtil.PlaceSceneryMesh("AlpineHutSmoke", detailRoot,
                    GlacierVolcanoMeshes.AlpineChimneySmoke(seed % 3), mat, chimTop,
                    Quaternion.Euler(0f, 52f + (SceneryNoise.Hash(seed, 5, 11) - 0.5f) * 28f, 0f),
                    Vector3.one * (sc * 1.15f), castShadows: false);
            }

            // Tuck 3 sheltering snowy conifers & a wind-sculpted snowdrift behind each chalet!
            for (int t = 0; t < 3; t++)
            {
                float ta = (yaw + (t == 0 ? 126f : (t == 1 ? -132f : 176f))) * Mathf.Deg2Rad;
                float tr = t == 2 ? 7.6f : 6.4f;
                Vector3 tPos = pos + new Vector3(Mathf.Sin(ta), 0f, Mathf.Cos(ta)) * tr;
                if (!field.IsClearOfRoad(tPos, half + 6.5f) || BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, tPos.x, tPos.z, 2.2f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, tPos.x, tPos.z, 2.5f)) continue;
                tPos.y = TrackTerrain.SampleHeight(tPos.x, tPos.z) - 0.16f;
                var tree = PlaceMesh("Trunk", shadowRoot,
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

                var tree = PlaceMesh("Trunk", shadowRoot,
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
                            var sap = PlaceMesh("Trunk", shadowRoot,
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
            bool real = SceneryMeshBuilder.BakeSurfaces;
            var baker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);
            var realBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, grid: 4) : null;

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
                            Mesh treeM = GlacierVolcanoMeshes.SnowConiferFar((k + ring + ct) % 3);
                            if (real)
                                realBaker.Add(treeM, new Vector3(tx, ty, tz), Quaternion.Euler(0f, yaw + ct * 75f, 0f), Vector3.one * sc, GroundFit.Root);
                            else
                                baker.Add(treeM, new Vector3(tx, ty, tz), Quaternion.Euler(0f, yaw + ct * 75f, 0f), Vector3.one * sc, normalUpBias: 0.25f);
                        }
                    }
                    else if (pick < 8)
                    {
                        // Distant towering blue ice cliff / serac wall!
                        float sc = 1.65f + 1.25f * SceneryNoise.Hash(ring * 53 + k, seed, 37);
                        Mesh iceM = (k & 1) == 0 ? GlacierVolcanoMeshes.BlueIceCliff(k % 4) : GlacierVolcanoMeshes.IceSerac(k % 3);
                        if (real)
                            realBaker.Add(iceM, new Vector3(px, py - 0.3f, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, GroundFit.Root);
                        else
                            baker.Add(iceM, new Vector3(px, py - 0.3f, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.08f);
                    }
                    else
                    {
                        // Exposed dark granite ridge poking through snowy slopes!
                        float sc = 1.60f + 1.30f * SceneryNoise.Hash(ring * 53 + k, seed, 43);
                        Mesh rockM = GlacierVolcanoMeshes.AlpineRockRidge(k % 3);
                        if (real)
                            realBaker.Add(rockM, new Vector3(px, py - 0.2f, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, GroundFit.Rock);
                        else
                            baker.Add(rockM, new Vector3(px, py - 0.2f, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.08f);
                    }
                }
            }

            if (real)
                realBaker.Emit("GlacierPassChunk", detailRoot, mat, castShadows: false);
            else
                baker.Emit("GlacierPassChunk", detailRoot, mat, castShadows: false);
        }

        static void BuildGlacierRealDetails(Transform detailRoot, Transform glowRoot, TrackDefinition def, TrackField field,
                                            BiomeWorldLayout.GlacierLayoutData layout,
                                            List<Vector3> centers, List<Vector3> rights,
                                            List<BiomeFootprint> placed, Material mat, Material hutGlowMat, int seed)
        {
            var rng = new System.Random(seed ^ 0x4F2057);
            float half = def.Width * 0.5f;
            int n = centers.Count;
            bool isBest = LookSettings.Current == LookTier.Best;

            // 1. Wind-aligned snow drifts banked neatly on the leeward side of standing props (huts, rocks, ice, trees)!
            const float windYaw = 56f;
            Vector3 windDir = new Vector3(Mathf.Sin(windYaw * Mathf.Deg2Rad), 0f, Mathf.Cos(windYaw * Mathf.Deg2Rad));
            int stride = isBest ? 2 : 3;
            for (int i = 0; i < placed.Count; i += stride)
            {
                BiomeFootprint fp = placed[i];
                float push = Mathf.Clamp(fp.Radius * 0.72f, 1.2f, 4.8f);
                Vector3 dPos = new Vector3(fp.X, 0f, fp.Z) + windDir * push;
                if (!field.IsClearOfRoad(dPos, half + 2.8f) || !field.IsClearOfShortcut(dPos, 3.6f)) continue;
                if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, dPos.x, dPos.z, 1.8f)) continue;

                dPos.y = TrackTerrain.SampleHeight(dPos.x, dPos.z) - 0.06f;
                float sc = Mathf.Clamp(fp.Radius * 0.42f, 0.75f, 2.25f) * (0.85f + 0.30f * (float)rng.NextDouble());
                float yaw = windYaw + ((float)rng.NextDouble() - 0.5f) * 18f;
                BiomePlaceUtil.PlaceSceneryMesh("BankedSnowDrift", detailRoot,
                    GlacierVolcanoMeshes.SnowDriftBank(i % 3), mat, dPos,
                    Quaternion.Euler(0f, yaw, 0f), new Vector3(sc, sc * 0.85f, sc * 1.15f), castShadows: false);
            }

            // 2. Shallow recessed parallel ski tracks & alternating boot footprint trails across open roadside snow!
            var trackB = new SceneryMeshBuilder();
            var pathPts = new List<Vector3>(24);

            // Sweeping ski tracks curving across open roadside slopes beside the track.
            int skiLines = isBest ? 12 : 8;
            for (int s = 0; s < skiLines; s++)
            {
                int wpStart = ((s * n) / skiLines + 4 + rng.Next(0, 5)) % n;
                int side = (s & 1) == 0 ? 1 : -1;
                float baseOff = half + 4.8f + (float)rng.NextDouble() * 8.5f;
                float curveDir = ((s % 3) == 0 ? -1f : 1f) * (0.6f + (float)rng.NextDouble() * 0.9f);
                int segSteps = isBest ? 14 : 10;

                pathPts.Clear();
                for (int st = 0; st < segSteps; st++)
                {
                    int wp = (wpStart + st) % n;
                    float u = st / (float)(segSteps - 1);
                    float off = baseOff + Mathf.Sin(u * Mathf.PI * 1.4f) * 3.2f * curveDir + u * 2.2f;
                    Vector3 p = centers[wp] + rights[wp] * (side * off);
                    if (!field.IsClearOfRoad(p, half + 3.0f) || !field.IsClearOfShortcut(p, 4.0f)
                        || BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, p.x, p.z, 2.2f))
                    {
                        if (pathPts.Count >= 3) GlacierVolcanoMeshes.AddSkiTrackRibbon(trackB, pathPts);
                        pathPts.Clear();
                        continue;
                    }
                    p.y = TrackTerrain.SampleHeight(p.x, p.z) + 0.045f;
                    pathPts.Add(p);
                }
                if (pathPts.Count >= 3)
                    GlacierVolcanoMeshes.AddSkiTrackRibbon(trackB, pathPts);
            }

            // Boot footprint trails walking from the roadside snow verge toward huts & lake margins.
            int footTrails = isBest ? 10 : 6;
            for (int f = 0; f < footTrails; f++)
            {
                int wp = ((f * n) / footTrails + 11) % n;
                int side = (f & 1) == 0 ? -1 : 1;
                Vector3 start = centers[wp] + rights[wp] * (side * (half + 3.6f));
                Vector3 outD = (rights[wp] * side + (centers[(wp + 1) % n] - centers[wp]).normalized * (((float)rng.NextDouble() - 0.5f) * 0.9f));
                outD.y = 0f;
                if (outD.sqrMagnitude < 0.01f) outD = rights[wp] * side;
                outD.Normalize();
                Vector3 perp = Vector3.Cross(Vector3.up, outD).normalized;

                int steps = isBest ? 18 : 12;
                for (int st = 0; st < steps; st++)
                {
                    float dist = st * 0.62f;
                    float sway = Mathf.Sin(st * 0.35f + f) * 0.55f;
                    Vector3 fp = start + outD * dist + perp * sway;
                    if (!field.IsClearOfRoad(fp, half + 3.0f) || !field.IsClearOfShortcut(fp, 3.8f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, fp.x, fp.z, 1.4f)) break;
                    fp.y = TrackTerrain.SampleHeight(fp.x, fp.z) + 0.042f;
                    GlacierVolcanoMeshes.AddSnowFootprint(trackB, fp, outD, (st & 1) == 0 ? -1f : 1f);
                }
            }

            if (trackB.TriangleCount > 0)
            {
                BiomePlaceUtil.PlaceSceneryMesh("GlacierSnowTracks", detailRoot,
                    trackB.ToMesh("GlacierSnowTracks"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
            }

            // 3. Warm rustic alpine trail lanterns tucked outside the ski-fence near huts & key curves (no colliders)!
            if (glowRoot != null && hutGlowMat != null)
            {
                int lanternSlots = 8;
                Mesh postMesh = GlacierVolcanoMeshes.AlpineLanternPost();
                Mesh glowMesh = GlacierVolcanoMeshes.AlpineLanternGlow();
                for (int k = 0; k < lanternSlots; k++)
                {
                    int wp = ((k * n) / lanternSlots + 14) % n;
                    int side = (k & 1) == 0 ? -1 : 1;
                    Vector3 lPos = centers[wp] + rights[wp] * (side * (half + 2.35f));
                    if (!field.IsClearOfRoad(lPos, half + 1.85f) || !field.IsClearOfShortcut(lPos, 3.2f)) continue;
                    if (BiomePlaceUtil.IsInsideAnyBasin(layout.FrozenLakes, lPos.x, lPos.z, 1.5f)) continue;

                    lPos.y = TrackTerrain.SampleHeight(lPos.x, lPos.z) - 0.08f;
                    Vector3 toRoad = centers[wp] - lPos;
                    toRoad.y = 0f;
                    if (toRoad.sqrMagnitude < 0.01f) toRoad = -rights[wp] * side;
                    Quaternion lRot = Quaternion.LookRotation(toRoad.normalized, Vector3.up);

                    BiomePlaceUtil.PlaceSceneryMesh("AlpineLanternPost", detailRoot, postMesh, mat,
                        lPos, lRot, Vector3.one, castShadows: false);
                    BiomePlaceUtil.PlaceSceneryMesh("AlpineLanternGlow", glowRoot, glowMesh, hutGlowMat,
                        lPos, lRot, Vector3.one, castShadows: false);

                    Vector3 lightPos = lPos + lRot * new Vector3(0.02f, 2.16f, 0.64f);
                    HeadLights.AddLamp(lightPos, new Color(1.00f, 0.70f, 0.32f, 1f), 8.2f);
                }
            }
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

            bool real = SceneryMeshBuilder.BakeSurfaces;
            // Strictly ONE shared SceneryLit/Real material + ONE shared blooming Glow material!
            Material sceneryMat  = MatFactory.Scenery(Color.white, 0f);
            Material lavaGlowMat = real
                ? RealLook.Glow(new Color(1.00f, 0.56f, 0.14f), 2.55f)
                : MatFactory.Glow(VolcanoLavaColor, VolcanoLavaIntensity);

            var shadowRoot = new GameObject("Volcano_Shadow").transform;
            shadowRoot.SetParent(root, false);
            var detailRoot = new GameObject("Volcano_Detail").transform;
            detailRoot.SetParent(root, false);
            var glowRoot   = new GameObject("Volcano_Glow").transform;
            glowRoot.SetParent(root, false);

            Transform smokeRoot = null;
            List<SmokeCandidate> smokeCandidates = null;
            List<LampCandidate> lampCandidates = null;
            float[] roadCumLen = null;
            float totalRoadLen = 0f;
            if (real)
            {
                smokeRoot = new GameObject("Volcano_Smoke").transform;
                smokeRoot.SetParent(root, false);
                smokeCandidates = new List<SmokeCandidate>(32);
                lampCandidates = new List<LampCandidate>(128);
                roadCumLen = BuildRoadCumLen(centers, out totalRoadLen);
            }

            var placed = new List<BiomeFootprint>(1024);

            // 1. Restyled visual-only walls: broken angular basalt boulders with rubble & deep 2-5 cm gap veins (real mode)!
            BuildVolcanoWalls(root, shadowRoot, glowRoot, def, layout, centers, rights, sceneryMat, lavaGlowMat, lampCandidates, roadCumLen, seed);

            // 2. Glowing lava rivers, floating cooled basalt crust plates, glowing pools, near-field pockets & rope bridge!
            BuildVolcanoLavaAndBridge(shadowRoot, detailRoot, glowRoot, def, layout, field, centers, rights, placed, sceneryMat, lavaGlowMat, lampCandidates, roadCumLen, seed + 101);

            // 3. Dramatic tight hexagonal basalt column clusters (5..14 columns + fallen pieces) & jagged crags.
            BuildBasaltFormations(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 211);

            // 4. Smoking fumarole vents (RealSmoke.Plume nearest to track in real mode; static plumes in 1.3).
            BuildSmokingVents(shadowRoot, detailRoot, glowRoot, smokeCandidates, def, field, layout, centers, rights, placed, sceneryMat, lavaGlowMat, seed + 307);

            // 5. Lush tropical jungle patches in 1.3; charred volcanic groves with BareTwigs & hardy ferns in real mode!
            BuildVolcanoJunglePatches(shadowRoot, detailRoot, field, layout, placed, sceneryMat, seed + 409);

            // 6. Dense varied volcanic verge (0-15 m outside walls): basalt rubble, obsidian rocks, edge ferns.
            BuildVolcanoVerge(shadowRoot, detailRoot, def, field, layout, centers, rights, placed, sceneryMat, seed + 521);

            // Real-only collider-free micro details: ash drifts, charred snags, fallen trunks, ash heaps & glowing embers!
            if (real)
                BuildVolcanoRealDetails(detailRoot, glowRoot, def, field, layout, centers, rights, placed, sceneryMat, lavaGlowMat, lampCandidates, roadCumLen, seed + 887);

            // 7. 4x4 chunk-baked outer basalt crags & distant charred trees / palms for rich aerial silhouette.
            BuildVolcanoBackground(detailRoot, field, layout, half, sceneryMat, seed + 613);

            // 8. Volcano horizon & Hero Stratovolcano mountain!
            if (real)
            {
                Mesh rockHMesh, glowHMesh;
                Vector3 craterTopPos;
                GlacierVolcanoMeshes.BuildRealVolcanoHorizonMeshes(def, field, out rockHMesh, out glowHMesh, out craterTopPos);

                var hGo = CartoonRacer.Build.MeshObject("HorizonRing", root, rockHMesh, sceneryMat, false);
                hGo.isStatic = true;
                var hMr = hGo.GetComponent<MeshRenderer>();
                if (hMr != null) hMr.shadowCastingMode = ShadowCastingMode.Off;

                if (glowHMesh != null)
                {
                    var hgGo = CartoonRacer.Build.MeshObject("HeroVolcanoLavaGlow", hGo.transform, glowHMesh, lavaGlowMat, false);
                    hgGo.isStatic = true;
                    var hgMr = hgGo.GetComponent<MeshRenderer>();
                    if (hgMr != null) hgMr.shadowCastingMode = ShadowCastingMode.Off;
                }

                // 4 overlapping big RealSmoke.Plumes rising from the hero volcano crater (dark grey with orange light from below!)
                // Leaving up to 6 plumes for the nearest trackside fumarole vents -> strictly <= 10 total!
                RealSmoke.Plume(smokeRoot, craterTopPos + new Vector3(0f, 4f, 0f), 115f, 56f, new Color(0.62f, 0.28f, 0.12f, 1f), 1.55f, seed + 9001);
                RealSmoke.Plume(smokeRoot, craterTopPos + new Vector3(14f, 12f, 8f), 195f, 78f, new Color(0.20f, 0.19f, 0.21f, 1f), 1.30f, seed + 9007);
                RealSmoke.Plume(smokeRoot, craterTopPos + new Vector3(38f, 22f, 20f), 175f, 92f, new Color(0.26f, 0.24f, 0.26f, 1f), 1.12f, seed + 9013);
                RealSmoke.Plume(smokeRoot, craterTopPos + new Vector3(-16f, 8f, -10f), 145f, 66f, new Color(0.36f, 0.21f, 0.15f, 1f), 1.42f, seed + 9019);

                EmitNearestSmokePlumes(smokeRoot, smokeCandidates, maxCount: 6);
                EmitSpacedRoadLamps(lampCandidates, totalRoadLen, minSpacing: 12.5f);
            }
            else
            {
                SceneryHorizon.Build(root, def, field, sceneryMat);
            }

            RealGround.Combine(shadowRoot.gameObject);
            RealGround.Combine(detailRoot.gameObject);
            StaticBatchingUtility.Combine(glowRoot.gameObject);
        }

        static void BuildVolcanoWalls(Transform root, Transform shadowRoot, Transform glowRoot, TrackDefinition def,
                                      BiomeWorldLayout.VolcanoLayoutData layout,
                                      List<Vector3> centers, List<Vector3> rights,
                                      Material sceneryMat, Material lavaGlowMat,
                                      List<LampCandidate> lampCandidates, float[] roadCumLen, int seed)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                BuildRealVolcanoWalls(root, shadowRoot, glowRoot, def, centers, rights, sceneryMat, lavaGlowMat, lampCandidates, roadCumLen, seed);
                return;
            }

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

                    // Sparse unique jagged branching lava cracks (~34% of blocks, never consecutive clumps, NEVER H/ladder glyphs!).
                    bool spawnCrack = !prevHadCrack && (SceneryNoise.Hash(blkIdx, blkSeed, 31) < 0.44f);
                    prevHadCrack = spawnCrack;

                    Color sideTop = (blkIdx % 3 == 0) ? bLight : ((blkIdx & 1) == 0 ? bMid : Color.Lerp(bDeep, bMid, 0.65f));
                    AddBasaltWallBlock(basaltB, mid, fwd, outDir, horizSpan * 0.5f + 0.04f, halfThick, botY, topY,
                        bDeep, sideTop, bLight);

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

        static void BuildRealVolcanoWalls(Transform root, Transform shadowRoot, Transform glowRoot, TrackDefinition def,
                                          List<Vector3> centers, List<Vector3> rights,
                                          Material sceneryMat, Material lavaGlowMat,
                                          List<LampCandidate> lampCandidates, float[] roadCumLen, int seed)
        {
            float half = def.Width * 0.5f;
            float baseWallH = Mathf.Clamp(def.WallHeight, 1.25f, 2.25f);
            Vector3[] lineL = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_L", centers, rights, -half);
            Vector3[] lineR = BiomePlaceUtil.ExtractWallPolyline(root, "Wall_R", centers, rights,  half);

            var basaltB = new SceneryMeshBuilder();
            var veinsB  = new SceneryMeshBuilder();

            int n = centers.Count;
            for (int side = 0; side < 2; side++)
            {
                Vector3[] line = side == 0 ? lineL : lineR;
                int sideSign = side == 0 ? -1 : 1;

                var cumLen = new float[n + 1];
                for (int i = 0; i < n; i++)
                    cumLen[i + 1] = cumLen[i] + Vector3.Distance(line[i], line[(i + 1) % n]);
                float totalLen = cumLen[n];

                float cursorDist = 0f;
                int segCursor = 0;
                int blkIdx = 0;
                bool prevHadVein = false;

                // Low wall of broken basalt: individual angular blocks of varied sizes & turns,
                // real gaps + Rubble infill between them, dark grey-brown rock (Rock/BurntGround/Rubble),
                // and thin uneven 2-5 cm glowing veins recessed deep inside select gaps only!
                while (cursorDist < totalLen - 0.45f)
                {
                    int blkSeed = seed + side * 7919 + blkIdx * 173;
                    float stepLen = Mathf.Lerp(1.22f, 2.28f, SceneryNoise.Hash(blkIdx, blkSeed, 3));
                    float gapW = Mathf.Lerp(0.18f, 0.34f, SceneryNoise.Hash(blkIdx, blkSeed, 7));
                    float d0 = cursorDist;
                    float d1 = Mathf.Min(totalLen, d0 + stepLen);
                    if (totalLen - d1 < 0.70f) d1 = totalLen;
                    float dBlockEnd = Mathf.Max(d0 + 0.55f, d1 - gapW);

                    while (segCursor < n - 1 && cumLen[segCursor + 1] < d0) segCursor++;

                    Vector3 p0 = DunesBeachDecorator.SamplePolylineAtDist(line, cumLen, d0, segCursor);
                    Vector3 pB1 = DunesBeachDecorator.SamplePolylineAtDist(line, cumLen, dBlockEnd, segCursor);
                    Vector3 pGapMid = DunesBeachDecorator.SamplePolylineAtDist(line, cumLen, Mathf.Min(totalLen, dBlockEnd + gapW * 0.5f), segCursor);
                    cursorDist = d1;
                    blkIdx++;

                    Vector3 seg = pB1 - p0;
                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z);
                    float horizSpan = fwd.magnitude;
                    if (horizSpan < 0.35f) continue;
                    fwd /= horizSpan;

                    Vector3 rawOut = BiomePlaceUtil.OutwardDir((p0 + pB1) * 0.5f, centers[segCursor % n],
                        rights[segCursor % n], sideSign);
                    Vector3 outDir = Vector3.Cross(Vector3.up, fwd).normalized;
                    if (Vector3.Dot(outDir, rawOut) < 0f) outDir = -outDir;
                    Vector3 inNormal = -outDir;

                    // Single angular broken basalt block: varied height, thickness, yaw & tilt!
                    float hMul = 0.68f + 0.48f * SceneryNoise.Hash(blkIdx, blkSeed, 11);
                    float blockH = baseWallH * hMul;
                    float halfThick = 0.36f + 0.16f * SceneryNoise.Hash(blkIdx, blkSeed, 17);
                    float outShift = 0.52f + 0.16f * SceneryNoise.Hash(blkIdx, blkSeed, 23);
                    float yawRad = (SceneryNoise.Hash(blkIdx, blkSeed, 29) - 0.5f) * 0.62f;   // +/- 18 deg turn
                    float pitchRad = (SceneryNoise.Hash(blkIdx, blkSeed, 31) - 0.5f) * 0.22f; // +/- 6 deg tilt
                    float rollRad = (SceneryNoise.Hash(blkIdx, blkSeed, 37) - 0.5f) * 0.24f;  // +/- 7 deg roll

                    Vector3 blockMid = (p0 + pB1) * 0.5f + outDir * outShift;
                    int rockSurf = (blkIdx % 3 == 0) ? RealLook.Rock : ((blkIdx % 3 == 1) ? RealLook.BurntGround : RealLook.Rubble);

                    GlacierVolcanoMeshes.AddRealBrokenBasaltWallBlock(basaltB,
                        blockMid, fwd, outDir,
                        horizSpan * 0.52f, halfThick,
                        blockMid.y - 0.28f, blockMid.y + blockH,
                        yawRad, pitchRad, rollRad, rockSurf, blkSeed + 41);

                    // Low jagged Rubble mound wedged deep inside the physical gap between consecutive blocks!
                    float rubbleH = baseWallH * (0.26f + 0.24f * SceneryNoise.Hash(blkIdx, blkSeed, 47));
                    Vector3 rubblePos = pGapMid + outDir * (outShift + 0.12f);
                    GlacierVolcanoMeshes.AddRealBrokenBasaltWallBlock(basaltB,
                        rubblePos, fwd, outDir,
                        gapW * 0.92f, halfThick * 0.88f,
                        pGapMid.y - 0.26f, pGapMid.y + rubbleH,
                        (SceneryNoise.Hash(blkIdx, blkSeed, 53) - 0.5f) * 1.1f,
                        0.08f, -0.10f, RealLook.Rubble, blkSeed + 97);

                    // Thin uneven 2-5 cm glowing magma vein recessed DEEP inside ~32% of gaps (NO flat glowing faces!).
                    bool hasVein = !prevHadVein && (SceneryNoise.Hash(blkIdx, blkSeed, 61) < 0.42f);
                    prevHadVein = hasVein;
                    if (hasVein)
                    {
                        // Recess the vein deep inside the gap (just in front of the dark back rubble, behind the front block faces!).
                        Vector3 veinBase = pGapMid + outDir * (outShift - halfThick * 0.34f);
                        veinBase.y = pGapMid.y + Mathf.Max(0.08f, rubbleH * 0.35f);
                        float veinH = Mathf.Clamp(blockH * (0.48f + 0.32f * SceneryNoise.Hash(blkIdx, blkSeed, 67)), 0.42f, 1.05f);

                        GlacierVolcanoMeshes.AddRealWallGapVein(veinsB, veinBase, inNormal, fwd, veinH, blkSeed + 503);

                        // Also add a candidate warm orange point lamp for this glowing gap (strictly <= 1 per 12 m road!).
                        if (lampCandidates != null && roadCumLen != null)
                        {
                            Vector3 lampPos = veinBase + inNormal * 0.35f + Vector3.up * (veinH * 0.55f);
                            float rDist, dCent;
                            NearestRoadInfo(lampPos, centers, roadCumLen, out rDist, out dCent);
                            lampCandidates.Add(new LampCandidate
                            {
                                Pos = lampPos,
                                Colour = new Color(1.00f, 0.42f, 0.09f, 1f),
                                Radius = Mathf.Lerp(5.5f, 8.0f, SceneryNoise.Hash(blkIdx, blkSeed, 73)),
                                Priority = 1,
                                RoadDist = rDist
                            });
                        }
                    }
                }
            }

            BiomePlaceUtil.PlaceSceneryMesh("VolcanoBasaltWall", shadowRoot,
                basaltB.ToMesh("VolcanoBasaltWall|R"), sceneryMat,
                Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);

            if (veinsB.TriangleCount > 0)
            {
                BiomePlaceUtil.PlaceSceneryMesh("VolcanoWallGapVeins", glowRoot,
                    veinsB.ToMesh("VolcanoWallGapVeins|R"), lavaGlowMat,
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
                                              List<BiomeFootprint> placed, Material sceneryMat, Material lavaGlowMat,
                                              List<LampCandidate> lampCandidates, float[] roadCumLen, int seed)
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

                if (lampCandidates != null && roadCumLen != null)
                    CollectLavaRiverLamps(layout.MainRiver, centers, roadCumLen, field.HalfWidth, lampCandidates);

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

                if (lampCandidates != null && roadCumLen != null)
                    CollectLavaRiverLamps(layout.SecondRiver, centers, roadCumLen, field.HalfWidth, lampCandidates);
            }

            // 3. Glowing magma pools + floating dark cooled crust plates + jagged basalt rim crags!
            if (layout.LavaPools != null)
            {
                for (int pIdx = 0; pIdx < layout.LavaPools.Count; pIdx++)
                {
                    var pool = layout.LavaPools[pIdx];
                    int pSeed = seed + 101 + pIdx * 41;

                    Mesh lavaDisc = SceneryMeshBuilder.BakeSurfaces
                        ? GlacierVolcanoMeshes.BuildLavaPoolGlowReal(pool, pSeed)
                        : DunesBeachMeshes.BuildBasinWaterMesh(pool, pSeed);
                    BiomePlaceUtil.PlaceSceneryMesh("LavaPoolGlow", glowRoot, lavaDisc, lavaGlowMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                    Mesh crustIslands = GlacierVolcanoMeshes.BuildLavaPoolCrustMesh(pool, pSeed);
                    BiomePlaceUtil.PlaceSceneryMesh("LavaPoolCrust", detailRoot, crustIslands, sceneryMat,
                        Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);

                    if (lampCandidates != null && roadCumLen != null)
                    {
                        float rDist, dCent;
                        NearestRoadInfo(pool.Center, centers, roadCumLen, out rDist, out dCent);
                        float edgeDist = dCent - Mathf.Max(pool.RadiusX, pool.RadiusZ);
                        if (edgeDist <= field.HalfWidth + 16f)
                        {
                            Vector3 lp = new Vector3(pool.Center.x, pool.SurfaceY + 1.15f, pool.Center.z);
                            lampCandidates.Add(new LampCandidate
                            {
                                Pos = lp,
                                Colour = new Color(1.00f, 0.38f, 0.08f, 1f),
                                Radius = Mathf.Clamp(Mathf.Max(pool.RadiusX, pool.RadiusZ) * 0.95f, 8.5f, 12.0f),
                                Priority = 2,
                                RoadDist = rDist
                            });
                        }
                    }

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

                        Quaternion rimRot = Quaternion.Euler(0f, yaw, 0f);
                        if (SceneryMeshBuilder.BakeSurfaces)
                        {
                            Vector3 toPool = pool.Center - pos;
                            toPool.y = 0f;
                            if (toPool.sqrMagnitude > 0.01f)
                                rimRot = Quaternion.LookRotation(toPool.normalized, Vector3.up);
                        }

                        if ((r & 1) == 0)
                        {
                            Mesh colM = SceneryMeshBuilder.BakeSurfaces
                                ? GlacierVolcanoMeshes.BasaltColumnClusterLavaLit((pIdx + r) % 4)
                                : GlacierVolcanoMeshes.BasaltColumnCluster((pIdx + r) % 4);
                            var col = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                                colM, sceneryMat,
                                pos, rimRot, Vector3.one * (sc * 0.72f), castShadows: true);
                            BiomePlaceUtil.AddSimpleBoxCollider(CollisionPart(col, yaw), new Vector3(0f, 2.4f, 0f), new Vector3(3.4f, 4.8f, 3.4f));
                            placed.Add(new BiomeFootprint(pos.x, pos.z, 3.0f));
                        }
                        else
                        {
                            Mesh rockM = SceneryMeshBuilder.BakeSurfaces
                                ? GlacierVolcanoMeshes.BasaltSpireRockLavaLit(r % 4)
                                : GlacierVolcanoMeshes.BasaltSpireRock(r % 4);
                            BiomePlaceUtil.PlaceSceneryMesh("VolcanoRimRock", detailRoot,
                                rockM, sceneryMat,
                                pos, rimRot, Vector3.one * sc, castShadows: false);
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

                if (lampCandidates != null && roadCumLen != null)
                {
                    float rDist, dCent;
                    NearestRoadInfo(pos, centers, roadCumLen, out rDist, out dCent);
                    if (dCent <= half + 16f)
                    {
                        lampCandidates.Add(new LampCandidate
                        {
                            Pos = pos + Vector3.up * 0.95f,
                            Colour = new Color(1.00f, 0.40f, 0.08f, 1f),
                            Radius = Mathf.Clamp(9.0f + sc * 2.2f, 8.5f, 12.0f),
                            Priority = 2,
                            RoadDist = rDist
                        });
                    }
                }
            }
        }

        /// <summary>
        /// The real look turns some rocks so that their glowing side faces the lava. Their collision box keeps the
        /// direction it always had, on a child object, so that the race stays the same.
        /// </summary>
        static GameObject CollisionPart(GameObject rock, float yaw)
        {
            if (!SceneryMeshBuilder.BakeSurfaces) return rock;
            var box = new GameObject(rock.name);
            box.layer = rock.layer;
            box.transform.SetParent(rock.transform, false);
            box.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return box;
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

                    Quaternion colRot = Quaternion.Euler(0f, yaw, 0f);
                    Mesh colMesh;
                    if (SceneryMeshBuilder.BakeSurfaces && TryDirectionToNearestLava(layout, pos, 24f, out Vector3 toLava))
                    {
                        colMesh = GlacierVolcanoMeshes.BasaltColumnClusterLavaLit((k + cIdx) % 4);
                        colRot = Quaternion.LookRotation(toLava, Vector3.up);
                    }
                    else
                    {
                        colMesh = GlacierVolcanoMeshes.BasaltColumnCluster((k + cIdx) % 4);
                    }

                    var basalt = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                        colMesh, mat,
                        pos, colRot, Vector3.one * sc, castShadows: true);
                    BiomePlaceUtil.AddSimpleBoxCollider(CollisionPart(basalt, yaw), new Vector3(0f, 3.4f, 0f), new Vector3(4.6f, 6.8f, 4.6f));
                    placed.Add(new BiomeFootprint(pos.x, pos.z, 3.8f * sc));
                }
            }
        }

        static void BuildSmokingVents(Transform shadowRoot, Transform detailRoot, Transform glowRoot,
                                      List<SmokeCandidate> smokeCandidates, TrackDefinition def,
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
                Vector3 ventTop = pos + Vector3.up * (coneTopY - 0.12f);
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    // Replace static smoke/steam polygon mesh with RealSmoke.Plume candidate (nearest to track, <= 10 total).
                    if (smokeCandidates != null)
                    {
                        smokeCandidates.Add(new SmokeCandidate
                        {
                            Pos = ventTop,
                            Height = (useSteam ? 11.0f : 12.5f) * sc,
                            Width = (useSteam ? 2.6f : 3.2f) * sc,
                            Colour = useSteam ? new Color(0.76f, 0.78f, 0.81f, 1f) : new Color(0.28f, 0.25f, 0.26f, 1f),
                            Speed = useSteam ? 1.65f : 1.35f,
                            Seed = seed + k * 79,
                            DistToTrack = MinDistToCenters(ventTop, centers)
                        });
                    }
                }
                else
                {
                    Mesh plumeMesh = useSteam
                        ? GlacierVolcanoMeshes.SteamVentPlume(k % 3)
                        : GlacierVolcanoMeshes.StaticSmokePlume(k % 3);
                    BiomePlaceUtil.PlaceSceneryMesh(useSteam ? "SteamPlume" : "SmokePlume", detailRoot,
                        plumeMesh, sceneryMat,
                        ventTop, Quaternion.Euler(0f, yaw * 0.5f, 0f),
                        Vector3.one * (sc * (useSteam ? 1.25f : 1.15f)), castShadows: false);
                }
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

                    Mesh treeMesh = SceneryMeshBuilder.BakeSurfaces
                        ? GlacierVolcanoMeshes.CharredVolcanoTree((jIdx + p) % 4, far: false)
                        : DunesBeachMeshes.BeachCoconutPalm((jIdx + p) % 4);
                    var palm = PlaceMesh("Trunk", shadowRoot,
                        treeMesh, mat,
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
                    PlaceMesh("VolcanoJungleFern", detailRoot, foliageMesh, mat,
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
                            PlaceMesh("VolcanoVergeFern", detailRoot,
                                GlacierVolcanoMeshes.VolcanoGiantFern((i + m) % 3), mat, pos,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
                        }
                        else if (BiomePlaceUtil.ModHash(i * 29 + m * 11 + seed, 5) < 3)
                        {
                            // High-contrast jagged dark obsidian basalt spire rock right beside the lighter ash verge!
                            float sc = 0.85f + 0.85f * SceneryNoise.Hash(i * 13 + m, seed, 29);
                            Quaternion rRot = Quaternion.Euler(0f, yaw, 0f);
                            Mesh rMesh;
                            if (SceneryMeshBuilder.BakeSurfaces && TryDirectionToNearestLava(layout, pos, 18f, out Vector3 toL))
                            {
                                rMesh = GlacierVolcanoMeshes.BasaltSpireRockLavaLit((i + m) % 4);
                                rRot = Quaternion.LookRotation(toL, Vector3.up);
                            }
                            else
                            {
                                rMesh = GlacierVolcanoMeshes.BasaltSpireRock((i + m) % 4);
                            }
                            BiomePlaceUtil.PlaceSceneryMesh("BasaltVergeRock", detailRoot,
                                rMesh, mat, pos, rRot, Vector3.one * sc, castShadows: false);
                        }
                        else if (off > half + 6.5f && (i % 6 == 0) && m == 0 && BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.4f))
                        {
                            // Low dark hexagonal basalt stub cluster anchoring the near-field shoulder!
                            float sc = 0.44f + 0.22f * SceneryNoise.Hash(i * 13 + m, seed, 33);
                            Quaternion sRot = Quaternion.Euler(0f, yaw, 0f);
                            Mesh sMesh;
                            if (SceneryMeshBuilder.BakeSurfaces && TryDirectionToNearestLava(layout, pos, 20f, out Vector3 toL2))
                            {
                                sMesh = GlacierVolcanoMeshes.BasaltColumnClusterLavaLit((i + m) % 4);
                                sRot = Quaternion.LookRotation(toL2, Vector3.up);
                            }
                            else
                            {
                                sMesh = GlacierVolcanoMeshes.BasaltColumnCluster((i + m) % 4);
                            }
                            var stub = BiomePlaceUtil.PlaceSceneryMesh("MesaButte", shadowRoot,
                                sMesh, mat, pos - Vector3.up * 0.15f,
                                sRot, Vector3.one * sc, castShadows: true);
                            BiomePlaceUtil.AddSimpleBoxCollider(CollisionPart(stub, yaw), new Vector3(0f, 1.8f, 0f), new Vector3(3.2f, 3.6f, 3.2f));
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

        static void BuildVolcanoRealDetails(Transform detailRoot, Transform glowRoot, TrackDefinition def, TrackField field,
                                            BiomeWorldLayout.VolcanoLayoutData layout,
                                            List<Vector3> centers, List<Vector3> rights,
                                            List<BiomeFootprint> placed, Material mat, Material lavaGlowMat,
                                            List<LampCandidate> lampCandidates, float[] roadCumLen, int seed)
        {
            var rng = new System.Random(seed ^ 0x7A5411);
            int n = centers.Count;
            float half = def.Width * 0.5f;
            bool isBest = LookSettings.Current == LookTier.Best;

            // 1. Wind-blown volcanic ash drifts banked along outer walls and across open ash flats (no colliders).
            int driftCount = isBest ? 38 : 24;
            for (int d = 0; d < driftCount; d++)
            {
                int wp = ((d * n) / driftCount + rng.Next(0, 4)) % n;
                int side = (d & 1) == 0 ? 1 : -1;
                float off = half + 3.4f + (float)rng.NextDouble() * 18.0f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 2.8f) || !field.IsClearOfShortcut(pos, 4.0f)) continue;
                if (IsInsideVolcanoLava(layout, pos.x, pos.z, 3.2f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.12f;
                float sx = 2.6f + 3.0f * (float)rng.NextDouble();
                float sy = 0.55f + 0.65f * (float)rng.NextDouble();
                float sz = 1.8f + 2.0f * (float)rng.NextDouble();
                float yaw = 42f + ((float)rng.NextDouble() - 0.5f) * 34f;
                BiomePlaceUtil.PlaceSceneryMesh("VolcanoAshDrift", detailRoot,
                    GlacierVolcanoMeshes.VolcanoAshDrift(d % 3), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), new Vector3(sx, sy, sz), castShadows: false);
            }

            // 2. Charred volcanic dead snags with BareTwigs scattered across mid-ground volcanic slopes (no colliders,
            //    named "CharredSnag" rather than "Trunk", strictly clear of road & lava).
            int snagCount = isBest ? 24 : 16;
            for (int s = 0; s < snagCount; s++)
            {
                int wp = ((s * n) / snagCount + 5 + rng.Next(0, 5)) % n;
                int side = (s % 3 == 0) ? -1 : 1;
                float off = half + 11.5f + (float)rng.NextDouble() * 20.0f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 10.0f) || !field.IsClearOfShortcut(pos, 9.5f)) continue;
                if (IsInsideVolcanoLava(layout, pos.x, pos.z, 5.0f)) continue;
                if (!BiomePlaceUtil.HasSpace(placed, pos.x, pos.z, 3.4f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.18f;
                float yaw = (float)rng.NextDouble() * 360f;
                float sc = 0.68f + 0.48f * (float)rng.NextDouble();
                PlaceMesh("CharredSnag", detailRoot,
                    GlacierVolcanoMeshes.CharredVolcanoTree(s % 4, far: false), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
            }

            // 3. Fallen charred trunks lying across ash slopes & verges (no colliders, never on road!).
            int logCount = isBest ? 24 : 16;
            for (int l = 0; l < logCount; l++)
            {
                int wp = ((l * n) / logCount + 3 + rng.Next(0, 5)) % n;
                int side = (l & 1) == 0 ? 1 : -1;
                float off = half + 5.8f + (float)rng.NextDouble() * 17.5f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 4.8f) || !field.IsClearOfShortcut(pos, 5.5f)) continue;
                if (IsInsideVolcanoLava(layout, pos.x, pos.z, 3.6f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.08f;
                float yaw = (float)rng.NextDouble() * 360f;
                float sc = 0.82f + 0.52f * (float)rng.NextDouble();
                PlaceMesh("FallenCharredLog", detailRoot,
                    GlacierVolcanoMeshes.FallenCharredLog(l % 3), mat, pos,
                    Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: false);
            }

            // 4. Volcanic ash heaps studded with cinders, plus smoldering glowing embers nestled in ~45% of the heaps!
            int heapCount = isBest ? 30 : 20;
            for (int h = 0; h < heapCount; h++)
            {
                int wp = ((h * n) / heapCount + 2 + rng.Next(0, 4)) % n;
                int side = (h & 1) == 0 ? -1 : 1;
                float off = half + 3.6f + (float)rng.NextDouble() * 13.0f;
                Vector3 pos = centers[wp] + rights[wp] * (side * off);
                if (!field.IsClearOfRoad(pos, half + 3.0f) || !field.IsClearOfShortcut(pos, 4.2f)) continue;
                if (IsInsideVolcanoLava(layout, pos.x, pos.z, 2.6f)) continue;

                pos.y = TrackTerrain.SampleHeight(pos.x, pos.z) - 0.06f;
                float yaw = (float)rng.NextDouble() * 360f;
                int hVar = h % 3;
                float sc = 0.85f + 0.65f * (float)rng.NextDouble();
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

                BiomePlaceUtil.PlaceSceneryMesh("VolcanoAshHeap", detailRoot,
                    GlacierVolcanoMeshes.VolcanoAshHeap(hVar), mat, pos, rot, Vector3.one * sc, castShadows: false);

                // A few glowing smoldering embers resting in the top of select ash heaps!
                if (glowRoot != null && lavaGlowMat != null && (h % 5 == 0 || h % 5 == 2))
                {
                    float heapTopY = (0.56f + hVar * 0.16f) * sc;
                    Vector3 emberPos = pos + Vector3.up * (heapTopY - 0.04f);
                    BiomePlaceUtil.PlaceSceneryMesh("AshEmbers", glowRoot,
                        GlacierVolcanoMeshes.AshEmberCluster(h % 3), lavaGlowMat,
                        emberPos, rot, Vector3.one * sc, castShadows: false);

                    if (lampCandidates != null && roadCumLen != null && off < half + 9.5f)
                    {
                        float rDist, dCent;
                        NearestRoadInfo(emberPos, centers, roadCumLen, out rDist, out dCent);
                        lampCandidates.Add(new LampCandidate
                        {
                            Pos = emberPos + Vector3.up * 0.35f,
                            Colour = new Color(1.00f, 0.42f, 0.09f, 1f),
                            Radius = 5.5f,
                            Priority = 0,
                            RoadDist = rDist
                        });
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
            bool real = SceneryMeshBuilder.BakeSurfaces;
            var baker = real ? null : new BiomeSpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);
            var realBaker = real ? new RealChunkBaker(minX, maxX, minZ, maxZ, grid: 4) : null;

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

                    // Outer fringe pockets get distant charred trees (real) or palms (1.3) & ferns; flats get basalt columns!
                    if (jungleF > 0.10f || (ring >= 2 && (k % 5 == 0)))
                    {
                        float sc = 1.25f + 0.75f * SceneryNoise.Hash(ring * 47 + k, seed, 29);
                        if (real)
                        {
                            realBaker.Add(GlacierVolcanoMeshes.CharredVolcanoTree((k + ring) % 4, far: true),
                                new Vector3(px, py, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, GroundFit.Root);
                            realBaker.Add(GlacierVolcanoMeshes.VolcanoGiantFern(k % 3),
                                new Vector3(px + 2.5f, py, pz - 2.0f), Quaternion.Euler(0f, yaw + 40f, 0f), Vector3.one * (sc * 1.1f));
                        }
                        else
                        {
                            baker.Add(DunesBeachMeshes.BeachCoconutPalm((k + ring) % 4),
                                new Vector3(px, py, pz), Quaternion.Euler(0f, yaw, 0f),
                                Vector3.one * sc, normalUpBias: 0.16f);
                            baker.Add(GlacierVolcanoMeshes.VolcanoGiantFern(k % 3),
                                new Vector3(px + 2.5f, py, pz - 2.0f), Quaternion.Euler(0f, yaw + 40f, 0f),
                                Vector3.one * (sc * 1.1f), normalUpBias: 0.25f);
                        }
                    }
                    else
                    {
                        float sc = 1.55f + 1.45f * SceneryNoise.Hash(ring * 47 + k, seed, 37);
                        Mesh colM = GlacierVolcanoMeshes.BasaltColumnFar((k + ring) % 3);
                        if (real)
                            realBaker.Add(colM, new Vector3(px, py - 0.3f, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, GroundFit.Root);
                        else
                            baker.Add(colM, new Vector3(px, py - 0.3f, pz), Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.08f);
                    }
                }
            }

            if (real)
                realBaker.Emit("VolcanoIslandChunk", detailRoot, mat, castShadows: false);
            else
                baker.Emit("VolcanoIslandChunk", detailRoot, mat, castShadows: false);
        }

        static bool IsInsideVolcanoLava(BiomeWorldLayout.VolcanoLayoutData layout, float x, float z, float pad)
        {
            if (BiomeWorldLayout.IsNearLavaRiver(layout.MainRiver, x, z, pad)) return true;
            if (BiomeWorldLayout.IsNearLavaRiver(layout.SecondRiver, x, z, pad)) return true;
            if (BiomePlaceUtil.IsInsideAnyBasin(layout.LavaPools, x, z, pad)) return true;
            return false;
        }

        static bool TryDirectionToNearestLava(BiomeWorldLayout.VolcanoLayoutData layout, Vector3 pos, float maxDist, out Vector3 dirToLava)
        {
            float bestD = maxDist;
            Vector3 bestTarget = pos;
            bool found = false;

            if (layout.LavaPools != null)
            {
                for (int i = 0; i < layout.LavaPools.Count; i++)
                {
                    var p = layout.LavaPools[i];
                    float edgeD = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(p.Center.x, p.Center.z))
                                - Mathf.Max(p.RadiusX, p.RadiusZ);
                    if (edgeD < bestD)
                    {
                        bestD = edgeD;
                        bestTarget = p.Center;
                        found = true;
                    }
                }
            }

            CheckRiverNearest(layout.MainRiver, pos, ref bestD, ref bestTarget, ref found);
            CheckRiverNearest(layout.SecondRiver, pos, ref bestD, ref bestTarget, ref found);

            if (!found)
            {
                dirToLava = Vector3.forward;
                return false;
            }
            Vector3 d = bestTarget - pos;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-4f)
            {
                dirToLava = Vector3.forward;
                return false;
            }
            dirToLava = d.normalized;
            return true;
        }

        static void CheckRiverNearest(BiomeWorldLayout.LavaRiverPath river, Vector3 pos,
                                      ref float bestD, ref Vector3 bestTarget, ref bool found)
        {
            var pts = river.Points;
            if (pts == null || pts.Length < 2) return;
            for (int i = 0; i < pts.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(pts[i].x, pts[i].z)) - river.HalfWidth;
                if (d < bestD)
                {
                    bestD = d;
                    bestTarget = pts[i];
                    found = true;
                }
            }
        }

        static float MinDistToCenters(Vector3 pos, List<Vector3> centers)
        {
            if (centers == null || centers.Count == 0) return float.MaxValue;
            float bestSq = float.MaxValue;
            for (int i = 0; i < centers.Count; i++)
            {
                float dx = pos.x - centers[i].x;
                float dz = pos.z - centers[i].z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq) bestSq = sq;
            }
            return Mathf.Sqrt(bestSq);
        }

        static float[] BuildRoadCumLen(List<Vector3> centers, out float totalLen)
        {
            int n = centers.Count;
            var cum = new float[n + 1];
            for (int i = 0; i < n; i++)
                cum[i + 1] = cum[i] + Vector3.Distance(centers[i], centers[(i + 1) % n]);
            totalLen = Mathf.Max(1f, cum[n]);
            return cum;
        }

        static void NearestRoadInfo(Vector3 pos, List<Vector3> centers, float[] roadCumLen,
                                    out float roadDist, out float distToCenter)
        {
            int bestIdx = 0;
            float bestSq = float.MaxValue;
            for (int i = 0; i < centers.Count; i++)
            {
                float dx = pos.x - centers[i].x;
                float dz = pos.z - centers[i].z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq) { bestSq = sq; bestIdx = i; }
            }
            roadDist = roadCumLen[bestIdx];
            distToCenter = Mathf.Sqrt(bestSq);
        }

        static void CollectLavaRiverLamps(BiomeWorldLayout.LavaRiverPath river, List<Vector3> centers,
                                          float[] roadCumLen, float halfWidth, List<LampCandidate> dst)
        {
            var pts = river.Points;
            if (pts == null || pts.Length < 2) return;
            for (int i = 0; i < pts.Length; i += 2)
            {
                float rDist, dCent;
                NearestRoadInfo(pts[i], centers, roadCumLen, out rDist, out dCent);
                if (dCent - river.HalfWidth <= halfWidth + 15f)
                {
                    dst.Add(new LampCandidate
                    {
                        Pos = new Vector3(pts[i].x, pts[i].y + 0.55f, pts[i].z),
                        Colour = new Color(1.00f, 0.38f, 0.08f, 1f),
                        Radius = Mathf.Clamp(river.HalfWidth * 1.45f, 8.5f, 12.0f),
                        Priority = 2,
                        RoadDist = rDist
                    });
                }
            }
        }

        static void EmitNearestSmokePlumes(Transform smokeRoot, List<SmokeCandidate> candidates, int maxCount)
        {
            if (smokeRoot == null || candidates == null || candidates.Count == 0 || maxCount <= 0) return;
            candidates.Sort((a, b) => a.DistToTrack.CompareTo(b.DistToTrack));
            int count = Mathf.Min(maxCount, candidates.Count);
            for (int i = 0; i < count; i++)
            {
                SmokeCandidate c = candidates[i];
                RealSmoke.Plume(smokeRoot, c.Pos, c.Height, c.Width, c.Colour, c.Speed, c.Seed);
            }
        }

        static void EmitSpacedRoadLamps(List<LampCandidate> candidates, float totalRoadLen, float minSpacing)
        {
            if (candidates == null || candidates.Count == 0) return;
            candidates.Sort((a, b) =>
            {
                int p = b.Priority.CompareTo(a.Priority);
                return p != 0 ? p : a.RoadDist.CompareTo(b.RoadDist);
            });

            var usedRoad = new List<float>(64);
            var usedPos  = new List<Vector3>(64);
            float minSq  = minSpacing * minSpacing;

            for (int i = 0; i < candidates.Count; i++)
            {
                LampCandidate c = candidates[i];
                bool blocked = false;
                for (int u = 0; u < usedRoad.Count; u++)
                {
                    float dLoop = Mathf.Abs(c.RoadDist - usedRoad[u]);
                    dLoop = Mathf.Min(dLoop, totalRoadLen - dLoop);
                    if (dLoop < minSpacing) { blocked = true; break; }

                    float dx = c.Pos.x - usedPos[u].x;
                    float dz = c.Pos.z - usedPos[u].z;
                    if (dx * dx + dz * dz < minSq) { blocked = true; break; }
                }
                if (blocked) continue;

                usedRoad.Add(c.RoadDist);
                usedPos.Add(c.Pos);
                HeadLights.AddLamp(c.Pos, c.Colour, c.Radius);
            }
        }

        /// <summary>
        /// Spatial 4x4 chunk baker for real-look mode: preserves full Vector4 UV0 (photo tile &amp; global layer id)
        /// and splits submesh 1 leaf cards into their own chunk mesh using <see cref="RealLook.Leaves"/>.
        /// </summary>
        sealed class RealChunkBaker
        {
            sealed class SubBucket
            {
                public readonly List<Vector3> Verts = new List<Vector3>(512);
                public readonly List<Vector3> Norms = new List<Vector3>(512);
                public readonly List<Color32> Cols = new List<Color32>(512);
                public readonly List<Vector4> Uvs = new List<Vector4>(512);
                public readonly List<int> Tris = new List<int>(1024);

                public Mesh BuildMesh(string name)
                {
                    if (Tris.Count == 0) return null;
                    var mesh = new Mesh { name = name };
                    mesh.indexFormat = Verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.SetVertices(Verts);
                    mesh.SetNormals(Norms);
                    mesh.SetColors(Cols);
                    mesh.SetUVs(0, Uvs);
                    mesh.SetTriangles(Tris, 0);
                    mesh.RecalculateBounds();
                    return mesh;
                }
            }

            sealed class UnpackedSub
            {
                public Vector3[] Verts;
                public Vector3[] Norms;
                public Color32[] Cols;
                public Vector4[] Uvs;
                public int[] Tris;
                public RealGround.Shape Shape;
            }

            sealed class UnpackedMesh
            {
                public UnpackedSub Solid;
                public UnpackedSub Leaves;
            }

            readonly float _minX;
            readonly float _minZ;
            readonly float _invSpanX;
            readonly float _invSpanZ;
            readonly int _grid;
            readonly SubBucket[] _solidCells;
            readonly SubBucket[] _leafCells;
            readonly Dictionary<Mesh, UnpackedMesh> _cache = new Dictionary<Mesh, UnpackedMesh>();
            readonly List<Vector4> _uvScratch = new List<Vector4>(256);

            public RealChunkBaker(float minX, float maxX, float minZ, float maxZ, int grid = 4)
            {
                _minX = minX;
                _minZ = minZ;
                _invSpanX = 1f / Mathf.Max(1f, maxX - minX);
                _invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);
                _grid = Mathf.Max(1, grid);
                _solidCells = new SubBucket[_grid * _grid];
                _leafCells = new SubBucket[_grid * _grid];
            }

            static UnpackedSub ExtractSub(Vector3[] allV, Vector3[] allN, Color32[] allC, List<Vector4> allUv, int[] subTris)
            {
                if (subTris == null || subTris.Length == 0 || allV == null || allV.Length == 0)
                    return null;

                int totalV = allV.Length;
                bool hasN = allN != null && allN.Length == totalV;
                bool hasC = allC != null && allC.Length == totalV;
                bool hasU = allUv != null && allUv.Count == totalV;
                Color32 white32 = new Color32(255, 255, 255, 255);

                var remap = new int[totalV];
                for (int i = 0; i < totalV; i++) remap[i] = -1;

                var vList = new List<Vector3>(subTris.Length / 2);
                var nList = new List<Vector3>(subTris.Length / 2);
                var cList = new List<Color32>(subTris.Length / 2);
                var uList = new List<Vector4>(subTris.Length / 2);
                var tOut = new int[subTris.Length];

                for (int t = 0; t < subTris.Length; t++)
                {
                    int orig = subTris[t];
                    int mapped = remap[orig];
                    if (mapped < 0)
                    {
                        mapped = vList.Count;
                        remap[orig] = mapped;
                        vList.Add(allV[orig]);
                        nList.Add(hasN ? allN[orig] : Vector3.up);
                        cList.Add(hasC ? allC[orig] : white32);
                        uList.Add(hasU ? allUv[orig] : Vector4.zero);
                    }
                    tOut[t] = mapped;
                }

                return new UnpackedSub
                {
                    Verts = vList.ToArray(),
                    Norms = nList.ToArray(),
                    Cols = cList.ToArray(),
                    Uvs = uList.ToArray(),
                    Tris = tOut
                };
            }

            UnpackedMesh GetUnpacked(Mesh mesh)
            {
                UnpackedMesh data;
                if (_cache.TryGetValue(mesh, out data))
                    return data;

                var allV = mesh.vertices;
                var allN = mesh.normals;
                var allC = mesh.colors32;
                _uvScratch.Clear();
                mesh.GetUVs(0, _uvScratch);

                data = new UnpackedMesh();
                int subCount = mesh.subMeshCount;
                if (subCount >= 1)
                {
                    int[] tris0 = mesh.GetTriangles(0);
                    bool sub0IsLeaves = tris0 != null && tris0.Length > 0
                        && _uvScratch.Count == allV.Length && _uvScratch[tris0[0]].z >= 99.5f;
                    if (sub0IsLeaves)
                        data.Leaves = ExtractSub(allV, allN, allC, _uvScratch, tris0);
                    else
                        data.Solid = ExtractSub(allV, allN, allC, _uvScratch, tris0);
                }
                if (subCount >= 2)
                {
                    int[] tris1 = mesh.GetTriangles(1);
                    data.Leaves = ExtractSub(allV, allN, allC, _uvScratch, tris1);
                }

                _cache[mesh] = data;
                return data;
            }

            static void AppendSub(SubBucket dst, UnpackedSub src, Vector3 pos, Quaternion rot, Vector3 scale,
                                  GroundFit fit = GroundFit.None)
            {
                Vector3[] verts = src.Verts, norms = src.Norms;
                Vector4[] uvs = src.Uvs;
                if (fit != GroundFit.None)
                {
                    if (src.Shape == null) src.Shape = RealGround.Describe(verts, norms, uvs, src.Tris);
                    RealGround.FitPiece(fit, src.Shape, ref pos, ref rot, scale, ref verts, ref norms, ref uvs);
                }
                int vCount = src.Verts.Length;
                float invSx = Mathf.Abs(scale.x) > 1e-5f ? (1f / scale.x) : 1f;
                float invSy = Mathf.Abs(scale.y) > 1e-5f ? (1f / scale.y) : 1f;
                float invSz = Mathf.Abs(scale.z) > 1e-5f ? (1f / scale.z) : 1f;
                Vector3 invScale = new Vector3(invSx, invSy, invSz);
                bool flip = (scale.x * scale.y * scale.z) < 0f;

                int baseIdx = dst.Verts.Count;
                for (int i = 0; i < vCount; i++)
                {
                    dst.Verts.Add(pos + rot * Vector3.Scale(verts[i], scale));
                    Vector3 n = rot * Vector3.Scale(norms[i], invScale);
                    dst.Norms.Add(n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up);
                    dst.Cols.Add(src.Cols[i]);
                    dst.Uvs.Add(uvs[i]);
                }

                int[] tris = src.Tris;
                if (!flip)
                {
                    for (int t = 0; t < tris.Length; t++)
                        dst.Tris.Add(baseIdx + tris[t]);
                }
                else
                {
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        dst.Tris.Add(baseIdx + tris[t]);
                        dst.Tris.Add(baseIdx + tris[t + 2]);
                        dst.Tris.Add(baseIdx + tris[t + 1]);
                    }
                }
            }

            public void Add(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, GroundFit fit = GroundFit.None)
            {
                if (mesh == null) return;
                UnpackedMesh data = GetUnpacked(mesh);
                if (data.Solid == null && data.Leaves == null) return;

                int cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - _minX) * _invSpanX * _grid), 0, _grid - 1);
                int cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - _minZ) * _invSpanZ * _grid), 0, _grid - 1);
                int cellIdx = cz * _grid + cx;

                if (data.Solid != null)
                {
                    SubBucket sb = _solidCells[cellIdx];
                    if (sb == null) { sb = new SubBucket(); _solidCells[cellIdx] = sb; }
                    AppendSub(sb, data.Solid, pos, rot, scale, fit);
                }
                if (data.Leaves != null)
                {
                    SubBucket lb = _leafCells[cellIdx];
                    if (lb == null) { lb = new SubBucket(); _leafCells[cellIdx] = lb; }
                    AppendSub(lb, data.Leaves, pos, rot, scale);
                }
            }

            public void Emit(string prefix, Transform parent, Material solidMat, bool castShadows)
            {
                Material leafMat = null;
                for (int cz = 0; cz < _grid; cz++)
                {
                    for (int cx = 0; cx < _grid; cx++)
                    {
                        int idx = cz * _grid + cx;
                        SubBucket sb = _solidCells[idx];
                        if (sb != null && sb.Tris.Count > 0)
                        {
                            string chunkName = prefix + "_" + cx + "_" + cz;
                            Mesh sm = sb.BuildMesh(chunkName);
                            if (sm != null)
                                BiomePlaceUtil.PlaceSceneryMesh(chunkName, parent, sm, solidMat,
                                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                        }

                        SubBucket lb = _leafCells[idx];
                        if (lb != null && lb.Tris.Count > 0)
                        {
                            if (leafMat == null) leafMat = RealLook.Leaves();
                            string leafName = prefix + "_Leaves_" + cx + "_" + cz;
                            Mesh lm = lb.BuildMesh(leafName);
                            if (lm != null)
                                BiomePlaceUtil.PlaceSceneryMesh(leafName, parent, lm, leafMat,
                                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: false);
                        }
                    }
                }
            }
        }
    }
}
