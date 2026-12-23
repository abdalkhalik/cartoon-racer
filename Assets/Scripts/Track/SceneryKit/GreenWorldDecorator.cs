using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Stylized scenery decorators for the four green worlds: SunnyMeadow, Forest, Farm and Swamp.
    /// Brings each world up to the Sunset Mesa / Tigris Riverside bar:
    ///   1. Restyled visual-only roadside walls (dry-stone wall, woodland log rail, farm hedge/picket/split-rail,
    ///      or swamp boardwalk rail) while leaving Wall_L/Wall_R colliders untouched.
    ///   2. Dense 0-15 m roadside verge with theme ground cover and storytelling props.
    ///   3. Clustered midground groves (3-12 trees per group with clearings between) and hero landmarks.
    ///   4. Background treeline / rolling-hills layer and a two-layer 3D horizon ring.
    ///   5. One shared SceneryLit material with static batching + primitive colliders on solid props
    ///      using PhysicsAudit MustBeSolid names.
    /// </summary>
    public static class GreenWorldDecorator
    {
        struct PlacedFootprint
        {
            public float X;
            public float Z;
            public float Radius;

            public PlacedFootprint(float x, float z, float radius)
            {
                X = x;
                Z = z;
                Radius = radius;
            }
        }

        // =====================================================================================
        //  1. SUNNY MEADOW — rolling green hills, stone walls, blossom & oak groves,
        //     thatched stone cottages, duck ponds, picnic touches, rich wildflower verges
        // =====================================================================================

        public static void DecorateSunnyMeadow(Transform root, TrackDefinition def,
                                               List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            float half = def.Width * 0.5f;
            TrackField field = GetOrBuildField(def, centers);
            Material mat = MatFactory.Scenery(Color.white, 0f);

            var shadowRoot = Build.Empty("MeadowProps_Shadow", root);
            var detailRoot = Build.Empty("MeadowProps_Detail", root);
            var chunkRoot = Build.Empty("MeadowProps_Chunks", root);
            Transform shadowTr = shadowRoot.transform;
            Transform detailTr = detailRoot.transform;
            Transform chunkTr = chunkRoot.transform;

            var placed = new List<PlacedFootprint>(720);
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 19) ^ 0x5011;
            int layoutSeed = GreenWorldLayout.LayoutSeed(def);

            var ponds = TrackTerrain.CurrentPonds ?? GreenWorldLayout.ComputeMeadowPonds(field, centers, rights);
            var lane = (TrackTerrain.CurrentMeadowLane.Points != null && TrackTerrain.CurrentMeadowLane.Points.Length >= 2)
                ? TrackTerrain.CurrentMeadowLane
                : GreenWorldLayout.ComputeMeadowCountryLane(field, centers, rights, ponds, layoutSeed);

            // ---- 1. Restyled dry-stone walls & open rustic rail stretches (visual only) ----
            BuildMeadowWalls(root, shadowTr, detailTr, mat, half, centers, rights, field, worldSeed);

            // ---- 2. Dual duck ponds with glossy water, swimming ducks, reeds, benches & overhanging blossoms ----
            PlaceMeadowDuckPonds(root, shadowTr, detailTr, mat, half, field, ponds, placed, worldSeed);

            // ---- 3. Stone cottages with thatched roofs + garden blossom trees & picnic touches ----
            PlaceMeadowCottages(shadowTr, detailTr, mat, half, centers, rights, field, ponds, lane, placed, worldSeed);

            // ---- 4. Tidy little apple/cherry blossom orchard tucked in a sunlit infield paddock ----
            Vector3 orchardCenter;
            bool hasOrchard = PlaceMeadowOrchard(shadowTr, detailTr, mat, half, field, ponds, lane, placed, layoutSeed, out orchardCenter);

            // ---- 5. Winding country lane stone-wall stretches, shade trees & flowering verges ----
            PlaceMeadowCountryLaneProps(shadowTr, detailTr, mat, half, field, ponds, lane, placed, layoutSeed);

            // ---- 6. Pastoral hedgerows dividing infield & outer meadows into countryside paddocks ----
            PlaceMeadowHedgerows(shadowTr, chunkTr, mat, half, field, ponds, lane, orchardCenter, hasOrchard, placed, layoutSeed);

            // ---- 7. Clustered midground & infield blossom, oak, plane & poplar groves ----
            PlaceMeadowGroves(shadowTr, detailTr, mat, half, centers, rights, field, ponds, lane, placed, worldSeed);

            // ---- 8. Sunlit wildflower meadows + dense 0-15 m roadside verge ----
            PlaceMeadowFlowerMeadows(chunkTr, mat, half, field, ponds, lane, placed, layoutSeed);
            PlaceMeadowVerge(shadowTr, detailTr, mat, half, centers, rights, field, ponds, placed, worldSeed);

            // ---- 9. Background rolling-hill treeline copses (68-195 m out, low-poly chunked) ----
            PlaceMeadowBackgroundLayer(chunkTr, mat, half, centers, rights, field, placed, worldSeed);

            // ---- 10. Horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
            if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);
        }

        static void BuildMeadowWalls(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                     Material mat, float half, List<Vector3> centers, List<Vector3> rights,
                                     TrackField field, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var wallBuilder = new SceneryMeshBuilder();
            Color[] stoneCols =
            {
                new Color(0.72f, 0.68f, 0.58f), // warm Cotswold cream-buff
                new Color(0.63f, 0.61f, 0.55f), // cool meadow limestone grey
                new Color(0.76f, 0.71f, 0.60f), // sunlit sand-cream fieldstone
                new Color(0.58f, 0.56f, 0.49f)  // weathered stone
            };
            Color[] capCols =
            {
                new Color(0.82f, 0.79f, 0.71f),
                new Color(0.76f, 0.74f, 0.66f),
                new Color(0.68f, 0.71f, 0.58f)  // slightly mossy coping stone
            };
            Color mossAO = new Color(0.28f, 0.34f, 0.22f);

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;
                bool[] openMask = ComputeZoneMask(centers, sideSign, openSlotsOutOfFive: 2, phaseA: 10, phaseB: 22);

                // Force left side of opening straight to showcase dry-stone wall and right side open rail + verge.
                for (int i = 6; i <= 34 && i < n; i++)
                    openMask[i] = sideSign > 0;

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.75f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Vector3 outDir = OutwardDir(mid, centers[i], rights[i], sideSign);
                    int bSeed = worldSeed + sideIdx * 10007 + i * 83;

                    if (!openMask[i])
                    {
                        float hVar = (SceneryNoise.Hash(bSeed, 1, 7) - 0.5f) * 0.07f;
                        Vector3 basePos = mid + outDir * 0.40f;
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(basePos.x, basePos.z)) - 0.28f;
                        float lowerTopY = mid.y + 0.56f + hVar;

                        Color sc = stoneCols[ModHash(bSeed, stoneCols.Length)];
                        Color st = Color.Lerp(sc, capCols[0], 0.25f);
                        wallBuilder.AddStoneBlock(
                            new Vector3(basePos.x, groundY, basePos.z), fwd,
                            halfWidth: 0.36f, height: Mathf.Max(0.45f, lowerTopY - groundY),
                            halfLength: segLen * 0.51f, topTaper: 0.90f,
                            sideCol: sc, topCol: st, baseAOCol: mossAO);

                        // Staggered rounded coping stone course.
                        Vector3 capPos = p1 + outDir * 0.40f;
                        Color cc = capCols[ModHash(bSeed + 17, capCols.Length)];
                        wallBuilder.AddStoneBlock(
                            new Vector3(capPos.x, p1.y + 0.52f, capPos.z), fwd,
                            halfWidth: 0.37f, height: 0.32f + (SceneryNoise.Hash(bSeed, 5, 19) - 0.5f) * 0.06f,
                            halfLength: Mathf.Clamp(segLen * 0.49f, 0.60f, 1.85f), topTaper: 0.84f,
                            sideCol: cc, topCol: Palette.Lighter(cc, 0.10f), baseAOCol: sc);
                    }
                    else
                    {
                        // Low mossy stone kerb + rustic timber post-and-rail visual wall along open meadow straights.
                        Vector3 curbPos = mid + outDir * 0.36f;
                        float groundY = Mathf.Min(mid.y, field.SampleVisualY(curbPos.x, curbPos.z)) - 0.24f;
                        Color sc = stoneCols[ModHash(bSeed, stoneCols.Length)];
                        wallBuilder.AddStoneBlock(
                            new Vector3(curbPos.x, groundY, curbPos.z), fwd,
                            halfWidth: 0.30f, height: Mathf.Max(0.35f, mid.y + 0.30f - groundY),
                            halfLength: segLen * 0.51f, topTaper: 0.85f,
                            sideCol: sc, topCol: capCols[2], baseAOCol: mossAO);

                        Color woodMid = new Color(0.54f, 0.41f, 0.26f);
                        Color woodDark = Palette.Darker(woodMid, 0.42f);
                        Vector3 railPos = mid + outDir * 0.44f;
                        wallBuilder.AddStoneBlock(
                            new Vector3(railPos.x, mid.y + 0.82f, railPos.z), fwd,
                            halfWidth: 0.055f, height: 0.13f, halfLength: segLen * 0.51f, topTaper: 1.0f,
                            sideCol: woodMid, topCol: Palette.Lighter(woodMid, 0.10f), baseAOCol: woodDark);
                        if ((i & 1) == 0)
                        {
                            Vector3 postPos = p0 + outDir * 0.44f;
                            wallBuilder.AddStoneBlock(
                                new Vector3(postPos.x, groundY, postPos.z), fwd,
                                halfWidth: 0.10f, height: Mathf.Max(0.9f, p0.y + 1.06f - groundY), halfLength: 0.10f, topTaper: 0.94f,
                                sideCol: woodMid, topCol: Palette.Lighter(woodMid, 0.12f), baseAOCol: woodDark);
                        }
                    }
                }
            }

            if (wallBuilder.TriangleCount > 0)
            {
                PlaceSceneryMesh("MeadowStoneWall", shadowTr, wallBuilder.ToMesh("MeadowStoneWall"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        static void PlaceMeadowDuckPonds(Transform root, Transform shadowTr, Transform detailTr, Material mat,
                                         float half, TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                         List<PlacedFootprint> placed, int worldSeed)
        {
            if (ponds == null || ponds.Count == 0) return;

            Material waterMat = MatFactory.Solid(new Color(0.18f, 0.47f, 0.56f), smoothness: 0.86f, metallic: 0.08f);

            for (int pIdx = 0; pIdx < ponds.Count; pIdx++)
            {
                var pond = ponds[pIdx];
                Mesh waterMesh = GreenWorldMeshes.BuildPondWaterMesh(pond, worldSeed + pIdx * 97);
                var wGo = Build.MeshObject("DuckPond_" + pIdx, root, waterMesh, waterMat, addCollider: false);
                wGo.isStatic = true;
                var wMr = wGo.GetComponent<MeshRenderer>();
                if (wMr != null) wMr.shadowCastingMode = ShadowCastingMode.Off;

                float maxR = Mathf.Max(pond.RadiusX, pond.RadiusZ);
                placed.Add(new PlacedFootprint(pond.Center.x, pond.Center.z, maxR * 0.92f));

                // 3-4 cute ducks floating on the pond surface + 2 floating lily-pad clusters!
                int ducks = 4;
                for (int d = 0; d < ducks; d++)
                {
                    float a = d * 1.65f + pIdx * 0.8f;
                    float rFrac = d == 0 ? 0.18f : Random.Range(0.28f, 0.56f);
                    Vector3 dp = PondWorldPoint(pond, Mathf.Cos(a) * pond.RadiusX * rFrac, Mathf.Sin(a) * pond.RadiusZ * rFrac, pond.WaterY);
                    PlaceSceneryMesh("MeadowDuck", shadowTr, GreenWorldMeshes.MeadowDuck(d & 1), mat,
                        dp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.05f, 1.30f), true);
                }
                for (int lp = 0; lp < 3; lp++)
                {
                    float a = lp * 2.1f + pIdx * 1.1f + 0.5f;
                    Vector3 lPos = PondWorldPoint(pond, Mathf.Cos(a) * pond.RadiusX * 0.62f, Mathf.Sin(a) * pond.RadiusZ * 0.62f, pond.WaterY);
                    PlaceSceneryMesh("LilyPads", detailTr, GreenWorldMeshes.LilyPadCluster((pIdx + lp) % 3), mat,
                        lPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.15f), false);
                }

                // Ring the duck pond edge with reeds, wildflowers, mossy shore boulders and a shade blossom/plane tree.
                const int shoreItems = 12;
                for (int s = 0; s < shoreItems; s++)
                {
                    float a = (s / (float)shoreItems) * (Mathf.PI * 2f) + Random.Range(-0.2f, 0.2f);
                    float lx = Mathf.Cos(a) * (pond.RadiusX + Random.Range(0.6f, 2.4f));
                    float lz = Mathf.Sin(a) * (pond.RadiusZ + Random.Range(0.6f, 2.4f));
                    Vector3 sp = PondWorldPoint(pond, lx, lz, 0f);
                    if (!field.IsClearOfRoad(sp, half + 4.5f)) continue;
                    sp.y = field.SampleVisualY(sp.x, sp.z);

                    if (s % 3 == 0)
                    {
                        PlaceSceneryMesh("Reeds", detailTr, FoliageMeshes.ReedsAndCattails(s % 3), mat,
                            sp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.25f), false);
                    }
                    else if (s % 3 == 1)
                    {
                        var rockGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.MossyBoulder(s % 2), mat,
                            sp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.65f, 1.05f), true);
                        AddSimpleBoxCollider(rockGo, new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 1.2f));
                    }
                    else
                    {
                        PlaceSceneryMesh("Wildflower", detailTr, FoliageMeshes.WildflowerClump(s % 4), mat,
                            sp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.0f, 1.45f), false);
                    }
                }

                // Pair each pond with overhanging blossom/plane trees & a lakeside wooden bench!
                for (int t = 0; t < 2; t++)
                {
                    float ta = t == 0 ? 0.45f : 3.45f;
                    Vector3 treePos = PondWorldPoint(pond, Mathf.Cos(ta) * (pond.RadiusX + 3.8f), Mathf.Sin(ta) * (pond.RadiusZ + 3.4f), 0f);
                    if (field.IsClearOfRoad(treePos, half + 6.5f) && field.IsClearOfShortcut(treePos, 9f) && HasSpace(placed, treePos.x, treePos.z, 3.6f))
                    {
                        treePos.y = field.SampleVisualY(treePos.x, treePos.z);
                        BroadleafSpecies sp = t == 0 ? BroadleafSpecies.Blossom : BroadleafSpecies.Plane;
                        var tGo = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(sp, (pIdx + t) % 3),
                            mat, treePos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.05f, 1.22f), true);
                        AddSimpleCapsuleCollider(tGo, new Vector3(0f, 2.2f, 0f), 0.48f, 4.4f);
                        placed.Add(new PlacedFootprint(treePos.x, treePos.z, 3.8f));
                    }
                }

                Vector3 benchPos = PondWorldPoint(pond, 0f, -(pond.RadiusZ + 3.0f), 0f);
                if (field.IsClearOfRoad(benchPos, half + 5.5f) && HasSpace(placed, benchPos.x, benchPos.z, 2.0f))
                {
                    benchPos.y = field.SampleVisualY(benchPos.x, benchPos.z);
                    Vector3 toPond = pond.Center - benchPos;
                    toPond.y = 0f;
                    Quaternion bRot = toPond.sqrMagnitude > 0.1f ? Quaternion.LookRotation(toPond.normalized, Vector3.up) : Quaternion.identity;
                    var bGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.MeadowWellOrBench(1), mat, benchPos, bRot, Vector3.one, true);
                    AddSimpleBoxCollider(bGo, new Vector3(0f, 0.5f, 0f), new Vector3(2.2f, 1.0f, 0.9f));
                    placed.Add(new PlacedFootprint(benchPos.x, benchPos.z, 2.0f));
                }
            }
        }

        static void PlaceMeadowCottages(Transform shadowTr, Transform detailTr, Material mat, float half,
                                        List<Vector3> centers, List<Vector3> rights, TrackField field,
                                        List<GreenWorldLayout.PondSite> ponds, GreenWorldLayout.MeadowLanePath lane,
                                        List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            // Place 6 storybook thatched stone cottages facing the track at scenic intervals (including opening sightline!).
            int[] targetWps = { 24 % n, 68 % n, 118 % n, (n * 45) / 100, (n * 68) / 100, (n * 86) / 100 };
            int[] targetSides = { 1, -1, 1, 1, -1, 1 };

            for (int k = 0; k < targetWps.Length; k++)
            {
                int wp = targetWps[k];
                int side = targetSides[k];
                Vector3 outDir = rights[wp] * side;

                Vector3 pos = Vector3.zero;
                bool ok = false;
                for (float off = 18f; off <= 44f; off += 5f)
                {
                    Vector3 cand = centers[wp] + outDir * (half + off);
                    if (!field.IsClearOfRoad(cand, half + 12.5f)) continue;
                    if (!field.IsClearOfShortcut(cand, 14f)) continue;
                    if (IsInsideAnyPond(ponds, cand.x, cand.z, 8.5f)) continue;
                    if (IsNearLane(lane, cand.x, cand.z, 9.5f)) continue;
                    if (!HasSpace(placed, cand.x, cand.z, 10.5f)) continue;
                    pos = cand;
                    ok = true;
                    break;
                }
                if (!ok) continue;

                pos.y = field.SampleVisualY(pos.x, pos.z);
                Vector3 faceRoad = -outDir;
                faceRoad.y = 0f;
                if (faceRoad.sqrMagnitude < 0.01f) faceRoad = Vector3.forward;
                Quaternion rot = Quaternion.LookRotation(faceRoad.normalized, Vector3.up)
                               * Quaternion.Euler(0f, Random.Range(-18f, 18f), 0f);
                Vector3 cRight = rot * Vector3.right;
                Vector3 cFwd = rot * Vector3.forward;

                var cotGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.StoneCottage(k & 1), mat,
                    pos, rot, Vector3.one * Random.Range(0.96f, 1.12f), true);
                AddSimpleBoxCollider(cotGo, new Vector3(0f, 3.2f, 0f), new Vector3(9.4f, 6.4f, 7.6f));
                placed.Add(new PlacedFootprint(pos.x, pos.z, 8.5f));

                // Dress the cottage garden with a blossom tree, flowering bushes, picnic table and well/bench!
                Vector3 gardenTree = pos + cRight * 6.8f + cFwd * 1.5f;
                if (field.IsClearOfRoad(gardenTree, half + 6.2f) && !IsInsideAnyPond(ponds, gardenTree.x, gardenTree.z, 3f) && HasSpace(placed, gardenTree.x, gardenTree.z, 3.0f))
                {
                    gardenTree.y = field.SampleVisualY(gardenTree.x, gardenTree.z);
                    var bTree = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(BroadleafSpecies.Blossom, k % 3),
                        mat, gardenTree, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.15f), true);
                    AddSimpleCapsuleCollider(bTree, new Vector3(0f, 2.2f, 0f), 0.45f, 4.4f);
                    placed.Add(new PlacedFootprint(gardenTree.x, gardenTree.z, 3.2f));
                }

                Vector3 picnicPos = pos - cRight * 5.8f + cFwd * 3.8f;
                if (field.IsClearOfRoad(picnicPos, half + 5.5f) && !IsInsideAnyPond(ponds, picnicPos.x, picnicPos.z, 3f))
                {
                    picnicPos.y = field.SampleVisualY(picnicPos.x, picnicPos.z);
                    var picGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.PicnicSet(0), mat,
                        picnicPos, rot * Quaternion.Euler(0f, 20f, 0f), Vector3.one, true);
                    AddSimpleBoxCollider(picGo, new Vector3(0f, 0.48f, 0f), new Vector3(2.2f, 0.96f, 1.9f));
                    placed.Add(new PlacedFootprint(picnicPos.x, picnicPos.z, 2.0f));
                }

                Vector3 wellPos = pos + cRight * 3.8f + cFwd * 5.4f;
                if (field.IsClearOfRoad(wellPos, half + 5.2f) && !IsInsideAnyPond(ponds, wellPos.x, wellPos.z, 2.5f))
                {
                    wellPos.y = field.SampleVisualY(wellPos.x, wellPos.z);
                    var wellGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.MeadowWellOrBench(k & 1), mat,
                        wellPos, rot, Vector3.one, true);
                    AddSimpleBoxCollider(wellGo, new Vector3(0f, 0.7f, 0f), new Vector3(1.6f, 1.4f, 1.5f));
                }

                for (int fl = 0; fl < 3; fl++)
                {
                    Vector3 fp = pos + cFwd * 4.4f + cRight * ((fl - 1) * 3.2f);
                    if (!field.IsClearOfRoad(fp, half + 3.8f)) continue;
                    fp.y = field.SampleVisualY(fp.x, fp.z);
                    PlaceSceneryMesh("FloweringBush", shadowTr, FoliageMeshes.FloweringBush((k + fl) % 3), mat,
                        fp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.15f), true);
                }
            }
        }

        static bool PlaceMeadowOrchard(Transform shadowTr, Transform detailTr, Material mat, float half,
                                       TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                       GreenWorldLayout.MeadowLanePath lane, List<PlacedFootprint> placed,
                                       int layoutSeed, out Vector3 orchardCenter)
        {
            orchardCenter = Vector3.zero;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.48f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.48f;

            Vector2[] candidates =
            {
                new Vector2( 0.04f,  0.10f),
                new Vector2(-0.18f,  0.14f),
                new Vector2( 0.22f, -0.06f),
                new Vector2(-0.24f, -0.10f),
                new Vector2( 0.08f, -0.22f),
                new Vector2( 0.00f,  0.26f)
            };

            Vector3 chosen = Vector3.zero;
            bool found = false;
            for (int c = 0; c < candidates.Length; c++)
            {
                Vector3 cand = field.TrackMid + new Vector3(candidates[c].x * spanX, 0f, candidates[c].y * spanZ);
                if (!field.IsClearOfRoad(cand, half + 24f) || !field.IsClearOfShortcut(cand, 22f)) continue;
                if (IsInsideAnyPond(ponds, cand.x, cand.z, 18f)) continue;
                if (IsNearLane(lane, cand.x, cand.z, 14f)) continue;
                if (!HasSpace(placed, cand.x, cand.z, 16f)) continue;
                chosen = cand;
                found = true;
                break;
            }
            if (!found) return false;

            orchardCenter = chosen;
            float cosA = GreenWorldLayout.MeadowPaddockCos;
            float sinA = GreenWorldLayout.MeadowPaddockSin;
            Vector3 axX = new Vector3(cosA, 0f, -sinA);
            Vector3 axZ = new Vector3(sinA, 0f,  cosA);

            // Tidy 4x3 orchard grid of pink & cream-white blossom trees!
            const int cols = 4;
            const int rows = 3;
            const float spacing = 8.6f;
            int planted = 0;

            for (int r = 0; r < rows; r++)
            {
                for (int col = 0; col < cols; col++)
                {
                    float lx = (col - (cols - 1) * 0.5f) * spacing + Random.Range(-0.55f, 0.55f);
                    float lz = (r - (rows - 1) * 0.5f) * spacing + Random.Range(-0.55f, 0.55f);
                    Vector3 p = chosen + axX * lx + axZ * lz;
                    if (!field.IsClearOfRoad(p, half + 9.5f) || !field.IsClearOfShortcut(p, 10f)) continue;
                    if (IsInsideAnyPond(ponds, p.x, p.z, 5f) || IsNearLane(lane, p.x, p.z, 5.5f)) continue;
                    if (!HasSpace(placed, p.x, p.z, 3.6f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    int variant = ((col + r) % 3); // alternating pink & white blossoms
                    float sc = Random.Range(0.84f, 1.02f);
                    var tGo = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(BroadleafSpecies.Blossom, variant),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(tGo, new Vector3(0f, 2.0f, 0f), 0.44f, 4.0f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 3.4f));
                    planted++;

                    if (((col + r) & 1) == 0)
                    {
                        Vector3 fp = p + new Vector3(Random.Range(-2.0f, 2.0f), 0f, Random.Range(-2.0f, 2.0f));
                        fp.y = field.SampleVisualY(fp.x, fp.z);
                        PlaceSceneryMesh("Wildflower", detailTr, FoliageMeshes.WildflowerClump((col + r) % 4), mat,
                            fp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.0f, 1.35f), false);
                    }
                }
            }

            if (planted == 0) return false;

            // Tuck a rustic picnic table & flowering bush right along the orchard border.
            Vector3 benchPos = chosen + axZ * (rows * spacing * 0.5f + 3.2f);
            if (field.IsClearOfRoad(benchPos, half + 7f) && !IsNearLane(lane, benchPos.x, benchPos.z, 4.5f) && HasSpace(placed, benchPos.x, benchPos.z, 2.5f))
            {
                benchPos.y = field.SampleVisualY(benchPos.x, benchPos.z);
                var pGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.PicnicSet(0), mat,
                    benchPos, Quaternion.LookRotation(-axZ, Vector3.up), Vector3.one, true);
                AddSimpleBoxCollider(pGo, new Vector3(0f, 0.48f, 0f), new Vector3(2.2f, 0.96f, 1.9f));
                placed.Add(new PlacedFootprint(benchPos.x, benchPos.z, 2.5f));
            }

            return true;
        }

        static void PlaceMeadowCountryLaneProps(Transform shadowTr, Transform detailTr, Material mat, float half,
                                                TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                                GreenWorldLayout.MeadowLanePath lane, List<PlacedFootprint> placed,
                                                int layoutSeed)
        {
            var pts = lane.Points;
            if (pts == null || pts.Length < 3) return;

            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                Vector3 seg = b - a;
                seg.y = 0f;
                float len = seg.magnitude;
                if (len < 2.0f) continue;

                Vector3 fwd = seg / len;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                Quaternion segRot = Quaternion.LookRotation(fwd, Vector3.up);

                int bays = Mathf.Max(1, Mathf.RoundToInt(len / GreenWorldMeshes.FenceBayLength));
                float bayLen = len / bays;

                for (int side = -1; side <= 1; side += 2)
                {
                    bool stoneRun = ((i + (side > 0 ? 1 : 0)) % 3) != 2;
                    for (int k = 0; k < bays; k++)
                    {
                        float t = k / (float)bays;
                        Vector3 p = Vector3.Lerp(a, b, t) + right * (side * (lane.HalfWidth + 1.35f));
                        if (!field.IsClearOfRoad(p, half + 8.5f) || !field.IsClearOfShortcut(p, 8.5f)) continue;
                        if (IsInsideAnyPond(ponds, p.x, p.z, 4.0f)) continue;
                        p.y = field.SampleVisualY(p.x, p.z);

                        if (stoneRun && HasSpace(placed, p.x, p.z, 1.8f))
                        {
                            float zScale = bayLen / GreenWorldMeshes.FenceBayLength;
                            PlaceSceneryMesh("LaneWall", shadowTr, GreenWorldMeshes.StoneWallSegment((i + k) % 3),
                                mat, p, segRot, new Vector3(0.85f, 0.85f, zScale), castShadows: true);
                        }
                        else if ((k & 1) == 0)
                        {
                            Vector3 wp = p + right * (side * 0.6f);
                            wp.y = field.SampleVisualY(wp.x, wp.z);
                            PlaceSceneryMesh("Wildflower", detailTr, FoliageMeshes.WildflowerClump((i + k) % 4), mat,
                                wp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.0f, 1.4f), false);
                        }
                    }

                    // Occasional shady oak or blossom tree overlooking the country lane!
                    if (i % 3 == (side > 0 ? 1 : 0))
                    {
                        Vector3 tp = (a + b) * 0.5f + right * (side * (lane.HalfWidth + Random.Range(4.8f, 7.5f)));
                        if (field.IsClearOfRoad(tp, half + 9.0f) && field.IsClearOfShortcut(tp, 9.5f)
                            && !IsInsideAnyPond(ponds, tp.x, tp.z, 4.5f) && HasSpace(placed, tp.x, tp.z, 4.2f)
                            && LightWorldHelper.KeepTreeOnLight())
                        {
                            tp.y = field.SampleVisualY(tp.x, tp.z);
                            BroadleafSpecies sp = (i % 2 == 0) ? BroadleafSpecies.Blossom : BroadleafSpecies.Oak;
                            var go = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(sp, i % 3),
                                mat, tp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.18f), true);
                            AddSimpleCapsuleCollider(go, new Vector3(0f, 2.2f, 0f), 0.48f, 4.4f);
                            placed.Add(new PlacedFootprint(tp.x, tp.z, 3.8f));
                        }
                    }
                }
            }
        }

        static void PlaceMeadowHedgerows(Transform shadowTr, Transform chunkTr, Material mat, float half,
                                         TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                         GreenWorldLayout.MeadowLanePath lane, Vector3 orchardCenter, bool hasOrchard,
                                         List<PlacedFootprint> placed, int layoutSeed)
        {
            float pad = 118f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            float cosA = GreenWorldLayout.MeadowPaddockCos;
            float sinA = GreenWorldLayout.MeadowPaddockSin;
            float cellW = GreenWorldLayout.MeadowPaddockW;
            float cellH = GreenWorldLayout.MeadowPaddockH;

            // Compute rotated paddock bounding indices covering the whole world box.
            float rMinX = float.MaxValue, rMaxX = float.MinValue;
            float rMinZ = float.MaxValue, rMaxZ = float.MinValue;
            Vector2[] corners =
            {
                new Vector2(minX, minZ), new Vector2(maxX, minZ),
                new Vector2(maxX, maxZ), new Vector2(minX, maxZ)
            };
            for (int c = 0; c < 4; c++)
            {
                float rx = corners[c].x * cosA - corners[c].y * sinA;
                float rz = corners[c].x * sinA + corners[c].y * cosA;
                if (rx < rMinX) rMinX = rx;
                if (rx > rMaxX) rMaxX = rx;
                if (rz < rMinZ) rMinZ = rz;
                if (rz > rMaxZ) rMaxZ = rz;
            }

            int ixMin = Mathf.FloorToInt(rMinX / cellW);
            int ixMax = Mathf.CeilToInt(rMaxX / cellW);
            int izMin = Mathf.FloorToInt(rMinZ / cellH);
            int izMax = Mathf.CeilToInt(rMaxZ / cellH);

            var hedgeShadowBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);
            var hedgeFarBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            Vector3 dirAlongZ = new Vector3(sinA, 0f, cosA).normalized;  // constant rx, +rz
            Vector3 dirAlongX = new Vector3(cosA, 0f, -sinA).normalized; // constant rz, +rx
            Quaternion rotAlongZ = Quaternion.LookRotation(dirAlongZ, Vector3.up);
            Quaternion rotAlongX = Quaternion.LookRotation(dirAlongX, Vector3.up);

            float bay = FoliageMeshes.MeadowHedgeBayLength;

            // 1. Vertical paddock divider hedgerows (constant rx = ix * cellW).
            for (int ix = ixMin; ix <= ixMax; ix++)
            {
                float rx = ix * cellW;
                int segIdx = 0;
                for (float rz = rMinZ; rz < rMaxZ; rz += bay)
                {
                    segIdx++;
                    // Leave organic farm-gate openings & avoid rigidly sealing every grid corner.
                    if ((segIdx % 7) == 0) continue;

                    float wx = rx * cosA + rz * sinA;
                    float wz = -rx * sinA + rz * cosA;
                    Vector3 p = new Vector3(wx, 0f, wz);
                    Vector3 pMid = p + dirAlongZ * (bay * 0.5f);

                    TryPlaceMeadowHedgerowBay(p, pMid, rotAlongZ, segIdx + ix * 17, half, field, ponds, lane,
                        orchardCenter, hasOrchard, placed, shadowTr, mat, hedgeShadowBaker, hedgeFarBaker);
                }
            }

            // 2. Horizontal paddock divider hedgerows (constant rz = iz * cellH).
            for (int iz = izMin; iz <= izMax; iz++)
            {
                float rz = iz * cellH;
                int segIdx = 0;
                for (float rx = rMinX; rx < rMaxX; rx += bay)
                {
                    segIdx++;
                    if ((segIdx % 8) == 0) continue;

                    float wx = rx * cosA + rz * sinA;
                    float wz = -rx * sinA + rz * cosA;
                    Vector3 p = new Vector3(wx, 0f, wz);
                    Vector3 pMid = p + dirAlongX * (bay * 0.5f);

                    TryPlaceMeadowHedgerowBay(p, pMid, rotAlongX, segIdx + iz * 23, half, field, ponds, lane,
                        orchardCenter, hasOrchard, placed, shadowTr, mat, hedgeShadowBaker, hedgeFarBaker);
                }
            }

            hedgeShadowBaker.Emit("MeadowHedgeNear", chunkTr, mat, castShadows: true);
            hedgeFarBaker.Emit("MeadowHedgeFar", chunkTr, mat, castShadows: false);
        }

        static void TryPlaceMeadowHedgerowBay(Vector3 p, Vector3 pMid, Quaternion rot, int hashKey, float half,
                                              TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                              GreenWorldLayout.MeadowLanePath lane, Vector3 orchardCenter, bool hasOrchard,
                                              List<PlacedFootprint> placed, Transform shadowTr, Material mat,
                                              SpatialChunkBaker nearBaker, SpatialChunkBaker farBaker)
        {
            float dist, baseY;
            int nearWp;
            field.QueryTrack(pMid.x, pMid.z, out dist, out baseY, out nearWp);
            if (dist < half + 11.5f || dist > 128f) return;
            if (!field.IsClearOfRoad(p, half + 10.5f) || !field.IsClearOfRoad(pMid, half + 10.5f)) return;
            if (!field.IsClearOfShortcut(pMid, 10.5f)) return;
            if (IsInsideAnyPond(ponds, pMid.x, pMid.z, 5.5f)) return;
            if (IsNearLane(lane, pMid.x, pMid.z, 6.2f)) return;
            if (hasOrchard && Vector2.Distance(new Vector2(pMid.x, pMid.z), new Vector2(orchardCenter.x, orchardCenter.z)) < 18f) return;
            if (!HasSpace(placed, pMid.x, pMid.z, 2.2f)) return;

            p.y = field.SampleVisualY(p.x, p.z);
            float yScale = 0.92f + 0.24f * SceneryNoise.Hash(hashKey, 7, 43);
            Mesh segMesh = FoliageMeshes.MeadowHedgerowBay(hashKey % 3);

            if (dist < 78f)
                nearBaker.Add(segMesh, p, rot, new Vector3(1.0f, yScale, 1.0f), normalUpBias: 0.35f);
            else
                farBaker.Add(segMesh, p, rot, new Vector3(1.08f, yScale * 1.05f, 1.0f), normalUpBias: 0.35f);

            // Punctuate meadow hedgerows with occasional hedgerow oak/blossom trees so they read lushly from the air!
            if ((hashKey % 5) == 0 && HasSpace(placed, pMid.x, pMid.z, 4.6f))
            {
                Vector3 tp = pMid;
                tp.y = field.SampleVisualY(tp.x, tp.z);
                if (dist < 82f)
                {
                    if (!LightWorldHelper.KeepTreeOnLight()) return;
                    BroadleafSpecies sp = (hashKey % 15 == 0) ? BroadleafSpecies.Blossom : BroadleafSpecies.Oak;
                    float sc = Random.Range(0.92f, 1.24f);
                    var tGo = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(sp, hashKey % 3),
                        mat, tp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(tGo, new Vector3(0f, 2.2f, 0f), 0.48f, 4.4f);
                    placed.Add(new PlacedFootprint(tp.x, tp.z, 3.8f * sc));
                }
                else
                {
                    farBaker.Add(FoliageMeshes.MeadowFarBroadleaf(hashKey % 3), tp,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.05f, 1.38f), normalUpBias: 0.35f);
                    placed.Add(new PlacedFootprint(tp.x, tp.z, 4.5f));
                }
            }
        }

        static void PlaceMeadowGroves(Transform shadowTr, Transform detailTr, Material mat, float half,
                                      List<Vector3> centers, List<Vector3> rights, TrackField field,
                                      List<GreenWorldLayout.PondSite> ponds, GreenWorldLayout.MeadowLanePath lane,
                                      List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            // Rich clustered groves of 5-9 broadleaf & blossom trees framing the meadows with open clearings between!
            int step = Mathf.Max(13, n / 24);
            int groveIdx = 0;

            for (int i = 6; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float mask = SceneryNoise.Value2D(i * 0.08f + side * 4.3f, 9.7f, worldSeed + 109);
                    if (mask < 0.22f) continue;

                    float dist = Random.Range(14f, 68f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(anchor, half + 10.5f) || !field.IsClearOfShortcut(anchor, 11f)) continue;
                    if (IsInsideAnyPond(ponds, anchor.x, anchor.z, 6.5f)) continue;
                    if (IsNearLane(lane, anchor.x, anchor.z, 7.5f)) continue;
                    if (!HasSpace(placed, anchor.x, anchor.z, 6.8f)) continue;

                    // Choose a grove theme: Blossom orchard copse, Oak grove, Spreading Plane grove, or Poplar stand.
                    int kind = groveIdx % 4;
                    int treeCount = Random.Range(5, 10); // 5-9 trees per grove
                    SpawnMeadowGroveAt(shadowTr, detailTr, mat, half, anchor, field, ponds, lane, placed, kind, treeCount);
                    groveIdx++;
                }
            }

            // 10 lush infield hilltop groves so the aerial view feels rich, verdant and pastoral (not empty lawn!).
            Vector3 mid = field.TrackMid;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.46f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.46f;
            Vector2[] infieldPts =
            {
                new Vector2(-0.56f,  0.18f),
                new Vector2(-0.28f,  0.34f),
                new Vector2( 0.08f,  0.32f),
                new Vector2( 0.44f,  0.28f),
                new Vector2( 0.56f, -0.02f),
                new Vector2(-0.48f, -0.18f),
                new Vector2(-0.18f, -0.28f),
                new Vector2( 0.18f, -0.26f),
                new Vector2( 0.46f, -0.24f),
                new Vector2(-0.04f, -0.02f)
            };
            for (int k = 0; k < infieldPts.Length; k++)
            {
                Vector3 anchor = mid + new Vector3(infieldPts[k].x * spanX, 0f, infieldPts[k].y * spanZ);
                if (!field.IsClearOfRoad(anchor, half + 13f) || !field.IsClearOfShortcut(anchor, 13f)) continue;
                if (IsInsideAnyPond(ponds, anchor.x, anchor.z, 8.5f)) continue;
                if (IsNearLane(lane, anchor.x, anchor.z, 7.5f)) continue;
                if (!HasSpace(placed, anchor.x, anchor.z, 6.5f)) continue;
                SpawnMeadowGroveAt(shadowTr, detailTr, mat, half, anchor, field, ponds, lane, placed, k % 4, Random.Range(5, 10));
            }
        }

        static void SpawnMeadowGroveAt(Transform shadowTr, Transform detailTr, Material mat, float half,
                                       Vector3 anchor, TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                       GreenWorldLayout.MeadowLanePath lane, List<PlacedFootprint> placed,
                                       int groveKind, int count)
        {
            int spawned = 0;
            for (int k = 0; k < count; k++)
            {
                Vector2 off = k == 0 ? Vector2.zero : Random.insideUnitCircle * Random.Range(4.8f, 16.5f);
                Vector3 p = anchor + new Vector3(off.x, 0f, off.y);
                if (!field.IsClearOfRoad(p, half + 6.8f) || !field.IsClearOfShortcut(p, 8.5f)) continue;
                if (IsInsideAnyPond(ponds, p.x, p.z, 3.5f)) continue;
                if (IsNearLane(lane, p.x, p.z, 4.8f)) continue;
                if (!HasSpace(placed, p.x, p.z, 4.2f)) continue;
                if (!LightWorldHelper.KeepTreeOnLight()) continue;

                BroadleafSpecies sp;
                if (groveKind == 0)
                    sp = (k < count - 1) ? BroadleafSpecies.Blossom : BroadleafSpecies.Oak;
                else if (groveKind == 1)
                    sp = (k % 3 == 0) ? BroadleafSpecies.Plane : BroadleafSpecies.Oak;
                else if (groveKind == 2)
                    sp = (k % 2 == 0) ? BroadleafSpecies.Blossom : BroadleafSpecies.Plane;
                else
                    sp = (k < count - 2) ? BroadleafSpecies.Poplar : BroadleafSpecies.Oak;

                p.y = field.SampleVisualY(p.x, p.z);
                float sc = k == 0 ? Random.Range(1.04f, 1.28f) : Random.Range(0.80f, 1.16f);
                var go = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(sp, Random.Range(0, 3)),
                    mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                AddSimpleCapsuleCollider(go, new Vector3(0f, 2.2f, 0f), 0.48f, 4.4f);
                placed.Add(new PlacedFootprint(p.x, p.z, 3.5f * sc));
                spawned++;
            }

            if (spawned > 0)
            {
                // Ground the grove with bushes & wildflower patches around the clearing rim.
                for (int b = 0; b < 3; b++)
                {
                    if (!LightWorldHelper.KeepClutterOnLight()) continue;
                    Vector2 off = Random.insideUnitCircle * Random.Range(3.5f, 13.0f);
                    Vector3 bp = anchor + new Vector3(off.x, 0f, off.y);
                    if (!field.IsClearOfRoad(bp, half + 4.0f) || IsInsideAnyPond(ponds, bp.x, bp.z, 2.5f) || IsNearLane(lane, bp.x, bp.z, 4.0f)) continue;
                    bp.y = field.SampleVisualY(bp.x, bp.z);
                    Mesh bush = (b == 0) ? FoliageMeshes.FloweringBush(Random.Range(0, 3)) : FoliageMeshes.GreenBush(Random.Range(0, 4));
                    PlaceSceneryMesh("Bush", shadowTr, bush, mat, bp,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.45f), true);
                }
            }
        }

        static void PlaceMeadowFlowerMeadows(Transform chunkTr, Material mat, float half, TrackField field,
                                             List<GreenWorldLayout.PondSite> ponds, GreenWorldLayout.MeadowLanePath lane,
                                             List<PlacedFootprint> placed, int layoutSeed)
        {
            const float pad = 76f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            var flowerBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);
            const float step = 15.0f;

            for (float z = minZ; z <= maxZ; z += step)
            {
                for (float x = minX; x <= maxX; x += step)
                {
                    float jx = x + (SceneryNoise.Hash(Mathf.RoundToInt(x), Mathf.RoundToInt(z), layoutSeed + 31) - 0.5f) * 9.0f;
                    float jz = z + (SceneryNoise.Hash(Mathf.RoundToInt(x), Mathf.RoundToInt(z), layoutSeed + 71) - 0.5f) * 9.0f;

                    float flZone = GreenWorldLayout.SampleMeadowFlowerPatch(jx, jz, layoutSeed);
                    if (flZone < 0.44f) continue;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(jx, jz, out dist, out baseY, out nearWp);
                    if (dist < half + 12.5f || dist > 82f) continue;

                    Vector3 p = new Vector3(jx, 0f, jz);
                    if (!field.IsClearOfShortcut(p, 7.5f)) continue;
                    if (IsInsideAnyPond(ponds, jx, jz, 3.0f) || IsNearLane(lane, jx, jz, 4.5f)) continue;

                    // Generously scaled wildflower cluster (buttercups, lavender, mixed — never lone far white dots).
                    p.y = field.SampleVisualY(jx, jz);
                    int pick = ModHash(Mathf.RoundToInt(jx * 3f) + Mathf.RoundToInt(jz * 5f), 3);
                    int flowerVar = pick == 0 ? 0 : (pick == 1 ? 2 : 3); // buttercup, purple, or mixed
                    float sc = 1.45f + 0.60f * SceneryNoise.Hash(Mathf.RoundToInt(jx), Mathf.RoundToInt(jz), layoutSeed + 131);
                    flowerBaker.Add(FoliageMeshes.WildflowerClump(flowerVar), p,
                        Quaternion.Euler(0f, SceneryNoise.Hash(Mathf.RoundToInt(jx), Mathf.RoundToInt(jz), layoutSeed + 149) * 360f, 0f),
                        Vector3.one * sc, normalUpBias: 0.60f);
                }
            }

            flowerBaker.Emit("MeadowFlowers", chunkTr, mat, castShadows: false);
        }

        static void PlaceMeadowVerge(Transform shadowTr, Transform detailTr, Material mat, float half,
                                     List<Vector3> centers, List<Vector3> rights, TrackField field,
                                     List<GreenWorldLayout.PondSite> ponds, List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            // Dense organic 0-15 m verge: wildflowers (yellow/white/purple), grass tufts, flowering bushes, picnic blankets!
            for (int i = 0; i < n; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float patch = SceneryNoise.Value2D(i * 0.14f + side * 7.7f, 3.9f, worldSeed + 311);
                    if (patch < 0.25f) continue;

                    float off = Random.value < 0.62f ? Random.Range(3.2f, 7.6f) : Random.Range(7.6f, 15.2f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + off));
                    if (!field.IsClearOfRoad(anchor, half + 3.2f) || !field.IsClearOfShortcut(anchor, 5.5f)) continue;
                    if (IsInsideAnyPond(ponds, anchor.x, anchor.z, 2.2f)) continue;

                    // 1-2 green/flowering bushes tucked along the stone wall & outer verge.
                    if (Random.value < 0.52f && LightWorldHelper.KeepClutterOnLight())
                    {
                        Vector3 bp = anchor;
                        bp.y = field.SampleVisualY(bp.x, bp.z);
                        Mesh bush = Random.value < 0.45f ? FoliageMeshes.FloweringBush(Random.Range(0, 3)) : FoliageMeshes.GreenBush(Random.Range(0, 4));
                        PlaceSceneryMesh("Bush", shadowTr, bush, mat, bp,
                            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.80f, 1.35f), true);
                    }

                    // Lush wildflower clumps + green grass tufts.
                    int flowers = LightWorldHelper.IsLight ? 1 : Random.Range(1, 3);
                    for (int f = 0; f < flowers; f++)
                    {
                        if (!LightWorldHelper.KeepClutterOnLight()) continue;
                        Vector3 fp = anchor + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
                        if (!field.IsClearOfRoad(fp, half + 3.0f) || IsInsideAnyPond(ponds, fp.x, fp.z, 1.5f)) continue;
                        fp.y = field.SampleVisualY(fp.x, fp.z);
                        PlaceSceneryMesh("Wildflower", detailTr, FoliageMeshes.WildflowerClump(Random.Range(0, 4)), mat,
                            fp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.48f), false);
                    }
                    int grasses = LightWorldHelper.IsLight ? 1 : Random.Range(1, 4);
                    for (int g = 0; g < grasses; g++)
                    {
                        if (!LightWorldHelper.KeepClutterOnLight()) continue;
                        Vector3 gp = anchor + new Vector3(Random.Range(-2.8f, 2.8f), 0f, Random.Range(-2.8f, 2.8f));
                        if (!field.IsClearOfRoad(gp, half + 2.9f) || IsInsideAnyPond(ponds, gp.x, gp.z, 1.5f)) continue;
                        gp.y = field.SampleVisualY(gp.x, gp.z);
                        PlaceSceneryMesh("GrassTuft", detailTr, FoliageMeshes.GreenGrassTuft(Random.Range(0, 3), paletteId: 0), mat,
                            gp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.90f, 1.42f), false);
                    }
                }
            }

            // Scenic roadside picnic blankets & picnic tables (~8 per lap) right outside the verge.
            int picStep = Mathf.Max(28, n / 8);
            for (int i = 16; i < n; i += picStep)
            {
                int side = ((i / picStep) % 2 == 0) ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(6.2f, 11.5f)));
                if (!field.IsClearOfRoad(p, half + 5.4f) || !field.IsClearOfShortcut(p, 7f)) continue;
                if (IsInsideAnyPond(ponds, p.x, p.z, 4f) || !HasSpace(placed, p.x, p.z, 2.6f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                int pv = (i / picStep) & 1;
                Quaternion rot = Quaternion.LookRotation(-rights[i] * side, Vector3.up) * Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
                if (pv == 0)
                {
                    var go = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.PicnicSet(0), mat, p, rot, Vector3.one, true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.48f, 0f), new Vector3(2.2f, 0.96f, 1.9f));
                }
                else
                {
                    PlaceSceneryMesh("PicnicBlanket", shadowTr, GreenWorldMeshes.PicnicSet(1), mat, p, rot, Vector3.one, true);
                }
                placed.Add(new PlacedFootprint(p.x, p.z, 2.5f));
            }
        }

        static void PlaceMeadowBackgroundLayer(Transform chunkTr, Material mat, float half,
                                               List<Vector3> centers, List<Vector3> rights, TrackField field,
                                               List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            Vector3 mid = field.TrackMid;
            int step = Mathf.Max(10, n / 26);

            const float pad = 215f;
            var farBaker = new SpatialChunkBaker(
                field.TrackMin.x - pad, field.TrackMax.x + pad,
                field.TrackMin.z - pad, field.TrackMax.z + pad, grid: 4);

            for (int i = 4; i < n; i += step)
            {
                Vector3 c = centers[i];
                Vector3 outDir = (c - mid);
                outDir.y = 0f;
                if (outDir.sqrMagnitude < 1f) outDir = rights[i];
                outDir.Normalize();
                Vector3 tangent = Vector3.Cross(Vector3.up, outDir).normalized;

                float dist = Random.Range(68f, 192f);
                Vector3 anchor = c + outDir * (half + dist);

                int count = Random.Range(4, 8);
                for (int k = 0; k < count; k++)
                {
                    Vector3 p = anchor + tangent * ((k - count * 0.5f) * Random.Range(7.5f, 14f)) + outDir * Random.Range(-14f, 16f);
                    if (!field.IsClearOfRoad(p, half + 26f) || !HasSpace(placed, p.x, p.z, 5.2f)) continue;
                    p.y = field.SampleVisualY(p.x, p.z);

                    int variant = (k == 0 && (i % 3 == 0)) ? 2 : ((i + k) & 1);
                    float sc = Random.Range(1.10f, 1.62f);
                    farBaker.Add(FoliageMeshes.MeadowFarBroadleaf(variant), p,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, normalUpBias: 0.35f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 5.2f));
                }
            }

            farBaker.Emit("MeadowFarCopses", chunkTr, mat, castShadows: false);
        }

        // =====================================================================================
        //  2. FOREST (Pine Hollow) — log-rail walls, tall/short conifers + broadleaf mix,
        //     fallen logs, mossy boulders, tree stumps, log cabins, woodland stream & footbridges,
        //     ferns & mushroom clusters
        // =====================================================================================

        public static void DecorateForest(Transform root, TrackDefinition def,
                                          List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            float half = def.Width * 0.5f;
            TrackField field = GetOrBuildField(def, centers);
            Material mat = MatFactory.Scenery(Color.white, 0f);

            var shadowRoot = Build.Empty("ForestProps_Shadow", root);
            var detailRoot = Build.Empty("ForestProps_Detail", root);
            var chunkRoot = Build.Empty("ForestProps_Chunks", root);
            Transform shadowTr = shadowRoot.transform;
            Transform detailTr = detailRoot.transform;
            Transform chunkTr = chunkRoot.transform;

            var placed = new List<PlacedFootprint>(920);
            var cabinCenters = new List<Vector3>(8);
            var outcropCenters = new List<Vector3>(8);
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 37) ^ 0xF02E;
            int layoutSeed = GreenWorldLayout.LayoutSeed(def);

            var stream = (TrackTerrain.CurrentStream.Points != null && TrackTerrain.CurrentStream.Points.Length >= 2)
                ? TrackTerrain.CurrentStream
                : GreenWorldLayout.ComputeForestStream(field, centers, rights);

            // ---- 1. Restyled chunky timber log-rail barrier + mossy base boulders (visual only) ----
            BuildForestLogWalls(root, shadowTr, mat, half, centers, rights, field, worldSeed);

            // ---- 2. Decorative woodland stream & rustic arched wooden footbridges ----
            PlaceForestStreamAndFootbridges(root, shadowTr, detailTr, mat, half, field, stream, placed);

            // ---- 3. Cozy woodland log cabins in dedicated forest glades ----
            PlaceForestCabins(shadowTr, detailTr, mat, half, centers, rights, field, stream, placed, cabinCenters, worldSeed);

            // ---- 4. Mossy granite rocky outcrops in natural woodland clearings ----
            PlaceForestRockyOutcrops(shadowTr, detailTr, mat, half, field, stream, cabinCenters, outcropCenters, placed, layoutSeed);

            // ---- 5. Layered woodland corridor (understory ferns/bushes -> young trees -> 12-26 m tall conifers & oaks/planes) ----
            PlaceForestCorridorAndUnderstory(shadowTr, detailTr, mat, half, centers, rights, field, stream, cabinCenters, outcropCenters, placed, worldSeed, layoutSeed);

            // ---- 6. Continuous mixed canopy across infield & 30-120 m slopes (with clearings, glades & outcrops) ----
            PlaceForestContinuousCanopy(chunkTr, mat, half, field, stream, cabinCenters, outcropCenters, placed, layoutSeed);

            // ---- 7. Lower-poly distant woodland (> 120 m out to the serrated evergreen horizon ring) ----
            PlaceForestFarCanopy(chunkTr, mat, half, field, layoutSeed);

            // ---- 8. Serrated evergreen horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
            if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);
        }

        static void BuildForestLogWalls(Transform sceneryRoot, Transform shadowTr, Material mat,
                                        float half, List<Vector3> centers, List<Vector3> rights,
                                        TrackField field, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var builder = new SceneryMeshBuilder();
            Color barkDark  = new Color(0.18f, 0.12f, 0.08f);
            Color barkMid   = new Color(0.36f, 0.25f, 0.16f);
            Color barkSun   = new Color(0.49f, 0.36f, 0.23f);
            Color mossStone = new Color(0.28f, 0.40f, 0.22f);
            Color rockGrey  = new Color(0.38f, 0.40f, 0.37f);

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.75f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Vector3 outDir = OutwardDir(mid, centers[i], rights[i], sideSign);
                    int bSeed = worldSeed + sideIdx * 10007 + i * 73;

                    Vector3 basePos = mid + outDir * 0.42f;

                    // Low ground-hugging timber bumper log + upper heavy timber guard log.
                    builder.AddStoneBlock(
                        new Vector3(basePos.x, mid.y + 0.14f, basePos.z), fwd,
                        halfWidth: 0.17f, height: 0.30f, halfLength: segLen * 0.515f, topTaper: 0.92f,
                        sideCol: barkMid, topCol: barkSun, baseAOCol: barkDark);
                    builder.AddStoneBlock(
                        new Vector3(basePos.x, mid.y + 0.72f, basePos.z), fwd,
                        halfWidth: 0.15f, height: 0.28f, halfLength: segLen * 0.515f, topTaper: 0.92f,
                        sideCol: barkMid, topCol: barkSun, baseAOCol: barkDark);

                    // Sturdy vertical notched timber post every 2 waypoints (~6 m).
                    if ((i & 1) == 0)
                    {
                        Vector3 postPos = p0 + outDir * 0.42f;
                        float pGroundY = Mathf.Min(p0.y, field.SampleVisualY(postPos.x, postPos.z)) - 0.35f;
                        builder.AddStoneBlock(
                            new Vector3(postPos.x, pGroundY, postPos.z), fwd,
                            halfWidth: 0.21f, height: Mathf.Max(1.0f, p0.y + 1.18f - pGroundY),
                            halfLength: 0.21f, topTaper: 0.90f,
                            sideCol: barkMid, topCol: barkSun, baseAOCol: barkDark);
                    }

                    // Occasional mossy grounding stone tucked behind the log rail.
                    if ((i % 5 == 0) && SceneryNoise.Hash(bSeed, 3, 17) > 0.35f)
                    {
                        Vector3 sp = mid + outDir * 0.98f;
                        float sy = field.SampleVisualY(sp.x, sp.z) - 0.12f;
                        builder.AddEdgingStone(new Vector3(sp.x, sy, sp.z), fwd,
                            rx: 0.45f, height: 0.42f, rz: 0.65f,
                            baseCol: rockGrey, topCol: mossStone, shadowCol: barkDark, seed: bSeed);
                    }
                }
            }

            if (builder.TriangleCount > 0)
            {
                PlaceSceneryMesh("ForestLogRail", shadowTr, builder.ToMesh("ForestLogRail"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        static void PlaceForestStreamAndFootbridges(Transform root, Transform shadowTr, Transform detailTr,
                                                    Material mat, float half, TrackField field,
                                                    GreenWorldLayout.StreamPath stream, List<PlacedFootprint> placed)
        {
            if (stream.Points == null || stream.Points.Length < 4) return;

            Mesh streamMesh = GreenWorldMeshes.BuildStreamWaterMesh(stream);
            if (streamMesh != null)
            {
                Material waterMat = MatFactory.Solid(new Color(0.14f, 0.38f, 0.44f), smoothness: 0.88f, metallic: 0.10f);
                var sGo = Build.MeshObject("ForestStream", root, streamMesh, waterMat, addCollider: false);
                sGo.isStatic = true;
                var mr = sGo.GetComponent<MeshRenderer>();
                if (mr != null) mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Place 1-2 charming arched wooden footbridges spanning right across the forest stream!
            int[] bridgeIdxs = { stream.BridgePointIndexA, stream.BridgePointIndexB };
            for (int bIdx = 0; bIdx < bridgeIdxs.Length; bIdx++)
            {
                int idx = bridgeIdxs[bIdx];
                if (idx <= 0 || idx >= stream.Points.Length - 1) continue;

                Vector3 c = stream.Points[idx];
                Vector3 flow = stream.Points[idx + 1] - stream.Points[idx - 1];
                flow.y = 0f;
                if (flow.sqrMagnitude < 0.01f) continue;
                flow.Normalize();
                Vector3 across = Vector3.Cross(Vector3.up, flow).normalized;

                Vector3 endA = c - across * (GreenWorldMeshes.FootbridgeLength * 0.45f);
                Vector3 endB = c + across * (GreenWorldMeshes.FootbridgeLength * 0.45f);
                if (!field.IsClearOfRoad(endA, half + 6.5f) || !field.IsClearOfRoad(endB, half + 6.5f))
                    continue;

                float bankY = Mathf.Max(field.SampleVisualY(endA.x, endA.z), field.SampleVisualY(endB.x, endB.z)) - 0.15f;
                Vector3 bridgePos = new Vector3(c.x, bankY, c.z);
                Quaternion rot = Quaternion.LookRotation(across, Vector3.up);

                var brGo = PlaceSceneryMesh("BridgePier", shadowTr, GreenWorldMeshes.WoodenFootbridge(bIdx & 1), mat,
                    bridgePos, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(brGo, new Vector3(0f, 0.65f, 0f), new Vector3(3.4f, 1.5f, GreenWorldMeshes.FootbridgeLength));
                placed.Add(new PlacedFootprint(c.x, c.z, 7.5f));
            }

            // Dress stream banks with mossy boulders, ferns, reeds and occasional fallen log!
            for (int i = 1; i < stream.Points.Length - 1; i += 2)
            {
                Vector3 c = stream.Points[i];
                Vector3 flow = (stream.Points[i + 1] - stream.Points[i - 1]);
                flow.y = 0f;
                if (flow.sqrMagnitude < 0.01f) continue;
                Vector3 across = Vector3.Cross(Vector3.up, flow.normalized).normalized;

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 bp = c + across * (side * (stream.HalfWidth + Random.Range(0.8f, 3.0f)));
                    if (!field.IsClearOfRoad(bp, half + 4.8f) || !HasSpace(placed, bp.x, bp.z, 2.2f)) continue;
                    bp.y = field.SampleVisualY(bp.x, bp.z);

                    int roll = (i + (side > 0 ? 1 : 0)) % 3;
                    if (roll == 0)
                    {
                        var rockGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.MossyBoulder(i % 4), mat,
                            bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.35f), true);
                        AddSimpleBoxCollider(rockGo, new Vector3(0f, 0.55f, 0f), new Vector3(1.6f, 1.1f, 1.5f));
                        placed.Add(new PlacedFootprint(bp.x, bp.z, 1.6f));
                    }
                    else if (roll == 1)
                    {
                        PlaceSceneryMesh("Fern", detailTr, FoliageMeshes.Fern(i % 3), mat,
                            bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.05f, 1.55f), false);
                    }
                    else
                    {
                        PlaceSceneryMesh("Reeds", detailTr, FoliageMeshes.ReedsAndCattails(i % 3), mat,
                            bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.25f), false);
                    }
                }
            }
        }

        static void PlaceForestCabins(Transform shadowTr, Transform detailTr, Material mat, float half,
                                      List<Vector3> centers, List<Vector3> rights, TrackField field,
                                      GreenWorldLayout.StreamPath stream, List<PlacedFootprint> placed,
                                      List<Vector3> cabinCenters, int worldSeed)
        {
            int n = centers.Count;
            int[] cabinWps = { 28 % n, 76 % n, 128 % n, (n * 58) / 100, (n * 82) / 100 };
            int[] cabinSides = { -1, 1, -1, 1, -1 };

            for (int k = 0; k < cabinWps.Length; k++)
            {
                int wp = cabinWps[k];
                int side = cabinSides[k];
                Vector3 outDir = rights[wp] * side;

                Vector3 pos = Vector3.zero;
                bool ok = false;
                for (float off = 18f; off <= 44f; off += 5f)
                {
                    Vector3 cand = centers[wp] + outDir * (half + off);
                    if (!field.IsClearOfRoad(cand, half + 12.5f) || !field.IsClearOfShortcut(cand, 14f)) continue;
                    if (IsNearStream(stream, cand.x, cand.z, 8.5f)) continue;
                    if (!HasSpace(placed, cand.x, cand.z, 10.5f)) continue;
                    pos = cand;
                    ok = true;
                    break;
                }
                if (!ok) continue;

                pos.y = field.SampleVisualY(pos.x, pos.z);
                Quaternion rot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, Random.Range(-22f, 22f), 0f);
                Vector3 cRight = rot * Vector3.right;
                Vector3 cFwd = rot * Vector3.forward;

                var cabGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.LogCabin(k & 1), mat,
                    pos, rot, Vector3.one * Random.Range(0.95f, 1.10f), true);
                AddSimpleBoxCollider(cabGo, new Vector3(0f, 3.0f, 0f), new Vector3(9.0f, 6.0f, 7.8f));
                placed.Add(new PlacedFootprint(pos.x, pos.z, 8.5f));
                cabinCenters.Add(pos);

                // Chopped firewood stump, fallen log & ferns in the cabin clearing!
                Vector3 stumpPos = pos + cRight * 5.2f + cFwd * 3.8f;
                if (field.IsClearOfRoad(stumpPos, half + 4.8f) && !IsNearStream(stream, stumpPos.x, stumpPos.z, 3f))
                {
                    stumpPos.y = field.SampleVisualY(stumpPos.x, stumpPos.z);
                    var stGo = PlaceSceneryMesh("Trunk", shadowTr, GreenWorldMeshes.TreeStump(k % 3), mat,
                        stumpPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * 1.15f, true);
                    AddSimpleCapsuleCollider(stGo, new Vector3(0f, 0.5f, 0f), 0.55f, 1.1f);
                }

                Vector3 logPos = pos - cRight * 5.6f + cFwd * 2.4f;
                if (field.IsClearOfRoad(logPos, half + 5.2f) && !IsNearStream(stream, logPos.x, logPos.z, 3f))
                {
                    logPos.y = field.SampleVisualY(logPos.x, logPos.z);
                    var lgGo = PlaceSceneryMesh("FloatingLog", shadowTr, GreenWorldMeshes.FallenLog(k % 3), mat,
                        logPos, rot * Quaternion.Euler(0f, 70f, 0f), Vector3.one * 0.92f, true);
                    AddSimpleBoxCollider(lgGo, new Vector3(0f, 0.40f, 0f), new Vector3(1.0f, 0.85f, 4.2f));
                }
            }
        }

        static void PlaceForestRockyOutcrops(Transform shadowTr, Transform detailTr, Material mat, float half,
                                             TrackField field, GreenWorldLayout.StreamPath stream,
                                             List<Vector3> cabinCenters, List<Vector3> outcropCenters,
                                             List<PlacedFootprint> placed, int layoutSeed)
        {
            Vector3 mid = field.TrackMid;
            float spanX = (field.TrackMax.x - field.TrackMin.x) * 0.5f;
            float spanZ = (field.TrackMax.z - field.TrackMin.z) * 0.5f;

            Vector2[] candidates =
            {
                new Vector2(-0.34f,  0.22f),
                new Vector2( 0.30f, -0.18f),
                new Vector2( 0.04f,  0.14f),
                new Vector2(-0.88f,  0.46f),
                new Vector2( 0.86f, -0.40f)
            };

            for (int k = 0; k < candidates.Length; k++)
            {
                Vector3 anchor = mid + new Vector3(candidates[k].x * spanX, 0f, candidates[k].y * spanZ);
                if (!field.IsClearOfRoad(anchor, half + 18f) || !field.IsClearOfShortcut(anchor, 15f)) continue;
                if (IsNearStream(stream, anchor.x, anchor.z, 9.5f)) continue;
                if (IsNearAnyPoint(cabinCenters, anchor.x, anchor.z, 22f)) continue;
                if (!HasSpace(placed, anchor.x, anchor.z, 10f)) continue;

                outcropCenters.Add(anchor);
                placed.Add(new PlacedFootprint(anchor.x, anchor.z, 8.5f));

                // 5 chunky mossy boulders stacked into a rocky woodland outcrop clearing.
                for (int r = 0; r < 5; r++)
                {
                    Vector2 off = r == 0 ? Vector2.zero : Random.insideUnitCircle * Random.Range(2.4f, 6.2f);
                    Vector3 rp = anchor + new Vector3(off.x, 0f, off.y);
                    if (!field.IsClearOfRoad(rp, half + 11f)) continue;
                    rp.y = field.SampleVisualY(rp.x, rp.z) - 0.15f;
                    float sc = r == 0 ? Random.Range(2.4f, 3.2f) : Random.Range(1.4f, 2.3f);
                    var bGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.MossyBoulder((k + r) % 4), mat,
                        rp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleBoxCollider(bGo, new Vector3(0f, 0.55f, 0f), new Vector3(1.8f, 1.15f, 1.7f));
                }

                for (int f = 0; f < 4; f++)
                {
                    float a = f * 1.57f + k;
                    Vector3 fp = anchor + new Vector3(Mathf.Cos(a) * 6.5f, 0f, Mathf.Sin(a) * 6.5f);
                    if (!field.IsClearOfRoad(fp, half + 6f)) continue;
                    fp.y = field.SampleVisualY(fp.x, fp.z);
                    PlaceSceneryMesh("Fern", detailTr, FoliageMeshes.Fern((k + f) % 3), mat,
                        fp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.1f, 1.6f), false);
                }
            }
        }

        static void PlaceForestCorridorAndUnderstory(Transform shadowTr, Transform detailTr, Material mat, float half,
                                                     List<Vector3> centers, List<Vector3> rights, TrackField field,
                                                     GreenWorldLayout.StreamPath stream, List<Vector3> cabinCenters,
                                                     List<Vector3> outcropCenters, List<PlacedFootprint> placed,
                                                     int worldSeed, int layoutSeed)
        {
            int n = centers.Count;

            // ---- A. FRONT WOODLAND CORRIDOR WALL (8-20 m from walls -> half + 10..22 m, BOTH sides!) ----
            // Dense tall conifers (12-26 m) mixed with tall broadleaf oaks & spreading planes so every chase
            // view feels like racing down a shadowed corridor through towering woods.
            for (int i = 2; i < n; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float fromWall = Random.Range(8.0f, 19.5f);
                    Vector3 p = centers[i] + rights[i] * (side * (half + 2.0f + fromWall));
                    if (!field.IsClearOfRoad(p, half + 8.5f) || !field.IsClearOfShortcut(p, 9.5f)) continue;
                    if (IsNearStream(stream, p.x, p.z, 4.6f)) continue;
                    if (IsNearAnyPoint(cabinCenters, p.x, p.z, 13.5f)) continue;
                    if (IsNearAnyPoint(outcropCenters, p.x, p.z, 10.5f)) continue;
                    if (!HasSpace(placed, p.x, p.z, 4.4f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    bool isBroadleaf = ((i + (side > 0 ? 1 : 0)) % 7 == 0) || Random.value < 0.24f;

                    Mesh treeMesh;
                    float sc;
                    if (isBroadleaf)
                    {
                        if (Random.value < 0.30f)
                        {
                            BroadleafSpecies sp = Random.value < 0.55f ? BroadleafSpecies.Oak : BroadleafSpecies.Plane;
                            treeMesh = FoliageMeshes.BroadleafTree(sp, Random.Range(0, 3));
                            sc = Random.Range(1.18f, 1.56f);
                        }
                        else
                        {
                            treeMesh = FoliageMeshes.ForestCanopyBroadleaf(Random.Range(0, 4));
                            sc = Random.Range(0.95f, 1.28f);
                        }
                    }
                    else
                    {
                        treeMesh = FoliageMeshes.ForestTallConifer(Random.Range(0, 4));
                        sc = Random.Range(0.84f, 1.16f); // 13.5-26.5 m tall!
                    }

                    var go = PlaceSceneryMesh("Trunk", shadowTr, treeMesh, mat, p,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(go, new Vector3(0f, 2.8f, 0f), 0.50f, 5.6f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 3.6f * Mathf.Min(1.25f, sc)));
                }
            }

            // ---- B. BACKING CORRIDOR ROW (20-35 m from walls) so looking between trunks reveals deep woods ----
            for (int i = 3; i < n; i += 4)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float fromWall = Random.Range(20.0f, 34.5f);
                    Vector3 p = centers[i] + rights[i] * (side * (half + 2.0f + fromWall));
                    if (!field.IsClearOfRoad(p, half + 18.0f) || !field.IsClearOfShortcut(p, 10.0f)) continue;
                    if (IsNearStream(stream, p.x, p.z, 5.4f)) continue;
                    if (IsNearAnyPoint(cabinCenters, p.x, p.z, 14.5f)) continue;
                    if (IsNearAnyPoint(outcropCenters, p.x, p.z, 12.0f)) continue;
                    if (GreenWorldLayout.SampleForestClearing(p.x, p.z, layoutSeed) > 0.62f) continue;
                    if (!HasSpace(placed, p.x, p.z, 4.8f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    float roll = Random.value;
                    Mesh treeMesh;
                    float sc;
                    if (roll < 0.48f)
                    {
                        treeMesh = FoliageMeshes.ForestTallConifer(Random.Range(0, 4));
                        sc = Random.Range(0.88f, 1.18f);
                    }
                    else if (roll < 0.72f)
                    {
                        treeMesh = FoliageMeshes.ForestCanopyConifer(Random.Range(0, 3));
                        sc = Random.Range(0.95f, 1.32f);
                    }
                    else
                    {
                        treeMesh = FoliageMeshes.ForestCanopyBroadleaf(Random.Range(0, 4));
                        sc = Random.Range(0.95f, 1.30f);
                    }

                    PlaceSceneryMesh("CanopyTree", shadowTr, treeMesh, mat, p,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    placed.Add(new PlacedFootprint(p.x, p.z, 4.0f));
                }
            }

            // ---- C. YOUNG TREE / SAPLING LAYER (5-14 m from walls, bridging understory bushes & tall trunks!) ----
            for (int i = 1; i < n; i += 4)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Random.value > 0.68f) continue;
                    float fromWall = Random.Range(4.8f, 13.5f);
                    Vector3 p = centers[i] + rights[i] * (side * (half + 2.0f + fromWall));
                    if (!field.IsClearOfRoad(p, half + 6.2f) || !field.IsClearOfShortcut(p, 7.5f)) continue;
                    if (IsNearStream(stream, p.x, p.z, 3.8f)) continue;
                    if (IsNearAnyPoint(cabinCenters, p.x, p.z, 11.5f)) continue;
                    if (!HasSpace(placed, p.x, p.z, 2.5f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;

                    p.y = field.SampleVisualY(p.x, p.z);
                    bool youngBroadleaf = Random.value >= 0.80f;
                    Mesh youngMesh = youngBroadleaf
                        ? FoliageMeshes.ForestCanopyBroadleaf(Random.Range(0, 4))
                        : FoliageMeshes.ForestYoungConifer(Random.Range(0, 3));
                    float sc = youngBroadleaf ? Random.Range(0.46f, 0.64f) : Random.Range(0.80f, 1.15f);

                    var yGo = PlaceSceneryMesh("Trunk", shadowTr, youngMesh, mat, p,
                        Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(yGo, new Vector3(0f, 1.8f, 0f), 0.34f, 3.6f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 2.2f));
                }
            }

            // ---- D. LUSH FOREST UNDERSTORY VERGE (2.5-16 m from walls: bushes, ferns, grass, mushrooms) ----
            for (int i = 0; i < n; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float patch = SceneryNoise.Value2D(i * 0.15f + side * 8.1f, 6.2f, worldSeed + 401);
                    if (patch < 0.16f) continue;

                    float off = Random.value < 0.55f ? Random.Range(3.4f, 8.2f) : Random.Range(8.2f, 17.5f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + off));
                    if (!field.IsClearOfRoad(anchor, half + 3.4f) || !field.IsClearOfShortcut(anchor, 5.5f)) continue;
                    if (IsNearStream(stream, anchor.x, anchor.z, 2.5f)) continue;

                    // Dense ferns carpeting the woodland edge under the trunks.
                    int ferns = LightWorldHelper.IsLight ? 1 : Random.Range(2, 4);
                    for (int f = 0; f < ferns; f++)
                    {
                        if (!LightWorldHelper.KeepClutterOnLight()) continue;
                        Vector3 fp = anchor + new Vector3(Random.Range(-2.8f, 2.8f), 0f, Random.Range(-2.8f, 2.8f));
                        if (!field.IsClearOfRoad(fp, half + 3.1f) || IsNearStream(stream, fp.x, fp.z, 1.5f)) continue;
                        fp.y = field.SampleVisualY(fp.x, fp.z);
                        PlaceSceneryMesh("Fern", detailTr, FoliageMeshes.Fern(Random.Range(0, 3)), mat,
                            fp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.58f), false);
                    }

                    // Understory woodland bushes tucked between & in front of the tree trunks.
                    if (Random.value < 0.62f)
                    {
                        Vector3 bp = anchor + new Vector3(Random.Range(-1.8f, 1.8f), 0f, Random.Range(-1.8f, 1.8f));
                        if (field.IsClearOfRoad(bp, half + 3.5f))
                        {
                            bp.y = field.SampleVisualY(bp.x, bp.z);
                            PlaceSceneryMesh("Bush", shadowTr, FoliageMeshes.GreenBush(Random.Range(0, 4)), mat,
                                bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.55f), true);
                        }
                    }

                    // Mossy grass & forest mushrooms.
                    if (Random.value < 0.72f)
                    {
                        Vector3 gp = anchor + new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-2.2f, 2.2f));
                        if (field.IsClearOfRoad(gp, half + 3.0f))
                        {
                            gp.y = field.SampleVisualY(gp.x, gp.z);
                            PlaceSceneryMesh("GrassTuft", detailTr, FoliageMeshes.GreenGrassTuft(Random.Range(0, 3), paletteId: 1), mat,
                                gp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.45f), false);
                        }
                    }
                    if (Random.value < 0.28f)
                    {
                        Vector3 mp = anchor + new Vector3(Random.Range(-1.8f, 1.8f), 0f, Random.Range(-1.8f, 1.8f));
                        if (field.IsClearOfRoad(mp, half + 3.2f))
                        {
                            mp.y = field.SampleVisualY(mp.x, mp.z);
                            PlaceSceneryMesh("Mushrooms", detailTr, FoliageMeshes.MushroomCluster(Random.Range(0, 3)), mat,
                                mp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.0f, 1.50f), false);
                        }
                    }
                }
            }

            // Solid roadside mossy boulders, tree stumps & fallen logs tucked outside the log rail.
            int propStep = Mathf.Max(12, n / 24);
            for (int i = 10; i < n; i += propStep)
            {
                int side = ((i / propStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(5.5f, 11.2f)));
                if (!field.IsClearOfRoad(p, half + 5.4f) || !field.IsClearOfShortcut(p, 7.0f)) continue;
                if (IsNearStream(stream, p.x, p.z, 3.2f) || !HasSpace(placed, p.x, p.z, 2.2f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                int kind = (i / propStep) % 3;
                if (kind == 0)
                {
                    var go = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.MossyBoulder(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.45f), true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.55f, 0f), new Vector3(1.8f, 1.15f, 1.7f));
                    placed.Add(new PlacedFootprint(p.x, p.z, 1.8f));
                }
                else if (kind == 1)
                {
                    var go = PlaceSceneryMesh("Trunk", shadowTr, GreenWorldMeshes.TreeStump(Random.Range(0, 3)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.0f, 1.35f), true);
                    AddSimpleCapsuleCollider(go, new Vector3(0f, 0.48f, 0f), 0.55f, 1.0f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 1.2f));
                }
                else
                {
                    var go = PlaceSceneryMesh("FloatingLog", shadowTr, GreenWorldMeshes.FallenLog(Random.Range(0, 3)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.15f), true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.40f, 0f), new Vector3(1.0f, 0.85f, 4.2f));
                    placed.Add(new PlacedFootprint(p.x, p.z, 2.4f));
                }
            }
        }

        static void PlaceForestContinuousCanopy(Transform chunkTr, Material mat, float half,
                                                TrackField field, GreenWorldLayout.StreamPath stream,
                                                List<Vector3> cabinCenters, List<Vector3> outcropCenters,
                                                List<PlacedFootprint> placed, int layoutSeed)
        {
            const float pad = 122f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            var nearCanopyBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);
            var midCanopyBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            // Continuous interlocking mixed woodland canopy across the entire infield & 30-120 m slopes!
            const float cell = 16.0f;
            int rowIdx = 0;

            for (float z = minZ; z <= maxZ; z += cell)
            {
                rowIdx++;
                float xOff = (rowIdx & 1) == 0 ? cell * 0.5f : 0f;
                for (float x = minX + xOff; x <= maxX; x += cell)
                {
                    int hx = Mathf.RoundToInt(x);
                    int hz = Mathf.RoundToInt(z);
                    float jx = x + (SceneryNoise.Hash(hx, hz, layoutSeed + 17) - 0.5f) * 9.2f;
                    float jz = z + (SceneryNoise.Hash(hx, hz, layoutSeed + 53) - 0.5f) * 9.2f;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(jx, jz, out dist, out baseY, out nearWp);
                    if (dist < half + 26.5f || dist > 122f) continue;

                    Vector3 p = new Vector3(jx, 0f, jz);
                    if (!field.IsClearOfShortcut(p, 9.5f)) continue;
                    if (IsNearStream(stream, jx, jz, 6.2f)) continue;
                    if (IsNearAnyPoint(cabinCenters, jx, jz, 14.5f)) continue;
                    if (IsNearAnyPoint(outcropCenters, jx, jz, 12.5f)) continue;
                    if (dist < half + 44f && !HasSpace(placed, jx, jz, 4.4f)) continue;

                    float clearing = GreenWorldLayout.SampleForestClearing(jx, jz, layoutSeed);
                    if (clearing > 0.46f) continue; // organic open glades (~18% of land)

                    p.y = field.SampleVisualY(jx, jz);
                    float yaw = SceneryNoise.Hash(hx, hz, layoutSeed + 89) * 360f;
                    float rKind = SceneryNoise.Hash(hx, hz, layoutSeed + 131);
                    float rScale = SceneryNoise.Hash(hx, hz, layoutSeed + 179);

                    Mesh treeMesh;
                    float sc;
                    if (clearing > 0.34f && rKind < 0.35f)
                    {
                        // Feather clearing rims with shorter young conifers!
                        treeMesh = FoliageMeshes.ForestYoungConifer(ModHash(hx + hz * 7, 3));
                        sc = 1.08f + rScale * 0.46f;
                    }
                    else if (rKind < 0.70f)
                    {
                        treeMesh = FoliageMeshes.ForestCanopyConifer(ModHash(hx * 3 + hz * 11, 3));
                        sc = 1.06f + rScale * 0.44f; // broad overlapping 15-28 m conifer canopy!
                    }
                    else
                    {
                        treeMesh = FoliageMeshes.ForestCanopyBroadleaf(ModHash(hx * 5 + hz * 13, 4));
                        sc = 1.04f + rScale * 0.42f; // tall mixed oak/plane/maple canopy!
                    }

                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    if (dist < 56f)
                        nearCanopyBaker.Add(treeMesh, p, rot, Vector3.one * sc, normalUpBias: 0.34f);
                    else
                        midCanopyBaker.Add(treeMesh, p, rot, Vector3.one * sc, normalUpBias: 0.34f);
                }
            }

            nearCanopyBaker.Emit("ForestCanopyNear", chunkTr, mat, castShadows: true);
            midCanopyBaker.Emit("ForestCanopyMid", chunkTr, mat, castShadows: false);
        }

        static void PlaceForestFarCanopy(Transform chunkTr, Material mat, float half, TrackField field, int layoutSeed)
        {
            const float pad = 265f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            var farBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);
            const float cell = 24.5f;
            int rowIdx = 0;

            // Lower-poly distant woodland beyond ~120 m out to the serrated evergreen horizon treeline!
            for (float z = minZ; z <= maxZ; z += cell)
            {
                rowIdx++;
                float xOff = (rowIdx & 1) == 0 ? cell * 0.5f : 0f;
                for (float x = minX + xOff; x <= maxX; x += cell)
                {
                    int hx = Mathf.RoundToInt(x);
                    int hz = Mathf.RoundToInt(z);
                    float jx = x + (SceneryNoise.Hash(hx, hz, layoutSeed + 211) - 0.5f) * 13.0f;
                    float jz = z + (SceneryNoise.Hash(hx, hz, layoutSeed + 257) - 0.5f) * 13.0f;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(jx, jz, out dist, out baseY, out nearWp);
                    if (dist < 118f || dist > 268f) continue;

                    if (GreenWorldLayout.SampleForestClearing(jx, jz, layoutSeed) > 0.62f) continue;

                    Vector3 p = new Vector3(jx, field.SampleVisualY(jx, jz), jz);
                    float rKind = SceneryNoise.Hash(hx, hz, layoutSeed + 307);
                    float rScale = SceneryNoise.Hash(hx, hz, layoutSeed + 349);
                    bool conifer = rKind < 0.74f;
                    Mesh farMesh = FoliageMeshes.ForestFarTree(conifer, ModHash(hx * 7 + hz * 17, 3));
                    float sc = 1.32f + rScale * 0.56f;
                    float yaw = SceneryNoise.Hash(hx, hz, layoutSeed + 383) * 360f;

                    farBaker.Add(farMesh, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.35f);
                }
            }

            farBaker.Emit("ForestFarCanopy", chunkTr, mat, castShadows: false);
        }

        // =====================================================================================
        //  3. FARM (Harvest Fields) — trimmed hedges, white picket & split-rail fences,
        //     red barns + silos + windmills + water pumps + hay bales + unbranded tractor carts +
        //     scarecrows + striped crop fields + clustered poplar & oak windbreak groves
        // =====================================================================================

        public static void DecorateFarm(Transform root, TrackDefinition def,
                                        List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            float half = def.Width * 0.5f;
            TrackField field = GetOrBuildField(def, centers);
            Material mat = MatFactory.Scenery(Color.white, 0f);

            var shadowRoot = Build.Empty("FarmProps_Shadow", root);
            var detailRoot = Build.Empty("FarmProps_Detail", root);
            Transform shadowTr = shadowRoot.transform;
            Transform detailTr = detailRoot.transform;

            var placed = new List<PlacedFootprint>(420);
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 53) ^ 0xFA23;

            // ---- 1. Restyled farm boundaries: trimmed green hedges, white picket & split-rail fences ----
            BuildFarmBoundaryWalls(root, shadowTr, mat, half, centers, rights, field, worldSeed);

            // ---- 2. Picturesque farmstead compounds (red barn + silo + windmill/pump + hay bales + tractor) ----
            PlaceFarmsteads(shadowTr, detailTr, mat, half, centers, rights, field, placed, worldSeed);

            // ---- 3. Field life: scarecrows in striped crop rows, round/square hay bales, tractors & field hedges ----
            PlaceFarmFieldProps(shadowTr, detailTr, mat, half, centers, rights, field, placed, worldSeed);

            // ---- 4. Clustered windbreak groves (3-8 poplars, oaks & plane trees with wide open crop fields) ----
            PlaceFarmWindbreakGroves(shadowTr, detailTr, mat, half, centers, rights, field, placed, worldSeed);

            // ---- 5. Dense 0-15 m country-lane verge: grass, wildflowers, bushes, water pumps & bales ----
            PlaceFarmVerge(shadowTr, detailTr, mat, half, centers, rights, field, placed, worldSeed);

            // ---- 6. Background rolling pasture hills with distant copses & red barn silhouettes ----
            PlaceFarmBackgroundLayer(shadowTr, mat, half, centers, rights, field, placed, worldSeed);

            // ---- 7. Rolling harvest-hill horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
            if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);
        }

        static void BuildFarmBoundaryWalls(Transform sceneryRoot, Transform shadowTr, Material mat,
                                           float half, List<Vector3> centers, List<Vector3> rights,
                                           TrackField field, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            // Visual-only boundary swap along Wall_L / Wall_R:
            //   style 0 = Trimmed green farm hedgerow (~45%)
            //   style 1 = Warm off-white picket fence (~30%, showcased near opening straight & farmyards)
            //   style 2 = Rustic brown split-rail pasture fence (~25%)
            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;

                float wpCursor = 0f;
                int bayIdx = 0;
                while (wpCursor < n - 1.2f)
                {
                    int i0 = Mathf.FloorToInt(wpCursor) % n;
                    float stepWp = 1.5f; // ~4.5 m exact bay spacing!
                    float wpNext = Mathf.Min(wpCursor + stepWp, n);

                    Vector3 pA = SampleWallLineOutward(line, centers, rights, wpCursor, sideSign, 0.42f);
                    Vector3 pB = SampleWallLineOutward(line, centers, rights, wpNext >= n ? 0f : wpNext, sideSign, 0.42f);
                    pA.y = Mathf.Min(pA.y, field.SampleVisualY(pA.x, pA.z) + 0.08f);
                    pB.y = Mathf.Min(pB.y, field.SampleVisualY(pB.x, pB.z) + 0.08f);

                    Vector3 seg = pB - pA;
                    float len = seg.magnitude;
                    if (len < 1.0f || len > 9.5f) { wpCursor += stepWp; continue; }

                    int style;
                    if (i0 >= 6 && i0 <= 36)
                        style = sideSign < 0 ? 1 : 0; // Opening straight: crisp white picket on left, lush trimmed hedge on right!
                    else
                    {
                        int block = ((i0 + sideIdx * 17) / 24) % 9;
                        style = block < 4 ? 0 : (block < 7 ? 1 : 2);
                    }

                    Quaternion rot = Quaternion.LookRotation(seg.normalized, Vector3.up);
                    if (style == 0)
                    {
                        float zScale = len / FoliageMeshes.HedgeBayLength;
                        PlaceSceneryMesh("FarmHedgeWall", shadowTr, FoliageMeshes.TrimmedHedgeSegment((bayIdx + sideIdx) % 3),
                            mat, pA, rot, new Vector3(1f, 1.0f, zScale), castShadows: true);
                    }
                    else if (style == 1)
                    {
                        float zScale = len / GreenWorldMeshes.FenceBayLength;
                        PlaceSceneryMesh("FarmPicketWall", shadowTr, GreenWorldMeshes.PicketFence((bayIdx + sideIdx) % 3),
                            mat, pA, rot, new Vector3(1f, 1.0f, zScale), castShadows: true);
                    }
                    else
                    {
                        float zScale = len / GreenWorldMeshes.FenceBayLength;
                        PlaceSceneryMesh("FarmSplitRailWall", shadowTr, GreenWorldMeshes.SplitRailFence((bayIdx + sideIdx) % 3),
                            mat, pA, rot, new Vector3(1f, 1.0f, zScale), castShadows: true);
                    }

                    bayIdx++;
                    wpCursor += stepWp;
                }
            }
        }

        static void PlaceFarmsteads(Transform shadowTr, Transform detailTr, Material mat, float half,
                                    List<Vector3> centers, List<Vector3> rights, TrackField field,
                                    List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            // 5 iconic farmyards (barn + silo + windmill/water pump + hay bales + tractor + shade oak),
            // with Compound 0 right ahead along the opening straight so View 1 pops immediately!
            int[] farmWps = { 24 % n, 66 % n, 118 % n, (n * 54) / 100, (n * 80) / 100 };
            int[] farmSides = { -1, 1, -1, 1, -1 };

            for (int k = 0; k < farmWps.Length; k++)
            {
                int wp = farmWps[k];
                int side = farmSides[k];
                Vector3 outDir = rights[wp] * side;

                Vector3 barnPos = Vector3.zero;
                bool ok = false;
                for (float off = 22f; off <= 48f; off += 5f)
                {
                    Vector3 cand = centers[wp] + outDir * (half + off);
                    if (!field.IsClearOfRoad(cand, half + 15.5f) || !field.IsClearOfShortcut(cand, 16f)) continue;
                    if (!HasSpace(placed, cand.x, cand.z, 15.0f)) continue;
                    barnPos = cand;
                    ok = true;
                    break;
                }
                if (!ok) continue;

                barnPos.y = field.SampleVisualY(barnPos.x, barnPos.z);
                Quaternion rot = Quaternion.LookRotation(-outDir, Vector3.up) * Quaternion.Euler(0f, Random.Range(-14f, 14f), 0f);
                Vector3 bRight = rot * Vector3.right;
                Vector3 bFwd = rot * Vector3.forward;

                // 1. Red barn with white-trim gable roof & big double X-brace door!
                var barnGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.RedBarn(k & 1), mat,
                    barnPos, rot, Vector3.one, castShadows: true);
                AddSimpleBoxCollider(barnGo, new Vector3(0f, 4.2f, 0f), new Vector3(11.6f, 8.4f, 13.8f));
                placed.Add(new PlacedFootprint(barnPos.x, barnPos.z, 10.5f));

                // 2. Tall farm silo standing snugly right beside the barn!
                Vector3 siloPos = barnPos - bRight * 8.6f - bFwd * 1.4f;
                if (field.IsClearOfRoad(siloPos, half + 8.5f) && field.IsClearOfShortcut(siloPos, 10f))
                {
                    siloPos.y = field.SampleVisualY(siloPos.x, siloPos.z);
                    var siloGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.FarmSilo(k & 1), mat,
                        siloPos, rot, Vector3.one, castShadows: true);
                    AddSimpleCapsuleCollider(siloGo, new Vector3(0f, 6.2f, 0f), 2.7f, 12.6f);
                    placed.Add(new PlacedFootprint(siloPos.x, siloPos.z, 4.2f));
                }

                // 3. Wooden farm windmill on 3 farmyards, rustic water pump with trough on every farmyard!
                if (k < 3)
                {
                    Vector3 millPos = barnPos + bRight * 10.8f - bFwd * 2.5f;
                    if (field.IsClearOfRoad(millPos, half + 8.5f) && field.IsClearOfShortcut(millPos, 10f) && HasSpace(placed, millPos.x, millPos.z, 4.5f))
                    {
                        millPos.y = field.SampleVisualY(millPos.x, millPos.z);
                        var millGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.FarmWindmill(), mat,
                            millPos, rot * Quaternion.Euler(0f, -24f, 0f), Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(millGo, new Vector3(0f, 5.0f, 0f), new Vector3(3.4f, 10.0f, 3.4f));
                        placed.Add(new PlacedFootprint(millPos.x, millPos.z, 4.0f));
                    }
                }

                Vector3 pumpPos = barnPos + bRight * 6.8f + bFwd * 6.5f;
                if (field.IsClearOfRoad(pumpPos, half + 5.5f) && HasSpace(placed, pumpPos.x, pumpPos.z, 2.0f))
                {
                    pumpPos.y = field.SampleVisualY(pumpPos.x, pumpPos.z);
                    var pumpGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.WaterPump(), mat,
                        pumpPos, rot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(pumpGo, new Vector3(0f, 0.72f, 0.4f), new Vector3(1.8f, 1.45f, 2.2f));
                    placed.Add(new PlacedFootprint(pumpPos.x, pumpPos.z, 2.0f));
                }

                // 4. Stacked round & square hay bales + unbranded tractor cart parked in the barnyard!
                Vector3 balePos = barnPos - bRight * 5.8f + bFwd * 7.8f;
                if (field.IsClearOfRoad(balePos, half + 5.8f) && HasSpace(placed, balePos.x, balePos.z, 2.5f))
                {
                    balePos.y = field.SampleVisualY(balePos.x, balePos.z);
                    Mesh baleMesh = (k & 1) == 0 ? GreenWorldMeshes.HayBaleSquare(1) : GreenWorldMeshes.HayBaleRound(1);
                    var bGo = PlaceSceneryMesh("Bale", shadowTr, baleMesh, mat,
                        balePos, rot * Quaternion.Euler(0f, 18f, 0f), Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(bGo, new Vector3(0f, 0.9f, 0f), new Vector3(2.8f, 1.8f, 2.2f));
                    placed.Add(new PlacedFootprint(balePos.x, balePos.z, 2.6f));
                }

                Vector3 tracPos = barnPos + bRight * 2.2f + bFwd * 10.2f;
                if (field.IsClearOfRoad(tracPos, half + 8.5f) && HasSpace(placed, tracPos.x, tracPos.z, 3.2f))
                {
                    tracPos.y = field.SampleVisualY(tracPos.x, tracPos.z);
                    int tv = k & 1;
                    var tGo = PlaceSceneryMesh("Cart", shadowTr, GreenWorldMeshes.TractorCart(tv), mat,
                        tracPos, rot * Quaternion.Euler(0f, tv == 0 ? 55f : -40f, 0f), Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(tGo, new Vector3(0f, 1.0f, tv == 0 ? -1.4f : 0.1f),
                        tv == 0 ? new Vector3(2.3f, 2.0f, 5.8f) : new Vector3(2.2f, 2.0f, 2.7f));
                    placed.Add(new PlacedFootprint(tracPos.x, tracPos.z, 3.6f));
                }

                // 5. Shady barnyard oak or plane tree framing the farmyard!
                Vector3 shadePos = barnPos - bRight * 11.2f + bFwd * 4.5f;
                if (field.IsClearOfRoad(shadePos, half + 7.0f) && HasSpace(placed, shadePos.x, shadePos.z, 4.0f))
                {
                    shadePos.y = field.SampleVisualY(shadePos.x, shadePos.z);
                    var trGo = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(BroadleafSpecies.Oak, k % 3),
                        mat, shadePos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * 1.15f, true);
                    AddSimpleCapsuleCollider(trGo, new Vector3(0f, 2.2f, 0f), 0.50f, 4.4f);
                    placed.Add(new PlacedFootprint(shadePos.x, shadePos.z, 4.0f));
                }
            }
        }

        static void PlaceFarmFieldProps(Transform shadowTr, Transform detailTr, Material mat, float half,
                                        List<Vector3> centers, List<Vector3> rights, TrackField field,
                                        List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;

            // 1. Scarecrows standing in crop fields (~9 per lap, clearly visible overlooking striped rows!).
            int scStep = Mathf.Max(22, n / 9);
            for (int i = 14; i < n; i += scStep)
            {
                int side = ((i / scStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(12f, 28f)));
                if (!field.IsClearOfRoad(p, half + 9.5f) || !field.IsClearOfShortcut(p, 9f)) continue;
                if (!HasSpace(placed, p.x, p.z, 3.0f)) continue;

                p.y = field.SampleVisualY(p.x, p.z);
                Quaternion rot = Quaternion.LookRotation(-rights[i] * side, Vector3.up) * Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f);
                var scGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.Scarecrow((i / scStep) & 1), mat,
                    p, rot, Vector3.one * Random.Range(1.05f, 1.25f), castShadows: true);
                AddSimpleCapsuleCollider(scGo, new Vector3(0f, 1.2f, 0f), 0.35f, 2.4f);
                placed.Add(new PlacedFootprint(p.x, p.z, 2.5f));
            }

            // 2. Round & square hay-bale clusters dotted across golden fields & infield pastures (~14 clusters).
            int baleStep = Mathf.Max(16, n / 14);
            for (int i = 9; i < n; i += baleStep)
            {
                int side = ((i / baleStep) & 1) == 0 ? 1 : -1;
                Vector3 anchor = centers[i] + rights[i] * (side * (half + Random.Range(14f, 44f)));
                if (!field.IsClearOfRoad(anchor, half + 10f) || !field.IsClearOfShortcut(anchor, 10f)) continue;
                if (!HasSpace(placed, anchor.x, anchor.z, 5.0f)) continue;

                bool round = ((i / baleStep) % 3) != 2;
                int count = Random.Range(2, 4);
                for (int b = 0; b < count; b++)
                {
                    Vector2 off = b == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(3.2f, 7.5f);
                    Vector3 bp = anchor + new Vector3(off.x, 0f, off.y);
                    if (!field.IsClearOfRoad(bp, half + 6.5f) || !HasSpace(placed, bp.x, bp.z, 2.2f)) continue;
                    bp.y = field.SampleVisualY(bp.x, bp.z);

                    int bv = (b == 0 && Random.value < 0.45f) ? 1 : 0;
                    Mesh m = round ? GreenWorldMeshes.HayBaleRound(bv) : GreenWorldMeshes.HayBaleSquare(bv);
                    var go = PlaceSceneryMesh("Bale", shadowTr, m, mat,
                        bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.15f), true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.85f, 0f), new Vector3(2.2f, 1.7f, 2.0f));
                    placed.Add(new PlacedFootprint(bp.x, bp.z, 2.2f));
                }
            }

            // 3. Scenic infield farmyard paddock fence & field-divider trimmed hedgerow runs!
            Vector3 mid = field.TrackMid;
            Vector3[] hedgeStarts =
            {
                mid + new Vector3(-48f, 0f, -10f),
                mid + new Vector3( 14f, 0f,  26f),
                mid + new Vector3(-16f, 0f, -46f)
            };
            float[] hedgeYaws = { 19f, 109f, 19f };
            for (int h = 0; h < hedgeStarts.Length; h++)
            {
                Quaternion rot = Quaternion.Euler(0f, hedgeYaws[h], 0f);
                Vector3 fwd = rot * Vector3.forward;
                for (int seg = 0; seg < 6; seg++)
                {
                    Vector3 p = hedgeStarts[h] + fwd * (seg * FoliageMeshes.HedgeBayLength);
                    if (!field.IsClearOfRoad(p, half + 11f) || !field.IsClearOfShortcut(p, 10f)) continue;
                    if (!HasSpace(placed, p.x, p.z, 2.0f)) continue;
                    p.y = field.SampleVisualY(p.x, p.z);
                    if (h == 2)
                    {
                        var fGo = PlaceSceneryMesh("FenceRail", shadowTr, GreenWorldMeshes.SplitRailFence(seg % 3), mat, p, rot, Vector3.one, true);
                        AddSimpleBoxCollider(fGo, new Vector3(0f, 0.65f, GreenWorldMeshes.FenceBayLength * 0.5f),
                            new Vector3(0.30f, 1.3f, GreenWorldMeshes.FenceBayLength));
                    }
                    else
                    {
                        PlaceSceneryMesh("FieldHedge", shadowTr, FoliageMeshes.TrimmedHedgeSegment(seg % 3), mat, p, rot, Vector3.one, true);
                    }
                    placed.Add(new PlacedFootprint(p.x, p.z, 2.2f));
                }
            }
        }

        static void PlaceFarmWindbreakGroves(Transform shadowTr, Transform detailTr, Material mat, float half,
                                             List<Vector3> centers, List<Vector3> rights, TrackField field,
                                             List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            // Clustered poplar windbreak lines & shady oak/plane copses (3-8 trees) with wide open crop fields between!
            int step = Mathf.Max(22, n / 12);
            int gIdx = 0;

            for (int i = 10; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float mask = SceneryNoise.Value2D(i * 0.08f + side * 6.3f, 17.9f, worldSeed + 233);
                    if (mask < 0.42f) continue;

                    float dist = Random.Range(20f, 66f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + dist));
                    if (!field.IsClearOfRoad(anchor, half + 11.5f) || !field.IsClearOfShortcut(anchor, 12f)) continue;
                    if (!HasSpace(placed, anchor.x, anchor.z, 7.0f)) continue;

                    bool poplarRow = (gIdx & 1) == 0;
                    int count = poplarRow ? Random.Range(4, 8) : Random.Range(3, 6);
                    Vector3 rowDir = Quaternion.Euler(0f, 19f + ((gIdx % 2) * 90f), 0f) * Vector3.forward;

                    for (int k = 0; k < count; k++)
                    {
                        Vector3 p = poplarRow
                            ? anchor + rowDir * ((k - count * 0.5f) * 5.6f) + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f))
                            : anchor + new Vector3(Random.insideUnitCircle.x * 11f, 0f, Random.insideUnitCircle.y * 11f);
                        if (!field.IsClearOfRoad(p, half + 7.2f) || !field.IsClearOfShortcut(p, 9.0f)) continue;
                        if (!HasSpace(placed, p.x, p.z, 4.2f)) continue;
                        if (!LightWorldHelper.KeepTreeOnLight()) continue;

                        p.y = field.SampleVisualY(p.x, p.z);
                        BroadleafSpecies sp = poplarRow
                            ? BroadleafSpecies.Poplar
                            : (k == 0 ? BroadleafSpecies.Plane : BroadleafSpecies.Oak);
                        float sc = Random.Range(0.88f, 1.22f);
                        var go = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(sp, Random.Range(0, 3)),
                            mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                        AddSimpleCapsuleCollider(go, new Vector3(0f, 2.2f, 0f), 0.45f, 4.4f);
                        placed.Add(new PlacedFootprint(p.x, p.z, 3.6f * sc));
                    }
                    gIdx++;
                }
            }

            // 2 infield windbreak poplar/oak clusters dividing the central striped crop parcels.
            Vector3 mid = field.TrackMid;
            Vector3[] infieldAnchors =
            {
                mid + new Vector3(-36f, 0f,  24f),
                mid + new Vector3( 42f, 0f, -18f)
            };
            for (int a = 0; a < infieldAnchors.Length; a++)
            {
                Vector3 anchor = infieldAnchors[a];
                if (!field.IsClearOfRoad(anchor, half + 14f) || !field.IsClearOfShortcut(anchor, 13f)) continue;
                Vector3 rowDir = Quaternion.Euler(0f, 19f + a * 90f, 0f) * Vector3.forward;
                for (int k = 0; k < 5; k++)
                {
                    Vector3 p = anchor + rowDir * ((k - 2f) * 6.0f);
                    if (!field.IsClearOfRoad(p, half + 8f) || !field.IsClearOfShortcut(p, 9f) || !HasSpace(placed, p.x, p.z, 4.2f)) continue;
                    p.y = field.SampleVisualY(p.x, p.z);
                    BroadleafSpecies sp = (k == 2) ? BroadleafSpecies.Oak : BroadleafSpecies.Poplar;
                    var go = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(sp, (a + k) % 3),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.20f), true);
                    AddSimpleCapsuleCollider(go, new Vector3(0f, 2.2f, 0f), 0.45f, 4.4f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 3.8f));
                }
            }
        }

        static void PlaceFarmVerge(Transform shadowTr, Transform detailTr, Material mat, float half,
                                   List<Vector3> centers, List<Vector3> rights, TrackField field,
                                   List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            for (int i = 0; i < n; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float patch = SceneryNoise.Value2D(i * 0.14f + side * 9.3f, 4.8f, worldSeed + 353);
                    if (patch < 0.28f) continue;

                    float off = Random.value < 0.65f ? Random.Range(3.4f, 7.2f) : Random.Range(7.2f, 14.0f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + off));
                    if (!field.IsClearOfRoad(anchor, half + 3.4f) || !field.IsClearOfShortcut(anchor, 5.5f)) continue;

                    // Grass tufts & golden/white wildflowers along farm lanes.
                    for (int g = 0; g < 2; g++)
                    {
                        Vector3 gp = anchor + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
                        if (!field.IsClearOfRoad(gp, half + 3.0f)) continue;
                        gp.y = field.SampleVisualY(gp.x, gp.z);
                        PlaceSceneryMesh("GrassTuft", detailTr, FoliageMeshes.GreenGrassTuft(Random.Range(0, 3), paletteId: 0), mat,
                            gp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.90f, 1.38f), false);
                    }
                    if (Random.value < 0.55f)
                    {
                        Vector3 fp = anchor + new Vector3(Random.Range(-2.0f, 2.0f), 0f, Random.Range(-2.0f, 2.0f));
                        if (field.IsClearOfRoad(fp, half + 3.0f))
                        {
                            fp.y = field.SampleVisualY(fp.x, fp.z);
                            // Favour yellow buttercups & white daisies along harvest lanes.
                            PlaceSceneryMesh("Wildflower", detailTr, FoliageMeshes.WildflowerClump(Random.value < 0.6f ? 0 : 1), mat,
                                fp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.45f), false);
                        }
                    }
                    if (Random.value < 0.36f)
                    {
                        Vector3 bp = anchor;
                        bp.y = field.SampleVisualY(bp.x, bp.z);
                        Mesh bush = Random.value < 0.35f ? FoliageMeshes.FloweringBush(1) : FoliageMeshes.GreenBush(Random.Range(0, 4));
                        PlaceSceneryMesh("Bush", shadowTr, bush, mat, bp,
                            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.32f), true);
                    }
                }
            }

            // Roadside hay bales tucked right behind the farm fence (~10 per lap).
            int bStep = Mathf.Max(20, n / 10);
            for (int i = 12; i < n; i += bStep)
            {
                int side = ((i / bStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(5.2f, 9.5f)));
                if (!field.IsClearOfRoad(p, half + 4.8f) || !field.IsClearOfShortcut(p, 7f) || !HasSpace(placed, p.x, p.z, 2.4f)) continue;
                p.y = field.SampleVisualY(p.x, p.z);
                bool sq = ((i / bStep) & 1) == 0;
                var go = PlaceSceneryMesh("Bale", shadowTr, sq ? GreenWorldMeshes.HayBaleSquare(0) : GreenWorldMeshes.HayBaleRound(0), mat,
                    p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one, true);
                AddSimpleBoxCollider(go, new Vector3(0f, 0.7f, 0f), new Vector3(1.8f, 1.4f, 1.8f));
                placed.Add(new PlacedFootprint(p.x, p.z, 2.0f));
            }
        }

        static void PlaceFarmBackgroundLayer(Transform shadowTr, Material mat, float half,
                                             List<Vector3> centers, List<Vector3> rights, TrackField field,
                                             List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            Vector3 mid = field.TrackMid;
            int step = Mathf.Max(20, n / 10);

            for (int i = 8; i < n; i += step)
            {
                Vector3 c = centers[i];
                Vector3 outDir = (c - mid);
                outDir.y = 0f;
                if (outDir.sqrMagnitude < 1f) outDir = rights[i];
                outDir.Normalize();
                Vector3 tangent = Vector3.Cross(Vector3.up, outDir).normalized;

                float dist = Random.Range(82f, 170f);
                Vector3 anchor = c + outDir * (half + dist);

                int count = Random.Range(2, 4);
                for (int k = 0; k < count; k++)
                {
                    Vector3 p = anchor + tangent * ((k - 1f) * Random.Range(9f, 16f)) + outDir * Random.Range(-10f, 12f);
                    if (!field.IsClearOfRoad(p, half + 24f) || !HasSpace(placed, p.x, p.z, 5.5f)) continue;
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;
                    p.y = field.SampleVisualY(p.x, p.z);
                    BroadleafSpecies sp = (k & 1) == 0 ? BroadleafSpecies.Poplar : BroadleafSpecies.Oak;
                    float sc = Random.Range(1.22f, 1.65f);
                    var go = PlaceSceneryMesh("Trunk", shadowTr, FoliageMeshes.BroadleafTree(sp, (i + k) % 3),
                        mat, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: false);
                    AddSimpleCapsuleCollider(go, new Vector3(0f, 2.5f, 0f), 0.55f, 5.0f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 5.5f));
                }
            }
        }

        // =====================================================================================
        //  4. SWAMP (Croc Creek) — weathered boardwalk-rail walls, gnarled mangroves with
        //     exposed roots & hanging moss, lily-pad ponds, half-sunk logs, boardwalk jetties,
        //     stilt shacks, dead snags, reeds & cattails
        // =====================================================================================

        public static void DecorateSwamp(Transform root, TrackDefinition def,
                                         List<Vector3> centers, List<Vector3> rights)
        {
            int n = centers.Count;
            if (n < 8) return;

            float half = def.Width * 0.5f;
            TrackField field = GetOrBuildField(def, centers);
            Material mat = MatFactory.Scenery(Color.white, 0f);

            var shadowRoot = Build.Empty("SwampProps_Shadow", root);
            var detailRoot = Build.Empty("SwampProps_Detail", root);
            var chunkRoot = Build.Empty("SwampProps_Chunks", root);
            Transform shadowTr = shadowRoot.transform;
            Transform detailTr = detailRoot.transform;
            Transform chunkTr = chunkRoot.transform;

            var placed = new List<PlacedFootprint>(920);
            int worldSeed = (def.Name != null ? def.Name.GetHashCode() : 71) ^ 0x5A09;
            int layoutSeed = GreenWorldLayout.LayoutSeed(def);

            var ponds = TrackTerrain.CurrentPonds ?? GreenWorldLayout.ComputeSwampPonds(field, centers, rights, layoutSeed);

            // ---- 1. Restyled weathered wooden bayou boardwalk-rail wall (visual only) ----
            BuildSwampBoardwalkWalls(root, shadowTr, detailTr, mat, half, centers, rights, field, worldSeed);

            // ---- 2. Unified glossy dark bayou water-channel & marsh-pool network ----
            Mesh waterNet = GreenWorldMeshes.BuildSwampWaterNetworkMesh(field, ponds, layoutSeed);
            if (waterNet != null)
            {
                Material swampWaterMat = MatFactory.Solid(new Color(0.08f, 0.17f, 0.13f), smoothness: 0.86f, metallic: 0.08f);
                var wGo = Build.MeshObject("SwampWaterNetwork", root, waterNet, swampWaterMat, addCollider: false);
                wGo.isStatic = true;
                var wMr = wGo.GetComponent<MeshRenderer>();
                if (wMr != null) wMr.shadowCastingMode = ShadowCastingMode.Off;
            }

            // ---- 3. Hero lily-pad ponds dressed with lily pads, logs, reeds, mangroves & stilt shacks ----
            PlaceSwampPondsAndStiltShacks(root, shadowTr, detailTr, mat, half, field, ponds, placed, layoutSeed);

            // ---- 4. Boardwalks branching out from the road into the wet marsh channels ----
            PlaceSwampMarshBoardwalks(shadowTr, detailTr, mat, half, centers, rights, field, ponds, placed, layoutSeed);

            // ---- 5. Mossy fallen logs bridging across dark water channels between green islands ----
            PlaceSwampWaterLogBridges(shadowTr, detailTr, mat, half, field, ponds, placed, layoutSeed);

            // ---- 6. Dense island mangrove clusters, dead snags, reed/cattail beds & channel lily pads ----
            PlaceSwampIslandsAndClusters(shadowTr, detailTr, chunkTr, mat, half, centers, rights, field, ponds, placed, worldSeed, layoutSeed);

            // ---- 7. Dense 0-15 m marsh verge: thick reeds & cattails, ferns, sedge, logs & snags ----
            PlaceSwampVerge(shadowTr, detailTr, mat, half, centers, rights, field, ponds, placed, worldSeed);

            // ---- 8. Misty cypress-bayou horizon ring & static batching ----
            SceneryHorizon.Build(root, def, field, mat);
            if (shadowTr.childCount > 0) StaticBatchingUtility.Combine(shadowRoot);
            if (detailTr.childCount > 0) StaticBatchingUtility.Combine(detailRoot);
        }

        static void BuildSwampBoardwalkWalls(Transform sceneryRoot, Transform shadowTr, Transform detailTr,
                                             Material mat, float half, List<Vector3> centers, List<Vector3> rights,
                                             TrackField field, int worldSeed)
        {
            int n = centers.Count;
            Vector3[] leftLine = ExtractWallPolyline(sceneryRoot, "Wall_L", centers, rights, -(half + 2.0f));
            Vector3[] rightLine = ExtractWallPolyline(sceneryRoot, "Wall_R", centers, rights, half + 2.0f);

            var builder = new SceneryMeshBuilder();
            Color wetPost   = new Color(0.15f, 0.13f, 0.10f);
            Color plankMid  = new Color(0.35f, 0.30f, 0.22f);
            Color plankSun  = new Color(0.47f, 0.41f, 0.31f);
            Color mossPlank = new Color(0.28f, 0.36f, 0.19f);

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                int sideSign = sideIdx == 0 ? -1 : 1;
                Vector3[] line = sideIdx == 0 ? leftLine : rightLine;

                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    Vector3 p0 = line[i];
                    Vector3 p1 = line[iNext];
                    Vector3 seg = p1 - p0;
                    float segLen = new Vector2(seg.x, seg.z).magnitude;
                    if (segLen < 0.75f) continue;

                    Vector3 fwd = new Vector3(seg.x, 0f, seg.z) / segLen;
                    Vector3 mid = (p0 + p1) * 0.5f;
                    Vector3 outDir = OutwardDir(mid, centers[i], rights[i], sideSign);
                    int bSeed = worldSeed + sideIdx * 10007 + i * 67;

                    // Weathered boardwalk plank walkway apron right outside the guardrail.
                    Vector3 deckPos = mid + outDir * 0.62f;
                    Color topC = (i % 4 == 0) ? Color.Lerp(plankSun, mossPlank, 0.35f) : plankSun;
                    builder.AddStoneBlock(
                        new Vector3(deckPos.x, mid.y + 0.06f, deckPos.z), fwd,
                        halfWidth: 0.46f, height: 0.16f, halfLength: segLen * 0.515f, topTaper: 1.0f,
                        sideCol: plankMid, topCol: topC, baseAOCol: wetPost);

                    // Twin rustic bayou boardwalk timber guardrails.
                    Vector3 railPos = mid + outDir * 0.36f;
                    builder.AddStoneBlock(
                        new Vector3(railPos.x, mid.y + 0.88f, railPos.z), fwd,
                        halfWidth: 0.085f, height: 0.14f, halfLength: segLen * 0.515f, topTaper: 0.96f,
                        sideCol: plankMid, topCol: plankSun, baseAOCol: wetPost);
                    builder.AddStoneBlock(
                        new Vector3(railPos.x, mid.y + 0.46f, railPos.z), fwd,
                        halfWidth: 0.075f, height: 0.12f, halfLength: segLen * 0.515f, topTaper: 0.96f,
                        sideCol: plankMid, topCol: plankMid, baseAOCol: wetPost);

                    // Sturdy dark wet timber pilings every 2 waypoints (~6 m).
                    if ((i & 1) == 0)
                    {
                        Vector3 postPos = p0 + outDir * 0.36f;
                        float pGroundY = Mathf.Min(p0.y, field.SampleVisualY(postPos.x, postPos.z)) - 0.65f;
                        float hVar = (SceneryNoise.Hash(bSeed, 3, 11) - 0.5f) * 0.16f;
                        float postTopY = p0.y + 1.24f + hVar;
                        builder.AddStoneBlock(
                            new Vector3(postPos.x, pGroundY, postPos.z), fwd,
                            halfWidth: 0.15f, height: Mathf.Max(1.1f, postTopY - pGroundY),
                            halfLength: 0.15f, topTaper: 0.90f,
                            sideCol: plankMid, topCol: topC, baseAOCol: wetPost);

                        // Wisps of pale hanging moss draped off the outer face of taller pilings.
                        if ((i % 8 == 0) && SceneryNoise.Hash(bSeed, 11, 29) > 0.28f)
                        {
                            Vector3 mossPos = postPos + outDir * 0.18f;
                            mossPos.y = postTopY - 0.10f;
                            PlaceSceneryMesh("HangingMoss", detailTr, GreenWorldMeshes.HangingMossCurtain((i / 8) & 1),
                                mat, mossPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f),
                                Vector3.one * 0.56f, castShadows: false);
                        }
                    }
                }
            }

            if (builder.TriangleCount > 0)
            {
                PlaceSceneryMesh("SwampBoardwalkRail", shadowTr, builder.ToMesh("SwampBoardwalkRail"), mat,
                    Vector3.zero, Quaternion.identity, Vector3.one, castShadows: true);
            }
        }

        static void PlaceSwampPondsAndStiltShacks(Transform root, Transform shadowTr, Transform detailTr,
                                                  Material mat, float half, TrackField field,
                                                  List<GreenWorldLayout.PondSite> ponds,
                                                  List<PlacedFootprint> placed, int layoutSeed)
        {
            if (ponds == null || ponds.Count == 0) return;

            int shacksPlaced = 0;

            for (int pIdx = 0; pIdx < ponds.Count; pIdx++)
            {
                var pond = ponds[pIdx];

                // 5-7 floating lily-pad clusters across each hero swamp pond!
                int pads = Random.Range(5, 8);
                for (int k = 0; k < pads; k++)
                {
                    float a = (k / (float)pads) * (Mathf.PI * 2f) + Random.Range(-0.3f, 0.3f);
                    float rFrac = k == 0 ? 0.18f : Random.Range(0.28f, 0.66f);
                    Vector3 lp = PondWorldPoint(pond, Mathf.Cos(a) * pond.RadiusX * rFrac, Mathf.Sin(a) * pond.RadiusZ * rFrac, pond.WaterY);
                    PlaceSceneryMesh("LilyPads", detailTr, GreenWorldMeshes.LilyPadCluster(k % 3), mat,
                        lp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.48f), false);
                }

                // 1-2 half-sunk logs angled into the pond margin!
                for (int l = 0; l < 2; l++)
                {
                    float a = l * 3.1f + pIdx * 0.9f;
                    Vector3 lp = PondWorldPoint(pond, Mathf.Cos(a) * pond.RadiusX * 0.78f, Mathf.Sin(a) * pond.RadiusZ * 0.78f, pond.WaterY + 0.08f);
                    if (!field.IsClearOfRoad(lp, half + 5.8f) || !HasSpace(placed, lp.x, lp.z, 2.2f)) continue;
                    var logGo = PlaceSceneryMesh("FloatingLog", shadowTr, GreenWorldMeshes.HalfSunkLog((pIdx + l) % 3), mat,
                        lp, Quaternion.Euler(0f, a * Mathf.Rad2Deg + 45f, 0f), Vector3.one * Random.Range(0.95f, 1.25f), true);
                    AddSimpleBoxCollider(logGo, new Vector3(0f, 0.15f, 0f), new Vector3(1.0f, 0.9f, 4.0f));
                    placed.Add(new PlacedFootprint(lp.x, lp.z, 2.4f));
                }

                // Ring pond shoreline with reeds & cattails + 3 gnarled wading edge mangroves!
                const int reedCount = 10;
                for (int r = 0; r < reedCount; r++)
                {
                    float a = (r / (float)reedCount) * (Mathf.PI * 2f) + Random.Range(-0.2f, 0.2f);
                    Vector3 rp = PondWorldPoint(pond, Mathf.Cos(a) * (pond.RadiusX * 0.96f), Mathf.Sin(a) * (pond.RadiusZ * 0.96f), pond.WaterY + 0.06f);
                    if (!field.IsClearOfRoad(rp, half + 4.2f)) continue;
                    PlaceSceneryMesh("Reeds", detailTr, FoliageMeshes.ReedsAndCattails(r % 3), mat,
                        rp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.48f), false);
                }

                for (int m = 0; m < 3; m++)
                {
                    if (!LightWorldHelper.KeepTreeOnLight()) continue;
                    float a = pIdx * 1.3f + m * 2.1f;
                    Vector3 mp = PondWorldPoint(pond, Mathf.Cos(a) * (pond.RadiusX * 0.94f), Mathf.Sin(a) * (pond.RadiusZ * 0.94f), pond.WaterY + 0.12f);
                    if (!field.IsClearOfRoad(mp, half + 6.8f) || !field.IsClearOfShortcut(mp, 8.5f)) continue;
                    if (!HasSpace(placed, mp.x, mp.z, 3.8f)) continue;
                    float sc = Random.Range(0.95f, 1.28f);
                    var mGo = PlaceSceneryMesh("Trunk", shadowTr, GreenWorldMeshes.MangroveTree((pIdx + m) & 3), mat,
                        mp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                    AddSimpleCapsuleCollider(mGo, new Vector3(0f, 2.2f, 0f), 0.72f, 4.6f);
                    placed.Add(new PlacedFootprint(mp.x, mp.z, 3.6f * sc));
                }

                // Bayou STILT SHACK & WOODEN BOARDWALK JETTY overlooking up to 6 of the ponds!
                if (shacksPlaced < 6)
                {
                    float aShack = (pIdx * 1.9f + 0.6f) % (Mathf.PI * 2f);
                    Vector3 shackPos = PondWorldPoint(pond, Mathf.Cos(aShack) * (pond.RadiusX * 0.62f), Mathf.Sin(aShack) * (pond.RadiusZ * 0.62f), pond.WaterY + 0.10f);
                    if (field.IsClearOfRoad(shackPos, half + 11.5f) && field.IsClearOfShortcut(shackPos, 12f)
                        && HasSpace(placed, shackPos.x, shackPos.z, 7.2f))
                    {
                        Vector3 facePond = (pond.Center - shackPos);
                        facePond.y = 0f;
                        if (facePond.sqrMagnitude < 0.01f) facePond = Vector3.forward;
                        Quaternion sRot = Quaternion.LookRotation(facePond.normalized, Vector3.up);

                        var shGo = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.StiltShack(shacksPlaced & 1), mat,
                            shackPos, sRot, Vector3.one, castShadows: true);
                        AddSimpleBoxCollider(shGo, new Vector3(0f, 2.8f, 0f), new Vector3(7.0f, 5.8f, 8.2f));
                        placed.Add(new PlacedFootprint(shackPos.x, shackPos.z, 7.2f));

                        // Raised wooden boardwalk jetty leading from the shack out across the marsh!
                        Vector3 backDir = -facePond.normalized;
                        Quaternion bwRot = Quaternion.LookRotation(backDir, Vector3.up);
                        for (int b = 0; b < 3; b++)
                        {
                            Vector3 bwPos = shackPos + backDir * (3.8f + b * GreenWorldMeshes.BoardwalkBayLength);
                            Vector3 bwEnd = bwPos + backDir * GreenWorldMeshes.BoardwalkBayLength;
                            if (!field.IsClearOfRoad(bwPos, half + 5.5f) || !field.IsClearOfRoad(bwEnd, half + 5.5f)
                                || !field.IsClearOfShortcut(bwPos, 7f) || !field.IsClearOfShortcut(bwEnd, 7f))
                                break;
                            bwPos.y = pond.WaterY + 0.16f;
                            var bwGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.SwampBoardwalkSegment(b % 3), mat,
                                bwPos, bwRot, Vector3.one, castShadows: true);
                            AddSimpleBoxCollider(bwGo, new Vector3(0f, 0.55f, GreenWorldMeshes.BoardwalkBayLength * 0.5f),
                                new Vector3(2.4f, 1.3f, GreenWorldMeshes.BoardwalkBayLength));
                            placed.Add(new PlacedFootprint(bwPos.x, bwPos.z, 2.5f));
                        }

                        shacksPlaced++;
                    }
                }
            }
        }

        static void PlaceSwampMarshBoardwalks(Transform shadowTr, Transform detailTr, Material mat, float half,
                                              List<Vector3> centers, List<Vector3> rights, TrackField field,
                                              List<GreenWorldLayout.PondSite> ponds, List<PlacedFootprint> placed,
                                              int layoutSeed)
        {
            int n = centers.Count;
            // 10 weathered wooden boardwalks branching off near the roadside rail out into the dark marsh water!
            int step = Mathf.Max(24, n / 12);
            int placedCount = 0;

            for (int i = 14; i < n && placedCount < 11; i += step)
            {
                int prefSide = ((i / step) & 1) == 0 ? 1 : -1;
                int chosenSide = 0;

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    int side = attempt == 0 ? prefSide : -prefSide;
                    Vector3 outDir = rights[i] * side;
                    Vector3 probe = centers[i] + outDir * (half + 14.0f);
                    if (!field.IsClearOfRoad(probe, half + 9.5f) || !field.IsClearOfShortcut(probe, 9.5f)) continue;
                    // Favour spots where the boardwalk actually steps out over dark marsh water or pond margins!
                    float wet = GreenWorldLayout.SampleSwampWetness(probe.x, probe.z, layoutSeed);
                    if (attempt == 0 && wet < 0.25f) continue;
                    chosenSide = side;
                    break;
                }
                if (chosenSide == 0) continue;

                Vector3 dir = rights[i] * chosenSide;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) continue;
                dir.Normalize();
                Vector3 perp = Vector3.Cross(Vector3.up, dir).normalized;

                // Slight organic skew so boardwalk jetties angle naturally into the marsh.
                float yawJit = ((placedCount & 1) == 0 ? 1f : -1f) * Random.Range(8f, 22f);
                Vector3 bwDir = (Quaternion.Euler(0f, yawJit, 0f) * dir).normalized;
                Quaternion bwRot = Quaternion.LookRotation(bwDir, Vector3.up);

                int bays = Random.Range(3, 6); // 13.5 - 22.5 m jutting into the marsh!
                Vector3 start = centers[i] + dir * (half + 3.8f);
                int builtBays = 0;

                for (int b = 0; b < bays; b++)
                {
                    Vector3 p0 = start + bwDir * (b * GreenWorldMeshes.BoardwalkBayLength);
                    Vector3 p1 = p0 + bwDir * GreenWorldMeshes.BoardwalkBayLength;
                    Vector3 pMid = (p0 + p1) * 0.5f;

                    if (!field.IsClearOfRoad(p0, half + 3.5f) || !field.IsClearOfRoad(p1, half + 4.5f)
                        || !field.IsClearOfShortcut(pMid, 7.5f))
                        break;
                    if (!HasSpace(placed, pMid.x, pMid.z, 2.4f))
                        break;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(pMid.x, pMid.z, out dist, out baseY, out nearWp);
                    float waterY = (baseY - 0.10f) - GreenWorldLayout.SwampWaterOffsetBelowFlat;
                    float groundY = field.SampleVisualY(pMid.x, pMid.z);
                    p0.y = Mathf.Max(waterY + 0.16f, groundY - 0.22f);

                    var bwGo = PlaceSceneryMesh("Bollard", shadowTr, GreenWorldMeshes.SwampBoardwalkSegment((placedCount + b) % 3), mat,
                        p0, bwRot, Vector3.one, castShadows: true);
                    AddSimpleBoxCollider(bwGo, new Vector3(0f, 0.55f, GreenWorldMeshes.BoardwalkBayLength * 0.5f),
                        new Vector3(2.4f, 1.3f, GreenWorldMeshes.BoardwalkBayLength));
                    placed.Add(new PlacedFootprint(pMid.x, pMid.z, 2.4f));

                    // Reeds & cattails brushing the boardwalk pilings!
                    if ((b & 1) == 0)
                    {
                        Vector3 rp = pMid + perp * (b == 0 ? 1.8f : -1.8f);
                        if (field.IsClearOfRoad(rp, half + 3.6f))
                        {
                            rp.y = waterY + 0.04f;
                            PlaceSceneryMesh("Reeds", detailTr, FoliageMeshes.ReedsAndCattails(b % 3), mat,
                                rp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.0f, 1.4f), false);
                        }
                    }

                    builtBays++;
                }

                if (builtBays >= 2)
                    placedCount++;
            }
        }

        static void PlaceSwampWaterLogBridges(Transform shadowTr, Transform detailTr, Material mat, float half,
                                              TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                              List<PlacedFootprint> placed, int layoutSeed)
        {
            const float pad = 92f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            var bridgeCenters = new List<Vector3>(32);
            const float step = 16.0f;

            Vector2[] probeAxes =
            {
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0.707f, 0.707f),
                new Vector2(-0.707f, 0.707f)
            };

            for (float z = minZ; z <= maxZ && bridgeCenters.Count < 26; z += step)
            {
                for (float x = minX; x <= maxX && bridgeCenters.Count < 26; x += step)
                {
                    int hx = Mathf.RoundToInt(x);
                    int hz = Mathf.RoundToInt(z);
                    float jx = x + (SceneryNoise.Hash(hx, hz, layoutSeed + 409) - 0.5f) * 8.0f;
                    float jz = z + (SceneryNoise.Hash(hx, hz, layoutSeed + 433) - 0.5f) * 8.0f;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(jx, jz, out dist, out baseY, out nearWp);
                    if (dist < half + 11.5f || dist > 105f) continue;

                    Vector3 cand = new Vector3(jx, 0f, jz);
                    if (!field.IsClearOfShortcut(cand, 9.5f)) continue;
                    if (IsNearAnyPoint(bridgeCenters, jx, jz, 22f)) continue;
                    if (!HasSpace(placed, jx, jz, 4.5f)) continue;

                    // Must sit right over a dark water channel!
                    float centerWet = GreenWorldLayout.SampleSwampWetness(jx, jz, layoutSeed);
                    if (centerWet < 0.50f) continue;

                    // Find an axis whose opposite ends (±4.4 m) touch drier green island banks!
                    int bestAxis = -1;
                    float bestBankScore = 999f;
                    for (int a = 0; a < probeAxes.Length; a++)
                    {
                        float ax = probeAxes[a].x * 4.4f;
                        float az = probeAxes[a].y * 4.4f;
                        float wA = GreenWorldLayout.SampleSwampWetness(jx - ax, jz - az, layoutSeed);
                        float wB = GreenWorldLayout.SampleSwampWetness(jx + ax, jz + az, layoutSeed);
                        float bankMax = Mathf.Max(wA, wB);
                        if (bankMax < 0.45f && (wA + wB) < bestBankScore)
                        {
                            bestBankScore = wA + wB;
                            bestAxis = a;
                        }
                    }
                    if (bestAxis < 0) continue;

                    Vector3 spanDir = new Vector3(probeAxes[bestAxis].x, 0f, probeAxes[bestAxis].y);
                    float waterY = (baseY - 0.10f) - GreenWorldLayout.SwampWaterOffsetBelowFlat;
                    Vector3 logPos = new Vector3(jx, waterY + 0.08f, jz);
                    Quaternion rot = Quaternion.LookRotation(spanDir, Vector3.up);
                    int variant = bridgeCenters.Count & 1;

                    var go = PlaceSceneryMesh("FloatingLog", shadowTr, GreenWorldMeshes.SwampLogBridge(variant), mat,
                        logPos, rot, new Vector3(1.05f, 1.05f, Random.Range(1.00f, 1.24f)), castShadows: true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.95f, 7.6f));
                    placed.Add(new PlacedFootprint(jx, jz, 4.2f));
                    bridgeCenters.Add(logPos);

                    // Reed & cattail clumps anchoring both mossy ends of the log bridge!
                    for (int end = -1; end <= 1; end += 2)
                    {
                        Vector3 rp = logPos + spanDir * (end * 4.0f) + Vector3.Cross(Vector3.up, spanDir) * (end * 0.9f);
                        if (field.IsClearOfRoad(rp, half + 4.5f))
                        {
                            rp.y = waterY + 0.04f;
                            PlaceSceneryMesh("Reeds", detailTr, FoliageMeshes.ReedsAndCattails((bridgeCenters.Count + (end > 0 ? 1 : 0)) % 3), mat,
                                rp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.0f, 1.45f), false);
                        }
                    }
                }
            }
        }

        static void PlaceSwampIslandsAndClusters(Transform shadowTr, Transform detailTr, Transform chunkTr,
                                                 Material mat, float half, List<Vector3> centers, List<Vector3> rights,
                                                 TrackField field, List<GreenWorldLayout.PondSite> ponds,
                                                 List<PlacedFootprint> placed, int worldSeed, int layoutSeed)
        {
            int n = centers.Count;

            // ---- A. DENSE ROADSIDE & NEAR-MARSH CLUSTERS (7-30 m from walls, BOTH sides!) ----
            int step = Mathf.Max(11, n / 28);
            for (int i = 3; i < n; i += step)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float distOff = Random.Range(8.0f, 26.0f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + distOff));
                    if (!field.IsClearOfRoad(anchor, half + 8.5f) || !field.IsClearOfShortcut(anchor, 9.5f)) continue;
                    if (IsInsideAnyPond(ponds, anchor.x, anchor.z, 0.5f)) continue;
                    if (GreenWorldLayout.SampleSwampWetness(anchor.x, anchor.z, layoutSeed) > 0.62f) continue;
                    if (!HasSpace(placed, anchor.x, anchor.z, 5.2f)) continue;

                    int count = Random.Range(4, 6);
                    for (int k = 0; k < count; k++)
                    {
                        Vector2 off = k == 0 ? Vector2.zero : Random.insideUnitCircle * Random.Range(4.0f, 13.5f);
                        Vector3 p = anchor + new Vector3(off.x, 0f, off.y);
                        if (!field.IsClearOfRoad(p, half + 6.4f) || !field.IsClearOfShortcut(p, 8.5f)) continue;
                        if (IsInsideAnyPond(ponds, p.x, p.z, -1.0f)) continue;
                        float wet = GreenWorldLayout.SampleSwampWetness(p.x, p.z, layoutSeed);
                        if (wet > 0.64f) continue; // keep deep water channel centers open!
                        if (!HasSpace(placed, p.x, p.z, 3.8f)) continue;
                        if (!LightWorldHelper.KeepTreeOnLight()) continue;

                        p.y = field.SampleVisualY(p.x, p.z);
                        float sc = k == 0 ? Random.Range(1.06f, 1.32f) : Random.Range(0.84f, 1.20f);

                        if (k == count - 1 && Random.value < 0.72f)
                        {
                            var snGo = PlaceSceneryMesh("Trunk", shadowTr, GreenWorldMeshes.DeadSnag(Random.Range(0, 3)), mat,
                                p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                            AddSimpleCapsuleCollider(snGo, new Vector3(0f, 2.2f, 0f), 0.45f, 4.4f);
                            placed.Add(new PlacedFootprint(p.x, p.z, 2.8f * sc));
                        }
                        else
                        {
                            Mesh mgMesh = k < 2
                                ? GreenWorldMeshes.MangroveTree(Random.Range(0, 4))
                                : GreenWorldMeshes.MangroveTreeFar(Random.Range(0, 3));
                            var mgGo = PlaceSceneryMesh("Trunk", shadowTr, mgMesh, mat,
                                p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * sc, castShadows: true);
                            AddSimpleCapsuleCollider(mgGo, new Vector3(0f, 2.4f, 0f), 0.72f, 4.8f);
                            placed.Add(new PlacedFootprint(p.x, p.z, 3.6f * sc));
                        }
                    }

                    // Thick reed & cattail beds around the mangrove roots & shoreline!
                    for (int r = 0; r < 3; r++)
                    {
                        if (!LightWorldHelper.KeepClutterOnLight()) continue;
                        Vector2 off = Random.insideUnitCircle * Random.Range(2.8f, 11.0f);
                        Vector3 rp = anchor + new Vector3(off.x, 0f, off.y);
                        if (!field.IsClearOfRoad(rp, half + 3.8f)) continue;
                        rp.y = field.SampleVisualY(rp.x, rp.z);
                        Mesh m = (r == 0) ? FoliageMeshes.Fern(Random.Range(0, 3)) : FoliageMeshes.ReedsAndCattails(Random.Range(0, 3));
                        PlaceSceneryMesh("SwampCover", detailTr, m, mat, rp,
                            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(1.05f, 1.52f), false);
                    }
                }
            }

            // ---- B. INFIELD & OUTER GREEN-ISLAND MAZE (22-192 m): wooded islands, shoreline reeds & channel lily pads ----
            const float pad = 192f;
            float minX = field.TrackMin.x - pad;
            float maxX = field.TrackMax.x + pad;
            float minZ = field.TrackMin.z - pad;
            float maxZ = field.TrackMax.z + pad;

            var islandFarBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);
            var marshDetailBaker = new SpatialChunkBaker(minX, maxX, minZ, maxZ, grid: 4);

            // Midground & infield pass (15.0 m jittered grid out to 118 m from track).
            const float midStep = 15.0f;
            int rowIdx = 0;
            for (float z = field.TrackMin.z - 116f; z <= field.TrackMax.z + 116f; z += midStep)
            {
                rowIdx++;
                float xOff = (rowIdx & 1) == 0 ? midStep * 0.5f : 0f;
                for (float x = field.TrackMin.x - 116f + xOff; x <= field.TrackMax.x + 116f; x += midStep)
                {
                    int hx = Mathf.RoundToInt(x);
                    int hz = Mathf.RoundToInt(z);
                    float jx = x + (SceneryNoise.Hash(hx, hz, layoutSeed + 503) - 0.5f) * 8.4f;
                    float jz = z + (SceneryNoise.Hash(hx, hz, layoutSeed + 541) - 0.5f) * 8.4f;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(jx, jz, out dist, out baseY, out nearWp);
                    if (dist < half + 20.0f || dist > 118f) continue;

                    Vector3 p = new Vector3(jx, 0f, jz);
                    if (!field.IsClearOfShortcut(p, 9.0f)) continue;
                    if (IsInsideAnyPond(ponds, jx, jz, -0.5f)) continue;

                    float wet = GreenWorldLayout.SampleSwampWetness(jx, jz, layoutSeed);
                    float waterY = (baseY - 0.10f) - GreenWorldLayout.SwampWaterOffsetBelowFlat;
                    float rPick = SceneryNoise.Hash(hx, hz, layoutSeed + 577);
                    float yaw = SceneryNoise.Hash(hx, hz, layoutSeed + 601) * 360f;

                    if (wet < 0.50f)
                    {
                        // GREEN ISLAND: lush mangrove cluster + dead snags (keep ~82% wooded so islands read lush & dense!).
                        if (rPick > 0.84f) continue;
                        if (dist < 56f && !HasSpace(placed, jx, jz, 4.0f)) continue;

                        p.y = field.SampleVisualY(jx, jz);
                        bool isSnag = rPick < 0.16f;
                        float sc = 0.94f + 0.44f * SceneryNoise.Hash(hx, hz, layoutSeed + 643);

                        if (dist < 38f)
                        {
                            if (!LightWorldHelper.KeepTreeOnLight()) continue;
                            Mesh m = isSnag
                                ? GreenWorldMeshes.DeadSnag(ModHash(hx + hz * 5, 3))
                                : GreenWorldMeshes.MangroveTree(ModHash(hx * 3 + hz * 7, 4));
                            var go = PlaceSceneryMesh("Trunk", shadowTr, m, mat, p,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, castShadows: true);
                            AddSimpleCapsuleCollider(go, new Vector3(0f, 2.2f, 0f), isSnag ? 0.45f : 0.72f, 4.6f);
                            placed.Add(new PlacedFootprint(jx, jz, 3.8f));
                        }
                        else
                        {
                            Mesh m = isSnag
                                ? GreenWorldMeshes.DeadSnag(ModHash(hx + hz * 5, 3))
                                : GreenWorldMeshes.MangroveTreeFar(ModHash(hx * 3 + hz * 7, 3));
                            islandFarBaker.Add(m, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * (sc * 1.12f), normalUpBias: 0.32f);
                        }

                        // Bold shoreline reed & cattail bed ringing every green island margin!
                        if (wet > 0.24f)
                        {
                            float rx = jx + (SceneryNoise.Hash(hx + 11, hz, layoutSeed + 677) - 0.5f) * 4.5f;
                            float rz = jz + (SceneryNoise.Hash(hx, hz + 13, layoutSeed + 701) - 0.5f) * 4.5f;
                            Vector3 rp = new Vector3(rx, Mathf.Max(waterY + 0.04f, field.SampleVisualY(rx, rz)), rz);
                            marshDetailBaker.Add(FoliageMeshes.ReedsAndCattails(ModHash(hx + hz, 3)), rp,
                                Quaternion.Euler(0f, yaw + 65f, 0f), Vector3.one * (1.18f + 0.48f * rPick), normalUpBias: 0.55f);
                        }
                    }
                    else
                    {
                        // OPEN DARK WATER CHANNEL / POOL: keep water clear from the air, scatter lily pads & occasional stark snag!
                        if (wet < 0.62f && rPick < 0.42f)
                        {
                            // Dense reed bed wading in the channel shallows.
                            Vector3 rp = new Vector3(jx, waterY + 0.04f, jz);
                            marshDetailBaker.Add(FoliageMeshes.ReedsAndCattails(ModHash(hx * 7 + hz, 3)), rp,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * (1.12f + 0.48f * rPick), normalUpBias: 0.55f);
                        }
                        else if (rPick < 0.20f)
                        {
                            Vector3 lp = new Vector3(jx, waterY, jz);
                            marshDetailBaker.Add(GreenWorldMeshes.LilyPadCluster(ModHash(hx + hz * 3, 3)), lp,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * (1.08f + 0.52f * SceneryNoise.Hash(hx, hz, layoutSeed + 733)), normalUpBias: 0.75f);
                        }
                        else if (rPick > 0.94f)
                        {
                            // Stark bleached dead snag standing alone in dark bayou water!
                            Vector3 sp = new Vector3(jx, waterY + 0.10f, jz);
                            islandFarBaker.Add(GreenWorldMeshes.DeadSnag(ModHash(hx + hz, 3)), sp,
                                Quaternion.Euler(0f, yaw, 0f), Vector3.one * (0.98f + 0.36f * rPick), normalUpBias: 0.22f);
                        }
                    }
                }
            }

            // Outer misty bayou island ring (118-192 m) blending smoothly into the cypress horizon treeline.
            const float outerStep = 23.0f;
            int oRow = 0;
            for (float z = minZ; z <= maxZ; z += outerStep)
            {
                oRow++;
                float xOff = (oRow & 1) == 0 ? outerStep * 0.5f : 0f;
                for (float x = minX + xOff; x <= maxX; x += outerStep)
                {
                    int hx = Mathf.RoundToInt(x);
                    int hz = Mathf.RoundToInt(z);
                    float jx = x + (SceneryNoise.Hash(hx, hz, layoutSeed + 809) - 0.5f) * 11.5f;
                    float jz = z + (SceneryNoise.Hash(hx, hz, layoutSeed + 827) - 0.5f) * 11.5f;

                    float dist, baseY;
                    int nearWp;
                    field.QueryTrack(jx, jz, out dist, out baseY, out nearWp);
                    if (dist < 116f || dist > 192f) continue;

                    float wet = GreenWorldLayout.SampleSwampWetness(jx, jz, layoutSeed);
                    if (wet > 0.58f) continue;

                    Vector3 p = new Vector3(jx, field.SampleVisualY(jx, jz), jz);
                    float rPick = SceneryNoise.Hash(hx, hz, layoutSeed + 863);
                    float yaw = SceneryNoise.Hash(hx, hz, layoutSeed + 887) * 360f;
                    float sc = 1.24f + 0.54f * rPick;
                    Mesh m = rPick < 0.20f
                        ? GreenWorldMeshes.DeadSnag(ModHash(hx + hz, 3))
                        : GreenWorldMeshes.MangroveTreeFar(ModHash(hx * 5 + hz * 11, 3));
                    islandFarBaker.Add(m, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc, normalUpBias: 0.32f);
                }
            }

            islandFarBaker.Emit("SwampIslandsFar", chunkTr, mat, castShadows: false);
            marshDetailBaker.Emit("SwampMarshDetail", chunkTr, mat, castShadows: false);
        }

        static void PlaceSwampVerge(Transform shadowTr, Transform detailTr, Material mat, float half,
                                    List<Vector3> centers, List<Vector3> rights, TrackField field,
                                    List<GreenWorldLayout.PondSite> ponds, List<PlacedFootprint> placed, int worldSeed)
        {
            int n = centers.Count;
            for (int i = 0; i < n; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float patch = SceneryNoise.Value2D(i * 0.14f + side * 7.1f, 8.4f, worldSeed + 431);
                    if (patch < 0.16f) continue;

                    float off = Random.value < 0.62f ? Random.Range(3.4f, 7.6f) : Random.Range(7.6f, 15.2f);
                    Vector3 anchor = centers[i] + rights[i] * (side * (half + off));
                    if (!field.IsClearOfRoad(anchor, half + 3.4f) || !field.IsClearOfShortcut(anchor, 5.5f)) continue;

                    // Thick reed & cattail beds lining the muddy bayou ditch!
                    int reeds = LightWorldHelper.IsLight ? 1 : Random.Range(2, 4);
                    for (int r = 0; r < reeds; r++)
                    {
                        if (!LightWorldHelper.KeepClutterOnLight()) continue;
                        Vector3 rp = anchor + new Vector3(Random.Range(-2.6f, 2.6f), 0f, Random.Range(-2.6f, 2.6f));
                        if (!field.IsClearOfRoad(rp, half + 3.1f)) continue;
                        rp.y = field.SampleVisualY(rp.x, rp.z);
                        PlaceSceneryMesh("Reeds", detailTr, FoliageMeshes.ReedsAndCattails(Random.Range(0, 3)), mat,
                            rp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.52f), false);
                    }

                    if (Random.value < 0.62f && LightWorldHelper.KeepClutterOnLight())
                    {
                        Vector3 fp = anchor + new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-2.2f, 2.2f));
                        if (field.IsClearOfRoad(fp, half + 3.1f))
                        {
                            fp.y = field.SampleVisualY(fp.x, fp.z);
                            PlaceSceneryMesh("Fern", detailTr, FoliageMeshes.Fern(Random.Range(0, 3)), mat,
                                fp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.92f, 1.42f), false);
                        }
                    }

                    if (Random.value < 0.72f && LightWorldHelper.KeepClutterOnLight())
                    {
                        Vector3 gp = anchor + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
                        if (field.IsClearOfRoad(gp, half + 3.0f))
                        {
                            gp.y = field.SampleVisualY(gp.x, gp.z);
                            PlaceSceneryMesh("GrassTuft", detailTr, FoliageMeshes.GreenGrassTuft(Random.Range(0, 3), paletteId: 2), mat,
                                gp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.95f, 1.45f), false);
                        }
                    }

                    if (Random.value < 0.34f && LightWorldHelper.KeepClutterOnLight())
                    {
                        Vector3 bp = anchor;
                        bp.y = field.SampleVisualY(bp.x, bp.z);
                        PlaceSceneryMesh("Bush", shadowTr, FoliageMeshes.GreenBush(1), mat,
                            bp, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.32f), true);
                    }
                }
            }

            // Solid roadside half-sunk logs, dead snags & mossy swamp boulders (~24 per lap).
            int propStep = Mathf.Max(12, n / 24);
            for (int i = 8; i < n; i += propStep)
            {
                int side = ((i / propStep) & 1) == 0 ? 1 : -1;
                Vector3 p = centers[i] + rights[i] * (side * (half + Random.Range(5.8f, 12.2f)));
                if (!field.IsClearOfRoad(p, half + 5.4f) || !field.IsClearOfShortcut(p, 7.5f) || !HasSpace(placed, p.x, p.z, 2.5f)) continue;
                p.y = field.SampleVisualY(p.x, p.z);

                int kind = (i / propStep) % 3;
                if (kind == 0)
                {
                    var go = PlaceSceneryMesh("FloatingLog", shadowTr, GreenWorldMeshes.HalfSunkLog(Random.Range(0, 3)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.9f, 1.25f), true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.20f, 0f), new Vector3(1.0f, 0.9f, 4.0f));
                    placed.Add(new PlacedFootprint(p.x, p.z, 2.4f));
                }
                else if (kind == 1)
                {
                    var go = PlaceSceneryMesh("Trunk", shadowTr, GreenWorldMeshes.DeadSnag(Random.Range(0, 3)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.20f), true);
                    AddSimpleCapsuleCollider(go, new Vector3(0f, 2.0f, 0f), 0.42f, 4.0f);
                    placed.Add(new PlacedFootprint(p.x, p.z, 2.2f));
                }
                else
                {
                    var go = PlaceSceneryMesh("ChocolateRock", shadowTr, GreenWorldMeshes.MossyBoulder(Random.Range(0, 4)), mat,
                        p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(0.85f, 1.30f), true);
                    AddSimpleBoxCollider(go, new Vector3(0f, 0.55f, 0f), new Vector3(1.7f, 1.1f, 1.6f));
                    placed.Add(new PlacedFootprint(p.x, p.z, 1.8f));
                }
            }
        }

        // =====================================================================================
        //  SHARED HELPERS (matching EnvironmentDecorator's proven patterns)
        // =====================================================================================

        static bool HasSpace(List<PlacedFootprint> placed, float x, float z, float radius)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                float dx = x - placed[i].X;
                float dz = z - placed[i].Z;
                float minD = radius + placed[i].Radius;
                if (dx * dx + dz * dz < minD * minD) return false;
            }
            return true;
        }

        static Vector3 PondWorldPoint(GreenWorldLayout.PondSite pond, float lx, float lz, float y)
        {
            float c = Mathf.Cos(pond.YawRad);
            float s = Mathf.Sin(pond.YawRad);
            return new Vector3(pond.Center.x + lx * c - lz * s, y, pond.Center.z + lx * s + lz * c);
        }

        static bool IsInsideAnyPond(List<GreenWorldLayout.PondSite> ponds, float x, float z, float pad)
        {
            if (ponds == null) return false;
            for (int i = 0; i < ponds.Count; i++)
            {
                float r = Mathf.Max(ponds[i].RadiusX, ponds[i].RadiusZ) + pad;
                if (r <= 0.5f) continue;
                float dx = x - ponds[i].Center.x;
                float dz = z - ponds[i].Center.z;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        static bool IsNearStream(GreenWorldLayout.StreamPath stream, float x, float z, float pad)
        {
            if (stream.Points == null || stream.Points.Length < 2) return false;
            float _;
            return GreenWorldLayout.QueryStreamDistance(stream, x, z, out _) < stream.HalfWidth + pad;
        }

        static bool IsNearLane(GreenWorldLayout.MeadowLanePath lane, float x, float z, float pad)
        {
            if (lane.Points == null || lane.Points.Length < 2) return false;
            return GreenWorldLayout.QueryLaneDistance(lane, x, z) < lane.HalfWidth + pad;
        }

        static bool IsNearAnyPoint(List<Vector3> pts, float x, float z, float radius)
        {
            if (pts == null || pts.Count == 0) return false;
            float r2 = radius * radius;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = x - pts[i].x;
                float dz = z - pts[i].z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        sealed class UnpackedMeshData
        {
            public Vector3[] Verts;
            public Vector3[] Norms;
            public Color32[] Colors;
            public int[] Tris;
        }

        /// <summary>
        /// Accumulates transformed copies of cached foliage/hedgerow meshes into a 4x4 spatial grid
        /// of static SceneryLit chunk meshes for fast load times, minimal draw calls and clean frustum culling.
        /// </summary>
        sealed class SpatialChunkBaker
        {
            readonly float _minX;
            readonly float _minZ;
            readonly float _invSpanX;
            readonly float _invSpanZ;
            readonly int _grid;
            readonly SceneryMeshBuilder[] _cells;
            readonly Dictionary<Mesh, UnpackedMeshData> _cache = new Dictionary<Mesh, UnpackedMeshData>();

            public SpatialChunkBaker(float minX, float maxX, float minZ, float maxZ, int grid = 4)
            {
                _minX = minX;
                _minZ = minZ;
                _invSpanX = 1f / Mathf.Max(1f, maxX - minX);
                _invSpanZ = 1f / Mathf.Max(1f, maxZ - minZ);
                _grid = Mathf.Max(1, grid);
                _cells = new SceneryMeshBuilder[_grid * _grid];
            }

            public void Add(Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, float normalUpBias = 0.28f)
            {
                if (mesh == null) return;
                if (LightWorldHelper.IsLight)
                {
                    if (LightWorldHelper.IsTreeMesh(mesh) && !LightWorldHelper.KeepTreeOnLight()) return;
                    if (LightWorldHelper.IsMicroClutterMesh(mesh) && !LightWorldHelper.KeepClutterOnLight()) return;
                }
                UnpackedMeshData data;
                if (!_cache.TryGetValue(mesh, out data))
                {
                    data = new UnpackedMeshData
                    {
                        Verts = mesh.vertices,
                        Norms = mesh.normals,
                        Colors = mesh.colors32,
                        Tris = mesh.triangles
                    };
                    _cache[mesh] = data;
                }
                if (data.Verts == null || data.Tris == null || data.Tris.Length == 0) return;

                int cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - _minX) * _invSpanX * _grid), 0, _grid - 1);
                int cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - _minZ) * _invSpanZ * _grid), 0, _grid - 1);
                int cellIdx = cz * _grid + cx;
                SceneryMeshBuilder b = _cells[cellIdx];
                if (b == null)
                {
                    b = new SceneryMeshBuilder();
                    _cells[cellIdx] = b;
                }

                b.AddTransformedMesh(data.Verts, data.Norms, data.Colors, data.Tris, pos, rot, scale, normalUpBias);
            }

            public void Emit(string prefix, Transform parent, Material mat, bool castShadows)
            {
                for (int cz = 0; cz < _grid; cz++)
                {
                    for (int cx = 0; cx < _grid; cx++)
                    {
                        SceneryMeshBuilder b = _cells[cz * _grid + cx];
                        if (b == null || b.TriangleCount == 0) continue;
                        string chunkName = prefix + "_" + cx + "_" + cz;
                        PlaceSceneryMesh(chunkName, parent, b.ToMesh(chunkName), mat,
                            Vector3.zero, Quaternion.identity, Vector3.one, castShadows);
                    }
                }
            }
        }

        static TrackField GetOrBuildField(TrackDefinition def, List<Vector3> centers)
        {
            var f = TrackTerrain.CurrentField;
            if (f != null && f.CenterCount == centers.Count && f.TrackName == def.Name)
                return f;
            return new TrackField(def, centers);
        }

        static GameObject PlaceSceneryMesh(string name, Transform parent, Mesh mesh, Material mat,
                                           Vector3 pos, Quaternion rot, Vector3 scale, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.isStatic = true;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            bool isLight = LightWorldHelper.IsLight;
            mr.shadowCastingMode = (!isLight && castShadows) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (isLight) mr.receiveShadows = false;
            return go;
        }

        static void AddSimpleBoxCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var col = go.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
        }

        static void AddSimpleCapsuleCollider(GameObject go, Vector3 center, float radius, float height)
        {
            var col = go.AddComponent<CapsuleCollider>();
            col.center = center;
            col.radius = radius;
            col.height = height;
            col.direction = 1;
        }

        static Vector3[] ExtractWallPolyline(Transform sceneryRoot, string wallName,
                                             List<Vector3> centers, List<Vector3> rights, float fallbackOffset)
        {
            int n = centers.Count;
            var line = new Vector3[n];

            Transform wallTr = (sceneryRoot != null && sceneryRoot.parent != null)
                ? sceneryRoot.parent.Find("Walls/" + wallName)
                : null;
            if (wallTr != null)
            {
                var mf = wallTr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var verts = mf.sharedMesh.vertices;
                    if (verts != null && verts.Length == n * 2)
                    {
                        for (int i = 0; i < n; i++)
                            line[i] = verts[i * 2];
                        return line;
                    }
                }
            }

            for (int i = 0; i < n; i++)
                line[i] = centers[i] + rights[i] * fallbackOffset;
            return line;
        }

        static Vector3 OutwardDir(Vector3 point, Vector3 center, Vector3 right, int sideSign)
        {
            Vector3 d = point - center;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = right * sideSign;
            return d.normalized;
        }

        static Vector3 SampleWallLineOutward(Vector3[] wallLine, List<Vector3> centers, List<Vector3> rights,
                                             float wpFloat, int sideSign, float outwardPush)
        {
            int n = wallLine.Length;
            int i0 = ((Mathf.FloorToInt(wpFloat) % n) + n) % n;
            int i1 = (i0 + 1) % n;
            float frac = wpFloat - Mathf.Floor(wpFloat);

            Vector3 p = Vector3.Lerp(wallLine[i0], wallLine[i1], frac);
            Vector3 c = Vector3.Lerp(centers[i0], centers[i1], frac);
            Vector3 outDir = p - c;
            outDir.y = 0f;
            if (outDir.sqrMagnitude < 0.01f)
                outDir = Vector3.Lerp(rights[i0], rights[i1], frac) * sideSign;
            outDir.Normalize();
            return p + outDir * outwardPush;
        }

        static bool[] ComputeZoneMask(List<Vector3> centers, int sideSign, int openSlotsOutOfFive, int phaseA, int phaseB)
        {
            int n = centers.Count;
            var raw = new bool[n];
            int phase = sideSign > 0 ? phaseB : phaseA;
            const int blockLen = 22;

            for (int i = 0; i < n; i++)
            {
                Vector3 a = centers[i] - centers[(i - 3 + n) % n];
                Vector3 b = centers[(i + 3) % n] - centers[i];
                a.y = 0f; b.y = 0f;
                float turn = (a.sqrMagnitude > 0.01f && b.sqrMagnitude > 0.01f) ? Vector3.Angle(a, b) : 0f;
                int slot = ((i + phase) / blockLen) % 5;
                raw[i] = (slot < openSlotsOutOfFive) && turn <= 24f;
            }

            var smoothed = new bool[n];
            for (int i = 0; i < n; i++)
            {
                int votes = 0;
                for (int k = -3; k <= 3; k++)
                    if (raw[(i + k + n) % n]) votes++;
                smoothed[i] = votes >= 4;
            }
            return smoothed;
        }

        static int ModHash(int seed, int mod)
        {
            uint h = (uint)(seed * 374761393);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (int)((h ^ (h >> 16)) % (uint)mod);
        }
    }
}
